"""Musica navidena (villancicos de dominio publico) y cielo del Polo Norte.
Uso: python navidad.py"""
import wave
import numpy as np
from PIL import Image

AUDIO = "D:/TekkenUnivalle/Assets/Resources/Audio"
ESC = "D:/TekkenUnivalle/Assets/Escenarios"
SR = 44100
rng = np.random.default_rng(24)


def t(d):
    return np.arange(int(SR * d)) / SR


def media(x, n):
    return np.convolve(x, np.ones(n) / n, mode="same")


def hz(m):
    return 440 * 2 ** ((m - 69) / 12)


def campana(m, d):
    s = t(d + 0.5)
    f = hz(m)
    x = sum(a * np.sin(2 * np.pi * f * k * s) * np.exp(-s * c)
            for k, a, c in ((1, 1.0, 3.2), (2.01, 0.5, 4.5), (3.0, 0.22, 6), (4.2, 0.18, 9), (5.4, 0.08, 12)))
    return x * np.minimum(1, s * 500)


def metal(m, d):
    s = t(d)
    f = hz(m)
    x = sum(2 * ((s * f * (1 + k)) % 1) - 1 for k in (-0.004, 0, 0.005)) / 3
    return media(np.tanh(x * 2), 8) * np.minimum(1, s * 90) * np.minimum(1, (d - s) * 30)


s = t(0.3)
BOMBO = np.sin(2 * np.pi * np.cumsum(46 + 120 * np.exp(-s * 34)) / SR) * np.exp(-s * 10)
s = t(0.22)
CAJA = media(rng.uniform(-1, 1, len(s)), 2) * np.exp(-s * 19) + np.sin(2 * np.pi * 190 * s) * np.exp(-s * 30) * 0.7
s = t(0.16)
CASCABEL = (np.diff(rng.uniform(-1, 1, len(s) + 1)) * 0.5 + sum(np.sin(2 * np.pi * f * s) for f in (5200, 6700, 8100)) * 0.2) * np.exp(-s * 30)

# (nota MIDI, duracion en tiempos). None = silencio
E, F, G, A, B, C5, D5, E5, F5, G5 = 76, 77, 79, 81, 83, 72, 74, 76, 77, 79
JINGLE = [
    (E5, 1), (E5, 1), (E5, 2), (E5, 1), (E5, 1), (E5, 2), (E5, 1), (G5, 1), (C5, 1.5), (D5, .5), (E5, 4),
    (F5, 1), (F5, 1), (F5, 1.5), (F5, .5), (F5, 1), (E5, 1), (E5, 1), (E5, .5), (E5, .5),
    (E5, 1), (D5, 1), (D5, 1), (E5, 1), (D5, 2), (G5, 2),
    (E5, 1), (E5, 1), (E5, 2), (E5, 1), (E5, 1), (E5, 2), (E5, 1), (G5, 1), (C5, 1.5), (D5, .5), (E5, 4),
    (F5, 1), (F5, 1), (F5, 1.5), (F5, .5), (F5, 1), (E5, 1), (E5, 1), (E5, .5), (E5, .5),
    (G5, 1), (G5, 1), (F5, 1), (D5, 1), (C5, 4),
]
JINGLE_AC = [60, 60, 60, 60, 65, 60, 62, 55, 60, 60, 60, 60, 65, 60, 55, 60]
DECK = [
    (79, 1.5), (77, .5), (76, 1), (74, 1), (72, 1), (74, 1), (76, 1), (72, 1),
    (74, .5), (76, .5), (77, .5), (74, .5), (76, 1.5), (74, .5), (72, 1), (71, 1), (72, 2),
] * 2
DECK_AC = [60, 60, 55, 60] * 2
WISH = [
    (None, 3), (67, 1),
    (72, 1), (72, .5), (74, .5), (72, .5), (71, .5), (69, 1), (69, 1), (69, 1),
    (74, 1), (74, .5), (76, .5), (74, .5), (72, .5), (71, 1), (67, 1), (67, 1),
    (76, 1), (76, .5), (77, .5), (76, .5), (74, .5), (72, 1), (69, 1), (67, .5), (67, .5),
    (69, 1), (74, 1), (71, 1), (72, 2), (None, 2),
]
WISH_AC = [60, 65, 65, 62, 55, 60, 65, 60]


def cancion(notas, acordes, bpm):
    pulso = 60 / bpm
    total = sum(d for _, d in notas)
    total = int(np.ceil(total / 4)) * 4
    n = int(SR * pulso * total)
    m = np.zeros((2, n + SR * 2))

    def poner(b, x, g, pan=0.0):
        a = int(SR * pulso * b)
        x = x[: m.shape[1] - a]
        m[0, a:a + len(x)] += x * g * (1 - max(0, pan))
        m[1, a:a + len(x)] += x * g * (1 + min(0, pan))

    b = 0.0
    for nota, d in notas:
        if nota is not None:
            poner(b, campana(nota, d * pulso), 0.34, -0.1)
            poner(b, metal(nota - 12, d * pulso * 0.9), 0.17, 0.2)
        b += d
    for c in range(total // 4):
        base = acordes[c % len(acordes)]
        for i in range(8):
            q = c * 4 + i * 0.5
            if i in (0, 3, 4):
                poner(q, BOMBO, 0.75)
            if i in (2, 6):
                poner(q, CAJA, 0.4)
            poner(q, CASCABEL, 0.28 if i % 2 == 0 else 0.16, 0.35 if i % 2 else -0.35)
            s = t(pulso * 0.48)
            f = hz(base - 24 + (7 if i % 4 == 2 else 0))
            poner(q, np.tanh(np.sin(2 * np.pi * f * s) * 2.2) * np.exp(-s * 3), 0.38)
        for i in (1, 3):
            for k, intervalo in enumerate((0, 4, 7)):
                poner(c * 4 + i, metal(base + intervalo, pulso * 0.35), 0.06, (k - 1) * 0.5)
    # lo que suena despues del final se suma al principio: bucle sin corte
    m[:, :SR * 2] += m[:, n:]
    return m[:, :n]


x = np.concatenate([cancion(JINGLE, JINGLE_AC, 150), cancion(DECK, DECK_AC, 138), cancion(WISH, WISH_AC, 132)], axis=1)
x = np.tanh(x * 1.1)
x = x / np.abs(x).max() * 0.85
with wave.open(f"{AUDIO}/musica_navidad.wav", "wb") as w:
    w.setnchannels(2)
    w.setsampwidth(2)
    w.setframerate(SR)
    w.writeframes((x.T * 32767).astype(np.int16).tobytes())
print("musica", x.shape[1] / SR, "s")

# ---------------------------------------------------------------- cielo (panorama)
W, H = 2048, 1024
v = np.linspace(0, 1, H)[:, None]            # 0 cenit, 0.5 horizonte
u = np.linspace(0, 2 * np.pi, W, endpoint=False)[None, :]
pos = [0, 0.3, 0.46, 0.5, 1]
col = np.array([[4, 8, 30], [10, 24, 66], [34, 58, 108], [62, 86, 130], [40, 50, 70]], float)
img = np.stack([np.interp(v[:, 0], pos, col[:, i]) for i in range(3)], 1)[:, None, :].repeat(W, 1)
for fase, alto, color, fuerza in ((0.0, 0.30, (40, 230, 140), 0.75), (2.1, 0.24, (90, 120, 255), 0.5), (4.0, 0.36, (180, 80, 230), 0.35)):
    linea = alto + 0.04 * np.sin(3 * u + fase) + 0.025 * np.sin(7 * u + fase * 2)
    d = v - linea
    banda = np.where(d < 0, np.exp(-(d / 0.09) ** 2), np.exp(-(d / 0.02) ** 2))
    rayas = 0.65 + 0.35 * np.sin(40 * u + 5 * np.sin(5 * u + fase))
    img += np.array(color, float) * (banda * rayas * fuerza * (0.6 + 0.4 * np.sin(2 * u + fase)))[..., None]
for _ in range(2600):
    x_, y_ = rng.integers(W), int(rng.random() ** 1.3 * H * 0.45)
    img[y_, x_] += rng.uniform(60, 230)
yy, xx = np.mgrid[0:H, 0:W]
# luna del lado que mira la camara (el centro y los bordes cubren ambos sentidos)
for cx in (int(W * 0.69), ):
    d = np.hypot(xx - cx, yy - 285)
    img += np.array([120, 140, 190], float) * np.exp(-(d / 80) ** 2)[..., None]
    disco = np.clip(34 - d, 0, 1)[..., None]
    manchas = 1 - 0.16 * (np.sin(xx * 0.21) * np.sin(yy * 0.17) > 0.3)
    img = img * (1 - disco) + np.array([245, 244, 232], float) * manchas[..., None] * disco
Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).save(f"{ESC}/navidad_cielo.png")
print("cielo listo")
