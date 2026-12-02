"""Hall structure modules: floor, walls (inner liner / outer cladding, single sided, facing -Y),
roof (inner ceiling facing down / outer facing up), columns, trusses, purlins, doors, lamps, ramps."""
import math
from mathutils import Vector

from wh_lib import MB, i_beam, rot_z, rot_x
from wh_registry import model, register

WALL_W, WALL_H = 6.0, 8.0
RIB = 1.0 / 3.0  # trapezoid rib pitch


# ---------------------------------------------------------------------------------------
# Wall surface helpers (surfaces face -Y)
# ---------------------------------------------------------------------------------------
def corrugated(mb, x0, x1, z0, z1, mat="M_Cladding", depth=0.035):
    """Trapezoid profile cladding, facing -Y. Flat geometry: the ribs live in the T_Cladding normal map
    (1/3 m pitch, texture spans 4 m) so they mip-map cleanly instead of aliasing into moire at distance."""
    if x1 - x0 < 1e-3 or z1 - z0 < 1e-3:
        return
    mb.quad([(x0, -0.02, z0), (x1, -0.02, z0), (x1, -0.02, z1), (x0, -0.02, z1)], mat, uvs=0.25)


def liner(mb, x0, x1, z0, z1, mat="M_Liner"):
    """Sandwich panel liner facing -Y; 1 m panel joints are part of the T_Liner texture (spans 2 m)."""
    if x1 - x0 < 1e-3 or z1 - z0 < 1e-3:
        return
    mb.quad([(x0, 0, z0), (x1, 0, z0), (x1, 0, z1), (x0, 0, z1)], mat, uvs=0.5)


def reveal(mb, x0, x1, z0, z1, depth, mat="M_Paint_Gray"):
    """Opening reveal going into the wall (+Y) — visible jambs & lintel."""
    t = 0.04
    mb.box((x0 - t / 2, depth / 2, (z0 + z1) / 2), (t, depth, z1 - z0), mat)
    mb.box((x1 + t / 2, depth / 2, (z0 + z1) / 2), (t, depth, z1 - z0), mat)
    mb.box(((x0 + x1) / 2, depth / 2, z1 + t / 2), (x1 - x0 + 2 * t, depth, t), mat)
    # face frame
    mb.box((x0 - 0.06, -0.04, (z0 + z1) / 2), (0.08, 0.05, z1 - z0 + 0.08), mat, bevel=0.005)
    mb.box((x1 + 0.06, -0.04, (z0 + z1) / 2), (0.08, 0.05, z1 - z0 + 0.08), mat, bevel=0.005)
    mb.box(((x0 + x1) / 2, -0.04, z1 + 0.06), (x1 - x0 + 0.2, 0.05, 0.08), mat, bevel=0.005)


def window_band(mb, x0, x1, z0, z1, glass, frame="M_Aluminum", panes=3):
    w = (x1 - x0) / panes
    mb.quad([(x0, 0.06, z0), (x1, 0.06, z0), (x1, 0.06, z1), (x0, 0.06, z1)], glass, uv="fill")
    for i in range(panes + 1):
        x = x0 + i * w
        mb.box((x, 0.03, (z0 + z1) / 2), (0.07, 0.08, z1 - z0), frame, bevel=0.005)
    mb.box(((x0 + x1) / 2, 0.03, (z0 + z1) / 2), (x1 - x0, 0.08, 0.05), frame)
    mb.box(((x0 + x1) / 2, 0.0, z0 - 0.04), (x1 - x0 + 0.1, 0.14, 0.08), frame, bevel=0.005)  # sill
    mb.box(((x0 + x1) / 2, 0.03, z1 + 0.035), (x1 - x0 + 0.1, 0.08, 0.07), frame, bevel=0.005)
    reveal(mb, x0, x1, z0, z1, 0.3, frame)


def wall_variant(kind, inner):
    surf = (lambda mb, a, b, c, d: liner(mb, a, b, c, d)) if inner else (lambda mb, a, b, c, d: corrugated(mb, a, b, c, d))
    W = 12.0 if kind == "bigdoor" else WALL_W
    x0, x1 = -W / 2, W / 2

    def build():
        mb = MB()
        if kind == "plain":
            surf(mb, x0, x1, 0, WALL_H)
        elif kind == "window":
            surf(mb, x0, x1, 0, 2.5)
            surf(mb, x0, x1, 5.5, WALL_H)
            window_band(mb, x0 + 0.2, x1 - 0.2, 2.5, 5.5, "M_Glass_Lit" if inner else "M_Glass_Facade")
        elif kind == "dock":
            ow, oh = 3.0, 3.2
            surf(mb, x0, -ow / 2, 0, WALL_H)
            surf(mb, ow / 2, x1, 0, WALL_H)
            surf(mb, -ow / 2, ow / 2, oh, WALL_H)
            if not inner:
                reveal(mb, -ow / 2, ow / 2, 0, oh, 0.35, "M_Paint_Yellow")
        elif kind == "bigdoor":
            ow, oh = 6.0, 6.0
            surf(mb, x0, -ow / 2, 0, WALL_H)
            surf(mb, ow / 2, x1, 0, WALL_H)
            surf(mb, -ow / 2, ow / 2, oh, WALL_H)
            if not inner:
                reveal(mb, -ow / 2, ow / 2, 0, oh, 0.35, "M_Paint_Yellow")
        elif kind == "door":
            ox0, ox1, oh = -0.6, 0.6, 2.3
            surf(mb, x0, ox0, 0, WALL_H)
            surf(mb, ox1, x1, 0, WALL_H)
            surf(mb, ox0, ox1, oh, WALL_H)
            if not inner:
                reveal(mb, ox0, ox1, 0, oh, 0.35, "M_Paint_Gray")
        if not inner:
            mb.box((0, -0.06, 0.04), (W, 0.06, 0.08), "M_Paint_Gray")  # base flashing
        return mb
    return build


for _k in ("plain", "window", "dock", "bigdoor", "door"):
    register(f"SM_Wall_Outer_{_k.capitalize()}", "Structure", wall_variant(_k, False))
    register(f"SM_Wall_Inner_{_k.capitalize()}", "Structure", wall_variant(_k, True))


@model("Structure")
def SM_Wall_Plinth():
    """Concrete plinth 6 x 1.2 x 0.3 (top at z=1.2)."""
    mb = MB()
    mb.box((0, 0, 0.6), (WALL_W, 0.3, 1.2), "M_Concrete", bevel=0.01, uvs=0.5)
    return mb


@model("Structure")
def SM_Wall_Corner():
    """Corner trim column 8 m."""
    mb = MB()
    mb.box((0, 0, WALL_H / 2), (0.25, 0.25, WALL_H), "M_Cladding", bevel=0.02, uvs=0.25)
    return mb


@model("Structure")
def SM_Wall_Coping():
    """Parapet coping 6 m long on top of the outer wall."""
    mb = MB()
    mb.box((0, 0, 0.6), (WALL_W, 0.45, 1.2), "M_Cladding", uvs=0.25)
    mb.box((0, 0, 1.22), (WALL_W, 0.55, 0.05), "M_Paint_Gray", bevel=0.01)
    return mb


# ---------------------------------------------------------------------------------------
# Floor
# ---------------------------------------------------------------------------------------
@model("Structure")
def SM_Floor_Slab():
    """12 x 12 m concrete slab, top at z = 0, saw cut joints at the edges."""
    mb = MB()
    s = 12.0
    mb.box((0, 0, -0.15), (s - 0.012, s - 0.012, 0.3), "M_Concrete_Floor", bevel=0.004, uvs=1 / 6)
    return mb


@model("Structure")
def SM_Floor_Line():
    """1 m long, 12 cm wide painted floor line (scale X for length)."""
    mb = MB()
    mb.quad([(-0.5, -0.06, 0.004), (0.5, -0.06, 0.004), (0.5, 0.06, 0.004), (-0.5, 0.06, 0.004)], "M_Line_Yellow", uv="fill")
    return mb


def stain(idx):
    def build():
        mb = MB()
        f = mb.quad([(-1, -1, 0.003), (1, -1, 0.003), (1, 1, 0.003), (-1, 1, 0.003)], "M_Stain", uv="fill")
        ox, oy = (idx % 2) * 0.5, (idx // 2) * 0.5
        for fc in f:
            for l in fc.loops:
                u, v = l[mb.uv].uv
                l[mb.uv].uv = (ox + u * 0.5, oy + v * 0.5)
        return mb
    return build


for _i, _n in enumerate("ABCD"):
    register(f"SM_Floor_Stain_{_n}", "Structure", stain(_i))


@model("Structure")
def SM_Floor_Hatch():
    """Hatched safety zone 2 x 2 m (hazard paint)."""
    mb = MB()
    mb.quad([(-1, -1, 0.004), (1, -1, 0.004), (1, 1, 0.004), (-1, 1, 0.004)], "M_Hazard", uvs=0.5)
    return mb


# ---------------------------------------------------------------------------------------
# Columns, trusses, purlins
# ---------------------------------------------------------------------------------------
@model("Structure")
def SM_Column_HBeam():
    """HEB 300 column, 1 m tall (scale Z)."""
    mb = MB()
    i_beam(mb, (0, 0, 0), (0, 0, 1), 0.3, 0.3, 0.02, 0.012, "M_Paint_Gray", up=(0, 1, 0))
    return mb


@model("Structure")
def SM_Column_Base():
    mb = MB()
    mb.box((0, 0, 0.015), (0.55, 0.55, 0.03), "M_Steel_Dark", bevel=0.004)
    for x in (-0.2, 0.2):
        for y in (-0.2, 0.2):
            mb.cyl((x, y, 0.03), (x, y, 0.07), 0.015, "M_Steel", seg=6)
    # bolt-on column protector
    for k in range(4):
        a = k * 90
        R = rot_z(a)
        c = R @ Vector((0, -0.25, 0.6))
        mb.box(tuple(c), (0.5, 0.03, 1.2), "M_Hazard", rot=R, bevel=0.01, uvs=1.0)
    return mb


@model("Structure", lod=0.35)
def SM_Truss_Roof():
    """24 m roof truss along X, 2.2 m deep. Pivot at the top chord centre."""
    mb = MB()
    L, D = 24.0, 2.2
    mat = "M_Paint_Gray"
    i_beam(mb, (-L / 2, 0, -0.12), (L / 2, 0, -0.12), 0.2, 0.24, 0.016, 0.01, mat)
    i_beam(mb, (-L / 2 + 1, 0, -D + 0.1), (L / 2 - 1, 0, -D + 0.1), 0.16, 0.18, 0.014, 0.009, mat)
    n = 12
    for i in range(n):
        xa = -L / 2 + 1 + i * (L - 2) / n
        xb = xa + (L - 2) / n
        top_a, bot_a = -0.24, -D + 0.18
        if i % 2 == 0:
            mb.beam((xa, 0, bot_a), (xb, 0, top_a), 0.08, 0.08, mat, up=(0, 1, 0))
        else:
            mb.beam((xa, 0, top_a), (xb, 0, bot_a), 0.08, 0.08, mat, up=(0, 1, 0))
        mb.box((xa, 0, (top_a + bot_a) / 2), (0.07, 0.07, top_a - bot_a), mat)
    mb.box((L / 2 - 1, 0, (-0.24 - D + 0.18) / 2), (0.07, 0.07, D - 0.42), mat)
    mb.beam((-L / 2, 0, -0.24), (-L / 2 + 1, 0, -D + 0.18), 0.1, 0.1, mat, up=(0, 1, 0))
    mb.beam((L / 2, 0, -0.24), (L / 2 - 1, 0, -D + 0.18), 0.1, 0.1, mat, up=(0, 1, 0))
    return mb


@model("Structure")
def SM_Purlin():
    """Z-purlin 1 m along X (scale X). Pivot top."""
    mb = MB()
    mat = "M_Paint_Gray"
    mb.box((0, 0, -0.1), (1.0, 0.004, 0.2), mat)
    mb.box((0, 0.035, -0.002), (1.0, 0.07, 0.004), mat)
    mb.box((0, -0.035, -0.198), (1.0, 0.07, 0.004), mat)
    return mb


@model("Structure")
def SM_Brace_Rod():
    """Cross bracing rod 1 m along X (scale X)."""
    mb = MB()
    mb.cyl((-0.5, 0, 0), (0.5, 0, 0), 0.015, "M_Steel_Dark", seg=6)
    return mb


# ---------------------------------------------------------------------------------------
# Roof modules 12 x 12
# ---------------------------------------------------------------------------------------
def deck(mb, x0, x1, y0, y1, z, down, mat, depth=0.06):
    """Trapezoid roof deck; ribs run along Y; profile across X."""
    pitch = 0.25
    prof = [(0.0, 0.0), (0.08, 0.0), (0.11, depth), (0.22, depth), (0.25, 0.0)]
    pts = []
    x = math.floor(x0 / pitch) * pitch
    while x < x1 + 1e-6:
        for t, h in prof:
            px = x + t
            if x0 - 1e-6 <= px <= x1 + 1e-6:
                pts.append((px, h))
        x += pitch
    if pts[0][0] > x0 + 1e-4:
        pts.insert(0, (x0, 0))
    if pts[-1][0] < x1 - 1e-4:
        pts.append((x1, 0))
    bm = mb.bm
    s = mb._mark()
    sign = -1 if down else 1
    for i in range(len(pts) - 1):
        (xa, ha), (xb, hb) = pts[i], pts[i + 1]
        if abs(xb - xa) < 1e-5 and abs(hb - ha) < 1e-5:
            continue
        za, zb = z + sign * ha, z + sign * hb
        q = [bm.verts.new((xa, y0, za)), bm.verts.new((xb, y0, zb)), bm.verts.new((xb, y1, zb)), bm.verts.new((xa, y1, za))]
        bm.faces.new(list(reversed(q)) if down else q)
    bm.normal_update()
    faces = mb._new_faces(s)
    idx = mb.mi(mat)
    for f in faces:
        f.material_index = idx
        for l in f.loops:
            l[mb.uv].uv = (l.vert.co.x * 0.25, l.vert.co.y * 0.25)


@model("Structure")
def SM_Roof_Inner():
    mb = MB()
    deck(mb, -6, 6, -6, 6, 0, True, "M_Ceiling")
    return mb


@model("Structure")
def SM_Roof_Outer():
    mb = MB()
    deck(mb, -6, 6, -6, 6, 0, False, "M_Cladding")
    return mb


@model("Structure")
def SM_Roof_Inner_Skylight():
    mb = MB()
    deck(mb, -6, -1.5, -6, 6, 0, True, "M_Ceiling")
    deck(mb, 1.5, 6, -6, 6, 0, True, "M_Ceiling")
    for x in (-1.5, 1.5):  # light well
        mb.box((x + (0.02 if x < 0 else -0.02), 0, 0.35), (0.04, 12, 0.7), "M_Liner")
    for k in range(5):
        y = -6 + k * 3
        mb.box((0, y, 0.7), (3, 0.08, 0.1), "M_Paint_Gray")
    mb.quad([(-1.5, 6, 0.72), (1.5, 6, 0.72), (1.5, -6, 0.72), (-1.5, -6, 0.72)], "M_Skylight_Inner", uv="fill")
    return mb


@model("Structure")
def SM_Roof_Outer_Skylight():
    mb = MB()
    deck(mb, -6, -1.5, -6, 6, 0, False, "M_Cladding")
    deck(mb, 1.5, 6, -6, 6, 0, False, "M_Cladding")
    for x in (-1.6, 1.6):
        mb.box((x, 0, 0.25), (0.2, 12, 0.5), "M_Cladding", uvs=0.25)
    # barrel vault polycarbonate
    seg = 10
    bm = mb.bm
    s = mb._mark()
    r = 1.6
    for i in range(seg):
        a0 = math.pi * i / seg
        a1 = math.pi * (i + 1) / seg
        p = lambda a, y: (math.cos(a) * r, y, 0.5 + math.sin(a) * r * 0.55)
        q = [bm.verts.new(p(a1, -6)), bm.verts.new(p(a0, -6)), bm.verts.new(p(a0, 6)), bm.verts.new(p(a1, 6))]
        bm.faces.new(list(reversed(q)))
    bm.normal_update()
    mb._finish(mb._new_faces(s), "M_Polycarbonate", "box", 0.5)
    for k in range(5):
        y = -6 + k * 3
        for i in range(seg):
            a0, a1 = math.pi * i / seg, math.pi * (i + 1) / seg
            mb.beam((math.cos(a0) * r, y, 0.5 + math.sin(a0) * r * 0.55), (math.cos(a1) * r, y, 0.5 + math.sin(a1) * r * 0.55), 0.05, 0.05, "M_Aluminum")
    return mb


@model("Structure", lod=0.4)
def SM_Roof_Vent():
    """Rooftop ventilation unit / HVAC."""
    mb = MB()
    mb.box((0, 0, 0.6), (2.2, 1.4, 1.2), "M_Paint_Gray", bevel=0.03)
    for x in (-0.5, 0.5):
        mb.cyl((x, 0, 1.2), (x, 0, 1.3), 0.45, "M_Steel_Dark", seg=16)
        for k in range(4):
            a = k * 45
            mb.box((x, 0, 1.31), (0.85, 0.04, 0.01), "M_Steel", rot=rot_z(a))
    for k in range(8):
        mb.box((-1.1 - 0.005, -0.6 + k * 0.17, 0.6), (0.01, 0.1, 0.9), "M_Steel_Dark")
    return mb


# ---------------------------------------------------------------------------------------
# Doors
# ---------------------------------------------------------------------------------------
def rollup(w, h):
    def build():
        mb = MB()
        mb.box((0, 0, h / 2), (w, 0.03, h), "M_Shutter", uvs=1.0)
        mb.box((0, 0, 0.04), (w, 0.06, 0.08), "M_Rubber")  # bottom bar
        mb.box((0, -0.035, 1.0), (0.25, 0.02, 0.06), "M_Steel_Dark")  # handle
        mb.box((0, 0.035, 1.0), (0.25, 0.02, 0.06), "M_Steel_Dark")
        return mb
    return build


register("SM_RollUp_Curtain_Dock", "Doors", rollup(3.0, 3.2), lod=0.3)
register("SM_RollUp_Curtain_Large", "Doors", rollup(6.0, 6.0), lod=0.3)


def rollup_frame(w, h):
    def build():
        mb = MB()
        for x in (-w / 2 - 0.06, w / 2 + 0.06):
            mb.box((x, 0, h / 2), (0.12, 0.12, h), "M_Paint_Gray", bevel=0.01)
        mb.box((0, 0.1, h + 0.35), (w + 0.4, 0.6, 0.7), "M_Paint_Gray", bevel=0.03)  # coil box
        mb.box((w / 2 + 0.3, 0.1, 1.2), (0.18, 0.12, 0.3), "M_Paint_Yellow", bevel=0.01)  # control box
        mb.box((w / 2 + 0.3, 0.035, 1.25), (0.05, 0.01, 0.05), "M_Paint_Red")
        mb.box((w / 2 + 0.3, 0.035, 1.15), (0.05, 0.01, 0.05), "M_Paint_Green_Light")
        return mb
    return build


register("SM_RollUp_Frame_Dock", "Doors", rollup_frame(3.0, 3.2))
register("SM_RollUp_Frame_Large", "Doors", rollup_frame(6.0, 6.0))


@model("Doors")
def SM_Dock_Leveler():
    """Interior dock leveller 2.0 x 2.5 at floor level (front edge at y=-1.25 = wall side)."""
    mb = MB()
    mb.box((0, 0, -0.01), (2.0, 2.5, 0.02), "M_Steel_Dark", uvs=0.5)
    for k in range(14):
        mb.box((0, -1.2 + k * 0.18, 0.002), (1.9, 0.02, 0.006), "M_Steel")
    mb.box((0, -1.3, -0.02), (2.0, 0.12, 0.04), "M_Steel_Dark")  # lip
    for x in (-1.04, 1.04):
        mb.box((x, 0, 0.002), (0.08, 2.5, 0.006), "M_Hazard", uvs=2)
    return mb


@model("Doors")
def SM_Dock_Shelter():
    """Exterior foam dock shelter around a 3 x 3.2 opening (face at y=0, protrudes to -Y)."""
    mb = MB()
    d = 0.6
    for x in (-1.85, 1.85):
        mb.box((x, -d / 2, 1.8), (0.7, d, 3.6), "M_Plastic_Black", bevel=0.05)
    mb.box((0, -d / 2, 3.55), (4.4, d, 0.7), "M_Plastic_Black", bevel=0.05)
    for x in (-1.0, 1.0):  # bumpers
        mb.box((x, -0.1, -0.15), (0.25, 0.2, 0.45), "M_Rubber", bevel=0.02)
    mb.box((-1.5, -d - 0.01, 3.2), (0.6, 0.02, 0.05), "M_Paint_Yellow")
    return mb


@model("Doors")
def SM_DoorFrame_Steel():
    mb = MB()
    w, h = 1.2, 2.3
    for x in (-w / 2 + 0.03, w / 2 - 0.03):
        mb.box((x, 0, h / 2), (0.06, 0.35, h), "M_Paint_Gray", bevel=0.005)
    mb.box((0, 0, h - 0.03), (w, 0.35, 0.06), "M_Paint_Gray", bevel=0.005)
    return mb


@model("Doors")
def SM_DoorLeaf_Steel():
    """Door leaf 1.1 x 2.2, hinge at x=0 (pivot), opens around Z."""
    mb = MB()
    w, h = 1.1, 2.2
    mb.box((w / 2, 0, h / 2), (w, 0.05, h), "M_Paint_Gray", bevel=0.006)
    mb.box((w - 0.1, -0.06, 1.05), (0.14, 0.03, 0.03), "M_Steel")
    mb.box((w - 0.1, 0.06, 1.05), (0.14, 0.03, 0.03), "M_Steel")
    mb.box((w / 2, -0.026, 1.6), (0.35, 0.004, 0.45), "M_Glass")
    mb.box((w / 2, -0.027, 0.4), (0.6, 0.002, 0.1), "M_Paint_Yellow")
    return mb


# ---------------------------------------------------------------------------------------
# Lamps (pivot = mounting point at the top)
# ---------------------------------------------------------------------------------------
@model("Lights", lod=0.4)
def SM_Lamp_HighBay():
    mb = MB()
    mb.cyl((0, 0, 0), (0, 0, -1.2), 0.012, "M_Steel", seg=6)
    mb.lathe([(0.0, -1.2), (0.13, -1.2), (0.13, -1.35), (0.12, -1.36), (0.0, -1.36)], "M_Paint_Gray", seg=16)
    for k in range(8):
        mb.box((0, 0, -1.27), (0.3, 0.012, 0.12), "M_Paint_Gray", rot=rot_z(k * 22.5))
    mb.lathe([(0.12, -1.36), (0.16, -1.4), (0.3, -1.62), (0.33, -1.68), (0.335, -1.7), (0.325, -1.7), (0.29, -1.64), (0.15, -1.42), (0.11, -1.4)], "M_Aluminum", seg=20)
    mb.lathe([(0.0, -1.6), (0.29, -1.6)], "M_Lamp_On", seg=20)  # emitter disk facing down
    return mb


@model("Lights")
def SM_Lamp_Office():
    mb = MB()
    mb.box((0, 0, -0.04), (1.2, 0.3, 0.08), "M_Paint_White", bevel=0.005)
    mb.quad([(-0.57, 0.13, -0.081), (0.57, 0.13, -0.081), (0.57, -0.13, -0.081), (-0.57, -0.13, -0.081)], "M_Lamp_On", uv="fill")
    for x in (-0.3, 0.3):
        mb.cyl((x, 0, 0), (x, 0, 0.6), 0.004, "M_Steel", seg=4, caps=False)
    return mb


@model("Lights")
def SM_Lamp_Flood():
    """Wall mounted flood light; mount at y=0, projects to -Y."""
    mb = MB()
    mb.box((0, -0.15, 0), (0.08, 0.3, 0.08), "M_Paint_Gray")
    mb.box((0, -0.4, -0.05), (0.45, 0.12, 0.32), "M_Paint_Gray", bevel=0.02, rot=rot_x(-25))
    mb.box((0, -0.47, -0.08), (0.38, 0.01, 0.26), "M_Lamp_Warm", rot=rot_x(-25))
    return mb


@model("Lights")
def SM_Sign_Exit():
    mb = MB()
    mb.box((0, 0, 0), (0.4, 0.06, 0.16), "M_Paint_White", bevel=0.005)
    mb.box((0, -0.031, 0), (0.37, 0.002, 0.13), "M_Sign_Exit")
    mb.text("NOTAUSGANG", 0.045, "M_Paint_White", center=(0, -0.034, -0.015), depth=0.002)
    mb.box((0, 0.031, 0), (0.37, 0.002, 0.13), "M_Sign_Exit")
    return mb


# ---------------------------------------------------------------------------------------
# Access: ramps & stairs (exterior ground z=0 -> hall floor z=1.2)
# ---------------------------------------------------------------------------------------
@model("Structure")
def SM_Ramp_Concrete():
    """6 m wide ramp, 12 m long (along -Y), rises from 0 at y=-12 to 1.2 at y=0."""
    mb = MB()
    L, W, H = 12.0, 6.0, 1.2
    mb.prism([(0, 0), (-L, 0), (0, H)], -W / 2, W / 2, "M_Concrete", axis="x", uvs=0.5)
    for x in (-W / 2 - 0.15, W / 2 + 0.15):
        mb.prism([(0, 0), (-L, 0), (-L, 0.2), (0, H + 0.2)], x - 0.15, x + 0.15, "M_Concrete", axis="x", uvs=0.5)
    for k in range(int(L / 0.5)):
        y = -L + 0.25 + k * 0.5
        z = (y + L) / L * H
        mb.box((0, y, z + 0.01), (W - 0.2, 0.06, 0.02), "M_Concrete")  # grooves
    mb.box((0, -0.05, H + 0.005), (W, 0.1, 0.01), "M_Hazard")
    return mb


@model("Structure", lod=0.5)
def SM_Stairs_Concrete():
    """2 m wide stair from 0 to 1.2 m, landing 1.5 m deep at top (y -1.5..0); stairs descend to -Y."""
    mb = MB()
    W, H, n = 2.0, 1.2, 7
    rise, run = H / n, 0.3
    mb.box((0, -0.75, H / 2), (W + 0.6, 1.5, H), "M_Concrete", uvs=0.5)
    for i in range(n - 1):
        top = H - rise * (i + 1)
        y1 = -1.5 - i * run
        mb.box((0, y1 - run / 2, top / 2), (W, run, top), "M_Concrete", uvs=0.5)
        mb.box((0, y1 - run + 0.02, top - 0.005), (W, 0.04, 0.01), "M_Paint_Yellow")
    ylow = -1.5 - (n - 1) * run
    for x in (-W / 2 - 0.05, W / 2 + 0.05):
        p0 = Vector((x, ylow, 0.95))
        p1 = Vector((x, -1.5, H + 0.95))
        mb.cyl(p0, p1, 0.025, "M_Paint_Yellow", seg=8)
        mb.cyl(p1, (x, 0.0, H + 0.95), 0.025, "M_Paint_Yellow", seg=8)
        for p in (Vector((x, ylow, 0)), Vector((x, -1.5, H)), Vector((x, 0.0, H))):
            top = p.z + 0.95 if p.y > ylow else 0.95
            mb.cyl((p.x, p.y, p.z), (p.x, p.y, top), 0.022, "M_Paint_Yellow", seg=8)
    return mb
