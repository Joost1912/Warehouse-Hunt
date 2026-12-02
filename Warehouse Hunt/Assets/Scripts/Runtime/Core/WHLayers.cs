namespace WarehouseHunt
{
    /// <summary>Project wide layer / rendering layer conventions.</summary>
    public static class WHLayers
    {
        // GameObject layers (configured by Warehouse Hunt > Setup > Configure Project)
        public const int Structure = 6;
        public const int Props = 7;
        public const int SmallProps = 8;
        public const int Player = 9;
        public const int Interactable = 10;
        public const int Exterior = 11;

        // Rendering layers (light layers). Bit 0 = "Default" (sun + exterior lights), bit 1 = "Interior".
        public const uint RLExterior = 1u;
        public const uint RLInterior = 2u;
        public const uint RLBoth = RLExterior | RLInterior;
    }
}
