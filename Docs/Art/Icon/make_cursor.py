"""Lumen mouse cursor (32x32 hardware cursor): a faceted arrowhead in the same light/dark split
as the game icon -- gold lit face on the left, violet shadow face on the right -- with a dark
outline so it reads on both the bright title art and dark popups.

usage: python make_cursor.py OUT.png
Hotspot: (1, 1) -- the arrow tip. Set it in Player Settings > Cursor Hotspot."""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1]
N = 32       # final size
K = 8        # supersampling factor
S = N * K


def hex_rgb(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], dtype=np.float32) / 255.0


def mask(pts):
    m = Image.new("L", (S, S), 0)
    ImageDraw.Draw(m).polygon([(x * K, y * K) for x, y in pts], fill=255)
    return m


# arrowhead, in final-pixel units (tip near the top-left corner)
TIP = (1.6, 1.6)
LWING = (2.6, 21.8)
NOTCH = (7.4, 15.6)
RWING = (15.6, 15.4)

left_face = mask([TIP, LWING, NOTCH])
right_face = mask([TIP, NOTCH, RWING])
body = Image.fromarray(np.maximum(np.asarray(left_face), np.asarray(right_face)))

# outline = body grown by ~1.4px
outline = body.filter(ImageFilter.MaxFilter(int(1.4 * K) * 2 + 1))

yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
u, v = xx / K, yy / K
# distance from tip, for a gradient that is brightest at the tip
d = np.hypot(u - TIP[0], v - TIP[1]) / 22.0
d3 = np.clip(d, 0, 1)[..., None]

gold = hex_rgb("#fff3c8") * (1 - d3) + hex_rgb("#d99a32") * d3
violet = hex_rgb("#c9a2ff") * (1 - d3) + hex_rgb("#5a2aa8") * d3

lf = np.asarray(left_face, np.float32)[..., None] / 255
rf = np.asarray(right_face, np.float32)[..., None] / 255
ol = np.asarray(outline, np.float32) / 255
bd = np.asarray(body, np.float32) / 255

# soft drop shadow
shadow = Image.fromarray((ol * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.0 * K))
shadow = np.roll(np.roll(np.asarray(shadow, np.float32) / 255, int(1.0 * K), 0), int(0.7 * K), 1)

rgb = np.zeros((S, S, 3), np.float32)
a = shadow * 0.45
# dark outline over the shadow
OUTC = hex_rgb("#140d1c")
rgb = rgb * (1 - ol[..., None]) + OUTC * ol[..., None]
a = a * (1 - ol) + ol
# faces
rgb = rgb * (1 - lf) + gold * lf
rgb = rgb * (1 - rf) + violet * rf

# thin bright ridge from tip to notch (the facet seam), like the icon's star
seg = np.array(NOTCH) - np.array(TIP)
t = np.clip(((u - TIP[0]) * seg[0] + (v - TIP[1]) * seg[1]) / (seg @ seg), 0, 1)
px, py = TIP[0] + t * seg[0], TIP[1] + t * seg[1]
ridge = np.clip(1 - np.hypot(u - px, v - py) / 0.45, 0, 1) * bd * (1 - t * 0.6)
rgb = rgb + np.array([1.0, 0.97, 0.9]) * (ridge * 0.55)[..., None]

# tiny glint at the tip
glint = np.exp(-((u - 3.2) ** 2 + (v - 4.2) ** 2) / 1.2) * bd
rgb = rgb + (glint * 0.5)[..., None]

rgba = np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)])
# premultiply before the box downsample so the dark outline doesn't bleed into transparent pixels
pm = rgba.copy()
pm[..., :3] *= pm[..., 3:4]
small = pm.reshape(N, K, N, K, 4).mean(axis=(1, 3))
alpha = small[..., 3:4]
small[..., :3] = np.where(alpha > 1e-4, small[..., :3] / np.maximum(alpha, 1e-4), 0)
Image.fromarray((np.clip(small, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").save(OUT)
print("saved", OUT)
