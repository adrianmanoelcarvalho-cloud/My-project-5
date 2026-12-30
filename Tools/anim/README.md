# Animacoes no Blender → KaelMoves.bytes

Pipeline para animar os personagens (Lyra Voss, Kael Arden, Kael Novo) no Blender e
exportar direto para o banco de animacoes que o jogo usa (`Assets/AstralSurge/Resources/KaelMoves.bytes`).

## Passo a passo

1. **Abrir o personagem no Blender** (fps 30 ja configurado):
   - Duplo clique em `Tools/anim/abrir_lyra.cmd` — abre `source/Lyra.blend`, que ja vem
     com a Lyra em Pose Mode e as acoes `Idle`, `light1`, `light2`, `light3`, `light4`
     e `heavy` ja autoradas (comeco e fim sempre na pose de guarda).
   - Ou `start_blender.cmd` (abre a Lyra direto do GLB), ou
     `"D:\GRAND FIGHT\blender\blender.exe" --python Tools/anim/import_character.py`.
   - Salve uma copia de trabalho em `Tools/anim/source/` (ex.: `source/Lyra.blend`).
   - Para reabrir depois: `start_blender.cmd "Tools\anim\source\Lyra.blend"`.

   **Dicas dentro do Blender**
   - Girar a vista: botao do meio do mouse; pan: Shift + botao do meio; zoom: roda.
     Teclado numerico: 1 frente, 3 lado, 7 topo, ponto enquadra o osso selecionado.
   - Espaco toca a animacao; setas esquerda/direita mudam o quadro.
   - Clique num osso para selecionar (Alt+Z liga o raio-X para ver ossos atraves da malha).
   - Girar osso: `R` e depois `X`, `Y` ou `Z` (global) e digite o angulo; `R` + a mesma
     letra duas vezes (`R X X`) gira no eixo local do osso. `Alt+R` limpa a rotacao.
   - Com o osso posado, `I` > Rotation grava o keyframe. `A` seleciona todos os ossos.
   - Copiar pose: `Ctrl+C`; colar no outro quadro: `Ctrl+V`; espelhada: `Ctrl+Shift+V`.
   - Dope Sheet > Action Editor mostra os keyframes; `G` move, `X` apaga.
   - O botao de escudo (Fake User) da Action precisa ficar ativo ao salvar.
   - So rotacoes de ossos vao para o jogo; transladar o corpo/osso (`G`) nao e exportado.
     Os pes podem flutuar um pouco no viewport porque o jogo planta os pes por codigo.

2. **Criar/editar a acao**
   - Selecione o armature, crie uma **Action** com o nome exato do clipe do jogo
     (`idle`, `walk`, `run`, `light1`, `heavy`, `special`...).
   - A duracao da acao no Blender deve bater com a duracao do clipe no jogo
     (tabela abaixo). O exportador avisa quando a diferenca passa de 2%.
   - Poses sao autoradas normalmente (FK, IK, copiar poses etc.). O exportador le o
     resultado final de cada osso a cada quadro.
   - Mantenha o **scene FPS em 30** (o importador ja deixa assim). Mudar o FPS depois
     altera a duracao das acoes existentes.

3. **Exportar para o banco**
   - `Tools\anim\export_bank.cmd "Tools\anim\source\Lyra.blend" idle` (so a acao `idle`)
   - ou `Tools\anim\export_bank.cmd "Tools\anim\source\Lyra.blend"` / `... todas` (todas as acoes)
   - `Tools\anim\export_bank.cmd "Tools\anim\source\Lyra.blend" light1,light2,heavy 100`
     exporta so as acoes listadas com `--fps 100` (ver "Densidade de amostras" abaixo).
   - O exportador mescla no `KaelMoves.bytes` do jogo: clipes com mesmo nome sao
     substituidos, os demais ficam intactos (bytes originais preservados).
   - O banco original e guardado uma vez em `Tools/anim/backup/KaelMoves.original.bytes`.
   - Equivalente manual:
     `blender --background personagem.blend --python Tools/anim/export_bank.py -- --base KaelMoves.bytes --out KaelMoves.bytes --actions idle,run --fps 100`

   **Densidade de amostras (`--fps`)**: e so a taxa de amostragem gravada no banco, nao a
   duracao. O jogo (`KaelMotion.SampleKael`) le os quadros por tempo normalizado
   (`u * (n-1)`), entao qualquer densidade toca na mesma duracao. O banco original tem
   ~100 amostras por segundo; exportar com `--fps 100` reproduz a mesma contagem
   (light1 38, light2 37, light3 43, light4 64, heavy 90). Com o padrao 30 os clipes
   ficam com 12–28 quadros e interpolacao mais grosseira entre as poses-chave.

## Clipes conhecidos e duracoes

| Clipe | Duracao (s) | | Clipe | Duracao (s) |
|---|---|---|---|---|
| idle | 2.00 | | air1 | 0.35 |
| walk | 0.90 | | air2 | 0.39 |
| run | 0.62 | | air3 | 0.62 |
| fly | 1.00 | | light1 | 0.37 |
| block | 0.30 | | light2 | 0.36 |
| dash | 0.22 | | light3 | 0.42 |
| heavy | 0.89 | | light4 | 0.63 |
| counter | 0.46 | | blast | 0.42 |
| special | 2.35 | | hover | 1.20 |
| land | 0.32 | | hurt | 0.28 |
| charge | 0.18 | | transform | 1.50 |
| teleport | 0.28 | | dead | 0.70 |

Os 17 clipes presentes no banco: `idle, walk, run, fly, block, dash, light1, light2,
light3, light4, heavy, air1, air2, air3, counter, blast, special`.
Os demais ids (`hover`, `land`, `hurt`, `charge`, `transform`, `teleport`, `dead`)
ainda usam a animacao procedural de `MotionData`; se criar a acao com esses nomes
e exportar, ela passa a valer automaticamente.

## O que o banco guarda (e o que nao guarda)

- 14 rotacoes absolutas por quadro, no espaco do modelo: quadril, coluna (baixo),
  coluna (topo), cabeca, braco/antebraco E e D, coxa/canela/pe E e D.
- **Nao guarda translacao**: o deslocamento vertical (plantar os pes / pulo) e o
  passo do walk/run continuam sendo calculados pelo jogo (`KaelMotion.cs`/`FightContact.cs`).
- Cauda (Tail0..7), dedos (grip) e a mira das maos do `special` sao procedurais no
  jogo e sobrepoem o clipe.
- Rig necessario: os mesmos ossos da Lyra/Kael GLB (Hips, Spine, Chest, Neck, Head,
  Left/Right Arm/ForeArm/Hand, Left/Right UpLeg/Leg/Foot). Funciona com prefixos
  tipo `mixamorig:`.
- Coluna com mais de 2 ossos (ex.: KaelNovo.fbx): o formato tem 2 slots; o osso
  inferior e o superior sao exatos, os intermediarios sao interpolados.

## Autoria por codigo dos golpes (`author_clips.py`)

Os clipes `light1` (jab de esquerda), `light2` (cruzado de direita), `light3` (gancho de
esquerda), `light4` (chute rodante de direita) e `heavy` (martelo descendente com a
direita) sao gerados por `author_clips.py` dentro do Blender aberto, sem editar ossos a
mao. O script guarda as poses como parametros legiveis e grava Actions reais (keys
Bezier, Fake User), que depois saem pelo `export_bank.py` como qualquer outra acao.

**Convencao de espaco (modelo Unity)**: +X = direita da personagem, +Y = cima, +Z =
frente (a personagem olha para +Z; esquerda = -X). As poses em `POSES` misturam:

- `hips_yaw`/`twist`: giro em Y, positivo vira para a direita e leva o ombro ESQUERDO a
  frente (jab/gancho de esquerda); negativo leva o ombro DIREITO a frente.
- `hips_lean`/`lean`: inclinacao em X, positivo para frente. `side`: topo do tronco para
  a esquerda quando positivo. `head_*`: offset da cabeca em relacao ao peito.
- `l_arm`, `l_fore`, `r_arm`, `r_fore`: direcao final do osso no espaco do modelo
  (ombro->cotovelo e cotovelo->mao). O script compensa quadril/tronco (`_limb`).
- Pernas pelo helper `legs(aF, bF, aR, bR, l_out, r_out)`: angulos em graus a partir da
  vertical (coxa aF/aR, canela bF/bR; canela negativa = joelho a frente/dobrado); a
  ponta do pe (`l_foot`/`r_foot`) aponta para frente virada para fora. Onde as poses
  fogem disso (chute, por exemplo) passam-se `r_thigh`/`r_shin`/`r_foot` como vetores.
  Como o jogo so guarda rotacoes e planta os pes pelo mais baixo, manter os dois pes
  na mesma altura nas poses de apoio evita o corpo "flutuar" ou afundar.
- `CLIPS[nome] = (duracao_s, [(t_s, pose), ...])`. `pose` e um nome de `POSES` ou uma
  mistura `("POSE_A", "POSE_B", t)` que interpola quadro a quadro (slerp) — usada na
  recuperacao para voltar suave ao `GUARD`. Todo clipe comeca e termina em `GUARD`
  (o mesmo de todos), para encadear combos sem salto.

**Uso ao vivo** (Blender aberto com `source/Lyra.blend`):

```
python Tools/blender-link/bl.py exec "import sys, importlib; sys.path.insert(0, r'D:/GRAND FIGHT/jogo versao inicial/My project (5)/Tools/anim'); import author_clips as ac; arm = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE'][0]; ac.build(arm, list(ac.CLIPS))"
python Tools/blender-link/bl.py exec "...importlib.reload(ac); ac.catalog(arm)"        # posicoes FK de maos/pes por pose
python Tools/blender-link/bl.py exec "...print(ac.render('light1', 4, 'D:/.../light1_hit.png', view=0))"
python Tools/blender-link/bl.py exec "import bpy; bpy.ops.wm.save_mainfile()"
```

Ao editar `author_clips.py` com o Blender aberto, faca `importlib.reload(ac)` antes de
usar (o modulo fica em cache). `ac.render(acao, quadro, caminho, view=0..3, dist,
target, max_size)` desenha a viewport por GPUOffScreen com matriz de camera propria
(views: 0 frente-direita, 1 frente-esquerda, 2 frente, 3 perfil direito) e nao depende
do redesenho da janela — o screenshot do addon usa uma matriz de visao antiga enquanto a
janela nao redesenha. `ac.catalog(arm)` imprime mao E/D e pe E/D em coordenadas do
modelo para conferir cada pose sem precisar renderizar.

**Depois de salvar o .blend**: exportar e conferir no projeto de validacao Unity:
`export_bank.cmd "Tools\anim\source\Lyra.blend" light1,light2,light3,light4,heavy 100`
e rodar `RenderLyra.Run` em `KaelMotionPort/Validation` (confere alturas/posicoes e gera
`LyraBank.png`).

Tempos-chave atuais (segundos):

| Clipe | Golpe | Ataque em | Duracao | Chaves |
|---|---|---|---|---|
| light1 | jab de esquerda | 0,110–0,155 | 0,37 | guarda, coil, hit, hit2, 2 misturas, guarda |
| light2 | cruzado de direita | 0,100–0,145 | 0,36 | guarda, coil, hit, hit2, 2 misturas, guarda |
| light3 | gancho de esquerda | 0,130–0,175 | 0,42 | guarda, load, hit, hit2, 2 misturas, guarda |
| light4 | chute rodante de direita | 0,170–0,210 | 0,63 | guarda, chamber A/B, hit, hit2, retract, land, 2 misturas, guarda |
| heavy | martelo descendente (D) | 0,410–0,470 | 0,89 | guarda, load1, load2, release, hit, hit2, 2 misturas, guarda |

`Tools/anim/backup/KaelMoves.before_clips.bytes` e a copia do banco do jogo anterior a
esses clipes (para voltar atras basta copiar por cima de `KaelMoves.bytes`).

## Clipes do Dragon Ball XV2 (`#EAN`) — `xv2_clips.py` + `xv2_publish.py`

Os 17 clipes do banco tambem podem vir do `source/xv2/SYF.ean` (moveset do Vegetto
no XV2: 82 animacoes, 144 ossos, 60 fps; copiado do `Downloads.rar` do usuario, pasta
"Better Base Vegito Moveset"). `xv2_clips.py` (Python puro, sem bpy) le o `#EAN`:
esqueleto embutido (ESK), track de rotacao (quaternions `half`, slerp entre chaves),
FK e retarget para os 14 ossos da Lyra/Kael — o resultado e o mesmo delta de pose que
o `export_bank.py` usa. `xv2_publish.py` roda dentro do Blender (rig do `.blend` ou
`--model`), converte com `export_bank.frame_to_joints` e grava o KML1 preservando os
bytes dos clipes nao gerados.

```
blender --background Tools/anim/source/Lyra.blend --python Tools/anim/xv2_publish.py -- ^
    --ean Tools/anim/source/xv2/SYF.ean ^
    --base Assets/AstralSurge/Resources/KaelMoves.bytes ^
    --out  Assets/AstralSurge/Resources/KaelMoves.bytes [--clips all|light1,special]

python -I Tools/anim/xv2_clips.py Tools/anim/source/xv2/SYF.ean   # tabela fonte/janela/emenda
```

**Retarget**: o XV2 usa +X esquerda, +Y cima, -Z frente; o jogo usa +X direita, +Z
frente. Cada osso mapeado copia a orientacao absoluta do osso XV2:
`Db = C · D · C⁻¹ · F_xv2 · F_lyraᵀ`, com `C` = meia-volta em Y e `F = [u, s, u×s]`
o referencial canonico (`u` = direcao do osso em repouso; `s` = dica ortogonalizada:
frente para quadril/coluna/cabeca/bracos/pernas, cima para os pes). As direcoes de
repouso da Lyra saem de `rig.rest_pos` (`lyra_dirs_from_rest_pos`). No repouso do XV2
a Lyra fica em T-pose; nas poses ela copia o XV2. So rotacoes sao copiadas: o
deslocamento do quadril (pulos/investidas) nao vem do XV2; o jogo continua ajustando
a altura (`FightContact` ao vivo / `v[18]` nos ids aereos). O `lift` usado nas
previas (`preview_xv2.py`) e o mesmo clamp do jogo: `clamp(restFeet - pe_mais_baixo, -0.47, +0.18)` com
`restFeet = 0.078`.

**Mapeamento atual** (`loop` = janela [inicio, inicio+comprimento] em quadros de
60 fps da fonte, escolhida para a emenda bater com a pose inicial; `map` = ancoras
`(u, quadro)` em que `u` e o tempo normalizado do jogo e o pico do golpe fica em
`Windup/Duracao` de `Moves.cs`):

| Clipe | Fonte XV2 | Tipo | Fonte (quadros / s) | Veloc. | Nota |
|---|---|---|---|---|---|
| idle | VTO_BAS_STAND | loop | 96..246 / 2,50 s | 1,25× | emenda 0,0°; 2 s no jogo |
| walk | GOK_BAS_WALK | loop | 0..70 / 1,17 s | 1,30× | emenda exata |
| run | VTO_BAS_RUN | loop | 0..30 / 0,50 s | 0,81× | emenda bruta 12,3° max (canela E) |
| fly | VTO_BAS_BUKUU_F_S | loop | 0..40 / 0,67 s | 0,67× | pose de voo |
| block | VTO_GRD_KAMAE | loop | 65..83 / 0,30 s | 1,00× | tronco/bracos da KAMAE; pernas e quadril do idle |
| dash | VTO_BAS_BOOST_F_00 | mapa | 0..23 / 0,38 s | 1,74× | id aereo; mergulho de arranque |
| light1 | VTO_ATC_002 | mapa | 0..41 / 0,68 s | 1,85× | jab de esquerda |
| light2 | VTO_ATC_001 | mapa | 0..50 / 0,83 s | 2,31× | direto de direita |
| light3 | VTO_ATC_004 | mapa | 0..45 / 0,75 s | 1,79× | gancho/uppercut de esquerda (comeca da pose final do ATC_003) |
| light4 | VTO_ATC_008 | mapa | 0..65 / 1,08 s | 1,72× | carga e chute alto de direita |
| heavy | VTO_ATC_005 | mapa | 0..57 / 0,95 s | 1,07× | martelo descendente de direita |
| counter | VTO_ATC_011 | mapa | 0..50 / 0,83 s | 1,81× | golpe baixo rapido de direita |
| blast | VTO_ATC_SHOT_N | mapa | 0..40 / 0,67 s | 1,59× | palma direita, base larga |
| special | VTO_ATC_SHOT_N | mapa | 0..40 / 0,67 s | 0,28× | palma (q.14), pausa, 2º empurrao (q.25); bracos sobrepostos pelo AimHands |
| air1 | VTO_ATC_019 | mapa | 0..60 / 1,00 s | 2,86× | chute voador |
| air2 | VTO_ATC_012 | mapa | 0..52 / 0,87 s | 2,22× | chute alto (perna quase vertical) |
| air3 | VTO_ATC_015 | mapa | 0..49 / 0,82 s | 1,32× | chute frontal de direita |

Notas do mapeamento:
- `block`: a `VTO_GRD_KAMAE` original ergue o joelho direito (o alvo de IK `g_R_Foot`
  tambem fica a ~0,44 m do chao); para a guarda ficar de dois pes, `CLIPS["block"]["legs"]`
  troca quadril e pernas pelos do idle (mesma janela do idle).
- `special`: o ATC_006 (double palm do combo aereo) ficava quase deitado durante o
  feixe e o ATC_009 (light3 anterior) chegava ao impacto com o peito a 70°; ambos
  foram descartados. `light3` (ATC_004) comeca no meio de um combo XV2 (primeiros
  quadros sao uma pose agachada), mas termina na pose neutra e bate com o braco
  esquerdo no alto. `light2` e `counter` mantem inclinacao forte para frente no
  impacto (42° e 55° no peito) — lidos como golpes "em investida".
- Clipes XV2 nao usados: ATC_000 (uppercut direito com salto), ATC_003/013/020/022–025
  (comecam ou terminam no meio de combos), ATC_006/009 (acima), SHOT_F/B/L/R (voo),
  NAG_* e DEM_START (cinematica/root motion), STUN_* e GRD_BREAK (reacoes).
- O `.hunt` do Tenkaichi 3 (Gohan Kamehameha) esta decodificado — ver a secao
  "Clipes do Budokai Tenkaichi 3" abaixo. O `EMBPack.v3.3.2.zip` (pacote `.emb` do
  XV2) nao foi usado: so trabalha com `.emb` e o zip em `Downloads` esta com 0 byte
  (o `.part` ao lado e o zip real de 41,8 MB).

## Clipes do Budokai Tenkaichi 3 (`.hunt`) — `t3_clips.py` + `t3_publish.py`

O pack "Gohan Kamehameha Budokai 3" (`D:/GRAND FIGHT/refs_dl/rar/_extract_gohan_kamehameha/...`)
e do **Tenkaichi 3 (motor Spike, PS2)**, nao do Budokai 3: `ANM.hunt`, `SKN.hunt` e
`EFF.hunt` sao PAK do T3 (`u32 n` + `n+1` offsets, ultimo = tamanho). `t3_clips.py`
(Python puro, sem bpy) le os dois primeiros:

- **ANM.hunt**: 440 clipes (352 com dados, 88 vazios); cada bloco e BPE (Gage, `u32
  tamanho_final + u32 comprimido`). Formato do clipe: marcador `0x61`, `u8` n. de
  eventos, `u16` ultimo quadro, 71 `u16` offsets de no (`palavra*4`; 0 = ausente),
  eventos de 16 B em `+0x94` (`<QHHI` attr, quadro, forma, arg), pistas `[u16 flags][u16
  n]`: flags 1 = `n` quaternions empacotados 8 B + `n` quadros `u16` (so rotacao);
  flags 0 = `n` chaves de 24 B `<3fIQ` (x, y, z, quadro, quat) para os nos 0 (passo do
  corpo), 2 (altura/crouch) e 52. Quats sao "smallest-three": maior componente em
  bits 60..63, tres campos de 20 bits. Fora do intervalo das chaves = identidade.
- **SKN.hunt**: PAK de 252 blocos; indice 2 `pmdl` (298 KB, `LIPS` no resto) com 62
  nos de 0x40 B (`proximo, pop, ultimo, pai, id, origem, origem_pai, reposo_local` em
  T3: +X direita, -Y cima, -Z frente; sem rotacoes de repouso). Blocos 43..51 sao
  listas UTF-16 de nomes `!F*NNN<nome>` (001 Bakuhatsu ha, 003 Full Power, 020 Chou
  Bakumadan, 030 Full Power Energy Wave, 150 Super Kamehameha): sao **IDs de golpe**,
  nao indices de clipe, e nao ha tabela golpe -> clipe no pack.
- **EFF.hunt**: so o container (6 blocos PAK, tabelas de offsets); sem nomes/floats,
  nao interpretado.

**Retarget**: `Db = C · D · C⁻¹ · F_t3 · F_lyraᵀ`, `C` = 180° em X (`(x, y, z) ->
(x, -y, -z)`), mesma FK e mesmo `F` do XV2 (`xv2_clips`), nos T3 -> ossos: 3 Hips,
16 Spine, 17 Chest, 47 Head (dica 50), 19/20/21 LeftArm/ForeArm/Hand, 33/34/35
RightArm/ForeArm/Hand, 9/10/11 LeftUpLeg/Leg/Foot, 13/14/15 RightUpLeg/Leg/Foot. So
rotacoes vao para o banco (passo, pulo e altura do corpo ficam com o jogo).

```
python -I Tools/anim/t3_clips.py <ANM.hunt> <SKN.hunt> info        # conta clipes e esqueleto
python -I Tools/anim/t3_clips.py <ANM.hunt> <SKN.hunt> clip 379 150   # um ou mais indices de clipe
blender --background Tools/anim/source/Lyra.blend --python Tools/anim/t3_publish.py -- ^
    --anm <ANM.hunt> --skn <SKN.hunt> --base Assets/AstralSurge/Resources/KaelMoves.bytes ^
    --out  Assets/AstralSurge/Resources/KaelMoves.bytes [--clips all|special] [--map "nome=indice:q0-qN;..."]
```

`t3_publish.py` usa `t3_clips.CLIPS` (hoje so `special` = T3 379, pose de tiro de 59
quadros em base afastada com as duas maos a frente) e aceita `--map` para qualquer
nome de `export_bank.DURATIONS` com mapeamento linear `(0, q0)..(1, qN)`; os demais
clipes ficam byte a byte como estavam.

**Limites do pack**: o `ANM.hunt` e o banco comum do T3 (352 clipes: idle, passos,
investidas, socos, chutes, quedas, levantar, voo, poses de golpe paradas). Nao ha
clipe de Kamehameha (a carga com as duas maos na cintura nao aparece em nenhum clipe,
e o 150/151 sao investida e soco em base aberta); o 379 foi o escolhido para o
`special` porque o `AimHands` do `KaelMotion.cs` sobrepoe os bracos e alinha as maos
ao eixo do feixe. Tambem nao vem do `.hunt`: translacao (passo/pulo), efeitos, camera,
maos (dedos) e a maquina de estados dos golpes.

## Validacao

Teste de ida e volta (30/12/2026): acao `idle` de 2.0 s com poses conhecidas
(20° quadril, 25° tronco, bracos/pernas a 70–95°) gerada no Blender 5.3.1,
exportada para KML1 e aplicada no Unity 6000.7.1f1 no projeto de validacao
(`D:/GRAND FIGHT/KaelMotionPort/Validation`, `PoseCheck.Run`):
5 amostras × 14 ossos, erro maximo de rotacao 0.0000° e de posicao 0.00002 m — PASS.
Mesclagem tambem testada: clipes nao editados preservados byte a byte.

Teste do Tenkaichi 3 (30/12/2026): `t3_publish.py` gerou o banco candidato
(`ean_work/KaelMoves.t3.bytes`, 17 clipes, 139.840 bytes, `special` = 236 amostras
do T3 379) e `check_bank.py` acusou 0 quats fora do circulo unitario. No Unity
6000.7.1f1 (`KaelMotionPort/Validation`, `RenderLyra.Run`, log `LyraBankT3.log`):
`kaelBank=True`, `LYRA_POSE_OK`; `special` em 0,42 s com as maos a frente
(0,20;0,70;0,40)/(0,10;0,78;0,40) e em 0,85 s alinhadas pelo `AimHands` em
(0,00;0,88;0,72)/(-0,09;0,88;0,69), base afastada (pes 0,28,0,08,0,15 / -0,25,0,14,-0,24).
Folha em `KaelMotionPort/Validation/LyraBank.png`. Banco do jogo trocado depois da
copia de seguranca `backup/KaelMoves.before_t3.bytes` (os outros 16 clipes seguem
iguais aos do XV2).

## VFX do Kamehameha (feixe + carga nas maos)

Malhas e texturas dos GLBs do Nomad Sculpt (`Kamehameha vfx.glb` e
`Kamehameha charging.glb`) usadas no especial no lugar do LineRenderer antigo.

```
blender --background --python Tools/anim/kamehameha_meshes.py -- ^
    --vfx "<Kamehameha vfx.glb>" --charge "<Kamehameha charging.glb>" ^
    --out-dir Assets/AstralSurge/Resources/Kamehameha
python -I Tools/anim/kamehameha_textures.py "<Kamehameha vfx.glb>" Assets/AstralSurge/Resources/Kamehameha
```

- `KamehamehaBeam.fbx`: `Core` (Sphere UV + Sphere UV 2), `Coil` (Tube 4/5/7),
  `Bolt` (Tube 6) e `Glow` (effect 1) no espaco do feixe: eixo +Z, z=0 no orbe da mao,
  z=1 no orbe de impacto. O FBX ja chega assim no Unity (bounds lidos dos vertices).
- `KamehamehaOrb.fbx`: `Orb` (Sphere UV 5), diametro 1, centrado.
- `KamehamehaCharge.fbx`: `Core` (Sphere UV 1, esfera de diametro 1) e `Rays`
  (Cylinder, raio externo 0.5), cada peca centrada — no GLB original a esfera e um
  ponto minusculo no meio dos raios.
- `KamehamehaLines/Glow/Flame/Bolt.png`: imagens 9/11/12/13 do `vfx.glb`; o raio
  (4129x6000) vira 704x1024 em luminancia branca e recebe o tom do `_Color`.
- `Assets/AstralSurge/Resources/AstralFlux.shader` ("AstralSurge/Flux", URP, aditivo
  `Blend SrcAlpha One`, ZWrite Off, Cull Off; `_MainTex`, `_Color`, `_Power`, `_Scroll`,
  `_Tiling`).
- `Assets/AstralSurge/Scripts/KamehamehaFx.cs` (`KameFx` + ligacao no `Fighter`):
  - feixe enquanto `Beaming`: nasce em `Pos+Aim*.55`, comprimento ate o alvo (ou ponto
    de choque / chao), espessura `Clamp(.55+L*.07,.7,1.8)`; orbes nas duas pontas
    (1.15x e 1.05x a espessura), UVs rolando no eixo, pulso de brilho, fade-in de
    0.08 s e fade-out nos ultimos 0.16 s do `Active`.
  - carga no windup (`elapsed < 0.7`): segue `pose.HandMid` (`KaelMotion.cs`:
    `HasHands`/`HandMid`), cresce ate raio 0.54, raios girando em volta do eixo e
    esfera ampliada 0.6x; cor = `Combatant.Tint`.
- Validacao (30/12/2026, `KaelMotionPort/Validation`, `KamehamehaCheck.Run`, log
  `D:/GRAND FIGHT/KaelMotionPort/km_check.log`): 3 FBX e 4 texturas carregados,
  `KM_READY=True`, `KAMEHAMEHA_OK`; folha `Validation/KamehamehaSheet.png` (carga de
  frente e em 3/4, feixe lateral, por tras do atirador, vermelho de inimigo e a 20 m).

## Arquivos

- `kamehameha_meshes.py` / `kamehameha_textures.py` — extraem os VFX do Kamehameha
  (GLB → FBX/PNG em `Assets/AstralSurge/Resources/Kamehameha`).
- `export_bank.py` — exportador (Blender → KML1; tambem le o banco existente).
- `xv2_clips.py` / `xv2_publish.py` — clipes do XV2 (`#EAN`) retargetados para o rig
  da Lyra/Kael e exportados para o banco.
- `t3_clips.py` / `t3_publish.py` — leitor do `.hunt` do Tenkaichi 3 (ANM/SKN) e
  publicador dos clipes retargetados para o banco.
- `source/xv2/SYF.ean` — arquivo `#EAN` usado como fonte (moveset do Vegetto, XV2).
- `author_clips.py` — poses e clipes de golpe (light1..4, heavy) + render/catalogo.
- `import_character.py` — abre o GLB/FBX com fps 30 e armature selecionado.
- `start_blender.cmd` / `export_bank.cmd` — atalhos para Windows.
- `source/Lyra.blend` — cena de trabalho com as acoes `Idle`, `light1..4`, `heavy`.
- `backup/KaelMoves.original.bytes` — banco original; `backup/KaelMoves.before_clips.bytes`
  — banco antes dos clipes autorados; `backup/KaelMoves.before_xv2.bytes` — banco
  antes dos clipes XV2 (autorados + originais); `backup/KaelMoves.before_t3.bytes` —
  banco antes do `special` do Tenkaichi 3.

## Asset 3D da cauda (Tail.glb / Tail.fbx)

`build_tail.py` gera um asset independente da cauda, sem alterar os personagens:

```
blender --background --python Tools/anim/build_tail.py -- \
    [--source "Assets/AstralSurge/Models/Lyra Voss.glb"] \
    [--out-dir Assets/AstralSurge/Models] \
    [--preview "D:/.../TailSheet"]
```

- Extrai só os vértices deformados por Tail0..Tail7, solda as costuras de UV,
  fecha a base e coloca Tail0 na origem.
- Material branco liso (a cauda usa um único pixel branco da textura original).
- Gera `Tail.glb` e `Tail.fbx` com o rig Tail0..Tail7 e dois clipes em loop a
  30 fps: `Idle` (2,4 s) e `Swing` (1,0 s), com a mesma oscilação procedural do
  `FightPose` (defasagem por osso e aceno vertical).
- `--preview` renderiza 4 quadros do `Swing` em Cycles para conferência.
- Verificação registrada em `TEST_REPORT.md` (Blender + Unity 6000.7.1f1).

## Controle ao vivo pelo agente (MCP / plugin do Blender)

O Blender 5.3.1 ja tem o addon `blender_mcp.py` ("MCP for Blender" v2.12) instalado e
habilitado. Quando o Blender esta aberto em interface grafica ele sobe sozinho um
servidor local em `127.0.0.1:9876` (painel lateral `N` > aba **MCP for Blender** >
*Connect to MCP server* / *Auto-Start Server*). E por esse socket que o agente controla o
Blender aberto: le a cena, posa ossos, cria keyframes, salva o .blend, exporta e tira
screenshot do viewport.

- `.mcp.json` na raiz do projeto registra o servidor MCP `blender`
  (`uvx mcp-for-blender`, v1.30.0, mesma familia do addon). Depois de reiniciar o Qoder as
  ferramentas MCP do Blender (status do addon, cena, executar codigo Python, ver viewport)
  ficam disponiveis nativamente.
  Se nao aparecerem, copie o bloco `mcpServers` do `.mcp.json` para
  `%USERPROFILE%\.qoder\settings.json`.
- Sem MCP (ou na sessao atual), `Tools/blender-link/bl.py` fala direto com o socket:
  - `python Tools/blender-link/bl.py ping`
  - `python Tools/blender-link/bl.py scene`
  - `python Tools/blender-link/bl.py exec "import bpy; print(bpy.context.scene.frame_current)"`
  - `python Tools/blender-link/bl.py file caminho/script.py`
  - `python Tools/blender-link/bl.py shot D:/saida.png 900` (screenshot do viewport)
- Requisito: o Blender aberto (ex.: `abrir_lyra.cmd`) na mesma maquina. Em
  `--background` o addon nao sobe o servidor; para exportar em lote continue usando
  `export_bank.cmd`.
