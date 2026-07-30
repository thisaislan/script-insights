using UnityEditor;
using UnityEngine;
using System.IO;

namespace Thisaislan.ScriptInsights.Editor.ItemsMenu
{
    public static class ScriptableObjectMenuCreator
    {
        private const string CreateAssetMenuPath = "Assets/Create/Create Asset...";
        private const string CreateAssetHereMenuPath = "Assets/Create/Create Asset Here";
        private const string AssetExtension = "asset";
        private const string AssetFileExtension = ".asset";
        private const string AssetsFolder = "Assets";
        private const string CreateAssetDialogTitle = "Create ScriptableObject Asset";
        private const int CreateAssetMenuPriority = 1;
        private const int CreateAssetHereMenuPriority = 2;

        [MenuItem(CreateAssetMenuPath, false, CreateAssetMenuPriority)]
        public static void CreateScriptableObjectWithDialog()
        {
            EditorApplication.delayCall += () =>
            {
                MonoScript selectedScript = GetSelectedMonoScript();

                if (!IsValidScriptableObjectScript(selectedScript))
                {
                    return;
                }

                System.Type scriptType = selectedScript.GetClass();
                string scriptPath = AssetDatabase.GetAssetPath(selectedScript);
                string directory = Path.GetDirectoryName(scriptPath);
                string defaultName = Path.GetFileNameWithoutExtension(scriptPath);

                string assetPath = ShowSaveFileDialog(directory, defaultName);

                if (string.IsNullOrEmpty(assetPath))
                {
                    return;
                }

                assetPath = ToProjectRelativePath(assetPath);

                if (string.IsNullOrEmpty(assetPath))
                {
                    return;
                }

                CreateAndSelectAsset(scriptType, assetPath);
            };
        }

        [MenuItem(CreateAssetMenuPath, true)]
        public static bool ValidateCreateScriptableObjectWithDialog()
        {
            return IsValidScriptableObjectScript(GetSelectedMonoScript());
        }

        [MenuItem(CreateAssetHereMenuPath, false, CreateAssetHereMenuPriority)]
        public static void CreateScriptableObjectInSameFolder()
        {
            MonoScript selectedScript = GetSelectedMonoScript();

            if (!IsValidScriptableObjectScript(selectedScript))
            {
                return;
            }

            System.Type scriptType = selectedScript.GetClass();
            string scriptPath = AssetDatabase.GetAssetPath(selectedScript);
            string directory = Path.GetDirectoryName(scriptPath);
            string defaultName = Path.GetFileNameWithoutExtension(scriptPath);
            string finalName = string.IsNullOrEmpty(defaultName) ? scriptType.Name : defaultName;

            string assetPath = AssetDatabase.GenerateUniqueAssetPath(
                Path.Combine(directory, finalName + AssetFileExtension)
            );

            CreateAndSelectAsset(scriptType, assetPath);
        }

        [MenuItem(CreateAssetHereMenuPath, true)]
        public static bool ValidateCreateScriptableObjectInSameFolder()
        {
            return IsValidScriptableObjectScript(GetSelectedMonoScript());
        }

        private static MonoScript GetSelectedMonoScript()
        {
            return Selection.activeObject as MonoScript;
        }

        private static bool IsValidScriptableObjectScript(MonoScript script)
        {
            if (script == null)
            {
                return false;
            }

            System.Type scriptType = script.GetClass();

            return scriptType != null && scriptType.IsSubclassOf(typeof(ScriptableObject));
        }

        private static string ShowSaveFileDialog(string directory, string defaultName)
        {
            return EditorUtility.SaveFilePanel(
                CreateAssetDialogTitle,
                directory,
                defaultName,
                AssetExtension
            );
        }

        private static string ToProjectRelativePath(string absolutePath)
        {
            if (absolutePath.StartsWith(Application.dataPath))
            {
                return AssetsFolder + absolutePath.Substring(Application.dataPath.Length);
            }

            return null;
        }

        private static void CreateAndSelectAsset(System.Type scriptType, string assetPath)
        {
            ScriptableObject asset = ScriptableObject.CreateInstance(scriptType);
            AssetDatabase.CreateAsset(asset, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.FocusProjectWindow();
            Selection.activeObject = asset;
        }
    }
}