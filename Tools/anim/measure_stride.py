"""Mede a zancada real (metros por ciclo) dos clipes do banco KML1.

Uso:
  blender --background Tools/anim/source/Lyra.blend --python Tools/anim/measure_stride.py -- \
      --bank Assets/AstralSurge/Resources/KaelMoves.bytes --clips walk,run

Refaz o FK do jogo (KaelMotion.SampleKael + FightPose.Set) a partir das rotacoes
absolutas do banco. O osso Foot aponta para cima no rig, entao a unica referencia
de contato e o tornozelo (altura de repouso 0.078). Recuo = quanto o pe Plantado
anda para tras num ciclo; e isso que a velocidade do personagem deve casar.
"""
import bpy, os, sys, math, argparse

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import export_bank as eb
from export_bank import qmul, qrotate, sub_vec, DURATIONS

M3 = eb.M3
IDX = {"Left": 8, "Right": 11}


def rest_quat(rig, name):
    """Rotacao de repouso do osso no espaco do modelo Unity."""
    return eb.qfrommat(eb.mat_mul(eb.mat_mul(M3, rig.rest_m3[name]), eb.mat_t(M3)))


def add(p, v):
    return (p[0] + v[0], p[1] + v[1], p[2] + v[2])


def ankle(rig, row, side):
    """Posicao do tornozelo em espaco de modelo, sem o lift do jogo."""
    hips = row[0]
    p_hips = rig.rest_pos["Hips"]
    up = side + "UpLeg"
    p_up = add(p_hips, qrotate(hips, sub_vec(rig.rest_pos[up], p_hips)))
    rd_up = qmul(row[IDX[side]], rig.align[up])
    p_leg = add(p_up, qrotate(rd_up, sub_vec(rig.rest_pos[side + "Leg"], rig.rest_pos[up])))
    rd_leg = qmul(row[IDX[side] + 1], rig.align[side + "Leg"])
    return add(p_leg, qrotate(rd_leg, sub_vec(rig.rest_pos[side + "Foot"], rig.rest_pos[side + "Leg"])))


def runs_of(pred, n):
    out = []
    for i in range(n):
        if not pred(i):
            continue
        if out and i == out[-1][-1] + 1:
            out[-1].append(i)
        else:
            out.append([i])
    if len(out) > 1 and out[0][0] == 0 and out[-1][-1] == n - 1:
        out[0] = out.pop() + out[0]
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--bank", required=True)
    ap.add_argument("--clips", default="walk,run")
    ap.add_argument("--contact", type=float, default=0.06, help="faixa de altura (m) contada como apoio")
    a = ap.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])

    arms = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
    arms.sort(key=lambda o: -len(o.data.bones))
    rig = eb.Rig(arms[0])
    order, clips, raw = eb.read_bank(a.bank)
    print("RIG %s quadril %.3f coxa %.3f canela %.3f" % (arms[0].name, rig.rest_pos["Hips"][1],
          math.dist(rig.rest_pos["LeftUpLeg"], rig.rest_pos["LeftLeg"]),
          math.dist(rig.rest_pos["LeftLeg"], rig.rest_pos["LeftFoot"])))

    for name in [c.strip() for c in a.clips.split(",") if c.strip()]:
        if name not in clips:
            print("MISSING", name)
            continue
        frames = clips[name]
        n = len(frames)
        dur = DURATIONS.get(name, n / 100.0)
        rest_feet = min(rig.rest_pos["LeftFoot"][1], rig.rest_pos["RightFoot"][1])
        pos = {s: [ankle(rig, r, s) for r in frames] for s in ("Left", "Right")}
        low = min(min(p[1] for p in pos[s]) for s in pos)
        lift = max(-0.47, min(0.18, rest_feet - low))
        print("\n=== %s  %.2fs  %d amostras  lift %.3f  pe mais baixo %.3f" % (name, dur, n, lift, low))
        cycle = 0.0
        for s in ("Left", "Right"):
            ys = [p[1] + lift for p in pos[s]]
            zs = [p[2] for p in pos[s]]
            floor = min(ys)
            stances = runs_of(lambda i: ys[i] < floor + a.contact, n)
            print("  %s altura %.2f..%.2f  avanco %.2f  recuo %.2f" % (s, floor, max(ys), max(zs), min(zs)))
            for st in stances:
                if len(st) < 3:
                    continue
                z = [zs[i] for i in st]
                span = dur * (len(st) - 1) / (n - 1)
                print("   apoio %d..%d (%.0f%%, %.2fs) recuo %.3f m -> %.2f m/s | avanco no ar %.3f m"
                      % (st[0], st[-1], 100.0 * len(st) / n, span, z[0] - z[-1],
                         abs(z[0] - z[-1]) / max(span, 1e-6), max(z) - min(z)))
                cycle = max(cycle, abs(z[0] - z[-1]) * n / max(len(st) - 1, 1))
        print("  => zancada por ciclo ~ %.3f m | velocidade natural ~ %.2f m/s" % (cycle, cycle / dur))
        print("  tabela u: altE/altD  zE/zD")
        for k in range(0, 11):
            i = min(n - 1, int(round(k * (n - 1) / 10.0)))
            print("   %.2f  %.2f/%.2f  %+.2f/%+.2f" % (i / float(n - 1), ys[i], pos["Right"][i][1] + lift,
                                                        pos["Left"][i][2], pos["Right"][i][2]))


if __name__ == "__main__":
    main()
