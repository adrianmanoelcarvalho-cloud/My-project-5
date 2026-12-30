"""Gera o asset independente da cauda (Tail.glb e Tail.fbx) a partir do modelo
Lyra/Kael: malha da cauda, esqueleto Tail0..Tail7 e animacoes em loop.

Uso:
  blender --background --python Tools/anim/build_tail.py -- \
      [--source "Assets/AstralSurge/Models/Lyra Voss.glb"] \
      [--out-dir Assets/AstralSurge/Models] \
      [--preview "D:/.../tail_sheet"]

A saida vai para <out-dir>/Tail.glb e <out-dir>/Tail.fbx. Com --preview, tambem
renderiza 4 quadros do clipe Swing em <nome>_0..3.png para conferencia.
"""
import bpy, bmesh, sys, os, math
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))

def arg(name, default=None):
    argv = sys.argv
    argv = argv[argv.index("--") + 1:] if "--" in argv else []
    if name in argv:
        i = argv.index(name)
        if i + 1 < len(argv):
            return argv[i + 1]
    return default

SOURCE = os.path.abspath(arg("--source", os.path.join(ROOT, "Assets", "AstralSurge", "Models", "Lyra Voss.glb")))
OUT_DIR = os.path.abspath(arg("--out-dir", os.path.join(ROOT, "Assets", "AstralSurge", "Models")))
PREVIEW = arg("--preview")
FPS = 30
TAIL_BONES = [f"Tail{i}" for i in range(8)]
# nome, duracao (s), amplitude (graus), ciclos do balanco, defasagem por osso (rad),
# proporcao do aceno vertical, ciclos do aceno
CLIPS = [
    ("Idle", 2.4, 5.0, 2, 0.55, 0.35, 1),
    ("Swing", 1.0, 11.0, 2, 0.85, 0.40, 2),
]

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = FPS
scene.render.fps_base = 1.0

if SOURCE.lower().endswith((".glb", ".gltf")):
    bpy.ops.import_scene.gltf(filepath=SOURCE)
elif SOURCE.lower().endswith(".fbx"):
    bpy.ops.import_scene.fbx(filepath=SOURCE)
else:
    raise SystemExit("Modelo nao suportado: " + SOURCE)

arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
if not arms:
    raise SystemExit("Nenhum armature no modelo.")
src_arm = max(arms, key=lambda o: len(o.data.bones))
src_mesh = None
for o in bpy.data.objects:
    if o.type == "MESH" and any(vg.name == "Tail0" for vg in o.vertex_groups):
        src_mesh = o
        break
if src_mesh is None:
    raise SystemExit("Malha com ossos Tail nao encontrada em " + SOURCE)

# ----------------------------------------------------------------------------
# Malha: apenas vertices com peso dominante na cauda
# ----------------------------------------------------------------------------
tail_groups = sorted((vg for vg in src_mesh.vertex_groups if vg.name in TAIL_BONES), key=lambda vg: int(vg.name[4:]))
tail_names = [vg.name for vg in tail_groups]
old_to_name = {vg.index: vg.name for vg in src_mesh.vertex_groups}
tail_idx = {vg.index for vg in tail_groups}

bm = bmesh.new()
bm.from_mesh(src_mesh.data)
dl = bm.verts.layers.deform.active
# vertices deformados apenas pela cauda (a ponta tem pesos de 0.17 em Tail7)
def tail_only(v):
    d = v[dl]
    tw = sum(w for g, w in d.items() if g in tail_idx)
    ow = sum(w for g, w in d.items() if g not in tail_idx)
    return tw > 0 and ow < 1e-4
is_tail = {v: tail_only(v) for v in bm.verts}
drop = [f for f in bm.faces if not all(is_tail[v] for v in f.verts)]
bmesh.ops.delete(bm, geom=drop, context='FACES')
bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)

new_index = {n: i for i, n in enumerate(tail_names)}
for v in bm.verts:
    d = v[dl]
    kept = {}
    for g, w in d.items():
        n = old_to_name.get(g)
        if n in new_index and w > 1e-6:
            kept[new_index[n]] = w
    d.clear()
    for i, w in kept.items():
        d[i] = w

# fecha a abertura da base (fica escondida no quadril quando anexada)
base_head = src_arm.data.bones["Tail0"].head_local.copy()
base_edges = [e for e in bm.edges if len(e.link_faces) == 1 and all((v.co - base_head).length < 0.2 for v in e.verts)]
if base_edges:
    bmesh.ops.holes_fill(bm, edges=base_edges, sides=0)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

# ----------------------------------------------------------------------------
# Material: branco liso (na textura original todos os UVs da cauda caem no mesmo
# pixel branco), sem embutir a textura de 2048 px do corpo
# ----------------------------------------------------------------------------
material = bpy.data.materials.new("Tail")
material.use_nodes = True
bsdf = material.node_tree.nodes.get("Principled BSDF")
if bsdf:
    bsdf.inputs["Base Color"].default_value = (0.93, 0.93, 0.93, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.72

mesh = bpy.data.meshes.new("TailMesh")
bm.to_mesh(mesh)
bm.free()
for attr in list(mesh.color_attributes):
    mesh.color_attributes.remove(attr)
mesh.materials.clear()
mesh.materials.append(material)
for p in mesh.polygons:
    p.use_smooth = len(p.vertices) <= 4
tail_obj = bpy.data.objects.new("Tail", mesh)
scene.collection.objects.link(tail_obj)
for n in tail_names:
    tail_obj.vertex_groups.new(name=n)

# ----------------------------------------------------------------------------
# Armature: copia apenas a cadeia Tail0..Tail7
# ----------------------------------------------------------------------------
arm = src_arm.copy()
arm.data = src_arm.data.copy()
arm.name = "TailRig"
arm.data.name = "TailRig"
scene.collection.objects.link(arm)
if arm.animation_data:
    arm.animation_data_clear()
for o in bpy.context.view_layer.objects:
    o.select_set(False)
arm.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
for eb in list(arm.data.edit_bones):
    if not eb.name.startswith("Tail"):
        arm.data.edit_bones.remove(eb)
base = arm.data.edit_bones["Tail0"].head.copy()
for eb in arm.data.edit_bones:
    eb.head -= base
    eb.tail -= base
bpy.ops.object.mode_set(mode='OBJECT')
for v in mesh.vertices:
    v.co -= base

tail_obj.parent = arm
tail_obj.matrix_parent_inverse = Matrix.Identity(4)
mod = tail_obj.modifiers.new("Armature", 'ARMATURE')
mod.object = arm

# remove o restante (corpo, otra armature, acao Idle original, etc.)
for o in list(bpy.data.objects):
    if o not in (arm, tail_obj):
        bpy.data.objects.remove(o, do_unlink=True)
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)

# ----------------------------------------------------------------------------
# Animacoes procedurais em loop (espelham a oscilacao do FightPose)
# ----------------------------------------------------------------------------
arm.animation_data_create()
rest_frames = {bn: arm.data.bones[bn].matrix_local.to_3x3().normalized() for bn in TAIL_BONES if bn in arm.data.bones}

def pose_quat(bone_name, sway, nod):
    m = rest_frames[bone_name]
    r = Matrix.Rotation(sway, 3, 'Z') @ Matrix.Rotation(nod, 3, 'X')
    return (m.transposed() @ r @ m).to_quaternion()

actions = []
for name, duration, amp, cycles, lag, nod_ratio, nod_cycles in CLIPS:
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    arm.animation_data.action = act
    try:
        if act.slots:
            arm.animation_data.action_slot = act.slots[0]
    except Exception:
        pass
    frames = int(round(duration * FPS))
    for f in range(frames + 1):
        t = f / FPS
        phase = 2 * math.pi * t / duration
        for i, bn in enumerate(TAIL_BONES):
            if bn not in arm.pose.bones:
                continue
            pb = arm.pose.bones[bn]
            pb.rotation_mode = 'QUATERNION'
            fall = 1.0 - 0.06 * i
            sway = math.radians(amp) * fall * math.sin(cycles * phase - i * lag)
            nod = math.radians(amp) * fall * nod_ratio * math.sin(nod_cycles * phase - i * lag * 0.65 + 0.8)
            pb.rotation_quaternion = pose_quat(bn, sway, nod)
            pb.keyframe_insert("rotation_quaternion", frame=f)
    actions.append(act)
    print("CLIP", name, "frames", frames, "duration", duration)

# volta para a pose de repouso antes de exportar
arm.animation_data.action = None
for pb in arm.pose.bones:
    pb.rotation_mode = 'QUATERNION'
    pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
    pb.location = (0.0, 0.0, 0.0)
    pb.scale = (1.0, 1.0, 1.0)
scene.frame_set(0)

os.makedirs(OUT_DIR, exist_ok=True)
for o in bpy.context.view_layer.objects:
    o.select_set(False)
tail_obj.select_set(True)
arm.select_set(True)
bpy.context.view_layer.objects.active = arm

glb_path = os.path.join(OUT_DIR, "Tail.glb")
fbx_path = os.path.join(OUT_DIR, "Tail.fbx")
bpy.ops.export_scene.gltf(
    filepath=glb_path, export_format='GLB', use_selection=True,
    export_yup=True, export_apply=False, export_skins=True, export_def_bones=True,
    export_animations=True, export_animation_mode='ACTIONS', export_frame_range=False,
    export_force_sampling=True, export_reset_pose_bones=True, export_materials='EXPORT',
    export_image_format='AUTO')
print("EXPORTED", glb_path)
bpy.ops.export_scene.fbx(
    filepath=fbx_path, use_selection=True, object_types={'ARMATURE', 'MESH'},
    add_leaf_bones=False, use_mesh_modifiers=True, mesh_smooth_type='FACE',
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
    bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
    path_mode='COPY', embed_textures=True)
print("EXPORTED", fbx_path)

# ----------------------------------------------------------------------------
# Previa opcional (Workbench, 4 fases do clipe Swing)
# ----------------------------------------------------------------------------
if PREVIEW:
    preview_dir = os.path.dirname(os.path.abspath(PREVIEW))
    os.makedirs(preview_dir, exist_ok=True)
    arm.animation_data.action = actions[1]
    try:
        if actions[1].slots:
            arm.animation_data.action_slot = actions[1].slots[0]
    except Exception:
        pass
    cam_data = bpy.data.cameras.new("cam")
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = 1.15
    cam = bpy.data.objects.new("cam", cam_data)
    scene.collection.objects.link(cam)
    cam.location = (0.35, -1.6, -0.15)
    target = Vector((-0.25, 0.12, -0.26))
    cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam
    world = bpy.data.worlds.new("TailWorld")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.045, 0.06, 0.10, 1.0)
        bg.inputs[1].default_value = 1.0
    scene.world = world
    for i, (rot, energy) in enumerate((((50, 10, -30), 3.2), ((-30, -20, 140), 1.2))):
        ld = bpy.data.lights.new(f"L{i}", 'SUN')
        ld.energy = energy
        lo = bpy.data.objects.new(f"L{i}", ld)
        scene.collection.objects.link(lo)
        lo.rotation_euler = tuple(math.radians(a) for a in rot)
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 24
    scene.cycles.use_denoising = False
    scene.render.film_transparent = False
    scene.render.resolution_x = 420
    scene.render.resolution_y = 420
    for k, frame in enumerate((0, 8, 15, 23)):
        scene.frame_set(frame)
        scene.render.filepath = f"{PREVIEW}_{k}.png"
        bpy.ops.render.render(write_still=True)
    print("PREVIEW", PREVIEW)

print("TAIL_BUILD_OK")
