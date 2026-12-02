"""Warehouse Hunt – Blender asset pipeline entry point.

Usage (from a shell, Blender in background mode):
  blender -b --factory-startup --python build_all.py -- [--textures] [--models] [--only NAME[,NAME]] [--category CAT]

Without flags textures AND models are built. For every model the script
  1. builds the mesh procedurally (see wh_models_*.py),
  2. creates a LOD1 for heavier meshes (Decimate),
  3. exports Assets/Art/Models/<Category>/<Name>.fbx (Unity preset: scale 1, rot 0),
  4. saves one editable .blend per category to Assets/Art/Blender/Sources~/WH_<Category>.blend
The Unity side (Warehouse Hunt > Blender > Rebuild Models) calls this script and reimports.
"""
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402
import wh_lib  # noqa: E402
import wh_textures  # noqa: E402
from wh_registry import REGISTRY  # noqa: E402
import wh_models_storage  # noqa: E402,F401
import wh_models_structure  # noqa: E402,F401
import wh_models_props  # noqa: E402,F401
import wh_models_exterior  # noqa: E402,F401


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opts = {"textures": False, "models": False, "only": None, "category": None}
    i = 0
    while i < len(argv):
        a = argv[i]
        if a == "--textures":
            opts["textures"] = True
        elif a == "--models":
            opts["models"] = True
        elif a == "--only":
            opts["only"] = set(argv[i + 1].split(",")); i += 1
        elif a == "--category":
            opts["category"] = argv[i + 1]; i += 1
        i += 1
    if not opts["textures"] and not opts["models"]:
        opts["textures"] = opts["models"] = True
    return opts


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    wh_lib.reset_material_cache()


def make_lod(ob, ratio):
    import bmesh  # noqa
    lod = ob.copy()
    lod.data = ob.data.copy()
    for c in ob.users_collection:
        c.objects.link(lod)
    mod = lod.modifiers.new("Decimate", 'DECIMATE')
    mod.decimate_type = 'COLLAPSE'
    mod.ratio = ratio
    mod.use_collapse_triangulate = True
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(lod.evaluated_get(dg))
    lod.modifiers.clear()
    old = lod.data
    lod.data = me
    bpy.data.meshes.remove(old)
    return lod


def build_models(opts):
    cats = {}
    for name, entry in REGISTRY.items():
        if opts["only"] and name not in opts["only"]:
            continue
        if opts["category"] and entry["category"] != opts["category"]:
            continue
        cats.setdefault(entry["category"], []).append(name)

    total = 0
    for cat, names in cats.items():
        clear_scene()
        coll_root = bpy.data.collections.new("WH_" + cat)
        bpy.context.scene.collection.children.link(coll_root)
        for name in names:
            entry = REGISTRY[name]
            t0 = time.time()
            coll = bpy.data.collections.new(name)
            coll_root.children.link(coll)
            mb = entry["fn"]()
            ob = mb.to_object(name if entry["lod"] <= 0 else name + "_LOD0", coll)
            export_objs = [ob]
            if entry["lod"] > 0:
                root = bpy.data.objects.new(name, None)
                coll.objects.link(root)
                ob.parent = root
                lod1 = make_lod(ob, entry["lod"])
                lod1.name = name + "_LOD1"
                lod1.data.name = name + "_LOD1"
                lod1.parent = root
                for c in list(lod1.users_collection):
                    if c != coll:
                        c.objects.unlink(lod1)
                export_objs = [root, ob, lod1]
            # spread objects out in the .blend for easy browsing
            idx = names.index(name)
            (export_objs[0]).location = (0, 0, 0)
            path = os.path.join(wh_lib.MODEL_DIR, cat, name + ".fbx")
            wh_lib.export_fbx(export_objs, path)
            export_objs[0].location = ((idx % 10) * 16.0, (idx // 10) * 16.0, 0)
            tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
            print(f"  [{cat}] {name}: {tris} tris ({time.time() - t0:.2f}s)")
            total += 1
        os.makedirs(wh_lib.BLEND_DIR, exist_ok=True)
        blend = os.path.join(wh_lib.BLEND_DIR, f"WH_{cat}.blend")
        if opts["only"] is None:
            bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
            print("  saved", blend)
    print(f"Exported {total} models")


def main():
    opts = parse_args()
    t0 = time.time()
    if opts["textures"]:
        clear_scene()
        wh_textures.build_all()
    if opts["models"]:
        build_models(opts)
    print(f"WAREHOUSE HUNT PIPELINE DONE in {time.time() - t0:.1f}s")


if __name__ == "__main__":
    try:
        main()
    except Exception:
        import traceback
        traceback.print_exc()
        sys.exit(1)
