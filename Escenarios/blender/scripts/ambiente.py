"""Version de pelea: luz dramatica, piso mojado, objetos y particulas."""
import math, random, os
import bpy
from mathutils import Vector, Matrix
import comun
from comun import *

PROPS = BASE + "/props"


def luz_color(nombre, color, fuerza):
    return mat(nombre, color, 0.5, 0.0, fuerza)


def limpiar_luz():
    for o in list(bpy.context.scene.objects):
        if o.name.startswith(("sol", "camara_pelea")):
            bpy.data.objects.remove(o)


def punto(loc, color, vatios, radio=0.2):
    l = bpy.data.lights.new("punto", "POINT")
    l.energy, l.color, l.shadow_soft_size = vatios, [c / 255 for c in color], radio
    objeto("punto", l, None, loc)


def sol(color, energia, elev, giro):
    l = bpy.data.lights.new("sol_drama", "SUN")
    l.energy, l.color, l.angle = energia, [c / 255 for c in color], math.radians(2)
    objeto("sol_drama", l, None, rot=(math.radians(90 - elev), 0, math.radians(giro)))


def cielo_drama(horizonte, medio, cenit, nube, cobertura=0.5, fuerza=1.0, estrellas=False):
    w = bpy.data.worlds.new("cielo_drama")
    bpy.context.scene.world = w
    w.use_nodes = True
    nt = w.node_tree
    n, ln = nt.nodes.new, nt.links.new
    tc = n("ShaderNodeTexCoord")
    sep = n("ShaderNodeSeparateXYZ")
    ln(tc.outputs["Generated"], sep.inputs[0])
    grad = n("ShaderNodeValToRGB")
    e = grad.color_ramp.elements
    e[0].position, e[0].color = 0.0, lin(horizonte)
    e[1].position, e[1].color = 0.62, lin(cenit)
    grad.color_ramp.elements.new(0.2).color = lin(medio)
    ln(sep.outputs["Z"], grad.inputs[0])
    mp = n("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (1, 1, 3.2)
    ln(tc.outputs["Generated"], mp.inputs["Vector"])
    ruido = n("ShaderNodeTexNoise")
    ruido.inputs["Scale"].default_value = 2.6
    ruido.inputs["Detail"].default_value = 12
    ruido.inputs["Roughness"].default_value = 0.65
    ln(mp.outputs[0], ruido.inputs["Vector"])
    nubes = n("ShaderNodeValToRGB")
    nubes.color_ramp.elements[0].position = cobertura
    nubes.color_ramp.elements[1].position = cobertura + 0.17
    ln(ruido.outputs["Fac"], nubes.inputs[0])
    mix = n("ShaderNodeMix")
    mix.data_type = "RGBA"
    ln(nubes.outputs["Color"], mix.inputs[0])
    ln(grad.outputs[0], mix.inputs[6])
    mix.inputs[7].default_value = lin(nube)
    salida = mix.outputs[2]
    if estrellas:
        vor = n("ShaderNodeTexVoronoi")
        vor.inputs["Scale"].default_value = 190
        ln(tc.outputs["Generated"], vor.inputs["Vector"])
        corte = n("ShaderNodeMath")
        corte.operation = "LESS_THAN"
        corte.inputs[1].default_value = 0.07
        ln(vor.outputs["Distance"], corte.inputs[0])
        suma = n("ShaderNodeMix")
        suma.data_type, suma.blend_type = "RGBA", "ADD"
        ln(corte.outputs[0], suma.inputs[0])
        ln(salida, suma.inputs[6])
        suma.inputs[7].default_value = (2.5, 2.7, 3.0, 1)
        salida = suma.outputs[2]
    bg = nt.nodes["Background"]
    ln(salida, bg.inputs["Color"])
    bg.inputs["Strength"].default_value = fuerza


def mojar(nombre, charco=0.42, seco=0.45, escala=0.16):
    """Charcos: zonas con poca rugosidad sobre un material de piso."""
    m = comun._mats[nombre]
    nt = m.node_tree
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    r = nt.nodes.new("ShaderNodeTexNoise")
    r.inputs["Scale"].default_value = escala
    r.inputs["Detail"].default_value = 5
    nt.links.new(geo.outputs["Position"], r.inputs["Vector"])
    mr = nt.nodes.new("ShaderNodeMapRange")
    mr.inputs["From Min"].default_value = charco
    mr.inputs["From Max"].default_value = charco + 0.14
    mr.inputs["To Min"].default_value = 0.025
    mr.inputs["To Max"].default_value = seco
    nt.links.new(r.outputs["Fac"], mr.inputs["Value"])
    b = nt.nodes["Principled BSDF"]
    nt.links.new(mr.outputs[0], b.inputs["Roughness"])
    b.inputs["Specular IOR Level"].default_value = 0.8


def aro(cx, cy, r, grosor, material, z=0.012, n=96):
    v, f = [], []
    for i in range(n):
        a = 2 * math.pi * i / n
        for rr in (r - grosor / 2, r + grosor / 2):
            v.append((cx + rr * math.cos(a), cy + rr * math.sin(a), z))
    for i in range(n):
        a, b = 2 * i, 2 * ((i + 1) % n)
        f.append((a, a + 1, b + 1, b))
    malla("aro", v, f, material)


def emblema(cy, material):
    for r, g in ((5.6, 0.16), (5.1, 0.05), (3.0, 0.09)):
        aro(0, cy, r, g, material)
    for i in range(24):
        a = 2 * math.pi * i / 24
        caja(4.1 * math.cos(a), cy + 4.1 * math.sin(a), 0.01, 1.2, 0.07, 0.004, material, rz=a)
    o = logo((0, cy, 0.016), 2.6)
    o.rotation_euler = (-math.pi / 2, 0, 0)
    b = comun._mats["logo"].node_tree.nodes["Principled BSDF"]
    b.inputs["Specular IOR Level"].default_value = 0.1
    b.inputs["Roughness"].default_value = 0.9


def particulas(material, n, tam, x=24, y=(-26, 4), z=(0.02, 11), semilla=3, suelo=0.4):
    rnd = random.Random(semilla)
    v, f = [], []
    for _ in range(n):
        p = Vector((rnd.uniform(-x, x), rnd.uniform(*y), rnd.uniform(*z)))
        if rnd.random() < suelo:
            p.z = 0.025
            q = Matrix.Rotation(rnd.uniform(0, 6.28), 3, "Z")
        else:
            q = Matrix.Rotation(rnd.uniform(0, 6.28), 3, "Z") @ Matrix.Rotation(rnd.uniform(0, 3.14), 3, "X")
        s = tam * rnd.uniform(0.6, 1.4)
        i = len(v)
        for c in ((-s, 0, 0), (0, -s * 0.55, 0), (s, 0, 0), (0, s * 0.55, 0)):
            v.append(p + q @ Vector(c))
        f.append((i, i + 1, i + 2, i + 3))
    malla("particulas", v, f, material)


def prop(archivo, alto, x, y, giro=0.0, base=0.0):
    """Importa un objeto de Tripo, lo escala a 'alto' metros y lo apoya en el piso."""
    ruta = f"{PROPS}/{archivo}.glb"
    if not os.path.exists(ruta):
        print("FALTA PROP", archivo)
        return None
    antes = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=ruta)
    nuevos = [o for o in bpy.context.scene.objects if o not in antes]
    mallas = [o for o in nuevos if o.type == "MESH"]
    bpy.context.view_layer.update()
    for o in mallas:
        o.data.transform(o.matrix_world)
        o.parent = None
        o.matrix_world = Matrix()
    for o in nuevos:
        if o not in mallas:
            bpy.data.objects.remove(o)
    pts = [v.co for o in mallas for v in o.data.vertices]
    mn = Vector([min(p[i] for p in pts) for i in range(3)])
    mx = Vector([max(p[i] for p in pts) for i in range(3)])
    s = alto / (mx.z - mn.z)
    centro = Matrix.Translation((-(mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -mn.z))
    for o in mallas:
        o.data.transform(Matrix.Scale(s, 4) @ centro)
        o.location = (x, y, base)
        o.rotation_euler = (0, 0, math.radians(giro))
    return mallas


def pantalla(loc, w, h, fondo, tinta, mensaje, rz=0.0, fuerza=2.2):
    x, y, z = loc
    caja(x, y + 0.12, z, w + 0.25, 0.18, h + 0.25, mat("marco_pantalla", (22, 22, 28), 0.3, 0.8), rz=rz)
    caja(x, y, z, w, 0.08, h, luz_color(f"pantalla_{fondo}", fondo, fuerza * 0.55), rz=rz)
    texto(mensaje, (x, y - 0.1, z), h * 0.3, luz_color(f"tinta_{tinta}", tinta, fuerza * 1.6), rz=rz,
          ancho_max=w * 0.88)


def guirnalda(p1, p2, material, n=28, caida=0.9, banderin=False, semilla=1):
    p1, p2 = Vector(p1), Vector(p2)
    pts = []
    for i in range(n + 1):
        p = p1.lerp(p2, i / n)
        p.z -= math.sin(math.pi * i / n) * caida
        pts.append(p)
    cable = mat("cable", (20, 20, 22), 0.5)
    for a, b in zip(pts, pts[1:]):
        barra(a, b, 0.012, cable, 4)
    for i, p in enumerate(pts[1:-1]):
        m = material[i % len(material)]
        if banderin:
            malla("banderin", [p + Vector((-0.22, 0, 0)), p + Vector((0.22, 0, 0)), p + Vector((0, 0, -0.5))],
                  [(0, 1, 2)], m)
        else:
            barra(p, p + Vector((0, 0, -0.16)), 0.07, m, 8, 0.03)


def estandarte(x, y, alto, mensaje):
    poste = mat("asta", (50, 50, 56), 0.3, 0.9)
    barra((x, y, 0), (x, y, alto), 0.09, poste)
    barra((x - 0.9, y, alto - 0.1), (x + 0.9, y, alto - 0.1), 0.05, poste)
    caja(x, y, alto - 2.4, 1.6, 0.06, 4.4, mat("tela_guinda", (150, 24, 48), 0.7))
    logo((x, y - 0.05, alto - 1.3), 0.62)
    o = texto(mensaje, (x, y - 0.08, alto - 3.3), 0.4, mat("tela_letra", (250, 244, 232), 0.6), ancho_max=2.4)
    o.rotation_euler = (math.pi / 2, -math.pi / 2, 0)


def brasero(x, y):
    piedra = mat_ruido("piedra", (96, 92, 90), (128, 122, 114), 3.0)
    barra((x, y, 0), (x, y, 1.0), 0.34, piedra, 8, 0.22)
    barra((x, y, 1.0), (x, y, 1.3), 0.3, piedra, 8, 0.52)
    rnd = random.Random(int(x * 10) + 99)
    llama = [luz_color("llama_a", (255, 120, 20), 9), luz_color("llama_b", (255, 200, 60), 14)]
    for i in range(14):
        p = Vector((x + rnd.uniform(-0.22, 0.22), y + rnd.uniform(-0.2, 0.2), 1.3))
        barra(p, p + Vector((rnd.uniform(-0.1, 0.1), 0, rnd.uniform(0.3, 0.8))), 0.09, llama[i % 2], 5, 0.004)
    punto((x, y - 0.4, 1.9), (255, 140, 50), 220)


def pelea_camara(y, z, lente, shift):
    camara((0, y, z), lente=lente, shift_y=shift)


# ------------------------------------------------------------ NOCHE DIGITAL
def noche_informatica():
    limpiar_luz()
    cielo_drama((54, 62, 130), (22, 34, 92), (6, 8, 34), (70, 92, 170), 0.52, 1.0, estrellas=True)
    sol((130, 160, 255), 1.1, 34, -35)
    # luna
    barra((-34, 120, 52), (-34, 121, 52), 11, luz_color("luna", (214, 228, 255), 2.2), 64)

    rnd = random.Random(21)
    encendidas = [luz_color("win_cian", (60, 190, 255), 1.5), luz_color("win_calida", (255, 196, 110), 1.8),
                  luz_color("win_violeta", (150, 90, 255), 1.2)]
    for o in bpy.context.scene.objects:
        if o.name.startswith("panel") and rnd.random() < 0.13:
            o.data.materials[0] = rnd.choice(encendidas)
    cian = luz_color("neon_cian", (0, 230, 255), 7)
    magenta = luz_color("neon_magenta", (255, 30, 160), 7)
    R, MEDIO, Y0 = 28.0, 0.66, 7.0
    for i in range(48):
        t0, t1 = -MEDIO + i * 2 * MEDIO / 48, -MEDIO + (i + 1) * 2 * MEDIO / 48
        for z, m in ((17.55, cian), (0.18, magenta)):
            a = (28.35 * math.sin(t0), Y0 + R - 28.35 * math.cos(t0), z)
            b = (28.35 * math.sin(t1), Y0 + R - 28.35 * math.cos(t1), z)
            if z < 1 and abs((t0 + t1) / 2) < 0.12:
                continue
            barra(a, b, 0.07, m, 6)
    for t in (-MEDIO, MEDIO):
        x, y = 28.4 * math.sin(t), Y0 + R - 28.4 * math.cos(t)
        barra((x, y, 0), (x, y, 17.5), 0.1, magenta, 8)

    for nombre in ("rojo_univalle",):
        b = comun._mats[nombre].node_tree.nodes["Principled BSDF"]
        b.inputs["Emission Color"].default_value = lin((196, 30, 64))
        b.inputs["Emission Strength"].default_value = 0.8
    b = comun._mats["blanco"].node_tree.nodes["Principled BSDF"]
    b.inputs["Emission Color"].default_value = (1, 1, 1, 1)
    b.inputs["Emission Strength"].default_value = 1.6
    punto((0, 0.5, 12.5), (255, 90, 120), 500, 1.0)

    pantalla((-13.9, -6.0, 11.4), 4.8, 2.7, (20, 20, 90), (0, 235, 255), "TEKKEN\nUNIVALLE", 0.12)
    pantalla((13.9, -6.0, 11.0), 4.8, 2.6, (96, 8, 52), (255, 220, 60), "ROUND 1\nFIGHT!", -0.14)
    pantalla((-13.9, -6.0, 9.2), 4.8, 1.2, (8, 60, 60), (90, 255, 190), "</> SISTEMAS", 0.12)

    # plaza continua hasta la camara
    for o in list(bpy.context.scene.objects):
        if o.name.startswith("caja") and o.data.materials and o.data.materials[0].name in ("asfalto", "bordillo"):
            bpy.data.objects.remove(o)
    caja(0, -26, -0.1, 90, 24, 0.2, comun._mats["plaza_info"])
    mojar("plaza_info", 0.5, 0.38)
    for o in list(bpy.context.scene.objects):
        if o.name.startswith("barra") and o.data.materials and o.data.materials[0].name == "anillo":
            bpy.data.objects.remove(o)
    emblema(-14, luz_color("emblema_cian", (40, 200, 255), 2.2))

    for x in (-11.5, 12.5):
        punto((x, 1.6, 7.3), (190, 220, 255), 650)
    for x in (-18, 18):
        punto((x, -12, 5.0), (255, 40, 150) if x < 0 else (0, 200, 255), 900, 0.8)

    # lluvia de ceros y unos
    verde = luz_color("bit", (80, 255, 190), 3.5)
    for i in range(130):
        x = rnd.choice((-1, 1)) * rnd.uniform(5, 24)
        texto(rnd.choice("01"), (x, rnd.uniform(-10, 3), rnd.uniform(1.5, 15)), rnd.uniform(0.22, 0.5), verde, extr=0.004)

    prop("minibus", 2.5, -12.5, -7.5, 25)
    prop("moto", 1.35, 13.5, -8.0, -35)
    punto((-13, -7, 2.6), (255, 190, 120), 160)
    punto((12, -11, 2.2), (255, 120, 120), 140)
    pelea_camara(-30.0, 2.1, 26, 0.05)


# ------------------------------------------------------------ ATARDECER DE FUEGO
def atardecer_tecnologia():
    limpiar_luz()
    cielo_drama((255, 168, 82), (226, 104, 108), (62, 62, 130), (255, 196, 140), 0.5, 0.95)
    sol((255, 166, 92), 4.2, 17, -52)
    sol((130, 140, 255), 0.7, 40, 55)

    rnd = random.Random(8)
    for o in bpy.context.scene.objects:
        if o.name.startswith("follaje") and abs(o.location.x) > 9 and o.location.y < 12:
            o.data = comun._copa("rojo")
    calida = luz_color("win_tarde", (255, 176, 90), 1.3)
    for o in bpy.context.scene.objects:
        if o.name.startswith("caja") and o.data.materials and o.data.materials[0].name == "ventana" and rnd.random() < 0.16:
            o.data.materials[0] = calida

    mojar("plaza_tec", 0.4, 0.5)
    oro = luz_color("emblema_oro", (255, 168, 40), 1.8)
    emblema(-19, oro)
    for o in list(bpy.context.scene.objects):
        if o.name.startswith("caja") and o.location.z < 0.02 and o.dimensions.z < 0.01 and o.location.y < -2 \
                and o.data.materials and o.data.materials[0].name == "grada":
            bpy.data.objects.remove(o)

    prop("estatua", 6.2, -16.0, -6.0, 90)
    prop("estatua", 6.2, 17.5, -6.0, 90)
    for x in (-11.5, 12.5):
        brasero(x, -9.0)
    for x in (-7.5, 3.5):
        brasero(x, 1.5)
    estandarte(-13.0, -1.0, 7.5, "UNIVALLE")
    estandarte(15.0, -2.0, 7.5, "TEKNO")

    hoja = mat("hoja_cae", (222, 62, 28), 0.5, 0.0, 0.25)
    hoja2 = mat("hoja_cae2", (244, 140, 36), 0.5, 0.0, 0.25)
    particulas(hoja, 520, 0.13, 26, (-28, 5), (0.5, 15), 5, 0.55)
    particulas(hoja2, 260, 0.11, 26, (-28, 5), (0.5, 13), 6, 0.55)
    punto((-6, 3.0, 15.0), (255, 190, 150), 400, 0.8)
    pelea_camara(-40.0, 2.4, 25.5, 0.055)


# ------------------------------------------------------------ FERIA BAJO LA LLUVIA
def feria_entrada():
    limpiar_luz()
    cielo_drama((236, 112, 132), (96, 62, 140), (14, 18, 62), (190, 120, 170), 0.5, 0.9, estrellas=False)
    sol((255, 140, 120), 1.5, 16, 40)
    sol((110, 140, 255), 0.8, 45, -40)

    mojar("asfalto", 0.52, 0.34, 0.2)
    mojar("vereda", 0.48, 0.4, 0.28)

    b = comun._mats["plata"].node_tree.nodes["Principled BSDF"]
    b.inputs["Emission Color"].default_value = lin((255, 226, 170))
    b.inputs["Emission Strength"].default_value = 2.4
    rosa = luz_color("neon_rosa", (255, 40, 130), 8)
    cian = luz_color("neon_cian", (0, 220, 255), 8)
    barra((-7.4, -7.35, 4.22), (7.9, -7.35, 4.22), 0.05, rosa, 8)
    barra((-4.2, -7.35, 3.42), (7.9, -7.35, 3.42), 0.04, cian, 8)
    for x in (-5.0, -1.5, 2.0, 5.5):
        punto((x, -6.2, 2.9), (255, 190, 120), 90)
    punto((0, -2, 2.6), (255, 205, 140), 260)
    punto((4.2, -5.2, 1.9), (140, 220, 255), 40)

    focos = [luz_color(f"foco_{i}", c, 7) for i, c in enumerate(((255, 200, 90), (255, 90, 90), (90, 200, 255)))]
    guirnalda((-17, -8.4, 6.8), (-7.5, -7.6, 4.6), focos, 22, 0.6)
    guirnalda((8.0, -7.6, 4.6), (17, -8.4, 7.2), focos, 22, 0.6)
    telas = [mat(f"tela_{i}", c, 0.6, 0.0, 0.15) for i, c in
             enumerate(((196, 30, 56), (245, 190, 40), (40, 150, 90), (245, 244, 240)))]
    guirnalda((-18, -4, 8.4), (0, -8.2, 6.9), telas, 34, 0.8, banderin=True)
    guirnalda((0, -8.2, 6.9), (18, -4, 8.4), telas, 34, 0.8, banderin=True)

    pantalla((-11.6, -2.0, 5.9), 4.8, 2.0, (90, 6, 60), (255, 90, 200), "SALTEÑAS\nUNIVALLE", 0.2)
    pantalla((11.9, -1.0, 6.1), 4.8, 2.1, (6, 30, 90), (60, 230, 255), "TEKKEN\nUNIVALLE", -0.2)
    pantalla((22.0, 20.6, 9.5), 6.0, 3.0, (110, 20, 10), (255, 214, 60), "FERIA\n2026", -0.05)

    prop("carrito", 2.8, 9.2, -9.4, 0)
    punto((9.2, -11.0, 2.5), (255, 180, 90), 130)
    prop("minibus", 2.5, -13.0, -1.5, 15)
    prop("moto", 1.3, 6.2, -9.0, 160)
    punto((-11, -15, 2.0), (255, 230, 190), 150)

    ambar = luz_color("farol_luz", (255, 190, 110), 12)
    for x in (-13.5, 12.8):
        caja(x, -7.8, 6.9, 0.5, 0.4, 0.12, ambar)
        punto((x, -8.2, 6.6), (255, 180, 100), 450)
    punto((-19, -16, 4.5), (255, 40, 130), 900, 0.8)
    punto((19, -16, 4.5), (0, 190, 255), 900, 0.8)

    for o in bpy.context.scene.objects:
        if o.name.startswith("follaje") and o.location.y > 10 and o.location.z > 5 and int(abs(o.location.x)) % 3 == 0:
            o.data = comun._copa("rosa")
    petalo = mat("petalo", (206, 150, 240), 0.5, 0.0, 0.9)
    particulas(petalo, 620, 0.08, 17, (-24, -4), (0.1, 7.5), 12, 0.5)
    pelea_camara(-31.0, 1.9, 36, 0.055)


AMBIENTES = {"informatica": noche_informatica, "tecnologia": atardecer_tecnologia, "entrada": feria_entrada}
