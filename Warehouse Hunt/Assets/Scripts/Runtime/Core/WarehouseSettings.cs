using UnityEngine;

namespace WarehouseHunt
{
    /// <summary>All parameters of the Warehouse Generator. Lives in Assets/Data/WarehouseSettings.asset.</summary>
    [CreateAssetMenu(menuName = "Warehouse Hunt/Warehouse Settings", fileName = "WarehouseSettings")]
    public class WarehouseSettings : ScriptableObject
    {
        [Header("Halle (Meter)")]
        [Tooltip("Länge der Halle entlang X")] [Min(120)] public float hallLength = 420f;
        [Tooltip("Breite der Halle entlang Z")] [Min(90)] public float hallWidth = 200f;
        [Tooltip("Lichte Höhe bis Dachunterkante")] [Min(14)] public float hallHeight = 32f;
        [Tooltip("Hallenboden über Außengelände (Rampenhöhe)")] public float floorHeight = 1.2f;

        [Header("Regale")]
        [Tooltip("Anzahl der Doppel-Regalreihen")] [Min(2)] public int rackRows = 22;
        [Tooltip("Regalfächer (Felder à 2,7 m) pro Reihe und Lagerbereich. 0 = automatisch füllen")] [Min(0)] public int baysPerRow = 0;
        [Tooltip("Höhe der Standard-Regale")] [Min(3)] public float rackHeight = 11f;
        [Tooltip("Höhe der Hochregale")] [Min(6)] public float highBayRackHeight = 24f;
        [Tooltip("Gangbreite zwischen den Regalreihen")] [Range(2.4f, 6f)] public float aisleWidth = 3.6f;

        [Header("Inhalt")]
        [Tooltip("Ungefähre Anzahl einzelner Kartons in den Regalen")] [Min(0)] public int targetCartons = 60000;
        [Range(0.2f, 1f)] public float fillRatio = 0.82f;

        [Header("Bereiche")]
        [Tooltip("Anzahl der Lagerbereiche (Hauptlager, Elektronik, Hochregal, Antiquitäten, Archiv, Sperrbereich …)")]
        [Range(1, 10)] public int storageAreas = 6;
        [Tooltip("Anzahl der Nebenräume (Büros, Wartung, Pausenraum …)")] [Range(0, 10)] public int sideRooms = 6;

        [Header("Außenbereich")]
        public bool buildExterior = true;
        public bool buildNeighbourHalls = true;

        [Header("Beleuchtung")]
        [Tooltip("Abstand der Hallenleuchten entlang der Gänge")] [Range(8, 30)] public float lampSpacing = 12f;
        [Range(0, 0.5f)] public float brokenLampRatio = 0.12f;
        [Range(0, 0.3f)] public float flickerLampRatio = 0.04f;
        [Tooltip("Maximal gleichzeitig aktive Echtzeit-Lichter (Light Budget)")] [Range(8, 128)] public int maxRealtimeLights = 48;

        [Header("Zufall")]
        public int seed = 1912;
    }
}
