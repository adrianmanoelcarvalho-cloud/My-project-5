"""Extrai as texturas de energia do Kamehameha vfx.glb para PNG no Unity.

Uso:
  python -I Tools/anim/kamehameha_textures.py "<Kamehameha vfx.glb>" <pasta-saida>

Imagens embutidas no GLB (indice -> arquivo):
  9  -> KamehamehaLines.png  (375x200, linhas aleatorias; nucleo/orbes/carga)
  11 -> KamehamehaGlow.png   (658x855, silhueta de chamas; brilho do feixe)
  12 -> KamehamehaFlame.png  (658x855, chamas em escala de cinza; enroladas/coil)
  13 -> KamehamehaBolt.png   (raio azulado 4129x6000 -> 704x1024, cinza + alfa)
"""
import json
import os
import struct
import sys

from PIL import Image

PICKS = {9: ("KamehamehaLines.png", None), 11: ("KamehamehaGlow.png", None),
         12: ("KamehamehaFlame.png", None), 13: ("KamehamehaBolt.png", (704, 1024))}


def main():
    src, out_dir = sys.argv[1], sys.argv[2]
    data = open(src, "rb").read()
    json_len = struct.unpack_from("<I", data, 12)[0]
    doc = json.loads(data[20:20 + json_len])
    bin_at = 20 + json_len + 8
    os.makedirs(out_dir, exist_ok=True)
    for index, (name, size) in PICKS.items():
        view = doc["bufferViews"][doc["images"][index]["bufferView"]]
        at = bin_at + view.get("byteOffset", 0)
        raw = data[at:at + view["byteLength"]]
        tmp = os.path.join(out_dir, "_raw_%d.img" % index)
        open(tmp, "wb").write(raw)
        im = Image.open(tmp).convert("RGBA")
        os.remove(tmp)
        if size:
            im = im.resize(size, Image.LANCZOS)
        if index == 13:
            # raio azulado -> branco pela luminancia (o tom vem do _Color no Unity)
            r, g, b, a = im.split()
            lum = Image.merge("RGB", (r, g, b)).convert("L")
            im = Image.merge("RGBA", (lum, lum, lum, a))
        dst = os.path.join(out_dir, name)
        im.save(dst, optimize=True)
        print("TEX", dst, im.size, os.path.getsize(dst), "bytes")


if __name__ == "__main__":
    main()
