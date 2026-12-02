"""Warehouse Hunt – procedural, tileable PBR textures (numpy, runs inside Blender).

Every material gets:
  <Name>_A.png : RGB albedo (sRGB) + A = smoothness (URP Lit 'Albedo Alpha' smoothness source)
  <Name>_N.png : tangent space normal map (optional)
Cutout textures (wire mesh, chain link, paint lines, stains) store opacity in A instead.
"""
import os
import numpy as np
import bpy

from wh_lib import TEX_DIR

RNG = np.random.default_rng(1337)


# --------------------------------------------------------------------------------------
# noise helpers (all tileable)
# --------------------------------------------------------------------------------------
def vnoise(n, g, rng=RNG):
    grid = rng.random((g, g)).astype(np.float32)
    t = np.arange(n, dtype=np.float32) * g / n
    i0 = np.floor(t).astype(int) % g
    i1 = (i0 + 1) % g
    f = t - np.floor(t)
    f = f * f * (3 - 2 * f)
    a = grid[i0][:, i0]
    b = grid[i0][:, i1]
    c = grid[i1][:, i0]
    d = grid[i1][:, i1]
    fx = f[None, :]
    fy = f[:, None]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fbm(n, base=4, octaves=5, gain=0.5, rng=RNG):
    out = np.zeros((n, n), np.float32)
    amp, tot = 1.0, 0.0
    g = base
    for _ in range(octaves):
        if g > n:
            break
        out += vnoise(n, g, rng) * amp
        tot += amp
        amp *= gain
        g *= 2
    return out / tot


def ridged(n, base=6, octaves=4, rng=RNG):
    v = fbm(n, base, octaves, rng=rng)
    return 1.0 - np.abs(v * 2 - 1)


def stretch_noise(n, gx, gy, rng=RNG):
    """anisotropic noise: gx cells horizontally, gy vertically (tileable)"""
    grid = rng.random((gy, gx)).astype(np.float32)
    tx = np.arange(n, dtype=np.float32) * gx / n
    ty = np.arange(n, dtype=np.float32) * gy / n
    x0 = np.floor(tx).astype(int) % gx
    y0 = np.floor(ty).astype(int) % gy
    fx = tx - np.floor(tx); fx = fx * fx * (3 - 2 * fx)
    fy = ty - np.floor(ty); fy = fy * fy * (3 - 2 * fy)
    x1 = (x0 + 1) % gx
    y1 = (y0 + 1) % gy
    a = grid[y0][:, x0]; b = grid[y0][:, x1]; c = grid[y1][:, x0]; d = grid[y1][:, x1]
    return (a * (1 - fx[None]) + b * fx[None]) * (1 - fy[:, None]) + (c * (1 - fx[None]) + d * fx[None]) * fy[:, None]


def blur(a, r=1):
    out = a.copy()
    for _ in range(r):
        out = (out + np.roll(out, 1, 0) + np.roll(out, -1, 0) + np.roll(out, 1, 1) + np.roll(out, -1, 1)) / 5
    return out


def normal_from_height(h, strength=2.0):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    nz = np.ones_like(h)
    l = np.sqrt(dx * dx + dy * dy + nz * nz)
    return np.stack([(-dx / l) * 0.5 + 0.5, (-dy / l) * 0.5 + 0.5, (nz / l) * 0.5 + 0.5], -1)


def lerp(a, b, t):
    t = np.clip(t, 0, 1)[..., None] if np.ndim(t) == 2 else t
    return np.asarray(a, np.float32) * (1 - t) + np.asarray(b, np.float32) * t


def col(n, rgb):
    return np.ones((n, n, 3), np.float32) * np.asarray(rgb, np.float32)


def save(name, rgb, alpha=None):
    n = rgb.shape[0]
    if alpha is None:
        alpha = 1.0
    alpha = np.broadcast_to(np.asarray(alpha, np.float32), (n, n))
    img = np.concatenate([np.clip(rgb, 0, 1), np.clip(alpha, 0, 1)[..., None]], -1).astype(np.float32)
    os.makedirs(TEX_DIR, exist_ok=True)
    path = os.path.join(TEX_DIR, name + ".png")
    bimg = bpy.data.images.new(name, n, n, alpha=True, float_buffer=False)
    bimg.pixels.foreach_set(img.ravel())
    bimg.filepath_raw = path
    bimg.file_format = 'PNG'
    bimg.save()
    bpy.data.images.remove(bimg)
    print("  texture", name)


def save_pbr(name, rgb, smooth, height=None, nstrength=2.0):
    save(name + "_A", rgb, smooth)
    if height is not None:
        save(name + "_N", normal_from_height(height, nstrength))


def grime(n, amount=0.5, base=3):
    return np.clip((fbm(n, base, 6) - (1 - amount)) * 3, 0, 1)


def scratches(n, count=220, rng=RNG):
    m = np.zeros((n, n), np.float32)
    for _ in range(count):
        x, y = rng.integers(0, n, 2)
        ang = rng.random() * np.pi
        L = rng.integers(n // 40, n // 8)
        t = np.arange(L)
        xs = (x + np.cos(ang) * t).astype(int) % n
        ys = (y + np.sin(ang) * t).astype(int) % n
        m[ys, xs] = np.maximum(m[ys, xs], rng.random() * 0.8 + 0.2)
    return m


# --------------------------------------------------------------------------------------
# texture recipes
# --------------------------------------------------------------------------------------
def tex_concrete_floor(n=1024):
    base = fbm(n, 4, 7)
    fine = fbm(n, 64, 3)
    stains = grime(n, 0.42, 3)
    oil = np.clip((fbm(n, 6, 5) - 0.62) * 5, 0, 1)
    cracks = np.clip((ridged(n, 5, 5) - 0.972) * 22, 0, 1) * 0.55
    tyre = np.clip((stretch_noise(n, 2, 48) - 0.7) * 3, 0, 1) * 0.35
    # saw-cut joints at the tile border (texture spans 6 m -> joint every 6 m)
    joint = np.zeros((n, n), np.float32)
    w = max(2, n // 400)
    joint[:w, :] = 1; joint[:, :w] = 1
    g = 0.52 + base * 0.16 + fine * 0.08
    rgb = col(n, (1, 1, 1)) * g[..., None] * np.array([0.98, 0.97, 0.95])
    rgb = lerp(rgb, rgb * 0.7, stains * 0.6)
    rgb = lerp(rgb, col(n, (0.13, 0.12, 0.11)), oil * 0.75)
    rgb = lerp(rgb, rgb * 0.55, tyre)
    rgb = lerp(rgb, col(n, (0.18, 0.18, 0.18)), np.maximum(cracks * 0.8, joint))
    smooth = 0.28 + oil * 0.45 - stains * 0.1 + fine * 0.08
    h = base * 0.3 + fine * 0.6 - cracks * 1.5 - joint * 2
    save_pbr("T_ConcreteFloor", rgb, smooth, h, 3.0)


def tex_concrete(n=1024):
    base = fbm(n, 4, 7)
    pores = np.clip((fbm(n, 128, 2) - 0.72) * 6, 0, 1)
    streak = stretch_noise(n, 24, 2)
    g = 0.55 + base * 0.15 - pores * 0.15 - (streak - 0.5) * 0.08
    rgb = col(n, (0.98, 0.97, 0.94)) * g[..., None]
    rgb = lerp(rgb, rgb * 0.75, grime(n, 0.35, 4))
    save_pbr("T_Concrete", rgb, 0.18 + base * 0.08, base * 0.4 - pores, 2.0)


def tex_painted_metal(n=1024):
    """Neutral (near white) painted metal – tinted per material in Unity."""
    base = fbm(n, 4, 6)
    chips = np.clip((fbm(n, 16, 5) - 0.68) * 8, 0, 1)
    rust = np.clip((fbm(n, 8, 6) - 0.7) * 5, 0, 1) * chips
    sc = blur(scratches(n, 400), 1)
    dust = grime(n, 0.45, 3)
    rgb = col(n, (0.92, 0.92, 0.9)) * (0.88 + base * 0.12)[..., None]
    rgb = lerp(rgb, col(n, (0.35, 0.35, 0.36)), chips * 0.85)
    rgb = lerp(rgb, col(n, (0.4, 0.2, 0.08)), rust)
    rgb = lerp(rgb, col(n, (0.75, 0.75, 0.74)), sc * 0.6)
    rgb = lerp(rgb, rgb * 0.7, dust * 0.5)
    smooth = 0.55 - chips * 0.25 - dust * 0.25 - rust * 0.2
    save_pbr("T_PaintedMetal", rgb, smooth, base * 0.2 - chips * 0.6 - sc * 0.3, 2.0)


def tex_steel(n=1024):
    base = fbm(n, 6, 6)
    brushed = stretch_noise(n, 256, 4)
    dust = grime(n, 0.5, 3)
    spots = np.clip((fbm(n, 12, 5) - 0.66) * 6, 0, 1)
    g = 0.45 + base * 0.15 + brushed * 0.08
    rgb = col(n, (0.95, 0.96, 1.0)) * g[..., None]
    rgb = lerp(rgb, col(n, (0.35, 0.22, 0.12)), spots * 0.6)
    rgb = lerp(rgb, rgb * 0.6, dust * 0.5)
    save_pbr("T_Steel", rgb, 0.55 - dust * 0.3 - spots * 0.3 + brushed * 0.05, base * 0.2 + brushed * 0.1, 1.5)


def tex_rust(n=1024):
    a = fbm(n, 6, 7)
    b = fbm(n, 24, 4)
    flakes = np.clip((b - 0.55) * 4, 0, 1)
    rgb = lerp(col(n, (0.38, 0.18, 0.07)), col(n, (0.55, 0.3, 0.12)), a)
    rgb = lerp(rgb, col(n, (0.18, 0.1, 0.06)), flakes * 0.6)
    rgb = lerp(rgb, col(n, (0.3, 0.3, 0.3)), np.clip((a - 0.75) * 4, 0, 1) * 0.5)
    save_pbr("T_Rust", rgb, 0.12 + flakes * 0.05, a * 0.5 + b * 0.8, 4.0)


def _trapezoid_profile(n, ribs):
    """Height (0..1) of a trapezoid sheet profile across X, `ribs` repeats over the texture width."""
    t = (np.arange(n, dtype=np.float32) / n * ribs) % 1.0
    h = np.interp(t, [0.0, 0.42, 0.5, 0.75, 0.83, 1.0], [0, 0, 1, 1, 0, 0]).astype(np.float32)
    return h[None, :] * np.ones((n, 1), np.float32)


def tex_cladding(n=1024):
    """Painted steel trapezoid cladding (texture spans 4 m, 12 ribs): rib normals + rain streaks + dirt at the bottom."""
    base = fbm(n, 4, 6)
    streak = np.clip((stretch_noise(n, 96, 3) - 0.45) * 2, 0, 1)
    ys = np.linspace(0, 1, n, dtype=np.float32)[:, None]
    prof = _trapezoid_profile(n, 12)
    slope = np.abs(np.roll(prof, -1, 1) - np.roll(prof, 1, 1)) > 0.01
    rgb = col(n, (0.95, 0.95, 0.95)) * (0.85 + base * 0.15)[..., None]
    rgb = lerp(rgb, rgb * 0.62, streak * 0.55)
    rgb = lerp(rgb, col(n, (0.35, 0.22, 0.12)), np.clip((fbm(n, 10, 5) - 0.72) * 5, 0, 1) * 0.6)
    rgb = lerp(rgb, rgb * 0.7, np.broadcast_to(np.clip(0.25 - ys, 0, 1) * 3, (n, n)) * 0.5)
    rgb = lerp(rgb, rgb * 0.8, slope.astype(np.float32) * 0.6 + (1 - prof) * 0.15)   # cavity shading
    save_pbr("T_Cladding", rgb, 0.45 - streak * 0.25, prof * 2.2 + base * 0.15 - streak * 0.05, 4.0)


def tex_liner(n=512):
    """Interior sandwich panel liner (texture spans 2 m): micro ribs + 1 m panel joints."""
    base = fbm(n, 4, 6)
    rib = (np.sin(np.linspace(0, np.pi * 2 * 16, n, endpoint=False)) * 0.5 + 0.5)[:, None] * np.ones((1, n))
    joint = np.zeros((n, n), np.float32)
    w = max(2, n // 200)
    joint[:w, :] = 1
    joint[n // 2:n // 2 + w, :] = 1
    dust = grime(n, 0.45, 3)
    rgb = col(n, (0.95, 0.95, 0.95)) * (0.86 + base * 0.1)[..., None]
    rgb = lerp(rgb, rgb * 0.75, dust * 0.6)
    rgb = lerp(rgb, rgb * 0.94, 1 - rib)
    rgb = lerp(rgb, rgb * 0.45, joint)
    save_pbr("T_Liner", rgb, 0.3 - dust * 0.15, rib * 0.12 + base * 0.05 - joint * 1.5, 1.5)


def tex_shutter(n=512):
    """Roller shutter slats (texture spans 1 m = 10 slats, horizontal)."""
    v = (np.arange(n, dtype=np.float32) / n * 10) % 1.0
    h = np.interp(v, [0, 0.08, 0.2, 0.8, 0.92, 1.0], [0, 0.6, 1, 1, 0.6, 0]).astype(np.float32)[:, None] * np.ones((1, n), np.float32)
    base = fbm(n, 4, 6)
    sc = blur(scratches(n, 200), 1)
    rgb = col(n, (0.9, 0.9, 0.9)) * (0.85 + base * 0.15)[..., None]
    rgb = lerp(rgb, rgb * 0.55, (1 - h) * 0.8)
    rgb = lerp(rgb, col(n, (0.4, 0.22, 0.1)), np.clip((fbm(n, 12, 5) - 0.7) * 5, 0, 1) * 0.5)
    rgb = lerp(rgb, col(n, (0.75, 0.75, 0.74)), sc * 0.4)
    rgb = lerp(rgb, rgb * 0.7, grime(n, 0.45, 3) * 0.5)
    save_pbr("T_Shutter", rgb, 0.4 - (1 - h) * 0.2, h * 1.5 - sc * 0.2, 3.0)


def tex_wood_planks(n=1024, name="T_WoodPlanks", light=True):
    rng = np.random.default_rng(7 if light else 11)
    grain = stretch_noise(n, 6, 160, rng)
    fine = stretch_noise(n, 3, 600, rng)
    knots = np.clip((fbm(n, 12, 4, rng=rng) - 0.75) * 6, 0, 1)
    # plank boundaries every 1/8 of the texture (vertical boards)
    xs = np.arange(n)
    plank_id = (xs * 8 // n)
    tone = rng.random(8)[plank_id][None, :] * np.ones((n, 1))
    edge = ((xs % (n // 8)) < 3).astype(np.float32)[None, :] * np.ones((n, 1))
    if light:
        c0, c1 = np.array([0.72, 0.58, 0.4]), np.array([0.55, 0.41, 0.26])
    else:
        c0, c1 = np.array([0.33, 0.2, 0.11]), np.array([0.2, 0.11, 0.06])
    t = np.clip(grain * 0.6 + fine * 0.3 + tone * 0.35, 0, 1)
    rgb = lerp(col(n, c0), col(n, c1), t)
    rgb = lerp(rgb, col(n, c1 * 0.5), knots)
    rgb = lerp(rgb, rgb * 0.5, edge)
    rgb = lerp(rgb, col(n, (0.45, 0.45, 0.43)), grime(n, 0.35, 4) * (0.35 if light else 0.15))
    smooth = (0.15 if light else 0.35) + fine * 0.1
    save_pbr(name, rgb, smooth, grain * 0.4 + fine * 0.6 - edge * 2 - knots * 0.4, 2.5)


def _cardboard_base(n, rng):
    base = fbm(n, 4, 6, rng=rng)
    flute = (np.sin(np.linspace(0, np.pi * 2 * 90, n, endpoint=False)) * 0.5 + 0.5)[None, :] * np.ones((n, 1))
    rgb = col(n, (0.66, 0.5, 0.33)) * (0.88 + base * 0.15)[..., None]
    rgb = lerp(rgb, rgb * 0.72, grime(n, 0.35, 3) * 0.6)
    # darker worn edges
    xs = np.linspace(0, 1, n, dtype=np.float32)
    e = np.minimum(xs, 1 - xs)
    edge = np.clip(0.06 - np.minimum(e[None, :], e[:, None]), 0, 1) / 0.06
    rgb = lerp(rgb, rgb * 0.6, edge * 0.7)
    return rgb, base, flute


def _rect(n, x0, y0, x1, y1):
    m = np.zeros((n, n), np.float32)
    m[int(y0 * n):int(y1 * n), int(x0 * n):int(x1 * n)] = 1
    return m


def tex_cardboard(n=512):
    rng = np.random.default_rng(3)
    rgb, base, flute = _cardboard_base(n, rng)
    tape = _rect(n, 0.42, 0.0, 0.58, 1.0)
    tape_tone = 0.85 + fbm(n, 32, 3, rng=rng) * 0.15
    rgb_a = lerp(rgb, col(n, (0.78, 0.6, 0.38)) * tape_tone[..., None], tape)
    label = _rect(n, 0.08, 0.62, 0.36, 0.86)
    rgb_a = lerp(rgb_a, col(n, (0.92, 0.92, 0.88)), label)
    for k in range(5):  # barcode / text lines
        rgb_a = lerp(rgb_a, col(n, (0.15, 0.15, 0.15)), _rect(n, 0.11, 0.66 + k * 0.035, 0.11 + 0.2 - k * 0.03, 0.675 + k * 0.035))
    save_pbr("T_Cardboard_A", rgb_a, 0.12 + tape * 0.45, base * 0.2 + flute * 0.05 + tape * 0.2, 1.5)

    rgb_b = rgb.copy()
    # printed "this side up" arrows
    yy, xx = np.mgrid[0:n, 0:n] / n
    for cx in (0.7, 0.82):
        arrow = ((np.abs(xx - cx) < 0.018) & (yy > 0.18) & (yy < 0.34)) | \
                ((yy >= 0.34) & (yy < 0.42) & (np.abs(xx - cx) < (0.42 - yy) * 0.6))
        rgb_b = lerp(rgb_b, col(n, (0.12, 0.12, 0.12)), arrow.astype(np.float32) * 0.85)
    glass = ((xx - 0.25) ** 2 / 0.006 + (yy - 0.3) ** 2 / 0.02 < 1).astype(np.float32)
    rgb_b = lerp(rgb_b, col(n, (0.12, 0.12, 0.12)), glass * 0.8)
    rgb_b = lerp(rgb_b, col(n, (0.6, 0.1, 0.08)), _rect(n, 0.08, 0.7, 0.55, 0.8) * 0.8)
    save_pbr("T_Cardboard_B", rgb_b, 0.12 + base * 0.05, base * 0.2 + flute * 0.05, 1.5)

    rgb_e = lerp(rgb * 0.2 + 0.72, col(n, (0.92, 0.93, 0.95)), 0.5)
    rgb_e = lerp(rgb_e, col(n, (0.1, 0.32, 0.65)), _rect(n, 0.0, 0.0, 1.0, 0.22))
    rgb_e = lerp(rgb_e, col(n, (0.1, 0.32, 0.65)), _rect(n, 0.1, 0.4, 0.5, 0.75) * 0.9)
    rgb_e = lerp(rgb_e, col(n, (0.85, 0.85, 0.85)), _rect(n, 0.14, 0.45, 0.46, 0.7) * 0.5)
    rgb_e = lerp(rgb_e, rgb_e * 0.75, grime(n, 0.35, 3) * 0.6)
    save_pbr("T_Cardboard_Elec", rgb_e, 0.35 + base * 0.1, base * 0.1, 1.0)

    rgb_r = col(n, (0.86, 0.85, 0.8)) * (0.9 + base * 0.1)[..., None]
    rgb_r = lerp(rgb_r, rgb_r * 0.7, grime(n, 0.4, 3) * 0.7)
    rgb_r = lerp(rgb_r, col(n, (0.95, 0.95, 0.93)), _rect(n, 0.3, 0.45, 0.7, 0.7))
    rgb_r = lerp(rgb_r, col(n, (0.15, 0.15, 0.15)), _rect(n, 0.33, 0.55, 0.62, 0.58))
    rgb_r = lerp(rgb_r, col(n, (0.15, 0.15, 0.15)), _rect(n, 0.33, 0.5, 0.55, 0.52))
    rgb_r = lerp(rgb_r, col(n, (0.12, 0.12, 0.12)), _rect(n, 0.4, 0.2, 0.6, 0.3) * 0.85)  # hand hole
    save_pbr("T_ArchiveBox", rgb_r, 0.15, base * 0.1, 1.0)


def tex_plastic(n=512):
    base = fbm(n, 8, 5)
    sc = blur(scratches(n, 150), 1)
    rgb = col(n, (0.95, 0.95, 0.95)) * (0.9 + base * 0.1)[..., None]
    rgb = lerp(rgb, rgb * 0.7, grime(n, 0.4, 3) * 0.5)
    rgb = lerp(rgb, col(n, (1, 1, 1)), sc * 0.3)
    save_pbr("T_Plastic", rgb, 0.55 - sc * 0.2, base * 0.05 - sc * 0.2, 1.0)


def tex_wrap(n=512):
    s = stretch_noise(n, 64, 6)
    w = stretch_noise(n, 4, 40)
    rgb = col(n, (0.82, 0.84, 0.86)) * (0.85 + s * 0.2)[..., None]
    rgb = lerp(rgb, col(n, (0.55, 0.45, 0.35)), (w * 0.25)[..., None] * np.ones(3))
    save_pbr("T_Wrap", rgb, 0.65 + s * 0.2, s * 0.5 + w * 0.3, 2.0)


def tex_fabric(n=512):
    weave = (np.sin(np.arange(n) * np.pi / 2)[None, :] + np.sin(np.arange(n) * np.pi / 2)[:, None]) * 0.25 + 0.5
    folds = stretch_noise(n, 6, 3)
    dust = grime(n, 0.5, 3)
    rgb = col(n, (0.95, 0.94, 0.9)) * (0.8 + weave * 0.1 + folds * 0.1)[..., None]
    rgb = lerp(rgb, col(n, (0.5, 0.47, 0.42)), dust * 0.6)
    save_pbr("T_Fabric", rgb, 0.05, weave * 0.2 + folds, 2.0)


def tex_rubber(n=256):
    base = fbm(n, 8, 5)
    rgb = col(n, (0.07, 0.07, 0.075)) * (0.8 + base * 0.4)[..., None]
    rgb = lerp(rgb, col(n, (0.25, 0.24, 0.22)), grime(n, 0.35, 3) * 0.6)
    save_pbr("T_Rubber", rgb, 0.2, base, 1.0)


def tex_asphalt(n=1024):
    grains = fbm(n, 256, 2)
    base = fbm(n, 4, 6)
    patch = np.clip((fbm(n, 3, 4) - 0.6) * 8, 0, 1)
    cracks = np.clip((ridged(n, 9, 5) - 0.975) * 22, 0, 1) * 0.6
    g = 0.17 + grains * 0.12 + base * 0.06
    rgb = col(n, (1, 1, 1)) * g[..., None]
    rgb = lerp(rgb, rgb * 0.6, patch * 0.7)
    rgb = lerp(rgb, col(n, (0.05, 0.05, 0.05)), cracks)
    rgb = lerp(rgb, col(n, (0.35, 0.33, 0.3)), grime(n, 0.3, 3) * 0.3)
    save_pbr("T_Asphalt", rgb, 0.15 + patch * 0.15, grains * 0.6 - cracks * 1.5, 3.0)


def tex_ground(n=1024):
    base = fbm(n, 4, 6)
    gravel = fbm(n, 192, 2)
    grass = np.clip((fbm(n, 5, 6) - 0.45) * 3, 0, 1)
    blades = stretch_noise(n, 300, 300)
    dirt = lerp(col(n, (0.36, 0.32, 0.27)), col(n, (0.5, 0.47, 0.42)), gravel)
    grs = lerp(col(n, (0.2, 0.25, 0.1)), col(n, (0.35, 0.36, 0.17)), blades * 0.6 + base * 0.4)
    rgb = lerp(dirt, grs, grass)
    save_pbr("T_Ground", rgb, 0.08, gravel * 0.6 + grass * blades * 0.4, 3.0)


def tex_hazard(n=512):
    yy, xx = np.mgrid[0:n, 0:n] / n
    stripes = (((xx + yy) * 4) % 1.0 < 0.5).astype(np.float32)
    chips = np.clip((fbm(n, 16, 5) - 0.66) * 8, 0, 1)
    rgb = lerp(col(n, (0.92, 0.7, 0.05)), col(n, (0.05, 0.05, 0.05)), stripes)
    rgb = lerp(rgb, col(n, (0.35, 0.35, 0.36)), chips * 0.8)
    rgb = lerp(rgb, rgb * 0.7, grime(n, 0.45, 3) * 0.5)
    save_pbr("T_Hazard", rgb, 0.45 - chips * 0.2, -chips, 1.0)


def tex_paint_line(n=512):
    wear = fbm(n, 8, 6)
    fine = fbm(n, 96, 2)
    alpha = np.clip((wear * 0.7 + fine * 0.3 - 0.3) * 4, 0, 1)
    rgb = col(n, (1, 1, 1)) * (0.85 + fine * 0.15)[..., None]
    save("T_PaintLine_A", rgb, alpha)


def tex_stain(n=512):
    """2x2 atlas of oil / water stains, alpha = opacity."""
    rng = np.random.default_rng(21)
    out_a = np.zeros((n, n), np.float32)
    h = n // 2
    yy, xx = np.mgrid[0:h, 0:h] / h - 0.5
    for i in range(2):
        for j in range(2):
            r = np.sqrt(xx * xx + yy * yy)
            nz = fbm(h, 4 + i * 2 + j, 5, rng=rng)
            a = np.clip((0.42 - r - (nz - 0.5) * 0.35) * 8, 0, 1)
            a *= 0.55 + fbm(h, 16, 3, rng=rng) * 0.45
            out_a[i * h:(i + 1) * h, j * h:(j + 1) * h] = a
    rgb = col(n, (0.08, 0.07, 0.06))
    save("T_Stain_A", rgb, out_a * 0.85)


def tex_wire_mesh(n=256, name="T_WireMesh", cells=8, thick=3):
    m = np.zeros((n, n), np.float32)
    step = n // cells
    for k in range(cells):
        m[k * step:k * step + thick, :] = 1
        m[:, k * step:k * step + thick] = 1
    rgb = col(n, (0.85, 0.85, 0.86))
    save(name + "_A", rgb, m)


def tex_chain_link(n=256):
    yy, xx = np.mgrid[0:n, 0:n] / n
    d1 = np.abs(((xx + yy) * 6) % 1.0 - 0.5)
    d2 = np.abs(((xx - yy) * 6) % 1.0 - 0.5)
    m = ((d1 > 0.46) | (d2 > 0.46)).astype(np.float32)
    rgb = col(n, (0.85, 0.86, 0.86))
    save("T_ChainLink_A", rgb, m)


def tex_glass_dirty(n=512):
    dirt = grime(n, 0.5, 3)
    streak = np.clip((stretch_noise(n, 64, 3) - 0.4) * 2, 0, 1)
    rgb = col(n, (0.85, 0.9, 0.95)) * (1 - dirt * 0.45 - streak * 0.2)[..., None]
    save("T_GlassDirty_A", rgb, 0.4 - dirt * 0.3)


def tex_linoleum(n=512):
    base = fbm(n, 8, 5)
    speck = np.clip((fbm(n, 128, 2) - 0.6) * 4, 0, 1)
    tiles = np.zeros((n, n), np.float32)
    tiles[:2, :] = 1; tiles[:, :2] = 1
    rgb = col(n, (0.55, 0.53, 0.47)) * (0.9 + base * 0.1)[..., None]
    rgb = lerp(rgb, col(n, (0.3, 0.3, 0.28)), speck * 0.5)
    rgb = lerp(rgb, rgb * 0.6, tiles)
    rgb = lerp(rgb, rgb * 0.75, grime(n, 0.4, 3) * 0.5)
    save_pbr("T_Linoleum", rgb, 0.5 - base * 0.1, -tiles, 1.0)


def build_all():
    print("Generating textures ->", TEX_DIR)
    tex_concrete_floor()
    tex_concrete()
    tex_painted_metal()
    tex_steel()
    tex_rust()
    tex_cladding()
    tex_liner()
    tex_shutter()
    tex_wood_planks(1024, "T_WoodPlanks", True)
    tex_wood_planks(1024, "T_WoodDark", False)
    tex_cardboard()
    tex_plastic()
    tex_wrap()
    tex_fabric()
    tex_rubber()
    tex_asphalt()
    tex_ground()
    tex_hazard()
    tex_paint_line()
    tex_stain()
    tex_wire_mesh()
    tex_chain_link()
    tex_glass_dirty()
    tex_linoleum()
