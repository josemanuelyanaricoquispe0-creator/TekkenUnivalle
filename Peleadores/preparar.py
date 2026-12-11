"""Deja un peleador listo para Unity: escala real, frente hacia -Y, piel sin brillo y retrato.
Uso: blender -b -P preparar.py -- rig.glb salida.glb retrato.png estatura_en_metros"""
import sys, math
import bpy
from mathutils import Vector, Matrix

ruta, salida, retrato, estatura = sys.argv[sys.argv.index("--") + 1:][:4]
estatura = float(estatura)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=ruta)
sc = bpy.context.scene
for o in list(sc.objects):
    if o.name.startswith("Icosphere"):
        bpy.data.objects.remove(o)
arm = next(o for o in sc.objects if o.type == "ARMATURE")
mallas = [o for o in sc.objects if o.type == "MESH"]
for b in arm.pose.bones:
    b.custom_shape = None

# piel y tela mates: el mapa de rugosidad de Tripo deja brillos de plastico
for m in bpy.data.materials:
    if not m.use_nodes or "Principled BSDF" not in m.node_tree.nodes:
        continue
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    for entrada in ("Roughness", "Metallic"):
        for l in list(b.inputs[entrada].links):
            nt.links.remove(l)
    b.inputs["Roughness"].default_value = 0.68
    b.inputs["Metallic"].default_value = 0.0

pts = [o.matrix_world @ v.co for o in mallas for v in o.data.vertices]
alto = max(p.z for p in pts) - min(p.z for p in pts)
suelo = min(p.z for p in pts)
cadera = arm.matrix_world @ arm.data.bones["Hip"].head_local
M = (Matrix.Rotation(math.radians(-90), 4, "Z") @ Matrix.Scale(estatura / alto, 4)
     @ Matrix.Translation((-cadera.x, -cadera.y, -suelo)))
raices = [o for o in sc.objects if o.parent is None]
for o in raices:
    o.matrix_world = M @ o.matrix_world
bpy.context.view_layer.update()
for o in sc.objects:
    o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

bpy.ops.export_scene.gltf(filepath=salida, export_format="GLB", export_animations=False,
                          export_cameras=False, export_lights=False)

# retrato con fondo transparente
cam = bpy.data.cameras.new("c")
c = bpy.data.objects.new("c", cam)
sc.collection.objects.link(c)
sc.camera = c
cabeza = arm.data.bones["Head"].head_local
c.location = (cabeza.x + 0.32, -2.0, cabeza.z + 0.02)
c.rotation_euler = (math.pi / 2, 0, math.radians(9))
cam.lens = 125
for rot, e, col in (((0.95, 0, 0.45), 3.0, (1, 0.95, 0.9)), ((1.2, 0, -0.9), 1.2, (0.8, 0.85, 1)),
                    ((1.1, 0, 2.5), 3.5, (1, 0.25, 0.35))):
    l = bpy.data.lights.new("s", "SUN")
    l.energy, l.color = e, col
    o = bpy.data.objects.new("s", l)
    sc.collection.objects.link(o)
    o.rotation_euler = rot
w = bpy.data.worlds.new("w")
sc.world = w
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.2, 0.2, 0.25, 1)
sc.render.engine = "BLENDER_EEVEE"
sc.render.film_transparent = True
sc.view_settings.view_transform = "Standard"
sc.render.resolution_x, sc.render.resolution_y = 384, 480
sc.render.image_settings.color_mode = "RGBA"
sc.render.filepath = retrato
bpy.ops.render.render(write_still=True)
print("LISTO", salida)
