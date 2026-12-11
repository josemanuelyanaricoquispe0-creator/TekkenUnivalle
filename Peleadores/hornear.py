"""Peleador listo para Unity: animaciones de Tripo con la rotacion completa de cada hueso,
expresiones de la cara y piel mate.
Uso: blender -b -P hornear.py -- rig.glb salida.glb estatura [prueba_cara.png]"""
import sys, os, glob, math, json
import bpy
from mathutils import Vector, Matrix, Quaternion

AQUI = "D:/TekkenUnivalle/Peleadores/animaciones"
ruta, salida, estatura = sys.argv[sys.argv.index("--") + 1:][:3]
resto = sys.argv[sys.argv.index("--") + 4:]
estatura = float(estatura)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 24
bpy.ops.import_scene.gltf(filepath=ruta)
sc = bpy.context.scene
for o in list(sc.objects):
    if o.name.startswith("Icosphere"):
        bpy.data.objects.remove(o)
arm = next(o for o in sc.objects if o.type == "ARMATURE")
mallas = [o for o in sc.objects if o.type == "MESH"]
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)
arm.animation_data_clear()
for b in arm.pose.bones:
    b.custom_shape = None
    b.rotation_mode = "QUATERNION"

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

# orden de padres a hijos
orden = []


def bajar(b):
    orden.append(b.name)
    for h in b.children:
        bajar(h)


for b in arm.data.bones:
    if b.parent is None:
        bajar(b)
reposo = {b.name: b.matrix_local.copy() for b in arm.data.bones}

# ------------------------------------------------------------- expresiones
ojo_i, ojo_d = reposo["L_Eye"].translation, reposo["R_Eye"].translation
ojos_z, frente_x = (ojo_i.z + ojo_d.z) / 2, (ojo_i.x + ojo_d.x) / 2


def suave(d, radio):
    t = max(0.0, 1.0 - d / radio)
    return t * t * (3 - 2 * t)


def ojos_cafes(radio=0.0048):
    """Oscurece el iris en la textura (variable OJOS_CAFES=1): Tripo a veces los deja grises."""
    import numpy as np
    for o in mallas:
        nt = o.data.materials[0].node_tree
        entrada = nt.nodes["Principled BSDF"].inputs["Base Color"]
        img = entrada.links[0].from_node.image
        w, h = img.size
        px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
        peso = np.zeros((h, w), dtype=np.float32)
        uv = o.data.uv_layers.active.data
        mundo = [o.matrix_world @ v.co for v in o.data.vertices]
        o.data.calc_loop_triangles()
        for tri in o.data.loop_triangles:
            p = [mundo[i] for i in tri.vertices]
            for e in (ojo_i, ojo_d):
                c = (p[0] + p[1] + p[2]) / 3
                if abs(c.y - e.y) > 0.015 or abs(c.z - e.z) > 0.015 or c.x < e.x - 0.01 or c.x > e.x + 0.03:
                    continue
                t = np.array([[uv[l].uv.x * w, uv[l].uv.y * h] for l in tri.loops])
                x0, y0 = np.floor(t.min(0)).astype(int)
                x1, y1 = np.ceil(t.max(0)).astype(int)
                d = (t[1, 1] - t[2, 1]) * (t[0, 0] - t[2, 0]) + (t[2, 0] - t[1, 0]) * (t[0, 1] - t[2, 1])
                if abs(d) < 1e-9:
                    continue
                for y in range(max(0, y0), min(h, y1 + 1)):
                    for x in range(max(0, x0), min(w, x1 + 1)):
                        a = ((t[1, 1] - t[2, 1]) * (x + .5 - t[2, 0]) + (t[2, 0] - t[1, 0]) * (y + .5 - t[2, 1])) / d
                        b = ((t[2, 1] - t[0, 1]) * (x + .5 - t[2, 0]) + (t[0, 0] - t[2, 0]) * (y + .5 - t[2, 1])) / d
                        if a < -0.05 or b < -0.05 or a + b > 1.05:
                            continue
                        q = p[0] * a + p[1] * b + p[2] * (1 - a - b)
                        r = ((q.y - e.y) ** 2 + (q.z - e.z) ** 2) ** 0.5
                        peso[y, x] = max(peso[y, x], min(1.0, max(0.0, (radio - r) / (radio * 0.3))))
        cafe = px[..., :3] * np.array([0.72, 0.52, 0.40], dtype=np.float32)
        px[..., :3] += (cafe - px[..., :3]) * peso[..., None]
        img.pixels.foreach_set(px.ravel())
        img.pack()
        print("  iris", int((peso > 0).sum()), "pixeles")


if os.environ.get("OJOS_CAFES"):
    ojos_cafes()


for o in mallas:
    o.shape_key_add(name="Base", from_mix=False)
    inv = o.matrix_world.inverted()
    mundo = [o.matrix_world @ v.co for v in o.data.vertices]

    def clave(nombre, mover):
        k = o.shape_key_add(name=nombre, from_mix=False)
        n = 0
        for i, p in enumerate(mundo):
            if p.z < ojos_z - 0.12 or p.x < frente_x - 0.04 or abs(p.y) > 0.07:
                continue
            q = mover(p)
            if q is not None:
                k.data[i].co = inv @ q
                n += 1
        print("  clave", nombre, n)

    boca_z = ojos_z - 0.043

    def boca(p):
        # la mandibula baja: pesa desde la linea de la boca hasta el menton
        if p.z > boca_z + 0.001 or p.z < boca_z - 0.045 or p.x < frente_x - 0.022:
            return None
        w = suave(abs(p.y), 0.04) * min(1.0, (boca_z + 0.001 - p.z) / 0.004) * suave(max(0, boca_z - 0.012 - p.z), 0.034)
        return p + Vector((-0.001 * w, 0, -0.0055 * w))

    def ojos(p):
        for e in (ojo_i, ojo_d):
            d = math.hypot(p.y - e.y, (p.z - e.z) * 1.8)
            if d < 0.02 and p.x > e.x - 0.012:
                w = suave(d, 0.02)
                return p + Vector((0, 0, (e.z - 0.0015 - p.z) * 0.85 * min(1, w * 1.8)))
        return None

    def ceno(p):
        if p.z < ojos_z + 0.006 or p.z > ojos_z + 0.032 or p.x < frente_x - 0.02:
            return None
        w = suave(abs(p.z - ojos_z - 0.016), 0.016) * suave(abs(p.y), 0.055)
        return p + Vector((0.0005 * w, 0, -0.0038 * w))

    def sonrisa(p):
        # las comisuras de la boca suben y se abren
        if abs(p.z - (boca_z + 0.003)) > 0.014 or p.x < frente_x - 0.024:
            return None
        w = suave(abs(abs(p.y) - 0.024), 0.02) * suave(abs(p.z - (boca_z + 0.003)), 0.014)
        lado = 1 if p.y > 0 else -1
        return p + Vector((0, 0.0038 * w * lado, 0.0042 * w))

    def cejas(p):
        if p.z < ojos_z + 0.006 or p.z > ojos_z + 0.034 or p.x < frente_x - 0.02:
            return None
        w = suave(abs(p.z - ojos_z - 0.018), 0.017) * suave(abs(p.y), 0.06)
        return p + Vector((0, 0, 0.0042 * w))

    clave("boca", boca)
    clave("sonrisa", sonrisa)
    clave("cejas", cejas)
    clave("ojos", ojos)
    clave("ceno", ceno)

# ------------------------------------------------------------- animaciones
pistas = []
for archivo in sorted(glob.glob(AQUI + "/*.glb")):
    nombre = os.path.splitext(os.path.basename(archivo))[0]
    antes = set(sc.objects)
    acciones_antes = set(bpy.data.actions)
    bpy.ops.import_scene.gltf(filepath=archivo)
    nuevos = [o for o in sc.objects if o not in antes]
    fuente = next(o for o in nuevos if o.type == "ARMATURE")
    clip = next(a for a in bpy.data.actions if a not in acciones_antes)
    ini, fin = (int(round(v)) for v in clip.frame_range)
    reposo_f = {b.name: b.matrix_local.copy() for b in fuente.data.bones}

    # rumbo: los golpes se giran para impactar hacia delante (+X)
    rumbo = 0.0
    if nombre in ("front_kick", "box1", "box2", "alta", "llave"):
        mejor = -9
        sc.frame_set(ini)
        base = {n: fuente.pose.bones[n].head - fuente.pose.bones["Hip"].head for n in ("L_Hand", "R_Hand", "L_Foot", "R_Foot")}
        for f in range(ini, fin + 1):
            sc.frame_set(f)
            for n, b0 in base.items():
                e = fuente.pose.bones[n].head - fuente.pose.bones["Hip"].head
                alcance = math.hypot(e.x, e.y) - math.hypot(b0.x, b0.y) + (e.z - b0.z) * 0.5
                if alcance > mejor:
                    mejor, rumbo = alcance, math.atan2(e.y, e.x)
    giro = Matrix.Rotation(-rumbo, 3, "Z")

    destino = bpy.data.actions.new(nombre + "_d")
    arm.animation_data_create()
    arm.animation_data.action = destino
    previo = {}
    for f in range(ini, fin + 1):
        sc.frame_set(f)
        mundo = {}
        for n in orden:
            if n in fuente.pose.bones:
                delta = fuente.pose.bones[n].matrix.to_3x3().normalized() @ reposo_f[n].to_3x3().normalized().inverted()
                mundo[n] = giro @ delta @ reposo[n].to_3x3()
            else:
                mundo[n] = reposo[n].to_3x3()
        # la raiz solo sube y baja: el avance lo pone el juego
        cadera = fuente.pose.bones["Hip"].head - reposo_f["Hip"].translation
        for n in orden:
            hueso = arm.data.bones[n]
            pb = arm.pose.bones[n]
            if hueso.parent:
                p = hueso.parent.name
                relativa = reposo[p].to_3x3().inverted() @ reposo[n].to_3x3()
                local = relativa.inverted() @ mundo[p].inverted() @ mundo[n]
            else:
                local = reposo[n].to_3x3().inverted() @ mundo[n]
            q = local.to_quaternion()
            if n in previo:
                q.make_compatible(previo[n])
            previo[n] = q
            pb.rotation_quaternion = q
            pb.keyframe_insert("rotation_quaternion", frame=f)
            if n == "Hip":
                relativa = reposo[hueso.parent.name].to_3x3().inverted() @ reposo[n].to_3x3()
                en_padre = mundo[hueso.parent.name].inverted() @ Vector((0, 0, cadera.z))
                pb.location = relativa.inverted() @ en_padre
                pb.keyframe_insert("location", frame=f)
    for o in nuevos:
        bpy.data.objects.remove(o)
    bpy.data.actions.remove(clip)
    destino.name = nombre
    pistas.append((nombre, destino, ini))
    print("ANIM", nombre, fin - ini + 1, "rumbo", round(math.degrees(rumbo)))

arm.animation_data.action = None
for nombre, accion, ini in pistas:
    pista = arm.animation_data.nla_tracks.new()
    pista.name = nombre
    tira = pista.strips.new(nombre, 0, accion)
    tira.name = nombre
    pista.mute = False
for pb in arm.pose.bones:
    pb.rotation_quaternion = Quaternion()
    pb.location = Vector()

# ------------------------------------------------------------- escala y frente
pts = [o.matrix_world @ v.co for o in mallas for v in o.data.vertices]
alto = max(p.z for p in pts) - min(p.z for p in pts)
suelo = min(p.z for p in pts)
c = reposo["Hip"].translation
M = (Matrix.Rotation(math.radians(-90), 4, "Z") @ Matrix.Scale(estatura / alto, 4) @ Matrix.Translation((-c.x, -c.y, -suelo)))
madre = bpy.data.objects.new("Raiz", None)
sc.collection.objects.link(madre)
for o in list(sc.objects):
    if o.parent is None and o is not madre:
        base = o.matrix_world.copy()
        o.parent = madre
        o.matrix_parent_inverse = Matrix()
        o.matrix_basis = base
madre.matrix_world = M

bpy.ops.export_scene.gltf(filepath=salida, export_format="GLB", export_animations=True, export_animation_mode="NLA_TRACKS",
                          export_morph=True, export_cameras=False, export_lights=False, export_force_sampling=True,
                          export_optimize_animation_size=False)
print("LISTO", salida, len(pistas))

if resto:
    # cara de cerca con cada expresion, para revisarlas
    for t in list(arm.animation_data.nla_tracks):
        arm.animation_data.nla_tracks.remove(t)
    arm.animation_data_clear()
    for pb in arm.pose.bones:
        pb.rotation_quaternion = Quaternion()
        pb.location = Vector()
    bpy.context.view_layer.update()
    cam = bpy.data.cameras.new("c")
    cam.type, cam.ortho_scale = "ORTHO", 0.36 * estatura / 1.72
    co = bpy.data.objects.new("c", cam)
    sc.collection.objects.link(co)
    sc.camera = co
    cabeza = madre.matrix_world @ ((ojo_i + ojo_d) / 2)
    co.location, co.rotation_euler = (cabeza.x, -3, cabeza.z - 0.05), (math.pi / 2, 0, 0)
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light, sc.display.shading.color_type = "STUDIO", "TEXTURE"
    sc.render.resolution_x, sc.render.resolution_y = 320, 320
    for nombre in ("Base", "boca", "ojos", "ceno", "sonrisa", "cejas"):
        for o in mallas:
            for k in o.data.shape_keys.key_blocks:
                k.value = 1.0 if k.name == nombre else 0.0
        sc.render.filepath = f"{resto[0]}_{nombre}.png"
        bpy.ops.render.render(write_still=True)
