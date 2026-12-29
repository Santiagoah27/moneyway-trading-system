@echo off
setlocal
set "OPENBLAS_NUM_THREADS=1"
set "OMP_NUM_THREADS=1"
set "MKL_NUM_THREADS=1"
set "PYTHONUTF8=1"
set "PIN="
set /p PIN=<"%~dp0freeze.sha256"
if not defined PIN goto failed
echo Verificando recursos y custodia. Todavia NO pulses Start.
"C:\Python313\python.exe" -B -u "%~dp0recover.py" start "%PIN%"
if errorlevel 1 goto failed
goto end
:failed
echo DETENIDO. No pulses Start ni repitas el proceso. Conserva el mensaje.
:end
pause
