"""Convert 2D upscalers into fixed-size 320x200 -> 1280x800 ONNX models.

usage: make_models.py [id ...]
Sources live in .tools/ai. Output goes to remaster/models.
"""
import os, re, sys, warnings
import numpy as np
import torch
import torch.nn as nn
import torch.nn.functional as F
import onnx
from onnxconverter_common import float16
from safetensors.torch import load_file

warnings.filterwarnings('ignore')
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, '.tools', 'ai')
OUT = os.path.join(ROOT, 'models')
W, H = 320, 200


def nums(s):
    return np.array([float(v) for v in s.split(',')], np.float32)


def passes(path):
    text = open(path, encoding='utf-8').read()
    return [p for p in re.split(r'(?m)^//!DESC ', text)[1:]]


def save_name(p):
    m = re.search(r'//!SAVE (\w+)', p)
    return m.group(1) if m else None


class Conv(nn.Module):
    def __init__(self, w, b):
        super().__init__()
        self.w = nn.Parameter(torch.from_numpy(np.ascontiguousarray(w)), requires_grad=False)
        self.b = nn.Parameter(torch.from_numpy(np.ascontiguousarray(b)), requires_grad=False)
        self.pad = w.shape[-1] // 2

    def forward(self, x):
        if self.pad:
            x = F.pad(x, (self.pad,) * 4, mode='replicate')
        return F.conv2d(x, self.w, self.b)


def build_conv(terms, bias, ins, k):
    """terms: (input_name, dx, dy, mat16). ins: list of (name, channels)."""
    off, c = {}, 0
    for n, ch in ins:
        off[n] = (c, ch)
        c += ch
    w = np.zeros((4, c, k, k), np.float32)
    r = k // 2
    for n, dx, dy, m in terms:
        o, ch = off[n]
        # GLSL mat4 is column-major: m[col*4 + row]
        w[:, o:o + ch, dy + r, dx + r] += m.reshape(4, 4).T[:, :ch]
    return Conv(w, bias)


def up2(x):
    return F.interpolate(x, scale_factor=2.0, mode='bilinear', align_corners=False)


class Anime4K(nn.Module):
    def __init__(self, path):
        super().__init__()
        self.layers = nn.ModuleList()
        self.meta = []
        for p in passes(path):
            if 'Depth-to-Space' in p.split('\n')[0]:
                self.out = re.findall(r'float c\d = (\w+)_tex\(', p)
                continue
            defs = {}
            for m in re.finditer(r'#define (\w+)(?:\(x_off, y_off\))? (.*)', p):
                name, body = m.groups()
                src = re.search(r'(\w+?)_tex', body).group(1)
                act = 0 if 'max' not in body else (-1 if 'max(-' in body else 1)
                defs[name] = (src, act)
            terms = []
            for m in re.finditer(r'result \+= mat4\(([^)]*)\) \* (\w+)(?:\((-?[\d.]+), (-?[\d.]+)\))?;', p):
                mat, n, dx, dy = m.groups()
                terms.append((n, int(float(dx or 0)), int(float(dy or 0)), nums(mat)))
            assert len(terms) == p.count('result += mat4('), save_name(p)
            bias = nums(re.search(r'result \+= vec4\(([^)]*)\);', p).group(1))
            k = 3 if any(t[1] or t[2] for t in terms) else 1
            names = list(dict.fromkeys(t[0] for t in terms))
            ins = [(n, 3 if defs[n][0] == 'MAIN' else 4) for n in names]
            # MAIN alpha is constant 1; fold it into the bias.
            for n, _, _, m in terms:
                if defs[n][0] == 'MAIN':
                    bias = bias + m.reshape(4, 4)[3]
            self.layers.append(build_conv(terms, bias, ins, k))
            self.meta.append((save_name(p), [defs[n] for n in names]))

    def forward(self, x):
        t = {'MAIN': x}
        for conv, (dst, srcs) in zip(self.layers, self.meta):
            parts = []
            for s, a in srcs:
                v = t[s]
                parts.append(v if a == 0 else (F.relu(v) if a > 0 else F.relu(-v)))
            t[dst] = conv(torch.cat(parts, 1) if len(parts) > 1 else parts[0])
        outs = [F.pixel_shuffle(t[o], 2) for o in self.out]
        d = torch.cat(outs, 1) if len(outs) == 3 else outs[0]
        return torch.clamp(up2(x) + d, 0.0, 1.0)


class FSRCNN(nn.Module):
    def __init__(self, path):
        super().__init__()
        self.layers = nn.ModuleList()
        self.meta = []
        self.prelu = nn.ParameterList()
        for p in passes(path):
            dst = save_name(p)
            if not dst:
                continue
            bias = nums(re.search(r'vec4 res = vec4\(([^)]*)\);', p).group(1))
            terms = []
            for m in re.finditer(r'res \+= vec4\(([^)]*)\) \* float\(LUMA_texOff\(vec2\((-?\d+),(-?\d+)\)\)\);', p):
                v, dx, dy = m.groups()
                mat = np.zeros(16, np.float32)
                mat[:4] = nums(v)
                terms.append(('LUMA', int(dx), int(dy), mat))
            for m in re.finditer(r'res \+= mat4(?:x4)?\(([^)]*)\) \* (\w+)_texOff\((?:vec2\((-?\d+),(-?\d+)\)|0)\);', p):
                v, n, dx, dy = m.groups()
                terms.append((n, int(dx or 0), int(dy or 0), nums(v)))
            assert len(terms) == len(re.findall(r'res \+= (?:mat4|vec4)', p)), dst
            assert terms, dst
            names = list(dict.fromkeys(t[0] for t in terms))
            k = 2 * max(max(abs(t[1]), abs(t[2])) for t in terms) + 1
            self.layers.append(build_conv(terms, bias, [(n, 1 if n == 'LUMA' else 4) for n in names], k))
            res = re.search(r'res \+= (\w+)_texOff\(0\);', p)
            pr = re.search(r'res = max\(res, vec4\(0\.0\)\) \+ vec4\(([^)]*)\)', p)
            idx = -1
            if pr:
                idx = len(self.prelu)
                self.prelu.append(nn.Parameter(torch.from_numpy(nums(pr.group(1))).view(1, 4, 1, 1), requires_grad=False))
            self.meta.append((dst, names, res.group(1) if res else None, idx))

    def forward(self, y):
        t = {'LUMA': y}
        for conv, (dst, names, res, pi) in zip(self.layers, self.meta):
            v = conv(torch.cat([t[n] for n in names], 1) if len(names) > 1 else t[names[0]])
            if res:
                v = v + t[res]
            if pi >= 0:
                v = F.relu(v) - self.prelu[pi] * F.relu(-v)
            t[dst] = v
        s = t['SUBCONV1']
        # index = x*2 + y
        s = torch.cat([s[:, 0:1], s[:, 2:3], s[:, 1:2], s[:, 3:4]], 1)
        return torch.clamp(F.pixel_shuffle(s, 2), 0.0, 1.0)


class Twice(nn.Module):
    def __init__(self, net):
        super().__init__()
        self.net = net

    def forward(self, x):
        return self.net(self.net(x))


class LumaTwice(nn.Module):
    def __init__(self, net):
        super().__init__()
        self.net = net
        self.register_buffer('k', torch.tensor([0.2126, 0.7152, 0.0722]).view(1, 3, 1, 1))

    def forward(self, x):
        y = (x * self.k).sum(1, keepdim=True)
        y2 = self.net(self.net(y))
        base = up2(up2(x))
        yb = (base * self.k).sum(1, keepdim=True)
        return torch.clamp(base + (y2 - yb), 0.0, 1.0)


class RDB(nn.Module):
    def __init__(self, nf=64, gc=32):
        super().__init__()
        for i in range(5):
            setattr(self, f'conv{i + 1}', nn.Conv2d(nf + i * gc, gc if i < 4 else nf, 3, 1, 1))

    def forward(self, x):
        f = [x]
        for i in range(4):
            f.append(F.leaky_relu(getattr(self, f'conv{i + 1}')(torch.cat(f, 1) if i else x), 0.2))
        return self.conv5(torch.cat(f, 1)) * 0.2 + x


class RRDB(nn.Module):
    def __init__(self):
        super().__init__()
        self.rdb1, self.rdb2, self.rdb3 = RDB(), RDB(), RDB()

    def forward(self, x):
        return self.rdb3(self.rdb2(self.rdb1(x))) * 0.2 + x


class RRDBNet(nn.Module):
    def __init__(self, nb=23):
        super().__init__()
        self.conv_first = nn.Conv2d(3, 64, 3, 1, 1)
        self.body = nn.Sequential(*[RRDB() for _ in range(nb)])
        self.conv_body = nn.Conv2d(64, 64, 3, 1, 1)
        self.conv_up1 = nn.Conv2d(64, 64, 3, 1, 1)
        self.conv_up2 = nn.Conv2d(64, 64, 3, 1, 1)
        self.conv_hr = nn.Conv2d(64, 64, 3, 1, 1)
        self.conv_last = nn.Conv2d(64, 3, 3, 1, 1)

    def forward(self, x):
        f = self.conv_first(x)
        f = f + self.conv_body(self.body(f))
        f = F.leaky_relu(self.conv_up1(F.interpolate(f, scale_factor=2.0, mode='nearest')), 0.2)
        f = F.leaky_relu(self.conv_up2(F.interpolate(f, scale_factor=2.0, mode='nearest')), 0.2)
        return self.conv_last(F.leaky_relu(self.conv_hr(f), 0.2))


class Compact(nn.Module):
    def __init__(self, n=32):
        super().__init__()
        b = [nn.Conv2d(3, 64, 3, 1, 1), nn.PReLU(64)]
        for _ in range(n):
            b += [nn.Conv2d(64, 64, 3, 1, 1), nn.PReLU(64)]
        b.append(nn.Conv2d(64, 48, 3, 1, 1))
        self.body = nn.Sequential(*b)

    def forward(self, x):
        return F.pixel_shuffle(self.body(x), 4) + F.interpolate(x, scale_factor=4.0, mode='nearest')


def load(name):
    p = os.path.join(SRC, 'w', name)
    sd = load_file(p) if p.endswith('safetensors') else torch.load(p, map_location='cpu', weights_only=True)
    sd = sd.get('params_ema', sd.get('params', sd))
    if 'model.0.weight' not in sd:
        return sd
    out = {}
    fixed = {'model.0': 'conv_first', 'model.1.sub.23': 'conv_body', 'model.3': 'conv_up1',
             'model.6': 'conv_up2', 'model.8': 'conv_hr', 'model.10': 'conv_last'}
    for k, v in sd.items():
        base, suf = k.rsplit('.', 1)
        if base in fixed:
            nk = fixed[base]
        else:
            m = re.fullmatch(r'model\.1\.sub\.(\d+)\.RDB(\d)\.conv(\d)\.0', base)
            nk = f'body.{m[1]}.rdb{m[2]}.conv{m[3]}'
        out[f'{nk}.{suf}'] = v
    return out


def rrdb(name):
    m = RRDBNet()
    m.load_state_dict(load(name))
    return m


def compact(name):
    m = Compact()
    m.load_state_dict(load(name))
    return m


class Clamp(nn.Module):
    def __init__(self, net):
        super().__init__()
        self.net = net

    def forward(self, x):
        return torch.clamp(self.net(x), 0.0, 1.0)


MODELS = {
    'anime4k': lambda: Twice(Anime4K(os.path.join(SRC, 'anime4k', 'Anime4K_Upscale_CNN_x2_VL.glsl'))),
    'fsrcnn': lambda: LumaTwice(FSRCNN(os.path.join(SRC, 'FSRCNNX_x2_16-0-4-1.glsl'))),
    'realesrgan_lite': lambda: Clamp(compact('general.pth')),
    'realesrgan': lambda: Clamp(rrdb('realesrgan.pth')),
    'ultrasharp': lambda: Clamp(rrdb('ultrasharp.safetensors')),
    'pixelperfect': lambda: Clamp(rrdb('pixelperfect.pth')),
    'fatalpixels': lambda: Clamp(rrdb('fatal.pth')),
    'dedither': lambda: Clamp(rrdb('riven.pth')),
}


def export(mid):
    os.makedirs(OUT, exist_ok=True)
    m = MODELS[mid]().eval()
    x = torch.rand(1, 3, H, W)
    tmp = os.path.join(SRC, mid + '.f32.onnx')
    with torch.no_grad():
        torch.onnx.export(m, (x,), tmp, input_names=['input'], output_names=['output'],
                          opset_version=17, dynamo=False, do_constant_folding=True)
    model = onnx.load(tmp)
    half = float16.convert_float_to_float16(model, keep_io_types=True)
    dst = os.path.join(OUT, mid + '.onnx')
    onnx.save(half, dst)
    print(mid, os.path.getsize(dst) // 1024, 'KB', flush=True)


if __name__ == '__main__':
    for mid in sys.argv[1:] or MODELS:
        export(mid)
