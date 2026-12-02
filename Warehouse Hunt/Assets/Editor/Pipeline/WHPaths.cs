namespace WarehouseHunt.EditorTools
{
    public static class WHPaths
    {
        public const string Art = "Assets/Art";
        public const string Models = "Assets/Art/Models";
        public const string Materials = "Assets/Art/Materials";
        public const string Textures = "Assets/Art/Textures";
        public const string Shaders = "Assets/Art/Shaders";
        public const string BlenderScripts = "Assets/Art/Blender/Scripts";
        public const string Prefabs = "Assets/Prefabs";
        public const string Data = "Assets/Data";
        public const string Scenes = "Assets/Scenes";
        public const string MeshLibrary = "Assets/Data/MeshLibrary.asset";
        public const string Settings = "Assets/Data/WarehouseSettings.asset";
        public const string MainScene = "Assets/Scenes/Warehouse_Main.unity";
        public const string PostProfile = "Assets/Settings/WH_PostProfile.asset";

        public static string MaterialPath(string name) => $"{Materials}/{name}.mat";
    }
}
