@echo off
setlocal
rem Uso: export_bank.cmd "caminho\personagem.blend" [acao1,acao2|todas] [fps]
rem Sem acoes (ou "todas") exporta todas as acoes do .blend. fps = densidade de
rem amostras (padrao 30; use 100 para bater com a densidade do banco original).
rem Mescla no KaelMoves.bytes do jogo, mantendo intactos os clipes nao reexportados.
set "ROOT=%~dp0"
set "BLENDER=D:\GRAND FIGHT\blender\blender.exe"
if not exist "%BLENDER%" set "BLENDER=blender"
set "BANK=%ROOT%..\..\Assets\AstralSurge\Resources\KaelMoves.bytes"
if "%~1"=="" (
  echo Uso: export_bank.cmd "caminho\personagem.blend" [acao1,acao2^|todas] [fps]
  exit /b 1
)
if not exist "%ROOT%backup" mkdir "%ROOT%backup"
if not exist "%ROOT%backup\KaelMoves.original.bytes" copy "%BANK%" "%ROOT%backup\KaelMoves.original.bytes" >nul
set "ACT=%~2"
if /i "%ACT%"=="todas" set "ACT="
set "FPSARG="
if not "%~3"=="" set "FPSARG=--fps %~3"
if "%ACT%"=="" (
  "%BLENDER%" --background "%~1" --python "%ROOT%export_bank.py" -- --base "%BANK%" --out "%BANK%" %FPSARG%
) else (
  "%BLENDER%" --background "%~1" --python "%ROOT%export_bank.py" -- --base "%BANK%" --out "%BANK%" --actions "%ACT%" %FPSARG%
)
