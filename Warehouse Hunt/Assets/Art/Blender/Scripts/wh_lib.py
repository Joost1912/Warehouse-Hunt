"""Warehouse Hunt – Blender helper library.

Coordinate convention for every model (Blender space):
  * X = width / length, Y = depth, Z = up, units = metres
  * pivot at the bottom centre of the object (unless stated otherwise)
  * the "front" of an object faces -Y
Exported with the Unity FBX preset in export_fbx() -> Unity: scale 1, rotation 0.
"""
import bpy
import bmesh
import math
import os
from mathutils import Vector, Matrix

# --------------------------------------------------------------------------------------
# Paths
# --------------------------------------------------------------------------------------
SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ASSETS_DIR = os.path.normpath(os.path.join(SCRIPT_DIR, "..", "..", ".."))       # .../Assets
TEX_DIR = os.path.join(ASSETS_DIR, "Art", "Textures")
MODEL_DIR = os.path.join(ASSETS_DIR, "Art", "Models")
BLEND_DIR = os.path.join(ASSETS_DIR, "Art", "Blender", "Sources~")              # '~' = ignored by Unity

# --------------------------------------------------------------------------------------
# Materials (Blender side mirrors the Unity material library by name)
# --------------------------------------------------------------------------------------
# name -> (texture base name or None, tint rgb, metallic, roughness, emission strength)
MATERIALS = {
    "M_Concrete_Floor":   ("T_ConcreteFloor", (1, 1, 1), 0.0, 0.75, 0),
    "M_Concrete":         ("T_Concrete", (1, 1, 1), 0.0, 0.85, 0),
    "M_Steel":            ("T_Steel", (1, 1, 1), 0.7, 0.55, 0),
    "M_Steel_Dark":       ("T_Steel", (0.45, 0.45, 0.48), 0.6, 0.6, 0),
    "M_Rust":             ("T_Rust", (1, 1, 1), 0.3, 0.85, 0),
    "M_Paint_Blue":       ("T_PaintedMetal", (0.12, 0.25, 0.55), 0.2, 0.55, 0),
    "M_Paint_Orange":     ("T_PaintedMetal", (0.85, 0.35, 0.06), 0.2, 0.55, 0),
    "M_Paint_Green":      ("T_PaintedMetal", (0.15, 0.38, 0.22), 0.2, 0.55, 0),
    "M_Paint_Gray":       ("T_PaintedMetal", (0.45, 0.47, 0.5), 0.2, 0.55, 0),
    "M_Paint_Yellow":     ("T_PaintedMetal", (0.92, 0.7, 0.08), 0.15, 0.5, 0),
    "M_Paint_Red":        ("T_PaintedMetal", (0.6, 0.08, 0.06), 0.15, 0.5, 0),
    "M_Paint_White":      ("T_PaintedMetal", (0.85, 0.85, 0.82), 0.1, 0.5, 0),
    "M_Paint_Black":      ("T_PaintedMetal", (0.05, 0.05, 0.05), 0.2, 0.5, 0),
    "M_Paint_Green_Light": ("T_PaintedMetal", (0.2, 0.6, 0.25), 0.1, 0.5, 0),
    "M_Sign_Exit":        (None, (0.1, 0.9, 0.35), 0.0, 0.4, 3.0),
    "M_Foliage":          ("T_Ground", (0.45, 0.6, 0.3), 0.0, 0.8, 0),
    "M_Shutter":          ("T_Shutter", (0.58, 0.6, 0.63), 0.35, 0.55, 0),
    "M_Paint_Brown":      ("T_PaintedMetal", (0.32, 0.2, 0.12), 0.2, 0.55, 0),
    "M_Hazard":           ("T_Hazard", (1, 1, 1), 0.1, 0.6, 0),
    "M_Cladding":         ("T_Cladding", (0.62, 0.64, 0.66), 0.4, 0.5, 0),
    "M_Cladding_Blue":    ("T_Cladding", (0.25, 0.35, 0.5), 0.4, 0.5, 0),
    "M_Cladding_Red":     ("T_Cladding", (0.45, 0.16, 0.12), 0.4, 0.5, 0),
    "M_Liner":            ("T_Liner", (0.78, 0.79, 0.8), 0.2, 0.6, 0),
    "M_Ceiling":          ("T_Liner", (0.42, 0.43, 0.45), 0.3, 0.6, 0),
    "M_Wood_Pallet":      ("T_WoodPlanks", (1, 1, 1), 0.0, 0.85, 0),
    "M_Wood_Dark":        ("T_WoodDark", (1, 1, 1), 0.0, 0.7, 0),
    "M_Wood_Crate":       ("T_WoodPlanks", (0.75, 0.62, 0.45), 0.0, 0.85, 0),
    "M_Cardboard_A":      ("T_Cardboard_A", (1, 1, 1), 0.0, 0.9, 0),
    "M_Cardboard_B":      ("T_Cardboard_B", (1, 1, 1), 0.0, 0.9, 0),
    "M_Cardboard_Elec":   ("T_Cardboard_Elec", (1, 1, 1), 0.0, 0.85, 0),
    "M_ArchiveBox":       ("T_ArchiveBox", (1, 1, 1), 0.0, 0.85, 0),
    "M_Plastic_Blue":     ("T_Plastic", (0.1, 0.3, 0.7), 0.0, 0.45, 0),
    "M_Plastic_Gray":     ("T_Plastic", (0.4, 0.42, 0.45), 0.0, 0.45, 0),
    "M_Plastic_Black":    ("T_Plastic", (0.06, 0.06, 0.07), 0.0, 0.45, 0),
    "M_Plastic_White":    ("T_Plastic", (0.85, 0.85, 0.8), 0.0, 0.4, 0),
    "M_Plastic_Red":      ("T_Plastic", (0.65, 0.08, 0.06), 0.0, 0.45, 0),
    "M_Wrap":             ("T_Wrap", (1, 1, 1), 0.0, 0.25, 0),
    "M_Fabric_Cover":     ("T_Fabric", (0.78, 0.76, 0.7), 0.0, 0.95, 0),
    "M_Rubber":           ("T_Rubber", (1, 1, 1), 0.0, 0.85, 0),
    "M_Glass":            (None, (0.5, 0.6, 0.65), 0.0, 0.05, 0),
    "M_Glass_Lit":        ("T_GlassDirty", (0.75, 0.8, 0.85), 0.0, 0.3, 1.5),
    "M_Glass_Facade":     (None, (0.12, 0.16, 0.2), 0.6, 0.08, 0),
    "M_Glass_Facade_Lit": (None, (1.0, 0.85, 0.6), 0.0, 0.3, 2.0),
    "M_Polycarbonate":    (None, (0.7, 0.75, 0.7), 0.0, 0.3, 0),
    "M_Skylight_Inner":   (None, (0.75, 0.82, 0.9), 0.0, 0.5, 2.5),
    "M_Lamp_On":          (None, (0.85, 0.92, 1.0), 0.0, 0.3, 8.0),
    "M_Lamp_Off":         (None, (0.25, 0.25, 0.25), 0.0, 0.3, 0),
    "M_Lamp_Warm":        (None, (1.0, 0.75, 0.45), 0.0, 0.3, 8.0),
    "M_Lamp_Red":         (None, (1.0, 0.1, 0.05), 0.0, 0.3, 4.0),
    "M_Screen":           (None, (0.6, 0.85, 1.0), 0.0, 0.2, 2.0),
    "M_Asphalt":          ("T_Asphalt", (1, 1, 1), 0.0, 0.9, 0),
    "M_Ground":           ("T_Ground", (1, 1, 1), 0.0, 0.95, 0),
    "M_Line_White":       ("T_PaintLine", (0.9, 0.9, 0.88), 0.0, 0.7, 0),
    "M_Line_Yellow":      ("T_PaintLine", (0.95, 0.72, 0.1), 0.0, 0.7, 0),
    "M_Stain":            ("T_Stain", (1, 1, 1), 0.0, 0.3, 0),
    "M_WireMesh":         ("T_WireMesh", (0.6, 0.6, 0.62), 0.8, 0.5, 0),
    "M_ChainLink":        ("T_ChainLink", (0.65, 0.67, 0.68), 0.8, 0.5, 0),
    "M_Sign_Board":       ("T_PaintedMetal", (0.08, 0.2, 0.38), 0.2, 0.5, 0),
    "M_Sign_Text":        (None, (0.95, 0.95, 0.92), 0.0, 0.5, 0),
    "M_Sign_Text_Glow":   (None, (1.0, 0.95, 0.85), 0.0, 0.5, 1.2),
    "M_Linoleum":         ("T_Linoleum", (1, 1, 1), 0.0, 0.5, 0),
    "M_Leather":          (None, (0.07, 0.07, 0.08), 0.0, 0.55, 0),
    "M_Chrome":           (None, (0.8, 0.8, 0.82), 1.0, 0.2, 0),
    "M_Aluminum":         ("T_Steel", (0.85, 0.86, 0.88), 0.9, 0.35, 0),
    "M_Paper":            (None, (0.85, 0.83, 0.76), 0.0, 0.9, 0),
    "M_Container_Red":    ("T_PaintedMetal", (0.5, 0.12, 0.08), 0.3, 0.6, 0),
    "M_Container_Blue":   ("T_PaintedMetal", (0.08, 0.2, 0.42), 0.3, 0.6, 0),
    "M_Container_Green":  ("T_PaintedMetal", (0.12, 0.3, 0.18), 0.3, 0.6, 0),
    "M_Container_Gray":   ("T_PaintedMetal", (0.5, 0.5, 0.48), 0.3, 0.6, 0),
    "M_Container_Orange": ("T_PaintedMetal", (0.75, 0.32, 0.06), 0.3, 0.6, 0),
    "M_Vehicle_Yellow":   ("T_PaintedMetal", (0.9, 0.62, 0.05), 0.3, 0.45, 0),
    "M_Vehicle_White":    ("T_PaintedMetal", (0.82, 0.83, 0.82), 0.3, 0.4, 0),
    "M_Vehicle_Blue":     ("T_PaintedMetal", (0.1, 0.18, 0.35), 0.3, 0.4, 0),
    "M_Vehicle_Red":      ("T_PaintedMetal", (0.5, 0.06, 0.05), 0.3, 0.4, 0),
}

_mat_cache = {}


def get_material(name):
    if name in _mat_cache:
        return _mat_cache[name]
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    tex, tint, metal, rough, emis = MATERIALS.get(name, (None, (0.8, 0.8, 0.8), 0.0, 0.6, 0))
    try:
        mat.use_nodes = True
    except Exception:
        pass
    nt = mat.node_tree
    if nt is not None:
        bsdf = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if bsdf is None:
            bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled')
            out = next((n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'), None) or nt.nodes.new('ShaderNodeOutputMaterial')
            nt.links.new(bsdf.outputs[0], out.inputs[0])

        def set_in(key, val):
            if key in bsdf.inputs:
                try:
                    bsdf.inputs[key].default_value = val
                except Exception:
                    pass
        set_in("Base Color", (*tint, 1))
        set_in("Metallic", metal)
        set_in("Roughness", rough)
        if emis > 0:
            set_in("Emission Color", (*tint, 1))
            set_in("Emission Strength", emis)
        if tex:
            path = os.path.join(TEX_DIR, tex + "_A.png")
            if os.path.exists(path):
                img = bpy.data.images.get(tex + "_A.png") or bpy.data.images.load(path, check_existing=True)
                tn = nt.nodes.new('ShaderNodeTexImage')
                tn.image = img
                tn.location = (-500, 200)
                mix = nt.nodes.new('ShaderNodeMixRGB') if hasattr(bpy.types, 'ShaderNodeMixRGB') else None
                if mix is not None:
                    mix.blend_type = 'MULTIPLY'
                    mix.inputs[0].default_value = 1.0
                    mix.inputs[2].default_value = (*tint, 1)
                    nt.links.new(tn.outputs['Color'], mix.inputs[1])
                    nt.links.new(mix.outputs[0], bsdf.inputs['Base Color'])
                else:
                    nt.links.new(tn.outputs['Color'], bsdf.inputs['Base Color'])
    mat.diffuse_color = (*tint, 1)
    _mat_cache[name] = mat
    return mat


def reset_material_cache():
    _mat_cache.clear()


# --------------------------------------------------------------------------------------
# Mesh builder
# --------------------------------------------------------------------------------------
class MB:
    """Accumulates geometry into one bmesh with multiple material slots and per-part UV modes."""

    def __init__(self):
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.mats = []

    def mi(self, mat):
        if mat not in self.mats:
            self.mats.append(mat)
        return self.mats.index(mat)

    # -- internal ---------------------------------------------------------------------
    def _mark(self):
        self.bm.faces.ensure_lookup_table()
        return len(self.bm.faces)

    def _new_faces(self, start):
        self.bm.faces.ensure_lookup_table()
        return [self.bm.faces[i] for i in range(start, len(self.bm.faces))]

    def _finish(self, faces, mat, uv="box", uvs=1.0, smooth=False):
        idx = self.mi(mat)
        for f in faces:
            f.material_index = idx
            f.smooth = smooth
        if uv == "box":
            self._uv_box(faces, uvs)
        elif uv == "fill":
            self._uv_fill(faces)
        elif uv == "cyl":
            self._uv_cyl(faces, uvs)
        return faces

    @staticmethod
    def _axes(n):
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        if az >= ax and az >= ay:
            return 0, 1, (1 if n.z >= 0 else -1)
        if ax >= ay:
            return 1, 2, (1 if n.x >= 0 else -1)
        return 0, 2, (-1 if n.y >= 0 else 1)

    def _uv_box(self, faces, s):
        for f in faces:
            a, b, sign = self._axes(f.normal)
            for l in f.loops:
                co = l.vert.co
                l[self.uv].uv = (co[a] * s, co[b] * s)

    def _uv_fill(self, faces):
        for f in faces:
            a, b, sign = self._axes(f.normal)
            us = [l.vert.co[a] for l in f.loops]
            vs = [l.vert.co[b] for l in f.loops]
            u0, u1, v0, v1 = min(us), max(us), min(vs), max(vs)
            du, dv = max(u1 - u0, 1e-6), max(v1 - v0, 1e-6)
            for l in f.loops:
                u = (l.vert.co[a] - u0) / du
                if sign < 0:
                    u = 1 - u
                l[self.uv].uv = (u, (l.vert.co[b] - v0) / dv)

    def _uv_cyl(self, faces, s):
        # cylindrical around local Z of the part (assumes caller placed axis along Z through centroid)
        for f in faces:
            if abs(f.normal.z) > 0.7:
                for l in f.loops:
                    l[self.uv].uv = (l.vert.co.x * s, l.vert.co.y * s)
                continue
            for l in f.loops:
                ang = math.atan2(l.vert.co.y, l.vert.co.x)
                l[self.uv].uv = (ang / math.tau * 4.0, l.vert.co.z * s)

    # -- primitives -------------------------------------------------------------------
    def box(self, c, s, mat, bevel=0.0, uv="box", uvs=1.0, rot=None, faces_mask=None):
        """Axis aligned box centred at c with size s. rot = Matrix (3x3/4x4) applied around c."""
        start = self._mark()
        hx, hy, hz = s[0] / 2, s[1] / 2, s[2] / 2
        pts = [(-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
               (-hx, -hy, hz), (hx, -hy, hz), (hx, hy, hz), (-hx, hy, hz)]
        R = rot.to_3x3() if rot is not None else None
        vs = []
        for p in pts:
            v = Vector(p)
            if R is not None:
                v = R @ v
            vs.append(self.bm.verts.new(v + Vector(c)))
        quads = {"-z": (0, 3, 2, 1), "+z": (4, 5, 6, 7), "-y": (0, 1, 5, 4),
                 "+x": (1, 2, 6, 5), "+y": (2, 3, 7, 6), "-x": (3, 0, 4, 7)}
        made = []
        for k, q in quads.items():
            if faces_mask and k not in faces_mask:
                continue
            made.append(self.bm.faces.new([vs[i] for i in q]))
        if bevel > 0 and not faces_mask:
            edges = list({e for f in made for e in f.edges})
            bmesh.ops.bevel(self.bm, geom=edges, offset=bevel, offset_type='OFFSET', segments=1,
                            profile=0.5, affect='EDGES', clamp_overlap=True)
        self.bm.normal_update()
        return self._finish(self._new_faces(start), mat, uv, uvs)

    def box_minmax(self, mn, mx, mat, **kw):
        c = [(mn[i] + mx[i]) / 2 for i in range(3)]
        s = [abs(mx[i] - mn[i]) for i in range(3)]
        return self.box(c, s, mat, **kw)

    def beam(self, p0, p1, w, h, mat, uv="box", uvs=1.0, up=(0, 0, 1)):
        """Rectangular bar between two points (w across, h along 'up')."""
        p0, p1 = Vector(p0), Vector(p1)
        d = p1 - p0
        L = d.length
        if L < 1e-6:
            return []
        fwd = d.normalized()
        upv = Vector(up)
        if abs(fwd.dot(upv)) > 0.95:
            upv = Vector((1, 0, 0)) if abs(fwd.x) < 0.9 else Vector((0, 1, 0))
        side = fwd.cross(upv).normalized()
        upv = side.cross(fwd).normalized()
        # local: X = fwd(length), Y = side (w), Z = up (h)
        R = Matrix((fwd, side, upv)).transposed()
        c = (p0 + p1) / 2
        return self.box(c, (L, w, h), mat, uv=uv, uvs=uvs, rot=R.to_4x4())

    def cyl(self, p0, p1, r, mat, seg=12, caps=True, uv="box", uvs=1.0, r1=None, smooth=True):
        p0, p1 = Vector(p0), Vector(p1)
        d = p1 - p0
        L = d.length
        if L < 1e-6:
            return []
        z = d.normalized()
        x = z.orthogonal().normalized()
        y = z.cross(x)
        r1 = r if r1 is None else r1
        start = self._mark()
        ring0, ring1 = [], []
        for i in range(seg):
            a = i / seg * math.tau
            o = x * math.cos(a) + y * math.sin(a)
            ring0.append(self.bm.verts.new(p0 + o * r))
            ring1.append(self.bm.verts.new(p1 + o * r1))
        side = []
        for i in range(seg):
            j = (i + 1) % seg
            side.append(self.bm.faces.new((ring0[i], ring0[j], ring1[j], ring1[i])))
        capf = []
        if caps:
            capf.append(self.bm.faces.new(list(reversed(ring0))))
            capf.append(self.bm.faces.new(ring1))
        self.bm.normal_update()
        faces = self._new_faces(start)
        idx = self.mi(mat)
        # cylindrical uv along axis
        for f in faces:
            f.material_index = idx
            f.smooth = smooth and f in side
        for f in side:
            for l in f.loops:
                v = l.vert.co - p0
                ang = math.atan2(v.dot(y), v.dot(x))
                l[self.uv].uv = ((ang / math.tau) * (math.tau * max(r, 0.05)) * uvs * 2, v.dot(z) * uvs)
        for f in capf:
            for l in f.loops:
                v = l.vert.co - p0
                l[self.uv].uv = (v.dot(x) * uvs + 0.5, v.dot(y) * uvs + 0.5)
        # fix seam wrap
        for f in side:
            us = [l[self.uv].uv.x for l in f.loops]
            if max(us) - min(us) > 0.5 * math.tau * max(r, 0.05) * uvs * 2 * 0.5:
                for l in f.loops:
                    if l[self.uv].uv.x < 0:
                        l[self.uv].uv.x += math.tau * max(r, 0.05) * uvs * 2
        return faces

    def lathe(self, profile, mat, seg=16, center=(0, 0, 0), smooth=True, uvs=1.0, cap_top=False, cap_bottom=False):
        """Revolve a list of (radius, z) points around Z."""
        start = self._mark()
        c = Vector(center)
        rings = []
        for (r, z) in profile:
            ring = []
            for i in range(seg):
                a = i / seg * math.tau
                ring.append(self.bm.verts.new(c + Vector((math.cos(a) * r, math.sin(a) * r, z))))
            rings.append(ring)
        for k in range(len(rings) - 1):
            for i in range(seg):
                j = (i + 1) % seg
                a, b = rings[k], rings[k + 1]
                if profile[k][0] < 1e-5 and profile[k + 1][0] < 1e-5:
                    continue
                try:
                    self.bm.faces.new((a[i], a[j], b[j], b[i]))
                except ValueError:
                    pass
        if cap_bottom:
            self.bm.faces.new(list(reversed(rings[0])))
        if cap_top:
            self.bm.faces.new(rings[-1])
        bmesh.ops.remove_doubles(self.bm, verts=[v for r in rings for v in r], dist=1e-5)
        self.bm.normal_update()
        faces = self._new_faces(start)
        idx = self.mi(mat)
        for f in faces:
            f.material_index = idx
            f.smooth = smooth
            for l in f.loops:
                v = l.vert.co - c
                l[self.uv].uv = (math.atan2(v.y, v.x) / math.tau * 2 + 0.5, v.z * uvs + math.hypot(v.x, v.y) * uvs)
        return faces

    def prism(self, outline, z0, z1, mat, uv="box", uvs=1.0, axis="z", caps=True):
        """Extrude a 2D outline (list of (a,b)) between z0..z1 along given axis.
        axis z: outline in XY. axis x: outline in YZ extruded along X. axis y: outline in XZ along Y."""
        start = self._mark()

        def P(a, b, t):
            if axis == "z":
                return Vector((a, b, t))
            if axis == "x":
                return Vector((t, a, b))
            return Vector((a, t, b))
        bot = [self.bm.verts.new(P(a, b, z0)) for a, b in outline]
        top = [self.bm.verts.new(P(a, b, z1)) for a, b in outline]
        n = len(outline)
        for i in range(n):
            j = (i + 1) % n
            try:
                self.bm.faces.new((bot[i], bot[j], top[j], top[i]))
            except ValueError:
                pass
        if caps:
            try:
                self.bm.faces.new(list(reversed(bot)))
                self.bm.faces.new(top)
            except ValueError:
                pass
        faces = self._new_faces(start)
        bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        self.bm.normal_update()
        return self._finish(faces, mat, uv, uvs)

    def quad(self, pts, mat, uv="box", uvs=1.0):
        start = self._mark()
        vs = [self.bm.verts.new(Vector(p)) for p in pts]
        self.bm.faces.new(vs)
        self.bm.normal_update()
        return self._finish(self._new_faces(start), mat, uv, uvs)

    def plane_grid(self, x0, x1, y0, y1, z, nx, ny, mat, uvs=1.0, down=False, zfunc=None):
        """Subdivided horizontal plane (optionally displaced by zfunc(x, y))."""
        start = self._mark()
        grid = []
        for j in range(ny + 1):
            row = []
            for i in range(nx + 1):
                x = x0 + (x1 - x0) * i / nx
                y = y0 + (y1 - y0) * j / ny
                zz = z + (zfunc(x, y) if zfunc else 0)
                row.append(self.bm.verts.new((x, y, zz)))
            grid.append(row)
        for j in range(ny):
            for i in range(nx):
                q = (grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i])
                self.bm.faces.new(tuple(reversed(q)) if down else q)
        self.bm.normal_update()
        faces = self._new_faces(start)
        idx = self.mi(mat)
        for f in faces:
            f.material_index = idx
            for l in f.loops:
                l[self.uv].uv = (l.vert.co.x * uvs, l.vert.co.y * uvs)
        return faces

    def text(self, body, size, mat, center=(0, 0, 0), depth=0.02, facing="-y", align="CENTER"):
        """Extruded text mesh. facing -y: readable from the front (-Y side)."""
        cu = bpy.data.curves.new("tmp_text", 'FONT')
        cu.body = body
        cu.size = size
        cu.extrude = depth / 2
        cu.align_x = align
        cu.align_y = 'CENTER'
        ob = bpy.data.objects.new("tmp_text", cu)
        bpy.context.scene.collection.objects.link(ob)
        dg = bpy.context.evaluated_depsgraph_get()
        me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
        bpy.data.objects.remove(ob)
        bpy.data.curves.remove(cu)
        if facing == "-y":
            M = Matrix.Rotation(math.radians(90), 4, 'X')
        elif facing == "+y":
            M = Matrix.Rotation(math.radians(90), 4, 'X')
            M = Matrix.Rotation(math.radians(180), 4, 'Z') @ M
        else:
            M = Matrix.Identity(4)
        me.transform(Matrix.Translation(Vector(center)) @ M)
        start = self._mark()
        self.bm.from_mesh(me)
        bpy.data.meshes.remove(me)
        self.bm.normal_update()
        return self._finish(self._new_faces(start), mat, "box", 1.0)

    def transform_last(self, faces, M):
        verts = list({v for f in faces for v in f.verts})
        bmesh.ops.transform(self.bm, matrix=M, verts=verts)

    def to_object(self, name, collection=None, smooth_angle=35.0):
        me = bpy.data.meshes.new(name)
        bmesh.ops.remove_doubles(self.bm, verts=self.bm.verts, dist=1e-6)
        ngons = [f for f in self.bm.faces if len(f.verts) > 4]
        if ngons:
            bmesh.ops.triangulate(self.bm, faces=ngons)
        self.bm.to_mesh(me)
        self.bm.free()
        for m in self.mats:
            me.materials.append(get_material(m))
        try:
            me.set_sharp_from_angle(angle=math.radians(smooth_angle))
        except Exception:
            pass
        ob = bpy.data.objects.new(name, me)
        (collection or bpy.context.scene.collection).objects.link(ob)
        return ob


# --------------------------------------------------------------------------------------
# Common shapes
# --------------------------------------------------------------------------------------
def rot_z(deg):
    return Matrix.Rotation(math.radians(deg), 4, 'Z')


def rot_x(deg):
    return Matrix.Rotation(math.radians(deg), 4, 'X')


def rot_y(deg):
    return Matrix.Rotation(math.radians(deg), 4, 'Y')


def wheel(mb, center, radius, width, axis="x", tire="M_Rubber", rim="M_Steel_Dark", seg=16):
    c = Vector(center)
    a = Vector((1, 0, 0)) if axis == "x" else Vector((0, 1, 0))
    mb.cyl(c - a * width / 2, c + a * width / 2, radius, tire, seg=seg)
    mb.cyl(c - a * (width / 2 + 0.005), c + a * (width / 2 + 0.005), radius * 0.6, rim, seg=seg)


def i_beam(mb, p0, p1, w, h, tf, tw, mat, up=(0, 0, 1)):
    """I/H profile between p0 and p1. w flange width, h depth, tf flange thickness, tw web thickness."""
    p0, p1 = Vector(p0), Vector(p1)
    d = (p1 - p0).normalized()
    upv = Vector(up)
    if abs(d.dot(upv)) > 0.95:
        upv = Vector((0, 1, 0)) if abs(d.y) < 0.9 else Vector((1, 0, 0))
    side = d.cross(upv).normalized()
    upv = side.cross(d).normalized()
    off = upv * (h / 2 - tf / 2)
    mb.beam(p0 + off, p1 + off, w, tf, mat, up=upv)
    mb.beam(p0 - off, p1 - off, w, tf, mat, up=upv)
    mb.beam(p0, p1, tw, h - 2 * tf, mat, up=upv)


def c_channel(mb, p0, p1, w, h, t, mat, open_dir=(0, 1, 0), up=(0, 0, 1)):
    """C profile: web of height h, flanges of width w pointing to open_dir."""
    p0, p1 = Vector(p0), Vector(p1)
    od = Vector(open_dir).normalized()
    upv = Vector(up)
    mb.beam(p0, p1, t, h, mat, up=upv)  # web (thin along od?) - approximated
    off_up = upv * (h / 2 - t / 2)
    shift = od * (w / 2)
    mb.beam(p0 + off_up + shift, p1 + off_up + shift, w, t, mat, up=upv)
    mb.beam(p0 - off_up + shift, p1 - off_up + shift, w, t, mat, up=upv)


def export_fbx(objects, path):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={'EMPTY', 'MESH'},
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        bake_space_transform=True,
        use_mesh_modifiers=True,
        mesh_smooth_type='OFF',
        use_tspace=True,
        add_leaf_bones=False,
        bake_anim=False,
        path_mode='STRIP',
        embed_textures=False,
    )
