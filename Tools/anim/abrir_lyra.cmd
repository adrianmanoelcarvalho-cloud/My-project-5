@echo off
setlocal
rem Duplo clique: abre Tools\anim\source\Lyra.blend (ou importa a Lyra se ainda nao existir).
set "ROOT=%~dp0"
set "BLENDER=D:\GRAND FIGHT\blender\blender.exe"
if not exist "%BLENDER%" set "BLENDER=blender"
if exist "%ROOT%source\Lyra.blend" (
  start "" "%BLENDER%" "%ROOT%source\Lyra.blend"
) else (
  start "" "%BLENDER%" --python "%ROOT%import_character.py" -- --model "%ROOT%..\..\Assets\AstralSurge\Models\Lyra Voss.glb"
)
