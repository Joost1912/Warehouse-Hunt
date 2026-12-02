using UnityEngine;

namespace WarehouseHunt.World
{
    /// <summary>Root of a generated warehouse. Holds the generation settings and key locations.</summary>
    public class WarehouseRoot : MonoBehaviour
    {
        public WarehouseSettings settings;
        public Transform playerSpawn;
        public Transform mainEntrance;
        [Tooltip("Innenraum der Haupthalle (für Systeme wie Licht-Budget, Reflection Probe)")]
        public Bounds hallInterior;
        public int generatedCartons;
        public int generatedSegments;
        public string generatedAt;

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1, 1, 0, 0.3f);
            Gizmos.DrawWireCube(hallInterior.center, hallInterior.size);
        }
    }
}
