import sys, bpy
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=sys.argv[sys.argv.index("--")+1])
for o in bpy.context.scene.objects:
    print("OBJ", o.type, o.name, [round(v,3) for v in o.matrix_world.translation])
    if o.type == "ARMATURE":
        for b in o.data.bones:
            h = o.matrix_world @ b.head_local
            print("HUESO", b.name, "<", b.parent.name if b.parent else "-", [round(v,3) for v in h])
