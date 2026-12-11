"""Voces del locutor en ingles y tres pistas de musica propias."""
import os, subprocess, wave
import numpy as np

AUDIO = "D:/TekkenUnivalle/Assets/Resources/Audio"
SR = 44100
rng = np.random.default_rng(11)

SOLO_EFECTOS = True
FRASES = {
    "titulo": "Tekken! Univalle!", "ronda1": "Round one!", "ronda2": "Round two!", "ronda3": "Round three!",
    "ronda4": "Round four!", "final": "Final round!", "pelea": "Fight!", "ko": "K. O!", "perfecto": "Perfect!",
    "tiempo": "Time up!", "empate": "Draw!", "gana_erick": "Erick wins!", "gana_german": "Herr-mahn Reeco wins!",
    "erick": "Erick!", "german": "Herr-mahn Reeco!", "elige": "Choose your fighter!", "super": "Rage art!",
    "ganaste": "You are the champion!", "listo": "Get ready for the next battle!",
}
if not SOLO_EFECTOS:
    guion = ["Add-Type -AssemblyName System.Speech", "$v = New-Object System.Speech.Synthesis.SpeechSynthesizer",
             "$v.SelectVoice('Microsoft Zira Desktop')", "$v.Rate = -1", "$v.Volume = 100"]
    for k, t in FRASES.items():
        guion.append(f"$v.SetOutputToWaveFile('{AUDIO}/crudo_{k}.wav'); $v.Speak('{t}')")
    guion.append("$v.Dispose()")
    ps = AUDIO + "/voces.ps1"
    open(ps, "w", encoding="utf-8-sig").write("\n".join(guion))
    subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", ps], check=True)
    os.remove(ps)
    for k in FRASES:
        f = ("silenceremove=start_periods=1:start_threshold=-45dB,aresample=44100,asetrate=44100*0.68,aresample=44100,"
             "atempo=1.2,highpass=f=60,bass=g=8:f=140,treble=g=4,acompressor=threshold=-22dB:ratio=6:makeup=4,"
             "aecho=0.85:0.7:45|90|180:0.3|0.18|0.12,loudnorm=I=-11:TP=-1")
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", f"{AUDIO}/crudo_{k}.wav", "-af", f, "-ac", "1", "-ar", "44100",
                        f"{AUDIO}/{k}.wav"], check=True)
        os.remove(f"{AUDIO}/crudo_{k}.wav")


def t(d):
    return np.arange(int(SR * d)) / SR


def media(x, n):
    return np.convolve(x, np.ones(n) / n, mode="same")


def sierra(f, s, voces=3, desafine=0.006):
    return sum(2 * ((s * f * (1 + desafine * (i - voces // 2))) % 1) - 1 for i in range(voces)) / voces


def nota(semi, base=55.0):
    return base * 2 ** (semi / 12)


s = t(0.32)
BOMBO = np.sin(2 * np.pi * np.cumsum(46 + 130 * np.exp(-s * 34)) / SR) * np.exp(-s * 9)
s = t(0.24)
CAJA = (media(rng.uniform(-1, 1, len(s)), 2) * np.exp(-s * 18) + np.sin(2 * np.pi * 185 * s) * np.exp(-s * 28) * 0.8)
s = t(0.06)
CERRADO = np.diff(rng.uniform(-1, 1, len(s) + 1)) * np.exp(-s * 80)
s = t(0.9)
PLATILLO = np.diff(rng.uniform(-1, 1, len(s) + 1)) * np.exp(-s * 4.5)


def pista(nombre, bpm, compases, armar):
    paso = 60 / bpm / 4
    n = int(SR * paso * 16 * compases)
    mezcla = np.zeros((2, n + SR))

    def poner(i, x, g, pan=0.0):
        a = int(SR * paso * i)
        x = x[: mezcla.shape[1] - a]
        mezcla[0, a:a + len(x)] += x * g * (1 - max(0, pan))
        mezcla[1, a:a + len(x)] += x * g * (1 + min(0, pan))

    armar(poner, paso, compases)
    x = np.tanh(mezcla[:, :n] * 1.15)
    x = x / np.abs(x).max() * 0.85
    with wave.open(f"{AUDIO}/{nombre}.wav", "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x.T * 32767).astype(np.int16).tobytes())


def rock(poner, paso, compases):
    riff = [0, 0, None, 0, 3, None, 0, None, 5, None, 0, 0, 6, 5, 3, None]
    cambios = [0, 0, -4, -2]
    for c in range(compases):
        base = cambios[c % 4]
        if c % 4 == 0:
            poner(c * 16, PLATILLO, 0.35, 0.3)
        for i in range(16):
            k = c * 16 + i
            if i in (0, 6, 8, 10):
                poner(k, BOMBO, 0.9)
            if i in (4, 12):
                poner(k, CAJA, 0.65)
            if i % 2 == 0:
                poner(k, CERRADO, 0.22, -0.4)
            r = riff[i]
            if r is not None:
                s = t(paso * 1.7)
                f = nota(base + r, 82.4)
                acorde = sierra(f, s) + sierra(f * 1.498, s) + sierra(f * 2, s) * 0.6
                dist = media(np.tanh(acorde * 4.5), 7) * np.minimum(1, s * 400) * np.exp(-s * 3.5)
                poner(k, dist, 0.2, -0.55)
                poner(k, np.roll(dist, 400), 0.2, 0.55)
                poner(k, np.sin(2 * np.pi * f / 2 * s) * np.exp(-s * 4), 0.45)
        if c >= 8:
            melodia = [12, 15, 17, 19, 17, 15, 12, 10]
            for j, m in enumerate(melodia):
                s = t(paso * 2.1)
                vib = 1 + 0.006 * np.sin(2 * np.pi * 6 * s)
                lead = np.tanh(np.sin(2 * np.pi * np.cumsum(nota(base + m, 164.8) * vib) / SR) * 3)
                poner(c * 16 + j * 2, media(lead, 5) * np.exp(-s * 2.5), 0.14, 0.15 if j % 2 else -0.15)


def electro(poner, paso, compases):
    acordes = [(0, 3, 7), (-4, 0, 3), (-7, -4, 0), (-2, 2, 5)]
    for c in range(compases):
        ac = acordes[c % 4]
        for i in range(16):
            k = c * 16 + i
            if i % 4 == 0:
                poner(k, BOMBO, 1.0)
            if i % 8 == 4:
                poner(k, CAJA, 0.45)
            if i % 4 == 2:
                poner(k, CERRADO, 0.35, 0.35)
                s = t(paso * 1.6)
                poner(k, media(sierra(nota(ac[0], 55), s, 3), 14) * np.exp(-s * 5), 0.75)
            if c >= 4:
                s = t(paso * 0.9)
                f = nota(ac[i % 3] + (12 if i % 6 > 2 else 0), 220)
                poner(k, media(sierra(f, s, 3, 0.01), 4) * np.exp(-s * 16), 0.2, 0.6 if i % 2 else -0.6)
        s = t(paso * 16)
        colchon = sum(sierra(nota(a, 110), s, 5, 0.009) for a in ac) / 3
        poner(c * 16, media(colchon, 30) * np.minimum(1, s * 3) * np.minimum(1, (s[-1] - s) * 8), 0.22)


def barrio(poner, paso, compases):
    bajo = [0, None, None, 0, None, None, 3, None, 5, None, None, 5, None, 3, None, -2]
    for c in range(compases):
        base = [0, 0, -5, -3][c % 4]
        for i in range(16):
            k = c * 16 + i
            if i in (0, 7, 10):
                poner(k, BOMBO, 1.0)
            if i in (4, 12):
                poner(k, CAJA, 0.75)
            poner(k, CERRADO, 0.2 if i % 2 == 0 else 0.1, 0.3)
            if bajo[i] is not None:
                s = t(paso * 2.4)
                f = nota(base + bajo[i], 55)
                poner(k, np.tanh(np.sin(2 * np.pi * f * s) * 2) * np.exp(-s * 2.5), 0.6)
        if c % 2 == 1:
            for j, m in enumerate((12, 10, 7)):
                s = t(paso * 3)
                f = nota(base + m, 220)
                metal = media(sierra(f, s, 5, 0.012) + sierra(f * 1.5, s, 3), 9)
                poner(c * 16 + 8 + j * 2, metal * np.minimum(1, s * 60) * np.exp(-s * 5), 0.2, -0.2 + j * 0.2)


def ovacion():
    s = t(2.6)
    x = np.zeros(len(s))
    for _ in range(70):
        f = rng.uniform(230, 900)
        inicio = rng.uniform(0, 0.5)
        env = np.clip((s - inicio) * 6, 0, 1) * np.exp(-np.clip(s - inicio - 0.7, 0, None) * rng.uniform(1.2, 2.6))
        vib = 1 + 0.03 * np.sin(2 * np.pi * rng.uniform(4, 8) * s) + 0.12 * np.clip(s - inicio, 0, 0.4)
        fase = 2 * np.pi * np.cumsum(f * vib) / SR + rng.uniform(0, 6)
        x += media(np.sign(np.sin(fase)), 14) * env * rng.uniform(0.3, 1)
    ruido = media(rng.uniform(-1, 1, len(s)), 6) - media(rng.uniform(-1, 1, len(s)), 60)
    x = x / np.abs(x).max() + ruido * np.clip(s * 5, 0, 1) * np.exp(-s * 1.3) * 1.5
    x = x / np.abs(x).max() * 0.8
    with wave.open(f"{AUDIO}/ovacion.wav", "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())


ovacion()
pista("musica_rock", 148, 16, rock)
pista("musica_electro", 128, 16, electro)
pista("musica_barrio", 94, 12, barrio)
for viejo in ("musica_menu", "musica_pelea"):
    for ext in (".wav", ".wav.meta"):
        if os.path.exists(f"{AUDIO}/{viejo}{ext}"):
            os.remove(f"{AUDIO}/{viejo}{ext}")
print("LISTO")
