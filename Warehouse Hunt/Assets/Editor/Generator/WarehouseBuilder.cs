using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WarehouseHunt.Lighting;
using WarehouseHunt.World;
using static WarehouseHunt.EditorTools.GenContext;

namespace WarehouseHunt.EditorTools
{
    /// <summary>Builds the interior of the giant main hall from modular prefabs.</summary>
    public static class WarehouseBuilder
    {
        // ----------------------------------------------------------------------------------------
        // Area archetypes
        // ----------------------------------------------------------------------------------------
        public class AreaDef
        {
            public AreaType type;
            public string name, sign, description;
            public ContentProfile profile;
            public float levelHeight;
            public Func<WarehouseSettings, float> rackHeight;
            public bool decks;
            public string upright, beam;
            public string[] cartons;
            public Color lightColor;
            public float lightIntensity, broken, flicker, cartonWeight;
        }

        public static readonly AreaDef[] AreaDefs =
        {
            new AreaDef { type = AreaType.MainStorage, name = "Hauptlager", sign = "SM_Sign_Area_Hauptlager", description = "Bereich A · Allgemeine Waren",
                profile = ContentProfile.General, levelHeight = 1.8f, rackHeight = s => s.rackHeight, upright = "M_Paint_Blue", beam = "M_Paint_Orange",
                cartons = new[] { "M_Cardboard_A", "M_Cardboard_B" }, lightColor = new Color(0.86f, 0.92f, 1f), lightIntensity = 1800, broken = 1f, flicker = 1f, cartonWeight = 1f },
            new AreaDef { type = AreaType.Electronics, name = "Elektroniklager", sign = "SM_Sign_Area_Elektronik", description = "Bereich B · Elektronik & Kleinteile",
                profile = ContentProfile.Electronics, levelHeight = 1.5f, rackHeight = s => s.rackHeight, decks = true, upright = "M_Paint_Gray", beam = "M_Paint_Green",
                cartons = new[] { "M_Cardboard_A", "M_Cardboard_Elec" }, lightColor = new Color(0.8f, 0.9f, 1f), lightIntensity = 2200, broken = 0.6f, flicker = 0.5f, cartonWeight = 1.4f },
            new AreaDef { type = AreaType.HighBay, name = "Hochregallager", sign = "SM_Sign_Area_Hochregal", description = "Bereich C · Hochregale bis unter das Dach",
                profile = ContentProfile.HighBay, levelHeight = 1.9f, rackHeight = s => Mathf.Min(s.highBayRackHeight, s.hallHeight - 6.5f), upright = "M_Paint_Blue", beam = "M_Paint_Orange",
                cartons = new[] { "M_Cardboard_A", "M_Cardboard_B" }, lightColor = new Color(0.82f, 0.88f, 1f), lightIntensity = 1500, broken = 1.6f, flicker = 1f, cartonWeight = 0.35f },
            new AreaDef { type = AreaType.Antiques, name = "Antiquitätenlager", sign = "SM_Sign_Area_Antik", description = "Bereich D · Möbel, Kisten & Sammlerstücke",
                profile = ContentProfile.Antiques, levelHeight = 2.2f, rackHeight = s => s.rackHeight * 0.85f, upright = "M_Paint_Brown", beam = "M_Paint_Black",
                cartons = new[] { "M_Cardboard_B" }, lightColor = new Color(1f, 0.78f, 0.55f), lightIntensity = 950, broken = 1.8f, flicker = 2f, cartonWeight = 0.5f },
            new AreaDef { type = AreaType.Archive, name = "Altes Archiv", sign = "SM_Sign_Area_Archiv", description = "Bereich E · Akten seit 1974",
                profile = ContentProfile.Archive, levelHeight = 1.15f, rackHeight = s => s.rackHeight * 0.75f, decks = true, upright = "M_Paint_Gray", beam = "M_Paint_Yellow",
                cartons = new[] { "M_ArchiveBox" }, lightColor = new Color(0.95f, 0.9f, 0.8f), lightIntensity = 800, broken = 2.2f, flicker = 3f, cartonWeight = 1.2f },
            new AreaDef { type = AreaType.Locked, name = "Sperrbereich", sign = "SM_Sign_Area_Sperrzone", description = "Bereich F · Zutritt nur mit Freigabe",
                profile = ContentProfile.Locked, levelHeight = 1.9f, rackHeight = s => Mathf.Min(6f, s.rackHeight), upright = "M_Paint_Red", beam = "M_Paint_Black",
                cartons = new[] { "M_Cardboard_B" }, lightColor = new Color(1f, 0.35f, 0.25f), lightIntensity = 650, broken = 1.2f, flicker = 2f, cartonWeight = 0f },
        };

        public static AreaDef DefFor(int areaIndex) => AreaDefs[areaIndex % AreaDefs.Length];

        // ----------------------------------------------------------------------------------------
        public static void Build(GenContext ctx, HallLayout h, Transform root, WarehouseRoot wr)
        {
            var hall = Group(root, "Hall_Structure");
            BuildFloor(ctx, h, hall);
            BuildWalls(ctx, h, hall);
            BuildDoors(ctx, h, hall);
            BuildColumnsAndRoof(ctx, h, hall);
            var storage = Group(root, "Storage");
            BuildStorage(ctx, h, storage, wr);
            BuildShipping(ctx, h, Group(root, "Zone_Versand"));
            BuildSideRooms(ctx, h, Group(root, "Nebenraeume"));
            BuildWorkshop(ctx, h, Group(root, "Zone_Werkstatt"));
            BuildMarkings(ctx, h, Group(root, "Bodenmarkierungen"));
            BuildDebris(ctx, h, Group(root, "Verlassen_Details"));
            BuildLighting(ctx, h, Group(root, "Beleuchtung"));
            BuildSignage(ctx, h, Group(root, "Beschilderung"));
        }

        // ----------------------------------------------------------------------------------------
        static void BuildFloor(GenContext ctx, HallLayout h, Transform parent)
        {
            var g = Group(parent, "Floor");
            int nx = Mathf.CeilToInt(h.L / 12f), nz = Mathf.CeilToInt(h.W / 12f);
            float sx = h.L / (nx * 12f), sz = h.W / (nz * 12f);
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    var p = new Vector3(h.xMin + (i + 0.5f) * 12f * sx, h.F, h.zMin + (j + 0.5f) * 12f * sz);
                    int rot = ctx.RI(0, 4) * 90;
                    var scale = (rot % 180 == 0) ? new Vector3(sx, 1, sz) : new Vector3(sz, 1, sx);
                    ctx.Place("SM_Floor_Slab", g, p, rot, scale);
                }
            Collider(parent, "Collider_Floor", new Vector3(0, h.F - 0.25f, 0), new Vector3(h.L + 1, 0.5f, h.W + 1));
        }

        // ----------------------------------------------------------------------------------------
        enum Side { South, North, West, East }

        static void SideFrame(HallLayout h, Side side, out Vector3 origin, out Vector3 along, out Vector3 outward, out int count, out float width)
        {
            switch (side)
            {
                case Side.South: origin = new Vector3(h.xMin, 0, h.zMin); along = Vector3.right; outward = Vector3.back; count = h.nWallX; width = h.wallWX; break;
                case Side.North: origin = new Vector3(h.xMin, 0, h.zMax); along = Vector3.right; outward = Vector3.forward; count = h.nWallX; width = h.wallWX; break;
                case Side.West: origin = new Vector3(h.xMin, 0, h.zMin); along = Vector3.forward; outward = Vector3.left; count = h.nWallZ; width = h.wallWZ; break;
                default: origin = new Vector3(h.xMax, 0, h.zMin); along = Vector3.forward; outward = Vector3.right; count = h.nWallZ; width = h.wallWZ; break;
            }
        }

        public static bool IsDockSlot(HallLayout h, int i) =>
            i % 2 == 1 && h.xMin + (i + 0.5f) * h.wallWX > h.xMin + 30f && h.xMin + (i + 0.5f) * h.wallWX < h.xMax - 30f;

        static void BuildWalls(GenContext ctx, HallLayout h, Transform parent)
        {
            var inner = Group(parent, "Walls_Inner");
            var outer = Group(parent, "Walls_Outer");
            var cols = Group(parent, "Walls_Colliders");
            foreach (Side side in Enum.GetValues(typeof(Side)))
            {
                SideFrame(h, side, out var o, out var along, out var outward, out int count, out float w);
                var rotOut = Quaternion.LookRotation(outward);
                var rotIn = Quaternion.LookRotation(-outward);
                for (int i = 0; i < count; i++)
                {
                    bool bigDoor = (side == Side.West || side == Side.East) && i == h.westDoorSlot;
                    if ((side == Side.West || side == Side.East) && i == h.westDoorSlot + 1) continue;
                    float span = bigDoor ? 2 : 1;
                    var c = o + along * ((i + span * 0.5f) * w);
                    for (int r = 0; r < h.nWallRows; r++)
                    {
                        string kind = "Plain";
                        if (r == 0)
                        {
                            if (bigDoor) kind = "Bigdoor";
                            else if (side == Side.South && IsDockSlot(h, i)) kind = "Dock";
                            else if (side == Side.West && i == h.personnelSlot) kind = "Door";
                        }
                        else if (r == h.nWallRows - 2 || (h.nWallRows == 2 && r == 1))
                        {
                            if (side == Side.South || side == Side.West ? i % 3 != 2 : i % 4 == 1) kind = "Window";
                        }
                        if (bigDoor && r > 0 && kind == "Window") kind = "Plain";
                        float y = h.F + r * h.wallRowH;
                        var scale = new Vector3(w * span / (bigDoor ? 12f : 6f), h.wallRowH / 8f, 1);
                        if (bigDoor && r > 0)
                        {
                            // upper rows above a 12 m door are two plain 6 m modules
                            for (int k = 0; k < 2; k++)
                            {
                                var cc = o + along * ((i + k + 0.5f) * w);
                                var sc = new Vector3(w / 6f, h.wallRowH / 8f, 1);
                                ctx.Place("SM_Wall_Inner_" + kind, inner, cc + Vector3.up * y, rotIn, sc);
                                ctx.Place("SM_Wall_Outer_" + kind, outer, cc + outward * 0.35f + Vector3.up * y, rotOut, sc);
                            }
                            continue;
                        }
                        ctx.Place("SM_Wall_Inner_" + kind, inner, c + Vector3.up * y, rotIn, scale);
                        ctx.Place("SM_Wall_Outer_" + kind, outer, c + outward * 0.35f + Vector3.up * y, rotOut, scale);
                    }
                    // plinth (ground → floor level) and parapet
                    var ps = new Vector3(w * span / 6f, h.F / 1.2f, 1);
                    ctx.Place("SM_Wall_Plinth", outer, c + outward * 0.5f, rotOut, ps, WHLayers.RLExterior);
                    ctx.Place("SM_Wall_Coping", outer, c + outward * 0.3f + Vector3.up * (h.F + h.H), rotOut, new Vector3(w * span / 6f, 1, 1));
                }
                // corner trim
                var corner = o + outward * 0.45f - along * 0.1f;
                ctx.Place("SM_Wall_Corner", outer, corner + Vector3.up * h.F, 0, new Vector3(1, (h.H + 1.2f) / 8f, 1));

                // colliders (split around walkable openings on the west wall)
                float total = count * w;
                var openings = new List<(float c, float half)>();
                if (side == Side.West)
                {
                    openings.Add(((h.westDoorSlot + 1) * w, 3.0f));
                    openings.Add(((h.personnelSlot + 0.5f) * w, 0.6f));
                }
                openings.Sort((a, b) => a.c.CompareTo(b.c));
                float start = 0;
                int ci = 0;
                foreach (var op in openings)
                {
                    WallCollider(cols, o, along, outward, start, op.c - op.half, h.F, h.H, ci++);
                    WallCollider(cols, o, along, outward, op.c - op.half, op.c + op.half, h.F + (op.half > 1 ? 6f : 2.3f), h.H - (op.half > 1 ? 6f : 2.3f), ci++);
                    start = op.c + op.half;
                }
                WallCollider(cols, o, along, outward, start, total, h.F, h.H, ci);
            }
        }

        static void WallCollider(Transform parent, Vector3 o, Vector3 along, Vector3 outward, float a, float b, float y0, float height, int i)
        {
            if (b - a < 0.01f) return;
            var center = o + along * ((a + b) * 0.5f) + outward * 0.2f + Vector3.up * (y0 + height * 0.5f);
            var size = along * (b - a) + Vector3.up * height + outward * 0.6f;
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            Collider(parent, "WallCollider_" + i, center, size);
        }

        // ----------------------------------------------------------------------------------------
        static void BuildDoors(GenContext ctx, HallLayout h, Transform parent)
        {
            var g = Group(parent, "Doors");
            // dock doors (south wall)
            var docks = Group(g, "Docks");
            int dockNo = 1;
            for (int i = 0; i < h.nWallX; i++)
            {
                if (!IsDockSlot(h, i)) continue;
                float x = h.xMin + (i + 0.5f) * h.wallWX;
                var d = Group(docks, $"Dock_{dockNo:00}");
                ctx.Place("SM_Dock_Leveler", d, new Vector3(x, h.F, h.zMin + 1.25f), 180f);
                float open = ctx.Chance(0.12f) ? 3.1f : ctx.Chance(0.25f) ? ctx.R(0.4f, 1.3f) : 0f;
                ctx.Place("SM_RollUp_Curtain_Dock", d, new Vector3(x, h.F + open, h.zMin - 0.17f), 0f);
                ctx.Place("SM_RollUp_Frame_Dock", d, new Vector3(x, h.F, h.zMin + 0.08f), 0f);
                ctx.Place("SM_Dock_Shelter", d, new Vector3(x, h.F, h.zMin - 0.35f), 180f);
                // dock number above the door (inside)
                PlaceNumber(ctx, d, dockNo.ToString("00"), new Vector3(x, h.F + 4.0f, h.zMin + 0.06f), Quaternion.identity, 1f, WHLayers.RLInterior);
                dockNo++;
            }
            // west big door – open, main entrance
            float zc = h.WestDoorCenterZ;
            var west = Group(g, "Haupttor_West");
            ctx.Place("SM_RollUp_Curtain_Large", west, new Vector3(h.xMin - 0.17f, h.F + 5.85f, zc), 90f);
            ctx.Place("SM_RollUp_Frame_Large", west, new Vector3(h.xMin + 0.08f, h.F, zc), 90f);
            ctx.Place("SM_Ramp_Concrete", west, new Vector3(h.xMin - 0.35f, 0, zc), -90f, null, WHLayers.RLExterior);
            ctx.Place("SM_Sign_Exit", west, new Vector3(h.xMin + 0.15f, h.F + 7.0f, zc), 90f);
            ctx.Place("SM_Floor_Slab", west, new Vector3(h.xMin - 0.2f, h.F, zc), 0, new Vector3(0.45f / 12f, 1, 6.2f / 12f), WHLayers.RLBoth);
            ctx.Place("SM_Floor_Slab", west, new Vector3(h.xMin - 0.2f, h.F, h.PersonnelDoorZ), 0, new Vector3(0.45f / 12f, 1, 1.3f / 12f), WHLayers.RLBoth);
            // east big door – closed
            var east = Group(g, "Tor_Ost");
            ctx.Place("SM_RollUp_Curtain_Large", east, new Vector3(h.xMax + 0.17f, h.F, zc), -90f);
            ctx.Place("SM_RollUp_Frame_Large", east, new Vector3(h.xMax - 0.08f, h.F, zc), -90f);
            ctx.Place("SM_Ramp_Concrete", east, new Vector3(h.xMax + 0.35f, 0, zc), 90f, null, WHLayers.RLExterior);
            // personnel door (west, shipping zone) with stairs
            float pz = h.PersonnelDoorZ;
            var pd = Group(g, "Personaltuer_West");
            ctx.Place("SM_DoorFrame_Steel", pd, new Vector3(h.xMin - 0.175f, h.F, pz), -90f);
            ctx.Place("SM_DoorLeaf_Steel", pd, new Vector3(h.xMin - 0.36f, h.F, pz + 0.55f), -90f + 105f);
            ctx.Place("SM_Stairs_Concrete", pd, new Vector3(h.xMin - 0.35f, 0, pz), -90f, null, WHLayers.RLExterior);
            ctx.Place("SM_Sign_Exit", pd, new Vector3(h.xMin + 0.1f, h.F + 2.6f, pz), 90f);
        }

        public static void PlaceNumber(GenContext ctx, Transform parent, string text, Vector3 center, Quaternion rot, float scale, uint rl)
        {
            float adv = 0.36f * scale;
            float start = -(text.Length - 1) * adv * 0.5f;
            for (int k = 0; k < text.Length; k++)
            {
                // Blender +X maps to Unity -X: text runs toward local -X when facing local +Z
                var p = center + rot * new Vector3(-(start + k * adv), 0, 0);
                ctx.Place("SM_Glyph_" + text[k], parent, p, rot, Vector3.one * scale, rl);
            }
        }

        // ----------------------------------------------------------------------------------------
        static void BuildColumnsAndRoof(GenContext ctx, HallLayout h, Transform parent)
        {
            var colG = Group(parent, "Columns");
            float colH = h.H - 2.2f;
            foreach (var x in h.colX)
                foreach (var z in h.colZ)
                {
                    if (h.InRooms(x, z)) continue;
                    ctx.Place("SM_Column_HBeam", colG, new Vector3(x, h.F, z), 0, new Vector3(1, colH, 1));
                    ctx.Place("SM_Column_Base", colG, new Vector3(x, h.F, z), 0);
                }
            // trusses span along Z between column lines (and walls)
            var trussG = Group(parent, "Roof_Trusses");
            var zl = new List<float> { h.zMin };
            zl.AddRange(h.colZ);
            zl.Add(h.zMax);
            foreach (var x in h.colX)
                for (int k = 0; k < zl.Count - 1; k++)
                {
                    float dz = zl[k + 1] - zl[k];
                    if (dz < 2f) continue;
                    ctx.Place("SM_Truss_Roof", trussG, new Vector3(x, h.F + h.H, (zl[k] + zl[k + 1]) * 0.5f), 90f, new Vector3(dz / 24f, 1, 1));
                }
            // purlins along X between trusses
            var purG = Group(parent, "Roof_Purlins");
            var xl = new List<float> { h.xMin };
            xl.AddRange(h.colX);
            xl.Add(h.xMax);
            for (int k = 0; k < xl.Count - 1; k++)
            {
                float dx = xl[k + 1] - xl[k];
                for (float z = h.zMin + 1.5f; z < h.zMax; z += 3f)
                    ctx.Place("SM_Purlin", purG, new Vector3((xl[k] + xl[k + 1]) * 0.5f, h.F + h.H, z), 0, new Vector3(dx, 1, 1));
            }
            // roof modules (inner ceiling + outer skin), skylight bands
            var roofIn = Group(parent, "Roof_Inner");
            var roofOut = Group(parent, "Roof_Outer");
            int nx = Mathf.CeilToInt(h.L / 12f), nz = Mathf.CeilToInt(h.W / 12f);
            float sx = h.L / (nx * 12f), sz = h.W / (nz * 12f);
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    var p = new Vector3(h.xMin + (i + 0.5f) * 12f * sx, 0, h.zMin + (j + 0.5f) * 12f * sz);
                    bool sky = IsSkylight(i, j, nx, nz);
                    var sc = new Vector3(sx, 1, sz);
                    ctx.Place(sky ? "SM_Roof_Inner_Skylight" : "SM_Roof_Inner", roofIn, p + Vector3.up * (h.F + h.H + 0.02f), 0, sc);
                    ctx.Place(sky ? "SM_Roof_Outer_Skylight" : "SM_Roof_Outer", roofOut, p + Vector3.up * (h.F + h.H + 0.75f), 0, sc);
                }
            for (int i = 2; i < nx - 1; i += 5)
                for (int j = 1; j < nz - 1; j += 4)
                    if (!IsSkylight(i, j, nx, nz))
                        ctx.Place("SM_Roof_Vent", roofOut, new Vector3(h.xMin + (i + 0.5f) * 12f * sx, h.F + h.H + 0.8f, h.zMin + (j + 0.5f) * 12f * sz), ctx.RI(0, 4) * 90f);
        }

        public static bool IsSkylight(int i, int j, int nx, int nz) => j % 3 == 1 && i % 4 != 3 && i > 0 && i < nx - 1 && j < nz - 1;

        // ----------------------------------------------------------------------------------------
        static void BuildStorage(GenContext ctx, HallLayout h, Transform parent, WarehouseRoot wr)
        {
            var s = ctx.s;
            var segments = new List<(StorageSegment seg, float weight)>();
            float totalWeight = 0;
            for (int a = 0; a < h.areas.Count; a++)
            {
                var def = DefFor(a);
                char code = (char)('A' + a);
                var (x0, x1) = h.areas[a];
                var areaGo = new GameObject($"Area_{code}_{def.name}");
                areaGo.transform.SetParent(parent, false);
                areaGo.transform.position = new Vector3((x0 + x1) * 0.5f, h.F, (h.storageZ0 + h.storageZ1) * 0.5f);
                var area = areaGo.AddComponent<WarehouseArea>();
                area.code = code.ToString();
                area.displayName = def.name;
                area.description = def.description;
                area.type = def.type;
                area.locked = def.type == AreaType.Locked;
                area.size = new Vector3(x1 - x0 + HallLayout.CrossAisle, h.H, h.storageZ1 - h.storageZ0);
                area.gizmoColor = Color.HSVToRGB(a / (float)Mathf.Max(1, h.areas.Count), 0.6f, 1f) * new Color(1, 1, 1, 0.25f);

                float rackH = def.rackHeight(s);
                int levels = Mathf.Max(1, Mathf.FloorToInt((rackH - 0.6f) / def.levelHeight));
                int rowNo = 1;
                foreach (var z in h.AllRows)
                {
                    var segGo = new GameObject($"Row_{code}{rowNo:00}") { layer = WHLayers.Props };
                    segGo.transform.SetParent(areaGo.transform, false);
                    segGo.transform.position = new Vector3(x0, h.F, z);
                    GameObjectUtility.SetStaticEditorFlags(segGo, StaticEditorFlags.OccludeeStatic);
                    var seg = segGo.AddComponent<StorageSegment>();
                    seg.enabled = false;
                    seg.library = ctx.lib;
                    seg.bays = h.baysPerArea;
                    seg.levels = levels;
                    seg.levelHeight = def.levelHeight;
                    seg.backToBack = true;
                    seg.wireDecks = def.decks;
                    seg.profile = def.profile;
                    seg.fill = s.fillRatio * ctx.R(0.85f, 1.1f);
                    seg.seed = s.seed * 1000 + a * 100 + rowNo;
                    seg.uprightMaterial = MaterialFactory.Get(def.upright);
                    seg.beamMaterial = MaterialFactory.Get(def.beam);
                    var cm = new List<Material>();
                    foreach (var m in def.cartons) { var mm = MaterialFactory.Get(m); if (mm) cm.Add(mm); }
                    seg.cartonMaterials = cm.ToArray();
                    seg.areaCode = code.ToString();
                    seg.rowNumber = rowNo;
                    float wgt = seg.bays * (levels + 1) * 2 * def.cartonWeight;
                    segments.Add((seg, wgt));
                    totalWeight += wgt;
                    rowNo++;
                }
                if (def.type == AreaType.Locked) BuildCage(ctx, h, areaGo.transform, x0, x1);
                if (def.type == AreaType.Antiques) BuildAntiqueFloor(ctx, h, areaGo.transform, x0, x1);
            }
            int cartons = 0;
            foreach (var (seg, wgt) in segments)
            {
                seg.maxCartons = totalWeight > 0 ? Mathf.RoundToInt(s.targetCartons * wgt / totalWeight * 1.05f) : 0;
                seg.SyncCollider();
                seg.enabled = true;   // builds the instance data
                cartons += seg.CartonCount;
            }
            wr.generatedCartons = cartons;
            wr.generatedSegments = segments.Count;
        }

        static void BuildCage(GenContext ctx, HallLayout h, Transform parent, float x0, float x1)
        {
            var g = Group(parent, "Gitterkaefig");
            void Block(float z0, float z1, string label)
            {
                float ax0 = x0 - 1.4f, ax1 = x1 + 1.4f;
                var b = Group(g, label);
                FenceLine(ctx, b, new Vector3(ax0, h.F, z0), new Vector3(ax1, h.F, z0), -1);
                FenceLine(ctx, b, new Vector3(ax0, h.F, z1), new Vector3(ax1, h.F, z1), -1);
                FenceLine(ctx, b, new Vector3(ax0, h.F, z0), new Vector3(ax0, h.F, z1), 1);
                FenceLine(ctx, b, new Vector3(ax1, h.F, z0), new Vector3(ax1, h.F, z1), -1);
            }
            Block(h.southRows[0] - 2.1f, h.southRows[h.southRows.Count - 1] + 2.1f, "Sued");
            if (h.northRows.Count > 0) Block(h.northRows[0] - 2.1f, h.northRows[h.northRows.Count - 1] + 2.1f, "Nord");
        }

        /// <summary>Line of cage panels; gateIndex: -1 none, otherwise every Nth panel a locked gate (with signs).</summary>
        static void FenceLine(GenContext ctx, Transform parent, Vector3 a, Vector3 b, int gate)
        {
            var d = b - a;
            float len = d.magnitude;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 2.5f));
            float w = len / n;
            var rot = Quaternion.LookRotation(Vector3.Cross(Vector3.up, d.normalized));
            for (int i = 0; i < n; i++)
            {
                var p = a + d.normalized * (w * (i + 0.5f));
                bool isGate = gate > 0 && (i == n / 4 || i == 3 * n / 4);
                var go = ctx.Place(isGate ? "SM_Fence_Cage_Gate" : "SM_Fence_Cage", parent, p, rot, new Vector3(w / 2.5f, 1, 1));
                if (!isGate && i % 5 == 2)
                    ctx.Place(ctx.Chance(0.5f) ? "SM_Sign_Warning" : "SM_Sign_NoEntry", parent, p + Vector3.up * 1.8f + rot * Vector3.forward * 0.06f, rot);
            }
        }

        static void BuildAntiqueFloor(GenContext ctx, HallLayout h, Transform parent, float x0, float x1)
        {
            // wooden shelving islands and covered furniture along the mid aisle
            var g = Group(parent, "Moebelinseln");
            float z = (h.zMid0 + h.zMid1) * 0.5f;
            for (float x = x0 + 3; x < x1 - 3; x += ctx.R(3.5f, 6f))
            {
                string m = ctx.Pick(new[] { "SM_Furniture_Covered_Tall", "SM_Furniture_Covered_Low", "SM_Furniture_Covered_Chair", "SM_Crate_Long", "SM_Shelf_Wood", "SM_Crate_Wood" });
                ctx.Place(m, g, new Vector3(x, h.F, z + ctx.R(-1.8f, 1.8f)), ctx.R(0, 360));
            }
        }

        // ----------------------------------------------------------------------------------------
        static void BuildShipping(GenContext ctx, HallLayout h, Transform parent)
        {
            var area = parent.gameObject.AddComponent<WarehouseArea>();
            area.code = "V";
            area.displayName = "Versand";
            area.description = "Warenausgang · Laderampen & Förderanlagen";
            area.type = AreaType.Shipping;
            parent.position = new Vector3(0, h.F, (h.shipZ0 + h.shipZ1) * 0.5f);
            area.size = new Vector3(h.L, h.H, h.shipZ1 - h.shipZ0);
            area.gizmoColor = new Color(1, 0.8f, 0.2f, 0.25f);

            float depth = h.shipZ1 - h.shipZ0;
            float zConvA = h.zMin + depth * 0.36f;
            float zConvB = h.zMin + depth * 0.72f;
            float x0 = h.xMin + 40f, x1 = h.xMax - 40f;
            var conv = Group(parent, "Foerderbaender");
            int k = 0;
            for (float x = x0; x < x1; x += 3f, k++)
            {
                if (k % 20 == 19) continue; // walk-through gaps
                ctx.Place(k % 3 == 0 ? "SM_Conveyor_Belt" : "SM_Conveyor_Roller", conv, new Vector3(x + 1.5f, h.F, zConvA), 0);
            }
            k = 0;
            for (float x = x0 + 20; x < x1 - 20; x += 3f, k++)
            {
                ctx.Place("SM_Conveyor_Support_Tall", conv, new Vector3(x, h.F, zConvB), 0);
                ctx.Place("SM_Conveyor_Elevated", conv, new Vector3(x + 1.5f, h.F + 3.0f, zConvB), 0);
            }
            // staging lanes in front of the docks
            var stage = Group(parent, "Bereitstellung");
            for (int i = 0; i < h.nWallX; i++)
            {
                if (!IsDockSlot(h, i)) continue;
                float x = h.xMin + (i + 0.5f) * h.wallWX;
                for (int c = -1; c <= 1; c += 2)
                    for (int d = 0; d < 4; d++)
                    {
                        if (!ctx.Chance(0.45f)) continue;
                        var p = new Vector3(x + c * 0.75f, h.F, h.zMin + 3.2f + d * 1.45f);
                        string m = ctx.Pick(new[] { "SM_PalletLoad_Wrapped", "SM_PalletLoad_Boxes", "SM_PalletLoad_Wrapped", "SM_Pallet_Euro", "SM_Container_Mesh", "SM_PalletLoad_Sacks" });
                        ctx.Place(m, stage, p, 90f + ctx.R(-6, 6));
                    }
            }
            // packing stations
            var pack = Group(parent, "Packplaetze");
            for (float x = x0 + 10; x < x1 - 10; x += ctx.R(24, 36))
            {
                var p = new Vector3(x, h.F, zConvA + 2.4f);
                ctx.Place("SM_Table", pack, p, 0);
                ctx.Place("SM_Monitor_CRT", pack, p + new Vector3(0.3f, 0.75f, 0.1f), 180 + ctx.R(-15, 15));
                ctx.Place("SM_Paper_Stack", pack, p + new Vector3(-0.35f, 0.75f, 0), ctx.R(0, 360));
                ctx.Place("SM_Chair_Simple", pack, p + new Vector3(ctx.R(-0.4f, 0.4f), 0, 1.0f), 180 + ctx.R(-30, 30));
                ctx.Place(ctx.Chance(0.5f) ? "SM_Cart_Shelf" : "SM_Cart_Platform", pack, p + new Vector3(2.0f, 0, 0.4f), ctx.R(0, 360));
                ctx.Place("SM_Box_M", pack, p + new Vector3(0, 0.75f, -0.15f), ctx.R(0, 360));
            }
            // parked vehicles & loose equipment
            var eq = Group(parent, "Geraete");
            float zp0 = zConvB + 2.5f, zp1 = h.shipZ1 - 1.5f;
            string[] items = { "SM_Forklift", "SM_PalletJack", "SM_PalletJack", "SM_Cart_Platform", "SM_Pallet_Stack", "SM_Pallet_Stack", "SM_Container_Mesh",
                "SM_IBC_Tank", "SM_Barrel", "SM_Barrel", "SM_Container_Steel", "SM_PalletLoad_Wrapped", "SM_Bin_Plastic" };
            int count = Mathf.RoundToInt(h.L / 4f);
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3(ctx.R(h.xMin + 20, h.xMax - 10), h.F, ctx.R(zp0, zp1));
                if (NearColumn(h, p, 1.5f)) continue;
                ctx.Place(ctx.Pick(items), eq, p, ctx.R(0, 360));
            }
            // safety railings along the elevated conveyor
            var rail = Group(parent, "Gelaender");
            for (float x = x0 + 20; x < x1 - 20; x += 2f)
                if (ctx.Chance(0.85f)) ctx.Place("SM_Safety_Railing", rail, new Vector3(x + 1f, h.F, zConvB - 1.4f), 0);
        }

        static bool NearColumn(HallLayout h, Vector3 p, float r)
        {
            foreach (var x in h.colX)
                if (Mathf.Abs(p.x - x) < r)
                    foreach (var z in h.colZ)
                        if (Mathf.Abs(p.z - z) < r) return true;
            return false;
        }

        // ----------------------------------------------------------------------------------------
        static readonly (string name, string sign, AreaType type)[] RoomTypes =
        {
            ("Lagerbüro", "SM_Sign_Area_Buero", AreaType.Offices),
            ("Wartungsraum", "SM_Sign_Area_Wartung", AreaType.Maintenance),
            ("Pausenraum", "SM_Sign_Area_Pause", AreaType.Offices),
            ("Archivbüro", "SM_Sign_Area_Buero", AreaType.Offices),
            ("Serverraum", "SM_Sign_Area_Wartung", AreaType.Maintenance),
            ("Schichtleitung", "SM_Sign_Area_Buero", AreaType.Offices),
        };

        static void BuildSideRooms(GenContext ctx, HallLayout h, Transform parent)
        {
            if (h.roomCount <= 0) return;
            float xb = h.xMin, xf = h.roomsX1;   // back (hall wall) / front (hall side)
            for (int i = 0; i < h.roomCount; i++)
            {
                var rt = RoomTypes[i % RoomTypes.Length];
                float z0 = h.roomsZ0 + i * HallLayout.RoomWidth, z1 = z0 + HallLayout.RoomWidth;
                var room = new GameObject($"Raum_{i + 1:00}_{rt.name}");
                room.transform.SetParent(parent, false);
                room.transform.position = new Vector3((xb + xf) * 0.5f, h.F, (z0 + z1) * 0.5f);
                var area = room.AddComponent<WarehouseArea>();
                area.code = "R" + (i + 1);
                area.displayName = rt.name;
                area.description = "Nebenraum " + (i + 1);
                area.type = rt.type;
                area.size = new Vector3(xf - xb, 3.2f, HallLayout.RoomWidth);
                area.gizmoColor = new Color(0.4f, 1f, 0.5f, 0.25f);
                var t = room.transform;

                // front wall (faces +X / hall): window, door, window, wall
                string[] front = { "SM_Office_Wall_Window", "SM_Office_Wall_Door", "SM_Office_Wall_Window", "SM_Office_Wall" };
                for (int k = 0; k < 4; k++)
                    ctx.Place(front[k], t, new Vector3(xf, h.F, z0 + 1.25f + k * 2.5f), 90f);
                // side walls
                for (int k = 0; k < 5; k++)
                {
                    var x = xb + 1.25f + k * 2.5f;
                    if (i == 0) ctx.Place("SM_Office_Wall", t, new Vector3(x, h.F, z0), 180f);
                    ctx.Place("SM_Office_Wall", t, new Vector3(x, h.F, z1), 0f);
                }
                // floor & ceiling
                for (int a = 0; a < 5; a++)
                    for (int b = 0; b < 4; b++)
                    {
                        var p = new Vector3(xb + 1.25f + a * 2.5f, h.F, z0 + 1.25f + b * 2.5f);
                        ctx.Place("SM_Office_Floor", t, p, 0);
                        ctx.Place("SM_Office_Ceiling", t, p + Vector3.up * 3.2f, 0);
                    }
                // door sign
                ctx.Place(rt.sign, t, new Vector3(xf + 0.12f, h.F + 3.6f, z0 + 3.75f), 90f, Vector3.one * 0.32f);
                // light
                var state = ctx.Chance(0.25f) ? LampState.Flicker : ctx.Chance(0.15f) ? LampState.Broken : LampState.On;
                for (int l = 0; l < 2; l++)
                {
                    var lp = new Vector3((xb + xf) * 0.5f + (l == 0 ? -2.5f : 2.5f), h.F + 3.18f, (z0 + z1) * 0.5f);
                    ctx.Lamp(t, "SM_Lamp_Office", lp, Quaternion.identity, new Color(1f, 0.93f, 0.82f), 9f, 11f, 0, LightType.Point,
                        new Vector3(0, -0.3f, 0), l == 0, state, WHLayers.RLInterior);
                }
                FurnishRoom(ctx, h, t, i % RoomTypes.Length, xb, xf, z0, z1);
            }
        }

        static void FurnishRoom(GenContext ctx, HallLayout h, Transform t, int type, float xb, float xf, float z0, float z1)
        {
            float F = h.F;
            Vector3 P(float x, float z) => new Vector3(x, F, z);
            switch (type)
            {
                case 0: case 3: case 5: // offices
                    for (int k = 0; k < 3; k++)
                    {
                        var p = P(xb + 3f + k * 3.2f, z0 + 3.2f);
                        ctx.Place("SM_Desk_Office", t, p, 180);
                        ctx.Place("SM_Chair_Office", t, p + new Vector3(ctx.R(-0.3f, 0.3f), 0, 0.8f), ctx.R(140, 220));
                        ctx.Place("SM_Monitor_CRT", t, p + new Vector3(0.2f, 0.75f, -0.1f), 180 + ctx.R(-10, 10));
                        if (ctx.Chance(0.7f)) ctx.Place("SM_Paper_Stack", t, p + new Vector3(-0.5f, 0.75f, 0), ctx.R(0, 360));
                    }
                    for (int k = 0; k < 3; k++) ctx.Place("SM_Cabinet_File", t, P(xb + 0.5f, z1 - 1.2f - k * 0.55f), 90);
                    ctx.Place("SM_Whiteboard", t, new Vector3(xb + 6f, F + 1.6f, z1 - 0.08f), 180);
                    if (type == 3)
                        for (int k = 0; k < 4; k++) ctx.Place("SM_Shelf_Metal", t, P(xb + 2.5f + k * 1.1f, z1 - 0.4f), 180);
                    if (type == 5) ctx.Place("SM_Locker", t, P(xb + 0.4f, z0 + 7f), 90);
                    break;
                case 1: // maintenance
                    ctx.Place("SM_Workbench", t, P(xb + 0.5f, z0 + 3f), 90);
                    ctx.Place("SM_Workbench", t, P(xb + 0.5f, z0 + 6f), 90);
                    ctx.Place("SM_ToolCabinet", t, P(xb + 4f, z1 - 0.5f), 180);
                    ctx.Place("SM_ToolCabinet", t, P(xb + 5f, z1 - 0.5f), 180);
                    ctx.Place("SM_Shelf_Metal", t, P(xb + 8f, z1 - 0.35f), 180);
                    ctx.Place("SM_Shelf_Metal", t, P(xb + 9.1f, z1 - 0.35f), 180);
                    ctx.Place("SM_IBC_Tank", t, P(xb + 9f, z0 + 1.5f), ctx.R(-10, 10));
                    for (int k = 0; k < 3; k++) ctx.Place("SM_Barrel", t, P(xb + 6.5f + k * 0.65f, z0 + 0.6f), ctx.R(0, 360));
                    ctx.Place("SM_PalletJack", t, P(xb + 6f, z0 + 5f), ctx.R(0, 360));
                    break;
                case 2: // break room
                    for (int k = 0; k < 2; k++)
                    {
                        var p = P(xb + 4f + k * 3.5f, (z0 + z1) * 0.5f);
                        ctx.Place("SM_Table", t, p, 0);
                        for (int c = 0; c < 4; c++)
                            ctx.Place("SM_Chair_Simple", t, p + new Vector3(c < 2 ? -0.35f : 0.35f, 0, c % 2 == 0 ? -0.65f : 0.65f), (c % 2 == 0 ? 0 : 180) + ctx.R(-25, 25));
                    }
                    ctx.Place("SM_Vending_Machine", t, P(xb + 0.6f, z0 + 2f), 90);
                    ctx.Place("SM_Vending_Machine", t, P(xb + 0.6f, z0 + 3.2f), 90);
                    for (int k = 0; k < 3; k++) ctx.Place("SM_Locker", t, P(xb + 3f + k * 1.0f, z1 - 0.35f), 180);
                    break;
                case 4: // server room
                    for (int k = 0; k < 6; k++) ctx.Place("SM_Server_Rack", t, P(xb + 2f + k * 0.7f, (z0 + z1) * 0.5f), 0);
                    ctx.Place("SM_Desk_Office", t, P(xb + 8.5f, z0 + 2f), 180);
                    ctx.Place("SM_Monitor_CRT", t, P(xb + 8.6f, z0 + 2f) + Vector3.up * 0.75f, 180);
                    ctx.Place("SM_Chair_Office", t, P(xb + 8.5f, z0 + 2.9f), 160);
                    break;
            }
        }

        static void BuildWorkshop(GenContext ctx, HallLayout h, Transform parent)
        {
            float z0 = (h.roomCount > 0 ? h.roomsZ1 : h.storageZ0) + 4f, z1 = h.zMax - 4f;
            if (z1 - z0 < 8f) return;
            float xb = h.xMin + 0.5f, xf = h.roomsX1 > h.xMin ? h.roomsX1 : h.xMin + 12f;
            var area = parent.gameObject.AddComponent<WarehouseArea>();
            area.code = "W";
            area.displayName = "Verlassene Werkstatt";
            area.description = "Wartungsbereich · Hier wurde lange nicht mehr gearbeitet";
            area.type = AreaType.Maintenance;
            parent.position = new Vector3((xb + xf) * 0.5f, h.F, (z0 + z1) * 0.5f);
            area.size = new Vector3(xf - xb, 8, z1 - z0);
            for (float z = z0 + 1; z < z1 - 2; z += 4.5f)
            {
                ctx.Place(ctx.Chance(0.6f) ? "SM_Workbench" : "SM_Shelf_Metal", parent, new Vector3(xb + 0.5f, h.F, z), 90);
                if (ctx.Chance(0.5f)) ctx.Place("SM_ToolCabinet", parent, new Vector3(xb + 1.6f, h.F, z + 1.8f), 90 + ctx.R(-20, 20));
            }
            string[] items = { "SM_Barrel", "SM_IBC_Tank", "SM_Pallet_Stack", "SM_Cart_Platform", "SM_Tire_Stack", "SM_Cable_Reel", "SM_Container_Steel", "SM_Crate_Wood" };
            for (int i = 0; i < (int)((z1 - z0) * 0.6f); i++)
                ctx.Place(ctx.Pick(items), parent, new Vector3(ctx.R(xb + 3, xf - 1), h.F, ctx.R(z0, z1)), ctx.R(0, 360));
            ctx.Place("SM_Forklift", parent, new Vector3(xf - 3, h.F, (z0 + z1) * 0.5f), ctx.R(0, 360));
        }

        // ----------------------------------------------------------------------------------------
        static void Line(GenContext ctx, Transform p, Vector3 a, Vector3 b, string mat = "M_Line_Yellow", float seg = 6f, float width = 1f)
        {
            var d = b - a;
            float len = d.magnitude;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / seg));
            float w = len / n;
            var rot = Quaternion.LookRotation(Vector3.Cross(d.normalized, Vector3.up));
            for (int i = 0; i < n; i++)
            {
                var go = ctx.Place("SM_Floor_Line", p, a + d.normalized * (w * (i + 0.5f)), rot, new Vector3(w, 1, width));
                if (mat != "M_Line_Yellow") SetMaterial(go, "M_Line_Yellow", MaterialFactory.Get(mat));
            }
        }

        static void BuildMarkings(GenContext ctx, HallLayout h, Transform parent)
        {
            float F = h.F;
            float x0 = h.roomsX1 + 0.5f, x1 = h.xMax - 0.5f;
            Line(ctx, parent, new Vector3(h.xMin + 0.5f, F, h.zMain - HallLayout.MainHalf), new Vector3(x1, F, h.zMain - HallLayout.MainHalf));
            Line(ctx, parent, new Vector3(h.xMin + 0.5f, F, h.zMain + HallLayout.MainHalf), new Vector3(x1, F, h.zMain + HallLayout.MainHalf));
            Line(ctx, parent, new Vector3(h.xMin + 0.5f, F, h.zMain), new Vector3(x1, F, h.zMain), "M_Line_White", 6f, 0.6f);
            Line(ctx, parent, new Vector3(x0, F, h.zMid0 + 0.3f), new Vector3(x1, F, h.zMid0 + 0.3f));
            Line(ctx, parent, new Vector3(x0, F, h.zMid1 - 0.3f), new Vector3(x1, F, h.zMid1 - 0.3f));
            for (int a = 0; a <= h.areas.Count; a++)
            {
                float xc = a == 0 ? h.areas[0].x0 - HallLayout.CrossAisle * 0.5f - 0.6f : a == h.areas.Count ? h.areas[a - 1].x1 + 2f : (h.areas[a - 1].x1 + h.areas[a].x0) * 0.5f;
                Line(ctx, parent, new Vector3(xc - 2.6f, F, h.storageZ0 + 0.3f), new Vector3(xc - 2.6f, F, h.storageZ1), "M_Line_Yellow");
                Line(ctx, parent, new Vector3(xc + 2.6f, F, h.storageZ0 + 0.3f), new Vector3(xc + 2.6f, F, h.storageZ1), "M_Line_Yellow");
                ctx.Place("SM_Floor_Hatch", parent, new Vector3(xc, F, h.zMain + HallLayout.MainHalf + 1.2f), 0, new Vector3(2.4f, 1, 0.9f));
            }
            // shipping lanes in front of docks
            for (int i = 0; i < h.nWallX; i++)
            {
                if (!IsDockSlot(h, i)) continue;
                float x = h.xMin + (i + 0.5f) * h.wallWX;
                Line(ctx, parent, new Vector3(x - 1.6f, F, h.zMin + 2.6f), new Vector3(x - 1.6f, F, h.zMin + 9f), "M_Line_White", 6.4f, 0.8f);
                Line(ctx, parent, new Vector3(x + 1.6f, F, h.zMin + 2.6f), new Vector3(x + 1.6f, F, h.zMin + 9f), "M_Line_White", 6.4f, 0.8f);
                ctx.Place("SM_Floor_Hatch", parent, new Vector3(x, F, h.zMin + 1.6f), 0, new Vector3(1.6f, 1, 0.35f));
            }
            // stains
            var st = Group(parent, "Flecken");
            string[] stains = { "SM_Floor_Stain_A", "SM_Floor_Stain_B", "SM_Floor_Stain_C", "SM_Floor_Stain_D" };
            int n = Mathf.RoundToInt(h.L * h.W / 140f);
            for (int i = 0; i < n; i++)
            {
                var p = new Vector3(ctx.R(h.xMin + 2, h.xMax - 2), F + ctx.R(0, 0.001f), ctx.R(h.zMin + 2, h.zMax - 2));
                float s = ctx.R(0.4f, 2.6f);
                ctx.Place(ctx.Pick(stains), st, p, ctx.R(0, 360), new Vector3(s, 1, s * ctx.R(0.6f, 1.4f)));
            }
        }

        static void BuildDebris(GenContext ctx, HallLayout h, Transform parent)
        {
            // fallen cartons, abandoned pallet jacks and carts in the aisles → "abandoned, not destroyed"
            string[] boxes = { "SM_Box_M", "SM_Box_S", "SM_Box_L", "SM_Box_Cube", "SM_Box_Flat" };
            var rows = new List<float>(h.AllRows);
            int n = Mathf.RoundToInt(h.L * 0.5f);
            for (int i = 0; i < n; i++)
            {
                int r = ctx.RI(0, rows.Count - 1);
                float z = (rows[r] + rows[r + 1]) * 0.5f;
                if (Mathf.Abs(rows[r + 1] - rows[r]) > h.pitch + 0.1f) continue; // skip mid aisle gap
                float x = ctx.R(h.areas[0].x0, h.areas[h.areas.Count - 1].x1);
                var p = new Vector3(x, h.F, z + ctx.R(-1.2f, 1.2f));
                if (ctx.Chance(0.12f))
                    ctx.Place(ctx.Chance(0.5f) ? "SM_PalletJack" : "SM_Cart_Platform", parent, p, ctx.R(0, 360));
                else
                {
                    string m = ctx.Pick(boxes);
                    var e = ctx.lib.Get(m);
                    bool tipped = ctx.Chance(0.35f);
                    var rot = tipped ? Quaternion.Euler(90, ctx.R(0, 360), 0) : Quaternion.Euler(0, ctx.R(0, 360), 0);
                    if (tipped && e != null) p.y += e.bounds.size.z * 0.5f;
                    ctx.Place(m, parent, p, rot);
                }
            }
        }

        // ----------------------------------------------------------------------------------------
        static void BuildLighting(GenContext ctx, HallLayout h, Transform parent)
        {
            var s = ctx.s;
            var lamps = Group(parent, "Hallenleuchten");
            float mountY = h.F + h.H - 2.2f;
            var lines = new List<float> { h.zMain, (h.zMid0 + h.zMid1) * 0.5f, h.storageZ1 + 4f };
            void AisleLines(List<float> rows)
            {
                for (int k = 0; k < rows.Count - 1; k++) lines.Add((rows[k] + rows[k + 1]) * 0.5f);
            }
            AisleLines(h.southRows);
            AisleLines(h.northRows);
            for (float z = h.zMin + 6f; z < h.shipZ1 - 3f; z += 12f) lines.Add(z);

            int idx = 0;
            foreach (var z in lines)
            {
                bool shipping = z < h.shipZ1;
                bool mainLine = Mathf.Abs(z - h.zMain) < 0.1f;
                int along = 0;
                for (float x = h.xMin + s.lampSpacing * 0.5f; x < h.xMax; x += s.lampSpacing, along++)
                {
                    if (h.InRooms(x, z)) continue;
                    int a = h.AreaIndexAt(x);
                    bool inArea = a >= 0 && h.InStorage(z) && !mainLine;
                    var def = inArea ? DefFor(a) : null;
                    Color col = def != null ? def.lightColor : shipping ? new Color(0.88f, 0.93f, 1f) : new Color(0.86f, 0.92f, 1f);
                    float intensity = def != null ? def.lightIntensity : shipping ? 2100f : 1900f;
                    float brokenP = s.brokenLampRatio * (def != null ? def.broken : 0.7f);
                    float flickerP = s.flickerLampRatio * (def != null ? def.flicker : 0.8f);
                    // larger dark patches: some stretches are completely dead
                    float patch = Mathf.PerlinNoise(x * 0.012f + 17.3f, z * 0.03f + 3.1f);
                    var state = (patch > 0.72f || ctx.Chance(brokenP)) ? LampState.Broken : ctx.Chance(flickerP) ? LampState.Flicker : LampState.On;
                    if (def != null && def.type == AreaType.HighBay && along % 2 == 1) state = LampState.Broken;
                    bool withLight = along % 2 == 0 || state == LampState.Flicker;
                    var lamp = ctx.Lamp(lamps, "SM_Lamp_HighBay", new Vector3(x, mountY, z), Quaternion.Euler(0, ctx.R(0, 360), 0),
                        col, intensity, h.H + 12f, 118f, LightType.Spot, new Vector3(0, -1.7f, 0), withLight, state, WHLayers.RLInterior);
                    if (lamp != null) lamp.priority = mainLine ? 1.3f : 1f;
                    idx++;
                }
            }
            // emergency red lamps in the locked area
            for (int a = 0; a < h.areas.Count; a++)
            {
                if (DefFor(a).type != AreaType.Locked) continue;
                var (x0, x1) = h.areas[a];
                for (float x = x0; x < x1; x += 18f)
                {
                    var l = AddLight(lamps, "Notlicht", LightType.Point, new Vector3(x, h.F + 4f, (h.zMid0 + h.zMid1) * 0.5f), Quaternion.identity,
                        new Color(1f, 0.12f, 0.06f), 6f, 14f, 0, WHLayers.RLInterior);
                    var il = l.gameObject.AddComponent<IndustrialLamp>();
                    il.lightSource = l;
                    il.baseIntensity = 6f;
                    il.state = ctx.Chance(0.4f) ? LampState.Flicker : LampState.On;
                    l.enabled = false;
                }
            }
            BuildDaylight(ctx, h, Group(parent, "Tageslicht"));
        }

        public static readonly Quaternion SunRotation = Quaternion.Euler(24f, 62f, 0f);

        static void BuildDaylight(GenContext ctx, HallLayout h, Transform parent)
        {
            var dir = SunRotation * Vector3.forward;   // direction the light travels
            var shaftMat = MaterialFactory.Get("M_LightShaft_Sun");
            var coldMat = MaterialFactory.Get("M_LightShaft_Cold");
            int r = h.nWallRows >= 3 ? h.nWallRows - 2 : h.nWallRows - 1;
            float wy = h.F + r * h.wallRowH + 4f * h.wallRowH / 8f;
            int n = 0;
            // south windows (sun comes from the south-west)
            for (int i = 0; i < h.nWallX; i++)
            {
                if (i % 3 == 2 || !ctx.Chance(0.45f)) continue;
                var p = new Vector3(h.xMin + (i + 0.5f) * h.wallWX, wy, h.zMin + 0.1f);
                Shaft(ctx, parent, p, dir, new Vector2(h.wallWX - 0.6f, 2.6f), wy - h.F, shaftMat, n++ % 3 == 0);
            }
            // west windows
            for (int i = 0; i < h.nWallZ; i++)
            {
                if (i % 3 == 2 || i == h.westDoorSlot || i == h.westDoorSlot + 1 || !ctx.Chance(0.55f)) continue;
                var p = new Vector3(h.xMin + 0.1f, wy, h.zMin + (i + 0.5f) * h.wallWZ);
                Shaft(ctx, parent, p, dir, new Vector2(h.wallWZ - 0.6f, 2.6f), wy - h.F, shaftMat, n++ % 3 == 0);
            }
            // skylights: soft cold shafts
            int nx = Mathf.CeilToInt(h.L / 12f), nz = Mathf.CeilToInt(h.W / 12f);
            float sx = h.L / (nx * 12f), sz = h.W / (nz * 12f);
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    if (!IsSkylight(i, j, nx, nz) || !ctx.Chance(0.35f)) continue;
                    var p = new Vector3(h.xMin + (i + 0.5f) * 12f * sx, h.F + h.H + 0.6f, h.zMin + (j + 0.5f) * 12f * sz);
                    var d = Vector3.Lerp(Vector3.down, dir, 0.35f).normalized;
                    var go = new GameObject("Skylight_Shaft");
                    go.transform.SetParent(parent, false);
                    go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(d, Vector3.forward));
                    var ls = go.AddComponent<LightShaft>();
                    ls.startSize = new Vector2(2.8f, 11f * sz);
                    ls.endSize = new Vector2(5f, 13f * sz);
                    ls.length = (h.H + 0.6f) / Mathf.Max(0.2f, -d.y);
                    go.GetComponent<MeshRenderer>().sharedMaterial = coldMat;
                    go.GetComponent<MeshRenderer>().renderingLayerMask = WHLayers.RLInterior;
                }
        }

        static void Shaft(GenContext ctx, Transform parent, Vector3 p, Vector3 dir, Vector2 size, float heightAboveFloor, Material mat, bool withLight)
        {
            var go = new GameObject("Window_Shaft");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(dir, Vector3.up));
            var ls = go.AddComponent<LightShaft>();
            ls.startSize = size;
            ls.endSize = size * 1.35f;
            ls.length = Mathf.Min(95f, heightAboveFloor / Mathf.Max(0.15f, -dir.y) * 1.05f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.renderingLayerMask = WHLayers.RLInterior;
            if (withLight)
            {
                var l = AddLight(go.transform, "SunPatch", LightType.Spot, p, Quaternion.LookRotation(dir), new Color(1f, 0.8f, 0.58f),
                    2600f, ls.length + 15f, 16f, WHLayers.RLInterior);
                l.enabled = false;
                var il = go.AddComponent<IndustrialLamp>();
                il.lightSource = l;
                il.baseIntensity = 2600f;
                il.priority = 1.6f;
            }
        }

        // ----------------------------------------------------------------------------------------
        static void BuildSignage(GenContext ctx, HallLayout h, Transform parent)
        {
            float F = h.F;
            for (int a = 0; a < h.areas.Count; a++)
            {
                var def = DefFor(a);
                var (x0, x1) = h.areas[a];
                ctx.Place(def.sign, parent, new Vector3(x0 + 2f, F + 9.5f, h.zMain), 90f);
                ctx.Place(def.sign, parent, new Vector3(x0 + 2f, F + 9.5f, (h.zMid0 + h.zMid1) * 0.5f), 90f);
                // aisle boards at the west end of every aisle of the area
                var rows = new List<float>(h.AllRows);
                int aisleNo = 1;
                char code = (char)('A' + a);
                for (int k = 0; k < rows.Count - 1; k++)
                {
                    if (rows[k + 1] - rows[k] > h.pitch + 0.1f) continue;
                    float z = (rows[k] + rows[k + 1]) * 0.5f;
                    var p = new Vector3(x0 - 1.0f, F + Mathf.Min(6.5f, h.H * 0.3f), z);
                    var rot = Quaternion.Euler(0, 90, 0);
                    ctx.Place("SM_Sign_AisleBoard", parent, p, rot);
                    string label = code + aisleNo.ToString("00");
                    PlaceNumber(ctx, parent, label, p + rot * new Vector3(0, -0.05f, 0.035f), rot, 0.9f, WHLayers.RLInterior);
                    var back = rot * Quaternion.Euler(0, 180, 0);
                    PlaceNumber(ctx, parent, label, p + rot * new Vector3(0, -0.05f, -0.035f), back, 0.9f, WHLayers.RLInterior);
                    aisleNo++;
                }
            }
            ctx.Place("SM_Sign_Area_Versand", parent, new Vector3(0, F + 9.5f, (h.shipZ0 + h.shipZ1) * 0.5f + 4f), 0);
            ctx.Place("SM_Sign_Area_Versand", parent, new Vector3(h.xMin + 60f, F + 9.5f, (h.shipZ0 + h.shipZ1) * 0.5f + 4f), 0);
            if (h.roomCount > 0) ctx.Place("SM_Sign_Area_Wartung", parent, new Vector3(h.xMin + 6f, F + 8f, h.zMax - 6f), 0);
        }
    }
}
