@echo off
setlocal
set "OPENBLAS_NUM_THREADS=1"
set "OMP_NUM_THREADS=1"
set "MKL_NUM_THREADS=1"
set "PYTHONUTF8=1"
echo Verificando archivos y recursos. Todavia NO pulses Start.
if /i "%~1"=="--check" (
    "C:\Python313\python.exe" -B -u "%~dp0start.py" --check
    if errorlevel 1 exit /b 1
    exit /b 0
)
if not "%~1"=="" exit /b 1
"C:\Python313\python.exe" -B -u "%~dp0start.py"
if errorlevel 1 echo DETENIDO. No pulses Start ni repitas el proceso. Conserva el mensaje.
pause
