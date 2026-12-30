"""Clipes do Dragon Ball XV2 (#EAN) -> rotacoes de 14 ossos para KaelMoves.bytes.

Python puro (sem bpy): le o #EAN (esqueleto ESK embutido + animacoes), faz FK com
interpolacao slerp e retargeta as poses para o rig da Lyra/Kael. O resultado e um
dict {osso: quat (x,y,z,w)} no espaco do modelo (+X direita, +Y cima, +Z frente),
o mesmo delta que o export_bank.py calcula para uma pose do Blender.

Retarget: cada osso mapeado copia a orientacao absoluta do osso XV2. As rest poses
sao diferentes (XV2 em T, Lyra em A), entao cada osso ganha um referencial canonico
F = [u, s, u x s] (u = direcao do osso em repouso, s = dica ortogonalizada) e

    Db = C . D . C^-1 . F_xv2 . F_lyra^T

com D = orientacao mundial do osso XV2 na pose (repouso = identidade), C = meia-volta
em Y (XV2: +X esquerda, -Z frente -> nosso espaco: +X direita, +Z frente).
No repouso do XV2 a Lyra fica na T-pose; nas poses ela copia o XV2 (tronco, bracos,
pernas e pe).
"""
import math
import struct

# ---------------------------------------------------------------------------
# Quaternions (x, y, z, w)
# ---------------------------------------------------------------------------

def qmul(a, b):
    ax, ay, az, aw = a
    bx, by, bz, bw = b
    return (aw * bx + ax * bw + ay * bz - az * by,
            aw * by - ax * bz + ay * bw + az * bx,
            aw * bz + ax * by - ay * bx + az * bw,
            aw * bw - ax * bx - ay * by - az * bz)


def qconj(q):
    return (-q[0], -q[1], -q[2], q[3])


def qnorm(q):
    n = math.sqrt(q[0] * q[0] + q[1] * q[1] + q[2] * q[2] + q[3] * q[3]) or 1.0
    return (q[0] / n, q[1] / n, q[2] / n, q[3] / n)


def qdot(a, b):
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2] + a[3] * b[3]


def qrot(q, v):
    x, y, z, w = q
    vx, vy, vz = v
    cx = y * vz - z * vy + w * vx
    cy = z * vx - x * vz + w * vy
    cz = x * vy - y * vx + w * vz
    return (vx + 2 * (y * cz - z * cy), vy + 2 * (z * cx - x * cz), vz + 2 * (x * cy - y * cx))


def qslerp(a, b, t):
    d = qdot(a, b)
    if d < 0.0:
        b = (-b[0], -b[1], -b[2], -b[3])
        d = -d
    if d > 0.9995:
        return qnorm(tuple(a[i] + (b[i] - a[i]) * t for i in range(4)))
    th = math.acos(min(1.0, d))
    s = math.sin(th)
    wa = math.sin((1.0 - t) * th) / s
    wb = math.sin(t * th) / s
    return tuple(wa * a[i] + wb * b[i] for i in range(4))


def qangle(a, b):
    """Angulo (graus) entre duas rotacoes."""
    return math.degrees(2.0 * math.acos(max(-1.0, min(1.0, abs(qdot(a, b))))))


def qfrommat(m):
    m00, m01, m02 = m[0]
    m10, m11, m12 = m[1]
    m20, m21, m22 = m[2]
    tr = m00 + m11 + m22
    if tr > 0:
        s = math.sqrt(tr + 1.0) * 2
        q = ((m21 - m12) / s, (m02 - m20) / s, (m10 - m01) / s, 0.25 * s)
    elif m00 > m11 and m00 > m22:
        s = math.sqrt(1.0 + m00 - m11 - m22) * 2
        q = (0.25 * s, (m01 + m10) / s, (m02 + m20) / s, (m21 - m12) / s)
    elif m11 > m22:
        s = math.sqrt(1.0 + m11 - m00 - m22) * 2
        q = ((m01 + m10) / s, 0.25 * s, (m12 + m21) / s, (m02 - m20) / s)
    else:
        s = math.sqrt(1.0 + m22 - m00 - m11) * 2
        q = ((m02 + m20) / s, (m12 + m21) / s, 0.25 * s, (m10 - m01) / s)
    return qnorm(q)


def mat_from_q(q):
    x, y, z, w = q
    return ((1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)),
            (2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)),
            (2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)))


def mat_mul(a, b):
    return tuple(tuple(sum(a[i][k] * b[k][j] for k in range(3)) for j in range(3)) for i in range(3))


def mat_t(a):
    return tuple(tuple(a[j][i] for j in range(3)) for i in range(3))


def vnorm(v):
    n = math.sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]) or 1.0
    return (v[0] / n, v[1] / n, v[2] / n)


def vsub(a, b):
    return (a[0] - b[0], a[1] - b[1], a[2] - b[2])


def frame(u, hint):
    """Referencial canonico: colunas [u, s, u x s], s = dica perpendicular a u."""
    u = vnorm(u)
    d = hint[0] * u[0] + hint[1] * u[1] + hint[2] * u[2]
    s = vnorm((hint[0] - d * u[0], hint[1] - d * u[1], hint[2] - d * u[2]))
    w = (u[1] * s[2] - u[2] * s[1], u[2] * s[0] - u[0] * s[2], u[0] * s[1] - u[1] * s[0])
    return ((u[0], s[0], w[0]), (u[1], s[1], w[1]), (u[2], s[2], w[2]))


# ---------------------------------------------------------------------------
# #EAN
# ---------------------------------------------------------------------------

def _cstr(d, o):
    e = d.index(b"\0", o)
    return d[o:e].decode("utf-8", "replace")


def _parse_esk(d, base):
    bone_count, flag, idx_off, nm_off, rel_off, abs_off, ik_off, extra_off = struct.unpack_from("<HHIIIIII", d, base)
    bones = []
    for i in range(bone_count):
        parent, child, sibling, ik = struct.unpack_from("<HHHH", d, base + idx_off + i * 8)
        (na,) = struct.unpack_from("<I", d, base + nm_off + i * 4)
        rt = struct.unpack_from("<12f", d, base + rel_off + i * 48)
        bones.append(dict(name=_cstr(d, base + na), parent=parent, child=child, rt=rt))
    return bones


def _parse_anim(d, off):
    unk, idx_size, flt_size, dur, ncnt, noff = struct.unpack_from("<HBBIII", d, off)
    nodes = []
    for i in range(ncnt):
        (na,) = struct.unpack_from("<I", d, off + noff + i * 4)
        nb = off + na
        bone_index, kcnt, koff = struct.unpack_from("<HHI", d, nb)
        kfs = []
        for k in range(kcnt):
            (ka,) = struct.unpack_from("<I", d, nb + koff + k * 4)
            kb = nb + ka
            flag, u0, u1, count, ioff, voff = struct.unpack_from("<BBHIII", d, kb)
            if flag != 1:
                continue  # so rotacoes interessam
            if idx_size == 0:
                frames = struct.unpack_from("<%dB" % count, d, kb + ioff)
            else:
                frames = struct.unpack_from("<%dH" % count, d, kb + ioff)
            step = 8 if flt_size == 1 else 16
            fmt = "<4e" if flt_size == 1 else "<4f"
            vals = [struct.unpack_from(fmt, d, kb + voff + j * step) for j in range(count)]
            kfs.append(dict(flag=flag, frames=frames, vals=vals))
        nodes.append(dict(bone=bone_index, kfs=kfs))
    return dict(dur=dur, nodes=nodes, flt=flt_size, idx=idx_size)


def parse_ean(path):
    d = open(path, "rb").read()
    if d[0:4] != b"#EAN":
        raise ValueError("Nao e #EAN: " + path)
    unk0, typ, unk1, ncount, sk_off, an_off, nm_off = struct.unpack_from("<IBBHIII", d, 0x0C)
    offs = struct.unpack_from("<%dI" % ncount, d, an_off)
    names_o = struct.unpack_from("<%dI" % ncount, d, nm_off)
    names = [_cstr(d, o) for o in names_o]
    anims = {}
    for nm, o in zip(names, offs):
        anims[nm] = _parse_anim(d, o)
    bones = _parse_esk(d, sk_off)
    return dict(bones=bones, anims=anims, names=names)


def _sample(kf, f):
    fr = kf["frames"]
    vals = kf["vals"]
    if f <= fr[0]:
        return vals[0]
    if f >= fr[-1]:
        return vals[-1]
    lo, hi = 0, len(fr) - 1
    while hi - lo > 1:
        mid = (lo + hi) // 2
        if fr[mid] <= f:
            lo = mid
        else:
            hi = mid
    span = fr[hi] - fr[lo]
    t = (f - fr[lo]) / span if span else 0.0
    return qslerp(qnorm(vals[lo]), qnorm(vals[hi]), t)


class Source:
    """Arquivo #EAN: esqueleto, repouso e amostragem das animacoes."""

    def __init__(self, path):
        e = parse_ean(path)
        self.bones = e["bones"]
        self.anims = e["anims"]
        self.names = e["names"]
        self.index = {b["name"]: i for i, b in enumerate(self.bones)}
        self.parent = [b["parent"] if b["parent"] < len(self.bones) else -1 for b in self.bones]
        self.rest_pos = [None] * len(self.bones)
        self.rest_q = [None] * len(self.bones)
        for i in range(len(self.bones)):
            self._rest(i)
        self._tracks = {}

    def _rest(self, i):
        if self.rest_pos[i] is None:
            rt = self.bones[i]["rt"]
            lp = (rt[0], rt[1], rt[2])
            lq = qnorm((rt[4], rt[5], rt[6], rt[7]))
            par = self.parent[i]
            if par < 0:
                self.rest_pos[i], self.rest_q[i] = lp, lq
            else:
                self._rest(par)
                self.rest_pos[i] = tuple(a + b for a, b in zip(self.rest_pos[par], qrot(self.rest_q[par], lp)))
                self.rest_q[i] = qmul(self.rest_q[par], lq)
        return self.rest_pos[i]

    def rest_dir(self, bone, child):
        return vnorm(vsub(self.rest_pos[self.index[child]], self.rest_pos[self.index[bone]]))

    def _anim_tracks(self, name):
        if name not in self._tracks:
            an = self.anims[name]
            tr = {}
            for nd in an["nodes"]:
                for kf in nd["kfs"]:
                    tr[nd["bone"]] = kf
            self._tracks[name] = (tr, an["dur"])
        return self._tracks[name]

    def world_quats(self, name, f, need=None):
        """Orientacoes mundiais (quats) dos ossos em need (e ancestrais) no quadro f."""
        tr, dur = self._anim_tracks(name)
        bones = self.bones
        cache = {}

        def W(i):
            q = cache.get(i)
            if q is not None:
                return q
            par = self.parent[i]
            pq = W(par) if par >= 0 else (0.0, 0.0, 0.0, 1.0)
            kf = tr.get(i)
            if kf is not None:
                lq = qnorm(_sample(kf, f))
            else:
                rt = bones[i]["rt"]
                lq = qnorm((rt[4], rt[5], rt[6], rt[7]))
            q = qmul(pq, lq) if par >= 0 else lq
            cache[i] = q
            return q

        for i in (need if need is not None else range(len(bones))):
            W(i)
        return cache


# ---------------------------------------------------------------------------
# Retarget XV2 -> Lyra/Kael
# ---------------------------------------------------------------------------

FWD = (0.0, 0.0, 1.0)
UP = (0.0, 1.0, 0.0)

# (osso Lyra/Kael, osso XV2, filho XV2 que define a direcao do osso, dica)
BIND = [
    ("Hips", "b_C_Pelvis", "b_C_Spine1", FWD),
    ("Spine", "b_C_Spine1", "b_C_Spine2", FWD),
    ("Chest", "b_C_Chest", "b_C_Neck1", FWD),
    ("Head", "b_C_Head", "f_C_FaceRoot", FWD),
    ("LeftArm", "b_L_Arm1", "b_L_Arm2", FWD),
    ("LeftForeArm", "b_L_Arm2", "b_L_Hand", FWD),
    ("RightArm", "b_R_Arm1", "b_R_Arm2", FWD),
    ("RightForeArm", "b_R_Arm2", "b_R_Hand", FWD),
    ("LeftUpLeg", "b_L_Leg1", "b_L_Leg2", FWD),
    ("LeftLeg", "b_L_Leg2", "b_L_Foot", FWD),
    ("LeftFoot", "b_L_Foot", "b_L_Toe", UP),
    ("RightUpLeg", "b_R_Leg1", "b_R_Leg2", FWD),
    ("RightLeg", "b_R_Leg2", "b_R_Foot", FWD),
    ("RightFoot", "b_R_Foot", "b_R_Toe", UP),
]

BONE_ORDER = [b[0] for b in BIND]
LEG_BONES = ["Hips", "LeftUpLeg", "LeftLeg", "LeftFoot", "RightUpLeg", "RightLeg", "RightFoot"]

# Direcoes de repouso da Lyra (A-pose) no espaco do modelo: fallback sem Blender.
LYRA_DIRS = {
    "Hips": (0.0, 1.0, 0.0), "Spine": (0.0, 1.0, 0.0), "Chest": (0.0, 1.0, 0.0), "Head": (0.0, 1.0, 0.0),
    "LeftArm": (-0.679, -0.734, 0.0), "LeftForeArm": (-0.138, -0.174, 0.012),
    "RightArm": (0.679, -0.734, 0.0), "RightForeArm": (0.138, -0.174, 0.012),
    "LeftUpLeg": (-0.203, -0.979, 0.0), "LeftLeg": (-0.1167, -0.9932, 0.0), "LeftFoot": (0.0, 0.0, 1.0),
    "RightUpLeg": (0.203, -0.979, 0.0), "RightLeg": (0.1167, -0.9932, 0.0), "RightFoot": (0.0, 0.0, 1.0),
}

# Ligacoes usadas para tirar as direcoes de repouso do rig real da Lyra (rest_pos em
# espaco do modelo); os pes apontam para os dedos, que em repouso e +Z.
LYRA_REST_LINKS = {
    "Hips": ("Hips", "Spine"), "Spine": ("Spine", "Chest"), "Chest": ("Chest", "Neck"), "Head": ("Neck", "Head"),
    "LeftArm": ("LeftArm", "LeftForeArm"), "LeftForeArm": ("LeftForeArm", "LeftHand"),
    "RightArm": ("RightArm", "RightForeArm"), "RightForeArm": ("RightForeArm", "RightHand"),
    "LeftUpLeg": ("LeftUpLeg", "LeftLeg"), "LeftLeg": ("LeftLeg", "LeftFoot"),
    "RightUpLeg": ("RightUpLeg", "RightLeg"), "RightLeg": ("RightLeg", "RightFoot"),
}


def lyra_dirs_from_rest_pos(rest_pos):
    dirs = {}
    for bone in BONE_ORDER:
        if bone in LYRA_REST_LINKS:
            a, b = LYRA_REST_LINKS[bone]
            dirs[bone] = vnorm(vsub(rest_pos[b], rest_pos[a]))
        else:
            dirs[bone] = (0.0, 0.0, 1.0)
    return dirs


def cv(v):
    """Vetor XV2 (nativo) -> espaco do modelo (rotacao de 180 graus em Y)."""
    return (-v[0], v[1], -v[2])


def cm(q):
    """Quat XV2 (nativo) -> espaco do modelo."""
    return (-q[0], q[1], -q[2], q[3])


class Retarget:
    """Converte poses de um Source para os deltas dos 14 ossos do banco."""

    def __init__(self, src, lyra_dirs=None):
        self.src = src
        dirs = dict(LYRA_DIRS)
        dirs.update(lyra_dirs or {})
        self.bind = []
        need = set()
        for bone, xb, xc, hint in BIND:
            i = src.index[xb]
            ux = cv(src.rest_dir(xb, xc))
            Fx = frame(ux, hint)
            Fl = frame(dirs[bone], hint)
            self.bind.append((bone, i, mat_mul(Fx, mat_t(Fl))))
            k = i
            while k >= 0 and k not in need:
                need.add(k)
                k = src.parent[k]
        self.need = sorted(need)

    def pose(self, anim, f):
        wq = self.src.world_quats(anim, f, self.need)
        out = {}
        for bone, i, Q in self.bind:
            out[bone] = qfrommat(mat_mul(mat_from_q(cm(wq[i])), Q))
        return out

    def clip(self, clip, dur, fps=100.0):
        """Amostra o clipe nas taxas do banco (count = round(dur*fps)+1)."""
        n = max(2, int(round(dur * fps)) + 1)
        legs = clip.get("legs")
        frames = []
        for k in range(n):
            u = k / (n - 1)
            p = self.pose(clip["src"], clip_src_frame(self.src, clip, u))
            if legs:
                # pernas (e quadril) vem de outra animacao: ex. guarda de um pe so
                q = self.pose(legs["src"], clip_src_frame(self.src, legs, u))
                for bone in LEG_BONES:
                    p[bone] = q[bone]
            frames.append(p)
        return frames


def clip_src_frame(src, clip, u):
    """Tempo normalizado do jogo (0..1) -> quadro (fracionario) da animacao XV2."""
    if clip.get("loop"):
        s0, length = clip["win"]
        dur = src.anims[clip["src"]]["dur"]
        f = s0 + u * length
        return f % dur if dur else f
    anc = clip["map"]
    if u <= anc[0][0]:
        return anc[0][1]
    if u >= anc[-1][0]:
        return anc[-1][1]
    for (u0, f0), (u1, f1) in zip(anc, anc[1:]):
        if u <= u1:
            t = (u - u0) / (u1 - u0) if u1 > u0 else 0.0
            return f0 + (f1 - f0) * t
    return anc[-1][1]


def clip_info(src, clip, dur):
    """Duracao de origem (s) do trecho usado e fator de velocidade."""
    if clip.get("loop"):
        s0, length = clip["win"]
        a, b = s0, s0 + length
    else:
        a, b = clip["map"][0][1], clip["map"][-1][1]
    sdur = (b - a) / 60.0
    return dict(a=a, b=b, src_dur=sdur, dur=dur, speed=sdur / dur if dur else 0.0)


def loop_seam(src, clip):
    """Diferenca (graus, max por osso e media) entre o primeiro e o ultimo quadro."""
    rt = Retarget(src)
    fr = rt.clip(clip, 1.0)
    a, b = fr[0], fr[-1]
    ang = [qangle(a[k], b[k]) for k in BONE_ORDER]
    return max(ang), sum(ang) / len(ang)


def find_loop(src, anim, length, top=6):
    """Melhores janelas [s0, s0+length] com emenda continua (pose inicio = pose fim)."""
    rt = Retarget(src)
    dur = src.anims[anim]["dur"]
    res = []
    for s0 in range(0, max(0, dur - length) + 1):
        a = rt.pose(anim, s0)
        b = rt.pose(anim, s0 + length)
        ang = [qangle(a[k], b[k]) for k in BONE_ORDER]
        res.append((max(ang), sum(ang) / len(ang), s0))
    res.sort()
    return res[:top]


# ---------------------------------------------------------------------------
# Clipes do jogo (nome do banco -> animacao XV2)
# ---------------------------------------------------------------------------
# - "loop": janela [inicio, inicio+comprimento] em quadros de 60 fps, emenda continua.
# - "map": [(u, quadro), ...] com u = tempo normalizado do jogo; o pico do golpe
#   fica em u = Windup/Duracao de Moves.cs (inicio da janela ativa).
# - Ids fora do banco (hurt, transform...) usam animacao procedural do MotionData.

CLIPS = {
    "idle": {"src": "VTO_BAS_STAND", "loop": True, "win": (96, 150)},
    "walk": {"src": "GOK_BAS_WALK", "loop": True, "win": (0, 70)},
    "run": {"src": "VTO_BAS_RUN", "loop": True, "win": (0, 30)},
    "fly": {"src": "VTO_BAS_BUKUU_F_S", "loop": True, "win": (0, 40)},
    # KAMAE ergue o joelho direito (um pe so); tronco/bracos vem dela, pernas do idle.
    "block": {"src": "VTO_GRD_KAMAE", "loop": True, "win": (65, 18),
              "legs": {"src": "VTO_BAS_STAND", "loop": True, "win": (96, 150)}},
    "dash": {"src": "VTO_BAS_BOOST_F_00", "map": [(0.0, 0.0), (1.0, 23.0)]},
    "light1": {"src": "VTO_ATC_002", "map": [(0.0, 0.0), (0.297, 10.0), (1.0, 41.0)]},
    "light2": {"src": "VTO_ATC_001", "map": [(0.0, 0.0), (0.278, 23.0), (1.0, 50.0)]},
    "light3": {"src": "VTO_ATC_004", "map": [(0.0, 0.0), (0.310, 13.0), (1.0, 45.0)]},
    "light4": {"src": "VTO_ATC_008", "map": [(0.0, 0.0), (0.270, 19.0), (1.0, 65.0)]},
    "heavy": {"src": "VTO_ATC_005", "map": [(0.0, 0.0), (0.404, 19.0), (1.0, 57.0)]},
    "counter": {"src": "VTO_ATC_011", "map": [(0.0, 0.0), (0.130, 6.0), (1.0, 50.0)]},
    "blast": {"src": "VTO_ATC_SHOT_N", "map": [(0.0, 0.0), (0.357, 14.0), (1.0, 40.0)]},
    "special": {"src": "VTO_ATC_SHOT_N", "map": [(0.0, 0.0), (0.298, 14.0), (0.60, 18.0), (0.787, 25.0), (1.0, 40.0)]},
    "air1": {"src": "VTO_ATC_019", "map": [(0.0, 0.0), (0.286, 22.0), (1.0, 60.0)]},
    "air2": {"src": "VTO_ATC_012", "map": [(0.0, 0.0), (0.282, 22.0), (1.0, 52.0)]},
    "air3": {"src": "VTO_ATC_015", "map": [(0.0, 0.0), (0.258, 16.0), (1.0, 49.0)]},
}


def clip_frames(src, clip, dur, fps=100.0, lyra_dirs=None):
    return Retarget(src, lyra_dirs).clip(clip, dur, fps)


if __name__ == "__main__":
    import sys
    import os
    path = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "source", "xv2", "SYF.ean")
    src = Source(path)
    print("EAN:", path, "| ossos", len(src.bones), "| animacoes", len(src.names))
    for name, clip in CLIPS.items():
        info = clip_info(src, clip, 1.0)
        seam = loop_seam(src, clip) if clip.get("loop") else None
        print("%-8s <- %-20s quadros %5.1f..%5.1f (%.2fs @60fps)%s" % (
            name, clip["src"], info["a"], info["b"], info["src_dur"],
            "  emenda max %.1f avg %.1f" % seam if seam else ""))
    if len(sys.argv) > 2 and sys.argv[2] == "loops":
        for name, L in (("idle", 120), ("block", 18), ("walk", 70), ("run", 30)):
            print("loop", name, L, ["%.1f/%.1f@%d" % r for r in find_loop(src, CLIPS[name]["src"], L)])
