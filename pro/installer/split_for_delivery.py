#!/usr/bin/env python3
"""Splits large release files into parts for delivery and writes BIRLESTIR.bat, which joins them safely.

usage: split_for_delivery.py <release folder> <output folder> [part size in MB, default 19]

BIRLESTIR.bat: checks that every named part exists, joins into a temporary file, compares SHA-256 and only then
moves the result to its final name. It never uses wildcards, asks before deleting the parts and returns an exit code.
"""
import hashlib, os, shutil, sys

def main():
    src, dst = sys.argv[1], sys.argv[2]
    size = int(sys.argv[3]) * 1024 * 1024 if len(sys.argv) > 3 else 19 * 1024 * 1024
    os.makedirs(dst, exist_ok=True)
    calls, parts_all = [], []
    for name in sorted(os.listdir(src)):
        path = os.path.join(src, name)
        if not os.path.isfile(path):
            continue
        if not name.lower().endswith('.exe') or os.path.getsize(path) <= size:
            shutil.copy2(path, os.path.join(dst, name))
            continue
        data = open(path, 'rb').read()
        sha = hashlib.sha256(data).hexdigest()
        parts = []
        for i in range(0, len(data), size):
            part = f"{name}.parca{i // size + 1}"
            open(os.path.join(dst, part), 'wb').write(data[i:i + size])
            parts.append(part)
        parts_all += parts
        calls.append(f'call :join "{name}" {sha} {" ".join(parts)}\r\nif errorlevel 1 set "FAIL=1"\r\n')
    bat = TEMPLATE.replace('@@CALLS@@', ''.join(calls)).replace('@@DELETES@@', ''.join(f'del "{p}"\r\n' for p in parts_all))
    open(os.path.join(dst, 'BIRLESTIR.bat'), 'w', newline='').write(bat)

TEMPLATE = '\r\n'.join(r'''@echo off
setlocal EnableExtensions
cd /d "%~dp0"
echo MahmutCandan PC Care PRO - parcalari birlestirme
echo.
set "FAIL=0"
@@CALLS@@if "%FAIL%"=="1" goto failed
echo.
echo Tum dosyalar birlestirildi ve SHA-256 ozetleri dogrulandi.
if defined MC_NOPROMPT exit /b 0
echo.
choice /C EH /N /M "Parca dosyalari silinsin mi? (E = evet, H = hayir) "
if errorlevel 2 goto keep
@@DELETES@@echo Parcalar silindi.
:keep
pause
exit /b 0

:failed
echo.
echo HATA: en az bir dosya birlestirilemedi ya da dogrulanamadi.
echo Mevcut dosyalara dokunulmadi, parcalar silinmedi.
if not defined MC_NOPROMPT pause
exit /b 1

:join
set "OUT=%~1"
set "WANT=%~2"
set "LIST="
shift
shift
:join_next
if "%~1"=="" goto join_go
if not exist "%~1" echo EKSIK PARCA: %~1
if not exist "%~1" exit /b 2
if defined LIST set "LIST=%LIST%+%~1"
if not defined LIST set "LIST=%~1"
shift
goto join_next
:join_go
set "TMPOUT=%OUT%.birlesiyor.tmp"
if exist "%TMPOUT%" del "%TMPOUT%"
copy /b %LIST% "%TMPOUT%" >nul
if errorlevel 1 echo BIRLESTIRME HATASI: %OUT%
if errorlevel 1 exit /b 3
set "GOT="
for /f "skip=1 delims=" %%H in ('certutil -hashfile "%TMPOUT%" SHA256') do if not defined GOT set "GOT=%%H"
set "GOT=%GOT: =%"
if /i "%GOT%"=="%WANT%" goto join_ok
echo SHA-256 TUTMUYOR: %OUT%
echo   beklenen: %WANT%
echo   bulunan : %GOT%
del "%TMPOUT%"
exit /b 4
:join_ok
move /y "%TMPOUT%" "%OUT%" >nul
if errorlevel 1 echo TASIMA HATASI: %OUT%
if errorlevel 1 exit /b 5
echo TAMAM: %OUT%
exit /b 0
'''.split('\n'))

if __name__ == '__main__':
    main()
