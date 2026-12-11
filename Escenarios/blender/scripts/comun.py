"""Piezas compartidas por los tres escenarios de Tekken Univalle."""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix

BASE = "D:/TekkenUnivalle/Escenarios"
FUENTE = "C:/Windows/Fonts/arialbd.ttf"
_mats = {}


def reiniciar():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _mats.clear()
    _copas.clear()


def lin(c):
    """Color sRGB 0-255 a lineal."""
    f = lambda v: v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4
    return tuple(f(v / 255) for v in c) + (1.0,)


def mat(nombre, color, rough=0.7, metal=0.0, emit=0.0):
    if nombre in _mats:
        return _mats[nombre]
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = lin(color)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if emit:
        b.inputs["Emission Color"].default_value = lin(color)
        b.inputs["Emission Strength"].default_value = emit
    _mats[nombre] = m
    return m


def mat_ladrillo(nombre, c1, c2, junta, ancho=0.5, alto=0.17, piso=False, rough=0.8):
    """Ladrillo o baldosa en metros, proyectado en pared (x+y, z) o piso (x, y)."""
    if nombre in _mats:
        return _mats[nombre]
    m = mat(nombre, c1, rough)
    nt = m.node_tree
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    com = nt.nodes.new("ShaderNodeCombineXYZ")
    nt.links.new(geo.outputs["Position"], sep.inputs[0])
    if piso:
        nt.links.new(sep.outputs["X"], com.inputs["X"])
        nt.links.new(sep.outputs["Y"], com.inputs["Y"])
    else:
        add = nt.nodes.new("ShaderNodeMath")
        nt.links.new(sep.outputs["X"], add.inputs[0])
        nt.links.new(sep.outputs["Y"], add.inputs[1])
        nt.links.new(add.outputs[0], com.inputs["X"])
        nt.links.new(sep.outputs["Z"], com.inputs["Y"])
    br = nt.nodes.new("ShaderNodeTexBrick")
    nt.links.new(com.outputs[0], br.inputs["Vector"])
    br.inputs["Color1"].default_value = lin(c1)
    br.inputs["Color2"].default_value = lin(c2)
    br.inputs["Mortar"].default_value = lin(junta)
    br.inputs["Scale"].default_value = 1.0
    br.inputs["Brick Width"].default_value = ancho
    br.inputs["Row Height"].default_value = alto
    br.inputs["Mortar Size"].default_value = 0.012
    nt.links.new(br.outputs["Color"], nt.nodes["Principled BSDF"].inputs["Base Color"])
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.35
    bump.inputs["Distance"].default_value = 0.02
    bump.invert = True
    nt.links.new(br.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs[0], nt.nodes["Principled BSDF"].inputs["Normal"])
    return m


def mat_ruido(nombre, c1, c2, escala=2.0, rough=0.9):
    if nombre in _mats:
        return _mats[nombre]
    m = mat(nombre, c1, rough)
    nt = m.node_tree
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    n = nt.nodes.new("ShaderNodeTexNoise")
    n.inputs["Scale"].default_value = escala
    n.inputs["Detail"].default_value = 8
    nt.links.new(geo.outputs["Position"], n.inputs["Vector"])
    r = nt.nodes.new("ShaderNodeValToRGB")
    r.color_ramp.elements[0].position = 0.35
    r.color_ramp.elements[0].color = lin(c1)
    r.color_ramp.elements[1].position = 0.65
    r.color_ramp.elements[1].color = lin(c2)
    nt.links.new(n.outputs["Fac"], r.inputs[0])
    nt.links.new(r.outputs[0], nt.nodes["Principled BSDF"].inputs["Base Color"])
    return m


def objeto(nombre, mesh, material=None, loc=(0, 0, 0), rot=(0, 0, 0), escala=(1, 1, 1)):
    o = bpy.data.objects.new(nombre, mesh)
    bpy.context.scene.collection.objects.link(o)
    o.location, o.rotation_euler, o.scale = loc, rot, escala
    if material and mesh is not None and not mesh.materials:
        mesh.materials.append(material)
    return o


def malla(nombre, verts, caras, material, **kw):
    me = bpy.data.meshes.new(nombre)
    me.from_pydata(verts, [], caras)
    me.update()
    return objeto(nombre, me, material, **kw)


def caja(cx, cy, cz, sx, sy, sz, material, rz=0.0, bisel=0.0):
    hx, hy, hz = sx / 2, sy / 2, sz / 2
    v = [(x, y, z) for x in (-hx, hx) for y in (-hy, hy) for z in (-hz, hz)]
    f = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    o = malla("caja", v, f, material, loc=(cx, cy, cz), rot=(0, 0, rz))
    if bisel:
        m = o.modifiers.new("b", "BEVEL")
        m.width, m.segments = bisel, 2
    return o


def barra(p1, p2, radio, material, lados=8, radio2=None):
    """Cilindro o cono entre dos puntos."""
    p1, p2 = Vector(p1), Vector(p2)
    d = p2 - p1
    r2 = radio if radio2 is None else radio2
    q = d.to_track_quat("Z", "Y")
    v, f = [], []
    for k, (r, z) in enumerate(((radio, 0), (r2, d.length))):
        for i in range(lados):
            a = 2 * math.pi * i / lados
            v.append(p1 + q @ Vector((r * math.cos(a), r * math.sin(a), z)))
    for i in range(lados):
        j = (i + 1) % lados
        f.append((i, j, lados + j, lados + i))
    f.append(tuple(reversed(range(lados))))
    f.append(tuple(range(lados, 2 * lados)))
    return malla("barra", v, f, material)


def texto(contenido, loc, alto, material, rz=0.0, extr=0.02, ancho_max=None, interlinea=1.05):
    cu = bpy.data.curves.new("t", "FONT")
    cu.body = contenido
    cu.font = bpy.data.fonts.load(FUENTE, check_existing=True)
    cu.size = alto
    cu.align_x, cu.align_y = "CENTER", "CENTER"
    cu.extrude = extr
    cu.space_line = interlinea
    cu.materials.append(material)
    o = objeto("texto", cu, None, loc, (math.pi / 2, 0, rz))
    if ancho_max:
        bpy.context.view_layer.update()
        if o.dimensions.x > ancho_max:
            f = ancho_max / o.dimensions.x
            o.scale = (f, f, 1)
    return o


def logo(loc, radio, rz=0.0):
    """Disco con el logo de la universidad recortado de la foto."""
    n = 64
    v, uv = [], []
    for i in range(n):
        a = 2 * math.pi * i / n
        v.append((radio * math.cos(a), 0, radio * math.sin(a)))
        uv.append((0.5 + 0.485 * math.cos(a), 0.5 + 0.485 * math.sin(a)))
    if "logo" not in _mats:
        m = mat("logo", (255, 255, 255), 0.5)
        t = m.node_tree.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(BASE + "/blender/texturas/logo.png")
        t.image.pack()
        # dos tintas limpias: guindo y blanco, a partir del brillo de la foto
        bn = m.node_tree.nodes.new("ShaderNodeRGBToBW")
        r = m.node_tree.nodes.new("ShaderNodeValToRGB")
        r.color_ramp.elements[0].position = 0.27
        r.color_ramp.elements[0].color = lin((140, 32, 54))
        r.color_ramp.elements[1].position = 0.45
        r.color_ramp.elements[1].color = lin((246, 242, 240))
        m.node_tree.links.new(t.outputs["Color"], bn.inputs[0])
        m.node_tree.links.new(bn.outputs[0], r.inputs[0])
        m.node_tree.links.new(r.outputs[0], m.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    o = malla("logo", v, [tuple(range(n))], _mats["logo"], loc=loc, rot=(0, 0, rz))
    capa = o.data.uv_layers.new()
    for li, loop in enumerate(o.data.loops):
        capa.data[li].uv = uv[loop.vertex_index]
    return o


_copas = {}


def _copa(tono):
    """Racimo de hojas que se reutiliza como instancia."""
    if tono in _copas:
        return _copas[tono]
    rnd = random.Random(sum(map(ord, tono)))
    colores = {
        "rojo": ((196, 44, 32), (232, 92, 30)),
        "rosa": ((150, 96, 190), (178, 124, 210)),
        "claro": ((126, 156, 52), (152, 178, 66)),
        "medio": ((74, 116, 46), (96, 138, 56)),
        "oscuro": ((50, 86, 44), (66, 104, 52)),
    }[tono]
    mats = [mat(f"hoja_{tono}_{i}", c, 0.6) for i, c in enumerate(colores)]
    v, f, mi = [], [], []
    for _ in range(750):
        while True:
            p = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))
            if p.length <= 1:
                break
        p.z *= 0.75
        q = Matrix.Rotation(rnd.uniform(0, 6.28), 3, "Z") @ Matrix.Rotation(rnd.uniform(-1.2, 1.2), 3, "X")
        l, w = rnd.uniform(0.09, 0.15), rnd.uniform(0.04, 0.07)
        i = len(v)
        for c in ((-l, 0, 0), (0, -w, 0), (l, 0, 0), (0, w, 0)):
            v.append(p + q @ Vector(c))
        f.append((i, i + 1, i + 2, i + 3))
        mi.append(rnd.randrange(2))
    me = bpy.data.meshes.new("copa_" + tono)
    me.from_pydata(v, [], f)
    for m in mats:
        me.materials.append(m)
    for p, k in zip(me.polygons, mi):
        p.material_index = k
    _copas[tono] = me
    return me


def follaje(centro, radio, tono="medio", semilla=0):
    rnd = random.Random(semilla)
    return objeto("follaje", _copa(tono), None, centro,
                  (rnd.uniform(-0.3, 0.3), rnd.uniform(-0.3, 0.3), rnd.uniform(0, 6.28)),
                  (radio, radio, radio))


def arbol(x, y, alto=7.0, copa=2.6, tono="medio", semilla=1, cal=False, base=0.0):
    rnd = random.Random(semilla)
    tronco = mat("tronco", (92, 74, 58), 0.95)
    top = Vector((x + rnd.uniform(-0.4, 0.4), y, base + alto * 0.62))
    barra((x, y, base), top, 0.22 * alto / 7, tronco, radio2=0.12 * alto / 7)
    if cal:
        barra((x, y, base), Vector((x, y, base)).lerp(top, 0.2), 0.235 * alto / 7,
              mat("cal", (235, 232, 224), 0.9), radio2=0.21 * alto / 7)
    for i in range(11):
        c = Vector((x + rnd.uniform(-copa, copa) * 0.75,
                    y + rnd.uniform(-copa, copa) * 0.45,
                    base + alto * 0.74 + rnd.uniform(-alto * 0.14, alto * 0.22)))
        barra(Vector((x, y, base)).lerp(top, rnd.uniform(0.6, 1.0)), c, 0.05, tronco, 5, 0.015)
        follaje(c, copa * rnd.uniform(0.38, 0.55), tono, semilla * 31 + i)


def arbusto(x, y, r=0.5, tono="claro", semilla=3, base=0.0):
    follaje((x, y, base + r * 0.6), r, tono, semilla)
    follaje((x, y, base + r * 0.75), r * 0.8, tono, semilla + 7)


def seto(x1, x2, y, alto=0.55, tono="claro"):
    n = int(abs(x2 - x1) / (alto * 0.7)) + 1
    for i in range(n):
        arbusto(x1 + (x2 - x1) * i / max(n - 1, 1), y, alto * 0.75, tono, i)


def farol(x, y, alto=7.0, base=0.0):
    gris = mat("poste_gris", (160, 165, 170), 0.4, 0.8)
    barra((x, y, base), (x, y, base + alto), 0.09, gris, radio2=0.06)
    for s in (-1, 1):
        barra((x, y, base + alto - 0.15), (x + s * 0.55, y, base + alto + 0.05), 0.035, gris)
        caja(x + s * 0.65, y, base + alto + 0.05, 0.4, 0.25, 0.1, mat("lampara", (225, 228, 232), 0.3), bisel=0.04)


def cielo(sol_elev=38, sol_giro=-35, fuerza=1.0, horizonte=(186, 212, 240), cenit=(78, 132, 210)):
    w = bpy.data.worlds.new("cielo")
    bpy.context.scene.world = w
    w.use_nodes = True
    nt = w.node_tree
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["Generated"], sep.inputs[0])
    grad = nt.nodes.new("ShaderNodeValToRGB")
    grad.color_ramp.elements[0].position = 0.0
    grad.color_ramp.elements[0].color = lin(horizonte)
    grad.color_ramp.elements[1].position = 0.55
    grad.color_ramp.elements[1].color = lin(cenit)
    nt.links.new(sep.outputs["Z"], grad.inputs[0])
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (1, 1, 2.6)
    nt.links.new(tc.outputs["Generated"], mp.inputs["Vector"])
    ruido = nt.nodes.new("ShaderNodeTexNoise")
    ruido.inputs["Scale"].default_value = 2.2
    ruido.inputs["Detail"].default_value = 10
    ruido.inputs["Roughness"].default_value = 0.62
    nt.links.new(mp.outputs[0], ruido.inputs["Vector"])
    nubes = nt.nodes.new("ShaderNodeValToRGB")
    nubes.color_ramp.elements[0].position = 0.48
    nubes.color_ramp.elements[1].position = 0.7
    nt.links.new(ruido.outputs["Fac"], nubes.inputs[0])
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    nt.links.new(nubes.outputs["Color"], mix.inputs[0])
    nt.links.new(grad.outputs[0], mix.inputs[6])
    mix.inputs[7].default_value = lin((250, 250, 252))
    bg = nt.nodes["Background"]
    nt.links.new(mix.outputs[2], bg.inputs["Color"])
    bg.inputs["Strength"].default_value = fuerza
    luz = bpy.data.lights.new("sol", "SUN")
    luz.energy = 3.6
    luz.color = (1.0, 0.93, 0.82)
    luz.angle = math.radians(1.5)
    objeto("sol", luz, None, rot=(math.radians(90 - sol_elev), 0, math.radians(sol_giro)))


def montanas(y=140, altura=26, semilla=5):
    """Dos cordones de cerros, el lejano mas azulado."""
    tonos = (((74, 92, 62), (128, 112, 84), y, altura * 0.72),
             ((112, 128, 148), (140, 148, 160), y + 40, altura * 1.15))
    for j, (c1, c2, yy, alto) in enumerate(tonos):
        rnd = random.Random(semilla + j)
        m = mat_ruido(f"monte_{j}", c1, c2, 0.07)
        v, f = [], []
        n = 120
        h = alto * 0.7
        for i in range(n + 1):
            x = -280 + 560 * i / n
            h = max(alto * 0.35, min(alto, h + rnd.uniform(-2.6, 2.6)))
            v += [(x, yy, -2), (x, yy + 9, h * 0.6 + rnd.uniform(-1, 1)), (x, yy + 18, h)]
        for i in range(n):
            a = 3 * i
            f += [(a, a + 3, a + 4, a + 1), (a + 1, a + 4, a + 5, a + 2)]
        malla("montanas", v, f, m)


def arboleda(y=34, x1=-80, x2=80, semilla=6):
    """Muro y masa de arboles para cerrar el fondo."""
    rnd = random.Random(semilla)
    caja((x1 + x2) / 2, y - 6, 1.1, x2 - x1, 0.4, 2.2,
         mat_ladrillo("muro_fondo", (170, 100, 78), (154, 88, 70), (180, 160, 144)))
    for fila, (dy, alto, radio) in enumerate(((0, 2.6, 2.4), (6, 4.6, 3.0), (14, 6.0, 3.6))):
        x = x1
        k = 0
        while x < x2:
            follaje((x, y + dy + rnd.uniform(-1.5, 1.5), alto + rnd.uniform(-1, 1.6)),
                    radio * rnd.uniform(0.8, 1.2), ("medio", "oscuro", "medio", "claro")[(k + fila) % 4],
                    semilla * 100 + fila * 50 + k)
            x += radio * 1.05
            k += 1


def camara(loc, lente=32, shift_y=0.15, mira=(math.pi / 2, 0, 0)):
    c = bpy.data.cameras.new("camara_pelea")
    c.lens, c.shift_y = lente, shift_y
    o = objeto("camara_pelea", c, None, loc, mira)
    bpy.context.scene.camera = o
    return o


def terminar(nombre, ancho, muestras, exposicion=0.0):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples = muestras
    sc.cycles.use_denoising = True
    sc.cycles.max_bounces = 6
    sc.render.resolution_x, sc.render.resolution_y = ancho, ancho * 9 // 16
    sc.view_settings.view_transform = "AgX"
    sc.view_settings.look = "AgX - Medium High Contrast"
    sc.view_settings.exposure = exposicion
    bpy.ops.wm.save_as_mainfile(filepath=f"{BASE}/blender/{nombre}.blend")
    sc.render.filepath = f"{BASE}/blender/renders/{nombre}.png"
    bpy.ops.render.render(write_still=True)
