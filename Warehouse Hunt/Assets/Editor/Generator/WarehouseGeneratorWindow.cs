using UnityEditor;
using UnityEngine;
using WarehouseHunt.World;

namespace WarehouseHunt.EditorTools
{
    /// <summary>Editor window "Warehouse Generator": edit parameters and (re)generate the level.</summary>
    public class WarehouseGeneratorWindow : EditorWindow
    {
        WarehouseSettings _settings;
        Editor _editor;
        Vector2 _scroll;

        public static void Open()
        {
            var w = GetWindow<WarehouseGeneratorWindow>("Warehouse Generator");
            w.minSize = new Vector2(380, 520);
            w.Show();
        }

        void OnEnable() => _settings = WarehouseGenerator.LoadOrCreateSettings();

        void OnGUI()
        {
            var title = new GUIStyle(EditorStyles.boldLabel) { fontSize = 16 };
            EditorGUILayout.LabelField("WAREHOUSE GENERATOR", title);
            EditorGUILayout.LabelField("Warehouse Hunt · Phase 1", EditorStyles.miniLabel);
            EditorGUILayout.Space();

            _settings = (WarehouseSettings)EditorGUILayout.ObjectField("Settings", _settings, typeof(WarehouseSettings), false);
            if (_settings == null) return;

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            Editor.CreateCachedEditor(_settings, null, ref _editor);
            _editor.OnInspectorGUI();

            EditorGUILayout.Space();
            var h = new HallLayout(_settings);
            EditorGUILayout.HelpBox(
                $"Grundfläche: {_settings.hallLength * _settings.hallWidth / 10000f:0.0} ha  ·  Volumen: {_settings.hallLength * _settings.hallWidth * _settings.hallHeight / 1e6f:0.00} Mio m³\n" +
                $"Regalreihen: {h.southRows.Count + h.northRows.Count} (passen in die Breite)  ·  Felder/Reihe/Bereich: {h.baysPerArea}\n" +
                $"Lagerbereiche: {h.areas.Count}  ·  Nebenräume: {h.roomCount}  ·  Haupt-Gang: {_settings.hallLength:0} m lang\n" +
                $"Gehzeit Hauptgang: ~{_settings.hallLength / 4.2f / 60f:0.0} min (gehen), ~{_settings.hallLength / 7.8f / 60f:0.0} min (sprinten)",
                MessageType.Info);
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space();
            GUI.backgroundColor = new Color(1f, 0.75f, 0.3f);
            if (GUILayout.Button("Generieren (aktuelle Szene)", GUILayout.Height(36)))
                WarehouseGenerator.Generate(_settings);
            GUI.backgroundColor = Color.white;
            if (GUILayout.Button("Generieren in Szene 'Warehouse_Main'", GUILayout.Height(26)))
                WarehouseGenerator.GenerateIntoMainScene(_settings);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Szene leeren")) WarehouseGenerator.Clear();
                if (GUILayout.Button("Neuer Zufalls-Seed")) { Undo.RecordObject(_settings, "Seed"); _settings.seed = Random.Range(1, 99999); EditorUtility.SetDirty(_settings); }
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Assets", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Blender → Modelle")) { if (BlenderBridge.Run("")) WarehouseGenerator.AfterBlender(); }
                if (GUILayout.Button("Prefabs neu bauen")) PrefabFactory.BuildAll();
            }
            var root = FindAnyObjectByType<WarehouseRoot>();
            if (root != null)
                EditorGUILayout.HelpBox($"Letzte Generierung: {root.generatedAt} · {root.generatedSegments} Regalsegmente · {root.generatedCartons:N0} Kartons", MessageType.None);
        }
    }
}
