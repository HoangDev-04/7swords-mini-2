using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Framework.Editor.Data.Baking
{
    public static class ScriptableAssetUtility
    {
        public static T LoadOrCreate<T>(string assetPath, out bool created) where T : ScriptableObject
        {
            if (string.IsNullOrWhiteSpace(assetPath))
            {
                throw new ArgumentException("Asset path is required.", nameof(assetPath));
            }

            assetPath = assetPath.Replace('\\', '/');
            EnsureParentFolders(assetPath);

            var existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (existing != null)
            {
                created = false;
                return existing;
            }

            var instance = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, assetPath);
            created = true;
            return instance;
        }

        public static void EnsureParentFolders(string assetPath)
        {
            var dir = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(dir) || AssetDatabase.IsValidFolder(dir))
            {
                return;
            }

            var parts = dir.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }

        public static void Save(ScriptableObject asset)
        {
            if (asset == null)
            {
                return;
            }

            EditorUtility.SetDirty(asset);
        }
    }
}
