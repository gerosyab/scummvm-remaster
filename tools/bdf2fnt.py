"""BDF 비트맵 폰트를 ScummVM 한글 폰트(koreanNN.fnt)로 변환한다.

사용: python bdf2fnt.py fonts/galmuri/Galmuri9.bdf out/korean02.fnt [--pad 1] [--shadow 0]

형식: 헤더 4바이트 [2, shadow, width, height] + KS X 1001 한글 2350자 1bpp 비트맵.
shadow: 0=외곽선, 1=없음, 2=오른쪽 아래 그림자, 3=외곽선+왼쪽 아래 그림자
"""
import argparse
import re
from pathlib import Path

CHARS = [bytes([a, b]).decode('euc-kr') for a in range(0xB0, 0xC9) for b in range(0xA1, 0xFF)]


def load_bdf(path):
    glyphs = {}
    for blk in Path(path).read_text('utf-8', 'replace').split('STARTCHAR')[1:]:
        m = re.search(r'ENCODING (\d+)', blk)
        if not m:
            continue
        cp = int(m.group(1))
        if not 0xAC00 <= cp <= 0xD7A3:
            continue
        w, h, xo, yo = map(int, re.search(r'BBX (-?\d+) (-?\d+) (-?\d+) (-?\d+)', blk).groups())
        rows = blk.split('BITMAP')[1].split('ENDCHAR')[0].split()
        px = []
        for r, row in enumerate(rows):
            v, n = int(row, 16), len(row) * 4
            px += [(xo + c, yo + h - 1 - r) for c in range(w) if v >> (n - 1 - c) & 1]
        glyphs[cp] = px
    return glyphs


def convert(src, dst, pad=1, shadow=0):
    glyphs = load_bdf(src)
    missing = [c for c in CHARS if ord(c) not in glyphs]
    if missing:
        raise SystemExit(f'글리프 {len(missing)}개 없음: {"".join(missing[:20])}')
    pts = [p for c in CHARS for p in glyphs[ord(c)]]
    x0, x1 = min(p[0] for p in pts), max(p[0] for p in pts)
    y0, y1 = min(p[1] for p in pts), max(p[1] for p in pts)
    w, h = x1 - x0 + 1 + pad, y1 - y0 + 1
    nb = (w + 7) // 8
    data = bytearray([2, shadow, w, h])
    for c in CHARS:
        cell = bytearray(nb * h)
        for x, y in glyphs[ord(c)]:
            X, Y = x - x0, y1 - y
            cell[Y * nb + X // 8] |= 0x80 >> (X % 8)
        data += cell
    Path(dst).parent.mkdir(parents=True, exist_ok=True)
    Path(dst).write_bytes(data)
    return w, h


if __name__ == '__main__':
    ap = argparse.ArgumentParser()
    ap.add_argument('src')
    ap.add_argument('dst')
    ap.add_argument('--pad', type=int, default=1)
    ap.add_argument('--shadow', type=int, default=0, choices=range(4))
    a = ap.parse_args()
    print('%dx%d' % convert(a.src, a.dst, a.pad, a.shadow))
