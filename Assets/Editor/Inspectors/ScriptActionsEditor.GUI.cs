using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Thisaislan.ScriptInsights.Editor.Utilities;

namespace Thisaislan.ScriptInsights.Editor.Inspectors
{
    public partial class ScriptActionsEditor
    {
        private const string ScriptActionsHeader = "Script Actions";
        private const string GeneralDetailsHeader = "General Details";
        private const string AssemblyDetailsHeader = "Assembly Details";
        private const string PropertiesFieldsHeader = "Properties & Fields";
        private const string MethodsHeader = "Methods";
        private const string FullScriptPreviewHeader = "Full Script Preview";

        private const string FindReferencesSceneText = "Find References in Scene";
        private const string FindReferencesProjectText = "Find References in Project";
        private const string RenameText = "Rename";
        private const string DeleteText = "Delete";
        private const string CreateAssetDialogText = "Create Asset...";
        private const string CreateAssetHereText = "Create Asset Here";
        private const string SelectInProjectText = "Select in Project";

        private const string FindReferencesSceneTooltip = "Search for references to this script in the current scene";
        private const string FindReferencesProjectTooltip = "Search for references to this script across the entire project";
        private const string RenameTooltip = "Rename this script file";
        private const string DeleteTooltip = "Permanently delete this script";
        private const string CreateAssetDialogTooltip = "Create a new ScriptableObject asset with a save dialog";
        private const string CreateAssetHereTooltip = "Create a new ScriptableObject asset in the same folder";

        private const string ClassNameLabel = "Class Name";
        private const string NamespaceLabel = "Namespace";
        private const string BaseTypeLabel = "Base Type";
        private const string IsAbstractLabel = "Is Abstract";
        private const string IsInterfaceLabel = "Is Interface";
        private const string ExecutionOrderLabel = "Execution Order";
        private const string AssemblyNameLabel = "Assembly Name";
        private const string AssemblyVersionLabel = "Assembly Version";
        private const string AssemblyLocationLabel = "Location";
        private const string AssemblyFileLabel = "Assembly File";

        private const string GlobalNamespace = "Global";
        private const string BaseTypeNone = "None";

        private const int ButtonWidth = 120;
        private const int ScrollViewHeightSmall = 200;
        private const int ScrollViewHeightLarge = 300;
        private const float SectionSpacing = 10f;
        private const float LargeSectionSpacing = 15f;
        private const float ButtonSpacing = 4f;
        private const float ColumnWidthPadding = 40f;
        private const float LabelWidthPadding = 4f;
        private const float ToggleWidth = 16f;
        private const float ToolbarButtonHeight = 22f;

        private const string NoAssemblyInfoMessage = "No assembly information available.";
        private const string NoPropertiesMessage = "No properties available.";
        private const string NoPropertiesInClassMessage = "No properties or fields declared in this class.";
        private const string NoMethodsMessage = "No methods available.";
        private const string NoMethodsInClassMessage = "No methods declared in this class.";
        private const string ScriptNotFoundMessage = "Script file not found.";

        private const string ValueLabel = "Value";
        private const string UnableToRetrieveValue = "[Unable to retrieve]";
        private const string NullValue = "null";

        private void DrawActionButtonsPanel()
        {
            EditorGUILayout.BeginVertical(GUI.skin.box);
            DrawSectionHeader(ScriptActionsHeader);

            float columnWidth = (EditorGUIUtility.currentViewWidth - ColumnWidthPadding - ButtonSpacing) / 2f;

            EditorGUILayout.BeginHorizontal();
            DrawToolbarButton(FindReferencesSceneText, columnWidth, FindReferencesSceneTooltip, operations.FindReferencesInScene);
            GUILayout.Space(ButtonSpacing);
            DrawToolbarButton(FindReferencesProjectText, columnWidth, FindReferencesProjectTooltip, operations.FindReferencesInProject);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            DrawToolbarButton(RenameText, columnWidth, RenameTooltip, operations.RenameScript);
            GUILayout.Space(ButtonSpacing);
            DrawToolbarButton(DeleteText, columnWidth, DeleteTooltip, operations.DeleteScript);
            EditorGUILayout.EndHorizontal();

            if (scriptType != null && scriptType.IsSubclassOf(typeof(ScriptableObject)))
            {
                EditorGUILayout.BeginHorizontal();
                DrawToolbarButton(CreateAssetDialogText, columnWidth, CreateAssetDialogTooltip, operations.CreateScriptableObjectWithDialog);
                GUILayout.Space(ButtonSpacing);
                DrawToolbarButton(CreateAssetHereText, columnWidth, CreateAssetHereTooltip, operations.CreateScriptableObjectInSameFolder);
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawGeneralDetails()
        {
            EditorGUILayout.BeginVertical(GUI.skin.box);
            DrawSectionHeader(GeneralDetailsHeader);

            if (scriptType != null)
            {
                DrawDetailRow(ClassNameLabel, scriptType.Name);
                DrawDetailRow(NamespaceLabel, scriptType.Namespace ?? GlobalNamespace);
                DrawDetailRow(BaseTypeLabel, scriptType.BaseType?.Name ?? BaseTypeNone);

                DrawBoolRow(IsAbstractLabel, scriptType.IsAbstract);
                DrawBoolRow(IsInterfaceLabel, scriptType.IsInterface);

                int executionOrder = MonoImporter.GetExecutionOrder(monoScript);
                DrawDetailRow(ExecutionOrderLabel, executionOrder.ToString());
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawAssemblyDetails()
        {
            EditorGUILayout.BeginVertical(GUI.skin.box);
            DrawSectionHeader(AssemblyDetailsHeader);

            if (scriptType != null)
            {
                Assembly assembly = scriptType.Assembly;
                AssemblyName assemblyName = assembly.GetName();
                string asmdefPath = AssemblyInfoHelper.FindAsmdefForAssembly(assembly);
                string displayLocation = asmdefPath ?? AssemblyInfoHelper.ToAssetsRelativePath(assembly.GetLoadedAssemblyPath());

                EditorGUI.BeginDisabledGroup(true);
                DrawDetailRow(AssemblyNameLabel, $"{assemblyName.Name}.{AssemblyInfoHelper.AssemblyExtension}");
                DrawDetailRow(AssemblyVersionLabel, assemblyName.Version.ToString());
                DrawDetailRow(AssemblyLocationLabel, displayLocation);
                EditorGUI.EndDisabledGroup();

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PrefixLabel(AssemblyFileLabel);

                if (GUILayout.Button(SelectInProjectText, GUILayout.Width(ButtonWidth)))
                {
                    operations.SelectAssemblyInProject(displayLocation);
                }

                EditorGUILayout.EndHorizontal();
            }
            else
            {
                EditorGUILayout.HelpBox(NoAssemblyInfoMessage, MessageType.Info);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawPropertiesSection()
        {
            showProperties = EditorGUILayout.BeginFoldoutHeaderGroup(showProperties, PropertiesFieldsHeader);

            if (showProperties)
            {
                EditorGUILayout.BeginVertical(GUI.skin.box);
                propertiesScroll = EditorGUILayout.BeginScrollView(propertiesScroll, GUILayout.Height(ScrollViewHeightSmall));

                if (scriptType != null)
                {
                    if (cachedFields.Length > 0)
                    {
                        foreach (FieldInfo field in cachedFields.OrderBy(f => f.Name))
                        {
                            DrawFieldInfo(field);
                        }
                    }
                    else
                    {
                        EditorGUILayout.HelpBox(NoPropertiesInClassMessage, MessageType.Info);
                    }
                }
                else
                {
                    EditorGUILayout.HelpBox(NoPropertiesMessage, MessageType.Info);
                }

                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void DrawFieldInfo(FieldInfo field)
        {
            EditorGUILayout.BeginVertical(GUI.skin.box);

            string accessibility = TypeNameHelper.GetAccessibilityModifier(field);
            string staticModifier = field.IsStatic ? TypeNameHelper.StaticModifier : string.Empty;
            string fieldTypeName = TypeNameHelper.GetFriendlyTypeName(field.FieldType);

            EditorGUILayout.LabelField($"{accessibility} {staticModifier}{fieldTypeName} {field.Name}", EditorStyles.boldLabel);

            if (field.IsStatic && !field.IsInitOnly)
            {
                try
                {
                    object value = field.GetValue(null);
                    DrawDetailRow(ValueLabel, value?.ToString() ?? NullValue);
                }
                catch
                {
                    DrawDetailRow(ValueLabel, UnableToRetrieveValue);
                }
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawMethodsSection()
        {
            showMethods = EditorGUILayout.BeginFoldoutHeaderGroup(showMethods, MethodsHeader);

            if (showMethods)
            {
                EditorGUILayout.BeginVertical(GUI.skin.box);
                methodsScroll = EditorGUILayout.BeginScrollView(methodsScroll, GUILayout.Height(ScrollViewHeightSmall));

                if (scriptType != null)
                {
                    if (cachedMethods.Length > 0)
                    {
                        foreach (MethodInfo method in cachedMethods.OrderBy(m => m.Name))
                        {
                            DrawMethodInfo(method);
                        }
                    }
                    else
                    {
                        EditorGUILayout.HelpBox(NoMethodsInClassMessage, MessageType.Info);
                    }
                }
                else
                {
                    EditorGUILayout.HelpBox(NoMethodsMessage, MessageType.Info);
                }

                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void DrawMethodInfo(MethodInfo method)
        {
            EditorGUILayout.BeginVertical(GUI.skin.box);

            string accessibility = TypeNameHelper.GetAccessibilityModifier(method);
            string staticModifier = method.IsStatic ? TypeNameHelper.StaticModifier : string.Empty;
            string returnTypeName = TypeNameHelper.GetFriendlyTypeName(method.ReturnType);

            ParameterInfo[] parameters = method.GetParameters();
            string paramsString = string.Join(", ", parameters.Select(p =>
                $"{TypeNameHelper.GetFriendlyTypeName(p.ParameterType)} {p.Name}"));

            EditorGUILayout.LabelField($"{accessibility} {staticModifier}{returnTypeName} {method.Name}({paramsString})");

            if (parameters.Length > 0)
            {
                using (new EditorGUI.IndentLevelScope())
                {
                    foreach (ParameterInfo param in parameters)
                    {
                        EditorGUILayout.LabelField(param.Name, TypeNameHelper.GetFriendlyTypeName(param.ParameterType), EditorStyles.miniLabel);
                    }
                }
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawFullScriptPreview()
        {
            showFullScript = EditorGUILayout.BeginFoldoutHeaderGroup(showFullScript, FullScriptPreviewHeader);

            if (showFullScript && monoScript != null)
            {
                EditorGUILayout.BeginVertical(GUI.skin.box);
                scriptScroll = EditorGUILayout.BeginScrollView(scriptScroll, GUILayout.Height(ScrollViewHeightLarge));

                if (cachedScriptContent != null)
                {
                    GUI.enabled = false;
                    EditorGUILayout.TextArea(cachedScriptContent, GUILayout.ExpandHeight(true));
                    GUI.enabled = true;
                }
                else
                {
                    EditorGUILayout.HelpBox(ScriptNotFoundMessage, MessageType.Warning);
                }

                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void DrawSectionHeader(string title)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawDetailRow(string label, string value)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(label, GUILayout.Width(EditorGUIUtility.labelWidth - LabelWidthPadding));
            EditorGUILayout.LabelField(value, EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawBoolRow(string label, bool value)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(label, GUILayout.Width(EditorGUIUtility.labelWidth - LabelWidthPadding));

            using (new EditorGUI.DisabledGroupScope(true))
            {
                EditorGUILayout.Toggle(value, GUILayout.Width(ToggleWidth));
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawToolbarButton(string text, float width, string tooltip, Action action)
        {
            if (GUILayout.Button(new GUIContent(text, tooltip), GUILayout.Width(width), GUILayout.Height(ToolbarButtonHeight)))
            {
                action();
            }
        }
    }
}
