"""Autoria dos clipes de luta da Lyra (light1..4, heavy) em poses de espaco de modelo.

Roda dentro do Blender aberto (via Tools/blender-link/bl.py), com a Lyra carregada:
  import importlib, sys; sys.path.insert(0, r"D:/GRAND FIGHT/jogo versao inicial/My project (5)/Tools/anim")
  import author_clips as ac; arm = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"][0]
  ac.build(arm, list(ac.CLIPS))      # regrava as Actions (recarregue o modulo apos editar)
  ac.render("light1", 4, "D:/.../light1_hit.png", view=0)
Depois salve o .blend e exporte em lote com export_bank.cmd --fps 100.

Convencao das direcoes (espaco do modelo Unity): +X = direita da personagem,
+Y = cima, +Z = frente (personagem olha para +Z). Cada direcao e "para onde o
osso aponta" no espaco do modelo; o script compensa a rotacao de quadril/tronco.
Angulos hips_*/twist/lean/side/head_* em graus:
  hips_yaw / twist: giro em torno de Y (+ = vira para a direita / ombro esq. a frente)
  hips_lean / lean: inclinacao para frente (+) ou tras (-)
  side: inclinacao lateral (+ = topo do tronco para a esquerda)
  head_*: offset da cabeca em relacao ao peito.
"""
import bpy, sys, os, math
from mathutils import Matrix, Vector

ROOT = r"D:/GRAND FIGHT/jogo versao inicial/My project (5)"
if ROOT + "/Tools/anim" not in sys.path:
    sys.path.insert(0, ROOT + "/Tools/anim")
import export_bank as eb

FPS = 30.0
M4 = Matrix(((-1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))
M4T = M4.transposed()

BONES = ["Hips", "Spine", "Chest", "Head", "LeftArm", "LeftForeArm", "RightArm", "RightForeArm",
         "LeftUpLeg", "LeftLeg", "LeftFoot", "RightUpLeg", "RightLeg", "RightFoot"]


def rx(d): return eb.qaxis((1, 0, 0), d)
def ry(d): return eb.qaxis((0, 1, 0), d)
def rz(d): return eb.qaxis((0, 0, 1), d)


def mul(*qs):
    out = (0.0, 0.0, 0.0, 1.0)
    for q in qs:
        out = eb.qmul(out, q)
    return out


def q_to_mat4(q):
    x, y, z, w = q
    return Matrix((
        (1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w), 0),
        (2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w), 0),
        (2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y), 0),
        (0, 0, 0, 1),
    ))


def slerp(a, b, t):
    a = eb.qnorm(a)
    b = eb.qnorm(b)
    d = sum(x * y for x, y in zip(a, b))
    if d < 0:
        b = tuple(-c for c in b)
        d = -d
    if d > 0.9995:
        return eb.qnorm(tuple(a[i] + (b[i] - a[i]) * t for i in range(4)))
    th = math.acos(max(-1.0, min(1.0, d)))
    s = math.sin(th)
    wa = math.sin((1 - t) * th) / s
    wb = math.sin(t * th) / s
    return tuple(a[i] * wa + b[i] * wb for i in range(4))


def mix(pa, pb, t):
    return {k: slerp(pa[k], pb[k], t) for k in pa}


class Kit:
    def __init__(self, arm):
        self.rig = eb.Rig(arm)
        rp = self.rig.rest_pos
        V = Vector

        def nd(a, b):
            return (V(rp[b]) - V(rp[a])).normalized()

        self.rest = {
            "l_arm": nd("LeftArm", "LeftForeArm"), "l_fore": nd("LeftForeArm", "LeftHand"),
            "r_arm": nd("RightArm", "RightForeArm"), "r_fore": nd("RightForeArm", "RightHand"),
            "l_thigh": nd("LeftUpLeg", "LeftLeg"), "l_shin": nd("LeftLeg", "LeftFoot"),
            "r_thigh": nd("RightUpLeg", "RightLeg"), "r_shin": nd("RightLeg", "RightFoot"),
        }

        # Os ossos do rig apontam todos para cima; para o pe o alvo e a direcao
        # dos dedos, que em repouso e +Z (para frente).
        self.rest["l_foot"] = Vector((0.0, 0.0, 1.0))
        self.rest["r_foot"] = Vector((0.0, 0.0, 1.0))

    def _limb(self, parent_q, rest_dir, target, roll=0.0):
        t = Vector(target).normalized()
        local_t = eb.qrotate(eb.qconj(parent_q), tuple(t))
        q = eb.from_to_rotation(tuple(rest_dir), tuple(local_t))
        if roll:
            q = eb.qmul(eb.qaxis(tuple(local_t), roll), q)
        return eb.qmul(parent_q, q)

    def make(self, p):
        hips = mul(ry(p["hips_yaw"]), rx(p["hips_lean"]), rz(p["hips_side"]))
        tw, ln, sd = p["twist"], p["lean"], p["side"]
        spine = mul(hips, ry(tw * 0.45), rx(ln * 0.45), rz(sd * 0.45))
        chest = mul(hips, ry(tw), rx(ln), rz(sd))
        head = mul(chest, ry(p["head_yaw"]), rx(p["head_lean"]), rz(p["head_side"]))
        l_arm = self._limb(chest, self.rest["l_arm"], p["l_arm"], p["l_roll"])
        l_fore = self._limb(chest, self.rest["l_fore"], p["l_fore"], p["l_froll"])
        r_arm = self._limb(chest, self.rest["r_arm"], p["r_arm"], p["r_roll"])
        r_fore = self._limb(chest, self.rest["r_fore"], p["r_fore"], p["r_froll"])
        l_thigh = self._limb(hips, self.rest["l_thigh"], p["l_thigh"])
        l_shin = self._limb(hips, self.rest["l_shin"], p["l_shin"])
        r_thigh = self._limb(hips, self.rest["r_thigh"], p["r_thigh"])
        r_shin = self._limb(hips, self.rest["r_shin"], p["r_shin"])
        l_foot = (0.0, 0.0, 0.0, 1.0) if p["l_foot"] is None else \
            eb.from_to_rotation(tuple(self.rest["l_foot"]), tuple(Vector(p["l_foot"]).normalized()))
        r_foot = (0.0, 0.0, 0.0, 1.0) if p["r_foot"] is None else \
            eb.from_to_rotation(tuple(self.rest["r_foot"]), tuple(Vector(p["r_foot"]).normalized()))
        return {"Hips": hips, "Spine": spine, "Chest": chest, "Head": head,
                "LeftArm": l_arm, "LeftForeArm": l_fore, "RightArm": r_arm, "RightForeArm": r_fore,
                "LeftUpLeg": l_thigh, "LeftLeg": l_shin, "LeftFoot": l_foot,
                "RightUpLeg": r_thigh, "RightLeg": r_shin, "RightFoot": r_foot}


def fk(kit, d):
    rp = kit.rig.rest_pos
    V = Vector

    def rot(q, a, b):
        return V(eb.qrotate(q, tuple(V(rp[b]) - V(rp[a]))))

    out = {"Hips": V(rp["Hips"])}
    out["Spine"] = out["Hips"] + rot(d["Hips"], "Hips", "Spine")
    out["Chest"] = out["Spine"] + rot(d["Spine"], "Spine", "Chest")
    out["Head"] = out["Chest"] + rot(d["Chest"], "Chest", "Head")
    for s in ("Left", "Right"):
        out[s + "Arm"] = out["Chest"] + rot(d["Chest"], "Chest", s + "Arm")
        out[s + "ForeArm"] = out[s + "Arm"] + rot(d[s + "Arm"], s + "Arm", s + "ForeArm")
        out[s + "Hand"] = out[s + "ForeArm"] + rot(d[s + "ForeArm"], s + "ForeArm", s + "Hand")
        out[s + "UpLeg"] = out["Hips"] + rot(d["Hips"], "Hips", s + "UpLeg")
        out[s + "Leg"] = out[s + "UpLeg"] + rot(d[s + "UpLeg"], s + "UpLeg", s + "Leg")
        out[s + "Foot"] = out[s + "Leg"] + rot(d[s + "Leg"], s + "Leg", s + "Foot")
    return out


# ---------------------------------------------------------------------------
# Poses (parametros). Direcoes = para onde o osso aponta, espaco do modelo.
# ---------------------------------------------------------------------------
POSES = {}


def legs(aF, bF, aR, bR, l_out=10.0, r_out=22.0):
    """Pernas por angulos (graus, + = para frente a partir da vertical).
    aF/aR = coxa (esq/dir), bF/bR = canela (esq/dir; negativo = joelho a frente
    do pe, joelho dobrado). l_out/r_out = ponta do pe virada para fora."""
    af, bf, ar, br = map(math.radians, (aF, bF, aR, bR))
    lo, ro = math.radians(l_out), math.radians(r_out)
    return dict(
        l_thigh=(-0.13, -math.cos(af), math.sin(af)),
        l_shin=(-0.03, -math.cos(bf), math.sin(bf)),
        r_thigh=(0.21, -math.cos(ar), math.sin(ar)),
        r_shin=(0.07, -math.cos(br), math.sin(br)),
        l_foot=(-math.sin(lo), 0.0, math.cos(lo)) if l_out else None,
        r_foot=(math.sin(ro), 0.0, math.cos(ro)) if r_out else None,
    )


POSES["GUARD"] = dict(
    hips_yaw=14, hips_lean=4, hips_side=0,
    twist=10, lean=6, side=0,
    head_yaw=-19, head_lean=2, head_side=0,
    l_arm=(-0.22, -0.80, 0.48), l_fore=(-0.05, 0.68, 0.73), l_roll=0, l_froll=0,
    r_arm=(0.20, -0.85, 0.45), r_fore=(-0.36, 0.78, 0.50), r_roll=0, r_froll=0,
    **legs(30, -8, -18, -16),
)

# ---------- light1: jab de esquerda ----------
POSES["L1_COIL"] = dict(POSES["GUARD"], **dict(
    hips_yaw=15, twist=13, lean=7, head_yaw=-22,
    l_arm=(-0.17, -0.55, 0.82), l_fore=(-0.05, 0.05, 0.99),
    r_fore=(-0.32, 0.80, 0.50),
    **legs(31, -9, -19, -17),
))
POSES["L1_HIT"] = dict(POSES["GUARD"], **dict(
    hips_yaw=19, hips_lean=6, twist=14, lean=11,
    head_yaw=-27, head_lean=4,
    l_arm=(0.12, -0.04, 0.99), l_fore=(0.22, 0.0, 0.975),
    r_arm=(0.20, -0.86, 0.44), r_fore=(-0.36, 0.80, 0.47),
    **legs(33, -10, -24, -12),
))
POSES["L1_HIT2"] = dict(POSES["L1_HIT"], **dict(
    hips_yaw=20, twist=15, lean=12, head_yaw=-29,
    l_arm=(0.15, -0.03, 0.988), l_fore=(0.26, 0.0, 0.965),
))

# ---------- light2: cruzado de direita ----------
POSES["L2_COIL"] = dict(POSES["GUARD"], **dict(
    hips_yaw=18, hips_lean=4, twist=16, lean=5, head_yaw=-26,
    l_arm=(-0.26, -0.80, 0.54), l_fore=(-0.12, 0.62, 0.78),
    r_arm=(0.22, -0.82, 0.52), r_fore=(-0.42, 0.80, 0.44),
    **legs(27, -6, -21, -19),
))
POSES["L2_HIT"] = dict(POSES["GUARD"], **dict(
    hips_yaw=-12, hips_lean=8, twist=-6, lean=13, side=0,
    head_yaw=20, head_lean=4,
    l_arm=(-0.20, -0.88, 0.42), l_fore=(-0.22, 0.70, 0.68),
    r_arm=(-0.16, -0.03, 0.985), r_fore=(-0.26, 0.0, 0.965),
    **dict(legs(34, -11, -27, -8), r_foot=(0.20, -0.80, 0.56)),
))
POSES["L2_HIT2"] = dict(POSES["L2_HIT"], **dict(
    hips_yaw=-14, twist=-8, lean=14, head_yaw=22,
    r_arm=(-0.18, -0.03, 0.983), r_fore=(-0.30, 0.0, 0.955),
    r_foot=(0.20, -0.76, 0.62),
))

# ---------- light3: gancho de esquerda ----------
POSES["L3_LOAD"] = dict(POSES["GUARD"], **dict(
    hips_yaw=10, hips_lean=4, twist=4, lean=6, head_yaw=-14,
    l_arm=(-0.82, -0.20, -0.53), l_fore=(0.10, 0.72, 0.68),
    r_arm=(0.20, -0.85, 0.45), r_fore=(-0.36, 0.78, 0.50),
    **legs(33, -10, -20, -18),
))
POSES["L3_HIT"] = dict(POSES["GUARD"], **dict(
    hips_yaw=24, hips_lean=6, twist=22, lean=8, side=-4,
    head_yaw=-32, head_lean=4,
    l_arm=(-0.42, 0.02, 0.91), l_fore=(0.78, 0.35, 0.52),
    r_arm=(0.20, -0.86, 0.44), r_fore=(-0.34, 0.80, 0.49),
    **dict(legs(31, -8, -20, -14), r_foot=(0.18, -0.82, 0.54)),
))
POSES["L3_HIT2"] = dict(POSES["L3_HIT"], **dict(
    hips_yaw=26, twist=26, lean=9, head_yaw=-36,
    l_arm=(-0.36, 0.03, 0.93), l_fore=(0.88, 0.32, 0.35),
))

# ---------- light4: chute rodado de direita (finalizador) ----------
POSES["L4_CHAMBER_A"] = dict(POSES["GUARD"], **dict(
    hips_yaw=20, hips_lean=4, twist=12, lean=6, side=0,
    head_yaw=-24, head_lean=2,
    l_arm=(-0.25, -0.70, 0.67), l_fore=(-0.15, 0.55, 0.82),
    r_arm=(0.50, -0.70, -0.50), r_fore=(0.45, -0.45, -0.77),
    **dict(legs(28, -10, 0, 0), r_thigh=(0.42, -0.05, 0.90), r_shin=(0.35, -0.75, -0.56),
           r_foot=(0.30, -0.80, -0.52)),
))
POSES["L4_CHAMBER_B"] = dict(POSES["GUARD"], **dict(
    hips_yaw=0, hips_lean=2, twist=-2, lean=2, side=2,
    head_yaw=2, head_lean=2,
    l_arm=(-0.25, -0.60, 0.76), l_fore=(-0.15, 0.40, 0.90),
    r_arm=(0.40, -0.75, -0.52), r_fore=(0.25, -0.55, -0.80),
    **dict(legs(26, -8, 0, 0), r_thigh=(0.30, -0.10, 0.95), r_shin=(0.55, -0.80, -0.22),
           r_foot=(0.45, -0.75, -0.48)),
))
POSES["L4_HIT"] = dict(POSES["GUARD"], **dict(
    hips_yaw=-22, hips_lean=-2, twist=-18, lean=-6, side=12,
    head_yaw=34, head_lean=0, head_side=-6,
    l_arm=(-0.58, -0.58, -0.57), l_fore=(-0.40, -0.80, -0.45),
    r_arm=(0.28, -0.50, 0.82), r_fore=(0.05, 0.25, 0.97),
    **dict(legs(22, -6, 0, 0), r_thigh=(0.10, 0.22, 0.97), r_shin=(-0.40, 0.34, 0.85),
           r_foot=(-0.30, 0.30, 0.90)),
))
POSES["L4_HIT2"] = dict(POSES["L4_HIT"], **dict(
    hips_yaw=-30, twist=-22, side=14, head_yaw=42,
    l_arm=(-0.70, -0.45, -0.55),
    r_arm=(0.20, -0.55, 0.81),
    r_thigh=(0.02, 0.30, 0.95), r_shin=(-0.62, 0.36, 0.70),
    r_foot=(-0.55, 0.32, 0.77),
))
POSES["L4_RETRACT"] = dict(POSES["GUARD"], **dict(
    hips_yaw=-8, hips_lean=2, twist=-4, lean=4, side=4,
    head_yaw=8, head_lean=2, head_side=0,
    l_arm=(-0.35, -0.70, 0.62), l_fore=(-0.20, 0.50, 0.84),
    r_arm=(0.35, -0.75, 0.56), r_fore=(0.10, 0.40, 0.91),
    **dict(legs(26, -8, 0, 0), r_thigh=(0.35, -0.05, 0.93), r_shin=(0.25, -0.85, -0.46),
           r_foot=(0.30, -0.75, -0.55)),
))
POSES["L4_LAND"] = dict(POSES["GUARD"], **dict(
    hips_yaw=6, hips_lean=5, twist=6, lean=6, side=0,
    head_yaw=-10,
    l_arm=(-0.28, -0.78, 0.56), l_fore=(-0.10, 0.60, 0.79),
    r_arm=(0.24, -0.83, 0.50), r_fore=(-0.34, 0.76, 0.55),
    **legs(26, -10, -14, -18),
))

# ---------- heavy: martelo descendente de direita (carregado) ----------
POSES["H_LOAD1"] = dict(POSES["GUARD"], **dict(
    hips_yaw=24, hips_lean=6, twist=18, lean=8, side=-3,
    head_yaw=-30, head_lean=2,
    l_arm=(-0.20, -0.45, 0.87), l_fore=(-0.08, 0.30, 0.95),
    r_arm=(0.40, 0.62, -0.68), r_fore=(0.30, 0.80, -0.52),
    **legs(36, -14, -22, -26),
))
POSES["H_LOAD2"] = dict(POSES["H_LOAD1"], **dict(
    hips_yaw=28, hips_lean=8, twist=22, lean=10, side=-4,
    head_yaw=-34,
    l_arm=(-0.18, -0.40, 0.90), l_fore=(-0.05, 0.25, 0.97),
    r_arm=(0.42, 0.66, -0.62), r_fore=(0.34, 0.84, -0.42),
    **legs(38, -16, -24, -28),
))
POSES["H_RELEASE"] = dict(POSES["GUARD"], **dict(
    hips_yaw=6, hips_lean=8, twist=2, lean=12, side=0,
    head_yaw=-6, head_lean=4,
    l_arm=(-0.22, -0.60, 0.77), l_fore=(-0.15, 0.50, 0.85),
    r_arm=(0.30, 0.55, 0.78), r_fore=(0.15, 0.35, 0.92),
    **dict(legs(36, -12, -25, -18), r_foot=(0.18, -0.84, 0.51)),
))
POSES["H_HIT"] = dict(POSES["GUARD"], **dict(
    hips_yaw=-20, hips_lean=12, twist=-16, lean=20, side=0,
    head_yaw=30, head_lean=6,
    l_arm=(-0.45, -0.75, -0.48), l_fore=(-0.25, 0.45, 0.86),
    r_arm=(-0.30, -0.48, 0.83), r_fore=(-0.34, -0.55, 0.76),
    **dict(legs(36, -14, -30, -8), r_foot=(0.16, -0.76, 0.63)),
))
POSES["H_HIT2"] = dict(POSES["H_HIT"], **dict(
    hips_yaw=-22, twist=-18, lean=21,
    r_arm=(-0.32, -0.52, 0.79), r_fore=(-0.36, -0.60, 0.72),
))

# ---------------------------------------------------------------------------
# Clipes: duration (s) + chaves (t, pose) | (t, (poseA, poseB, f)) mistura.
# O primeiro e o ultimo quadro sao sempre GUARD para encadear combos.
# ---------------------------------------------------------------------------
CLIPS = {
    "light1": (0.37, [
        (0.0, "GUARD"), (0.065, "L1_COIL"), (0.11, "L1_HIT"), (0.155, "L1_HIT2"),
        (0.22, ("L1_HIT2", "GUARD", 0.5)), (0.285, ("L1_HIT2", "GUARD", 0.9)), (0.37, "GUARD"),
    ]),
    "light2": (0.36, [
        (0.0, "GUARD"), (0.05, "L2_COIL"), (0.10, "L2_HIT"), (0.145, "L2_HIT2"),
        (0.205, ("L2_HIT2", "GUARD", 0.55)), (0.27, ("L2_HIT2", "GUARD", 0.9)), (0.36, "GUARD"),
    ]),
    "light3": (0.42, [
        (0.0, "GUARD"), (0.06, "L3_LOAD"), (0.13, "L3_HIT"), (0.175, "L3_HIT2"),
        (0.24, ("L3_HIT2", "GUARD", 0.5)), (0.315, ("L3_HIT2", "GUARD", 0.9)), (0.42, "GUARD"),
    ]),
    "light4": (0.63, [
        (0.0, "GUARD"), (0.085, "L4_CHAMBER_A"), (0.135, "L4_CHAMBER_B"),
        (0.17, "L4_HIT"), (0.21, "L4_HIT2"), (0.30, "L4_RETRACT"), (0.385, "L4_LAND"),
        (0.50, ("L4_LAND", "GUARD", 0.6)), (0.63, "GUARD"),
    ]),
    "heavy": (0.89, [
        (0.0, "GUARD"), (0.15, "H_LOAD1"), (0.30, "H_LOAD2"), (0.355, "H_RELEASE"),
        (0.41, "H_HIT"), (0.47, "H_HIT2"), (0.60, ("H_HIT2", "GUARD", 0.45)),
        (0.75, ("H_HIT2", "GUARD", 0.88)), (0.89, "GUARD"),
    ]),
}


# ---------------------------------------------------------------------------
def _action(arm, name):
    if arm.animation_data is None:
        arm.animation_data_create()
    old = bpy.data.actions.get(name)
    if old is not None:
        if arm.animation_data.action == old:
            arm.animation_data.action = None
        bpy.data.actions.remove(old)
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    arm.animation_data.action = act
    try:
        if not act.slots:
            act.slots.new(id_type="OBJECT", name=arm.name)
        arm.animation_data.action_slot = act.slots[0]
    except AttributeError:
        pass
    return act


def _fcurves(act):
    try:
        slot = act.slots[0]
        return act.layers[0].strips[0].channelbag(slot).fcurves
    except Exception:
        return act.fcurves


def resolve_keys(kit, name):
    duration, raw = CLIPS[name]
    cache = {}

    def quats(key):
        if isinstance(key, str):
            if key not in cache:
                cache[key] = kit.make(POSES[key])
            return cache[key]
        a, b, f = key
        return mix(quats(a), quats(b), f)

    return duration, [(t, quats(k)) for t, k in raw]


def build_action(arm, kit, name):
    duration, keys = resolve_keys(kit, name)
    act = _action(arm, name)
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
    scene = bpy.context.scene
    rest_world = {b.name: (arm.matrix_world @ b.matrix_local) for b in arm.data.bones}
    order = []

    def walk(b):
        order.append(b)
        for c in b.children:
            walk(c)
    for b in arm.data.bones:
        if b.parent is None:
            walk(b)

    def apply_pose(deltas):
        for pb in arm.pose.bones:
            pb.matrix_basis = Matrix.Identity(4)
        bpy.context.view_layer.update()
        for b in order:
            if b.name not in deltas:
                continue
            pb = arm.pose.bones[b.name]
            cur = arm.matrix_world @ pb.matrix
            t = cur.translation.copy()
            Db4 = M4T @ q_to_mat4(deltas[b.name]) @ M4
            rest_rot = rest_world[b.name].to_3x3().to_4x4()
            pb.matrix = arm.matrix_world.inverted() @ (Matrix.Translation(t) @ (Db4 @ rest_rot))
            bpy.context.view_layer.update()

    frames = [round(1.0 + t * FPS) for t, _ in keys]
    exact = {round(1.0 + t * FPS): 1.0 + t * FPS for t, _ in keys}
    last_q = {}
    for (t, deltas), fr in zip(keys, frames):
        scene.frame_set(fr)
        apply_pose(deltas)
        for n in BONES:
            pb = arm.pose.bones[n]
            q = pb.rotation_quaternion.copy()
            if n in last_q and q.dot(last_q[n]) < 0:
                pb.rotation_quaternion = -q
                q = -q
            last_q[n] = q.copy()
            pb.keyframe_insert(data_path="rotation_quaternion", frame=fr)
    act = arm.animation_data.action
    for fc in _fcurves(act):
        for kp in fc.keyframe_points:
            x = round(kp.co.x)
            if x in exact and abs(kp.co.x - exact[x]) > 1e-4:
                dx = exact[x] - kp.co.x
                kp.co.x += dx
                kp.handle_left.x += dx
                kp.handle_right.x += dx
            kp.interpolation = "BEZIER"
            kp.handle_left_type = "AUTO_CLAMPED"
            kp.handle_right_type = "AUTO_CLAMPED"
        fc.update()
    return act


def build(arm, names):
    kit = Kit(arm)
    end = 12
    for name in names:
        act = build_action(arm, kit, name)
        r = act.frame_range
        end = max(end, int(math.ceil(r[1])))
        print("ACAO %-8s quadros %.2f..%.2f (%.3fs) chaves=%d" % (
            name, r[0], r[1], (r[1] - r[0]) / FPS, len(CLIPS[name][1])))
    scene = bpy.context.scene
    scene.frame_start = 1
    scene.frame_end = end
    return kit


def preview(arm, name, frame, view=0):
    """Ativa a acao e posiciona a viewport 3/4 para screenshot."""
    if arm.animation_data is None:
        arm.animation_data_create()
    act = bpy.data.actions.get(name)
    arm.animation_data.action = act
    try:
        arm.animation_data.action_slot = act.slots[0]
    except AttributeError:
        pass
    scene = bpy.context.scene
    scene.frame_set(frame)
    view_loc = Vector((0.0, 0.0, 0.95))
    off = Vector((-2.3, -2.5, 1.05)) if view == 0 else Vector((2.3, -2.5, 1.05))
    for area in bpy.context.screen.areas:
        if area.type == "VIEW_3D":
            sp = area.spaces[0]
            sp.region_3d.view_location = view_loc
            sp.region_3d.view_rotation = off.to_track_quat("Z", "Y")
            sp.region_3d.view_perspective = "ORTHO"
            sp.region_3d.view_distance = 4.2
            sp.region_3d.update()
            area.tag_redraw()
    bpy.context.view_layer.update()
    return "preview %s q%d view%d" % (name, frame, view)


def render(name, frame, path, view=0, dist=3.7, target=(0.0, 0.0, 0.92), max_size=900, floor=True):
    """Render offscreen da viewport (GPUOffScreen) numa acao/quadro, sem depender
    do redesenho da janela. view 0 = frente-direita (lado do golpe direito),
    view 1 = frente-esquerda, view 2 = de frente."""
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    if arm.animation_data is None:
        arm.animation_data_create()
    act = bpy.data.actions.get(name)
    arm.animation_data.action = act
    try:
        arm.animation_data.action_slot = act.slots[0]
    except AttributeError:
        pass
    scene = bpy.context.scene
    scene.frame_set(frame)
    bpy.context.view_layer.update()
    area = region = space = None
    for a in bpy.context.screen.areas:
        if a.type == "VIEW_3D":
            area = a
            space = a.spaces.active
            region = next((r for r in a.regions if r.type == "WINDOW"), None)
            break
    import gpu
    import numpy as np
    r3d = space.region_3d
    src_w, src_h = region.width, region.height
    if max(src_w, src_h) > max_size:
        s = max_size / max(src_w, src_h)
        width, height = max(1, int(src_w * s)), max(1, int(src_h * s))
    else:
        width, height = src_w, src_h
    offs = {0: (-2.3, -2.5, 1.05), 1: (2.3, -2.5, 1.05), 2: (0.0, -3.6, 1.0), 3: (-3.6, 0.0, 1.0)}
    off = Vector(offs[view]).normalized() * dist
    q = off.to_track_quat("Z", "Y")
    R = q.to_matrix().to_4x4()
    cam = Vector(target) + off
    view_mat = R.inverted() @ Matrix.Translation(-cam)
    offscreen = gpu.types.GPUOffScreen(width, height)
    try:
        offscreen.draw_view3d(scene, bpy.context.view_layer, space, region,
                              view_mat, r3d.window_matrix, do_color_management=True)
        buf = offscreen.texture_color.read()
    finally:
        offscreen.free()
    buf.dimensions = width * height * 4
    pixels = np.asarray(buf, dtype=np.float32) / 255.0
    image = bpy.data.images.new("ac_preview", width, height, alpha=True)
    image.pixels.foreach_set(pixels.ravel())
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)
    return "render %s q%d v%d -> %s" % (name, frame, view, path)


def catalog(arm, names=None):
    """Imprime posicoes FK (mao/pes) dos extremos, para conferir a pose."""
    kit = Kit(arm)
    for name in (names or list(CLIPS)):
        _, keys = resolve_keys(kit, name)
        for t, d in keys:
            if isinstance(d, tuple):
                continue
            f = fk(kit, d)
            print("%-8s t=%.3f maoE=(%.2f,%.2f,%.2f) maoD=(%.2f,%.2f,%.2f) peE=(%.2f,%.2f,%.2f) peD=(%.2f,%.2f,%.2f)" % (
                name, t,
                f["LeftHand"].x, f["LeftHand"].y, f["LeftHand"].z,
                f["RightHand"].x, f["RightHand"].y, f["RightHand"].z,
                f["LeftFoot"].x, f["LeftFoot"].y, f["LeftFoot"].z,
                f["RightFoot"].x, f["RightFoot"].y, f["RightFoot"].z))
