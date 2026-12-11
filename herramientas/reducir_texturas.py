"""Reduce las texturas incrustadas en los .glb para que el juego pese y caliente menos.
Uso: python reducir_texturas.py archivo.glb [...]   (reescribe el archivo; guarda antes los originales)"""
import io, json, struct, sys
from PIL import Image

# tamano maximo por tipo de textura
TOPE = {"peleador": {"color": 2048, "normal": 1024, "orm": 1024},
        "otro":     {"color": 1024, "normal": 1024, "orm": 512}}


def alinear(b):
    while len(b) % 4:
        b.append(0)


def procesar(ruta):
    d = open(ruta, "rb").read()
    if d[:4] != b"glTF":
        return
    n = struct.unpack("<I", d[12:16])[0]
    j = json.loads(d[20:20 + n])
    pos = 20 + n
    nb = struct.unpack("<I", d[pos:pos + 4])[0]
    binario = d[pos + 8:pos + 8 + nb]
    grupo = "peleador" if "Peleadores" in ruta.replace("\\", "/") else "otro"

    rol = {}

    def marcar(info, r):
        if info is None:
            return
        src = j["textures"][info["index"]].get("source")
        if src is not None:
            rol.setdefault(src, r)

    for m in j.get("materials", []):
        p = m.get("pbrMetallicRoughness", {})
        marcar(p.get("baseColorTexture"), "color")
        marcar(m.get("emissiveTexture"), "color")
        marcar(m.get("normalTexture"), "normal")
        marcar(p.get("metallicRoughnessTexture"), "orm")
        marcar(m.get("occlusionTexture"), "orm")

    nuevas = {}
    for i, im in enumerate(j.get("images", [])):
        if "bufferView" not in im:
            continue
        bv = j["bufferViews"][im["bufferView"]]
        ini = bv.get("byteOffset", 0)
        img = Image.open(io.BytesIO(binario[ini:ini + bv["byteLength"]]))
        r = rol.get(i, "color")
        tope = TOPE[grupo][r]
        if max(img.size) <= tope:
            continue
        k = tope / max(img.size)
        img = img.resize((max(1, round(img.width * k)), max(1, round(img.height * k))), Image.LANCZOS)
        buf = io.BytesIO()
        if r == "color" and img.mode in ("RGB", "L"):
            img.convert("RGB").save(buf, "JPEG", quality=90)
            im["mimeType"] = "image/jpeg"
        else:
            img.save(buf, "PNG", optimize=True)
            im["mimeType"] = "image/png"
        nuevas[im["bufferView"]] = buf.getvalue()

    if "EXT_meshopt_compression" in (j.get("extensionsUsed") or []):
        # hay zonas del binario que solo cita la extension: no se reordena nada,
        # las imagenes nuevas se agregan al final
        salida = bytearray(binario)
        for v, trozo in nuevas.items():
            alinear(salida)
            j["bufferViews"][v]["byteOffset"] = len(salida)
            j["bufferViews"][v]["byteLength"] = len(trozo)
            salida += trozo
    else:
        orden = sorted(range(len(j["bufferViews"])), key=lambda v: j["bufferViews"][v].get("byteOffset", 0))
        salida = bytearray()
        for v in orden:
            bv = j["bufferViews"][v]
            ini = bv.get("byteOffset", 0)
            trozo = nuevas.get(v, binario[ini:ini + bv["byteLength"]])
            alinear(salida)
            bv["byteOffset"] = len(salida)
            bv["byteLength"] = len(trozo)
            salida += trozo
    alinear(salida)
    j["buffers"][0]["byteLength"] = len(salida)
    js = json.dumps(j, separators=(",", ":")).encode()
    while len(js) % 4:
        js += b" "
    total = 12 + 8 + len(js) + 8 + len(salida)
    out = (struct.pack("<4sII", b"glTF", 2, total) + struct.pack("<I4s", len(js), b"JSON") + js
           + struct.pack("<I4s", len(salida), b"BIN\0") + bytes(salida))
    open(ruta, "wb").write(out)
    print(ruta, round(len(d) / 1e6, 1), "->", round(len(out) / 1e6, 1), "MB;", len(nuevas), "imagenes reducidas")


for a in sys.argv[1:]:
    procesar(a)
