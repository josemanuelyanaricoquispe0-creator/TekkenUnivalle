#!/bin/bash
# Arma la escena y corre las pruebas dentro del editor.
cd /d/TekkenUnivalle || exit 1
U=$(ls "/c/Program Files/Unity/Hub/Editor/"*/Editor/Unity.exe | head -1)
"$U" -batchmode -quit -projectPath "D:\TekkenUnivalle" -executeMethod Construir.Todo -logFile unity_build.log
grep -h "error CS\|ESCENA LISTA\|Exception" unity_build.log | sort -u | head
grep -q "ESCENA LISTA" unity_build.log || exit 1
rm -f pruebas_editor.txt
"$U" -projectPath "D:\TekkenUnivalle" -executeMethod Probar.Correr -pruebas pruebas_editor.txt -logFile unity_pruebas.log
grep -h "error CS\|Exception" unity_pruebas.log | sort | uniq -c | head
grep -v "^OK" pruebas_editor.txt
grep -c "^OK" pruebas_editor.txt
