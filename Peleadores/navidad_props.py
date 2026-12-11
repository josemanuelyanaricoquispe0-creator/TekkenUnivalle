"""Aligera las piezas de Tripo del mapa de Navidad. Uso: blender -b -P navidad_props.py"""
import os
import bpy

ENTRADA = "D:/TekkenUnivalle/Escenarios/navidad/modelos"
SALIDA = "D:/TekkenUnivalle/Assets/Navidad"
# triangulos objetivo y lado de textura
PLAN = {"taller": (40000, 2048), "santa": (24000, 1024), "arbol": (26000, 1024), "trineo": (24000, 1024),
        "muneco": (6000, 512), "duende_a": (2600, 512), "duende_b": (2600, 512)}
os.makedirs(SALIDA, exist_ok=True)
for nombre, (tris, lado) in PLAN.items():
    ruta = f"{ENTRADA}/{nombre}.glb"
    if not os.path.exists(ruta):
        print("FALTA", nombre)
        continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=ruta)
    for o in list(bpy.context.scene.objects):
        if o.name.startswith("Icosphere"):
            bpy.data.objects.remove(o)
    for a in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
        for b in a.pose.bones:
            b.custom_shape = None
    mallas = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    total = sum(len(p.vertices) - 2 for o in mallas for p in o.data.polygons)
    if total > tris * 1.1:
        for o in mallas:
            bpy.context.view_layer.objects.active = o
            m = o.modifiers.new("menos", "DECIMATE")
            m.ratio = tris / total
            bpy.ops.object.modifier_move_to_index(modifier=m.name, index=0)
            bpy.ops.object.modifier_apply(modifier=m.name)
    for img in bpy.data.images:
        if img.size[0] > lado:
            img.scale(lado, lado)
            img.pack()
    for m in bpy.data.materials:
        if not m.use_nodes or "Principled BSDF" not in m.node_tree.nodes:
            continue
        nt = m.node_tree
        b = nt.nodes["Principled BSDF"]
        for e in ("Roughness", "Metallic", "Normal"):
            for l in list(b.inputs[e].links):
                nt.links.remove(l)
        b.inputs["Roughness"].default_value = 0.7
        b.inputs["Metallic"].default_value = 0.0
        # un poco de luz propia para que la noche no apague los colores
        color = b.inputs["Base Color"]
        if color.links:
            nt.links.new(color.links[0].from_socket, b.inputs["Emission Color"])
            b.inputs["Emission Strength"].default_value = 0.3 if nombre == "taller" else 0.07
    bpy.ops.export_scene.gltf(filepath=f"{SALIDA}/{nombre}.glb", export_format="GLB", export_image_format="JPEG",
                              export_animations=False)
    print("PIEZA", nombre, total, "->", sum(len(p.vertices) - 2 for o in mallas for p in o.data.polygons))
