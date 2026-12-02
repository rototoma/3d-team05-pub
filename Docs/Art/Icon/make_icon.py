"""Lumen game icon: a four-pointed star split into light (gold) and dark (violet) halves,
on a deep teal night-forest backdrop. Rendered supersampled, then downsampled.

usage: python make_icon.py OUT.png [full|text|small]
  full  - emblem only (default, 48-64px)
  text  - emblem raised + the title logo (Lumen_Logo.png) along the bottom (128px and up)
  small - bold star only, no ring/frame/sparkles (16-32px)"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1]
MODE = sys.argv[2] if len(sys.argv) > 2 else "full"
SIMPLE = MODE == "small"  # bolder variant for 16-32px
TEXT = MODE == "text"
LOGO = Path(__file__).resolve().parents[3] / "Assets/04.Images/UI/Title/Lumen_Logo.png"
S = 2048           # working resolution
FINAL = 1024


def lerp(a, b, t):
    return a + (b - a) * t


def hex_rgb(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], dtype=np.float32) / 255.0


yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
u = (xx + 0.5) / S
v = (yy + 0.5) / S
cx, cy = 0.5, 0.5
dx, dy = u - cx, v - cy
dist = np.sqrt(dx * dx + dy * dy)
ang = np.arctan2(dy, dx)  # 0 = right, +pi/2 = down

# ---------- rounded-square silhouette ----------
def rounded_rect_mask(inset, radius):
    m = Image.new("L", (S, S), 0)
    ImageDraw.Draw(m).rounded_rectangle(
        [inset * S, inset * S, (1 - inset) * S - 1, (1 - inset) * S - 1],
        radius=radius * S, fill=255)
    return np.asarray(m, dtype=np.float32) / 255.0

shape = rounded_rect_mask(0.0, 0.2)

# ---------- background ----------
c_center = hex_rgb("#1f5560")
c_mid = hex_rgb("#12303d")
c_edge = hex_rgb("#070d17")
t = np.clip(dist / 0.72, 0, 1)[..., None]
bg = np.where(t < 0.45, lerp(c_center, c_mid, t / 0.45), lerp(c_mid, c_edge, (t - 0.45) / 0.55))
# faint dusk-purple wash at the top, like the concept sky
bg += hex_rgb("#3a2a55") * (np.clip(1 - v / 0.45, 0, 1) ** 2 * 0.35)[..., None]
# vignette
bg *= (1 - 0.35 * np.clip((dist - 0.35) / 0.4, 0, 1) ** 1.5)[..., None]

img = bg.copy()

# ---------- emblem space: the star/ring/sparkles are drawn in their own coordinates,
# scaled and raised in the text layout to leave room for the logo ----------
SC, OX, OY = (0.74, 0.5, 0.39) if TEXT else (1.0, 0.5, 0.5)
uc, vc = u, v  # canvas coordinates
u = (uc - OX) / SC + 0.5
v = (vc - OY) / SC + 0.5
dx, dy = u - cx, v - cy
dist = np.sqrt(dx * dx + dy * dy)
ang = np.arctan2(dy, dx)


def add(layer_rgb, alpha):
    """Additive light."""
    global img
    img = img + layer_rgb * alpha[..., None]


def over(layer_rgb, alpha):
    global img
    a = alpha[..., None]
    img = img * (1 - a) + layer_rgb * a


def blur(mask, radius):
    im = Image.fromarray((np.clip(mask, 0, 1) * 255).astype(np.uint8))
    return np.asarray(im.filter(ImageFilter.GaussianBlur(radius * S)), dtype=np.float32) / 255.0


GOLD_L = hex_rgb("#fff1c2")
GOLD = hex_rgb("#f2b84b")
GOLD_D = hex_rgb("#a8661c")
VIO_L = hex_rgb("#e6ccff")
VIO = hex_rgb("#9a5cf0")
VIO_D = hex_rgb("#4a1d8f")
left = (u < cx).astype(np.float32)
# soft blend across the split for glows
side = np.clip((u - cx) / 0.08 + 0.5, 0, 1)  # 0 = gold side, 1 = violet side
side3 = side[..., None]

# ---------- halo behind the star ----------
halo = np.exp(-(dist / 0.22) ** 2)
add(lerp(GOLD, VIO, side3) * 0.55, halo * 0.9)

# ---------- ring (gold left / violet right), fading where the long tips cross ----------
R, W = 0.335, 0.011
ring = np.clip(1 - np.abs(dist - R) / W, 0, 1) ** 0.8
vert = np.abs(np.cos(ang))  # 0 at top/bottom, 1 at left/right
ring_fade = np.clip((vert - 0.18) / 0.3, 0, 1)
ring *= ring_fade * (0.0 if SIMPLE else 1.0)
ring_col = lerp(hex_rgb("#e9b45a"), hex_rgb("#a874f2"), side3)
add(ring_col * 0.6, blur(ring, 0.012) * 1.4)
over(ring_col, ring * 0.95)

# thin inner frame like the title UI's gold border
frame_outer = rounded_rect_mask(0.045, 0.165)
frame_inner = rounded_rect_mask(0.052, 0.158)
frame = np.clip(frame_outer - frame_inner, 0, 1) * (0.0 if SIMPLE else 1.0)
over(lerp(hex_rgb("#c99a4e"), hex_rgb("#7d5bb5"), side3), frame * 0.55)

# ---------- the four-pointed star ----------
TOP, BOT = ((0.5, 0.06), (0.5, 0.94)) if SIMPLE else ((0.5, 0.115), (0.5, 0.885))
LFT, RGT = ((0.13, 0.5), (0.87, 0.5)) if SIMPLE else ((0.235, 0.5), (0.765, 0.5))
w = 0.11 if SIMPLE else 0.062
NW, NE, SW, SE = (0.5 - w, 0.5 - w), (0.5 + w, 0.5 - w), (0.5 - w, 0.5 + w), (0.5 + w, 0.5 + w)
C = (0.5, 0.5)

# (tip, waist, base colour, tip colour)
facets = [
    (TOP, NW, GOLD_L, GOLD),      # top-left: lit face
    (LFT, NW, GOLD, GOLD_D * 1.2),
    (LFT, SW, GOLD_D * 1.1, GOLD_D * 0.7),
    (BOT, SW, GOLD, GOLD_D * 0.8),
    (TOP, NE, VIO_L, VIO),
    (RGT, NE, VIO, VIO_D),
    (RGT, SE, VIO_D * 1.15, VIO_D * 0.6),
    (BOT, SE, VIO * 0.85, VIO_D * 0.7),
]


def poly_mask(pts):
    m = Image.new("L", (S, S), 0)
    ImageDraw.Draw(m).polygon([(((x - 0.5) * SC + OX) * S, ((y - 0.5) * SC + OY) * S) for x, y in pts], fill=255)
    return np.asarray(m, dtype=np.float32) / 255.0


star = np.zeros((S, S), np.float32)
masks = []
for tip, waist, cb, ct in facets:
    m = poly_mask([C, tip, waist])
    masks.append(m)
    star = np.maximum(star, m)

# outer glow of the star silhouette
glow_col = lerp(GOLD, VIO, side3)
add(glow_col * 0.9, blur(star, 0.03) * 0.9)
add(glow_col * 0.6, blur(star, 0.008) * 0.8)

for (tip, waist, cb, ct), m in zip(facets, masks):
    tip_d = np.hypot(tip[0] - cx, tip[1] - cy)
    k = np.clip(dist / tip_d, 0, 1)[..., None]
    col = lerp(cb, ct, k ** 0.8)
    over(np.clip(col, 0, 1.2), m)

# bright edges along the centre seams (vertical + horizontal ridge lines)
ridge_v = np.clip(1 - np.abs(u - cx) / 0.0035, 0, 1) * (np.abs(dy) < 0.385)
ridge_h = np.clip(1 - np.abs(v - cy) / 0.003, 0, 1) * (np.abs(dx) < 0.265)
ridge = np.maximum(ridge_v, ridge_h) * star * np.clip(1 - dist / 0.4, 0, 1)
add(np.array([1.0, 0.97, 0.9]), ridge * 0.6)

# ---------- glowing core (the orb of light) ----------
core = np.exp(-(dist / 0.045) ** 2)
add(np.array([1.0, 0.95, 0.85]), core * 1.3)
add(np.array([1.0, 0.85, 0.55]), np.exp(-(dist / 0.09) ** 2) * 0.35)

# lens flare streaks
streak_h = np.exp(-(dy / 0.004) ** 2) * np.exp(-(np.abs(dx) / 0.16))
streak_v = np.exp(-(dx / 0.004) ** 2) * np.exp(-(np.abs(dy) / 0.2))
add(np.array([1.0, 0.95, 0.85]), (streak_h + streak_v) * 0.35 * np.clip(1 - dist / 0.42, 0, 1) ** 1.5)

# ---------- small sparkles (fireflies / light motes) ----------
def sparkle(px, py, size, col, strength):
    if SIMPLE:
        return
    ddx, ddy = u - px, v - py
    d = np.sqrt(ddx ** 2 + ddy ** 2)
    s = np.exp(-(d / (size * 0.35)) ** 2)
    s += np.exp(-(ddy / (size * 0.05)) ** 2) * np.exp(-np.abs(ddx) / (size * 0.4)) * 0.8
    s += np.exp(-(ddx / (size * 0.05)) ** 2) * np.exp(-np.abs(ddy) / (size * 0.4)) * 0.8
    add(col, s * strength)

sparkle(0.27, 0.25, 0.05, hex_rgb("#ffe3a0"), 0.9)
sparkle(0.76, 0.75, 0.045, hex_rgb("#d7b8ff"), 0.8)
sparkle(0.2, 0.71, 0.022, hex_rgb("#7fe7e0"), 0.6)
sparkle(0.8, 0.27, 0.02, hex_rgb("#7fe7e0"), 0.5)

# ---------- darker band behind the title so the letters stay readable ----------
if TEXT:
    band = np.exp(-(((vc - 0.815) / 0.11) ** 2) - ((uc - 0.5) / 0.5) ** 4)
    over(hex_rgb("#050a12"), band * 0.55)

# ---------- finish ----------
# soft tone-map so additive highlights roll off instead of clipping hard
img = 1 - np.exp(-np.clip(img, 0, None) * 1.15)
img = img / (1 - np.exp(-1.15))  # keep mid-tones near original
img = np.clip(img, 0, 1)

# ---------- title logo ----------
if TEXT:
    logo = Image.open(LOGO).convert("RGBA")
    lw = int(0.76 * S)
    lh = round(lw * logo.height / logo.width)
    logo = logo.resize((lw, lh), Image.LANCZOS)
    la = np.asarray(logo, dtype=np.float32) / 255.0
    x0, y0 = (S - lw) // 2, int(0.815 * S - lh / 2)
    a_full = np.zeros((S, S), np.float32)
    a_full[y0:y0 + lh, x0:x0 + lw] = la[..., 3]
    rgb_full = np.zeros((S, S, 3), np.float32)
    rgb_full[y0:y0 + lh, x0:x0 + lw] = la[..., :3]
    # drop shadow, then a faint warm light around the letters
    shadow = np.roll(blur(a_full, 0.008), int(0.008 * S), axis=0)
    over(np.zeros(3, np.float32), shadow * 0.75)
    img = np.clip(img + hex_rgb("#f2c46b") * (blur(a_full, 0.02) * 0.22)[..., None], 0, 1)
    over(rgb_full, a_full)

rgba = np.dstack([img, shape])
out = Image.fromarray((rgba * 255 + 0.5).astype(np.uint8), "RGBA")
out = out.resize((FINAL, FINAL), Image.LANCZOS)
out.save(OUT)
print("saved", OUT, out.size)
