"""Construye y renderiza los escenarios.
Uso: blender -b -P escenarios.py -- <informatica|tecnologia|entrada> [ancho] [muestras]
"""
import sys, math, random
sys.path.insert(0, "D:/TekkenUnivalle/Escenarios/blender/scripts")
import bpy
from mathutils import Vector, Matrix
from comun import *


# ---------------------------------------------------------------- INFORMATICA
def informatica():
    R, MEDIO, ALTO, Y0 = 28.0, 0.66, 16.5, 7.0

    def arco(t, sale=0.0):
        r = R + sale
        return Vector((r * math.sin(t), Y0 + R - r * math.cos(t), 0))

    rnd = random.Random(4)
    vidrios = [mat(f"vidrio_{i}", c, 0.045, 0.92) for i, c in
               enumerate(((96, 134, 182), (112, 150, 196), (82, 118, 166)))]
    marco = mat("marco", (40, 52, 70), 0.35, 0.7)
    aro = mat("aro", (110, 176, 222), 0.15, 0.8)
    cols, filas = 36, 13
    paso = 2 * MEDIO / cols
    hf = ALTO / filas
    for i in range(cols):
        t0, t1 = -MEDIO + i * paso, -MEDIO + (i + 1) * paso
        a, b = arco(t0), arco(t1)
        for k in range(filas):
            z0, z1 = k * hf, (k + 1) * hf
            puerta = abs((t0 + t1) / 2) < paso * 3 and k < 3
            if puerta:
                continue
            d = [rnd.uniform(-0.016, 0.016) for _ in range(2)]
            n = Vector((math.sin((t0 + t1) / 2), -math.cos((t0 + t1) / 2), 0))
            v = [a + Vector((0, 0, z0)), b + n * d[0] + Vector((0, 0, z0)),
                 b + n * (d[0] + d[1]) + Vector((0, 0, z1)), a + n * d[1] + Vector((0, 0, z1))]
            malla("panel", v, [(0, 1, 2, 3)], rnd.choice(vidrios))
        zb = ALTO if abs(t0) >= paso * 3 else ALTO
        z_ini = 3 * hf if abs(t0 + paso / 2) < paso * 3 else 0
        p = arco(t0, 0.03)
        barra((p.x, p.y, z_ini), (p.x, p.y, zb), 0.025, marco, 5)
        for k in range(filas + 1):
            if k * hf < z_ini:
                continue
            q = arco(t1, 0.03)
            barra((p.x, p.y, k * hf), (q.x, q.y, k * hf), 0.022, marco, 4)
        # remate superior
        c = arco((t0 + t1) / 2, 0.08)
        caja(c.x, c.y, ALTO + 0.45, R * paso * 0.86, 0.12, 0.75, aro, rz=(t0 + t1) / 2)
        barra((a.x, a.y, ALTO + 0.9), (b.x, b.y, ALTO + 0.9), 0.07, marco, 6)

    # entrada
    vano = 3 * paso
    interior = mat("interior", (28, 34, 40), 0.6)
    for i in range(6):
        t = -vano + (i + 0.5) * paso
        c = arco(t, -1.3)
        caja(c.x, c.y, 1.5 * hf, R * paso + 0.05, 0.1, 3 * hf, interior, rz=t)
    for t in (-vano, -vano / 3, vano / 3, vano):
        p = arco(t, 0.05)
        barra((p.x, p.y, 0), (p.x, p.y, 3 * hf), 0.09, mat("columna", (198, 200, 204), 0.3, 0.8))
    for i in range(6):
        t = -vano + (i + 0.5) * paso
        c = arco(t, 0.12)
        caja(c.x, c.y, 2.35, R * paso, 0.12, 0.14, mat("rojo_puerta", (200, 30, 70), 0.4), rz=t)
        caja(c.x, c.y, 3 * hf, R * paso, 0.5, 0.18, marco, rz=t)

    # ventanas abiertas
    for t, k in ((0.24, 9), (0.24, 7), (0.40, 7), (0.50, 6)):
        c = arco(t, 0.45)
        o = caja(c.x, c.y, (k + 0.55) * hf, R * paso * 0.88, 0.07, hf * 0.8,
                 mat("ventana_abierta", (176, 206, 236), 0.05, 0.9), rz=t)
        o.rotation_euler = (-0.5, 0, t)

    # letrero y logo
    rojo = mat("rojo_univalle", (196, 40, 70), 0.55)
    blanco = mat("blanco", (248, 246, 244), 0.5)
    t = -0.02
    c = arco(t, 0.5)
    logo((c.x, c.y, 14.3), 1.45, rz=t)
    caja(c.x, c.y + 0.06, 11.15, 8.0, 0.14, 3.6, rojo, rz=t)
    c2 = arco(t, 0.62)
    texto("FACULTAD DE\nINFORMÁTICA\nY ELECTRÓNICA", (c2.x, c2.y, 11.15), 0.92, blanco, rz=t, ancho_max=7.3, interlinea=1.08)

    # torre de ladrillo a la izquierda
    ladr = mat_ladrillo("ladrillo_info", (180, 104, 76), (160, 88, 66), (196, 170, 150))
    beige = mat("beige", (214, 196, 164), 0.8)
    p = arco(-MEDIO)
    xt = p.x - 2.6
    caja(xt, p.y + 1.5, 7.0, 5.4, 5.0, 14.0, ladr)
    for z in (3.6, 7.2, 10.8, 14.0):
        caja(xt, p.y - 1.05, z, 5.5, 0.15, 0.45, beige)
    caja(xt, p.y - 1.1, 1.4, 2.4, 0.15, 2.8, interior)
    caja(xt, p.y - 1.5, 3.0, 3.2, 1.0, 0.18, mat("toldo", (150, 154, 160), 0.5, 0.5))
    # ala posterior a la derecha
    q = arco(MEDIO)
    caja(q.x + 3.4, q.y + 3.0, 6.0, 7.0, 5.0, 12.0, ladr)
    for z in (3.0, 6.0, 9.0):
        caja(q.x + 3.4, q.y + 0.45, z + 0.8, 6.0, 0.1, 1.2, marco)
    # losa trasera del edificio
    caja(0, Y0 + 9.5, ALTO / 2, 26, 3, ALTO - 0.2, mat("fondo_edificio", (60, 72, 92), 0.5))

    # plaza y calle
    piso = mat_ladrillo("plaza_info", (172, 102, 82), (156, 90, 74), (118, 84, 72), 0.9, 0.45, piso=True, rough=0.55)
    caja(0, 6, -0.1, 70, 40, 0.2, piso)
    caja(0, -24, -0.12, 90, 22, 0.2, mat_ruido("asfalto", (96, 98, 102), (120, 121, 124), 6.0, 0.75))
    caja(0, -13.1, 0.03, 70, 0.35, 0.22, mat("bordillo", (232, 186, 40), 0.6))
    caja(0, -200, -0.4, 800, 800, 0.2, mat_ruido("tierra", (92, 112, 62), (128, 128, 96), 0.15))

    # circulo de anillos en el piso de pelea
    anillo = mat("anillo", (222, 204, 186), 0.5)
    for r in (4.2, 6.4):
        for i in range(72):
            a, b = 2 * math.pi * i / 72, 2 * math.pi * (i + 1) / 72
            barra((r * math.cos(a), -6 + r * math.sin(a), 0.004), (r * math.cos(b), -6 + r * math.sin(b), 0.004), 0.03, anillo, 4)

    # jardinera con arbol
    for x, y in ((-15.5, -4.0),):
        barra((x, y, 0), (x, y, 0.75), 2.1, mat_ladrillo("jardinera", (166, 92, 66), (150, 80, 60), (190, 168, 150), 0.35, 0.12), 28)
        barra((x, y, 0.75), (x, y, 0.86), 2.2, mat("remate", (178, 100, 74), 0.6), 28)
        arbol(x, y, 11.5, 3.4, "oscuro", 12, base=0.7)
    arbol(16.5, -2.0, 12.0, 4.0, "medio", 23)
    arbol(21.0, 6.0, 12.5, 4.2, "oscuro", 24)
    arbol(25.0, -6.0, 10.0, 3.6, "medio", 27)
    arbol(-24.0, 5.0, 11.0, 4.0, "medio", 25)
    arbol(-29.0, -3.0, 9.0, 3.6, "claro", 26)
    for i, x in enumerate(range(-60, 61, 9)):
        arbol(x, 30 + (i % 3) * 3, 11 + (i % 2) * 3, 4.5, ("oscuro", "medio")[i % 2], 40 + i)
    # arboles detras de la camara, para que el vidrio los refleje
    for i, x in enumerate((-34, -20, -8, 7, 19, 33)):
        arbol(x, -44 - (i % 2) * 6, 13 + (i % 3) * 2, 5.0, ("oscuro", "medio")[i % 2], 70 + i)

    seto(-12.5, -5.5, 4.4, 0.55)
    seto(5.5, 12.5, 4.4, 0.55)

    # baranda roja
    negro = mat("fierro", (36, 36, 40), 0.4, 0.8)
    rojo_b = mat("baranda_roja", (190, 34, 44), 0.35, 0.3)
    for i in range(34):
        x = 8.6 + i * 0.27
        barra((x, -3.2, 0), (x, -3.2, 1.15), 0.022, negro, 5)
    barra((8.4, -3.2, 1.2), (17.8, -3.2, 1.2), 0.08, rojo_b)
    caja(8.3, -3.2, 1.15, 0.7, 0.5, 2.3, mat("pilar_blanco", (232, 230, 224), 0.7), bisel=0.04)

    # totem
    barra((-8.2, 1.0, 0), (-8.2, 1.0, 1.7), 0.42, mat("totem_blanco", (236, 236, 232), 0.5), 20)
    caja(-8.2, 1.0, 3.4, 0.75, 0.35, 3.4, mat("totem_rojo", (178, 36, 52), 0.4), bisel=0.05)
    o = texto("UNIVALLE", (-8.2, 0.8, 3.4), 0.55, blanco, ancho_max=3.0)
    o.rotation_euler = (math.pi / 2, -math.pi / 2, 0)

    farol(-11.5, 2.0, 7.5)
    farol(12.5, 2.0, 7.5)
    arboleda(44)
    montanas(150, 30)
    cielo(36, -28, 1.0)
    camara((0, -29.0, 5.0), lente=29, shift_y=0.11)


# ----------------------------------------------------------------- TECNOLOGIA
def tecnologia():
    ladr = mat_ladrillo("ladrillo_tec", (186, 116, 90), (168, 100, 78), (204, 182, 164))
    beige = mat("concreto", (204, 188, 158), 0.85)
    marco = mat("marco_v", (46, 48, 52), 0.4, 0.7)
    vidrio = mat("ventana", (84, 102, 124), 0.05, 0.9)
    metal_azul = mat("cubierta", (90, 110, 134), 0.4, 0.7)
    blanco = mat("blanco", (248, 246, 244), 0.5)
    tubo = mat("tubo", (224, 226, 230), 0.35, 0.6)
    Y = 8.0
    H = 3.4
    PISOS = 6

    def ventana(x, z, w, h, hojas):
        caja(x, Y - 0.02, z, w + 0.14, 0.1, h + 0.14, marco)
        for i in range(hojas):
            cx = x - w / 2 + w * (i + 0.5) / hojas
            caja(cx, Y - 0.09, z, w / hojas - 0.07, 0.06, h - 0.07, vidrio)
            caja(cx, Y - 0.13, z + h * 0.18, w / hojas - 0.07, 0.03, 0.05, marco)
        caja(x, Y - 0.12, z - h / 2 - 0.09, w + 0.25, 0.28, 0.1, beige)

    def cuerpo(x0, x1, altura):
        caja((x0 + x1) / 2, Y + 4, altura / 2, x1 - x0, 8, altura, ladr)
        for k in range(1, PISOS):
            if k * H < altura:
                caja((x0 + x1) / 2, Y - 0.04, k * H, x1 - x0, 0.12, 0.42, beige)
        caja((x0 + x1) / 2, Y - 0.1, altura + 0.2, x1 - x0 + 0.3, 0.5, 0.42, metal_azul)

    # ala izquierda y ala derecha
    cuerpo(-20.0, -9.2, PISOS * H - 0.8)
    cuerpo(-2.8, 18.0, PISOS * H + 0.4)
    for k in range(PISOS):
        z = k * H + 1.85
        if k >= 1:
            ventana(-14.6, z, 8.8, 1.45, 8)
        ventana(-1.0, z, 3.0, 1.75, 3)
    # columnas de ventanas angostas y ventanales
    for k in range(PISOS - 1):
        z = k * H + 1.85
        if k == 0:
            continue
        for x in (2.4, 5.2, 8.0):
            ventana(x, z, 0.9, 2.1, 1)
        ventana(14.2, z, 6.4, 1.45, 6)
    ventana(8.0, (PISOS - 1) * H + 1.9, 18.8, 2.0, 16)
    ventana(14.2, 1.85, 6.4, 1.45, 6)
    for x in (-2.4, 10.4, -9.6):
        barra((x, Y - 0.22, 0), (x, Y - 0.22, PISOS * H), 0.09, tubo)

    # torre de espejo
    alto_t = PISOS * H + 3.2
    caja(-6.0, Y + 1.5, alto_t / 2, 6.4, 3.6, alto_t, mat("torre_base", (120, 128, 138), 0.3, 0.8))
    espejos = [mat(f"espejo_{i}", c, 0.03, 1.0) for i, c in enumerate(((196, 212, 226), (184, 200, 218), (204, 218, 230)))]
    rnd = random.Random(9)
    cols, filas = 6, 24
    w, h = 6.4 / cols, alto_t / filas
    for i in range(cols):
        for k in range(filas):
            o = caja(-9.2 + w * (i + 0.5), Y - 0.36, h * (k + 0.5), w - 0.035, 0.05, h - 0.035, rnd.choice(espejos))
            o.rotation_euler = (rnd.uniform(-0.006, 0.006), 0, rnd.uniform(-0.008, 0.008))
    logo((-6.0, Y - 0.45, 18.3), 1.75)
    caja(-6.0, Y - 0.45, 14.9, 6.5, 0.12, 2.35, mat("letrero_tec", (168, 66, 84), 0.55))
    texto("FACULTAD DE\nTECNOLOGÍA", (-6.0, Y - 0.55, 14.9), 0.78, blanco, ancho_max=5.9, interlinea=1.12)
    # antenas
    for x, a in ((-8.2, 2.6), (-6.6, 3.8), (-4.4, 3.0)):
        barra((x, Y + 0.5, alto_t), (x, Y + 0.5, alto_t + a), 0.05, marco)
        caja(x, Y + 0.3, alto_t + a - 0.4, 0.22, 0.2, 0.9, blanco)
    for i in range(14):
        x = -9.2 + i * 6.4 / 13
        barra((x, Y - 0.3, alto_t), (x, Y - 0.3, alto_t + 0.8), 0.025, tubo, 5)
    barra((-9.2, Y - 0.3, alto_t + 0.8), (-2.8, Y - 0.3, alto_t + 0.8), 0.04, tubo)

    # puerta, gradas y jardinera
    caja(-1.2, Y - 0.1, 1.9, 3.0, 0.1, 2.9, vidrio)
    for x in (-2.7, -1.2, 0.3):
        caja(x, Y - 0.18, 1.9, 0.1, 0.1, 2.9, marco)
    grada = mat_ladrillo("grada", (214, 196, 170), (200, 182, 158), (160, 146, 128), 0.45, 0.3, piso=True, rough=0.5)
    for i in range(4):
        caja(-3.5, Y - 2.2 + i * 0.4 + 0.8, 0.075 + i * 0.15, 20, 1.6 - i * 0.35, 0.15, grada)
    caja(-6.0, Y - 0.9, 0.75, 5.6, 0.7, 0.35, mat("jardin_borde", (150, 62, 52), 0.6))
    for i in range(9):
        x = -8.4 + i * 0.6
        if i % 3 == 0:
            barra((x, Y - 0.9, 0.9), (x, Y - 0.9, 2.2 + (i % 2)), 0.12, mat("cactus", (76, 118, 74), 0.7))
        else:
            arbusto(x, Y - 0.9, 0.42, "medio", i, base=0.9)

    # escultura de cubos
    amarillo = mat("amarillo", (240, 176, 20), 0.35, 0.2)
    negro = mat("negro", (28, 30, 36), 0.35, 0.5)
    oxido = mat("oxido", (160, 66, 34), 0.45, 0.4)

    def cubo(c, lado, m, rz, incl=0.0):
        q = Matrix.Rotation(rz, 3, "Z") @ Matrix.Rotation(incl, 3, "Y")
        h = lado / 2
        pts = {(i, j, k): Vector(c) + q @ Vector((i * h, j * h, k * h))
               for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)}
        for a in pts:
            for e in range(3):
                if a[e] == -1:
                    b = list(a)
                    b[e] = 1
                    barra(pts[a], pts[tuple(b)], 0.055, m, 4)

    ex, ey = 9.2, -1.5
    cubo((ex - 0.9, ey, 1.35), 2.5, negro, 0.35, 0.06)
    cubo((ex + 0.5, ey - 0.2, 1.9), 3.0, amarillo, 0.5, -0.08)
    cubo((ex + 1.3, ey + 0.3, 3.2), 2.5, negro, 0.25, 0.1)
    cubo((ex + 1.7, ey + 0.1, 2.5), 2.7, amarillo, -0.35, 0.12)
    cubo((ex + 0.6, ey, 1.9), 1.2, oxido, 0.9, 0.3)

    # plaza
    piso = mat_ladrillo("plaza_tec", (168, 90, 74), (152, 78, 66), (110, 70, 62), 0.5, 0.5, piso=True, rough=0.55)
    caja(0, -12, -0.1, 80, 52, 0.2, piso)
    for x in (-8, 8):
        caja(x, -9, 0.003, 0.16, 22, 0.004, grada)
    for y in (-16, -3):
        caja(0, y, 0.003, 16.2, 0.16, 0.004, grada)
    caja(0, -200, -0.4, 800, 800, 0.2, mat_ruido("tierra", (92, 112, 62), (128, 128, 96), 0.15))

    # arboles delgados con cal
    arbol(-13.0, 3.0, 12.0, 2.4, "medio", 2, cal=True)
    arbol(-17.5, -1.0, 13.0, 2.8, "oscuro", 3, cal=True)
    arbol(2.6, 4.5, 8.0, 1.8, "oscuro", 4, cal=True)
    arbol(15.5, 2.0, 11.0, 3.0, "medio", 5, cal=True)
    arbol(20.0, -4.0, 12.5, 3.4, "claro", 6, cal=True)
    arbol(-22.0, -7.0, 11.0, 3.6, "claro", 7)
    for x in (-17, -13, 14.5, 18):
        arbusto(x, 5.8, 1.1, ("claro", "medio")[int(abs(x)) % 2], int(abs(x)))
    seto(-24, -14, 0.5, 0.6)
    for i, x in enumerate((-46, -34, -27, 25, 33, 45)):
        arbol(x, 10 + (i % 3) * 5, 13, 4.5, ("oscuro", "medio")[i % 2], 50 + i)
    for i, x in enumerate((-30, -14, 4, 18, 34)):
        arbol(x, -44 - (i % 2) * 5, 13, 5.0, ("oscuro", "medio")[i % 2], 80 + i)

    farol(-10.8, 1.0, 5.5)
    arboleda(30, semilla=8)
    montanas(150, 28, 8)
    cielo(42, 30, 1.0)
    camara((0, -34.0, 6.0), lente=28, shift_y=0.11)


# -------------------------------------------------------------------- ENTRADA
def entrada():
    bpy.ops.import_scene.gltf(filepath=BASE + "/03_Entrada_Univalle/modelos/entrada_v1.glb")
    o = [x for x in bpy.context.scene.objects if x.type == "MESH"][0]
    M = Matrix.Scale(16, 4) @ Matrix.Rotation(math.radians(-90), 4, "Z") @ o.matrix_world
    o.data.transform(M)
    o.parent = None
    o.matrix_world = Matrix()

    # quitar corazon deforme, poste pegado y bulto trasero
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(o.data)
    fuera = []
    for f in bm.faces:
        c = f.calc_center_median()
        if (c.x < -6.3 and c.z < -1.2) or (5.55 < c.x < 6.65 and c.y < -7.02) or (c.y > 6.75 and c.z < 0.6):
            fuera.append(f)
    bmesh.ops.delete(bm, geom=fuera, context="FACES")
    bm.to_mesh(o.data)
    bm.free()
    o.location.z = 2.7
    bpy.context.view_layer.update()

    def frente(x, z):
        """Profundidad de la fachada mirando desde la camara."""
        ok, p, *_ = o.ray_cast(Vector((x, -30, z - 2.7)), Vector((0, 1, 0)))
        return p.y if ok else -6.9

    guindo = mat("guindo", (128, 40, 56), 0.55)
    plata = mat("plata", (206, 210, 214), 0.25, 0.9)
    blanco = mat("blanco", (248, 246, 244), 0.5)

    # letrero nitido sobre el del modelo
    yf = min(frente(x, 3.8) for x in (-3.5, -1.0, 1.5, 3.5, 7.0)) - 0.05
    caja(1.9, yf, 3.81, 11.9, 0.1, 0.66, guindo)
    texto("BIENVENIDOS A UNIVALLE", (1.9, yf - 0.1, 3.8), 0.66, plata, extr=0.05, ancho_max=11.3)
    caja(-5.18, yf - 0.28, 3.8, 0.5, 0.2, 0.5, guindo)
    barra((-5.18, yf - 0.38, 3.8), (-5.18, yf - 0.5, 3.8), 0.92, blanco, 48)
    logo((-5.18, yf - 0.51, 3.8), 0.88)
    ys = frente(4.2, 3.0) - 0.06
    caja(4.15, ys, 3.0, 2.35, 0.08, 0.34, guindo)
    texto("\u2190  INGRESO DE ALUMNOS", (4.15, ys - 0.07, 3.0), 0.19, blanco, extr=0.005, ancho_max=2.15)

    # corazon de tapitas
    cx, cy, cz, s = -8.9, -8.6, 1.55, 0.082
    contorno = []
    for i in range(80):
        t = 2 * math.pi * i / 80
        contorno.append((16 * math.sin(t) ** 3 * s,
                         (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) * s))
    rojo = mat("corazon_rojo", (206, 28, 40), 0.3, 0.2)
    for i in range(80):
        a, b = contorno[i], contorno[(i + 1) % 80]
        barra((cx + a[0], cy, cz + a[1]), (cx + b[0], cy, cz + b[1]), 0.11, rojo, 8)
    n = len(contorno)
    malla("fondo_corazon", [(cx + x, cy + 0.12, cz + z) for x, z in contorno], [tuple(range(n))], rojo)

    def dentro(px, pz):
        d = False
        for i in range(n):
            (x1, z1), (x2, z2) = contorno[i], contorno[i - 1]
            if (z1 > pz) != (z2 > pz) and px < (x2 - x1) * (pz - z1) / (z2 - z1) + x1:
                d = not d
        return d

    rnd = random.Random(2)
    tapas = [mat(f"tapa_{i}", c, 0.35) for i, c in enumerate(
        ((228, 40, 52), (40, 110, 200), (250, 200, 30), (50, 160, 80), (245, 245, 240), (240, 120, 30)))]
    puestas = 0
    while puestas < 420:
        px, pz = rnd.uniform(-1.3, 1.3), rnd.uniform(-1.4, 1.0)
        if dentro(px, pz) and dentro(px * 1.12, pz * 1.12):
            y = cy + rnd.uniform(-0.06, 0.08)
            barra((cx + px, y, cz + pz), (cx + px, y - 0.05, cz + pz), 0.065, rnd.choice(tapas), 8)
            puestas += 1
    for dx in (-0.45, 0.45):
        barra((cx + dx * 1.6, cy, 0), (cx + dx * 0.4, cy, 0.5), 0.05, rojo)

    # poste con cables
    poste = mat("poste_rojo", (168, 74, 60), 0.6, 0.2)
    negro = mat("cable", (20, 20, 22), 0.5)
    barra((8.9, -8.6, 0), (8.9, -8.6, 9.5), 0.14, poste, 10, 0.11)
    for dz in (0.0, 0.35, 0.7):
        for x2, z2 in ((-34, 8.0), (34, 9.5)):
            pts = [Vector((8.9, -8.6, 9.3 - dz)).lerp(Vector((x2, -6.0, z2 - dz)), k / 14) for k in range(15)]
            for k, p in enumerate(pts):
                p.z -= math.sin(math.pi * k / 14) * 0.7
            for a, b in zip(pts, pts[1:]):
                barra(a, b, 0.014, negro, 4)

    # vereda, bordillo, calle y paso de cebra
    vereda = mat_ladrillo("vereda", (166, 92, 78), (150, 80, 68), (112, 72, 64), 0.4, 0.4, piso=True, rough=0.6)
    caja(0, 4, -0.12, 60, 28, 0.2, vereda)
    caja(0, -10.2, -0.05, 60, 0.5, 0.2, mat("bordillo", (236, 190, 34), 0.55))
    asfalto = mat_ruido("asfalto", (92, 94, 98), (118, 119, 122), 6.0, 0.7)
    caja(0, -30, -0.16, 90, 40, 0.2, asfalto)
    caja(0, -200, -0.5, 800, 800, 0.2, mat_ruido("tierra", (92, 112, 62), (128, 128, 96), 0.15))
    raya = mat("raya", (228, 226, 220), 0.7)
    for i in range(6):
        for x in (-5.4, 5.4):
            caja(x, -11.6 - i * 1.5, -0.055, 6.2, 0.55, 0.006, raya)

    # conos
    naranja = mat("cono", (240, 84, 24), 0.45)
    for x, y in ((-9.5, -12.0), (0.0, -11.2), (10.5, -12.4)):
        caja(x, y, -0.03, 0.55, 0.55, 0.07, naranja)
        barra((x, y, 0), (x, y, 0.85), 0.2, naranja, 14, 0.04)
        barra((x, y, 0.36), (x, y, 0.52), 0.136, blanco, 14, 0.106)

    # reja amarilla y reja blanca
    amar = mat("reja_amarilla", (232, 190, 36), 0.45, 0.4)
    gris = mat("reja_blanca", (222, 224, 226), 0.45, 0.4)
    for x0, x1, m in ((9.6, 17.0, amar), (-19.0, -11.4, gris)):
        k = int((x1 - x0) / 0.25)
        for i in range(k + 1):
            x = x0 + (x1 - x0) * i / k
            barra((x, -7.4, 0), (x, -7.4, 2.1), 0.022, m, 4)
        for z in (0.2, 1.2, 2.1):
            barra((x0, -7.4, z), (x1, -7.4, z), 0.05, m, 6)
        for x in (x0, x1):
            caja(x, -7.4, 1.2, 0.22, 0.22, 2.4, m)

    # jardines con buganvilla
    flor = mat("buganvilla", (206, 44, 106), 0.55)
    rnd = random.Random(11)
    for i in range(14):
        x, y = rnd.uniform(-17, -11.5), rnd.uniform(-6.5, -4.0)
        z = rnd.uniform(0.6, 2.6)
        follaje((x, y, z), 0.9, "medio", i)
        for _ in range(22):
            p = Vector((x, y, z)) + Vector((rnd.uniform(-.7, .7), rnd.uniform(-.8, -.4), rnd.uniform(-.5, .6)))
            barra(p, p + Vector((0, -0.04, 0)), 0.055, flor, 5)
    seto(-18, -9.0, -5.2, 0.7, "oscuro")
    seto(10.0, 18, -5.6, 0.7, "claro")
    # jardin interior que se ve por la puerta
    for i, x in enumerate((-2.6, -1.0, 0.8, 2.4)):
        arbusto(x, 9.5, 0.9, ("claro", "medio")[i % 2], 90 + i)
    arbol(0.5, 15.0, 8.0, 3.0, "claro", 95)

    # arboles detras de la caseta y a los costados
    for i, x in enumerate((-30, -21, -13, -6, 6, 13, 22, 31)):
        arbol(x, 12 + (i % 3) * 3, 11.5 + (i % 3) * 1.5, 4.4, ("medio", "oscuro", "medio")[i % 3], 100 + i)
    arbol(-16.0, 1.0, 9.0, 3.6, "medio", 120)
    arbol(17.0, 3.0, 8.5, 3.2, "claro", 121)
    for i, x in enumerate((-28, -10, 12, 30)):
        arbol(x, -52 - (i % 2) * 5, 13, 5.0, ("oscuro", "medio")[i % 2], 130 + i)
    # edificio en obra gris al fondo
    caja(24, 24, 7, 9, 6, 14, mat("obra_gris", (156, 150, 140), 0.9))
    for k in range(4):
        for x in (21.5, 24, 26.5):
            caja(x, 20.95, 2.2 + k * 3.2, 1.2, 0.1, 1.5, mat("hueco", (40, 40, 44), 0.8))

    farol(-13.5, -7.8, 7.0)
    arboleda(30, -80, 80, 3)
    montanas(150, 32, 3)
    cielo(34, -22, 1.0)
    camara((0, -31.0, 3.0), lente=40, shift_y=0.09)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    nombre = args[0]
    ancho = int(args[1]) if len(args) > 1 else 1920
    muestras = int(args[2]) if len(args) > 2 else 64
    reiniciar()
    {"informatica": informatica, "tecnologia": tecnologia, "entrada": entrada}[nombre]()
    if "dia" in args:
        terminar(nombre + "_dia", ancho, muestras, 0.25)
    else:
        import ambiente
        ambiente.AMBIENTES[nombre]()
        terminar(nombre, ancho, muestras, 0.2)
