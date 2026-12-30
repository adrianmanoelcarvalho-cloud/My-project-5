"""Gera clipes do banco KML1 a partir do #EAN do Dragon Ball XV2 (Tools/anim/source/xv2/SYF.ean).

Uso:
  blender --background Tools/anim/source/Lyra.blend --python Tools/anim/xv2_publish.py -- \
      --ean Tools/anim/source/xv2/SYF.ean --base Assets/AstralSurge/Resources/KaelMoves.bytes \
      --out Assets/AstralSurge/Resources/KaelMoves.bytes [--clips all|light1,special]

  Com --model <glb> o rig do modelo e usado no lugar do .blend.

Le xv2_clips.CLIPS (fonte XV2 de cada clipe, janelas de loop e ancoras de tempo),
retargeta para os 14 ossos da Lyra/Kael com export_bank.frame_to_joints (mesma
convencao do banco: quadril, coluna1, coluna2, cabeca, braco/antebraco E e D,
coxa/canela/pe E e D) e grava o banco preservando os bytes dos clipes nao gerados.
"""
import bpy, sys, os

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import export_bank as eb
import xv2_clips as xc


def parse_args():
    argv = sys.argv
    argv = argv[argv.index("--") + 1:] if "--" in argv else []
    args = {"ean": os.path.join(HERE, "source", "xv2", "SYF.ean"), "base": None, "out": None, "model": None, "clips": "all"}
    i = 0
    while i < len(argv):
        k = argv[i]
        if i + 1 >= len(argv):
            raise SystemExit("Argumento sem valor: " + k)
        args[k.lstrip("-")] = argv[i + 1]
        i += 2
    if not args["out"]:
        raise SystemExit("Informe --out caminho/KaelMoves.bytes")
    return args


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

    src = xc.Source(args["ean"])
    print("EAN", args["ean"], "| animacoes", len(src.names))
    dirs = xc.lyra_dirs_from_rest_pos(rig.rest_pos)
    rt = xc.Retarget(src, dirs)

    names = list(xc.CLIPS) if args["clips"] == "all" else [a.strip() for a in args["clips"].split(",") if a.strip()]
    for name in names:
        clip = xc.CLIPS.get(name)
        if not clip:
            raise SystemExit("Clipe sem mapeamento XV2: " + name)
        dur = eb.DURATIONS[name]
        info = xc.clip_info(src, clip, dur)
        frames = [eb.frame_to_joints(rig, d) for d in rt.clip(clip, dur)]
        clips[name] = frames
        raw.pop(name, None)
        if name not in order:
            order.append(name)
        print("CLIP %-8s <- %-18s %3d amostras %.2fs (fonte quadros %.0f..%.0f = %.2fs, %.2fx) %s" % (
            name, clip["src"], len(frames), dur, info["a"], info["b"], info["src_dur"], info["speed"],
            "loop" if clip.get("loop") else "ancoras"))

    eb.write_bank(args["out"], order, clips, raw)
    print("BANCO", args["out"], len(order), "clipes", sum(len(v) for v in clips.values()), "amostras",
          os.path.getsize(args["out"]), "bytes")


if __name__ == "__main__":
    main()
