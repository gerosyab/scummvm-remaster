"""고해상도 한글 폰트(.rmf)를 굽는다.

형식(little endian):
  'RMF1', u8 w, u8 h, u8 scale, u8 pad, u8 flags, u8[3] reserved, u8 adv[96]
  이어서 글리프 2350 + 96개. 각 글리프는 (w*scale+2*pad) x (h*scale+2*pad) 크기의
  채움 알파와 외곽선 알파 두 장.
flags: 1 = 픽셀 폰트
"""
import re
import struct
import zlib
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = Path(__file__).resolve().parent
OUT = HERE.parent / 'fonts'
CHARS = [bytes([a, b]).decode('euc-kr') for a in range(0xB0, 0xC9) for b in range(0xA1, 0xFF)]
ASCII = [chr(c) for c in range(32, 128)]
ASCII[ord('^') - 32] = '…'
ASCII[95] = ' '
SCALE = 4
PAD = 8


def load_bdf(path):
    g = {}
    for blk in Path(path).read_text('utf-8', 'replace').split('STARTCHAR')[1:]:
        m = re.search(r'ENCODING (\d+)', blk)
        if not m:
            continue
        cp = int(m.group(1))
        if not (0xAC00 <= cp <= 0xD7A3 or cp < 128 or cp == 0x2026):
            continue
        adv = int(re.search(r'DWIDTH (-?\d+)', blk).group(1))
        w, h, xo, yo = map(int, re.search(r'BBX (-?\d+) (-?\d+) (-?\d+) (-?\d+)', blk).groups())
        rows = blk.split('BITMAP')[1].split('ENDCHAR')[0].split()
        px = []
        for r, row in enumerate(rows):
            v, n = int(row, 16), len(row) * 4
            px += [(xo + c, yo + h - 1 - r) for c in range(w) if v >> (n - 1 - c) & 1]
        g[cp] = (adv, px)
    return g


def write(name, w, h, flags, adv, fills, outline, soft):
    cw, ch = w * SCALE + 2 * PAD, h * SCALE + 2 * PAD
    data = bytearray()
    for f in fills:
        if outline:
            o = f.filter(ImageFilter.MaxFilter(outline * 2 + 1))
            if soft:
                o = o.filter(ImageFilter.GaussianBlur(1.2))
                o = o.point(lambda v: min(255, int(v * 1.35)))
        else:
            o = Image.new('L', (cw, ch))
        data += f.tobytes()
        data += o.tobytes()
    head = b'RMF1' + bytes([w, h, SCALE, PAD, flags, 0, 0, 0]) + bytes(adv)
    OUT.mkdir(exist_ok=True)
    (OUT / f'{name}.rmf').write_bytes(head + struct.pack('<I', len(data)) + zlib.compress(bytes(data), 6))
    print(name, w, h)


def pixel(name, src, outline=3):
    g = load_bdf(src)
    pts = [p for c in CHARS for p in g[ord(c)][1]]
    x0, x1 = min(p[0] for p in pts), max(p[0] for p in pts)
    y0, y1 = min(p[1] for p in pts), max(p[1] for p in pts)
    w, h = x1 - x0 + 1, y1 - y0 + 1
    cw, ch = w * SCALE + 2 * PAD, h * SCALE + 2 * PAD

    def cell(px, ox):
        im = Image.new('L', (cw, ch))
        d = ImageDraw.Draw(im)
        for x, y in px:
            X, Y = PAD + (x - ox) * SCALE, PAD + (y1 - y) * SCALE
            d.rectangle([X, Y, X + SCALE - 1, Y + SCALE - 1], fill=255)
        return im

    fills = [cell(g[ord(c)][1], x0) for c in CHARS]
    adv = []
    for c in ASCII:
        a, px = g.get(ord(c), (w // 2, []))
        adv.append(max(1, min(w + 1, a)))
        fills.append(cell(px, 0))
    write(name, w, h, 1, adv, fills, outline, False)


def serif(name, src, weight, w, h, outline=4):
    # 화면이 세로로 1.2배 늘어나므로 글리프를 미리 세로로 줄인다.
    cw, ch = w * SCALE + 2 * PAD, h * SCALE + 2 * PAD
    probe = ImageFont.truetype(str(src), 100)
    probe.set_variation_by_axes([weight])
    bb = probe.getbbox('한', anchor='ls')
    gw, gh = bb[2] - bb[0], bb[3] - bb[1]
    size = 100 * min(w * SCALE / gw, h * SCALE * 1.2 / gh)
    font = ImageFont.truetype(str(src), size)
    font.set_variation_by_axes([weight])
    bb = font.getbbox('한', anchor='ls')
    base = -bb[1]
    tall = int(round(ch * 1.2))

    def cell(c, center):
        im = Image.new('L', (cw, tall))
        d = ImageDraw.Draw(im)
        if center:
            b = font.getbbox(c, anchor='ls')
            x = PAD + (w * SCALE - (b[2] - b[0])) / 2 - b[0]
        else:
            x = PAD
        d.text((x, PAD * 1.2 + base), c, font=font, fill=255, anchor='ls')
        return im.resize((cw, ch), Image.LANCZOS)

    fills = [cell(c, True) for c in CHARS]
    adv = []
    for c in ASCII:
        a = font.getlength(c) / SCALE
        adv.append(max(2, min(w + 1, int(round(a + 0.6)))))
        fills.append(cell(c, False))
    write(name, w, h, 0, adv, fills, outline, True)


def original(name, src, ascii_src):
    """원본 한글 비트맵 폰트를 4배로 부드럽게 키운다."""
    import numpy as np
    d = Path(src).read_bytes()
    w, h = d[2], d[3]
    nb = (w + 7) // 8
    cw, ch = w * SCALE + 2 * PAD, h * SCALE + 2 * PAD

    def up(bits):
        a = np.pad(bits.astype(np.float32), 2)
        im = Image.fromarray((a * 255).astype(np.uint8)).resize((cw, ch), Image.BICUBIC)
        v = np.asarray(im, np.float32) / 255
        v = np.clip((v - 0.5) * 3.2 + 0.5, 0, 1)
        return Image.fromarray((v * 255).astype(np.uint8))

    fills = []
    for i in range(2350):
        g = np.frombuffer(d[4 + i * nb * h:4 + (i + 1) * nb * h], np.uint8).reshape(h, nb)
        fills.append(up(np.unpackbits(g, axis=1)[:, :w]))
    ag = load_bdf(ascii_src)
    adv = []
    top = max(y for c in 'Ag' for _, y in ag[ord(c)][1])
    for c in ASCII:
        a, px = ag.get(ord(c), (w // 2, []))
        bits = np.zeros((h, w), np.uint8)
        for x, y in px:
            yy = top - y
            if 0 <= x < w and 0 <= yy < h:
                bits[yy, x] = 1
        adv.append(max(1, min(w, a)))
        fills.append(up(bits))
    write(name, w, h, 0, adv, fills, 3, True)


if __name__ == '__main__':
    import sys
    K = HERE.parent / 'games' / 'atlantis-ko'
    if sys.argv[1:] == ['orig']:
        original('orig_sub', K / 'korean02.fnt', HERE / 'fonts' / 'galmuri' / 'Galmuri9.bdf')
        original('orig_ui', K / 'korean01.fnt', HERE / 'fonts' / 'galmuri' / 'Galmuri7.bdf')
        sys.exit()
    G = HERE / 'fonts' / 'galmuri'
    S = HERE / 'fonts' / 'serif'
    pixel('galmuri11b', G / 'Galmuri11-Bold.bdf')
    pixel('galmuri9', G / 'Galmuri9.bdf', 2)
    serif('noto_sub', S / 'NotoSerifKR-VF.ttf', 650, 12, 11)
    serif('noto_ui', S / 'NotoSerifKR-VF.ttf', 700, 9, 9, 3)
    serif('hahmlet_sub', S / 'Hahmlet-VF.ttf', 600, 12, 11)
    serif('hahmlet_ui', S / 'Hahmlet-VF.ttf', 650, 9, 9, 3)
