using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Thisaislan.ScriptInsights.Editor.Utilities
{
    internal static class AssemblyInfoHelper
    {
        internal const string AssemblyExtension = "asmdef";

        internal static string FindAsmdefForAssembly(Assembly assembly)
        {
            if (assembly == null)
            {
                return null;
            }

            string assemblyName = assembly.GetName().Name;
            string[] guids = AssetDatabase.FindAssets($"{assemblyName} t:{AssemblyExtension}");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                if (Path.GetFileNameWithoutExtension(path).Equals(assemblyName, StringComparison.OrdinalIgnoreCase))
                {
                    return path;
                }
            }

            return null;
        }

        internal static string ToAssetsRelativePath(string absolutePath)
        {
            if (string.IsNullOrEmpty(absolutePath))
            {
                return absolutePath;
            }

            string dataPath = Application.dataPath;

            if (absolutePath.StartsWith(dataPath))
            {
                return "Assets" + absolutePath.Substring(dataPath.Length);
            }

            return absolutePath;
        }
    }
}
