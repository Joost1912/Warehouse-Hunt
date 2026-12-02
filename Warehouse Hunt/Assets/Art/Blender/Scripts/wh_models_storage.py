"""Storage models: rack modules, shelving, cartons, pallets, crates, bins, containers."""
import math
import random
from mathutils import Vector, Matrix

from wh_lib import MB, rot_z, rot_x
from wh_registry import model, register

# ---------------------------------------------------------------------------------------
# Pipeline test models (step 2 of the workflow)
# ---------------------------------------------------------------------------------------


@model("Test")
def SM_AxisTest():
    """Marker cubes at +X 1m, +Y 2m, +Z 3m to verify axis conversion in Unity."""
    mb = MB()
    mb.box((0, 0, 0.05), (0.1, 0.1, 0.1), "M_Paint_White")
    mb.box((1, 0, 0), (0.2, 0.2, 0.2), "M_Paint_Red")
    mb.box((0, 2, 0), (0.2, 0.2, 0.2), "M_Paint_Green")
    mb.box((0, 0, 3), (0.2, 0.2, 0.2), "M_Paint_Blue")
    return mb


# ---------------------------------------------------------------------------------------
# Pallet rack (bay width 2.7 m, frame depth 1.1 m) – Regal-Modul / Endstück / Verbindung
# ---------------------------------------------------------------------------------------
RACK_DEPTH = 1.1
POST_X, POST_Y = 0.09, 0.08


def _post(mb, y, z0, z1, mat):
    # omega-like post: main body + front lips
    mb.box((0, y, (z0 + z1) / 2), (POST_X, POST_Y, z1 - z0), mat, bevel=0.006)
    s = 1 if y > 0 else -1
    for x in (-POST_X / 2 - 0.006, POST_X / 2 + 0.006):
        mb.box((x, y - s * POST_Y / 2 + s * 0.012, (z0 + z1) / 2), (0.012, 0.024, z1 - z0), mat)


@model("Racks", lod=0.4)
def SM_Rack_UprightSection():
    """2.5 m tall upright frame section (stackable). Pivot bottom centre, frame spans Y."""
    mb = MB()
    mat = "M_Paint_Blue"
    h = 2.5
    yp = RACK_DEPTH / 2 - POST_Y / 2
    _post(mb, -yp, 0, h, mat)
    _post(mb, yp, 0, h, mat)
    bi = yp - POST_Y / 2
    mb.beam((0, -bi, 0.12), (0, bi, 0.12), 0.03, 0.03, mat)
    mb.beam((0, -bi, 0.12), (0, bi, 1.25), 0.028, 0.028, mat)
    mb.beam((0, bi, 1.25), (0, -bi, 2.38), 0.028, 0.028, mat)
    mb.beam((0, -bi, 2.38), (0, bi, 2.38), 0.03, 0.03, mat)
    # perforation slots (dark recesses) on the aisle faces of the posts
    for sgn in (-1, 1):
        y = sgn * (RACK_DEPTH / 2 + 0.0005)
        for k in range(int(h / 0.05)):
            z = 0.025 + k * 0.05
            mb.box((0, y, z), (0.012, 0.002, 0.025), "M_Paint_Black")
    return mb


@model("Racks")
def SM_Rack_UprightBase():
    """Footplates, anchors and yellow column guard at the aisle side."""
    mb = MB()
    yp = RACK_DEPTH / 2 - POST_Y / 2
    for y in (-yp, yp):
        mb.box((0, y, 0.005), (0.15, 0.13, 0.01), "M_Steel_Dark", bevel=0.002)
        for dx in (-0.05, 0.05):
            mb.cyl((dx, y, 0.0), (dx, y, 0.03), 0.008, "M_Steel", seg=6)
    for sgn in (-1, 1):
        y = sgn * (RACK_DEPTH / 2 + 0.03)
        mb.box((0, y, 0.2), (0.16, 0.012, 0.4), "M_Hazard", bevel=0.004)
        mb.box((-0.074, y - sgn * 0.04, 0.2), (0.012, 0.09, 0.4), "M_Hazard")
        mb.box((0.074, y - sgn * 0.04, 0.2), (0.012, 0.09, 0.4), "M_Hazard")
    return mb


def _beams(mb, mat, L=2.7):
    yp = RACK_DEPTH / 2 - 0.025
    half = L / 2 - POST_X / 2
    for y in (-yp, yp):
        mb.box((0, y, -0.06), (2 * half, 0.05, 0.12), mat, bevel=0.004)
        s = 1 if y > 0 else -1
        mb.box((0, y - s * 0.035, -0.01), (2 * half, 0.02, 0.02), mat)  # step
        for x in (-half + 0.02, half - 0.02):
            mb.box((x, y, -0.07), (0.04, 0.06, 0.18), mat)  # connector
        # load label strip
        mb.box((0, y + s * 0.0255, -0.05), (0.12, 0.002, 0.05), "M_Paint_White")
    return half, yp


@model("Racks", lod=0.5)
def SM_Rack_BeamPair():
    """Pair of step beams (front/back) for one 2.7 m bay. Pivot = top of beams, bay centre."""
    mb = MB()
    _beams(mb, "M_Paint_Orange")
    return mb


@model("Racks", lod=0.5)
def SM_Rack_DeckLevel():
    """Beam pair + 3 wire-mesh decks. Load surface at z=0."""
    mb = MB()
    half, yp = _beams(mb, "M_Paint_Orange")
    w = (2 * half - 0.04) / 3
    for i in range(3):
        cx = -half + 0.02 + w * (i + 0.5)
        x0, x1 = cx - w / 2 + 0.01, cx + w / 2 - 0.01
        # wire surface (double sided)
        mb.quad([(x0, -yp - 0.02, 0.002), (x1, -yp - 0.02, 0.002), (x1, yp + 0.02, 0.002), (x0, yp + 0.02, 0.002)], "M_WireMesh", uvs=2.0)
        mb.quad([(x0, yp + 0.02, -0.001), (x1, yp + 0.02, -0.001), (x1, -yp - 0.02, -0.001), (x0, -yp - 0.02, -0.001)], "M_WireMesh", uvs=2.0)
        for k in (-0.3, 0.0, 0.3):
            mb.box((cx + k * w, 0, -0.018), (0.025, 2 * yp, 0.035), "M_Steel")
        # edge frame
        mb.box((x0, 0, -0.005), (0.008, 2 * yp + 0.04, 0.01), "M_Steel")
        mb.box((x1, 0, -0.005), (0.008, 2 * yp + 0.04, 0.01), "M_Steel")
    return mb


@model("Racks")
def SM_Rack_EndGuard():
    """Row end protection for a back-to-back double rack (2.4 m). Regal-Endstück."""
    mb = MB()
    d = 2.4
    for y in (-d / 2 + 0.06, d / 2 - 0.06):
        mb.box((0, y, 0.25), (0.1, 0.1, 0.5), "M_Paint_Yellow", bevel=0.008)
        mb.box((0, y, 0.006), (0.22, 0.22, 0.012), "M_Steel_Dark")
    mb.box((0, 0, 0.36), (0.07, d, 0.14), "M_Hazard", bevel=0.01, uvs=2.0)
    mb.box((0, 0, 0.12), (0.07, d, 0.1), "M_Hazard", bevel=0.01, uvs=2.0)
    return mb


@model("Racks")
def SM_Rack_RowSpacer():
    """Connector between back-to-back frames (flue 0.2 m). Regal-Verbindung."""
    mb = MB()
    mb.box((0, 0, 0), (0.05, 0.26, 0.04), "M_Paint_Blue", bevel=0.004)
    for y in (-0.12, 0.12):
        mb.cyl((-0.035, y, 0), (0.035, y, 0), 0.009, "M_Steel", seg=6)
    return mb


@model("Racks", lod=0.4)
def SM_Shelf_Metal():
    """Light duty archive shelving 1.0 x 0.5 x 2.4 m, shelves at 0.1 + 0.4 n."""
    mb = MB()
    mat = "M_Paint_Gray"
    w, d, h = 1.0, 0.5, 2.4
    for x in (-w / 2 + 0.02, w / 2 - 0.02):
        for y in (-d / 2 + 0.02, d / 2 - 0.02):
            mb.box((x, y, h / 2), (0.035, 0.035, h), mat, bevel=0.003)
            mb.box((x, y, 0.005), (0.05, 0.05, 0.01), "M_Plastic_Black")
    for k in range(6):
        z = 0.1 + k * 0.4
        mb.box((0, 0, z - 0.012), (w - 0.01, d - 0.01, 0.024), mat, bevel=0.004)
        mb.box((0, -d / 2 + 0.005, z - 0.03), (w - 0.01, 0.01, 0.04), mat)
    # back X brace
    mb.beam((-w / 2 + 0.03, d / 2 - 0.02, 0.15), (w / 2 - 0.03, d / 2 - 0.02, h - 0.1), 0.01, 0.02, mat, up=(0, 1, 0))
    mb.beam((w / 2 - 0.03, d / 2 - 0.02, 0.15), (-w / 2 + 0.03, d / 2 - 0.02, h - 0.1), 0.01, 0.02, mat, up=(0, 1, 0))
    return mb


@model("Racks", lod=0.4)
def SM_Shelf_Wood():
    """Old wooden shelving 2.0 x 0.6 x 2.2 m, shelves at 0.15, 0.7, 1.25, 1.8."""
    mb = MB()
    mat = "M_Wood_Dark"
    w, d, h = 2.0, 0.6, 2.2
    for x in (-w / 2 + 0.04, 0, w / 2 - 0.04):
        for y in (-d / 2 + 0.04, d / 2 - 0.04):
            mb.box((x, y, h / 2), (0.07, 0.07, h), mat, bevel=0.006, uvs=0.5)
    for z in (0.15, 0.7, 1.25, 1.8):
        for k in range(3):
            y = -d / 2 + 0.1 + k * 0.2
            mb.box((0, y, z - 0.012), (w, 0.18, 0.024), mat, bevel=0.003, uvs=0.5)
        for y in (-d / 2 + 0.04, d / 2 - 0.04):
            mb.box((0, y, z - 0.05), (w, 0.03, 0.05), mat, uvs=0.5)
    mb.box((0, 0, h - 0.01), (w + 0.04, d + 0.04, 0.025), mat, bevel=0.005, uvs=0.5)
    mb.beam((-w / 2 + 0.05, d / 2 - 0.02, 0.2), (0, d / 2 - 0.02, h - 0.1), 0.02, 0.05, mat, up=(0, 1, 0))
    mb.beam((w / 2 - 0.05, d / 2 - 0.02, 0.2), (0, d / 2 - 0.02, h - 0.1), 0.02, 0.05, mat, up=(0, 1, 0))
    return mb


# ---------------------------------------------------------------------------------------
# Cartons & boxes – pivot bottom centre
# ---------------------------------------------------------------------------------------
def carton(w, d, h, mat, seam=True):
    def build():
        mb = MB()
        mb.box((0, 0, h / 2), (w, d, h), mat, bevel=min(0.008, h * 0.05), uv="fill")
        if seam:
            # flap seam groove on the top + tape bulge
            mb.box((0, 0, h + 0.0008), (w * 0.995, 0.004, 0.0016), "M_Cardboard_B")
        return mb
    return build


register("SM_Box_S", "Boxes", carton(0.40, 0.30, 0.25, "M_Cardboard_A"))
register("SM_Box_M", "Boxes", carton(0.60, 0.40, 0.40, "M_Cardboard_A"))
register("SM_Box_L", "Boxes", carton(0.80, 0.60, 0.55, "M_Cardboard_B"))
register("SM_Box_Flat", "Boxes", carton(1.00, 0.70, 0.18, "M_Cardboard_A"))
register("SM_Box_Long", "Boxes", carton(1.20, 0.30, 0.30, "M_Cardboard_B"))
register("SM_Box_Cube", "Boxes", carton(0.50, 0.50, 0.50, "M_Cardboard_B"))
register("SM_Box_Elec", "Boxes", carton(0.50, 0.35, 0.30, "M_Cardboard_Elec", seam=False))


@model("Boxes")
def SM_Box_Archive():
    mb = MB()
    w, d, h = 0.40, 0.32, 0.26
    mb.box((0, 0, (h - 0.04) / 2), (w - 0.006, d - 0.006, h - 0.04), "M_ArchiveBox", bevel=0.003, uv="fill")
    mb.box((0, 0, h - 0.03), (w, d, 0.06), "M_ArchiveBox", bevel=0.004, uv="fill")
    mb.box((0, -d / 2 + 0.001, h * 0.45), (0.1, 0.004, 0.035), "M_Paint_Black")
    return mb


def _plank_panel(mb, axis, fixed, a0, a1, b0, b1, t, board, gap, mat, horizontal=True):
    """Boards on a plane. axis 'y': plane y=fixed spanning x a0..a1, z b0..b1. axis 'x': plane x=fixed spanning y, z.
    axis 'z': plane z=fixed spanning x a0..a1, y b0..b1."""
    n = max(1, int(round((b1 - b0 + gap) / (board + gap))))
    bh = (b1 - b0 - gap * (n - 1)) / n
    for i in range(n):
        lo = b0 + i * (bh + gap)
        c = lo + bh / 2
        if axis == "y":
            mb.box(((a0 + a1) / 2, fixed, c), (a1 - a0, t, bh), mat, bevel=0.003, uvs=0.5)
        elif axis == "x":
            mb.box((fixed, (a0 + a1) / 2, c), (t, a1 - a0, bh), mat, bevel=0.003, uvs=0.5)
        else:
            mb.box(((a0 + a1) / 2, c, fixed), (a1 - a0, bh, t), mat, bevel=0.003, uvs=0.5)


def crate(w, d, h, mat="M_Wood_Crate"):
    def build():
        mb = MB()
        t = 0.02
        sk = 0.08
        for y in (-d / 2 + 0.1, d / 2 - 0.1):
            mb.box((0, y, sk / 2), (w, 0.08, sk), mat, bevel=0.004, uvs=0.5)
        z0, z1 = sk, h
        mb.box((0, 0, (z0 + z1) / 2), (w - 0.05, d - 0.05, z1 - z0 - 0.03), "M_Wood_Dark")  # inner shadow volume
        _plank_panel(mb, "y", -d / 2 + t / 2, -w / 2, w / 2, z0, z1 - t, t, 0.14, 0.012, mat)
        _plank_panel(mb, "y", d / 2 - t / 2, -w / 2, w / 2, z0, z1 - t, t, 0.14, 0.012, mat)
        _plank_panel(mb, "x", -w / 2 + t / 2, -d / 2 + t, d / 2 - t, z0, z1 - t, t, 0.14, 0.012, mat)
        _plank_panel(mb, "x", w / 2 - t / 2, -d / 2 + t, d / 2 - t, z0, z1 - t, t, 0.14, 0.012, mat)
        _plank_panel(mb, "z", z1 - t / 2, -w / 2, w / 2, -d / 2, d / 2, t, 0.14, 0.01, mat)
        # battens
        bt, bw = 0.022, 0.07
        for sy in (-1, 1):
            y = sy * (d / 2 + bt / 2)
            for x in (-w / 2 + bw / 2, w / 2 - bw / 2):
                mb.box((x, y, (z0 + z1) / 2), (bw, bt, z1 - z0), mat, bevel=0.004, uvs=0.5)
            mb.box((0, y, z0 + bw / 2), (w, bt, bw), mat, bevel=0.004, uvs=0.5)
            mb.box((0, y, z1 - bw / 2), (w, bt, bw), mat, bevel=0.004, uvs=0.5)
            mb.beam((-w / 2 + bw, y, z0 + bw), (w / 2 - bw, y, z1 - bw), bt, bw, mat, up=(0, 1, 0), uvs=0.5)
        # stencil marking
        mb.box((w * 0.18, -d / 2 - bt - 0.001, (z0 + z1) / 2), (w * 0.3, 0.001, 0.08), "M_Paint_Black")
        return mb
    return build


register("SM_Crate_Wood", "Boxes", crate(1.0, 0.8, 0.7), lod=0.35)
register("SM_Crate_Long", "Boxes", crate(2.0, 0.6, 0.6), lod=0.35)
register("SM_Crate_Small", "Boxes", crate(0.6, 0.5, 0.45), lod=0.35)


def _tapered_shell(mb, bw, bd, tw, td, h, t, mat, floor=0.02):
    bm = mb.bm
    start = mb._mark()
    o_b = [(-bw / 2, -bd / 2, 0), (bw / 2, -bd / 2, 0), (bw / 2, bd / 2, 0), (-bw / 2, bd / 2, 0)]
    o_t = [(-tw / 2, -td / 2, h), (tw / 2, -td / 2, h), (tw / 2, td / 2, h), (-tw / 2, td / 2, h)]
    i_b = [(-bw / 2 + t, -bd / 2 + t, floor), (bw / 2 - t, -bd / 2 + t, floor), (bw / 2 - t, bd / 2 - t, floor), (-bw / 2 + t, bd / 2 - t, floor)]
    i_t = [(-tw / 2 + t, -td / 2 + t, h), (tw / 2 - t, -td / 2 + t, h), (tw / 2 - t, td / 2 - t, h), (-tw / 2 + t, td / 2 - t, h)]
    V = lambda pts: [bm.verts.new(p) for p in pts]
    ob, ot, ib, it = V(o_b), V(o_t), V(i_b), V(i_t)
    bm.faces.new(list(reversed(ob)))
    bm.faces.new(ib)
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((ob[i], ob[j], ot[j], ot[i]))
        bm.faces.new((ib[j], ib[i], it[i], it[j]))
        bm.faces.new((ot[i], ot[j], it[j], it[i]))
    bm.normal_update()
    mb._finish(mb._new_faces(start), mat, "box", 1.0)


@model("Boxes")
def SM_Bin_Plastic():
    mb = MB()
    mat = "M_Plastic_Blue"
    _tapered_shell(mb, 0.54, 0.35, 0.6, 0.4, 0.3, 0.012, mat)
    mb.box((0, 0, 0.29), (0.63, 0.43, 0.02), mat, bevel=0.004)  # rim
    for x in (-0.18, 0, 0.18):
        for s in (-1, 1):
            mb.box((x, s * 0.195, 0.15), (0.02, 0.012, 0.26), mat)
    mb.box((0, -0.2, 0.22), (0.12, 0.012, 0.04), "M_Plastic_Black")  # handle recess
    mb.box((0, -0.207, 0.12), (0.14, 0.002, 0.07), "M_Paint_White")  # label
    return mb


# ---------------------------------------------------------------------------------------
# Pallets & loads
# ---------------------------------------------------------------------------------------
def pallet(mb, ox=0.0, oy=0.0, oz=0.0, rz=0.0, mat="M_Wood_Pallet"):
    R = rot_z(rz)
    O = Vector((ox, oy, oz))

    def b(c, s):
        cc = R @ Vector(c) + O
        mb.box(tuple(cc), s, mat, bevel=0.003, uvs=0.6, rot=R)
    ys = (-0.3275, 0.0, 0.3275)
    for y, wy in ((-0.3275, 0.145), (-0.17, 0.1), (0.0, 0.145), (0.17, 0.1), (0.3275, 0.145)):
        b((0, y, 0.133), (1.2, wy, 0.022))
    for x in (-0.5275, 0.0, 0.5275):
        b((x, 0, 0.111), (0.145, 0.8, 0.022))
        for y in ys:
            b((x, y, 0.061), (0.145, 0.1 if y == 0 else 0.145, 0.078))
    for y in ys:
        b((0, y, 0.011), (1.2, 0.1 if y == 0 else 0.145, 0.022))
    # EPAL stamp on the middle block
    mb.box(tuple(R @ Vector((0, -0.4005, 0.061)) + O), (0.1, 0.001, 0.05), "M_Paint_Black", rot=R)


@model("Pallets", lod=0.3)
def SM_Pallet_Euro():
    mb = MB()
    pallet(mb)
    return mb


@model("Pallets", lod=0.3)
def SM_Pallet_Stack():
    mb = MB()
    rnd = random.Random(4)
    for i in range(7):
        pallet(mb, rnd.uniform(-0.03, 0.03), rnd.uniform(-0.03, 0.03), i * 0.144, rnd.uniform(-3, 3))
    return mb


@model("Pallets", lod=0.3)
def SM_PalletLoad_Wrapped():
    mb = MB()
    pallet(mb)
    h = 1.15
    mb.box((0, 0, 0.144 + h / 2), (1.2, 0.8, h), "M_Wrap", bevel=0.035, uvs=0.8)
    mb.box((0, 0, 0.144 + h + 0.004), (1.17, 0.77, 0.01), "M_Cardboard_B", uv="fill")
    for x in (-0.35, 0.35):  # straps
        mb.box((x, 0, 0.144 + h / 2), (0.02, 0.81, h + 0.02), "M_Plastic_Black")
    return mb


@model("Pallets", lod=0.3)
def SM_PalletLoad_Boxes():
    mb = MB()
    pallet(mb)
    rnd = random.Random(9)
    z = 0.144
    for layer in range(3):
        for ix in (-0.3, 0.3):
            for iy in (-0.2, 0.2):
                if layer == 2 and rnd.random() < 0.3:
                    continue
                rz = rnd.uniform(-4, 4)
                cx, cy = ix + rnd.uniform(-0.015, 0.015), iy + rnd.uniform(-0.015, 0.015)
                mb.box((cx, cy, z + 0.2), (0.59, 0.39, 0.4), rnd.choice(["M_Cardboard_A", "M_Cardboard_B"]),
                       bevel=0.006, uv="fill", rot=rot_z(rz))
        z += 0.4
    return mb


@model("Pallets", lod=0.3)
def SM_PalletLoad_Drums():
    mb = MB()
    pallet(mb)
    for x in (-0.3, 0.3):
        for y in (-0.2, 0.2):
            _barrel(mb, x, y, 0.144, r=0.19, h=0.62, mat="M_Paint_Blue")
    return mb


@model("Pallets", lod=0.3)
def SM_PalletLoad_Sacks():
    mb = MB()
    pallet(mb)
    rnd = random.Random(2)
    z = 0.144
    for layer in range(5):
        rot = layer % 2 == 1
        for k in range(3):
            if rot:
                c, s = (k * 0.4 - 0.4, 0, z + 0.07), (0.38, 0.78, 0.14)
            else:
                c, s = (0, k * 0.27 - 0.27, z + 0.07), (1.15, 0.25, 0.14)
            mb.box(c, s, "M_Fabric_Cover", bevel=0.05, rot=rot_z(rnd.uniform(-2, 2)))
        z += 0.14
    return mb


def _barrel(mb, x, y, z, r=0.29, h=0.88, mat="M_Paint_Blue"):
    prof = [(0.0, 0.0), (r - 0.01, 0.0), (r, 0.01), (r + 0.004, 0.03), (r, 0.05),
            (r, h * 0.31), (r + 0.012, h * 0.33), (r, h * 0.35),
            (r, h * 0.65), (r + 0.012, h * 0.67), (r, h * 0.69),
            (r, h - 0.05), (r + 0.004, h - 0.03), (r, h - 0.01), (r - 0.012, h - 0.008), (r - 0.012, h - 0.02), (0.0, h - 0.02)]
    mb.lathe(prof, mat, seg=20, center=(x, y, z))
    mb.cyl((x + r * 0.5, y, z + h - 0.02), (x + r * 0.5, y, z + h - 0.005), 0.03, "M_Steel", seg=8)
    mb.cyl((x - r * 0.5, y, z + h - 0.02), (x - r * 0.5, y, z + h - 0.008), 0.018, "M_Steel", seg=8)


@model("Containers", lod=0.4)
def SM_Barrel():
    mb = MB()
    _barrel(mb, 0, 0, 0)
    return mb


@model("Containers", lod=0.4)
def SM_Container_Mesh():
    """Gitterbox 1.24 x 0.835 x 0.97"""
    mb = MB()
    w, d, h = 1.24, 0.835, 0.97
    fm = "M_Steel_Dark"
    for x in (-w / 2 + 0.02, w / 2 - 0.02):
        for y in (-d / 2 + 0.02, d / 2 - 0.02):
            mb.box((x, y, h / 2), (0.04, 0.04, h), fm, bevel=0.004)
            mb.box((x, y, 0.06), (0.12, 0.1, 0.12), fm, bevel=0.006)
    mb.box((0, 0, 0.13), (w, d, 0.02), "M_Steel")
    for z in (0.14, h - 0.015):
        mb.box((0, -d / 2 + 0.015, z), (w, 0.03, 0.03), fm)
        mb.box((0, d / 2 - 0.015, z), (w, 0.03, 0.03), fm)
        mb.box((-w / 2 + 0.015, 0, z), (0.03, d, 0.03), fm)
        mb.box((w / 2 - 0.015, 0, z), (0.03, d, 0.03), fm)
    mb.box((0, -d / 2 + 0.015, 0.55), (w, 0.03, 0.03), fm)  # front flap hinge
    z0, z1 = 0.15, h - 0.03
    for (p0, p1, p2, p3) in (
        ((-w / 2, -d / 2, z0), (w / 2, -d / 2, z0), (w / 2, -d / 2, z1), (-w / 2, -d / 2, z1)),
        ((w / 2, d / 2, z0), (-w / 2, d / 2, z0), (-w / 2, d / 2, z1), (w / 2, d / 2, z1)),
        ((-w / 2, d / 2, z0), (-w / 2, -d / 2, z0), (-w / 2, -d / 2, z1), (-w / 2, d / 2, z1)),
        ((w / 2, -d / 2, z0), (w / 2, d / 2, z0), (w / 2, d / 2, z1), (w / 2, -d / 2, z1)),
    ):
        mb.quad([p0, p1, p2, p3], "M_WireMesh", uvs=4.0)
        mb.quad([p3, p2, p1, p0], "M_WireMesh", uvs=4.0)
    return mb


@model("Containers", lod=0.4)
def SM_Container_Steel():
    """Stackable steel box pallet with ribbed sides."""
    mb = MB()
    w, d, h = 1.2, 0.8, 0.8
    m = "M_Paint_Gray"
    mb.box((0, 0, 0.1 + (h - 0.1) / 2), (w, d, h - 0.1), m, bevel=0.01)
    mb.box((0, 0, h - 0.005), (w - 0.06, d - 0.06, 0.012), "M_Steel_Dark")  # open top hint
    for x in [(-0.5 + i * 0.2) for i in range(6)]:
        for s in (-1, 1):
            mb.box((x, s * (d / 2 + 0.01), 0.45), (0.04, 0.02, 0.65), m, bevel=0.004)
    for x in (-w / 2 + 0.07, w / 2 - 0.07):
        for y in (-d / 2 + 0.07, d / 2 - 0.07):
            mb.box((x, y, 0.05), (0.12, 0.12, 0.1), "M_Steel_Dark", bevel=0.008)
    mb.box((0, -d / 2 - 0.021, 0.6), (0.3, 0.002, 0.12), "M_Paint_White")
    return mb


@model("Containers", lod=0.35)
def SM_IBC_Tank():
    mb = MB()
    w, d = 1.2, 1.0
    mb.box((0, 0, 0.07), (w, d, 0.14), "M_Steel_Dark", bevel=0.01)
    mb.box((0, 0, 0.16 + 0.45), (w - 0.08, d - 0.08, 0.9), "M_Plastic_White", bevel=0.06)
    mb.cyl((0, 0, 1.06), (0, 0, 1.11), 0.1, "M_Plastic_Black", seg=12)
    mb.cyl((0, -d / 2 + 0.02, 0.24), (0, -d / 2 - 0.08, 0.24), 0.04, "M_Plastic_Black", seg=10)
    cage = "M_Steel"
    for x in [-w / 2 + 0.02 + i * (w - 0.04) / 6 for i in range(7)]:
        for y in (-d / 2 + 0.02, d / 2 - 0.02):
            mb.cyl((x, y, 0.14), (x, y, 1.12), 0.01, cage, seg=6, caps=False)
    for y in [-d / 2 + 0.02 + i * (d - 0.04) / 5 for i in range(6)]:
        for x in (-w / 2 + 0.02, w / 2 - 0.02):
            mb.cyl((x, y, 0.14), (x, y, 1.12), 0.01, cage, seg=6, caps=False)
    for z in (0.4, 0.75, 1.12):
        for y in (-d / 2 + 0.02, d / 2 - 0.02):
            mb.cyl((-w / 2 + 0.02, y, z), (w / 2 - 0.02, y, z), 0.011, cage, seg=6, caps=False)
        for x in (-w / 2 + 0.02, w / 2 - 0.02):
            mb.cyl((x, -d / 2 + 0.02, z), (x, d / 2 - 0.02, z), 0.011, cage, seg=6, caps=False)
    return mb


def _draped(mb, w, d, h, flare, seed, mat="M_Fabric_Cover"):
    """Dust sheet draped over furniture: rings around a rounded rect with folds."""
    rnd = random.Random(seed)
    bm = mb.bm
    start = mb._mark()
    rings = []
    nz, nper = 14, 40
    phase = [rnd.uniform(0, math.tau) for _ in range(4)]
    for k in range(nz + 1):
        t = k / nz
        z = t * h
        grow = flare * (1 - t) ** 2.2
        a, b = w / 2 + grow, d / 2 + grow
        ring = []
        for i in range(nper):
            ang = i / nper * math.tau
            c, s = math.cos(ang), math.sin(ang)
            # superellipse (boxy)
            px = a * math.copysign(abs(c) ** 0.25, c)
            py = b * math.copysign(abs(s) ** 0.25, s)
            fold = (math.sin(ang * 7 + phase[0]) * 0.6 + math.sin(ang * 13 + phase[1]) * 0.4) * 0.025 * (1 - t) ** 1.5
            px += c * fold
            py += s * fold
            zz = z + (math.sin(ang * 5 + phase[2]) * 0.03 * (1 - t) if k == 0 else 0)
            ring.append(bm.verts.new((px, py, max(zz, 0))))
        rings.append(ring)
    top = bm.verts.new((0, 0, h + 0.03))
    for k in range(nz):
        for i in range(nper):
            j = (i + 1) % nper
            bm.faces.new((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]))
    for i in range(nper):
        j = (i + 1) % nper
        bm.faces.new((rings[-1][i], rings[-1][j], top))
    bm.normal_update()
    faces = mb._new_faces(start)
    mb._finish(faces, mat, "box", 1.0, smooth=True)


@model("Containers", lod=0.4)
def SM_Furniture_Covered_Tall():
    mb = MB()
    _draped(mb, 1.0, 0.55, 1.9, 0.12, 1)
    return mb


@model("Containers", lod=0.4)
def SM_Furniture_Covered_Low():
    mb = MB()
    _draped(mb, 1.5, 0.9, 0.85, 0.2, 2)
    return mb


@model("Containers", lod=0.4)
def SM_Furniture_Covered_Chair():
    mb = MB()
    _draped(mb, 0.8, 0.8, 1.05, 0.15, 3)
    return mb
