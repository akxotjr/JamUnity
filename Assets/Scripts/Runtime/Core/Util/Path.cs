using System.IO;
using UnityEngine;

namespace JamUnity.Core.Util
{
    public static class Path
    {
        public const string SharedRoot = "./Shared";
        public const string SharedSchemaRoot = "./Shared/Schema";
        public const string SharedDataCatalogPath = "./Shared/shared_data_catalog.json";
        public const string PhysicsAssetPath = "./Shared/physics_asset.json";
        public const string WorldArchetypesPath = "./Shared/world_archetypes.json";
        public const string WorldTemplatesPath = "./Shared/world_templates.json";
        public const string ActorArchetypesPath = "./Shared/actor_archetypes.json";
        public const string RuntimeAssetRoot = "Assets/Scripts/Runtime/Assets";
        public const string WorldTemplateDatabaseAssetPath = RuntimeAssetRoot + "/WorldTemplateDatabase.asset";
        public const string WorldArchetypeDatabaseAssetPath = RuntimeAssetRoot + "/WorldArchetypeDatabase.asset";
        public const string WorldPresentationDatabaseAssetPath = RuntimeAssetRoot + "/WorldPresentationDatabase.asset";
        public const string ActorArchetypeDatabaseCatalogAssetPath = RuntimeAssetRoot + "/ActorArchetypeDatabaseCatalog.asset";
        public const string PhysicsAssetDatabaseCatalogAssetPath = RuntimeAssetRoot + "/PhysicsAssetDatabaseCatalog.asset";

        public static string ResolveProjectPath(string configuredPath)
        {
            string trimmed = configuredPath?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(trimmed))
                return string.Empty;

            string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
            return System.IO.Path.IsPathRooted(trimmed)
                ? System.IO.Path.GetFullPath(trimmed)
                : System.IO.Path.GetFullPath(System.IO.Path.Combine(projectRoot, trimmed));
        }
    }
}
