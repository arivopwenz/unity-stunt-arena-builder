# Warnai ulang tekstur NPC untuk tiap tema, dan buat Derau.png untuk shader Lautan.
# python npc_warna.py <folder NPC>   (butuh Karakter2_NPC_Base.jpg dan Karakter7_NPC_Base.jpg milikmu)
import sys, os, numpy as np, matplotlib.colors as mc
from PIL import Image
from tekstur import tn, voro
U = sys.argv[1]
A, B = (np.asarray(Image.open(os.path.join(U, f'{n}_NPC_Base.jpg')).convert('RGB')) / 255. for n in ('Karakter2', 'Karakter7'))

def ganti_hijau(a, hue, sat, val, cahaya=0.):
    """Hanya kulit hijau yang berganti warna; celana dan aksesori tetap."""
    h = mc.rgb_to_hsv(a); m = ((h[..., 0] > .16) & (h[..., 0] < .45) & (h[..., 1] > .18))[..., None]
    b = h.copy(); b[..., 0] = (hue + (h[..., 0] - .28) * .35) % 1; b[..., 1] = np.clip(h[..., 1] * sat, 0, 1); b[..., 2] = np.clip(h[..., 2] * val + cahaya, 0, 1)
    return np.where(m, mc.hsv_to_rgb(b), a)

def beri_warna(a, w, k):
    """Baju gelap diberi warna tanpa kehilangan lipatannya."""
    l = a.mean(-1, keepdims=True); return np.clip(a * (1 - k) + np.array(w) * (l * 2.2 + .06) * k, 0, 1)

TEMA = {'Neon': ((.86, 1.25, 1.25, .08), ((.1, .9, 1), .75)), 'Lava': ((.01, 1.3, 1.1, 0), ((1, .28, .05), .75)), 'Es': ((.56, .9, 1.35, .12), ((.75, .93, 1), .8)),
        'Permen': ((.91, .72, 1.45, .18), ((1, .55, .8), .8)), 'Galaksi': ((.125, 1.15, 1.35, .10), ((.62, .35, 1), .78))}
for t, (h, v) in TEMA.items():
    os.makedirs(f'keluar/Tekstur/{t}', exist_ok=True)
    for n, x in (('Karakter2', ganti_hijau(A, *h)), ('Karakter7', beri_warna(B, *v))):
        Image.fromarray((np.clip(x, 0, 1) * 255).astype(np.uint8)).save(f'keluar/Tekstur/{t}/NPC_{n}.jpg', quality=88)

# Derau: R halus, G punggung, B retakan
d1, d2 = voro(6, 3)[:2]
n = np.stack([np.clip(.5 + 1.1 * tn(4, 6), 0, 1), np.clip(tn(5, 6, 3, True), 0, 1), np.clip(1 - np.exp(-((d2 - d1 + .15 * tn(8, 4, 2)) / .12) ** 2), 0, 1)], -1)
os.makedirs('keluar/Tekstur/Umum', exist_ok=True)
Image.fromarray((n * 255).astype(np.uint8)).resize((512, 512), Image.LANCZOS).save('keluar/Tekstur/Umum/Derau.png')
