"""Convierte un escenario .blend en GLB ligero + cielo + luces para Unity.
Uso: blender -b -P exportar_unity.py -- <informatica|tecnologia|entrada>
"""
import sys, json, math, os
import numpy as np
import bpy
from mathutils import Vector

BASE = "D:/TekkenUnivalle/Escenarios/blender"
DEST = "D:/TekkenUnivalle/Assets/Escenarios"
nombre = sys.argv[sys.argv.index("--") + 1]
os.makedirs(DEST, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=f"{BASE}/{nombre}.blend")
sc = bpy.context.scene


def a_srgb(c):
    return [12.92 * v if v <= 0.0031308 else 1.055 * v ** (1 / 2.4) - 0.055 for v in c[:3]]


def u(v):
    """Coordenadas Blender a Unity (via glTF)."""
    return [round(-v[0], 4), round(v[2], 4), round(-v[1], 4)]


def imagen(nombre_img, arr):
    h, w = arr.shape[:2]
    img = bpy.data.images.new(nombre_img, w, h, alpha=True)
    rgba = np.ones((h, w, 4), np.float32)
    rgba[..., :3] = arr
    img.pixels.foreach_set(rgba.ravel())
    img.pack()
    return img


def poner_textura(m, img):
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    for l in list(b.inputs["Base Color"].links):
        nt.links.remove(l)
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = img
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"])


# ---- materiales: lo procedural se hornea o se aplana
baldosas = {}
for m in bpy.data.materials:
    if not m.use_nodes or "Principled BSDF" not in m.node_tree.nodes:
        continue
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    mojado = bool(b.inputs["Roughness"].links)
    for socket in ("Roughness", "Normal"):
        for l in list(b.inputs[socket].links):
            nt.links.remove(l)
    if mojado:
        b.inputs["Roughness"].default_value = 0.16
    ladrillo = next((n for n in nt.nodes if n.type == "TEX_BRICK"), None)
    rampa = next((n for n in nt.nodes if n.type == "VALTORGB"), None)
    gris = next((n for n in nt.nodes if n.type == "RGBTOBW"), None)
    if ladrillo:
        c1, c2, j = (np.array(a_srgb(ladrillo.inputs[k].default_value)) for k in ("Color1", "Color2", "Mortar"))
        ancho, alto = ladrillo.inputs["Brick Width"].default_value, ladrillo.inputs["Row Height"].default_value
        n = 512
        rng = np.random.default_rng(len(m.name))
        yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
        fila = (yy // 64).astype(int)
        x2 = (xx + (fila % 2) * 64) % n
        col = (x2 // 128).astype(int)
        mezcla = rng.random((8, 4))[fila, col][..., None]
        arr = c1 + (c2 - c1) * mezcla + (rng.random((n, n, 1)) - 0.5) * 0.06
        junta = (yy % 64 < 3) | (x2 % 128 < 3)
        arr[junta] = j
        poner_textura(m, imagen("tex_" + m.name, np.clip(arr, 0, 1)))
        baldosas[m.name] = (ancho * 4, alto * 8)
    elif gris and rampa:
        orig = next(n for n in nt.nodes if n.type == "TEX_IMAGE").image
        w, h = orig.size
        px = np.array(orig.pixels[:], np.float32).reshape(h, w, 4)[..., :3]
        lum = px @ np.array([0.2126, 0.7152, 0.0722], np.float32)
        lum = np.where(lum <= 0.04045, lum / 12.92, ((lum + 0.055) / 1.055) ** 2.4)
        e0, e1 = rampa.color_ramp.elements[0], rampa.color_ramp.elements[1]
        t = np.clip((lum - e0.position) / (e1.position - e0.position), 0, 1)[..., None]
        c0, c1 = np.array(a_srgb(e0.color)), np.array(a_srgb(e1.color))
        poner_textura(m, imagen("tex_logo", c0 + (c1 - c0) * t))
    elif rampa and any(n.type == "TEX_NOISE" for n in nt.nodes):
        for l in list(b.inputs["Base Color"].links):
            nt.links.remove(l)
        e = rampa.color_ramp.elements
        b.inputs["Base Color"].default_value = [(e[0].color[i] + e[-1].color[i]) / 2 for i in range(3)] + [1]

# ---- hojas: un tercio de las caras, mas grandes
for me in list(bpy.data.meshes):
    if me.name.startswith("copa_") and me.users:
        verts, caras, mats = [], [], []
        for i, p in enumerate(me.polygons):
            if i % 3:
                continue
            pts = [me.vertices[v].co for v in p.vertices]
            c = sum(pts, Vector()) / len(pts)
            n0 = len(verts)
            verts += [c + (q - c) * 1.75 for q in pts]
            caras.append(list(range(n0, n0 + len(pts))))
            mats.append(p.material_index)
        materiales = list(me.materials)
        me.clear_geometry()
        me.from_pydata(verts, [], caras)
        for k, mi in enumerate(mats):
            me.polygons[k].material_index = mi

# ---- unir por material (incluye textos, biseles e instancias)
grupos = {}
dg = bpy.context.evaluated_depsgraph_get()
originales = [o for o in sc.objects if o.type in {"MESH", "FONT"} and not o.hide_render]
for o in originales:
    ev = o.evaluated_get(dg)
    me = ev.to_mesh()
    if not me or not me.polygons:
        ev.to_mesh_clear()
        continue
    M = ev.matrix_world
    co = [M @ v.co for v in me.vertices]
    uvs = me.uv_layers.active.data if me.uv_layers.active else None
    mapa = {}
    for p in me.polygons:
        if not me.materials or p.material_index >= len(me.materials):
            continue
        mat = me.materials[p.material_index]
        if mat is None:
            continue
        clave = mat.original.name
        g = grupos.setdefault(clave, {"v": [], "f": [], "uv": [], "s": [], "mat": mat.original})
        cara = []
        for vi in p.vertices:
            k = (clave, vi)
            if k not in mapa or clave in baldosas:
                mapa[k] = len(g["v"])
                g["v"].append(co[vi])
            cara.append(mapa[k])
        g["f"].append(cara)
        g["s"].append(p.use_smooth)
        if clave in baldosas:
            tw, th = baldosas[clave]
            n = (M.to_3x3() @ p.normal).normalized()
            for vi in p.vertices:
                q = co[vi]
                if abs(n.z) > 0.7:
                    g["uv"].append((q.x / tw, q.y / th))
                else:
                    g["uv"].append(((q.x + q.y) / tw, q.z / th))
        elif uvs:
            g["uv"] += [tuple(uvs[li].uv) for li in p.loop_indices]
        else:
            g["uv"] += [(0.0, 0.0)] * len(p.vertices)
    ev.to_mesh_clear()

for o in list(sc.objects):
    if o.type != "LIGHT":
        pass
luces = []
for o in sc.objects:
    if o.type != "LIGHT":
        continue
    l = o.data
    d = {"tipo": l.type, "color": [round(v, 3) for v in a_srgb(list(l.color))], "energia": l.energy,
         "pos": u(o.matrix_world.translation),
         "dir": u(o.matrix_world.to_3x3() @ Vector((0, 0, -1)))}
    luces.append(d)

for o in list(sc.objects):
    bpy.data.objects.remove(o)

total = 0
for clave, g in grupos.items():
    me = bpy.data.meshes.new(clave)
    me.from_pydata(g["v"], [], g["f"])
    capa = me.uv_layers.new(name="UVMap")
    if len(capa.data) == len(g["uv"]):
        capa.data.foreach_set("uv", np.array(g["uv"], np.float32).ravel())
    me.polygons.foreach_set("use_smooth", np.array(g["s"], bool))
    me.materials.append(g["mat"])
    me.update()
    o = bpy.data.objects.new(clave, me)
    sc.collection.objects.link(o)
    total += len(g["f"])

bpy.ops.export_scene.gltf(filepath=f"{DEST}/{nombre}.glb", export_format="GLB", export_cameras=False,
                          export_lights=False, export_yup=True, export_image_format="AUTO")

with open(f"{DEST}/{nombre}_luces.json", "w") as f:
    json.dump({"luces": luces}, f)

# ---- cielo panoramico (solo el mundo)
for o in list(sc.objects):
    bpy.data.objects.remove(o)
cam = bpy.data.cameras.new("pano")
cam.type = "PANO"
cam.panorama_type = "EQUIRECTANGULAR"
c = bpy.data.objects.new("pano", cam)
sc.collection.objects.link(c)
sc.camera = c
c.rotation_euler = (math.pi / 2, 0, 0)
sc.render.resolution_x, sc.render.resolution_y = 2048, 1024
sc.cycles.samples = 16
sc.view_settings.view_transform = "Standard"
sc.view_settings.exposure = 0
sc.render.filepath = f"{DEST}/{nombre}_cielo.png"
bpy.ops.render.render(write_still=True)
print("EXPORTADO", nombre, "caras", total, "materiales", len(grupos), "luces", len(luces))
