"""Procedural, tileable PBR set for the Starlight lantern: hammered starlight-brass."""
import numpy as np
from PIL import Image

N = 512
rng = np.random.default_rng(7)

def tileable_noise(size, cells, seed):
    r = np.random.default_rng(seed)
    g = r.random((cells, cells))
    xs = np.linspace(0, cells, size, endpoint=False)
    x0 = xs.astype(int) % cells
    x1 = (x0 + 1) % cells
    t = xs - np.floor(xs)
    t = t * t * (3 - 2 * t)
    a = g[x0][:, x0]; b = g[x0][:, x1]; c = g[x1][:, x0]; d = g[x1][:, x1]
    tx = t[None, :]; ty = t[:, None]
    return (a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty

# height: hammered dimples + fine scratches
h = np.zeros((N, N))
for cells, w, s in [(6, 0.5, 1), (14, 0.3, 2), (40, 0.12, 3), (96, 0.06, 4)]:
    h += w * tileable_noise(N, cells, s)
dimples = np.abs(tileable_noise(N, 18, 11) - 0.5) * 2
h += 0.35 * dimples
streak = tileable_noise(N, 120, 22)[:1, :]
h += 0.05 * np.tile(streak, (N, 1))
h = (h - h.min()) / (h.max() - h.min())

# albedo: warm champagne gold with subtle patina and starry glints
lo = np.array([0.78, 0.60, 0.30]); hi = np.array([1.00, 0.88, 0.55])
albedo = lo[None, None, :] + (hi - lo)[None, None, :] * h[:, :, None]
patina = tileable_noise(N, 5, 31)
albedo = albedo * (0.88 + 0.12 * patina[:, :, None])
albedo[..., 2] += 0.10 * (patina > 0.72)  # cool lilac tarnish patches
glint = rng.random((N, N)) > 0.9985
albedo[glint] = [1.0, 1.0, 0.95]
albedo = np.clip(albedo, 0, 1)

# normal map (OpenGL / Unity convention: +Y up), tile-safe gradient
strength = 3.2
dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
nx, ny, nz = -dx, dy, np.ones_like(h)
ln = np.sqrt(nx ** 2 + ny ** 2 + nz ** 2)
normal = np.stack([nx / ln, ny / ln, nz / ln], -1) * 0.5 + 0.5

# Unity packed: R = metallic, A = smoothness
metal = np.clip(0.85 + 0.1 * h - 0.15 * (patina > 0.72), 0, 1)
smooth = np.clip(0.72 - 0.35 * h * 0.5 - 0.25 * tileable_noise(N, 30, 41), 0.1, 0.95)
ms = np.zeros((N, N, 4))
ms[..., 0] = metal; ms[..., 1] = metal; ms[..., 2] = metal; ms[..., 3] = smooth

def save(arr, name, mode):
    Image.fromarray((arr * 255).astype(np.uint8), mode).save(f"tex/{name}.png")

save(albedo, "StarLantern_Albedo", "RGB")
save(normal, "StarLantern_Normal", "RGB")
save(ms, "StarLantern_MetallicSmoothness", "RGBA")
print("textures ok")
