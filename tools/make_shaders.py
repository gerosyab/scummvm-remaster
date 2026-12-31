"""리마스터용 업스케일 프리셋을 만든다."""
from pathlib import Path

D = Path(__file__).resolve().parents[1] / 'shaders' / 'remaster'
X = '../xbr/shaders/super-xbr/'
S = '../scalefx/shaders/'
SHARP = ('../interpolation/shaders/sharp-bilinear-simple.glsl', True, None)


def preset(name, passes, params=None):
    out = [f'shaders = {len(passes)}']
    for i, p in enumerate(passes):
        f, lin, sc = p[:3]
        out += [f'shader{i} = {f}', f'filter_linear{i} = {"true" if lin else "false"}', f'wrap_mode{i} = clamp_to_edge']
        if sc is None:
            out += [f'scale_type{i} = viewport', f'scale{i} = 1.0']
        else:
            out += [f'scale_type{i} = source', f'scale{i} = {sc}']
        if len(p) > 3:
            out.append(f'float_framebuffer{i} = true')
    if params:
        out.append('parameters = "' + ';'.join(params) + '"')
        out += [f'{k} = {v}' for k, v in params.items()]
    (D / f'{name}.glslp').write_text('\n'.join(out) + '\n', 'utf-8')


def xbr():
    return [(X + 'super-xbr-pass0.glsl', False, 1.0), (X + 'super-xbr-pass1.glsl', False, 2.0), (X + 'super-xbr-pass2.glsl', False, 1.0)]


def sfx(last):
    return [(S + 'scalefx-pass0.glsl', False, 1.0, 1), (S + 'scalefx-pass1.glsl', False, 1.0, 1),
            (S + 'scalefx-pass2.glsl', False, 1.0), (S + 'scalefx-pass3.glsl', False, 1.0), (S + last, False, 3.0)]


M = ('../scalenx/shaders/mmpx.glsl', False, 2.0)
preset('pixel', [M, M, SHARP])
preset('pixelplus', sfx('scalefx-pass4-hybrid.glsl') + [SHARP], {'SFX_SAA': 0.0})
preset('remaster', [('dedither.glsl', False, 1.0)] + xbr() + xbr() + [('grade.glsl', True, None)])
preset('remaster_soft', [('dedither.glsl', False, 1.0)] + sfx('scalefx-pass4.glsl') + [
    ('../anti-aliasing/shaders/reverse-aa-post3x/reverse-aa-post3x-pass0.glsl', False, 1.0),
    ('../anti-aliasing/shaders/reverse-aa-post3x/reverse-aa-post3x-pass1.glsl', False, 1.0),
    ('grade.glsl', True, None)], {'RM_SHARP': 0.35, 'RM_RELIEF': 0.2})
preset('crt', [('../crt/shaders/crt-easymode.glsl', False, None)])
