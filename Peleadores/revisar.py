"""Renderiza cuerpo y cara de un modelo para revisar el parecido.
Uso: blender -b -P revisar.py -- modelo.glb salida_prefijo"""
import sys, math
import bpy
from mathutils import Vector, Matrix

ruta, salida = sys.argv[sys.argv.index("--") + 1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=ruta)
sc = bpy.context.scene
mallas = [o for o in sc.objects if o.type == "MESH"]
pts = [o.matrix_world @ Vector(c) for o in mallas for c in o.bound_box]
mn = Vector([min(p[i] for p in pts) for i in range(3)])
mx = Vector([max(p[i] for p in pts) for i in range(3)])
centro, alto = (mn + mx) / 2, mx.z - mn.z
print("CAJA", [round(v, 3) for v in mn], [round(v, 3) for v in mx])
cam = bpy.data.cameras.new("c")
c = bpy.data.objects.new("c", cam)
sc.collection.objects.link(c)
sc.camera = c
for rot, e in (((0.9, 0, 0.5), 3.0), ((1.1, 0, -0.7), 1.6), ((1.2, 0, 2.6), 1.5)):
    l = bpy.data.lights.new("s", "SUN")
    l.energy = e
    o = bpy.data.objects.new("s", l)
    sc.collection.objects.link(o)
    o.rotation_euler = rot
w = bpy.data.worlds.new("w")
sc.world = w
w.use_nodes = True
bg = w.node_tree.nodes["Background"]
bg.inputs[0].default_value = (0.35, 0.38, 0.45, 1)
sc.render.engine = "BLENDER_EEVEE"
sc.view_settings.view_transform = "Standard"


def toma(nombre, angulo, objetivo, dist, lente, w_, h_):
    a = math.radians(angulo)
    c.location = objetivo + Vector((math.sin(a) * dist, -math.cos(a) * dist, 0))
    c.rotation_euler = (math.pi / 2, 0, a)
    cam.lens = lente
    sc.render.resolution_x, sc.render.resolution_y = w_, h_
    sc.render.filepath = f"{salida}_{nombre}.png"
    bpy.ops.render.render(write_still=True)


for i, ang in enumerate((0, 90, 180, 270)):
    toma(f"giro{i}", ang, centro, alto * 2.6, 70, 400, 640)
cara = Vector((centro.x, centro.y, mx.z - alto * 0.085))
for i, ang in enumerate((0, 90, 180, 270)):
    toma(f"cara{i}", ang, cara, alto * 0.9, 110, 400, 400)
