# Fondos de los menus, dibujados aqui mismo (sin imagenes de terceros).
import numpy as np
from PIL import Image
W, H = 1920, 1080
rng = np.random.default_rng(7)
y, x = np.mgrid[0:H, 0:W].astype(np.float32)
u, v = x / W, y / H

def luz(img, color, cx, cy, rx, ry, fuerza):
    d = ((u - cx) / rx) ** 2 + ((v - cy) / ry) ** 2
    img += np.exp(-d)[..., None] * np.array(color, np.float32) * fuerza

def haz(img, color, x0, pendiente, ancho, fuerza):
    d = (u - x0 - (v - 0.5) * pendiente) / ancho
    img += (np.exp(-d * d) * (1 - v * 0.55))[..., None] * np.array(color, np.float32) * fuerza

def humo():
    s = np.zeros((H, W), np.float32)
    for esc, peso in ((6, 0.55), (14, 0.3), (40, 0.15)):
        n = rng.random((esc, int(esc * 1.8))).astype(np.float32)
        s += np.asarray(Image.fromarray((n * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255 * peso
    return s

def terminar(img, nombre):
    img *= (0.62 + 0.75 * humo())[..., None]
    for _ in range(260):  # brasas
        cx, cy, r = rng.random() * W, H * (0.35 + 0.65 * rng.random()), rng.uniform(1, 2.6)
        a, b, c, d = int(max(cy - 6, 0)), int(min(cy + 6, H)), int(max(cx - 6, 0)), int(min(cx + 6, W))
        g = np.exp(-(((x[a:b, c:d] - cx) ** 2 + (y[a:b, c:d] - cy) ** 2) / (r * r)))
        img[a:b, c:d] += g[..., None] * np.array((255, 140, 60), np.float32) * rng.uniform(0.3, 0.9)
    img *= (1 - 0.55 * np.clip(((u - 0.5) ** 2 + (v - 0.5) ** 2) * 2.2, 0, 1))[..., None]
    img += rng.normal(0, 2.2, (H, W, 1))
    Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).save("Assets/Interfaz/" + nombre, quality=92)

m = np.zeros((H, W, 3), np.float32) + np.array((9, 8, 14), np.float32)
luz(m, (150, 10, 38), 0.70, 0.45, 0.30, 0.55, 1.0)
luz(m, (30, 40, 90), 0.08, 0.15, 0.35, 0.45, 0.7)
haz(m, (255, 40, 70), 0.62, -0.35, 0.025, 0.42)
haz(m, (255, 90, 110), 0.80, -0.35, 0.008, 0.45)
haz(m, (210, 220, 255), 0.72, 0.05, 0.05, 0.13)
terminar(m, "fondo_menu.jpg")

m = np.zeros((H, W, 3), np.float32) + np.array((8, 8, 14), np.float32)
luz(m, (170, 12, 40), 0.16, 0.5, 0.27, 0.65, 1.0)
luz(m, (14, 80, 180), 0.84, 0.5, 0.27, 0.65, 1.0)
haz(m, (235, 240, 255), 0.5, 0.0, 0.035, 0.38)
haz(m, (255, 50, 80), 0.33, -0.4, 0.012, 0.4)
haz(m, (60, 150, 255), 0.67, 0.4, 0.012, 0.4)
terminar(m, "fondo_duelo.jpg")
