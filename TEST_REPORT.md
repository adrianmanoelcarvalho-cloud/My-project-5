# Verificação do porte para Unity — 29/12/2026

- Compilação de todos os scripts de jogo com Roslyn e referências do Unity 6000.7.1f1 concluída sem erros nem avisos. Inspeção estática da DLL temporária confirmou referências a Input System, física, IMGUI, áudio, animação e JSON.
- 121 testes da versão web passaram em 12 arquivos. Eles cobrem a referência original.
- 146 verificações em C# passaram com `dotnet run --project PortTests/PortTests.csproj -c Release`. A simulação usa piso plano, dano determinístico e substitutos para as interfaces de Unity. Exercita o Combatant, as regras, dados de animação e progressão. Não testa o renderizador, a IA da partida, GUI, controle físico ou áudio.
- 305 comparações de dados passaram com `node "My project (5)/PortTests/compare.cjs"` na pasta jogo versao inicial. Verifica tabelas de golpes, encadeamentos, tempos, quadros-chave, referências da cena e nomes de ossos nos GLBs.
- Regressões corrigidas durante os testes incluem perda de pulso do feixe curto por erro acumulado, contador de contra-ataque negativo e ausência de reembolso de energia na esquiva.

## Conferência pendente no editor

1. Abrir Assets/versa 1.unity, iniciar treino e testar os combos terrestre e aéreo com os dois personagens.
2. Conferir orientação, pés, movimento dos membros, câmera e colisão nas bordas e nos arcos da Arena 1.
3. Testar defesa, aparo, rajada, choque de feixes e transformação. Conferir pausa e retorno ao menu.
4. Verificar os inimigos nas ondas 3 e 4, som, efeitos, controle e persistência dos dois perfis após reiniciar.
5. Medir FPS em gameplay. Nenhuma taxa de quadros foi medida neste porte.

A compilação de scripts não equivale a uma build do jogador. Não foi gerado executável. O Play não foi executado neste trabalho.

## Kael — movimentos adaptados em 29/12/2026

- O combate usa KaelMoves.bytes com 17 movimentos e 1.854 amostras. Os clipes em Assets/AstralSurge/Animations/KaelNovo contêm as rotações para edição no FBX. O ajuste de altura é feito pelo código durante o jogo.
- Unity 6000.7.1f1 em projeto isolado validou as posições dos ossos ao longo dos 17 movimentos no GLB e no FBX e gerou prévias com material de teste. Log em ../../KaelMotionPort/Validation/Bake5.log.
- PortTests passou em 153 verificações. Scripts de jogo compilados com as referências do projeto principal. Ainda falta testar a luta em Play.

## Contato com o terreno e transições do combate

- O Unity 6000.7.1f1 executou CheckContact e ArenaCheck em cópia isolada. O log está em ../../KaelMotionPort/Validation/ContactFinal.log.
- Kael GLB, Kael FBX e Lyra passaram nos cenários com piso plano, rampa de 14 graus e bloqueio por parede. O teste de parede verifica o controlador e a estabilidade das poses, sem medir penetração de cada membro.
- Com o colisor original da Arena 1, o Kael FBX percorreu quatro direções. Em 720 de 720 passos de simulação o controlador indicou contato e ao menos um tornozelo ficou a menos de 10 cm da altura prevista. O desvio máximo em repouso foi 8,5 mm nesses percursos.
- PortTests passou em 153 verificações. Scripts compilados com as referências do projeto principal. Ainda falta avaliar em Play as lutas, as bordas e a interação visual entre lutadores.

### QA de perfis — 29/12/2026
PortTests Release passou de 153 para 163 verificações. Falha reproduzida antes do ajuste em negative balance must not buy attributes. Cobertura adicional de saldo, XP, nível, listas incompletas e perfis iniciais. Roslyn do Unity 6000.7.1f1 com referências Bee gerou DLL isolada, código 0, três UAL0010 e três UAL0013. Console sem entradas de erro na consulta. Sem Play Mode, benchmark ou teste real de PlayerPrefs. Perfil inválido é arquivado em <chave>.invalid.<GUID> antes do reinício. Backup-QA-20261229234354 na pasta superior.

### 30/12/2026 — Unity versa 1
Backup-QA-20261230000308. PortTests 163/163, git diff --check sem erros nos quatro fontes. Corrigidas incompatibilidades de FightPose, ArenaMusic, Sfx e Impact. Play Mode com PlayerPrefs em memória temporário removido após a prova. JSON inválido arquivado, perfil válido, XP 15,4922113 recuperado. IA reduziu HP de 618 para 215,92. Treino Blast reduziu alvo de 4300,8 para 3526,19. Chefe role 3. Pausa estável por 3 frames, primeiro intervalo maior inconclusivo. 1415 frames em 10,024 s no editor com execução em segundo plano. Amostras independentes do processo: CPU 12,3%, RAM 3666 MiB, GPU 3D 96%, dedicada 605 MiB. Sem comparação anterior ou teste prolongado. Recarga dos scripts com partida aberta causou NullReference em Hud e OnApplicationFocus. Após correções, cena voltou ao menu, áudio inicializado e consulta sem erros. Play Mode voltou a ficar ativo após stop, sem nova intervenção na partida. Sem validação visual completa ou de persistência em disco.

### 30/12/2026 00h24 — segunda verificação
CS0260 voltou. Fighter, FightPose e FightEffects tinham hashes idênticos ao backup pré-correção 000308. Reintegrados scripts, mantendo o limite ArenaSea.Radius-1. PortTests 163/163. Unity versa 1 em Play Mode, perfil real nível 4, XP 109,60 para 198,60, onda 2, 10 efeitos carregados, solo confirmado, zero erros na consulta. 2409 quadros em 18,834 s (~128 FPS no editor). Sessão mantida. Cópia SHA256 conferida em ../QA-Validado-20261230002445. Origem da reversão desconhecida.

### 30/12/2026 — Lyra e inimigos no banco de animações
- KaelMotion: o banco KaelMoves agora vale para qualquer rig com os ossos esperados (Kael, KaelNovo e Lyra Voss); o teste de nomes deixou de excluir a Lyra. Flag renomeado de `kael` para `banked`.
- FightPose: animação procedural da cauda (Tail0..Tail7) por oscilação com fase por osso, amplitude e frequência por clipe, zerada em Reset.
- Verificação em cópia isolada KaelMotionPort/Validation (Unity 6000.7.1f1 batchmode): compilou sem erros, RenderLyra gerou LyraBank.png com 16 poses (mesmas do Kael Arden.glb) e RenderLyraTail gerou LyraTail.png com idle/run/fly/heavy em 4 tempos; sem NaN ou exceção. PortTests 163/163.
- Falta conferir em Play: Lyra e inimigos (que clonam o modelo da Lyra) nas lutas, principalmente golpes aéreos e o especial com AimHands.

### 30/12/2026 — Pipeline de animação Blender → KaelMoves.bytes
- Criado Tools/anim (fora de Assets): export_bank.py lê Actions do Blender 5.3.1 e grava o formato KML1; import_character.py abre o personagem com fps 30; start_blender.cmd e export_bank.cmd automatizam abrir e exportar. Documentação e tabela de durações em Tools/anim/README.md.
- Regras do formato: 14 rotações absolutas no espaço do modelo (mesma convenção de KaelMotion.cs/FightPose.cs); conversão Blender→Unity (x,y,z)→(-x,z,-y), calibração de braços/pernas, offsets de ombro ±90° e coluna em 2 slots. Translação, cauda, dedos e AimHands continuam procedurais no jogo.
- Mesclagem: clipes do banco não reexportados são preservados byte a byte; clipes de mesmo nome são substituídos. Testado com o banco real de 17 clipes (mesclagem, substituição de idle e exportação in-place).
- Teste de ida e volta no Unity 6000.7.1f1 (projeto isolado Validation, PoseCheck.Run): ação idle de 2,0 s com poses conhecidas (quadril 20°, tronco 25°, membros 70–95°) gerada no Blender, exportada e aplicada via FightPose. 5 amostras × 14 ossos: erro máximo de rotação 0,0000° e de posição 0,00002 m — PASS (PoseCheck.log). Banco original do projeto de validação restaurado após o teste.
- Banco KaelMoves.bytes do projeto principal não foi alterado. PortTests não foi reexecutado (nenhum script C# mudou). Falta o usuário autorar no Blender e conferir em Play.

### 30/12/2026 — Asset 3D independente da cauda (Tail.glb e Tail.fbx)
- `Tools/anim/build_tail.py` (Blender 5.3.1) extrai a cauda do GLB da Lyra: vértices deformados apenas por Tail0..Tail7 (inclui a ponta, cujos pesos são 0,17 em Tail7), solda costuras (716 vértices, 1404 faces) e fecha a abertura da base (1 face). Recentraliza Tail0 na origem e usa material branco liso — na textura original todos os UVs da cauda caem no mesmo pixel branco, então a textura de 2048 px do corpo não é embutida.
- Saída em `Assets/AstralSurge/Models/`: `Tail.glb` (74 KB) e `Tail.fbx` (228 KB), com esqueleto Tail0..Tail7 e dois clipes em loop a 30 fps: Idle (2,4 s) e Swing (1,0 s), gerados pela mesma oscilação do FightPose (amplitude por osso, defasagem e aceno vertical).
- Reimportação no Blender: GLB com 728 vértices/1414 faces e FBX com 716/1405; ossos Tail0..Tail7; ações Idle/Swing de 2,4 s e 1,0 s. Deslocamento máximo da ponta (Tail7) 0,20 m no Idle e 0,26 m no Swing.
- Unity 6000.7.1f1 em cópia isolada (`KaelMotionPort/Validation`, `TailCheck.Run`, log `TailCheck.log`): GLB e FBX importam com 728 vértices e 8 ossos; clipes Idle 2,400 s e Swing 1,000 s; Tail0 fixo em (0,0,0); deslocamento da ponta 0,208/0,232 m no GLB e 0,207/0,236 m no FBX. No FBX os clipes aparecem como `TailRig|Idle` e `TailRig|Swing`.
- Prévia em Cycles em `KaelMotionPort/Validation/TailSheet.png` (4 fases do Swing). Metas gerados pelo Unity: `Tail.glb.meta` e `Tail.fbx.meta`.
- O asset não está referenciado em nenhuma cena/personagem; não testado em Play.

### 30/12/2026 — Controle do Blender ao vivo (MCP / plugin)
- Descoberto que o addon `blender_mcp.py` ("MCP for Blender" 2.12, ahujasid) ja estava instalado e habilitado no Blender 5.3.1 do usuario; em interface grafica ele sobe o servidor socket em 127.0.0.1:9876 (auto-start). Em `--background` nao sobe.
- Criado `Tools/blender-link/bl.py` (cliente socket: ping, scene, exec, file, shot) e `.mcp.json` na raiz do projeto registrando o servidor MCP `blender` (`uvx mcp-for-blender`). Handshake stdio testado: `initialize` OK, `serverInfo` "MCP for Blender" 1.30.0, `tools/list` com 14 ferramentas (`get_scene_info`, `execute_blender_code`, `look`, `render_cloud`, ...). As ferramentas MCP so devem aparecer no Qoder apos reiniciar (nao expostas nesta sessao); por isso foi usado o `bl.py`.
- Blender aberto em GUI com `Tools/anim/source/Lyra.blend`: ping `{"pong": true}`, cena fps 30, range 1..12, 3 objetos (`Lyra Voss`, `Mesh_0`, `Icosphere`), acao ativa `light1`, modo POSE; `exec` leu/escreveu frame e viewport; `get_viewport_screenshot` gravou `KaelMotionPort/bl_viewport*.png` (frame 7 conferido em 3/4). Nenhum arquivo do jogo alterado nesta etapa.

### 30/12/2026 — Controle do PC pelo agente (DeskDive + Tools/pc-link)
- DeskDive 0.5.2 (deskdive-x86_64-pc-windows-msvc.zip) extraido em `D:/GRAND FIGHT/tools/deskdive`. O servidor MCP `deskdive mcp` responde (6 ferramentas: desktop_observe, desktop_act, overlay_annotate, session_status/resume/stop) e o doctor confirma injecao de entrada disponivel.
- Captura de tela do DeskDive indisponivel nesta maquina: `StartCapture failed (0x80070005)` (WGC, E_ACCESSDENIED), tanto elevado quanto em integridade media (`runas /trustlevel:0x20000`). Causa provavel: Windows 11 25H2 build 26200 (mesmo problema relatado em Likely7/Veyra-NRVideo#66, WGC em thread sem bomba de mensagens). Sem observacao, os tools do DeskDive nao servem para controle; nao foram registrados no `.mcp.json`.
- Criado `Tools/pc-link/pc.py` (Python + ctypes + Pillow): screenshots via GDI (ImageGrab), mouse/teclado via SendInput com coordenadas absolutas do desktop virtual: `windows`, `active`, `focus`, `shot` (com --roi e --max), `move`, `click` (left/right/middle, --count), `drag`, `scroll`, `key` (chords tipo ctrl+s), `type` (Unicode), `pos`.
- Testes ao vivo: `windows` listou as janelas; `shot` gravou 1920x1080 (depois reduzido) com o Unity em Play Mode; `move` exato em 500,500 / 960,540 / 1800,1000 / 0,0; janela Tk de teste: `click`, `type "ola Qoder 123"`, `key enter`, `key shift+a`, `key ctrl+b` chegaram como texto no alvo; `focus` alternou Blender (maximizado, -8,-8 a 1928,1088) e Explorer e devolveu o foco. Cursor sofre deriva se o mouse fisico for movido ao mesmo tempo; clique usa mover+clicar no mesmo processo.

### 30/12/2026 — Golpes da Lyra autorados no Blender ao vivo (light1..4, heavy)
- Criado `Tools/anim/author_clips.py`: poses em direcoes de espaco de modelo (+X direita, +Y cima, +Z frente) com quadril/tronco em angulos, bracos/antebraco por direcao alvo e pernas por `legs(aF,bF,aR,bR)` (angulos a partir da vertical, pes na mesma altura nas poses de apoio); `CLIPS` amarra pose a tempos (s) e permite mistura slerp entre poses; `build_action` grava keys Bezier (Fake User) quadro a quadro, com o ultimo keyframe em frame fracionario 1+t*30. Funcoes auxiliares: `build`, `catalog` (FK de maos/pes), `render` (viewport offscreen por GPUOffScreen com camera propria, 4 vistas).
- Editado no Blender 5.3.1 aberto via `Tools/blender-link/bl.py exec` (addon em 127.0.0.1:9876) e salvo `Tools/anim/source/Lyra.blend`: acoes `Idle`, `light1` (refinado: jab de esquerda, 0,37 s), `light2` (cruzado de direita, 0,36 s), `light3` (gancho de esquerda, 0,42 s), `light4` (chute rodante de direita com chamber/retract/land, 0,63 s) e `heavy` (martelo descendente de direita com load alto atras, 0,89 s). Todos comecam e terminam no mesmo `GUARD` para encadear combos; impacto no fim do windup, mantido no hitstop, recuperacao por mistura de volta ao guarda.
- Conferencia visual: previas renderizadas em `KaelMotionPort/shots/*.png` (poses-chave e transicoes: recuperacao do light2, retracao/aterrissagem do light4, volta do heavy) sem membros quebrados nem pes flutuando nas poses de apoio.
- Exportado em lote headless (`export_bank.py --fps 100`): `KaelMoves.bytes` com 17 clipes, 1854 amostras, contagens iguais as originais: light1 38, light2 37, light3 43, light4 64, heavy 90; os outros 12 clipes preservados byte a byte. Duracao 0,370/0,360/0,420/0,630/0,890 s sem aviso de duracao. O `--fps` so controla a densidade de amostras (o jogo le por tempo normalizado `u*(n-1)` em `KaelMotion.SampleKael`).
- Unity 6000.7.1f1 em copia isolada (`KaelMotionPort/Validation`, `RenderLyra.Run`, log `render_lyra.log`): `LYRA_POSE_OK`, sem NaN; maos/pes no clipe (x,y,z): light1 maos (0,19;1,18;0,24)/(-0,07;1,17;0,72) pes (0,19;0,08;-0,16)/(-0,15;0,09;0,23); light2 maos (0,07;1,17;0,70)/(-0,34;1,14;0,35); light3 maos (0,16;1,18;0,16)/(0,02;1,27;0,61); light4 maos (0,19;1,20;0,58)/(-0,39;0,88;-0,36) pes (-0,15;1,00;0,72)/(-0,14;0,08;0,11); heavy maos (0,01;0,96;0,73)/(-0,41;1,10;0,21). Contact sheet `Validation/LyraBank.png`.
- Banco instalado em `Assets/AstralSurge/Resources/KaelMoves.bytes` (207824 bytes, parse KML1 OK); copia anterior em `Tools/anim/backup/KaelMoves.before_clips.bytes`. `export_bank.cmd` ganhou 3o argumento opcional de fps e aceita `todas`; `.gitignore` ignora `__pycache__/`. Documentacao em `Tools/anim/README.md`.
- Nao alterado nenhum script C#. Nao testado em Play Mode: falta conferir em jogo a leitura dos golpes (tempos de impacto vem de MotionData/dados de luta, nao do banco) e o encadeamento dos combos.

### 30/12/2026 — Cauda animada nas acoes do Blender ao vivo (Lyra.blend)
- Via MCP (execute_blender_code) no Blender 5.3.1 aberto, adicionadas chaves de rotacao em Tail0..Tail7 (32 curvas por acao: 8 ossos x 4 componentes de quaternion) em todas as 6 acoes de `Tools/anim/source/Lyra.blend`: Idle (frames 0..120, amplitude 5 graus, 2 ciclos), light1 (1..12, 9 graus, 1 ciclo), light2 (1..12, 9 graus), light3 (1..14, 10 graus), light4 (1..20, 11 graus) e heavy (1..28, 7 graus). Formula igual a `build_tail.py`/`FightPose.UpdateTail`: queda de 6% por osso, defasagem por osso, aceno vertical com 35-40% da amplitude; quadros finais das acoes fracionarias arredondados para cima (heavy 27,7->28; light2 11,8->12; light3 13,6->14; light4 19,9->20).
- Contagem de fcurves por acao (canal OBLyra Voss): Idle 48 (16 do corpo + 32 da cauda), light1/light2/light3/light4/heavy 88 (56 do corpo + 32 da cauda); nenhuma curva do corpo removida ou alterada.
- Verificacao em Blender: deslocamento maximo da ponta Tail7 no espaco do mundo ao longo de 5 amostras: Idle 0,20 m, light1 0,18 m, light2 0,40 m, light3 0,15 m, light4 0,47 m, heavy 0,50 m (inclui o movimento do corpo). Conferencia visual com `look` (frames 3, 18, 33 e 48 do Idle, vista lateral): a curvatura da cauda muda entre os quadros.
- Backup antes de salvar em `Tools/anim/source/Lyra.backup-tail.blend`; `Lyra.blend` salvo e restaurado em light1, frame 7, modo POSE.
- `KaelMoves.bytes` nao foi reexportado: `export_bank.py` le apenas os 14 ossos do corpo, entao o jogo continua com a cauda procedural do FightPose. Nada testado em Play Mode; nenhum script C# alterado.

### 30/12/2026 — Clipes da Lyra a partir do Dragon Ball XV2 (#EAN)
- Criado `Tools/anim/xv2_clips.py` (Python puro, sem bpy): parser do `#EAN` (ESK + 82 animacoes do `Tools/anim/source/xv2/SYF.ean`, copiado do `Downloads.rar` — moveset do Vegetto no XV2), FK com slerp e retarget para os 14 ossos da Lyra/Kael (`Db = C·D·C⁻¹·F_xv2·F_lyraᵀ`, referencial canonico por osso a partir de `rig.rest_pos`). Criado `Tools/anim/xv2_publish.py` (Blender headless): converte com `export_bank.frame_to_joints` e grava KML1 preservando bytes dos clipes nao gerados.
- Mapeamento final (17 clipes): idle VTO_BAS_STAND (96..246), walk GOK_BAS_WALK (0..70), run VTO_BAS_RUN (0..30), fly VTO_BAS_BUKUU_F_S (0..40), block VTO_GRD_KAMAE (65..83; tronco/bracos da KAMAE, quadril/pernas do idle porque a KAMAE original ergue o joelho direito), dash VTO_BAS_BOOST_F_00, light1 ATC_002, light2 ATC_001, light3 ATC_004, light4 ATC_008, heavy ATC_005, counter ATC_011, blast ATC_SHOT_N, special ATC_SHOT_N, air1 ATC_019, air2 ATC_012, air3 ATC_015. Ancoras de tempo alinham o pico de cada golpe ao `Windup/Duracao` de `Moves.cs`; emendas dos loops medidas (idle 0,0°, walk 0,0°, block 1,5°, run 12,3° max na canela E).
- Conferencia visual: 102 renders offscreen no Blender aberto (vistas 3/4, frente e perfil; `lift` = clamp de plantio do jogo) em `D:/GRAND FIGHT/refs_dl/ean_work/shots` e folhas de contato em `.../ean_work/sheets`. Foram descartados ATC_009 (peito a 70° no impacto) e ATC_006 (quase deitado durante o feixe). Todos os 17 clipes ficam com o pe mais baixo dentro do clamp (residuo 0, exceto dash, id aereo, +0,062 em 2 de 23 amostras) e comecam/terminam na pose neutra (ATC_004 comeca no meio de um combo XV2).
- Exportado em headless (`xv2_publish.py --base backup/KaelMoves.before_xv2.bytes`): banco com 17 clipes, 1.247 amostras, 139.840 bytes (antes 207.824 bytes, 1.854 amostras). Parse KML1 independente: 17 clipes, todos os quaternions unitarios (erro max 0,0001).
- Unity 6000.7.1f1 em copia isolada (`KaelMotionPort/Validation`, `RenderLyra.Run`, log `LyraBankXv2.log`): `kaelBank=True`, `LYRA_POSE_OK`, 16 poses sem NaN; maos e pes coerentes (ex.: light3 mao E (-0,01;1,51;0,32) no alto; block maos (-0,04;1,17;0,19)/(0,03;1,09;0,22) e pes (0,17;0,08;-0,17)/(-0,30;0,08;0,20); special bracos junto ao centro, sobrepostos pelo AimHands em jogo). Folha `LyraBank.png` copiada para `ean_work/sheets/LyraBank_xv2.png`; a copia do banco no projeto de validacao tambem recebeu o banco novo.
- Banco instalado em `Assets/AstralSurge/Resources/KaelMoves.bytes` (139.840 bytes); copia anterior (clipes autorados + 12 originais) em `Tools/anim/backup/KaelMoves.before_xv2.bytes`. Documentacao em `Tools/anim/README.md`. Nenhum script C# alterado; PortTests nao reexecutado; nao testado em Play Mode (altura do corpo, encadeamento de combos e special com AimHands a conferir em jogo).
- `.hunt` do Budokai 3 (Gohan Kamehameha): nao convertido. `ANM.hunt` = 440 blocos (64–12736 bytes) com tabela de offsets e dados compactados, sem magica/nomes/floats; sem especificacao publica encontrada; exigiria engenharia reversa do binario PS2. O `EMBPack.v3.3.2.zip` e ferramenta de `.emb` do XV2 (nao foi usado); o zip em `Downloads` tem 0 byte e o `.part` ao lado e o zip real (41,8 MB).

### 30/12/2026 — Cauda reconferida com o banco XV2
- Reexecutado `RenderLyraTail.Run` no projeto isolado (`D:/GRAND FIGHT/KaelMotionPort/Validation`, log `LyraTailXv2.log`) com o banco XV2 instalado (139.840 bytes, 17 clipes): `TAIL_OK`, sem exceção nem NaN. A cauda continua procedural no `FightPose.UpdateTail` (não depende de curvas de cauda no banco), e o `FightPose.cs` não foi alterado.
- Posição da ponta Tail7 em 4 amostras por clipe (espaço do mundo, inclui o movimento do corpo): idle (0,13;0,50;-0,43) a (0,09;0,50;-0,45) — variação ~0,04 m; run de (0,51;0,53;-0,16) a (0,21;0,57;-0,50) — ~0,45 m; fly (0,42;0,74;-0,29) a (0,38;0,84;-0,36); heavy de (0,12;0,48;-0,42) a (0,56;0,53;0,19) — ~0,75 m. Folha de render `LyraTail.png` (material bege de teste, 4 clipes × 4 tempos): cauda visível e mudando de curvatura em todos.
- Cauda nas ações do `Tools/anim/source/Lyra.blend` (em disco, Blender fechado): 6 ações com 32 curvas de cauda cada (Idle 0..120; light1 1..12; light2 1..12; light3 1..14; light4 1..20; heavy 1..28), inalteradas desde 02:47.
- Pendência mantida: `Tail.glb`/`Tail.fbx` independentes seguem com material branco liso (não usados no jogo); não testado em Play Mode após o banco XV2.

### 30/12/2026 — Screl na Ilha Astral
- As ondas comuns do setor 0 usam os Screl Musgo (brutamontes), Cobalto (duelista) e Cobre (atirador). O treino, os guardiões e o setor 1 mantêm o modelo anterior.
- A cópia de validação do Unity gerou a prévia e amostrou 17 movimentos nos três modelos. Screl3.log registra os materiais. Screl5.log confirma as alturas, os materiais distintos, a seleção do banco e as exclusões em EnemyVisual.
- Compilação dos scripts do projeto principal sem erros, com avisos de campos não usados e amortecimento obsoleto. Não foi executada uma luta em Play. Importação da Arena 1 mantida.

### 30/12/2026 — Modelos jogáveis atualizados
- Fighter.Start chama InstallHeroes para instalar os prefabs Heroes/Azul (Kael, 2.glb) e Heroes/Vinho (Lyra, 1.glb). Os modelos anteriores foram mantidos na cena salva como reserva. As versões para jogo têm 78.000 triângulos e 24 ossos cada, incluindo 8 na cauda.
- Testes isolados Heroes1.log e Heroes2.log em ../../KaelMotionPort/Validation confirmaram 17 movimentos, carregamento e contato em piso plano, inclinação de 14 graus e parede. As solas em repouso no plano ficaram de 8 a 10 mm abaixo da superfície. Prévia em ../HeroWork/Heroes.png.
- Scripts compilados com as referências do projeto principal, com avisos preexistentes. A validação de uma partida no editor principal continua pendente.

### 30/12/2026 — Pose base de Kael e Lyra
- Corrigida a inclinação da cabeça em 26,5 graus somente no clipe idle dos novos heróis. A correção entra antes da interpolação.
- Unity isolado, Neck2.log. Nas 201 amostras de cada herói, a inclinação ficou de -0,35 a 2,58 graus. A comparação de frente e perfil está em ../HeroWork/NeckFix.png. A rotação da cabeça foi conferida aos 0,14 s nos outros 16 clipes sem diferença acima de 0,1 grau.
- Compilação dos scripts principais sem erros. Play da cena principal não executado.

### 30/12/2026 - Aura do Kael
- Integração dos vídeos Blue Aura e Anime Auras Winds Swirly Lines em KaelFluxFrames, 4096 x 4096. Verificação de alfa com FFmpeg e PowerShell encontrou conteúdo nos 150 quadros de chama e 158 de vento. A chama repete a partir do quadro 30 e o vento volta ao início.
- Scripts do projeto compilados pelo Roslyn do Unity com as referências da cena principal, código 0 com avisos. Log em ../../KaelMotionPort/Validation/FluxCompile.log.
- Conferência de escala em composição aproximada sobre Heroes.png, em ../../KaelMotionPort/fxutil/fit.png. A execução isolada FluxCheck.Run terminou antes da renderização por falha de conexão com o Unity Licensing Client (Flux.log, código 199). Falta testar shader URP, câmera, transições e desempenho em partida com Z.

### 30/12/2026 — Lyra Vi
- LyraVi.bytes contém 12 clipes adaptados do SYF.ean do Vi Moveset. Mapeamento no script ../LyraVi/build.py. Apenas modelos Lyra usam esse banco. Os demais movimentos, incluindo o especial, continuam no banco comum.
- Vi2.log na cópia isolada do Unity registrou 12 clipes exclusivos para Lyra, zero para Kael e Screl. Verificados 17 movimentos, contato no plano e na rampa de 14 graus e inclinação da cabeça de Lyra em repouso de -1,92 a 3,62 graus.
- Scripts do projeto principal compilados sem erros. Ainda falta conferir a sequência de golpes durante uma partida no Play.

# Grand Fighter Z — recuperação e revisão de 30/12/2026

O projeto principal é `D:\GRAND FIGHT\jogo versao inicial\My project (5)`. A cena de jogo é `Assets/versa 1.unity`. A cena 23 contém câmera e luz. Os visuais Azul e Vinho são instalados em Play Mode. A cena salva mantém os modelos de reserva.

## Diagnóstico

O Unity registrou CS0103 em ArenaData.cs. O importador também deixou um objeto de erro no lugar da malha do mapa. O arquivo FBX original coincidiu com duas cópias anteriores. Durante a reimportação, o gerador de UVs de iluminação ficou ocupado e foi encerrado. Uma segunda instância órfã também foi encerrada. A importação após desativar somente a geração de UVs secundárias levou 5,536 s na reabertura do editor. As coordenadas de textura originais foram mantidas. Se futuramente a arena passar a usar iluminação pré-calculada, revisar as UVs para esse fim.

## Evidências no projeto principal

| Área | Problema e mudança | Resultado observado |
|---|---|---|
| Compilação e mapa | Qualificação de ScriptableObject.CreateInstance e ajuste de model.fbx.meta | 1.151.745 vértices, textura BaseColor, malha visual e colisão válidas |
| Troca de arena | O Vale continuava desenhado após desativar apenas o filho de colisão. O ciclo seguinte começava na onda 9. FightFinals.cs agora alterna a raiz e reinicia pela rotina comum | Onda 5 no Vale e onda 1 na volta. Raiz do Vale inativa na Ilha e testes de chão válidos nos dois mapas |
| Cenário | ArenaOne.cs e ArenaSea.cs recriam o mar e as barreiras ao carregar a cena e liberam os recursos gerados | Mar, céu e 64 barreiras presentes após recompilação |
| Personagens | Modelos e esqueletos conferidos. Escolha manual de Kael protegida por salvamento prévio e Undo | AzulBody e VinhoBody visíveis em treino. Troca para Lyra validada no menu |
| História e chefes | Chamadas de teste às rotinas de jogo no Play Mode, com transições forçadas | Abertura da história, Screl Musgo, Varkon e Oráculo de Âmbar. XP inalterado durante o teste de transição |
| HUD e menu | Separados título e barras, ampliada a faixa de comandos. Corrigidas barra de XP no nível máximo e pose com movimento reduzido | Capturas do menu e treino no Unity |
| Câmera e controle | Tratamento de alvo na vertical, zoom travado e camada de parede invisível | Compilou. Falta conferir todas as situações de controle manual |
| Combate e perfis | Relógio próprio para a animação de derrota e validação de atributos com risco de estouro | 168 verificações de lógica aprovadas, incluindo cinco novas |
| Animações | compare.cjs passou a distinguir poses próprias do Unity das que seguem a referência web e verifica os esqueletos usados | 409 verificações aprovadas |
| Destruição | Corrigidos índices, material da cratera, física e descarte de fragmentos | Em objeto temporário na cena, com e sem pré-alocação, foram gerados 3 fragmentos e 48 triângulos com normais para cima. Objeto removido após teste |
| Componentes opcionais | ArenaLoader, ArenaLOD e FootIK receberam correções de validação, material e posicionamento | Compilados. Não foram adicionados à cena principal |

## Verificação e limites

A revisão cobriu os 28 scripts C# de jogo e quatro scripts próprios de editor. A verificação de sintaxe leu 12 ferramentas Python sem executá-las. Os comandos de regressão foram `dotnet build PortTests/PortTests.csproj --artifacts-path Library/PortTestsQA -c Release`, execução da DLL gerada, `node PortTests/compare.cjs` e `git diff --check -- Assets/AstralSurge PortTests`. As duas suítes somam 577 verificações. A última consulta ao console do jogo não mostrou erros. O Unity registrou aviso de reinício por recompilação e o serviço de licenças registrou mensagens de consulta de permissões sem impedir o Play Mode.

A verificação separada foi interrompida a pedido. As correções da revisão e as provas em execução foram feitas no projeto principal. Não houve restauração de um commit antigo. A cópia anterior e o backup dos perfis feitos antes da intervenção ficam em `D:\GRAND FIGHT\Recuperacao-20261230-093315`. Os backups refletem etapas anteriores, não a revisão final.

Não houve campanha completa, teste de longa duração, build distribuível ou ativação de protótipos gráficos. Há arquivos gráficos experimentais fora da cena com referências inválidas, inclusive variantes Anime de materiais e GraphicsProfile.asset. As funções de importação manual e de desfazer a troca de modelo não foram executadas para preservar os modelos atuais. O jogo não foi validado em outras máquinas.
