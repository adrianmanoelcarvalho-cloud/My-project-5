"""Extrai as malhas de VFX do Kamehameha (GLB do Nomad Sculpt) para FBX usados no Unity.

Uso:
  blender --background --python Tools/anim/kamehameha_meshes.py -- \
      --vfx "<Kamehameha vfx.glb>" --charge "<Kamehameha charging.glb>" \
      --out-dir Assets/AstralSurge/Resources/Kamehameha

Gera (coordenadas ja no espaco do Unity: +Z frente, +Y cima, +X direita):
  KamehamehaBeam.fbx   pecas do feixe, eixo Z de 0 (mao) a 1 (impacto), centro no eixo:
                         Core = Sphere UV + Sphere UV 2 (linhas de energia)
                         Coil = Tube 4 + Tube 5 + Tube 7 (chamas enroladas)
                         Bolt = Tube 6 (raio)
                         Glow = effect 1 (silhueta brilhante)
  KamehamehaOrb.fbx    Sphere UV 5: orbe, diametro 1, centrado na origem.
  KamehamehaCharge.fbx Sphere UV 1 (Core, esfera de diametro 1) + Cylinder (Rays, raio
                       externo 0.5), cada peca centrada na origem (carga do especial).
As texturas saem de kamehameha_textures.py.
"""
import os
import sys

import bpy
from mathutils import Matrix, Vector


def parse_args():
    argv = sys.argv
    argv = argv[argv.index("--") + 1:] if "--" in argv else []
    args = {"vfx": None, "charge": None, "out-dir": None}
    i = 0
    while i < len(argv):
        args[argv[i].lstrip("-")] = argv[i + 1]
        i += 2
    for k in ("vfx", "charge", "out-dir"):
        if not args[k]:
            raise SystemExit("Informe --" + k)
    return args


def obj(name):
    o = bpy.data.objects.get(name)
    if o is None or o.type != "MESH":
        raise SystemExit("Objeto nao encontrado no GLB: " + name)
    return o


def bounds(o):
    # Pelos vertices: o bound_box de objetos importados do glTF pode vir defasado.
    lo = Vector((1e9,) * 3)
    hi = Vector((-1e9,) * 3)
    mw = o.matrix_world
    for v in o.data.vertices:
        p = mw @ v.co
        for k in range(3):
            if p[k] < lo[k]:
                lo[k] = p[k]
            if p[k] > hi[k]:
                hi[k] = p[k]
    return lo, hi


def center(o):
    lo, hi = bounds(o)
    return (lo + hi) * 0.5


def bake(o, matrix):
    """Copia a malha com matrix @ matriz_mundial aplicada (UVs e cores mantidas)."""
    me = o.data.copy()
    me.transform(matrix @ o.matrix_world)
    n = bpy.data.objects.new(o.name + "_baked", me)
    bpy.context.scene.collection.objects.link(n)
    return n


def join(target, others, name):
    for o in bpy.context.selected_objects:
        o.select_set(False)
    for o in others:
        o.select_set(True)
    target.select_set(True)
    bpy.context.view_layer.objects.active = target
    if others:
        bpy.ops.object.join()
    target.name = name
    target.data.name = name
    return target


def export(path, objs):
    for o in bpy.context.selected_objects:
        o.select_set(False)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH"},
        axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        mesh_smooth_type="FACE", use_mesh_modifiers=False,
        path_mode="AUTO", embed_textures=False, colors_type="NONE")
    print("FBX", path, [(o.name, len(o.data.vertices), len(o.data.polygons)) for o in objs])


def main():
    args = parse_args()
    out_dir = os.path.abspath(args["out-dir"])
    os.makedirs(out_dir, exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=args["vfx"])
    bpy.context.view_layer.update()
    start, end = obj("Sphere UV 5"), obj("Sphere UV 6")
    p0, p1 = center(start), center(end)
    d = p1 - p0
    length = d.length
    rot = d.normalized().rotation_difference(Vector((0.0, -1.0, 0.0))).to_matrix().to_4x4()
    # Blender -Y vira +Z no Unity (Y para cima): z=0 na mao, z=1 no impacto.
    beam = Matrix.Scale(1.0 / length, 4) @ rot @ Matrix.Translation(-p0)
    print("BEAM p0", tuple(round(v, 4) for v in p0), "p1", tuple(round(v, 4) for v in p1), "len", round(length, 4))

    core = join(bake(obj("Sphere UV"), beam), [bake(obj("Sphere UV 2"), beam)], "Core")
    coil = join(bake(obj("Tube 4"), beam), [bake(obj("Tube 5"), beam), bake(obj("Tube 7"), beam)], "Coil")
    bolt = join(bake(obj("Tube 6"), beam), [], "Bolt")
    glow = join(bake(obj("effect 1"), beam), [], "Glow")
    export(os.path.join(out_dir, "KamehamehaBeam.fbx"), [core, coil, bolt, glow])

    orb = bake(start, Matrix.Identity(4))
    lo, hi = bounds(orb)
    mid = (lo + hi) * 0.5
    orb.data.transform(Matrix.Translation(-mid) @ Matrix.Scale(1.0 / max(hi - lo), 4))
    orb.name = "Orb"
    orb.data.name = "Orb"
    export(os.path.join(out_dir, "KamehamehaOrb.fbx"), [orb])

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=args["charge"])
    bpy.context.view_layer.update()
    sphere, rays = obj("Sphere UV 1"), obj("Cylinder")
    # No GLB a esfera e um ponto minusculo no centro dos raios; cada peca e
    # normalizada para diametro 1 centrada na origem (o runtime amplia a esfera).
    def unit(o):
        a, b = bounds(o)
        mid = (a + b) * 0.5
        r = max(max(b - a) * 0.5, 1e-6)
        return bake(o, Matrix.Scale(0.5 / r, 4) @ Matrix.Translation(-mid))
    charge_core = unit(sphere)
    charge_core.name = charge_core.data.name = "Core"
    charge_rays = unit(rays)
    charge_rays.name = charge_rays.data.name = "Rays"
    export(os.path.join(out_dir, "KamehamehaCharge.fbx"), [charge_core, charge_rays])
    print("OUT", out_dir)


if __name__ == "__main__":
    main()
