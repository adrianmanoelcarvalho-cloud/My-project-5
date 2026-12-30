"""Exporta acoes de personagem no Blender para o banco KML1 do jogo (KaelMoves.bytes).

Uso:
  blender --background --python export_bank.py -- --model "Assets/.../Lyra Voss.glb" \
      --out Assets/AstralSurge/Resources/KaelMoves.bytes \
      [--base Assets/AstralSurge/Resources/KaelMoves.bytes] \
      [--actions idle,run] [--fps 30]

  blender --background personagem.blend --python export_bank.py -- --out ... [--actions ...]

Regras do rig (iguais a KaelMotion.cs / FightPose.cs):
  - Cada acao do Blender vira um clipe com o nome da acao (idle, run, light1, special...).
  - O banco guarda 14 rotacoes absolutas no espaco do modelo por quadro, na ordem:
    quadril, coluna1, coluna2, cabeca, braco E, antebraco E, braco D, antebraco D,
    coxa E, canela E, pe E, coxa D, canela D, pe D.
  - O tempo do jogo usa a duracao de MotionData.Clips[id].duracoes; se a acao tiver
    duracao diferente o aviso aparece e a velocidade resultante sera proporcional.
"""
import bpy, sys, os, struct, json, math
from mathutils import Vector, Matrix

MAGIC = 0x314C4D4B  # "KML1"
UNIT = 1.0 / 32767.0

# Duracao esperada (segundos) para clipes conhecidos do jogo
DURATIONS = {
    "idle": 2.0, "walk": 0.9, "run": 0.62, "air": 0.8, "hover": 1.2, "fly": 1.0,
    "land": 0.32, "dash": 0.22, "hurt": 0.28, "block": 0.3, "charge": 0.18,
    "transform": 1.5, "teleport": 0.28, "dead": 0.7, "punchGeneric": 1.0,
    "light1": 0.37, "light2": 0.36, "light3": 0.42, "light4": 0.63, "heavy": 0.89,
    "counter": 0.46, "blast": 0.42, "special": 2.35,
    "air1": 0.35, "air2": 0.39, "air3": 0.62,
}

# ----------------------------------------------------------------------------
# Algebra (quaternions em (x, y, z, w), igual ao Unity)
# ----------------------------------------------------------------------------

def qmul(a, b):
    ax, ay, az, aw = a
    bx, by, bz, bw = b
    return (
        aw * bx + ax * bw + ay * bz - az * by,
        aw * by - ax * bz + ay * bw + az * bx,
        aw * bz + ax * by - ay * bx + az * bw,
        aw * bw - ax * bx - ay * by - az * bz,
    )


def qconj(q):
    return (-q[0], -q[1], -q[2], q[3])


def qnorm(q):
    n = math.sqrt(sum(c * c for c in q)) or 1.0
    return tuple(c / n for c in q)


def qrotate(q, v):
    x, y, z, w = q
    vx, vy, vz = v
    # v' = v + 2 * cross(q.xyz, cross(q.xyz, v) + w * v)
    cx = y * vz - z * vy + w * vx
    cy = z * vx - x * vz + w * vy
    cz = x * vy - y * vx + w * vz
    return (
        vx + 2 * (y * cz - z * cy),
        vy + 2 * (z * cx - x * cz),
        vz + 2 * (x * cy - y * cx),
    )


def qaxis(axis, degrees):
    x, y, z = axis
    n = math.sqrt(x * x + y * y + z * z) or 1.0
    a = math.radians(degrees) * 0.5
    s = math.sin(a) / n
    return (x * s, y * s, z * s, math.cos(a))


def qfrommat(m):
    """m: 3x3 (linhas). Retorna (x,y,z,w)."""
    m00, m01, m02 = m[0]
    m10, m11, m12 = m[1]
    m20, m21, m22 = m[2]
    tr = m00 + m11 + m22
    if tr > 0:
        s = math.sqrt(tr + 1.0) * 2
        w = 0.25 * s
        x = (m21 - m12) / s
        y = (m02 - m20) / s
        z = (m10 - m01) / s
    elif m00 > m11 and m00 > m22:
        s = math.sqrt(1.0 + m00 - m11 - m22) * 2
        w = (m21 - m12) / s
        x = 0.25 * s
        y = (m01 + m10) / s
        z = (m02 + m20) / s
    elif m11 > m22:
        s = math.sqrt(1.0 + m11 - m00 - m22) * 2
        w = (m02 - m20) / s
        x = (m01 + m10) / s
        y = 0.25 * s
        z = (m12 + m21) / s
    else:
        s = math.sqrt(1.0 + m22 - m00 - m11) * 2
        w = (m10 - m01) / s
        x = (m02 + m20) / s
        y = (m12 + m21) / s
        z = 0.25 * s
    return qnorm((x, y, z, w))


def qlog(q):
    q = qnorm(q)
    if q[3] < 0:
        q = tuple(-c for c in q)
    v = Vector(q[:3])
    n = v.length
    if n < 1e-9:
        return (0.0, 0.0, 0.0)
    angle = 2.0 * math.atan2(n, q[3])
    w = v * (angle / n)
    return (w.x, w.y, w.z)


def qexp(rv):
    a = math.sqrt(sum(c * c for c in rv))
    if a < 1e-9:
        return (0.0, 0.0, 0.0, 1.0)
    s = math.sin(a * 0.5) / a
    return (rv[0] * s, rv[1] * s, rv[2] * s, math.cos(a * 0.5))


def qpow(q, t):
    rv = qlog(q)
    return qexp((rv[0] * t, rv[1] * t, rv[2] * t))


def from_to_rotation(u, v):
    u = Vector(u).normalized()
    v = Vector(v).normalized()
    d = max(-1.0, min(1.0, u.dot(v)))
    if d > 0.999999:
        return (0.0, 0.0, 0.0, 1.0)
    if d < -0.999999:
        axis = u.cross(Vector((1, 0, 0)))
        if axis.length < 1e-4:
            axis = u.cross(Vector((0, 1, 0)))
        axis.normalize()
        return (axis.x, axis.y, axis.z, 0.0)
    axis = u.cross(v)
    angle = math.degrees(math.atan2(axis.length, d))
    axis.normalize()
    return qaxis((axis.x, axis.y, axis.z), angle)


# ----------------------------------------------------------------------------
# Conversao Blender -> espaco do modelo Unity
# ----------------------------------------------------------------------------

# Blender (Z-up) -> Unity (Y-up, espelhado em X): (x, y, z)b -> (-x, z, -y)u
M3 = ((-1.0, 0.0, 0.0), (0.0, 0.0, 1.0), (0.0, -1.0, 0.0))


def m_vec(v):
    return (M3[0][0] * v[0] + M3[0][1] * v[1] + M3[0][2] * v[2],
            M3[1][0] * v[0] + M3[1][1] * v[1] + M3[1][2] * v[2],
            M3[2][0] * v[0] + M3[2][1] * v[1] + M3[2][2] * v[2])


def mat_mul(a, b):
    return tuple(tuple(sum(a[i][k] * b[k][j] for k in range(3)) for j in range(3)) for i in range(3))


def mat_t(a):
    return tuple(tuple(a[j][i] for j in range(3)) for i in range(3))


def mat_vec(a, v):
    return tuple(a[i][0] * v[0] + a[i][1] * v[1] + a[i][2] * v[2] for i in range(3))


def blender_mat_to_m3(m):
    """Matrix 4x4 do Blender -> 3x3 de rotacao (linhas) normalizada."""
    rot = m.to_3x3()
    cols = [rot.col[i].normalized() for i in range(3)]
    return tuple(tuple(cols[j][i] for j in range(3)) for i in range(3))


def unity_delta(pose_m3, rest_m3):
    """Rotacao no espaco do modelo Unity: M * (pose * rest^T) * M^T."""
    local = mat_mul(pose_m3, mat_t(rest_m3))
    return qfrommat(mat_mul(mat_mul(M3, local), mat_t(M3)))


# ----------------------------------------------------------------------------
# Rig
# ----------------------------------------------------------------------------

def short(name):
    return name.split(":")[-1]


class Rig:
    def __init__(self, arm):
        self.arm = arm
        self.bones = {}
        self.parents = {}
        for b in arm.data.bones:
            self.bones[short(b.name)] = b
        for b in arm.data.bones:
            self.parents[short(b.name)] = short(b.parent.name) if b.parent else None
        self.arm_world = arm.matrix_world.copy()
        self.rest_pos = {}
        for n, b in self.bones.items():
            w = self.arm_world @ b.head_local
            self.rest_pos[n] = m_vec((w.x, w.y, w.z))
        self.rest_m3 = {n: blender_mat_to_m3(self.arm_world @ b.matrix_local) for n, b in self.bones.items()}
        self.align = {}
        for side in ("Left", "Right"):
            self._calibrate(side + "Arm", side + "ForeArm", side + "Hand")
            self._calibrate(side + "UpLeg", side + "Leg", side + "Foot")
        # coluna: do osso da coluna mais baixo ate o que sustenta os ombros
        chain = []
        chest = self.parents.get("LeftArm")
        if chest and "Shoulder" in chest:
            chest = self.parents.get(chest)
        while chest and chest in self.bones and chest != "Hips":
            chain.insert(0, chest)
            chest = self.parents.get(chest)
        self.spine = chain

    def _calibrate(self, upper, lower, end):
        if upper not in self.rest_pos or lower not in self.rest_pos:
            return
        a = from_to_rotation(sub_vec(self.rest_pos[lower], self.rest_pos[upper]), (0, -1, 0))
        self.align[upper] = a
        if end in self.rest_pos:
            d = qrotate(a, vec_sub(self.rest_pos[end], self.rest_pos[lower]))
            self.align[lower] = qmul(from_to_rotation(d, (0, -1, 0)), a)
        else:
            self.align[lower] = a

    def missing(self):
        need = ["Hips", "Head", "LeftArm", "LeftForeArm", "LeftHand", "RightArm", "RightForeArm",
                "RightHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "RightUpLeg", "RightLeg", "RightFoot"]
        return [n for n in need if n not in self.bones] + ([] if self.spine else ["Spine"])


def sub_vec(a, b):
    return (a[0] - b[0], a[1] - b[1], a[2] - b[2])


vec_sub = sub_vec

SIDE = {
    "Left": qaxis((0, 0, 1), -90),
    "Right": qaxis((0, 0, 1), 90),
}


def delta_quats(rig, dg):
    """Rotacoes (espaco do modelo Unity) de cada osso no quadro avaliado."""
    arm_ev = rig.arm.evaluated_get(dg)
    out = {}
    for n, b in rig.bones.items():
        pb = arm_ev.pose.bones[b.name]
        pose_b = blender_mat_to_m3(rig.arm_world @ pb.matrix)
        out[n] = unity_delta(pose_b, rig.rest_m3[n])
    return out


def bone_frame(rig, d, bone):
    """frame = rotacao_desejada * inv(align)."""
    q = d[bone]
    c = rig.align.get(bone)
    return qmul(q, qconj(c)) if c else q


def frame_to_joints(rig, d):
    hips = bone_frame(rig, d, "Hips")
    spine = rig.spine
    if len(spine) == 1:
        p1 = p2 = bone_frame(rig, d, spine[0])
    else:
        x0 = 2.0 / len(spine)
        f0 = bone_frame(rig, d, spine[0])
        p1 = qmul(hips, qpow(qmul(qconj(hips), f0), 1.0 / x0))
        p2 = bone_frame(rig, d, spine[-1])
    head = bone_frame(rig, d, "Head")
    out = [hips, p1, p2, head]
    for side in ("Left", "Right"):
        arm = qmul(bone_frame(rig, d, side + "Arm"), qconj(SIDE[side]))
        fore = qmul(bone_frame(rig, d, side + "ForeArm"), qconj(SIDE[side]))
        out.extend([arm, fore])
    for side in ("Left", "Right"):
        out.append(bone_frame(rig, d, side + "UpLeg"))
        out.append(bone_frame(rig, d, side + "Leg"))
        out.append(bone_frame(rig, d, side + "Foot"))
    return out


def sample_action(rig, action, fps):
    scene = bpy.context.scene
    if rig.arm.animation_data is None:
        rig.arm.animation_data_create()
    rig.arm.animation_data.action = action
    # Blender 4.4+/5.x: vincular slots quando existirem
    try:
        if action.slots:
            rig.arm.animation_data.action_slot = action.slots[0]
    except AttributeError:
        pass
    f0, f1 = action.frame_range
    scene_fps = scene.render.fps / max(1e-9, scene.render.fps_base)
    duration = (f1 - f0) / scene_fps
    count = max(2, int(round(duration * fps)) + 1)
    frames = []
    for i in range(count):
        t = duration * i / (count - 1)
        fr = f0 + t * scene_fps
        scene.frame_set(int(math.floor(fr)), subframe=fr - math.floor(fr))
        dg = bpy.context.evaluated_depsgraph_get()
        d = delta_quats(rig, dg)
        frames.append(frame_to_joints(rig, d))
    return duration, frames


# ----------------------------------------------------------------------------
# Banco KML1
# ----------------------------------------------------------------------------

def read_bank(path):
    data = open(path, "rb").read()
    off = 0
    magic, total = struct.unpack_from("<Ii", data, off)
    off += 8
    if magic != MAGIC:
        raise ValueError("Banco nao e KML1: " + path)
    clips = {}
    raw = {}
    order = []
    for _ in range(total):
        # ReadString: prefixo 7 bits
        shift = 0
        n = 0
        while True:
            b = data[off]
            off += 1
            n |= (b & 0x7F) << shift
            if not (b & 0x80):
                break
            shift += 7
        name = data[off:off + n].decode("utf-8")
        off += n
        start = off
        (count,) = struct.unpack_from("<i", data, off)
        off += 4
        values = struct.unpack_from("<%dh" % (count * 4 * 14), data, off)
        off += count * 4 * 14 * 2
        raw[name] = (count, data[start:off])
        frames = []
        for i in range(count):
            row = []
            for j in range(14):
                k = (i * 14 + j) * 4
                row.append(tuple(c / 32767.0 for c in values[k:k + 4]))
            frames.append(row)
        clips[name] = frames
        order.append(name)
    if off != len(data):
        raise ValueError("Dados sobrando no banco")
    return order, clips, raw


def write_bank(path, order, clips, raw=None):
    raw = raw or {}
    with open(path, "wb") as f:
        f.write(struct.pack("<Ii", MAGIC, len(order)))
        for name in order:
            raw_bytes = name.encode("utf-8")
            # prefixo de tamanho 7 bits
            n = len(raw_bytes)
            while True:
                b = n & 0x7F
                n >>= 7
                if n:
                    f.write(bytes([b | 0x80]))
                else:
                    f.write(bytes([b]))
                    break
            f.write(raw_bytes)
            entry = raw.get(name)
            if entry and entry[0] == len(clips.get(name, ())):
                # clipe original intacto: preserva os bytes exatamente
                f.write(entry[1])
                continue
            frames = clips[name]
            f.write(struct.pack("<i", len(frames)))
            for row in frames:
                for q in row:
                    q = qnorm(q)
                    f.write(struct.pack("<4h", *[max(-32767, min(32767, int(round(c * 32767)))) for c in q]))


# ----------------------------------------------------------------------------
# Entrada
# ----------------------------------------------------------------------------

def parse_args():
    argv = sys.argv
    argv = argv[argv.index("--") + 1:] if "--" in argv else []
    args = {"fps": 30.0, "actions": None, "model": None, "base": None, "out": None, "only_bank": False}
    i = 0
    while i < len(argv):
        k = argv[i]
        if k == "--only-bank":
            args["only_bank"] = True
            i += 1
            continue
        if i + 1 >= len(argv):
            raise SystemExit("Argumento sem valor: " + k)
        v = argv[i + 1]
        if k == "--fps":
            args["fps"] = float(v)
        elif k == "--actions":
            args["actions"] = [a.strip() for a in v.split(",") if a.strip()]
        else:
            args[k.lstrip("-")] = v
        i += 2
    if not args["out"]:
        raise SystemExit("Informe --out caminho/KaelMoves.bytes")
    return args


def add_to_bank(model, arm, order, clips, actions, fps, raw=None):
    rig = Rig(arm)
    miss = rig.missing()
    if miss:
        raise SystemExit("Ossos ausentes no rig: " + ", ".join(miss))
    for name in actions:
        act = bpy.data.actions.get(name)
        if not act:
            print("AVISO: acao nao encontrada:", name)
            continue
        dur, frames = sample_action(rig, act, fps)
        expect = DURATIONS.get(name)
        if expect and abs(dur - expect) / expect > 0.02:
            print("AVISO: %s dura %.3fs no Blender e %.3fs no jogo (velocidade %.2fx)" % (
                name, dur, expect, expect / dur if dur else 0))
        clips[name] = frames
        if raw is not None:
            raw.pop(name, None)
        if name not in order:
            order.append(name)
        print("CLIP %-10s %3d quadros  %.3fs  no banco=%s" % (name, len(frames), dur, "sim"))


def main():
    args = parse_args()
    if args["model"]:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        path = args["model"]
        if path.lower().endswith((".glb", ".gltf")):
            bpy.ops.import_scene.gltf(filepath=path)
        elif path.lower().endswith(".fbx"):
            bpy.ops.import_scene.fbx(filepath=path)
        else:
            raise SystemExit("Modelo nao suportado: " + path)
    arms = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
    if not arms:
        raise SystemExit("Nenhum armature na cena.")
    arms.sort(key=lambda o: -len(o.data.bones))
    arm = arms[0]
    print("RIG", arm.name, len(arm.data.bones), "ossos")

    order, clips, raw = [], {}, {}
    if args["base"] and os.path.exists(args["base"]):
        order, clips, raw = read_bank(args["base"])
        print("BASE", args["base"], len(order), "clipes")
    if not args["only_bank"]:
        actions = args["actions"] or [a.name for a in bpy.data.actions]
        add_to_bank(args["model"], arm, order, clips, actions, args["fps"], raw)
    write_bank(args["out"], order, clips, raw)
    print("BANCO", args["out"], len(order), "clipes", sum(len(v) for v in clips.values()), "amostras")


if __name__ == "__main__":
    main()
