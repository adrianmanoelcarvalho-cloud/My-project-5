"""Abre o personagem no Blender pronto para animar (fps 30, armature selecionado).

Uso:
  blender --python import_character.py -- [--model "Assets/.../Lyra Voss.glb"] [--out Tools/anim/source/Lyra.blend]

Sem --out apenas abre a cena para voce salvar manualmente (Salvar Como).
"""
import bpy, sys, os

HERE = os.path.dirname(os.path.abspath(__file__))
DEFAULT_MODEL = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "AstralSurge", "Models", "Lyra Voss.glb"))


def arg(name, default=None):
    argv = sys.argv
    argv = argv[argv.index("--") + 1:] if "--" in argv else []
    if name in argv:
        i = argv.index(name)
        if i + 1 < len(argv):
            return argv[i + 1]
    return default


model = arg("--model", DEFAULT_MODEL)
out = arg("--out")

for o in list(bpy.data.objects):
    bpy.data.objects.remove(o, do_unlink=True)
scene = bpy.context.scene
scene.render.fps = 30
scene.render.fps_base = 1.0
scene.frame_start = 1
scene.frame_end = 60

if not os.path.exists(model):
    raise SystemExit("Modelo nao encontrado: " + model)

if model.lower().endswith((".glb", ".gltf")):
    bpy.ops.import_scene.gltf(filepath=model, disable_bone_shape=True)
elif model.lower().endswith(".fbx"):
    bpy.ops.import_scene.fbx(filepath=model)
else:
    raise SystemExit("Modelo nao suportado: " + model)

arms = [o for o in scene.objects if o.type == "ARMATURE"]
if not arms:
    raise SystemExit("Nenhum armature no modelo.")
arms.sort(key=lambda o: -len(o.data.bones))
arm = arms[0]
for o in bpy.context.view_layer.objects:
    o.select_set(False)
arm.select_set(True)
bpy.context.view_layer.objects.active = arm

if out:
    os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(out))
    print("BLEND_SAVO", os.path.abspath(out))

print("RIG", arm.name, len(arm.data.bones), "ossos, fps", scene.render.fps)
print("Acoes existentes:", [a.name for a in bpy.data.actions])
print("Crie uma nova acao com o nome do clipe do jogo (idle, light1, heavy, special...) no Dope Sheet,")
print("com duracao igual a da tabela em Tools/anim/README.md, e exporte com export_bank.cmd.")
