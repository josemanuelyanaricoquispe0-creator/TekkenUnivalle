"""Aligera las figuras de publico. Uso: blender -b -P publico.py -- entrada.glb salida.glb"""
import sys, math, bpy
from mathutils import Vector, Matrix
ruta, salida = sys.argv[sys.argv.index("--") + 1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=ruta)
ms = [o for o in bpy.context.scene.objects if o.type == "MESH"]
for o in ms:
    o.data.transform(o.matrix_world)
    o.parent = None
    o.matrix_world = Matrix()
    n = len(o.data.polygons)
    if n > 2600:
        bpy.context.view_layer.objects.active = o
        m = o.modifiers.new("d", "DECIMATE")
        m.ratio = 2600 / n
        bpy.ops.object.modifier_apply(modifier="d")
pts = [v.co for o in ms for v in o.data.vertices]
mn = Vector([min(p[i] for p in pts) for i in range(3)])
mx = Vector([max(p[i] for p in pts) for i in range(3)])
M = Matrix.Rotation(math.radians(-90), 4, "Z") @ Matrix.Scale(1.72 / (mx.z - mn.z), 4) @ Matrix.Translation((-(mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -mn.z))
for o in ms:
    o.data.transform(M)
for o in list(bpy.context.scene.objects):
    if o.type != "MESH":
        bpy.data.objects.remove(o)
for img in bpy.data.images:
    if img.size[0] > 512:
        img.scale(512, 512)
        img.pack()
bpy.ops.export_scene.gltf(filepath=salida, export_format="GLB", export_animations=False)
print("PUBLICO", salida, sum(len(o.data.polygons) for o in ms))
