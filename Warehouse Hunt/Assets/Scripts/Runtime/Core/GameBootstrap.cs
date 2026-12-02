using UnityEngine;
using WarehouseHunt.Player;
using WarehouseHunt.UI;

namespace WarehouseHunt
{
    /// <summary>Scene entry point: frame rate, cursor, saved settings, spawn.</summary>
    [DefaultExecutionOrder(-100)]
    public class GameBootstrap : MonoBehaviour
    {
        public int targetFrameRate = 144;

        void Awake()
        {
            Application.targetFrameRate = targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Time.timeScale = 1f;
        }

        void Start()
        {
            WorldAtmosphere.SetExposureOffset(PlayerPrefs.GetFloat("wh.exposure", 0f));
            var root = FindAnyObjectByType<World.WarehouseRoot>();
            var p = FirstPersonController.Instance;
            if (root && root.playerSpawn && p) p.Teleport(root.playerSpawn.position, root.playerSpawn.rotation);
            GameHUD.Instance?.ShowArea("Nordwerk Logistik", "Gelände · Halle 1 · Haupteingang über das große Rolltor");
        }
    }
}
