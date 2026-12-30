"""Gera clipes do banco KML1 a partir do .hunt do Dragon Ball Budokai Tenkaichi 3 (PS2).

Uso:
  blender --background Tools/anim/source/Lyra.blend --python Tools/anim/t3_publish.py -- \
      --anm <ANM.hunt> --skn <SKN.hunt> --base Assets/AstralSurge/Resources/KaelMoves.bytes \
      --out Assets/AstralSurge/Resources/KaelMoves.bytes [--clips all|special] \
      [--map "nome=indice:q0-qN;outro=indice:q0-qN"]

  Com --model <glb> o rig do modelo e usado no lugar do .blend.

Le t3_clips.CLIPS (clipe T3 de cada clipe do jogo e ancoras de tempo u -> quadro)
e --map (mapeamento linear [(0, q0), (1, qN)] para qualquer nome de DURATIONS),
retargeta para os 14 ossos da Lyra/Kael com export_bank.frame_to_joints e grava o
banco preservando os bytes dos clipes nao gerados. Exemplos de --map:
  "special=379:0-59"   pose de tiro do T3 (59 quadros) por todo o especial
  "blast=149:0-22"     impulso curto de 22 quadros
"""
import bpy, sys, os

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import export_bank as eb
import xv2_clips as xc
import t3_clips as tc


def parse_args():
    argv = sys.argv
    argv = argv[argv.index("--") + 1:] if "--" in argv else []
    args = {"anm": None, "skn": None, "base": None, "out": None, "model": None, "clips": "all", "map": ""}
    i = 0
    while i < len(argv):
        k = argv[i]
        if i + 1 >= len(argv):
            raise SystemExit("Argumento sem valor: " + k)
        args[k.lstrip("-")] = argv[i + 1]
        i += 2
    for k in ("anm", "skn", "out"):
        if not args[k]:
            raise SystemExit("Informe --" + k)
    return args


def extra_maps(spec):
    out = {}
    for item in spec.split(";"):
        item = item.strip()
        if not item:
            continue
        name, rhs = item.split("=")
        src, rng = rhs.split(":")
        a, b = rng.split("-")
        out[name.strip()] = {"src": int(src), "map": [(0.0, float(a)), (1.0, float(b))]}
    return out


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
    rig = eb.Rig(arm)
    miss = rig.missing()
    if miss:
        raise SystemExit("Ossos ausentes no rig: " + ", ".join(miss))
    print("RIG", arm.name, len(arm.data.bones), "ossos")

    order, clips, raw = [], {}, {}
    base = args["base"]
    if base and os.path.exists(base):
        order, clips, raw = eb.read_bank(base)
        print("BASE", base, len(order), "clipes")
    elif not os.path.exists(args["out"]):
        raise SystemExit("Informe --base (banco existente) ou um --out novo.")

    src = tc.Source(args["anm"], args["skn"])
    print("HUNT", args["anm"], "| clipes", len(src.entries), "| esqueleto", len(src.skeleton), "nos")
    dirs = xc.lyra_dirs_from_rest_pos(rig.rest_pos)

    table = dict(tc.CLIPS)
    table.update(extra_maps(args["map"]))

    names = list(table) if args["clips"] == "all" else [a.strip() for a in args["clips"].split(",") if a.strip()]
    for name in names:
        clip = table.get(name)
        if not clip:
            raise SystemExit("Clipe sem mapeamento T3: " + name)
        if name not in eb.DURATIONS:
            raise SystemExit("Clipe sem duracao em export_bank.DURATIONS: " + name)
        if src.clip(clip["src"]) is None:
            raise SystemExit("Clipe T3 vazio: %d" % clip["src"])
        dur = eb.DURATIONS[name]
        info = tc.clip_info(src, clip, dur)
        frames = [eb.frame_to_joints(rig, d) for d in tc.clip_frames(src, clip, dur, 100.0, dirs)]
        clips[name] = frames
        raw.pop(name, None)
        if name not in order:
            order.append(name)
        print("CLIP %-8s <- T3 %-4d %3d amostras %.2fs (fonte quadros %.0f..%.0f = %.2fs, %.2fx)" % (
            name, clip["src"], len(frames), dur, info["a"], info["b"], info["src_dur"], info["speed"]))

    eb.write_bank(args["out"], order, clips, raw)
    print("BANCO", args["out"], len(order), "clipes", sum(len(v) for v in clips.values()), "amostras",
          os.path.getsize(args["out"]), "bytes")


if __name__ == "__main__":
    main()
