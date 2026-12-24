using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using Thisaislan.ScriptInsights.Editor.Operations;
using Thisaislan.ScriptInsights.Editor.Utilities;

namespace Thisaislan.ScriptInsights.Editor.Inspectors
{
    [CustomEditor(typeof(MonoScript))]
    public partial class ScriptActionsEditor : UnityEditor.Editor
    {
        private static readonly BindingFlags DeclaredMemberBindingFlags =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static |
            BindingFlags.Instance | BindingFlags.DeclaredOnly;

        private MonoScript monoScript;
        private Type scriptType;
        private TypeReflectionData[] cachedTypeData = Array.Empty<TypeReflectionData>();
        private string typeDiscoveryMessage;
        private string cachedScriptContent;

        private bool showTypes = true;
        private bool showProperties = true;
        private bool showMethods = true;
        private bool showFullScript = true;

        private Vector2 typesScroll;
        private Vector2 propertiesScroll;
        private Vector2 methodsScroll;
        private Vector2 scriptScroll;

        private ScriptAssetOperations operations;

        private sealed class TypeReflectionData
        {
            internal Type Type;
            internal FieldInfo[] Fields;
            internal PropertyInfo[] Properties;
            internal EventInfo[] Events;
            internal MethodInfo[] Methods;
            internal ConstructorInfo[] Constructors;
            internal FieldInfo[] EnumValues;
        }

        private void OnEnable()
        {
            monoScript = target as MonoScript;

            if (monoScript == null)
            {
                return;
            }

            scriptType = monoScript.GetClass();
            operations = new ScriptAssetOperations(monoScript);

            try
            {
                CacheScriptContent();
                CacheReflectionData();
            }
            catch (Exception exception)
            {
                typeDiscoveryMessage = "Unable to inspect this script: " + exception.Message;
                Debug.LogException(exception);
            }
        }

        private void CacheReflectionData()
        {
            string absolutePath = GetAbsoluteScriptPath();
            Type[] discoveredTypes = ScriptTypeDiscovery.DiscoverTypes(
                absolutePath, scriptType, out typeDiscoveryMessage);

            cachedTypeData = discoveredTypes
                .Where(type => type != null)
                .Distinct()
                .Select(CreateTypeReflectionData)
                .ToArray();
        }

        private static TypeReflectionData CreateTypeReflectionData(Type type)
        {
            TypeReflectionData data = new TypeReflectionData
            {
                Type = type,
                Fields = type.IsEnum
                    ? Array.Empty<FieldInfo>()
                    : type.GetFields(DeclaredMemberBindingFlags)
                        .Where(field => !field.IsSpecialName &&
                                        !field.IsDefined(typeof(CompilerGeneratedAttribute), false))
                        .OrderBy(field => field.Name)
                        .ToArray(),
                Properties = type.GetProperties(DeclaredMemberBindingFlags)
                    .OrderBy(property => property.Name)
                    .ToArray(),
                Events = type.GetEvents(DeclaredMemberBindingFlags)
                    .OrderBy(eventInfo => eventInfo.Name)
                    .ToArray(),
                Methods = type.GetMethods(DeclaredMemberBindingFlags)
                    .Where(method => (!method.IsSpecialName || method.Name.StartsWith("op_", StringComparison.Ordinal)) &&
                                     !method.IsDefined(typeof(CompilerGeneratedAttribute), false))
                    .OrderBy(method => method.Name)
                    .ThenBy(method => method.GetParameters().Length)
                    .ToArray(),
                Constructors = type.IsEnum || type.IsInterface
                    ? Array.Empty<ConstructorInfo>()
                    : type.GetConstructors(DeclaredMemberBindingFlags)
                        .OrderBy(constructor => constructor.GetParameters().Length)
                        .ToArray(),
                EnumValues = type.IsEnum
                    ? type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                        .Where(field => field.IsLiteral)
                        .OrderBy(field => field.MetadataToken)
                        .ToArray()
                    : Array.Empty<FieldInfo>()
            };

            return data;
        }

        private void CacheScriptContent()
        {
            if (monoScript == null)
            {
                cachedScriptContent = null;
                return;
            }

            string fullPath = GetAbsoluteScriptPath();

            try
            {
                cachedScriptContent = File.Exists(fullPath) ? File.ReadAllText(fullPath) : null;
            }
            catch (Exception exception)
            {
                cachedScriptContent = null;
                typeDiscoveryMessage = "Unable to read the script preview: " + exception.Message;
            }
        }

        private string GetAbsoluteScriptPath()
        {
            string assetPath = AssetDatabase.GetAssetPath(monoScript);
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string absolutePath = Path.GetFullPath(Path.Combine(projectRoot, assetPath));

            if (File.Exists(absolutePath) || !assetPath.StartsWith("Packages/", StringComparison.Ordinal))
            {
                return absolutePath;
            }

            UnityEditor.PackageManager.PackageInfo packageInfo = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(assetPath);

            if (packageInfo == null || string.IsNullOrEmpty(packageInfo.resolvedPath))
            {
                return absolutePath;
            }

            string packagePrefix = "Packages/" + packageInfo.name + "/";
            string packageRelativePath = assetPath.StartsWith(packagePrefix, StringComparison.Ordinal)
                ? assetPath.Substring(packagePrefix.Length)
                : string.Empty;

            return string.IsNullOrEmpty(packageRelativePath)
                ? absolutePath
                : Path.GetFullPath(Path.Combine(packageInfo.resolvedPath, packageRelativePath));
        }

        private Type GetDisplayType()
        {
            if (scriptType != null)
            {
                return scriptType;
            }

            return cachedTypeData.Length > 0 ? cachedTypeData[0].Type : null;
        }

        private Type GetAssemblyDisplayType()
        {
            Type displayType = GetDisplayType();
            return displayType;
        }

        protected override void OnHeaderGUI()
        {
        }

        public override void OnInspectorGUI()
        {
            if (monoScript == null)
            {
                EditorGUILayout.HelpBox("No MonoScript asset is selected.", MessageType.Info);
                return;
            }

            DrawActionButtonsPanel();
            EditorGUILayout.Space(LargeSectionSpacing);

            DrawGeneralDetails();
            EditorGUILayout.Space(SectionSpacing);

            DrawAssemblyDetails();
            EditorGUILayout.Space(SectionSpacing);

            DrawTypesSection();
            EditorGUILayout.Space(SectionSpacing);

            DrawPropertiesSection();
            EditorGUILayout.Space(SectionSpacing);

            DrawMethodsSection();
            EditorGUILayout.Space(SectionSpacing);

            DrawFullScriptPreview();
        }
    }
}
