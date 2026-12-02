"""Exterior models: admin facade modules, trucks, cars, containers, fences, lamps, site furniture."""
import math
import random
from mathutils import Vector

from wh_lib import MB, wheel, rot_z, rot_x
from wh_registry import model, register


# ---------------------------------------------------------------------------------------
# Admin building facade (3.6 m wide, 3.5 m storey, facing -Y)
# ---------------------------------------------------------------------------------------
FW, FH = 3.6, 3.5


def facade(kind):
    def build():
        mb = MB()
        if kind == "window":
            mb.box((0, 0.15, 0.5), (FW, 0.3, 1.0), "M_Concrete", uvs=0.5)
            mb.box((0, 0.15, 3.25), (FW, 0.3, 0.5), "M_Concrete", uvs=0.5)
            for x in (-FW / 2 + 0.1, FW / 2 - 0.1):
                mb.box((x, 0.15, 2.0), (0.2, 0.3, 2.0), "M_Concrete", uvs=0.5)
            mb.quad([(-FW / 2 + 0.2, 0.2, 1.0), (FW / 2 - 0.2, 0.2, 1.0), (FW / 2 - 0.2, 0.2, 3.0), (-FW / 2 + 0.2, 0.2, 3.0)], "M_Glass_Facade", uv="fill")
            for x in (-FW / 2 + 0.22, 0, FW / 2 - 0.22):
                mb.box((x, 0.18, 2.0), (0.05, 0.06, 2.0), "M_Aluminum")
            mb.box((0, 0.18, 1.02), (FW - 0.4, 0.06, 0.05), "M_Aluminum")
            mb.box((0, 0.18, 2.98), (FW - 0.4, 0.06, 0.05), "M_Aluminum")
            mb.box((0, 0.05, 0.98), (FW - 0.3, 0.12, 0.04), "M_Aluminum")
        elif kind == "solid":
            mb.box((0, 0.15, FH / 2), (FW, 0.3, FH), "M_Concrete", uvs=0.5)
            for z in (1.0, 3.0):
                mb.box((0, -0.005, z), (FW, 0.01, 0.02), "M_Steel_Dark")
        elif kind == "entrance":
            mb.box((0, 0.15, 3.25), (FW, 0.3, 0.5), "M_Concrete", uvs=0.5)
            mb.quad([(-FW / 2, 0.25, 0), (FW / 2, 0.25, 0), (FW / 2, 0.25, 3.0), (-FW / 2, 0.25, 3.0)], "M_Glass_Facade_Lit", uv="fill")
            for x in (-FW / 2 + 0.03, -0.9, 0.0, 0.9, FW / 2 - 0.03):
                mb.box((x, 0.22, 1.5), (0.06, 0.08, 3.0), "M_Aluminum")
            mb.box((0, 0.22, 2.3), (FW, 0.08, 0.06), "M_Aluminum")
            mb.box((0, -1.2, 3.1), (FW + 0.4, 2.6, 0.2), "M_Paint_Gray", bevel=0.02)  # canopy
            mb.box((0, -1.2, 3.0), (FW - 0.2, 2.3, 0.01), "M_Lamp_Warm")
        return mb
    return build


register("SM_Facade_Window", "Exterior", facade("window"))
register("SM_Facade_Solid", "Exterior", facade("solid"))
register("SM_Facade_Entrance", "Exterior", facade("entrance"))


@model("Exterior")
def SM_Roof_Flat():
    """6 x 6 flat roof module (bitumen/gravel), top at z=0."""
    mb = MB()
    mb.box((0, 0, -0.15), (6, 6, 0.3), "M_Asphalt", uvs=0.3)
    return mb


@model("Exterior")
def SM_Parapet():
    mb = MB()
    mb.box((0, 0, 0.45), (6, 0.3, 0.9), "M_Concrete", uvs=0.5)
    mb.box((0, 0, 0.92), (6, 0.4, 0.05), "M_Aluminum")
    return mb


@model("Exterior")
def SM_Big_Letter_Plate():
    """Backing plate for facade lettering, 1 m x 1 m (scale)."""
    mb = MB()
    mb.box((0, 0, 0), (1, 0.05, 1), "M_Sign_Board", bevel=0.01)
    return mb


def facade_text(text, size):
    def build():
        mb = MB()
        mb.text(text, size, "M_Sign_Text_Glow", center=(0, 0, 0), depth=0.12)
        return mb
    return build


register("SM_Text_Halle1", "Signs", facade_text("HALLE 1", 4.0))
register("SM_Text_Halle2", "Signs", facade_text("HALLE 2", 4.0))
register("SM_Text_Halle3", "Signs", facade_text("HALLE 3", 4.0))
register("SM_Text_Company", "Signs", facade_text("NORDWERK LOGISTIK", 2.2))
register("SM_Text_Verwaltung", "Signs", facade_text("VERWALTUNG", 0.9))
register("SM_Text_Tor", "Signs", facade_text("TOR", 0.5))
register("SM_Text_Pforte", "Signs", facade_text("PFORTE", 0.4))


# ---------------------------------------------------------------------------------------
# Vehicles (front faces -Y)
# ---------------------------------------------------------------------------------------
@model("Vehicles", lod=0.25)
def SM_Truck_Trailer():
    """13.6 m box semi-trailer. Kingpin end at y=0 (front), rear at y=13.6."""
    mb = MB()
    W, L, z0, H = 2.55, 13.6, 1.25, 2.75
    body = "M_Vehicle_White"
    mb.box((0, L / 2, z0 + H / 2), (W, L, H), body, bevel=0.03, uvs=0.25)
    n = 12
    for i in range(n + 1):
        y = 0.15 + i * (L - 0.3) / n
        for s in (-1, 1):
            mb.box((s * (W / 2 + 0.012), y, z0 + H / 2), (0.025, 0.08, H - 0.05), "M_Aluminum")
    for s in (-1, 1):
        mb.box((s * (W / 2 + 0.015), L / 2, z0 + 0.05), (0.03, L, 0.1), "M_Aluminum")
        mb.box((s * (W / 2 + 0.015), L / 2, z0 + H - 0.05), (0.03, L, 0.1), "M_Aluminum")
    # rear doors
    for x in (-0.62, 0.62):
        mb.box((x, L + 0.01, z0 + H / 2), (1.2, 0.02, H - 0.12), body, bevel=0.01)
        for dx in (-0.3, 0.3):
            mb.cyl((x + dx, L + 0.04, z0 + 0.1), (x + dx, L + 0.04, z0 + H - 0.1), 0.02, "M_Steel", seg=6)
    mb.box((0, L + 0.03, z0 - 0.25), (W - 0.2, 0.08, 0.12), "M_Paint_Red")  # underride guard
    for x in (-1.0, 1.0):
        mb.box((x, L + 0.04, z0 - 0.1), (0.25, 0.02, 0.08), "M_Lamp_Red")
    # chassis
    for x in (-0.5, 0.5):
        mb.box((x, L / 2, z0 - 0.15), (0.12, L - 0.4, 0.3), "M_Paint_Black")
    mb.box((0, 1.0, z0 - 0.08), (1.6, 1.6, 0.05), "M_Steel_Dark")
    mb.cyl((0, 1.0, z0 - 0.1), (0, 1.0, z0 - 0.25), 0.05, "M_Steel_Dark", seg=8)
    # landing gear
    for x in (-0.9, 0.9):
        mb.box((x, 3.2, 0.6), (0.1, 0.12, 1.0), "M_Paint_Black")
        mb.box((x, 3.2, 0.05), (0.3, 0.3, 0.1), "M_Steel_Dark")
    # axles
    for y in (9.8, 11.1, 12.4):
        mb.cyl((-1.1, y, 0.5), (1.1, y, 0.5), 0.06, "M_Steel_Dark", seg=8)
        for x in (-1.0, 1.0):
            wheel(mb, (x, y, 0.5), 0.5, 0.36)
    for x in (-1.1, 1.1):
        mb.box((x, 11.1, 1.05), (0.4, 4.0, 0.06), "M_Paint_Black")
        mb.box((x, 13.2, 0.6), (0.5, 0.01, 0.6), "M_Rubber")
    return mb


@model("Vehicles", lod=0.25)
def SM_Truck_Tractor():
    """Cab-over tractor unit, front bumper at y=0, fifth wheel near y=4.3."""
    mb = MB()
    paint = "M_Vehicle_Blue"
    W = 2.5
    # chassis
    for x in (-0.45, 0.45):
        mb.box((x, 3.0, 0.95), (0.12, 5.6, 0.3), "M_Paint_Black")
    mb.box((0, 4.3, 1.2), (1.6, 1.4, 0.12), "M_Steel_Dark")
    # cab
    mb.box((0, 1.25, 2.35), (W, 2.2, 2.4), paint, bevel=0.12)
    mb.box((0, 1.25, 3.7), (W - 0.1, 2.0, 0.35), paint, bevel=0.12)  # roof spoiler
    mb.box((0, 0.13, 2.85), (W - 0.2, 0.02, 1.1), "M_Glass_Facade", rot=rot_x(-6))
    for s in (-1, 1):
        mb.box((s * (W / 2 + 0.005), 0.7, 2.75), (0.02, 0.75, 0.75), "M_Glass_Facade")
        mb.box((s * (W / 2 + 0.25), 0.25, 2.7), (0.08, 0.15, 0.45), "M_Paint_Black", bevel=0.02)  # mirror
        mb.box((s * (W / 2 + 0.25), 0.4, 2.85), (0.04, 0.3, 0.04), "M_Steel_Dark")
        mb.box((s * 0.75, 2.2, 1.35), (0.5, 0.6, 0.15), "M_Paint_Black")  # steps
    mb.box((0, 0.1, 1.6), (1.6, 0.05, 0.8), "M_Steel_Dark")  # grille
    for k in range(6):
        mb.box((0, 0.07, 1.3 + k * 0.12), (1.5, 0.02, 0.03), "M_Chrome")
    mb.box((0, 0.05, 0.85), (W, 0.25, 0.4), "M_Paint_Gray", bevel=0.04)  # bumper
    for s in (-1, 1):
        mb.box((s * 0.95, -0.08, 0.95), (0.35, 0.02, 0.15), "M_Lamp_Off")
        mb.cyl((s * 0.75, 3.4, 0.95), (s * 0.75, 4.6, 0.95), 0.32, "M_Aluminum", seg=14)  # fuel / tanks
    mb.cyl((0.9, 2.5, 1.5), (0.9, 2.5, 3.9), 0.08, "M_Chrome", seg=10)  # exhaust
    # wheels
    wheel_pos = [(0.8, 0.5), (4.6, 0.5)]
    for y, r in wheel_pos:
        for x in (-1.0, 1.0):
            wheel(mb, (x, y, r), r, 0.36)
        mb.box((0, y, r + 0.55), (W, 1.2, 0.06), "M_Paint_Black")
    return mb


@model("Vehicles", lod=0.3)
def SM_Van():
    mb = MB()
    paint = "M_Vehicle_White"
    W, L = 2.0, 5.4
    mb.box((0, L / 2 + 0.4, 1.45), (W, L - 0.8, 2.1), paint, bevel=0.1)
    mb.box((0, 0.6, 0.95), (W, 1.2, 1.1), paint, bevel=0.15)
    mb.prism([(0.0, 1.5), (1.2, 1.5), (1.2, 2.45), (0.75, 2.45)], -W / 2 + 0.02, W / 2 - 0.02, paint, axis="x")
    mb.prism([(0.05, 1.55), (0.6, 1.55), (0.9, 2.35), (0.79, 2.4)], -W / 2 + 0.01, W / 2 - 0.01, "M_Glass_Facade", axis="x")
    for s in (-1, 1):
        mb.box((s * (W / 2 + 0.005), 1.35, 1.95), (0.02, 0.7, 0.6), "M_Glass_Facade")
        mb.box((s * (W / 2 + 0.15), 0.95, 1.9), (0.06, 0.12, 0.25), "M_Paint_Black")
    mb.box((0, 0.0, 0.6), (W, 0.15, 0.3), "M_Plastic_Black", bevel=0.03)
    for s in (-1, 1):
        mb.box((s * 0.75, -0.01, 0.95), (0.3, 0.02, 0.15), "M_Lamp_Off")
    mb.box((0, L - 0.0, 1.45), (W - 0.1, 0.02, 1.9), paint)
    mb.box((0, L + 0.02, 1.45), (0.02, 0.02, 1.9), "M_Paint_Black")
    for y in (0.9, L - 0.9):
        for x in (-0.88, 0.88):
            wheel(mb, (x, y, 0.36), 0.36, 0.24)
    mb.box((0, L / 2 + 0.6, 1.7), (W + 0.004, 2.5, 0.5), "M_Paint_Blue")  # livery stripe
    return mb


@model("Vehicles", lod=0.3)
def SM_Car_Sedan():
    mb = MB()
    paint = "M_Vehicle_Red"
    W, L = 1.75, 4.4
    mb.box((0, L / 2, 0.65), (W, L, 0.6), paint, bevel=0.12)
    mb.prism([(1.2, 0.95), (3.3, 0.95), (3.0, 1.42), (1.7, 1.42)], -W / 2 + 0.08, W / 2 - 0.08, paint, axis="x")
    mb.prism([(1.25, 0.97), (3.25, 0.97), (2.97, 1.4), (1.73, 1.4)], -W / 2 + 0.07, W / 2 - 0.07, "M_Glass_Facade", axis="x")
    mb.box((0, 1.0, 1.0), (W - 0.2, 0.3, 0.01), paint)
    for s in (-1, 1):
        mb.box((s * 0.6, -0.005, 0.72), (0.3, 0.02, 0.12), "M_Lamp_Off")
        mb.box((s * 0.6, L + 0.005, 0.75), (0.3, 0.02, 0.1), "M_Lamp_Red")
    mb.box((0, -0.02, 0.45), (W, 0.08, 0.15), "M_Plastic_Black")
    mb.box((0, L + 0.02, 0.45), (W, 0.08, 0.15), "M_Plastic_Black")
    for y in (0.85, L - 0.85):
        for x in (-0.78, 0.78):
            wheel(mb, (x, y, 0.31), 0.31, 0.2)
    return mb


# ---------------------------------------------------------------------------------------
# Shipping containers (length along Y, doors at +Y)
# ---------------------------------------------------------------------------------------
def shipping_container(L):
    def build():
        mb = MB()
        W, H = 2.44, 2.59
        m = "M_Container_Red"
        mb.box((0, L / 2, H / 2), (W - 0.1, L - 0.1, H - 0.1), m, uvs=0.3)
        # corrugation on long sides
        n = int(L / 0.28)
        for i in range(n):
            y = 0.2 + i * (L - 0.4) / n
            for s in (-1, 1):
                mb.box((s * (W / 2 - 0.035), y, H / 2), (0.04, 0.14, H - 0.25), m)
        for i in range(int(L / 0.5)):
            mb.box((0, 0.25 + i * 0.5, H - 0.04), (W - 0.2, 0.25, 0.03), m)
        # frame & corner castings
        for x in (-W / 2 + 0.07, W / 2 - 0.07):
            for y in (0.07, L - 0.07):
                mb.box((x, y, H / 2), (0.14, 0.14, H), m, bevel=0.01)
                for z in (0.06, H - 0.06):
                    mb.box((x, y, z), (0.18, 0.18, 0.12), "M_Steel_Dark", bevel=0.01)
        for z in (0.06, H - 0.06):
            for s in (-1, 1):
                mb.box((s * (W / 2 - 0.05), L / 2, z), (0.1, L, 0.12), m)
            mb.box((0, L - 0.05, z), (W, 0.1, 0.12), m)
            mb.box((0, 0.05, z), (W, 0.1, 0.12), m)
        # doors
        for x in (-0.6, 0.6):
            mb.box((x, L + 0.005, H / 2), (1.15, 0.02, H - 0.3), m)
            for dx in (-0.3, 0.3):
                mb.cyl((x + dx, L + 0.04, 0.15), (x + dx, L + 0.04, H - 0.15), 0.022, "M_Steel_Dark", seg=6)
                mb.box((x + dx + 0.05, L + 0.05, 1.1), (0.12, 0.03, 0.04), "M_Steel_Dark")
        mb.box((0.6, L + 0.02, H - 0.55), (0.6, 0.01, 0.3), "M_Paint_White")
        mb.box((-W / 2 - 0.001, L / 2, H - 0.5), (0.002, 2.0, 0.4), "M_Paint_White")
        return mb
    return build


register("SM_ShipContainer_40", "Containers", shipping_container(12.19), lod=0.25)
register("SM_ShipContainer_20", "Containers", shipping_container(6.06), lod=0.25)


# ---------------------------------------------------------------------------------------
# Fences, gate, booth
# ---------------------------------------------------------------------------------------
@model("Exterior", lod=0.5)
def SM_Fence_Panel():
    """2.5 m chain-link fence panel along X with barbed wire arm (outside = -Y)."""
    mb = MB()
    w, h = 2.5, 2.2
    mb.cyl((-w / 2, 0, -0.3), (-w / 2, 0, h + 0.05), 0.03, "M_Steel", seg=8)
    mb.cyl((-w / 2, 0, h + 0.05), (-w / 2, -0.35, h + 0.4), 0.02, "M_Steel", seg=6)
    for k in range(3):
        t = (k + 1) / 3.0
        y, z = -0.35 * t, h + 0.05 + 0.35 * t
        mb.cyl((-w / 2, y, z), (w / 2, y, z), 0.004, "M_Steel_Dark", seg=4, caps=False)
    mb.cyl((-w / 2, 0, h), (w / 2, 0, h), 0.02, "M_Steel", seg=6)
    mb.cyl((-w / 2, 0, 0.05), (w / 2, 0, 0.05), 0.004, "M_Steel", seg=4, caps=False)
    mb.quad([(-w / 2, 0, 0.03), (w / 2, 0, 0.03), (w / 2, 0, h), (-w / 2, 0, h)], "M_ChainLink", uvs=2)
    mb.quad([(w / 2, 0.002, 0.03), (-w / 2, 0.002, 0.03), (-w / 2, 0.002, h), (w / 2, 0.002, h)], "M_ChainLink", uvs=2)
    return mb


@model("Exterior", lod=0.4)
def SM_Gate_Sliding():
    """8 m sliding gate (closed) along X."""
    mb = MB()
    w, h = 8.0, 2.2
    for x in (-w / 2, w / 2):
        mb.box((x, 0, h / 2), (0.12, 0.12, h + 0.2), "M_Paint_Gray")
    for z in (0.15, h):
        mb.box((0, 0, z), (w, 0.08, 0.08), "M_Paint_Gray")
    mb.beam((-w / 2, 0, 0.15), (0, 0, h), 0.06, 0.06, "M_Paint_Gray", up=(0, 1, 0))
    mb.beam((w / 2, 0, 0.15), (0, 0, h), 0.06, 0.06, "M_Paint_Gray", up=(0, 1, 0))
    mb.quad([(-w / 2, 0, 0.15), (w / 2, 0, 0.15), (w / 2, 0, h), (-w / 2, 0, h)], "M_ChainLink", uvs=2)
    mb.quad([(w / 2, 0.002, 0.15), (-w / 2, 0.002, 0.15), (-w / 2, 0.002, h), (w / 2, 0.002, h)], "M_ChainLink", uvs=2)
    for x in (-3, 3):
        wheel(mb, (x, 0, 0.08), 0.08, 0.04, axis="y")
    return mb


@model("Exterior", lod=0.5)
def SM_Barrier_Boom():
    """Boom barrier: housing at origin, arm along +X (6 m)."""
    mb = MB()
    mb.box((0, 0, 0.55), (0.4, 0.4, 1.1), "M_Paint_Yellow", bevel=0.03)
    mb.box((0, 0, 1.12), (0.44, 0.44, 0.04), "M_Paint_Black")
    for i in range(12):
        x0 = 0.25 + i * 0.5
        mb.box((x0 + 0.25, 0, 0.95), (0.5, 0.08, 0.1), "M_Paint_Red" if i % 2 == 0 else "M_Paint_White")
    mb.box((6.3, 0, 0.45), (0.08, 0.08, 0.9), "M_Paint_Yellow")
    mb.box((6.3, 0, 0.9), (0.15, 0.15, 0.05), "M_Paint_Black")
    return mb


@model("Exterior", lod=0.4)
def SM_Guard_Booth():
    """3 x 2.5 m guard booth, door on -Y side."""
    mb = MB()
    W, D, H = 3.0, 2.5, 2.6
    mb.box((0, 0, 0.1), (W + 0.4, D + 0.4, 0.2), "M_Concrete", uvs=0.5)
    mb.box((0, 0, 0.2 + 0.5), (W, D, 1.0), "M_Paint_White", bevel=0.01)
    mb.box((0, 0, 2.6), (W, D, 0.4), "M_Paint_White")
    for (cx, cy, sx, sy) in ((0, -D / 2, W, 0.02), (0, D / 2, W, 0.02), (-W / 2, 0, 0.02, D), (W / 2, 0, 0.02, D)):
        mb.box((cx, cy, 1.8), (sx, sy, 1.2), "M_Glass_Facade_Lit")
    for x in (-W / 2, W / 2):
        for y in (-D / 2, D / 2):
            mb.box((x, y, 1.6), (0.08, 0.08, 2.8), "M_Paint_Gray")
    mb.box((0, 0, 2.85), (W + 0.6, D + 0.6, 0.12), "M_Paint_Gray", bevel=0.02)
    mb.box((0.7, -D / 2 - 0.01, 1.05), (0.9, 0.02, 2.1), "M_Paint_Gray")
    mb.text("PFORTE", 0.35, "M_Sign_Text_Glow", center=(-0.5, -D / 2 - 0.31, 2.62), depth=0.03)
    return mb


@model("Exterior", lod=0.4)
def SM_StreetLamp():
    """10 m street lamp, arm toward -Y."""
    mb = MB()
    mb.cyl((0, 0, 0), (0, 0, 0.5), 0.2, "M_Concrete", seg=12)
    mb.cyl((0, 0, 0.5), (0, 0, 10.0), 0.1, "M_Steel", seg=12, r1=0.06)
    mb.beam((0, 0, 9.8), (0, -1.6, 10.1), 0.06, 0.06, "M_Steel")
    mb.box((0, -1.85, 10.05), (0.35, 0.7, 0.15), "M_Paint_Gray", bevel=0.03)
    mb.quad([(-0.14, -1.55, 9.97), (0.14, -1.55, 9.97), (0.14, -2.15, 9.97), (-0.14, -2.15, 9.97)], "M_Lamp_Warm", uv="fill")
    return mb


@model("Exterior")
def SM_Curb():
    mb = MB()
    mb.box((0, 0, 0.06), (2.0, 0.18, 0.24), "M_Concrete", bevel=0.02, uvs=0.5)
    return mb


@model("Exterior", lod=0.4)
def SM_Jersey_Barrier():
    mb = MB()
    prof = [(-0.3, 0.0), (0.3, 0.0), (0.3, 0.08), (0.12, 0.3), (0.08, 0.81), (-0.08, 0.81), (-0.12, 0.3), (-0.3, 0.08)]
    mb.prism(prof, -1.5, 1.5, "M_Concrete", axis="x", uvs=0.5)
    return mb


@model("Exterior", lod=0.4)
def SM_Dumpster_Skip():
    """Roll-off skip 6 x 2.3 x 1.6 (length along X)."""
    mb = MB()
    prof = [(-3.0, 0.15), (3.0, 0.15), (3.3, 1.6), (-3.3, 1.6)]
    m = "M_Paint_Blue"
    # long sides as prisms in XZ extruded along Y
    mb.prism(prof, -1.15, -1.1, m, axis="y")
    mb.prism(prof, 1.1, 1.15, m, axis="y")
    mb.prism([(-1.15, 0.15), (1.15, 0.15), (1.15, 1.6), (-1.15, 1.6)], 0, 0.05, m, axis="x")
    mb.box((-3.15, 0, 0.88), (0.05, 2.3, 1.45), m, rot=None)
    mb.box((3.15, 0, 0.88), (0.05, 2.3, 1.45), m)
    mb.box((0, 0, 0.2), (6.0, 2.2, 0.05), "M_Rust")
    for x in (-2.4, -1.2, 0, 1.2, 2.4):
        for s in (-1, 1):
            mb.box((x, s * 1.18, 0.85), (0.08, 0.06, 1.4), m)
    for s in (-1, 1):
        mb.box((0, s * 0.8, 0.08), (6.2, 0.15, 0.15), "M_Steel_Dark")
    mb.box((0, 0, 1.0), (5.6, 2.1, 0.8), "M_Cardboard_B", uvs=0.5)  # junk fill
    return mb


@model("Exterior", lod=0.4)
def SM_Dumpster_Bin():
    """1100 l waste bin with lid."""
    mb = MB()
    m = "M_Plastic_Gray"
    mb.box((0, 0, 0.7), (1.3, 1.0, 1.0), m, bevel=0.04)
    mb.box((0, 0.05, 1.25), (1.37, 1.1, 0.08), "M_Plastic_Black", bevel=0.02, rot=rot_x(-4))
    for x in (-0.5, 0.5):
        for y in (-0.35, 0.35):
            wheel(mb, (x, y, 0.1), 0.1, 0.05, axis="x")
    mb.box((0, -0.52, 0.95), (0.8, 0.06, 0.06), "M_Steel")
    return mb


@model("Exterior", lod=0.4)
def SM_Bale_Cardboard():
    mb = MB()
    mb.box((0, 0, 0.45), (1.2, 0.8, 0.9), "M_Cardboard_B", bevel=0.03, uvs=1.3)
    for x in (-0.4, 0.0, 0.4):
        mb.box((x, 0, 0.45), (0.01, 0.82, 0.92), "M_Steel")
    return mb


@model("Exterior", lod=0.35)
def SM_Cable_Reel():
    """Wooden cable drum lying on its side (axis along X), diameter 1.6."""
    mb = MB()
    r = 0.8
    for x in (-0.45, 0.45):
        mb.cyl((x - 0.03, 0, r), (x + 0.03, 0, r), r, "M_Wood_Crate", seg=20, uvs=0.5)
    mb.cyl((-0.42, 0, r), (0.42, 0, r), 0.5, "M_Plastic_Black", seg=20)
    mb.cyl((-0.5, 0, r), (0.5, 0, r), 0.12, "M_Steel_Dark", seg=10)
    return mb


@model("Exterior", lod=0.4)
def SM_Tire_Stack():
    mb = MB()
    for i in range(4):
        z = i * 0.32
        mb.lathe([(0.3, z), (0.48, z + 0.02), (0.52, z + 0.16), (0.48, z + 0.3), (0.3, z + 0.32), (0.3, z)], "M_Rubber", seg=20,
                 center=(0.02 * (i % 2), 0, 0))
    return mb


@model("Exterior")
def SM_Hydrant():
    mb = MB()
    mb.lathe([(0.12, 0), (0.1, 0.05), (0.09, 0.7), (0.1, 0.72), (0.1, 0.78), (0.06, 0.9), (0.0, 0.93)], "M_Paint_Red", seg=14)
    for s in (-1, 1):
        mb.cyl((s * 0.08, 0, 0.55), (s * 0.16, 0, 0.55), 0.04, "M_Paint_Red", seg=10)
    return mb


@model("Exterior", lod=0.5)
def SM_Utility_Box():
    mb = MB()
    mb.box((0, 0, 0.1), (1.3, 0.5, 0.2), "M_Concrete")
    mb.box((0, 0, 0.9), (1.2, 0.4, 1.4), "M_Paint_Gray", bevel=0.02)
    mb.box((0, -0.205, 0.9), (0.01, 0.01, 1.3), "M_Steel_Dark")
    mb.prism([(-0.17, 1.25), (0.17, 1.25), (0, 1.55)], -0.2, -0.205, "M_Paint_Yellow", axis="y")
    return mb


@model("Exterior")
def SM_Sign_Speed():
    mb = MB()
    mb.cyl((0, 0, 0), (0, 0, 2.6), 0.03, "M_Steel", seg=8)
    mb.cyl((0, 0.02, 2.3), (0, -0.02, 2.3), 0.32, "M_Paint_Red", seg=24)
    mb.cyl((0, -0.021, 2.3), (0, -0.025, 2.3), 0.26, "M_Paint_White", seg=24)
    mb.text("10", 0.28, "M_Paint_Black", center=(0, -0.03, 2.3), depth=0.004)
    return mb


@model("Exterior", lod=0.3)
def SM_Tree():
    """Simple low-poly deciduous tree (trunk + clustered canopy)."""
    mb = MB()
    mb.cyl((0, 0, 0), (0, 0, 3.0), 0.18, "M_Wood_Dark", seg=8, r1=0.12)
    rnd = random.Random(12)
    for i in range(7):
        c = (rnd.uniform(-1.0, 1.0), rnd.uniform(-1.0, 1.0), 3.5 + rnd.uniform(0, 1.8))
        r = rnd.uniform(1.0, 1.6)
        prof = [(0.0, -r)] + [(math.sin(t / 6 * math.pi) * r, -math.cos(t / 6 * math.pi) * r) for t in range(1, 6)] + [(0.0, r)]
        mb.lathe(prof, "M_Foliage", seg=8, center=c)
    return mb
