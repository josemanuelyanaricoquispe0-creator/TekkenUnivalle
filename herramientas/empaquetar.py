"""Mete Build/TekkenUnivalle en un zip en Descargas, con las instrucciones."""
import os
import zipfile

ORIGEN = "D:/TekkenUnivalle/Build/TekkenUnivalle"
DESTINO = os.path.expanduser("~/Downloads/TekkenUnivalle.zip")
if os.path.exists(DESTINO):
    DESTINO = DESTINO.replace(".zip", "_nuevo.zip")

LEEME = """TEKKEN UNIVALLE

INSTALAR
1. Copia el zip a la computadora (Windows 10 u 11 de 64 bits).
2. Clic derecho sobre el zip > Extraer todo. No lo abras desde dentro del zip.
3. Entra a la carpeta TekkenUnivalle y abre TekkenUnivalle.exe.
Si Windows muestra "Windows protegio su PC": Mas informacion > Ejecutar de todas formas.

CONTROLES (teclado)
Jugador 1: WASD moverse, Espacio saltar, U I punos, J K patadas, L llave, O especial, Q E paso lateral.
Jugador 2: flechas moverse, teclado numerico 4 5 punos, 1 2 patadas, 6 llave, 3 especial.
Dos toques hacia adelante y mantener: correr.
Mando USB: se conecta antes de jugar. Si los botones salen cambiados: Opciones > Configurar mando.
Esc: pausa o volver.

AVISOS
Proyecto universitario, no comercial. No publicar en internet:
Don Ramon es un personaje de terceros y las personas retratadas dieron permiso solo para este proyecto.
Voz del locutor: Piper en_US-ryan-high (RyanSpeech), licencia CC BY-NC-SA 4.0.
"""

with zipfile.ZipFile(DESTINO, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
    for carpeta, subcarpetas, archivos in os.walk(ORIGEN):
        subcarpetas[:] = [d for d in subcarpetas if "DoNotShip" not in d]
        for a in archivos:
            ruta = os.path.join(carpeta, a)
            z.write(ruta, "TekkenUnivalle/" + os.path.relpath(ruta, ORIGEN).replace("\\", "/"))
    z.writestr("TekkenUnivalle/LEEME.txt", LEEME)
with zipfile.ZipFile(DESTINO) as z:
    assert z.testzip() is None
    print(DESTINO, len(z.namelist()), "archivos", round(os.path.getsize(DESTINO) / 1e6), "MB;",
          round(sum(i.file_size for i in z.infolist()) / 1e6), "MB sin comprimir")
