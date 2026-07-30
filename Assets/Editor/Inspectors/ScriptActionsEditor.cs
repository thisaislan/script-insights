using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Thisaislan.ScriptInsights.Editor.Operations;

namespace Thisaislan.ScriptInsights.Editor.Inspectors
{
    [CustomEditor(typeof(MonoScript))]
    public partial class ScriptActionsEditor : UnityEditor.Editor
    {
        private static readonly BindingFlags FieldMethodBindingFlags =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static |
            BindingFlags.Instance | BindingFlags.DeclaredOnly;

        private MonoScript monoScript;
        private Type scriptType;
        private bool showProperties = true;
        private bool showMethods = true;
        private bool showFullScript = true;
        private Vector2 propertiesScroll;
        private Vector2 methodsScroll;
        private Vector2 scriptScroll;

        private FieldInfo[] cachedFields;
        private MethodInfo[] cachedMethods;
        private string cachedScriptContent;

        private ScriptAssetOperations operations;

        private void OnEnable()
        {
            try
            {
                monoScript = (MonoScript)target;
                scriptType = monoScript.GetClass();
                CacheReflectionData();
                CacheScriptContent();
                operations = new ScriptAssetOperations(monoScript, scriptType);
            }
            catch
            {
            }
        }

        private void CacheReflectionData()
        {
            if (scriptType != null)
            {
                cachedFields = scriptType.GetFields(FieldMethodBindingFlags);
                cachedMethods = scriptType.GetMethods(FieldMethodBindingFlags)
                    .Where(m => !m.IsSpecialName)
                    .ToArray();
            }
            else
            {
                cachedFields = Array.Empty<FieldInfo>();
                cachedMethods = Array.Empty<MethodInfo>();
            }
        }

        private void CacheScriptContent()
        {
            if (monoScript != null)
            {
                string path = AssetDatabase.GetAssetPath(monoScript);
                string fullPath = Path.Combine(
                    Directory.GetParent(Application.dataPath).FullName, path);

                if (File.Exists(fullPath))
                {
                    cachedScriptContent = File.ReadAllText(fullPath);
                }
                else
                {
                    cachedScriptContent = null;
                }
            }
            else
            {
                cachedScriptContent = null;
            }
        }

        protected override void OnHeaderGUI()
        {
        }

        public override void OnInspectorGUI()
        {
            DrawActionButtonsPanel();
            EditorGUILayout.Space(LargeSectionSpacing);

            DrawGeneralDetails();
            EditorGUILayout.Space(SectionSpacing);

            DrawAssemblyDetails();
            EditorGUILayout.Space(SectionSpacing);

            DrawPropertiesSection();
            EditorGUILayout.Space(SectionSpacing);

            DrawMethodsSection();
            EditorGUILayout.Space(SectionSpacing);

            DrawFullScriptPreview();
        }
    }
}
