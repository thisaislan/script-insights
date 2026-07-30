using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Search;
using UnityEngine;
using Thisaislan.ScriptInsights.Editor.Dialogs;
using Thisaislan.ScriptInsights.Editor.ItemsMenu;

namespace Thisaislan.ScriptInsights.Editor.Operations
{
    internal class ScriptAssetOperations
    {
        private const string RenameErrorMessage = "Failed to rename script: {0}";
        private const string AssetPathEmptyMessage = "Asset path is null or empty.";
        private const string AssetNotFoundMessage = "Could not locate asset at path '{0}' in the project.";
        private const string SetSearchFilterNotFoundMessage = "Could not find SetSearchFilter method.";
        private const string SetSearchFilterMethodName = "SetSearchFilter";
        private const string SceneHierarchyWindowTypeName = "UnityEditor.SceneHierarchyWindow";
        private const string RefSearchPrefix = "ref:";

        private MonoScript monoScript;
        private Type scriptType;

        internal ScriptAssetOperations(MonoScript monoScript, Type scriptType)
        {
            this.monoScript = monoScript;
            this.scriptType = scriptType;
        }

        internal void FindReferencesInScene()
        {
            if (monoScript == null)
            {
                return;
            }

            string scriptPath = AssetDatabase.GetAssetPath(monoScript);
            Type hierarchyWindowType = typeof(EditorWindow).Assembly.GetType(SceneHierarchyWindowTypeName);
            EditorWindow hierarchyWindow = EditorWindow.GetWindow(hierarchyWindowType);

            if (hierarchyWindow != null)
            {
                hierarchyWindow.Focus();
                MethodInfo searchMethod = hierarchyWindow.GetType().GetMethod(
                    SetSearchFilterMethodName,
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (searchMethod != null)
                {
                    string searchQuery = $"{RefSearchPrefix}{scriptPath}";
                    searchMethod.Invoke(hierarchyWindow, new object[] { searchQuery, 0, false, false });
                }
                else
                {
                    Debug.LogError(SetSearchFilterNotFoundMessage);
                }
            }
        }

        internal void FindReferencesInProject()
        {
            if (scriptType == null)
            {
                return;
            }

            string searchQuery = $"{RefSearchPrefix}\"{AssetDatabase.GetAssetPath(monoScript)}\"";
            SearchContext context = SearchService.CreateContext(searchQuery);
            SearchService.ShowWindow(context);
        }

        internal void RenameScript()
        {
            if (monoScript == null)
            {
                return;
            }

            string currentName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(monoScript));
            RenameDialogWindow.ShowDialog(currentName, PerformRenameOperation);
            GUIUtility.ExitGUI();
        }

        internal void DeleteScript()
        {
            string path = AssetDatabase.GetAssetPath(monoScript);
            string scriptName = Path.GetFileNameWithoutExtension(path);

            DeleteConfirmDialog.ShowDialog(scriptName, () =>
            {
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            });

            GUIUtility.ExitGUI();
        }

        internal void SelectAssemblyInProject(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                Debug.LogWarning(AssetPathEmptyMessage);

                return;
            }

            UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);

            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
            else
            {
                Debug.LogWarning(string.Format(AssetNotFoundMessage, assetPath));
            }
        }

        internal void CreateScriptableObjectWithDialog()
        {
            ScriptableObjectMenuCreator.CreateScriptableObjectWithDialog();
        }

        internal void CreateScriptableObjectInSameFolder()
        {
            ScriptableObjectMenuCreator.CreateScriptableObjectInSameFolder();
        }

        private void PerformRenameOperation(string newName)
        {
            string currentPath = AssetDatabase.GetAssetPath(monoScript);
            string oldName = Path.GetFileNameWithoutExtension(currentPath);

            string result = AssetDatabase.RenameAsset(currentPath, newName);

            if (string.IsNullOrEmpty(result))
            {
                string newPath = AssetDatabase.GetAssetPath(monoScript);
                string fullPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, newPath);

                if (File.Exists(fullPath))
                {
                    string content = File.ReadAllText(fullPath);
                    string updatedContent = Regex.Replace(
                        content,
                        $@"\bclass\s+{Regex.Escape(oldName)}\b",
                        $"class {newName}"
                    );
                    updatedContent = Regex.Replace(
                        updatedContent,
                        $@"\b{Regex.Escape(oldName)}\s*\(",
                        $"{newName}("
                    );
                    File.WriteAllText(fullPath, updatedContent);
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            else
            {
                Debug.LogError(string.Format(RenameErrorMessage, result));
            }
        }
    }
}
