import numpy as np, os
from PIL import Image
from scipy import ndimage as ndi

def cutout(path, tol=48, shadow=True):
    im = Image.open(path).convert('RGBA'); a = np.array(im).astype(np.int32)
    rgb = a[:, :, :3]
    dist = np.sqrt(((255 - rgb) ** 2).sum(2))
    sat = rgb.max(2) - rgb.min(2)
    white = dist < tol
    gray = (sat < 28) & (rgb.min(2) > 150) & (rgb.max(2) < 235) if shadow else np.zeros_like(white)
    mask = white | gray
    lab, n = ndi.label(mask)
    border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    bg = np.isin(lab, list(border))
    alpha = np.where(bg, 0, 255).astype(np.uint8)
    # suavizar borde 1px
    al = ndi.gaussian_filter(alpha.astype(np.float32), 0.8)
    alpha = np.where(bg, np.minimum(al, 0), np.maximum(al, 0)).clip(0, 255).astype(np.uint8)
    # quitar halo blanco en el borde: erosionar 1px el alfa
    er = ndi.binary_erosion(alpha > 128, iterations=1)
    alpha = np.where(er, 255, np.where(alpha > 128, 170, 0)).astype(np.uint8)
    out = np.dstack([a[:, :, :3].astype(np.uint8), alpha])
    return Image.fromarray(out, 'RGBA')

def crop(im, pad=4):
    bb = im.getchannel('A').point(lambda v: 255 if v > 20 else 0).getbbox()
    l, t, r, b = bb
    return im.crop((max(0, l - pad), max(0, t - pad), min(im.width, r + pad), min(im.height, b + pad)))

if __name__ == '__main__':
    os.makedirs('cut', exist_ok=True)
    for n in ['soldado', 'arquero', 'rey', 'escudero', 'sanadora']:
        im = crop(cutout(f'raw/{n}.png'))
        im.save(f'cut/{n}.png'); print(n, im.size)
