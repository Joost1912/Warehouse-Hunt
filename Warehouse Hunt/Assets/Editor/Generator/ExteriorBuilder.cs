using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WarehouseHunt.Lighting;
using WarehouseHunt.World;
using static WarehouseHunt.EditorTools.GenContext;

namespace WarehouseHunt.EditorTools
{
    /// <summary>The industrial site around the main hall: roads, yards, admin, more halls, fences, vehicles, lights.</summary>
    public static class ExteriorBuilder
    {
        const uint EXT = WHLayers.RLExterior;

        public class Site
        {
            public float fx0, fx1, fz0, fz1, gateX, roadZ;
            public Vector3 spawn;
            public Quaternion spawnRot;
        }

        public static Site Build(GenContext ctx, HallLayout h, Transform root)
        {
            var s = ctx.s;
            var site = new Site
            {
                fx0 = h.xMin - 135f,
                fx1 = h.xMax + (s.buildNeighbourHalls ? 230f : 60f),
                fz0 = h.zMin - 75f,
                fz1 = h.zMax + (s.buildNeighbourHalls ? 140f : 50f),
            };
            site.gateX = h.xMin - 40f;
            site.roadZ = site.fz0 - 14f;

            var area = root.gameObject.AddComponent<WarehouseArea>();
            area.code = "G";
            area.displayName = "Werksgelände Nordwerk";
            area.description = "Außenbereich";
            area.type = AreaType.Exterior;
            area.size = new Vector3(site.fx1 - site.fx0 + 200, 80, site.fz1 - site.fz0 + 200);
            root.position = new Vector3((site.fx0 + site.fx1) * 0.5f, 0, (site.fz0 + site.fz1) * 0.5f);
            area.gizmoColor = new Color(0.5f, 0.5f, 0.5f, 0.1f);

            BuildGround(ctx, h, site, Group(root, "Boden"));
            BuildAdmin(ctx, h, site, Group(root, "Verwaltung"));
            BuildParking(ctx, h, site, Group(root, "Parkplatz"));
            BuildTruckYard(ctx, h, site, Group(root, "LKW_Hof"));
            if (s.buildNeighbourHalls)
            {
                BuildShell(ctx, Group(root, "Halle_2"), new Rect(h.xMax + 40f, -70f, 160f, 140f), 22f, "M_Cladding_Blue", Vector3.left, "SM_Text_Halle2");
                BuildShell(ctx, Group(root, "Halle_3"), new Rect(-160f, h.zMax + 50f, 120f, 70f), 16f, "M_Cladding_Red", Vector3.back, "SM_Text_Halle3");
                BuildContainerYard(ctx, h, site, Group(root, "Containerlager"));
            }
            BuildFence(ctx, h, site, Group(root, "Zaun_und_Tor"));
            BuildLights(ctx, h, site, Group(root, "Aussenbeleuchtung"));
            BuildProps(ctx, h, site, Group(root, "Aussen_Details"));
            BuildFacadeText(ctx, h, Group(root, "Beschriftung"));
            BuildTrees(ctx, h, site, Group(root, "Baeume"));

            site.spawn = new Vector3(h.xMin - 42f, 0.1f, h.WestDoorCenterZ - 3f);
            site.spawnRot = Quaternion.Euler(0, 82f, 0);
            return site;
        }

        // ----------------------------------------------------------------------------------------
        public static GameObject Surface(Transform parent, string name, Rect r, float y, string mat, float uv, int layer = WHLayers.Exterior)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(r.center.x, y, r.center.y);
            go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialFactory.Get(mat);
            mr.renderingLayerMask = EXT;
            var col = go.AddComponent<BoxCollider>();
            var ps = go.AddComponent<ProceduralSurface>();
            ps.size = r.size;
            ps.uvScale = uv;
            ps.thickness = 0.12f;
            ps.subdivisions = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(r.width, r.height) / 40f), 1, 40);
            ps.Build();
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic);
            return go;
        }

        static Rect R(float x0, float z0, float x1, float z1) => Rect.MinMaxRect(Mathf.Min(x0, x1), Mathf.Min(z0, z1), Mathf.Max(x0, x1), Mathf.Max(z0, z1));

        static void BuildGround(GenContext ctx, HallLayout h, Site site, Transform p)
        {
            Surface(p, "Gelaende", R(-1600, -1600, 1600, 1600), -0.02f, "M_Ground", 0.08f);
            // aprons and roads (each slightly higher to avoid z-fighting)
            Surface(p, "LKW_Hof_Asphalt", R(h.xMin - 30, site.fz0 + 2, h.xMax + 30, h.zMin - 0.3f), 0.02f, "M_Asphalt", 0.08f);
            Surface(p, "Vorplatz_West", R(h.xMin - 48, h.zMin - 0.3f, h.xMin - 0.3f, h.zMax + 18), 0.025f, "M_Asphalt", 0.08f);
            Surface(p, "Strasse_Nord", R(h.xMin - 48, h.zMax + 0.3f, h.xMax + 30, h.zMax + 18), 0.022f, "M_Asphalt", 0.08f);
            Surface(p, "Strasse_Ost", R(h.xMax + 0.3f, site.fz0 + 2, h.xMax + 30, h.zMax + 18), 0.024f, "M_Asphalt", 0.08f);
            Surface(p, "Betonstreifen_Halle", R(h.xMin - 2.5f, h.zMin - 2.5f, h.xMax + 2.5f, h.zMax + 2.5f), 0.03f, "M_Concrete", 0.2f);
            Surface(p, "Oeffentliche_Strasse", R(-1600, site.roadZ - 6, 1600, site.roadZ + 6), 0.02f, "M_Asphalt", 0.08f);
            Surface(p, "Zufahrt", R(site.gateX - 8, site.roadZ, site.gateX + 8, site.fz0 + 4), 0.028f, "M_Asphalt", 0.08f);
            Surface(p, "Zufahrt_Intern", R(site.gateX - 8, site.fz0, site.gateX + 8, h.zMax + 18), 0.026f, "M_Asphalt", 0.08f);
            // road markings
            var mk = Group(p, "Markierungen");
            for (float x = -900; x < 900; x += 12f)
                ctx.Place("SM_Floor_Line", mk, new Vector3(x, 0.03f, site.roadZ), 0, new Vector3(5f, 1, 1.1f), EXT);
            for (float x = h.xMin - 20; x < h.xMax + 20; x += 4.2f)
            {
                var go = ctx.Place("SM_Floor_Line", mk, new Vector3(x + 2.1f, 0.035f, site.fz0 + 15f), 90f, new Vector3(14f, 1, 1.2f), EXT);
                SetMaterial(go, "M_Line_Yellow", MaterialFactory.Get("M_Line_White"));
            }
        }

        // ----------------------------------------------------------------------------------------
        static void BuildAdmin(GenContext ctx, HallLayout h, Site site, Transform p)
        {
            // 3-storey office block, long side along Z, entrance facing west
            float x0 = h.xMin - 72f, x1 = x0 + 18f, z0 = h.zMin + 28f;
            int nz = 13, nx = 5, floors = 3;
            float fw = 3.6f, fh = 3.5f;
            float z1 = z0 + nz * fw;
            x1 = x0 + nx * fw;
            for (int f = 0; f < floors; f++)
            {
                float y = 0.15f + f * fh;
                for (int i = 0; i < nz; i++)
                {
                    float z = z0 + (i + 0.5f) * fw;
                    string west = (f == 0 && i == nz / 2) ? "SM_Facade_Entrance" : (i % 4 == 0 ? "SM_Facade_Solid" : "SM_Facade_Window");
                    Facade(ctx, p, west, new Vector3(x0, y, z), -90f);
                    Facade(ctx, p, i % 4 == 0 ? "SM_Facade_Solid" : "SM_Facade_Window", new Vector3(x1, y, z), 90f);
                }
                for (int i = 0; i < nx; i++)
                {
                    float x = x0 + (i + 0.5f) * fw;
                    Facade(ctx, p, i % 2 == 0 ? "SM_Facade_Window" : "SM_Facade_Solid", new Vector3(x, y, z0), 180f);
                    Facade(ctx, p, i % 2 == 0 ? "SM_Facade_Window" : "SM_Facade_Solid", new Vector3(x, y, z1), 0f);
                }
            }
            float top = 0.15f + floors * fh;
            for (float x = x0 + 3; x < x1; x += 6)
                for (float z = z0 + 3; z < z1; z += 6)
                    ctx.Place("SM_Roof_Flat", p, new Vector3(x, top, z), 0, null, EXT);
            for (float z = z0 + 3; z < z1; z += 6)
            {
                ctx.Place("SM_Parapet", p, new Vector3(x0, top, z), 90f, null, EXT);
                ctx.Place("SM_Parapet", p, new Vector3(x1, top, z), 90f, null, EXT);
            }
            for (float x = x0 + 3; x < x1; x += 6)
            {
                ctx.Place("SM_Parapet", p, new Vector3(x, top, z0), 0f, null, EXT);
                ctx.Place("SM_Parapet", p, new Vector3(x, top, z1), 0f, null, EXT);
            }
            ctx.Place("SM_Roof_Vent", p, new Vector3(x0 + 9, top, z0 + 10), 0, null, EXT);
            ctx.Place("SM_Roof_Vent", p, new Vector3(x0 + 9, top, z1 - 10), 90, null, EXT);
            ctx.Place("SM_Text_Verwaltung", p, new Vector3(x0 - 0.35f, fh + 0.4f, (z0 + z1) * 0.5f), -90f, null, EXT);
            ctx.Place("SM_Text_Company", p, new Vector3(x0 - 0.35f, top + 2.2f, (z0 + z1) * 0.5f), -90f, null, EXT);
            Collider(p, "Collider_Verwaltung", new Vector3((x0 + x1) * 0.5f, top * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, top, z1 - z0), WHLayers.Exterior);
            Surface(p, "Gehweg", R(x0 - 8, z0 - 4, x0, z1 + 4), 0.06f, "M_Concrete", 0.25f);
        }

        static void Facade(GenContext ctx, Transform p, string model, Vector3 pos, float yaw)
        {
            var go = ctx.Place(model, p, pos, yaw, null, EXT);
            if (go != null && model == "SM_Facade_Window" && ctx.Chance(0.28f))
                SetMaterial(go, "M_Glass_Facade", MaterialFactory.Get("M_Glass_Facade_Lit"));
        }

        // ----------------------------------------------------------------------------------------
        static void BuildParking(GenContext ctx, HallLayout h, Site site, Transform p)
        {
            float x0 = site.fx0 + 12f, x1 = h.xMin - 80f;
            float z0 = h.zMin + 10f, z1 = h.zMin + 120f;
            if (x1 - x0 < 15) return;
            Surface(p, "Parkplatz", R(x0, z0, x1, z1), 0.03f, "M_Asphalt", 0.08f);
            string[] cars = { "SM_Car_Sedan", "SM_Car_Sedan", "SM_Car_Sedan", "SM_Van" };
            string[] paint = { "M_Vehicle_Red", "M_Vehicle_Blue", "M_Vehicle_White", "M_Paint_Gray", "M_Paint_Green", "M_Paint_Black" };
            for (float x = x0 + 6; x < x1 - 4; x += 16f)
                for (float z = z0 + 2; z < z1 - 3; z += 2.7f)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float cx = x + side * 3f;
                        var go = ctx.Place("SM_Floor_Line", p, new Vector3(cx, 0.045f, z - 1.35f), 0, new Vector3(5f, 1, 1f), EXT);
                        SetMaterial(go, "M_Line_Yellow", MaterialFactory.Get("M_Line_White"));
                        if (ctx.Chance(0.3f))
                        {
                            var car = ctx.Place(ctx.Pick(cars), p, new Vector3(cx - side * 2.2f, 0.03f, z), side > 0 ? -90f : 90f, null, EXT);
                            if (car != null)
                            {
                                car.transform.Rotate(0, ctx.R(-3, 3), 0);
                                SetMaterial(car, "M_Vehicle_Red", MaterialFactory.Get(ctx.Pick(paint)));
                            }
                        }
                    }
                }
        }

        // ----------------------------------------------------------------------------------------
        static void BuildTruckYard(GenContext ctx, HallLayout h, Site site, Transform p)
        {
            string[] trailerPaint = { "M_Vehicle_White", "M_Vehicle_White", "M_Vehicle_Blue", "M_Container_Gray", "M_Vehicle_Red" };
            string[] cabPaint = { "M_Vehicle_Blue", "M_Vehicle_White", "M_Vehicle_Red", "M_Vehicle_Yellow", "M_Container_Green" };
            for (int i = 0; i < h.nWallX; i++)
            {
                if (!WarehouseBuilder.IsDockSlot(h, i) || !ctx.Chance(0.42f)) continue;
                float x = h.xMin + (i + 0.5f) * h.wallWX;
                var fwd = Vector3.back;
                var pivot = new Vector3(x, 0, h.zMin - 0.35f - 0.65f - 13.6f);
                var tr = ctx.Place("SM_Truck_Trailer", p, pivot, 180f, null, EXT);
                SetMaterial(tr, "M_Vehicle_White", MaterialFactory.Get(ctx.Pick(trailerPaint)));
                if (ctx.Chance(0.35f))
                {
                    var cab = ctx.Place("SM_Truck_Tractor", p, pivot + fwd * 3.3f, 180f, null, EXT);
                    SetMaterial(cab, "M_Vehicle_Blue", MaterialFactory.Get(ctx.Pick(cabPaint)));
                }
            }
            // parked trailers along the south edge of the yard
            for (float x = h.xMin + 10; x < h.xMax - 10; x += 4.2f)
            {
                if (!ctx.Chance(0.55f)) continue;
                var tr = ctx.Place("SM_Truck_Trailer", p, new Vector3(x, 0, site.fz0 + 22f), ctx.R(-1.5f, 1.5f), null, EXT);
                SetMaterial(tr, "M_Vehicle_White", MaterialFactory.Get(ctx.Pick(trailerPaint)));
            }
            // a few lone tractors
            for (int i = 0; i < 6; i++)
            {
                var cab = ctx.Place("SM_Truck_Tractor", p, new Vector3(ctx.R(h.xMin, h.xMax), 0, site.fz0 + ctx.R(28, 34)), ctx.R(70, 110), null, EXT);
                SetMaterial(cab, "M_Vehicle_Blue", MaterialFactory.Get(ctx.Pick(cabPaint)));
            }
        }

        // ----------------------------------------------------------------------------------------
        /// <summary>Closed hall shell (exterior only): walls, docks on one face, roof, parapet, sign.</summary>
        static void BuildShell(GenContext ctx, Transform p, Rect r, float height, string cladding, Vector3 dockFace, string text)
        {
            var mat = MaterialFactory.Get(cladding);
            int rows = Mathf.CeilToInt(height / 8f);
            float rowH = height / rows;
            void SideWall(Vector3 a, Vector3 b, Vector3 outward, bool docks)
            {
                var d = b - a;
                int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 6f));
                float w = d.magnitude / n;
                var rot = Quaternion.LookRotation(outward);
                for (int i = 0; i < n; i++)
                {
                    var c = a + d.normalized * (w * (i + 0.5f));
                    for (int k = 0; k < rows; k++)
                    {
                        string kind = k == 0 && docks && i % 2 == 1 && i > 1 && i < n - 2 ? "Dock" : (k == rows - 1 && rows > 1 && i % 3 == 1 ? "Window" : "Plain");
                        var go = ctx.Place("SM_Wall_Outer_" + kind, p, c + Vector3.up * (1.2f + k * rowH), rot, new Vector3(w / 6f, rowH / 8f, 1), EXT);
                        SetMaterial(go, "M_Cladding", mat);
                        if (kind == "Dock")
                        {
                            ctx.Place("SM_RollUp_Curtain_Dock", p, c - outward * 0.2f + Vector3.up * 1.2f, rot, null, EXT);
                            ctx.Place("SM_Dock_Shelter", p, c + Vector3.up * 1.2f, rot, null, EXT);
                        }
                    }
                    ctx.Place("SM_Wall_Plinth", p, c + outward * 0.15f, rot, new Vector3(w / 6f, 1, 1), EXT);
                    var cop = ctx.Place("SM_Wall_Coping", p, c - outward * 0.05f + Vector3.up * (1.2f + height), rot, new Vector3(w / 6f, 1, 1), EXT);
                    SetMaterial(cop, "M_Cladding", mat);
                }
            }
            var A = new Vector3(r.xMin, 0, r.yMin); var B = new Vector3(r.xMax, 0, r.yMin);
            var C = new Vector3(r.xMax, 0, r.yMax); var D = new Vector3(r.xMin, 0, r.yMax);
            SideWall(A, B, Vector3.back, dockFace == Vector3.back);
            SideWall(D, C, Vector3.forward, dockFace == Vector3.forward);
            SideWall(A, D, Vector3.left, dockFace == Vector3.left);
            SideWall(B, C, Vector3.right, dockFace == Vector3.right);
            int nx = Mathf.CeilToInt(r.width / 12f), nz = Mathf.CeilToInt(r.height / 12f);
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    var pos = new Vector3(r.xMin + (i + 0.5f) * r.width / nx, 1.2f + height + 0.6f, r.yMin + (j + 0.5f) * r.height / nz);
                    bool sky = j % 3 == 1 && i % 4 != 3;
                    var go = ctx.Place(sky ? "SM_Roof_Outer_Skylight" : "SM_Roof_Outer", p, pos, 0, new Vector3(r.width / nx / 12f, 1, r.height / nz / 12f), EXT);
                    SetMaterial(go, "M_Cladding", MaterialFactory.Get("M_Cladding"));
                }
            Collider(p, "Collider", new Vector3(r.center.x, (height + 1.2f) * 0.5f, r.center.y), new Vector3(r.width + 0.6f, height + 1.2f, r.height + 0.6f), WHLayers.Exterior);
            Surface(p, "Betonstreifen", new Rect(r.xMin - 3, r.yMin - 3, r.width + 6, r.height + 6), 0.03f, "M_Concrete", 0.2f);
            // big letters on the dock face
            var face = new Vector3(r.center.x, 0, r.center.y) + Vector3.Scale(dockFace, new Vector3(r.width * 0.5f + 0.6f, 0, r.height * 0.5f + 0.6f));
            ctx.Place(text, p, face + Vector3.up * (height - 3f), Quaternion.LookRotation(dockFace), null, EXT);
            // apron in front of the docks
            var apron = dockFace == Vector3.left ? new Rect(r.xMin - 40, r.yMin, 40, r.height) : new Rect(r.xMin, r.yMin - 40, r.width, 40);
            Surface(p, "Vorfeld", apron, 0.021f, "M_Asphalt", 0.08f);
        }

        // ----------------------------------------------------------------------------------------
        static void BuildContainerYard(GenContext ctx, HallLayout h, Site site, Transform p)
        {
            float x0 = h.xMax + 45f, x1 = h.xMax + 205f, z0 = 95f, z1 = site.fz1 - 12f;
            if (z1 - z0 < 20) return;
            Surface(p, "Schotterflaeche", R(x0 - 5, z0 - 5, x1 + 5, z1 + 5), 0.02f, "M_Asphalt", 0.08f);
            string[] paint = { "M_Container_Red", "M_Container_Blue", "M_Container_Green", "M_Container_Gray", "M_Container_Orange" };
            for (float z = z0; z < z1 - 3; z += 6.5f)
                for (float x = x0; x < x1 - 12; x += ctx.R(12.8f, 14f))
                {
                    if (ctx.Chance(0.15f)) continue;
                    int stack = ctx.RI(1, 4);
                    bool forty = ctx.Chance(0.7f);
                    for (int k = 0; k < stack; k++)
                    {
                        var pos = new Vector3(x + 12.2f + ctx.R(-0.15f, 0.15f), k * 2.59f, z + ctx.R(-0.1f, 0.1f));
                        var go = ctx.Place(forty ? "SM_ShipContainer_40" : "SM_ShipContainer_20", p, pos, 90f + ctx.R(-1, 1), null, EXT);
                        if (go != null && !forty) go.transform.position += Vector3.left * 6f;
                        SetMaterial(go, "M_Container_Red", MaterialFactory.Get(ctx.Pick(paint)));
                    }
                }
            ctx.Place("SM_Forklift", p, new Vector3(x0 + 3, 0, z0 - 4), 20, new Vector3(1.4f, 1.4f, 1.4f), EXT);
        }

        // ----------------------------------------------------------------------------------------
        static void BuildFence(GenContext ctx, HallLayout h, Site site, Transform p)
        {
            void Line(Vector3 a, Vector3 b, Vector3 outward, float gapCenter = float.NaN, float gapHalf = 0)
            {
                var d = b - a;
                int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 2.5f));
                float w = d.magnitude / n;
                var rot = Quaternion.LookRotation(outward);
                for (int i = 0; i < n; i++)
                {
                    var c = a + d.normalized * (w * (i + 0.5f));
                    if (!float.IsNaN(gapCenter) && Mathf.Abs(c.x - gapCenter) < gapHalf) continue;
                    ctx.Place("SM_Fence_Panel", p, c, rot, new Vector3(w / 2.5f, 1, 1), EXT);
                }
            }
            var A = new Vector3(site.fx0, 0, site.fz0); var B = new Vector3(site.fx1, 0, site.fz0);
            var C = new Vector3(site.fx1, 0, site.fz1); var D = new Vector3(site.fx0, 0, site.fz1);
            Line(A, B, Vector3.back, site.gateX, 10f);
            Line(D, C, Vector3.forward);
            Line(A, D, Vector3.left);
            Line(B, C, Vector3.right);
            // gate: open sliding gate, booth and two barriers
            ctx.Place("SM_Gate_Sliding", p, new Vector3(site.gateX + 14f, 0, site.fz0 + 0.4f), 0, null, EXT);
            ctx.Place("SM_Guard_Booth", p, new Vector3(site.gateX - 12.5f, 0, site.fz0 + 6f), 90f, null, EXT);
            ctx.Place("SM_Barrier_Boom", p, new Vector3(site.gateX + 7.5f, 0, site.fz0 + 2f), 0f, null, EXT);
            ctx.Place("SM_Barrier_Boom", p, new Vector3(site.gateX - 7.5f, 0, site.fz0 + 6f), 180f, null, EXT);
            ctx.Place("SM_Sign_Speed", p, new Vector3(site.gateX + 9.5f, 0, site.fz0 + 10f), 180f, null, EXT);
            ctx.Place("SM_Text_Tor", p, new Vector3(site.gateX + 14f, 2.9f, site.fz0 + 0.3f), 180f, null, EXT);
        }

        // ----------------------------------------------------------------------------------------
        static IndustrialLamp ExtLamp(GenContext ctx, Transform p, string model, Vector3 pos, float yaw, float intensity, float range, float angle, Vector3 offset, bool on)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            var lamp = ctx.Lamp(p, model, pos, rot, new Color(1f, 0.72f, 0.42f), intensity, range, angle, LightType.Spot, offset, on,
                ctx.Chance(0.06f) ? LampState.Broken : ctx.Chance(0.03f) ? LampState.Flicker : LampState.On, EXT, "M_Lamp_Warm");
            if (lamp != null)
            {
                SetRenderingLayer(lamp.gameObject, EXT);
                lamp.priority = 0.8f;
                lamp.castShadowsWhenClose = false;
                if (lamp.lightSource) lamp.lightSource.transform.rotation = Quaternion.LookRotation(Vector3.Lerp(Vector3.down, rot * Vector3.forward, 0.25f).normalized);
            }
            return lamp;
        }

        static void BuildLights(GenContext ctx, HallLayout h, Site site, Transform p)
        {
            // floodlights above the dock doors
            int k = 0;
            for (int i = 0; i < h.nWallX; i++)
            {
                if (!WarehouseBuilder.IsDockSlot(h, i)) continue;
                if (k++ % 2 != 0) continue;
                float x = h.xMin + (i + 0.5f) * h.wallWX;
                ExtLamp(ctx, p, "SM_Lamp_Flood", new Vector3(x, h.F + 5.2f, h.zMin - 0.45f), 180f, 160f, 26f, 95f, new Vector3(0, -0.1f, 0.5f), k % 4 == 1);
            }
            // street lamps along roads and yards
            void Row(Vector3 a, Vector3 b, float spacing, float yaw)
            {
                var d = b - a;
                int n = Mathf.Max(1, Mathf.FloorToInt(d.magnitude / spacing));
                for (int i = 0; i <= n; i++)
                    ExtLamp(ctx, p, "SM_StreetLamp", a + d * (i / (float)n), yaw, 260f, 30f, 120f, new Vector3(0, 9.9f, 1.85f), true);
            }
            Row(new Vector3(h.xMin - 30, 0, site.fz0 + 4), new Vector3(h.xMax + 25, 0, site.fz0 + 4), 36f, 0f);
            Row(new Vector3(h.xMin - 49.5f, 0, h.zMin + 2), new Vector3(h.xMin - 49.5f, 0, h.zMax + 10), 36f, 90f);
            Row(new Vector3(h.xMin - 20, 0, h.zMax + 17.5f), new Vector3(h.xMax + 20, 0, h.zMax + 17.5f), 40f, 180f);
            Row(new Vector3(h.xMax + 29.5f, 0, h.zMin), new Vector3(h.xMax + 29.5f, 0, h.zMax), 40f, -90f);
            Row(new Vector3(site.gateX - 9, 0, site.fz0 + 6), new Vector3(site.gateX - 9, 0, h.zMin - 4), 32f, 90f);
            Row(new Vector3(-400, 0, site.roadZ - 7.5f), new Vector3(400, 0, site.roadZ - 7.5f), 45f, 0f);
            // wall packs on the west facade (near the entrance)
            for (float z = h.zMin + 12; z < h.zMax; z += 24f)
                ExtLamp(ctx, p, "SM_Lamp_Flood", new Vector3(h.xMin - 0.45f, h.F + 7f, z), -90f, 120f, 22f, 100f, new Vector3(0, -0.1f, 0.5f), true);
        }

        // ----------------------------------------------------------------------------------------
        static void BuildProps(GenContext ctx, HallLayout h, Site site, Transform p)
        {
            // dumpsters, bales & pallets near the dock face
            for (float x = h.xMin + 20; x < h.xMax - 20; x += ctx.R(45, 70))
            {
                float z = h.zMin - 30f;
                ctx.Place("SM_Dumpster_Skip", p, new Vector3(x, 0.02f, z), ctx.R(-5, 5), null, EXT);
                ctx.Place("SM_Dumpster_Bin", p, new Vector3(x + 5, 0.02f, z + ctx.R(-1, 1)), ctx.R(0, 360), null, EXT);
                for (int b = 0; b < ctx.RI(2, 6); b++)
                    ctx.Place("SM_Bale_Cardboard", p, new Vector3(x + 8 + (b % 3) * 1.25f, 0.02f + (b / 3) * 0.9f, z + ctx.R(-0.1f, 0.1f)), ctx.R(-4, 4), null, EXT);
                ctx.Place("SM_Pallet_Stack", p, new Vector3(x - 5, 0.02f, z + ctx.R(-1, 1)), ctx.R(0, 360), null, EXT);
                if (ctx.Chance(0.5f)) ctx.Place("SM_Pallet_Stack", p, new Vector3(x - 6.4f, 0.02f, z + ctx.R(-1, 1)), ctx.R(0, 360), null, EXT);
            }
            // jersey barriers along the yard edge
            for (float x = h.xMin - 25; x < h.xMax + 25; x += 3.05f)
                if (ctx.Chance(0.8f)) ctx.Place("SM_Jersey_Barrier", p, new Vector3(x, 0.02f, site.fz0 + 2.2f), 0, null, EXT);
            // bollards at the hall corners and entrances
            foreach (var c in new[] { new Vector3(h.xMin, 0, h.zMin), new Vector3(h.xMax, 0, h.zMin), new Vector3(h.xMin, 0, h.zMax), new Vector3(h.xMax, 0, h.zMax) })
                for (int i = 0; i < 3; i++)
                    ctx.Place("SM_Bollard", p, c + new Vector3(Mathf.Sign(c.x) * (1.2f + i * 1.2f), 0.02f, Mathf.Sign(c.z) * 1.2f), 0, null, EXT);
            float zd = h.WestDoorCenterZ;
            for (int i = -1; i <= 1; i += 2)
                for (int k = 0; k < 4; k++)
                    ctx.Place("SM_Bollard", p, new Vector3(h.xMin - 2f - k * 3f, 0.02f, zd + i * 3.8f), 0, null, EXT);
            // hydrants & utility boxes
            for (float x = h.xMin; x < h.xMax; x += 80f)
                ctx.Place("SM_Hydrant", p, new Vector3(x, 0.02f, h.zMax + 19.5f), 0, null, EXT);
            ctx.Place("SM_Utility_Box", p, new Vector3(h.xMin - 3f, 0.03f, h.zMin + 8f), 90, null, EXT);
            ctx.Place("SM_Utility_Box", p, new Vector3(h.xMax + 3f, 0.03f, h.zMax - 8f), -90, null, EXT);
            // old vehicles & industrial leftovers near the north road
            var leftovers = new[] { "SM_Forklift", "SM_Van", "SM_Truck_Tractor", "SM_Cable_Reel", "SM_Cable_Reel", "SM_Tire_Stack", "SM_IBC_Tank", "SM_Barrel", "SM_Container_Steel", "SM_PalletLoad_Wrapped", "SM_Crate_Long" };
            for (int i = 0; i < 40; i++)
            {
                var pos = new Vector3(ctx.R(h.xMin - 20, -40f), 0.03f, ctx.R(h.zMax + 21f, h.zMax + 45f));
                var go = ctx.Place(ctx.Pick(leftovers), p, pos, ctx.R(0, 360), null, EXT);
                if (go != null && go.name.Contains("Forklift")) SetMaterial(go, "M_Vehicle_Yellow", MaterialFactory.Get("M_Rust"));
            }
            for (int i = 0; i < 25; i++)
                ctx.Place(ctx.Pick(new[] { "SM_Barrel", "SM_Pallet_Euro", "SM_Container_Mesh", "SM_Bale_Cardboard" }), p,
                    new Vector3(ctx.R(h.xMin - 44, h.xMin - 30), 0.03f, ctx.R(h.zMax - 40, h.zMax + 10)), ctx.R(0, 360), null, EXT);
            ctx.Place("SM_Sign_Speed", p, new Vector3(h.xMin - 46f, 0.02f, h.zMin + 2f), -90f, null, EXT);
        }

        static void BuildFacadeText(GenContext ctx, HallLayout h, Transform p)
        {
            float zd = h.WestDoorCenterZ;
            ctx.Place("SM_Text_Halle1", p, new Vector3(h.xMin - 0.8f, h.F + h.H - 5.5f, zd), -90f, null, EXT);
            ctx.Place("SM_Text_Company", p, new Vector3(h.xMin - 0.8f, h.F + h.H - 11f, zd), -90f, null, EXT);
            ctx.Place("SM_Text_Halle1", p, new Vector3(h.xMin + 30f, h.F + h.H - 5.5f, h.zMin - 0.8f), 180f, null, EXT);
            ctx.Place("SM_Text_Company", p, new Vector3(0, h.F + h.H - 5.5f, h.zMin - 0.8f), 180f, null, EXT);
            ctx.Place("SM_Text_Halle1", p, new Vector3(h.xMax + 0.8f, h.F + h.H - 5.5f, 0), 90f, null, EXT);
        }

        static void BuildTrees(GenContext ctx, HallLayout h, Site site, Transform p)
        {
            for (float x = -700; x < 700; x += ctx.R(14, 30))
            {
                ctx.Place("SM_Tree", p, new Vector3(x, 0, site.roadZ - ctx.R(14, 30)), ctx.R(0, 360), Vector3.one * ctx.R(0.8f, 1.5f), EXT);
                if (x < site.fx0 - 5 || x > site.fx1 + 5)
                    ctx.Place("SM_Tree", p, new Vector3(x, 0, site.roadZ + ctx.R(12, 40)), ctx.R(0, 360), Vector3.one * ctx.R(0.8f, 1.5f), EXT);
            }
            for (float z = site.fz0; z < site.fz1 + 100; z += ctx.R(12, 26))
            {
                ctx.Place("SM_Tree", p, new Vector3(site.fx0 - ctx.R(8, 40), 0, z), ctx.R(0, 360), Vector3.one * ctx.R(0.8f, 1.6f), EXT);
                ctx.Place("SM_Tree", p, new Vector3(site.fx1 + ctx.R(8, 40), 0, z), ctx.R(0, 360), Vector3.one * ctx.R(0.8f, 1.6f), EXT);
            }
            for (float x = site.fx0; x < site.fx1; x += ctx.R(14, 28))
                ctx.Place("SM_Tree", p, new Vector3(x, 0, site.fz1 + ctx.R(8, 40)), ctx.R(0, 360), Vector3.one * ctx.R(0.8f, 1.6f), EXT);
            // a few around the admin building
            for (int i = 0; i < 10; i++)
                ctx.Place("SM_Tree", p, new Vector3(h.xMin - ctx.R(76, 84), 0, h.zMin + ctx.R(20, 90)), ctx.R(0, 360), Vector3.one * ctx.R(0.7f, 1.1f), EXT);
        }
    }
}
