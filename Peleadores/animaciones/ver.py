import sys, bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=sys.argv[sys.argv.index("--")+1])
for o in bpy.context.scene.objects: print("OBJ", o.type, o.name, len(o.data.bones) if o.type=="ARMATURE" else "")
for a in bpy.data.actions: print("ACCION", a.name, [round(v) for v in a.frame_range], "fps", bpy.context.scene.render.fps)
