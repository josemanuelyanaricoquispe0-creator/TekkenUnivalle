"""Convierte los clips de Tripo (esqueleto biped) a poses que el juego entiende.
Uso: blender -b -P convertir.py [-- --hoja]
Escribe Juego/Assets/Resources/Animaciones.json y, con --hoja, una lamina por clip."""
import sys, os, json, math, glob
import bpy
from mathutils import Vector, Matrix

AQUI = "D:/TekkenUnivalle/Peleadores/animaciones"
SALIDA = "D:/TekkenUnivalle/Assets/Resources/Animaciones.json"
HOJA = "--hoja" in sys.argv
PERSONAJE = "D:/TekkenUnivalle/Peleadores/Erick/modelos/erick_rig.glb"


def c(v):
    """De Blender (frente +X, arriba +Z) al espacio del peleador (x derecha, y arriba, z adelante)."""
    return Vector((-v.y, v.z, v.x))


def rotar_x(v, grados):
    a = math.radians(grados)
    return Vector((v.x, v.y * math.cos(a) - v.z * math.sin(a), v.y * math.sin(a) + v.z * math.cos(a)))


clips, hojas = [], []
for ruta in sorted(glob.glob(AQUI + "/*.glb")):
    nombre = os.path.splitext(os.path.basename(ruta))[0]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=ruta)
    sc = bpy.context.scene
    arm = next(o for o in sc.objects if o.type == "ARMATURE")
    accion = bpy.data.actions[0]
    ini, fin = (int(round(v)) for v in accion.frame_range)
    cuadros = []
    for f in range(ini, fin + 1):
        sc.frame_set(f)

        def h(n):
            return c(arm.matrix_world @ arm.pose.bones[n].head)

        espina = (h("Spine02") - h("Hip")).normalized()
        caderas = h("R_Thigh") - h("L_Thigh")
        hombros = h("R_Upperarm") - h("L_Upperarm")
        giro = math.degrees(math.atan2(-caderas.z, caderas.x))
        torso = (math.degrees(math.atan2(-hombros.z, hombros.x)) - giro + 180) % 360 - 180
        cabeceo = math.degrees(math.atan2(espina.z, espina.y))
        pecho, inclina = (cabeceo, 0.0) if abs(cabeceo) > 50 else (0.0, cabeceo)
        ladea = -math.degrees(math.atan2(espina.x, abs(espina.y) + 0.3))
        dirs = []
        for a, b in (("L_Upperarm", "L_Forearm"), ("L_Forearm", "L_Hand"), ("R_Upperarm", "R_Forearm"), ("R_Forearm", "R_Hand"),
                     ("L_Thigh", "L_Calf"), ("L_Calf", "L_Foot"), ("R_Thigh", "R_Calf"), ("R_Calf", "R_Foot")):
            dirs.append(rotar_x((h(b) - h(a)).normalized(), -pecho))
        cadera = h("Hip")
        extremos = [h(n) - cadera for n in ("L_Hand", "R_Hand", "L_Foot", "R_Foot")]
        cuadros.append({"v": [giro, inclina, ladea, torso, pecho], "d": dirs, "cadera": cadera, "ext": extremos})

    # cuadro de impacto: la mano o el pie que mas se estira hacia delante respecto al primer cuadro
    mejor, impacto, miembro = -9, len(cuadros) // 2, 0
    for i, q in enumerate(cuadros):
        for m in range(4):
            alcance = q["ext"][m].z - cuadros[0]["ext"][m].z + (q["ext"][m].y - cuadros[0]["ext"][m].y) * 0.5
            if alcance > mejor:
                mejor, impacto, miembro = alcance, i, m
    # los golpes se giran para que impacten hacia el frente
    if nombre in ("front_kick", "box1", "box2", "alta"):
        e = cuadros[impacto]["ext"][miembro]
        rumbo = math.atan2(e.x, e.z)

        def girar(v):
            return Vector((v.x * math.cos(rumbo) - v.z * math.sin(rumbo), v.y, v.x * math.sin(rumbo) + v.z * math.cos(rumbo)))

        for q in cuadros:
            q["d"] = [girar(d) for d in q["d"]]
            q["v"][0] = (q["v"][0] - math.degrees(rumbo) + 180) % 360 - 180
        print("  girado", round(math.degrees(rumbo)))
    base = cuadros[0]["cadera"]
    datos = []
    for q in cuadros:
        datos += [round(x, 4) for x in q["v"]]
        for d in q["d"]:
            datos += [round(d.x, 4), round(d.y, 4), round(d.z, 4)]
        datos.append(round(q["cadera"].y - base.y, 4))
    fps = sc.render.fps
    clips.append({"nombre": nombre, "fps": fps, "n": len(cuadros), "impacto": impacto, "datos": datos})
    print(f"CLIP {nombre} cuadros={len(cuadros)} fps={fps} impacto={impacto} miembro={['mano_i','mano_d','pie_i','pie_d'][miembro]} alcance={mejor:.2f}")

    if HOJA:
        # el mismo movimiento aplicado al modelo, en 8 momentos
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=PERSONAJE)
        sc = bpy.context.scene
        per = next(o for o in sc.objects if o.type == "ARMATURE")
        for o in list(sc.objects):
            if o.name.startswith("Icosphere"):
                bpy.data.objects.remove(o)
        antes = set(sc.objects)
        bpy.ops.import_scene.gltf(filepath=ruta)
        nuevos = [o for o in sc.objects if o not in antes]
        acc = [a for a in bpy.data.actions][-1]
        for o in nuevos:
            bpy.data.objects.remove(o)
        per.animation_data_create()
        per.animation_data.action = acc
        if hasattr(per.animation_data, "action_slot") and acc.slots:
            per.animation_data.action_slot = acc.slots[0]
        cam = bpy.data.cameras.new("c")
        cam.type, cam.ortho_scale = "ORTHO", 1.5
        co = bpy.data.objects.new("c", cam)
        sc.collection.objects.link(co)
        sc.camera = co
        co.location, co.rotation_euler = (0.05, -4, 0.55), (math.pi / 2, 0, 0)
        sc.render.engine = "BLENDER_WORKBENCH"
        sc.display.shading.light, sc.display.shading.color_type = "STUDIO", "TEXTURE"
        sc.render.resolution_x, sc.render.resolution_y = 240, 240
        carpeta = AQUI + "/hojas"
        os.makedirs(carpeta, exist_ok=True)
        for k in range(8):
            sc.frame_set(ini + round(k * (fin - ini) / 7))
            sc.render.filepath = f"{carpeta}/{nombre}_{k}.png"
            bpy.ops.render.render(write_still=True)

os.makedirs(os.path.dirname(SALIDA), exist_ok=True)
with open(SALIDA, "w") as f:
    json.dump({"clips": clips}, f)
print("GUARDADO", len(clips))
