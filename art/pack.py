import numpy as np, os, colorsys
from PIL import Image
from scipy import ndimage as ndi
import proc

RES = '/home/claude/unity/IoMedieval/Assets/Resources/IoMedieval'
TEAMS = {'azul': None, 'rojo': (3/360, 1.0), 'morado': (272/360, 1.0), 'celeste': (188/360, 1.0), 'neutro': (36/360, 0.55)}

def recolor(im, target):
    if target is None: return im
    th, ts = target
    a = np.array(im).astype(np.float32) / 255
    r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    mx = a[..., :3].max(2); mn = a[..., :3].min(2); d = mx - mn
    h = np.zeros_like(mx)
    m = d > 1e-5
    rc = np.where(m, (mx - r) / np.where(m, d, 1), 0); gc = np.where(m, (mx - g) / np.where(m, d, 1), 0); bc = np.where(m, (mx - b) / np.where(m, d, 1), 0)
    h = np.where(mx == r, bc - gc, np.where(mx == g, 2 + rc - bc, 4 + gc - rc))
    h = (h / 6) % 1.0
    s = np.where(mx > 0, d / np.where(mx > 0, mx, 1), 0); v = mx
    blue = (h > 190/360) & (h < 255/360) & (s > 0.30) & (v > 0.15)
    # nuevo tono conservando algo de variación
    nh = (th + (h - 225/360) * 0.35) % 1.0
    ns = np.where(blue, np.clip(s * ts, 0, 1), s)
    nh = np.where(blue, nh, h)
    # hsv -> rgb
    i = np.floor(nh * 6).astype(int) % 6; f = nh * 6 - np.floor(nh * 6)
    p = v * (1 - ns); q = v * (1 - f * ns); t = v * (1 - (1 - f) * ns)
    R = np.choose(i, [v, q, p, p, t, v]); G = np.choose(i, [t, v, v, q, p, p]); B = np.choose(i, [p, p, t, v, v, q])
    out = np.stack([R, G, B, al], -1)
    return Image.fromarray((out * 255).clip(0, 255).astype(np.uint8), 'RGBA')

def small(im, h):
    w = max(1, round(im.width * h / im.height))
    return im.resize((w, h), Image.LANCZOS)

# --- armas: arreglar el hueco blanco del arco
bow = Image.open('weap/arco.png').convert('RGBA'); a = np.array(bow).astype(int)
near = (255 - a[..., :3]).__pow__(2).sum(2) < 60 ** 2
a[near, 3] = 0
Image.fromarray(a.astype(np.uint8), 'RGBA').save('weap/arco.png')

bodies = {'soldado': 256, 'arquero': 256, 'rey': 288, 'escudero': 288, 'sanadora': 256}
teamed_weap = {'escudo_redondo': 160, 'escudo_torre': 220, 'lanza': 300, 'flecha': 200}
plain_weap = {'espada_corta': 200, 'espada_grande': 256, 'arco': 256, 'baston': 280}
os.makedirs(RES + '/armas', exist_ok=True)
for tn, tgt in TEAMS.items():
    d = f'{RES}/{tn}'; os.makedirs(d, exist_ok=True)
    for n, h in bodies.items():
        recolor(small(Image.open(f'cut/{n}.png'), h), tgt).save(f'{d}/{n}.png')
    for n, h in teamed_weap.items():
        recolor(small(Image.open(f'weap/{n}.png'), h), tgt).save(f'{d}/{n}.png')
for n, h in plain_weap.items():
    small(Image.open(f'weap/{n}.png'), h).save(f'{RES}/armas/{n}.png')
print(sorted(os.listdir(RES)))
# medidas de las manos: tamaño recortado para referencias
for n in bodies: print(n, Image.open(f'cut/{n}.png').size)
