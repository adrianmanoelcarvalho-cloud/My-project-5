@echo off
setlocal
rem Abre a Lyra no Blender (ou o .blend informado) pronto para animar.
set "ROOT=%~dp0"
set "BLENDER=D:\GRAND FIGHT\blender\blender.exe"
if not exist "%BLENDER%" set "BLENDER=blender"
if "%~1"=="" (
  "%BLENDER%" --python "%ROOT%import_character.py" -- --model "%ROOT%..\..\Assets\AstralSurge\Models\Lyra Voss.glb"
) else (
  "%BLENDER%" "%~1"
)
