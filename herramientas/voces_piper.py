"""Frases del locutor con Piper (voz neuronal en_US-ryan-high, licencia CC BY-NC-SA 4.0).
Uso: ..\\herramientas\\piper-env\\Scripts\\python.exe voces_piper.py"""
import os, subprocess, wave
from piper import PiperVoice, SynthesisConfig

AQUI = os.path.dirname(os.path.abspath(__file__))  # herramientas/
MODELO = os.path.join(AQUI, "voz", "en_US-ryan-high.onnx")
AUDIO = os.path.join(AQUI, "..", "Assets", "Resources", "Audio")

# (texto, lentitud): las frases cortas se alargan para que suenen a anuncio
FRASES = {
    "titulo": ("Tekken. Univalle!", 1.15), "ronda1": ("Round one!", 1.2), "ronda2": ("Round two!", 1.2),
    "ronda3": ("Round three!", 1.2), "ronda4": ("Round four!", 1.2), "final": ("Final round!", 1.2),
    "pelea": ("Fight!", 1.35), "ko": ("K. O!", 1.35), "perfecto": ("Perfect!", 1.3), "tiempo": ("Time up!", 1.2),
    "empate": ("Draw!", 1.35), "gana_erick": ("Erick wins!", 1.15), "gana_german": ("Hair-mahn Reeco wins!", 1.1),
    "erick": ("Erick!", 1.3), "german": ("Hair-mahn Reeco!", 1.15), "elige": ("Choose your fighter!", 1.05),
    "guido": ("Ghee-doh Peh-rehs!", 1.2), "gana_guido": ("Ghee-doh wins!", 1.1),
    "donramon": ("Don Rah-mohn!", 1.2), "gana_donramon": ("Don Rah-mohn wins!", 1.1),
    "super": ("Rage art!", 1.2), "ganaste": ("You are the champion!", 1.1), "listo": ("Get ready for the next battle!", 1.05),
}
# un poco mas grave, con cuerpo y eco de estadio, sin pasarse para que no suene metalico
FILTRO = ("silenceremove=start_periods=1:start_threshold=-45dB,aresample=44100,asetrate=44100*0.9,aresample=44100,"
          "atempo=1.06,highpass=f=55,equalizer=f=140:t=q:w=1:g=5,equalizer=f=3200:t=q:w=1:g=3,"
          "acompressor=threshold=-20dB:ratio=4:attack=4:release=120:makeup=3,"
          "apad=pad_dur=0.35,aecho=0.9:0.75:55|130:0.22|0.12,loudnorm=I=-11:TP=-1")

voz = PiperVoice.load(MODELO)
import sys
solo = sys.argv[1:]  # opcional: solo estas frases
for nombre, (texto, lentitud) in FRASES.items():
    if solo and nombre not in solo:
        continue
    crudo = os.path.join(AUDIO, f"crudo_{nombre}.wav")
    with wave.open(crudo, "wb") as w:
        voz.synthesize_wav(texto, w, syn_config=SynthesisConfig(length_scale=lentitud, noise_scale=0.75, noise_w_scale=0.9))
    final = os.path.join(AUDIO, f"{nombre}.wav")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", crudo, "-af", FILTRO, "-ac", "1", "-ar", "44100", final], check=True)
    os.remove(crudo)
    with wave.open(final) as w:
        print(f"{nombre:12s} {w.getnframes() / w.getframerate():.2f} s")
