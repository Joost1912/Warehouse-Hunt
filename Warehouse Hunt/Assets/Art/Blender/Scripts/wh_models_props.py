"""Interior props: conveyors, vehicles, carts, office furniture, barriers, signage."""
import math
import random
from mathutils import Vector

from wh_lib import MB, wheel, rot_z, rot_x, rot_y, c_channel
from wh_registry import model, register


# ---------------------------------------------------------------------------------------
# Conveyors (3 m section along X, 0.8 m wide, belt height 0.85 m)
# ---------------------------------------------------------------------------------------
def _conveyor_frame(mb, L=3.0, W=0.8, top=0.85, legs=True, leg_h=None):
    fm = "M_Paint_Gray"
    for s in (-1, 1):
        y = s * (W / 2 + 0.03)
        mb.box((0, y, top - 0.06), (L, 0.04, 0.16), fm, bevel=0.004)
        mb.box((0, y + s * 0.02, top + 0.03), (L, 0.01, 0.06), "M_Paint_Yellow")
    if legs:
        for x in (-L / 2 + 0.25, L / 2 - 0.25):
            for s in (-1, 1):
                y = s * (W / 2 + 0.02)
                mb.box((x, y, (top - 0.14) / 2), (0.06, 0.06, top - 0.14), fm, bevel=0.004)
                mb.box((x, y, 0.01), (0.14, 0.14, 0.02), "M_Steel_Dark")
            mb.box((x, 0, 0.3), (0.04, W, 0.04), fm)
            mb.beam((x, -W / 2, 0.3), (x, W / 2, top - 0.16), 0.03, 0.03, fm, up=(1, 0, 0))


@model("Props", lod=0.25)
def SM_Conveyor_Roller():
    mb = MB()
    L, W, top = 3.0, 0.8, 0.85
    _conveyor_frame(mb, L, W, top)
    n = 25
    for i in range(n):
        x = -L / 2 + 0.06 + i * (L - 0.12) / (n - 1)
        mb.cyl((x, -W / 2, top - 0.03), (x, W / 2, top - 0.03), 0.03, "M_Steel", seg=8)
    return mb


@model("Props", lod=0.3)
def SM_Conveyor_Belt():
    mb = MB()
    L, W, top = 3.0, 0.8, 0.85
    _conveyor_frame(mb, L, W, top)
    mb.box((0, 0, top - 0.02), (L - 0.1, W - 0.02, 0.02), "M_Rubber", uvs=0.5)
    mb.box((0, 0, top - 0.14), (L - 0.1, W - 0.02, 0.02), "M_Rubber", uvs=0.5)
    mb.box((0.6, W / 2 + 0.25, top - 0.35), (0.35, 0.3, 0.3), "M_Paint_Blue", bevel=0.02)  # motor
    mb.cyl((0.6, W / 2 + 0.05, top - 0.35), (0.6, W / 2 + 0.1, top - 0.35), 0.08, "M_Steel_Dark")
    return mb


@model("Props", lod=0.4)
def SM_Conveyor_Support_Tall():
    """Support stand for an elevated conveyor: top at 3.0 m."""
    mb = MB()
    h, W = 3.0, 0.9
    for s in (-1, 1):
        y = s * W / 2
        mb.box((0, y, h / 2), (0.08, 0.08, h), "M_Paint_Gray", bevel=0.006)
        mb.box((0, y, 0.01), (0.25, 0.25, 0.02), "M_Steel_Dark")
    for z in (0.8, 1.9, h - 0.05):
        mb.box((0, 0, z), (0.06, W, 0.06), "M_Paint_Gray")
    mb.beam((0, -W / 2, 0.8), (0, W / 2, 1.9), 0.04, 0.04, "M_Paint_Gray", up=(1, 0, 0))
    return mb


@model("Props", lod=0.3)
def SM_Conveyor_Elevated():
    """3 m conveyor section without legs (belt top at 0.2 m above pivot) incl. safety net."""
    mb = MB()
    L, W = 3.0, 0.8
    _conveyor_frame(mb, L, W, 0.2, legs=False)
    mb.box((0, 0, 0.18), (L - 0.1, W - 0.02, 0.02), "M_Rubber", uvs=0.5)
    mb.quad([(-L / 2, -W / 2 - 0.1, -0.1), (L / 2, -W / 2 - 0.1, -0.1), (L / 2, W / 2 + 0.1, -0.1), (-L / 2, W / 2 + 0.1, -0.1)], "M_WireMesh", uvs=4)
    mb.quad([(-L / 2, W / 2 + 0.1, -0.11), (L / 2, W / 2 + 0.1, -0.11), (L / 2, -W / 2 - 0.1, -0.11), (-L / 2, -W / 2 - 0.1, -0.11)], "M_WireMesh", uvs=4)
    for s in (-1, 1):
        mb.box((0, s * (W / 2 + 0.1), -0.1), (L, 0.02, 0.02), "M_Paint_Gray")
    return mb


# ---------------------------------------------------------------------------------------
# Vehicles & carts (front faces -Y)
# ---------------------------------------------------------------------------------------
@model("Vehicles", lod=0.3)
def SM_Forklift():
    mb = MB()
    body = "M_Vehicle_Yellow"
    blk = "M_Paint_Black"
    # chassis & counterweight
    mb.box((0, 0.35, 0.55), (1.1, 1.9, 0.6), body, bevel=0.04)
    mb.box((0, 1.25, 0.8), (1.12, 0.55, 0.95), body, bevel=0.12)
    mb.box((0, 0.65, 0.95), (1.0, 0.9, 0.2), body, bevel=0.05)  # hood
    mb.box((0, -0.45, 0.9), (1.0, 0.35, 0.1), blk)  # floor plate
    # seat & controls
    mb.box((0, 0.45, 1.2), (0.5, 0.45, 0.12), "M_Leather", bevel=0.04)
    mb.box((0, 0.68, 1.45), (0.5, 0.1, 0.5), "M_Leather", bevel=0.04, rot=rot_x(-10))
    mb.cyl((0, -0.2, 1.05), (0, -0.05, 1.45), 0.03, blk, seg=8)
    mb.lathe([(0.17, 1.47), (0.19, 1.49), (0.17, 1.51), (0.15, 1.49), (0.17, 1.47)], blk, seg=16, center=(0, -0.03, 0))
    for k, x in enumerate((-0.15, -0.08, -0.01)):
        mb.cyl((x, -0.25, 1.0), (x, -0.32, 1.25), 0.008, blk, seg=6)
        mb.cyl((x, -0.32, 1.25), (x, -0.32, 1.29), 0.02, "M_Paint_Red", seg=6)
    # overhead guard
    for x in (-0.48, 0.48):
        mb.beam((x, -0.4, 0.85), (x, -0.25, 2.15), 0.06, 0.06, blk)
        mb.beam((x, 1.1, 1.2), (x, 1.0, 2.15), 0.06, 0.06, blk)
    mb.box((0, 0.35, 2.15), (1.02, 1.5, 0.05), blk)
    for k in range(6):
        mb.box((0, -0.3 + k * 0.26, 2.19), (1.0, 0.04, 0.04), blk)
    # mast
    for x in (-0.35, 0.35):
        mb.box((x, -0.78, 1.25), (0.1, 0.14, 2.4), "M_Steel_Dark", bevel=0.01)
        mb.box((x * 0.85, -0.86, 1.4), (0.08, 0.1, 2.3), "M_Steel_Dark")
    mb.box((0, -0.78, 2.4), (0.8, 0.12, 0.1), "M_Steel_Dark")
    mb.cyl((0, -0.7, 0.5), (0, -0.7, 2.2), 0.05, "M_Chrome", seg=10)
    # carriage, backrest & forks
    mb.box((0, -0.95, 0.35), (1.0, 0.06, 0.35), "M_Steel_Dark")
    for k in range(5):
        mb.box((-0.4 + k * 0.2, -0.96, 0.95), (0.04, 0.04, 0.9), "M_Steel_Dark")
    mb.box((0, -0.96, 1.38), (1.0, 0.05, 0.05), "M_Steel_Dark")
    for x in (-0.3, 0.3):
        mb.box((x, -1.0, 0.35), (0.12, 0.05, 0.5), "M_Steel_Dark")
        mb.box((x, -1.6, 0.12), (0.12, 1.15, 0.045), "M_Steel_Dark", bevel=0.005)
    # wheels
    for x in (-0.48, 0.48):
        wheel(mb, (x, -0.45, 0.33), 0.33, 0.24)
        wheel(mb, (x, 1.15, 0.26), 0.26, 0.2)
    # lights, beacon
    mb.box((0.45, -0.3, 2.05), (0.1, 0.06, 0.08), "M_Lamp_Off")
    mb.box((-0.45, -0.3, 2.05), (0.1, 0.06, 0.08), "M_Lamp_Off")
    mb.cyl((0, 1.0, 2.2), (0, 1.0, 2.32), 0.06, "M_Plastic_Red", seg=10)
    mb.box((0, 1.53, 0.9), (0.4, 0.01, 0.12), blk)
    return mb


@model("Vehicles", lod=0.35)
def SM_PalletJack():
    mb = MB()
    m = "M_Paint_Red"
    for x in (-0.28, 0.28):
        mb.box((x, -0.55, 0.06), (0.16, 1.15, 0.06), m, bevel=0.01)
        wheel(mb, (x, -1.05, 0.04), 0.04, 0.07, tire="M_Plastic_Gray")
    mb.box((0, 0.1, 0.18), (0.72, 0.25, 0.25), m, bevel=0.02)
    mb.cyl((0, 0.1, 0.3), (0, 0.1, 0.55), 0.06, "M_Chrome", seg=10)
    wheel(mb, (0, 0.15, 0.1), 0.1, 0.1, tire="M_Rubber")
    mb.beam((0, 0.1, 0.55), (0, 0.5, 1.25), 0.04, 0.04, m)
    mb.box((0, 0.52, 1.28), (0.3, 0.05, 0.05), "M_Plastic_Black", bevel=0.01)
    return mb


@model("Vehicles", lod=0.35)
def SM_Cart_Platform():
    mb = MB()
    mb.box((0, 0, 0.22), (0.8, 1.2, 0.04), "M_Wood_Dark", bevel=0.005)
    mb.box((0, 0, 0.19), (0.82, 1.22, 0.03), "M_Paint_Blue")
    for x in (-0.33, 0.33):
        for y in (-0.5, 0.5):
            mb.box((x, y, 0.16), (0.06, 0.06, 0.03), "M_Steel_Dark")
            wheel(mb, (x, y, 0.08), 0.08, 0.04, axis="x", tire="M_Rubber")
    for x in (-0.35, 0.35):
        mb.cyl((x, 0.6, 0.24), (x, 0.6, 1.0), 0.015, "M_Paint_Blue", seg=8)
    mb.cyl((-0.35, 0.6, 1.0), (0.35, 0.6, 1.0), 0.015, "M_Paint_Blue", seg=8)
    return mb


@model("Vehicles", lod=0.35)
def SM_Cart_Shelf():
    mb = MB()
    for z in (0.25, 0.65, 1.05):
        mb.box((0, 0, z), (0.6, 1.0, 0.03), "M_Paint_Gray", bevel=0.005)
        mb.box((0, -0.5, z + 0.03), (0.6, 0.01, 0.05), "M_Paint_Gray")
        mb.box((0, 0.5, z + 0.03), (0.6, 0.01, 0.05), "M_Paint_Gray")
    for x in (-0.28, 0.28):
        for y in (-0.48, 0.48):
            mb.box((x, y, 0.65), (0.03, 0.03, 0.9), "M_Paint_Gray")
            wheel(mb, (x, y, 0.07), 0.07, 0.03, axis="x")
    mb.cyl((-0.28, 0.55, 1.1), (0.28, 0.55, 1.1), 0.015, "M_Plastic_Black", seg=8)
    return mb


# ---------------------------------------------------------------------------------------
# Barriers & fences
# ---------------------------------------------------------------------------------------
@model("Props", lod=0.5)
def SM_Safety_Railing():
    """2 m railing section along X."""
    mb = MB()
    m = "M_Paint_Yellow"
    for x in (-0.95, 0.95):
        mb.box((x, 0, 0.55), (0.08, 0.08, 1.1), m, bevel=0.008)
        mb.box((x, 0, 0.006), (0.18, 0.18, 0.012), "M_Steel_Dark")
    mb.cyl((-1, 0, 1.08), (1, 0, 1.08), 0.03, m, seg=10)
    mb.cyl((-1, 0, 0.6), (1, 0, 0.6), 0.025, m, seg=10)
    mb.box((0, 0, 0.08), (2.0, 0.02, 0.15), "M_Hazard", uvs=2)
    return mb


@model("Props")
def SM_Bollard():
    mb = MB()
    mb.cyl((0, 0, 0), (0, 0, 1.2), 0.08, "M_Paint_Yellow", seg=14)
    mb.cyl((0, 0, 0.95), (0, 0, 1.05), 0.082, "M_Paint_Black", seg=14)
    mb.cyl((0, 0, 0.75), (0, 0, 0.85), 0.082, "M_Paint_Black", seg=14)
    mb.lathe([(0.08, 1.2), (0.06, 1.24), (0.0, 1.25)], "M_Paint_Yellow", seg=14)
    return mb


@model("Props", lod=0.5)
def SM_Fence_Cage():
    """Mesh partition 2.5 m wide x 3 m tall, along X."""
    mb = MB()
    w, h = 2.5, 3.0
    fm = "M_Paint_Black"
    mb.box((-w / 2 + 0.025, 0, h / 2), (0.05, 0.05, h), fm)
    mb.box((-w / 2 + 0.025, 0, 0.005), (0.15, 0.15, 0.01), "M_Steel_Dark")
    for z in (0.15, h - 0.02):
        mb.box((0, 0, z), (w, 0.03, 0.03), fm)
    mb.box((0, 0, 0.08), (w, 0.03, 0.15), fm)
    z0, z1 = 0.16, h - 0.04
    mb.quad([(-w / 2, 0, z0), (w / 2, 0, z0), (w / 2, 0, z1), (-w / 2, 0, z1)], "M_WireMesh", uvs=3)
    mb.quad([(w / 2, 0.001, z0), (-w / 2, 0.001, z0), (-w / 2, 0.001, z1), (w / 2, 0.001, z1)], "M_WireMesh", uvs=3)
    return mb


@model("Props", lod=0.5)
def SM_Fence_Cage_Gate():
    mb = MB()
    w, h = 2.5, 3.0
    fm = "M_Paint_Black"
    for x in (-w / 2 + 0.025, w / 2 - 0.025):
        mb.box((x, 0, h / 2), (0.05, 0.05, h), fm)
    mb.box((0, 0, h - 0.02), (w, 0.04, 0.04), fm)
    mb.box((0, 0, 0.1), (w - 0.1, 0.04, 0.04), fm)
    mb.box((0, 0, 1.1), (w - 0.1, 0.04, 0.04), fm)
    mb.quad([(-w / 2 + 0.05, 0, 0.12), (w / 2 - 0.05, 0, 0.12), (w / 2 - 0.05, 0, h - 0.04), (-w / 2 + 0.05, 0, h - 0.04)], "M_WireMesh", uvs=3)
    mb.quad([(w / 2 - 0.05, 0.001, 0.12), (-w / 2 + 0.05, 0.001, 0.12), (-w / 2 + 0.05, 0.001, h - 0.04), (w / 2 - 0.05, 0.001, h - 0.04)], "M_WireMesh", uvs=3)
    # padlock & chain
    mb.box((0.0, -0.06, 1.15), (0.07, 0.03, 0.08), "M_Chrome", bevel=0.008)
    mb.lathe([(0.025, 1.19), (0.028, 1.22), (0.025, 1.25)], "M_Chrome", seg=8, center=(0, -0.06, 0))
    for k in range(6):
        mb.box((-0.15 + k * 0.06, -0.04, 1.12 + (k % 2) * 0.01), (0.05, 0.012, 0.025), "M_Steel")
    # warning plate
    mb.box((0.6, -0.03, 1.7), (0.5, 0.005, 0.35), "M_Paint_White")
    mb.box((0.6, -0.034, 1.82), (0.5, 0.002, 0.1), "M_Paint_Red")
    mb.text("ZUTRITT", 0.07, "M_Paint_Black", center=(0.6, -0.036, 1.69), depth=0.002)
    mb.text("VERBOTEN", 0.07, "M_Paint_Black", center=(0.6, -0.036, 1.6), depth=0.002)
    return mb


# ---------------------------------------------------------------------------------------
# Office building blocks (2.5 m modules, 3.2 m high, 0.12 thick, along X, front -Y)
# ---------------------------------------------------------------------------------------
OW, OH, OT = 2.5, 3.2, 0.12


def _office_trim(mb):
    mb.box((0, 0, 0.05), (OW, OT + 0.02, 0.1), "M_Paint_Gray")
    mb.box((0, 0, OH - 0.03), (OW, OT + 0.04, 0.06), "M_Paint_Gray")


@model("Office")
def SM_Office_Wall():
    mb = MB()
    mb.box((0, 0, OH / 2), (OW, OT, OH), "M_Paint_White", bevel=0.003, uvs=0.5)
    _office_trim(mb)
    return mb


@model("Office")
def SM_Office_Wall_Window():
    mb = MB()
    mb.box((0, 0, 0.5), (OW, OT, 1.0), "M_Paint_White", uvs=0.5)
    mb.box((0, 0, 2.8), (OW, OT, 0.8), "M_Paint_White", uvs=0.5)
    for x in (-OW / 2 + 0.03, 0, OW / 2 - 0.03):
        mb.box((x, 0, 1.7), (0.06, OT + 0.02, 1.4), "M_Aluminum")
    mb.box((0, 0, 1.03), (OW, OT + 0.06, 0.06), "M_Aluminum")
    mb.box((0, 0, 2.37), (OW, OT + 0.02, 0.06), "M_Aluminum")
    mb.quad([(-OW / 2, 0, 1.06), (OW / 2, 0, 1.06), (OW / 2, 0, 2.34), (-OW / 2, 0, 2.34)], "M_Glass", uv="fill")
    mb.quad([(OW / 2, 0.001, 1.06), (-OW / 2, 0.001, 1.06), (-OW / 2, 0.001, 2.34), (OW / 2, 0.001, 2.34)], "M_Glass", uv="fill")
    for k in range(9):  # half open venetian blind
        z = 2.3 - k * 0.05
        mb.box((0.62, 0.03, z), (1.15, 0.03, 0.004), "M_Paint_White", rot=rot_x(30))
    _office_trim(mb)
    return mb


@model("Office")
def SM_Office_Wall_Door():
    mb = MB()
    dw, dh = 1.0, 2.1
    side = (OW - dw) / 2
    mb.box((-OW / 2 + side / 2, 0, OH / 2), (side, OT, OH), "M_Paint_White", uvs=0.5)
    mb.box((OW / 2 - side / 2, 0, OH / 2), (side, OT, OH), "M_Paint_White", uvs=0.5)
    mb.box((0, 0, dh + (OH - dh) / 2), (dw, OT, OH - dh), "M_Paint_White", uvs=0.5)
    for x in (-dw / 2, dw / 2):
        mb.box((x, 0, dh / 2), (0.05, OT + 0.03, dh), "M_Paint_Gray")
    mb.box((0, 0, dh), (dw + 0.05, OT + 0.03, 0.05), "M_Paint_Gray")
    # door leaf ajar (hinge at x=-dw/2)
    mb.box((-dw / 2 + 0.47 * math.cos(math.radians(70)), -0.47 * math.sin(math.radians(70)), dh / 2),
           (0.95, 0.04, dh - 0.02), "M_Wood_Dark", rot=rot_z(-70), uvs=0.5)
    _office_trim(mb)
    return mb


@model("Office")
def SM_Office_Ceiling():
    """2.5 x 2.5 suspended ceiling tile grid (underside at z=0) with top face."""
    mb = MB()
    s = OW
    mb.quad([(-s / 2, s / 2, 0), (s / 2, s / 2, 0), (s / 2, -s / 2, 0), (-s / 2, -s / 2, 0)], "M_Liner", uvs=0.8)
    mb.quad([(-s / 2, -s / 2, 0.02), (s / 2, -s / 2, 0.02), (s / 2, s / 2, 0.02), (-s / 2, s / 2, 0.02)], "M_Ceiling", uvs=0.5)
    for k in range(5):
        c = -s / 2 + k * s / 4
        mb.box((c, 0, -0.005), (0.02, s, 0.01), "M_Paint_White")
        mb.box((0, c, -0.005), (s, 0.02, 0.01), "M_Paint_White")
    return mb


@model("Office")
def SM_Office_Floor():
    mb = MB()
    s = OW
    mb.quad([(-s / 2, -s / 2, 0.005), (s / 2, -s / 2, 0.005), (s / 2, s / 2, 0.005), (-s / 2, s / 2, 0.005)], "M_Linoleum", uvs=1)
    return mb


@model("Office", lod=0.4)
def SM_Desk_Office():
    mb = MB()
    w, d, h = 1.6, 0.8, 0.75
    mb.box((0, 0, h - 0.015), (w, d, 0.03), "M_Wood_Dark", bevel=0.004, uvs=0.5)
    mb.box((-w / 2 + 0.02, 0, (h - 0.03) / 2), (0.03, d - 0.05, h - 0.03), "M_Paint_Gray")
    mb.box((w / 2 - 0.23, 0, (h - 0.03) / 2), (0.42, d - 0.05, h - 0.03), "M_Paint_Gray", bevel=0.004)
    for k in range(3):
        z = 0.12 + k * 0.22
        mb.box((w / 2 - 0.23, -d / 2 + 0.02, z + 0.08), (0.4, 0.01, 0.2), "M_Paint_Gray", bevel=0.003)
        mb.box((w / 2 - 0.23, -d / 2 + 0.01, z + 0.15), (0.12, 0.02, 0.015), "M_Chrome")
    mb.box((-0.2, d / 2 - 0.03, 0.45), (1.1, 0.02, 0.5), "M_Paint_Gray")
    return mb


@model("Office", lod=0.35)
def SM_Chair_Office():
    mb = MB()
    for k in range(5):
        a = math.radians(k * 72)
        p = Vector((math.cos(a) * 0.3, math.sin(a) * 0.3, 0.06))
        mb.beam((0, 0, 0.08), p, 0.04, 0.03, "M_Plastic_Black")
        wheel(mb, (p.x, p.y, 0.03), 0.03, 0.025, axis="x", tire="M_Plastic_Black", rim="M_Plastic_Black", seg=8)
    mb.cyl((0, 0, 0.08), (0, 0, 0.42), 0.025, "M_Chrome", seg=10)
    mb.box((0, 0, 0.46), (0.48, 0.46, 0.08), "M_Leather", bevel=0.03)
    mb.box((0, 0.24, 0.8), (0.44, 0.06, 0.55), "M_Leather", bevel=0.03, rot=rot_x(-8))
    mb.beam((0, 0.15, 0.45), (0, 0.24, 0.6), 0.05, 0.02, "M_Plastic_Black")
    for x in (-0.25, 0.25):
        mb.box((x, 0.02, 0.62), (0.05, 0.3, 0.03), "M_Plastic_Black")
        mb.box((x, 0.08, 0.54), (0.03, 0.03, 0.14), "M_Plastic_Black")
    return mb


@model("Office", lod=0.4)
def SM_Cabinet_File():
    mb = MB()
    w, d, h = 0.47, 0.62, 1.32
    mb.box((0, 0, h / 2), (w, d, h), "M_Paint_Gray", bevel=0.006)
    for k in range(4):
        z = 0.05 + k * 0.32
        mb.box((0, -d / 2 - 0.005, z + 0.15), (w - 0.03, 0.01, 0.3), "M_Paint_Gray", bevel=0.003)
        mb.box((0, -d / 2 - 0.02, z + 0.24), (0.15, 0.02, 0.02), "M_Chrome")
        mb.box((0, -d / 2 - 0.011, z + 0.19), (0.08, 0.002, 0.04), "M_Paint_White")
    return mb


@model("Office", lod=0.4)
def SM_Locker():
    mb = MB()
    w, d, h = 0.9, 0.5, 1.85
    mb.box((0, 0, h / 2 + 0.05), (w, d, h), "M_Paint_Blue", bevel=0.005)
    mb.box((0, 0, 0.05), (w - 0.04, d - 0.04, 0.1), "M_Paint_Black")
    for k in range(3):
        x = -w / 3 + k * w / 3
        mb.box((x, -d / 2 - 0.004, h / 2 + 0.05), (w / 3 - 0.015, 0.008, h - 0.03), "M_Paint_Blue", bevel=0.002)
        for v in range(5):
            mb.box((x, -d / 2 - 0.009, h - 0.15 - v * 0.04), (0.18, 0.003, 0.012), "M_Paint_Black")
        mb.box((x + 0.1, -d / 2 - 0.015, h / 2), (0.02, 0.02, 0.1), "M_Chrome")
    return mb


@model("Office", lod=0.4)
def SM_Workbench():
    mb = MB()
    w, d, h = 2.0, 0.75, 0.9
    mb.box((0, 0, h - 0.025), (w, d, 0.05), "M_Wood_Dark", bevel=0.005, uvs=0.5)
    for x in (-w / 2 + 0.05, w / 2 - 0.05):
        for y in (-d / 2 + 0.05, d / 2 - 0.05):
            mb.box((x, y, (h - 0.05) / 2), (0.05, 0.05, h - 0.05), "M_Paint_Gray")
    mb.box((0, 0, 0.2), (w - 0.05, d - 0.05, 0.02), "M_Paint_Gray")
    mb.box((0, d / 2 - 0.02, h + 0.5), (w, 0.02, 1.0), "M_Paint_Gray")  # pegboard
    for k in range(20):
        mb.box((-0.9 + (k % 10) * 0.2, d / 2 - 0.04, h + 0.3 + (k // 10) * 0.4), (0.02, 0.03, 0.15), "M_Steel_Dark")
    mb.box((0.7, -d / 2 + 0.1, h + 0.08), (0.12, 0.2, 0.12), "M_Paint_Blue", bevel=0.01)  # vise
    mb.cyl((0.7, -d / 2 - 0.05, h + 0.06), (0.7, -d / 2 + 0.02, h + 0.06), 0.012, "M_Chrome", seg=6)
    mb.box((-0.5, 0, h + 0.03), (0.4, 0.25, 0.01), "M_Paper")
    return mb


@model("Office", lod=0.4)
def SM_ToolCabinet():
    mb = MB()
    w, d, h = 0.7, 0.45, 1.0
    mb.box((0, 0, 0.1 + h / 2), (w, d, h), "M_Paint_Red", bevel=0.01)
    for k in range(6):
        z = 0.15 + k * 0.155
        mb.box((0, -d / 2 - 0.004, z + 0.07), (w - 0.04, 0.008, 0.14), "M_Paint_Red", bevel=0.002)
        mb.box((0, -d / 2 - 0.012, z + 0.12), (w - 0.12, 0.01, 0.015), "M_Chrome")
    for x in (-w / 2 + 0.06, w / 2 - 0.06):
        for y in (-d / 2 + 0.06, d / 2 - 0.06):
            wheel(mb, (x, y, 0.05), 0.05, 0.03, axis="x")
    mb.box((0, 0, 1.12), (w + 0.02, d + 0.02, 0.03), "M_Rubber")
    return mb


@model("Office", lod=0.4)
def SM_Table():
    mb = MB()
    mb.box((0, 0, 0.73), (1.2, 0.8, 0.03), "M_Paint_White", bevel=0.005)
    for x in (-0.55, 0.55):
        for y in (-0.35, 0.35):
            mb.cyl((x, y, 0), (x, y, 0.72), 0.02, "M_Chrome", seg=8)
    return mb


@model("Office", lod=0.4)
def SM_Chair_Simple():
    mb = MB()
    for x in (-0.2, 0.2):
        for y in (-0.2, 0.2):
            mb.cyl((x, y, 0), (x, y, 0.45), 0.012, "M_Chrome", seg=6)
        mb.cyl((x, 0.2, 0.45), (x, 0.22, 0.85), 0.012, "M_Chrome", seg=6)
    mb.box((0, 0, 0.46), (0.44, 0.44, 0.03), "M_Plastic_Blue", bevel=0.01)
    mb.box((0, 0.22, 0.72), (0.42, 0.03, 0.25), "M_Plastic_Blue", bevel=0.01)
    return mb


@model("Office", lod=0.4)
def SM_Vending_Machine():
    mb = MB()
    w, d, h = 0.9, 0.8, 1.85
    mb.box((0, 0, h / 2), (w, d, h), "M_Paint_Red", bevel=0.02)
    mb.box((-0.1, -d / 2 - 0.005, 1.1), (0.6, 0.01, 1.2), "M_Screen")
    for k in range(5):
        mb.box((-0.1, -d / 2 - 0.012, 0.6 + k * 0.24), (0.6, 0.006, 0.01), "M_Steel_Dark")
    mb.box((0.33, -d / 2 - 0.01, 1.2), (0.14, 0.02, 0.35), "M_Paint_Black")
    mb.box((-0.1, -d / 2 - 0.01, 0.25), (0.6, 0.02, 0.18), "M_Paint_Black")
    return mb


@model("Office")
def SM_Monitor_CRT():
    mb = MB()
    mb.box((0, 0.05, 0.2), (0.4, 0.38, 0.36), "M_Plastic_White", bevel=0.02)
    mb.box((0, 0.27, 0.19), (0.3, 0.1, 0.25), "M_Plastic_White", bevel=0.03)
    mb.box((0, -0.141, 0.21), (0.32, 0.005, 0.25), "M_Plastic_Black")
    mb.box((0, 0, 0.015), (0.25, 0.22, 0.03), "M_Plastic_White")
    mb.box((0, -0.35, 0.015), (0.45, 0.15, 0.03), "M_Plastic_White", bevel=0.005)  # keyboard
    return mb


@model("Office")
def SM_Paper_Stack():
    mb = MB()
    rnd = random.Random(5)
    z = 0
    for i in range(6):
        t = rnd.uniform(0.01, 0.04)
        mb.box((rnd.uniform(-0.02, 0.02), rnd.uniform(-0.02, 0.02), z + t / 2), (0.3, 0.21, t), "M_Paper", rot=rot_z(rnd.uniform(-8, 8)))
        z += t
    mb.box((0.25, 0.05, 0.025), (0.24, 0.32, 0.05), "M_ArchiveBox", uv="fill")
    return mb


@model("Office", lod=0.4)
def SM_Server_Rack():
    mb = MB()
    w, d, h = 0.6, 1.0, 2.0
    mb.box((0, 0, h / 2), (w, d, h), "M_Paint_Black", bevel=0.01)
    rnd = random.Random(8)
    for k in range(14):
        z = 0.2 + k * 0.12
        mb.box((0, -d / 2 - 0.004, z), (w - 0.08, 0.006, 0.1), "M_Steel_Dark")
        for j in range(3):
            if rnd.random() < 0.6:
                mb.box((-0.2 + j * 0.03, -d / 2 - 0.009, z + 0.02), (0.01, 0.004, 0.01),
                       rnd.choice(["M_Sign_Exit", "M_Lamp_Red", "M_Lamp_On"]))
    return mb


@model("Office")
def SM_Whiteboard():
    mb = MB()
    mb.box((0, 0, 0), (1.8, 0.03, 1.0), "M_Aluminum", bevel=0.01)
    mb.box((0, -0.016, 0), (1.74, 0.002, 0.94), "M_Paint_White")
    for k in range(5):
        mb.box((-0.4 + k * 0.05, -0.018, 0.25 - k * 0.1), (0.6 - k * 0.08, 0.001, 0.015), "M_Paint_Blue")
    return mb


# ---------------------------------------------------------------------------------------
# Signage (text meshes)
# ---------------------------------------------------------------------------------------
AREA_SIGNS = {
    "Hauptlager": "A  HAUPTLAGER",
    "Elektronik": "B  ELEKTRONIKLAGER",
    "Hochregal": "C  HOCHREGALLAGER",
    "Antik": "D  ANTIQUITÄTEN",
    "Archiv": "E  ALTES ARCHIV",
    "Sperrzone": "F  SPERRBEREICH",
    "Versand": "VERSAND",
    "Wartung": "WARTUNG",
    "Buero": "LAGERBÜRO",
    "Pause": "PAUSENRAUM",
}


def area_sign(text, color="M_Sign_Board"):
    def build():
        mb = MB()
        w, h = 9.0, 1.4
        mb.box((0, 0, 0), (w, 0.1, h), color, bevel=0.02)
        mb.box((0, 0, h / 2 - 0.08), (w, 0.104, 0.08), "M_Paint_Yellow")
        mb.text(text, 0.72, "M_Sign_Text", center=(0, -0.056, -0.05), depth=0.02)
        mb.text(text, 0.72, "M_Sign_Text", center=(0, 0.056, -0.05), depth=0.02, facing="+y")
        for x in (-w / 2 + 0.5, w / 2 - 0.5):  # chains
            mb.cyl((x, 0, h / 2), (x, 0, h / 2 + 3.0), 0.012, "M_Steel", seg=6, caps=False)
        return mb
    return build


for _k, _t in AREA_SIGNS.items():
    register(f"SM_Sign_Area_{_k}", "Signs", area_sign(_t))


def glyph(ch):
    def build():
        mb = MB()
        mb.text(ch, 0.5, "M_Sign_Text", center=(0, 0, 0), depth=0.015)
        return mb
    return build


for _d in "0123456789ABCDEF":
    register(f"SM_Glyph_{_d}", "Signs", glyph(_d))


@model("Signs")
def SM_Sign_AisleBoard():
    """Hanging aisle number board 1.4 x 0.8 (digits added by the generator)."""
    mb = MB()
    mb.box((0, 0, 0), (1.4, 0.06, 0.8), "M_Sign_Board", bevel=0.015)
    mb.box((0, 0, 0.36), (1.4, 0.064, 0.08), "M_Paint_Yellow")
    for x in (-0.55, 0.55):
        mb.cyl((x, 0, 0.4), (x, 0, 1.6), 0.008, "M_Steel", seg=6, caps=False)
    return mb


@model("Signs")
def SM_Sign_Warning():
    """Triangular warning sign on a wall plate."""
    mb = MB()
    mb.box((0, 0.01, 0), (0.5, 0.02, 0.5), "M_Paint_White", bevel=0.01)
    mb.prism([(-0.2, -0.17), (0.2, -0.17), (0, 0.18)], -0.005, 0.0, "M_Paint_Yellow", axis="y")
    mb.text("!", 0.25, "M_Paint_Black", center=(0, -0.008, -0.05), depth=0.004)
    return mb


@model("Signs")
def SM_Sign_NoEntry():
    mb = MB()
    mb.cyl((0, 0.01, 0), (0, -0.005, 0), 0.25, "M_Paint_Red", seg=24)
    mb.box((0, -0.008, 0), (0.34, 0.004, 0.08), "M_Paint_White")
    return mb
