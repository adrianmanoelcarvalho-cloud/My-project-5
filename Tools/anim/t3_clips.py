"""Clipes do Dragon Ball Budokai Tenkaichi 3 (PS2, .hunt) -> rotacoes de 14 ossos para KaelMoves.bytes.

Python puro (sem bpy). Le o pacote "hunt" do Tenkaichi 3 (motor Spike):
  - ANM.hunt: PAK de 440 animacoes; cada bloco e BPE (Gage, cabecalho u32 final +
    u32 comprimido) e vira um clip T3: marcador 0x61, ultimo quadro em +2, 71 offsets
    de no em +6 (palavra x4, 0 = ausente), eventos de 16 B em +0x94, pistas com
    quaternions "smallest-three" de 64 bits (flags 1 = so rotacao, 10 B/chave;
    flags 0 = rotacao + posicao, 24 B/chave).
  - SKN.hunt: PAK do modelo (252 entradas); o bloco 'pmdl' do indice 2 tem o esqueleto
    (lista de nos de 0x40 B: proximo, pop, ultimo, pai em pila, id, origem, reposo).
  - as listas UTF-16 do SKN (43..51) trazem as tecnicas nomeadas: !F*NNN<nome>, em que
    NNN e o ID do golpe (nao o indice do clipe no ANM). Ex.: 001 Bakuhatsu ha,
    003 Full Power, 020 Chou Bakumadan, 030 Full Power Energy Wave, 150 Super Kamehameha.
    O ANM.hunt deste pack tem os clipes comuns (352 com dados); nao ha clipe de
    Kamehameha (pose de carga com as duas maos na cintura) em nenhum deles, nem a
    tabela golpe -> clipe.

O retarget copia a orientacao mundial de cada no T3 para o osso da Lyra/Kael:

    Db = C . D . C^-1 . F_t3 . F_lyra^T

com C = 180 graus em X (T3: +X direita, -Y cima, -Z frente -> modelo: +X direita,
+Y cima, +Z frente) e F = [u, s, u x s] o referencial canonico (u = direcao do osso
em repouso; dica = frente, cima nos pes). So rotacoes sao copiadas: translacao
(altura do corpo/crouch do no 2, passo do no 0) o jogo continua calculando
(FightContact / v[18]), igual aos clipes XV2.

Nos T3 usados: 3 quadril, 16 coluna, 17 peito, 46 pescoco, 47 cabeca (dica 50),
19/20/21 braco/antebraco/mao E, 33/34/35 D, 9/10/11 coxa/canela/pe E, 13/14/15 D.

Uso:
  python -I Tools/anim/t3_clips.py <ANM.hunt> <SKN.hunt> info
  python -I Tools/anim/t3_clips.py <ANM.hunt> <SKN.hunt> clip 379 150
"""
import bisect
import math
import os
import struct
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xv2_clips as xc  # noqa: E402

FPS = 60.0
HEADER = 0x94
NODES = 71
EMPTY = (0.0, 0.0, 0.0, 1.0)


# ---------------------------------------------------------------------------
# PAK + BPE (Gage) do Tenkaichi 3
# ---------------------------------------------------------------------------

def pak(d):
    """[(deslocamento, tamanho)] de um PAK: u32 n + (n+1) u32 offsets (o ultimo = tamanho)."""
    if len(d) < 8:
        raise ValueError("PAK truncado")
    n = struct.unpack_from("<I", d, 0)[0]
    if n == 0 or n > 4096 or 4 + 4 * (n + 1) > len(d):
        raise ValueError("PAK invalido")
    offs = struct.unpack_from("<%dI" % (n + 1), d, 4)
    if any(a > b for a, b in zip(offs, offs[1:])):
        raise ValueError("PAK com offsets fora de ordem")
    return [(offs[k], offs[k + 1] - offs[k]) for k in range(n)]


def _bpe_blocos(src, pos, end, limite=None):
    out = bytearray()
    while pos < end and (limite is None or len(out) < limite):
        left = list(range(256))
        right = [0] * 256
        c = 0
        while True:
            count = src[pos]
            pos += 1
            if count > 127:
                c += count - 127
                count = 0
            if c == 256:
                break
            for _ in range(count + 1):
                left[c] = src[pos]
                pos += 1
                if left[c] != c:
                    right[c] = src[pos]
                    pos += 1
                c += 1
            if c == 256:
                break
        size = (src[pos] << 8) | src[pos + 1]
        pos += 2
        pila, i = [], 0
        while i < size or pila:
            if pila:
                b = pila.pop()
            else:
                b = src[pos]
                pos += 1
                i += 1
            if b == left[b]:
                out.append(b)
            else:
                pila.append(right[b])
                pila.append(left[b])
    return bytes(out)


def bpe(d):
    """Descomprime um bloco BPE: u32 tamanho_final + u32 tamanho_comprimido + dados."""
    dec, comp = struct.unpack_from("<II", d, 0)
    if not 0 < comp <= len(d) - 8:
        raise ValueError("BPE: tamanho comprimido invalido")
    out = _bpe_blocos(d, 8, 8 + comp, dec)
    if len(out) != dec:
        raise ValueError("BPE: saem %d bytes, a cabecalho diz %d" % (len(out), dec))
    return out


def block(blk):
    """Bloco do PAK: BPE quando o cabecalho BPE e plausivel, senao cru (magics 'pmdl' etc.)."""
    if len(blk) >= 8 and not blk[:4].isalpha():
        dec, comp = struct.unpack_from("<II", blk, 0)
        if 0 < comp <= len(blk) - 8 and len(blk) - 8 - comp < 0x800 and dec < 64 << 20:
            try:
                return bpe(blk)
            except (ValueError, IndexError):
                pass
    return blk


# ---------------------------------------------------------------------------
# Clip T3
# ---------------------------------------------------------------------------

def unpack_quat(packed):
    """Quat (x, y, z, w): indice omitido em bits 60..63, tres campos de 20 bits."""
    largest = packed >> 60
    if largest > 3:
        raise ValueError("cuaternion: indice omitido invalido")
    v = [(((packed >> (20 * i)) & 0xFFFFF) / 1048575.0 - 0.5) * math.sqrt(2) for i in range(3)]
    rem = 1.0 - sum(x * x for x in v)
    if rem < -4e-6:
        raise ValueError("cuaternion: norma impossivel")
    v.insert(largest, math.sqrt(max(0.0, rem)))
    return tuple(v)


def read_clip(d):
    """Clip T3 descomprimido -> {last, tracks {no: (flags, [(quadro, quat)])}, events}."""
    if len(d) < HEADER or d[0] != 0x61:
        raise ValueError("clip T3: marcador distinto de 0x61")
    _marker, nevents, last, _unknown = struct.unpack_from("<BBHH", d, 0)
    body = HEADER + nevents * 16
    if len(d) < body:
        raise ValueError("clip T3 truncado")
    tracks, spans = {}, []
    for node, word in enumerate(struct.unpack_from("<%dH" % NODES, d, 6)):
        if not word:
            continue
        at = word * 4
        if at < body or at + 4 > len(d):
            raise ValueError("pista %d fora do corpo" % node)
        flags, count = struct.unpack_from("<HH", d, at)
        if flags not in (0, 1) or count == 0:
            raise ValueError("pista %d: tipo/conteo nao suportado (%d, %d)" % (node, flags, count))
        size = 4 + count * (10 if flags else 24)
        if at + size > len(d):
            raise ValueError("chaves %d fora do clip" % node)
        keys = []
        for k in range(count):
            if flags:
                packed = struct.unpack_from("<Q", d, at + 4 + k * 8)[0]
                frame = struct.unpack_from("<H", d, at + 4 + count * 8 + k * 2)[0]
            else:
                x, y, z, frame, packed = struct.unpack_from("<3fIQ", d, at + 4 + k * 24)
            if frame > last or (keys and frame < keys[-1][0]):
                raise ValueError("pista %d: tempos fora de ordem" % node)
            keys.append((frame, unpack_quat(packed)))
        tracks[node] = (flags, keys)
        spans.append((at, at + size))
    order = sorted(set(spans))
    for a, b in zip(order, order[1:]):
        if a[1] > b[0]:
            raise ValueError("pistas sobrepostas")
    events = []
    for k in range(nevents):
        attr, frame, shape, arg = struct.unpack_from("<QHHI", d, HEADER + k * 16)
        if frame > last:
            raise ValueError("evento fora da duracao")
        events.append((attr, frame, shape, arg))
    return {"last": last, "tracks": tracks, "events": events}


def sample_track(track, frame):
    """T3: fora do trecho das chaves = identidade; uma chave = constante."""
    _flags, keys = track
    if len(keys) == 1:
        return keys[0][1]
    if frame < keys[0][0] or frame > keys[-1][0]:
        return EMPTY
    i = bisect.bisect_left([k[0] for k in keys], frame)
    if keys[i][0] == frame:
        return keys[i][1]
    a, b = keys[i - 1], keys[i]
    t = (frame - a[0]) / (b[0] - a[0])
    return xc.qslerp(a[1], b[1], t)


# ---------------------------------------------------------------------------
# Esqueleto (pmdl)
# ---------------------------------------------------------------------------

def read_skeleton(d):
    """Lista de nos do pmdl: id, pai, origem e reposo (espaco T3 nativo)."""
    if len(d) < 0x70 or d[:4] != b"pmdl":
        raise ValueError("esperava pmdl")
    at = struct.unpack_from("<I", d, 0x6C)[0]
    seen, ids, stack, nodes = set(), set(), [], []
    while True:
        if at < 0x70 or at + 0x40 > len(d) or at in seen:
            raise ValueError("lista de nos pmdl invalida")
        seen.add(at)
        nxt, pop, last, _enabled, node = struct.unpack_from("<I4H", d, at)
        if node in ids or pop > len(stack) + 1:
            raise ValueError("id repetido ou pila de pais invalida")
        ids.add(node)
        origin = struct.unpack_from("<3f", d, at + 0x10)
        rest = struct.unpack_from("<3f", d, at + 0x30)
        nodes.append({"id": node, "parent": stack[-1] if stack else None,
                      "origin": origin, "rest": rest})
        stack.append(node)
        if pop:
            del stack[-pop:]
        if last:
            return nodes
        if nxt < 0x40:
            raise ValueError("salto pmdl invalido")
        at += nxt


# ---------------------------------------------------------------------------
# Fonte T3 (.hunt) + retarget para a Lyra/Kael
# ---------------------------------------------------------------------------

def cm(v):
    """Vetor T3 nativo -> espaco do modelo (180 graus em X)."""
    return (v[0], -v[1], -v[2])


class Source:
    """ANM.hunt (440 clipes) + esqueleto do SKN.hunt (bloco pmdl)."""

    def __init__(self, anm_path, skn_path):
        self.anm = open(anm_path, "rb").read()
        self.entries = pak(self.anm)
        if len(self.entries) != 440:
            raise ValueError("esperava PAK de 440 animacoes em " + anm_path)
        skn = open(skn_path, "rb").read()
        pmdl = None
        for at, size in pak(skn):
            blk = block(skn[at:at + size])
            if blk[:4] == b"pmdl":
                pmdl = blk
                break
        if pmdl is None:
            raise ValueError("SKN.hunt sem bloco pmdl")
        self.skeleton = read_skeleton(pmdl)
        self.nodes = {n["id"]: n for n in self.skeleton}
        self._clips = {}

    def clip(self, index):
        if index not in self._clips:
            at, size = self.entries[index]
            raw = block(self.anm[at:at + size])
            self._clips[index] = read_clip(raw) if raw else None
        return self._clips[index]

    def rest_m(self, node_id):
        return cm(self.nodes[node_id]["origin"])

    def world_quats(self, clip, frame):
        """Orientacoes mundiais (quats, espaco T3 nativo) de todos os nos no quadro."""
        out = {}
        for node in self.skeleton:
            track = clip["tracks"].get(node["id"])
            local = sample_track(track, frame) if track else EMPTY
            parent = out.get(node["parent"])
            out[node["id"]] = xc.qmul(parent, local) if parent else local
        return out


def ct(q):
    """Quat T3 nativo -> espaco do modelo (180 graus em X)."""
    return (q[0], -q[1], -q[2], q[3])


FWD = xc.FWD
UP = xc.UP
FOOT_DIR = (0.0, 0.0, 1.0)

# (osso Lyra/Kael, no T3, filho T3 que define a direcao do osso, dica)
T3_BIND = [
    ("Hips", 3, 16, FWD),
    ("Spine", 16, 17, FWD),
    ("Chest", 17, 46, FWD),
    ("Head", 47, 50, FWD),
    ("LeftArm", 19, 20, FWD),
    ("LeftForeArm", 20, 21, FWD),
    ("RightArm", 33, 34, FWD),
    ("RightForeArm", 34, 35, FWD),
    ("LeftUpLeg", 9, 10, FWD),
    ("LeftLeg", 10, 11, FWD),
    ("LeftFoot", 11, None, UP),
    ("RightUpLeg", 13, 14, FWD),
    ("RightLeg", 14, 15, FWD),
    ("RightFoot", 15, None, UP),
]

BONE_ORDER = [b[0] for b in T3_BIND]


class Retarget:
    """Converte poses T3 para os deltas dos 14 ossos do banco (espaco do modelo)."""

    def __init__(self, src, lyra_dirs=None):
        self.src = src
        dirs = dict(xc.LYRA_DIRS)
        dirs.update(lyra_dirs or {})
        self.bind = []
        for bone, node, child, hint in T3_BIND:
            u = FOOT_DIR if child is None else xc.vnorm(xc.vsub(src.rest_m(child), src.rest_m(node)))
            Fx = xc.frame(u, hint)
            Fl = xc.frame(dirs[bone], hint)
            self.bind.append((bone, node, xc.mat_mul(Fx, xc.mat_t(Fl))))

    def pose(self, clip, frame):
        wq = self.src.world_quats(clip, frame)
        out = {}
        for bone, node, Q in self.bind:
            out[bone] = xc.qfrommat(xc.mat_mul(xc.mat_from_q(ct(wq[node])), Q))
        return out


def clip_src_frame(clip, u):
    """Tempo normalizado do jogo (0..1) -> quadro (fracionario) T3 pelas ancoras map."""
    anc = clip["map"]
    if u <= anc[0][0]:
        return anc[0][1]
    if u >= anc[-1][0]:
        return anc[-1][1]
    for (u0, f0), (u1, f1) in zip(anc, anc[1:]):
        if u <= u1:
            t = (u - u0) / (u1 - u0) if u1 > u0 else 0.0
            return f0 + (f1 - f0) * t
    return anc[-1][1]


def clip_frames(src, clip, dur, fps=100.0, lyra_dirs=None):
    """Amostra o clipe T3 nas taxas do banco (count = round(dur*fps)+1)."""
    rt = Retarget(src, lyra_dirs)
    c = src.clip(clip["src"])
    if c is None:
        raise ValueError("clipe T3 vazio: %d" % clip["src"])
    n = max(2, int(round(dur * fps)) + 1)
    return [rt.pose(c, clip_src_frame(clip, k / (n - 1))) for k in range(n)]


def clip_info(src, clip, dur):
    """Duracao de origem (s, 60 quadros/s) do trecho usado e fator de velocidade."""
    anc = clip["map"]
    a, b = anc[0][1], anc[-1][1]
    sdur = (b - a) / FPS
    return dict(a=a, b=b, src_dur=sdur, dur=dur, speed=sdur / dur if dur else 0.0)


def loop_seam(src, clip):
    """Diferenca (graus, max por osso e media) entre o primeiro e o ultimo quadro."""
    rt = Retarget(src)
    c = src.clip(clip["src"])
    a = rt.pose(c, clip["map"][0][1])
    b = rt.pose(c, clip["map"][-1][1])
    ang = [xc.qangle(a[k], b[k]) for k in BONE_ORDER]
    return max(ang), sum(ang) / len(ang)


# ---------------------------------------------------------------------------
# Clipes do jogo (nome do banco -> clipe T3 do ANM.hunt)
# ---------------------------------------------------------------------------
# - "map": [(u, quadro), ...] com u = tempo normalizado do jogo; o disparo do
#   special fica em u = Windup/Duracao = 0.7/2.35 = 0.298 (Moves.cs).
# - O pack "Gohan Kamehameha" e o Gohan do Tenkaichi 3 (ANM 440 clipes; nomes no
#   SKN: 001 Bakuhatsu ha, 003 Full Power, 020 Chou Bakumadan, 030 Full Power
#   Energy Wave, 150 Super Kamehameha). O clipe 150 e uma investida de 148 quadros
#   com golpes alternados (nao e o Kamehameha), e 151 e um soco em base aberta.
# - special: 379 e a pose de disparo (59 quadros parados, base afastada, duas maos
#   a frente na altura do peito); o AimHands do KaelMotion.cs alinha as maos ao eixo
#   do feixe a partir de 0.30 s, entao o corpo fica na pose de tiro do T3.

CLIPS = {
    "special": {"src": 379, "map": [(0.0, 0.0), (1.0, 59.0)]},
}


def main():
    import sys
    if len(sys.argv) < 4:
        raise SystemExit(__doc__)
    src = Source(sys.argv[1], sys.argv[2])
    action = sys.argv[3]
    if action == "info":
        print("esqueleto: %d nos; clipes do banco: %d" % (len(src.skeleton), len(src.entries)))
        empty = sum(1 for i in range(len(src.entries)) if src.clip(i) is None)
        print("vazios: %d, com dados: %d" % (empty, len(src.entries) - empty))
        for name, clip in CLIPS.items():
            c = src.clip(clip["src"])
            info = clip_info(src, clip, 1.0)
            print("%-8s <- T3 %3d  quadros %5.1f..%5.1f (%.2fs @60fps) eventos=%d" % (
                name, clip["src"], info["a"], info["b"], info["src_dur"], len(c["events"]) if c else 0))
    elif action == "clip":
        rt = Retarget(src)
        for arg in sys.argv[4:]:
            idx = int(arg)
            c = src.clip(idx)
            if c is None:
                print("T3 %d: vazio" % idx)
                continue
            print("T3 %d: ultimo quadro %d (%.2fs), %d pistas, %d eventos" % (
                idx, c["last"], c["last"] / FPS, len(c["tracks"]), len(c["events"])))
            for f in sorted(set([0, c["last"] // 2, c["last"]])):
                p = rt.pose(c, f)
                print("   f%3d  %s" % (f, " ".join("%s=%+.2f" % (k, xc.qangle(EMPTY, p[k])) for k in BONE_ORDER)))
    else:
        raise SystemExit("acao desconhecida: " + action)


if __name__ == "__main__":
    main()
