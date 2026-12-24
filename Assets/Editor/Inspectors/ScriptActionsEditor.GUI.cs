using System;
using System.Globalization;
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
        private const string TypesHeader = "Types Declared in File";
        private const string PropertiesFieldsHeader = "Fields, Properties, Events & Enum Values";
        private const string MethodsHeader = "Methods & Constructors";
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

        private const string PrimaryTypeLabel = "Primary Type";
        private const string NamespaceLabel = "Namespace";
        private const string BaseTypeLabel = "Base Type";
        private const string TypeCountLabel = "Types Found";
        private const string ExecutionOrderLabel = "Execution Order";
        private const string AssemblyNameLabel = "Assembly Name";
        private const string AssemblyVersionLabel = "Assembly Version";
        private const string AssemblyLocationLabel = "Location";
        private const string AssemblyFileLabel = "Assembly File";

        private const string GlobalNamespace = "Global";
        private const string BaseTypeNone = "None";

        private const int ButtonWidth = 120;
        private const int ScrollViewHeightSmall = 260;
        private const int ScrollViewHeightLarge = 300;
        private const float SectionSpacing = 10f;
        private const float LargeSectionSpacing = 15f;
        private const float ButtonSpacing = 4f;
        private const float ColumnWidthPadding = 40f;
        private const float LabelWidthPadding = 4f;
        private const float ToggleWidth = 16f;
        private const float ToolbarButtonHeight = 22f;

        private const string NoAssemblyInfoMessage = "No assembly information available.";
        private const string NoTypesMessage = "No compiled type declarations could be resolved for this file.";
        private const string NoMembersMessage = "No fields, properties, events, or enum values were found.";
        private const string ScriptNotFoundMessage = "Script file not found.";
        private const string ValueLabel = "Value";
        private const string DeclaredInLabel = "Declared in";
        private const string ReadOnlyValueMessage = "Not evaluated (to avoid running a static constructor).";

        private void DrawActionButtonsPanel()
        {
            EditorGUILayout.BeginVertical(GUI.skin.box);
            DrawSectionHeader(ScriptActionsHeader);

            float columnWidth = (EditorGUIUtility.currentViewWidth - ColumnWidthPadding - ButtonSpacing) / 2f;

            EditorGUILayout.BeginHorizontal();
            DrawToolbarButton(FindReferencesSceneText, columnWidth, FindReferencesSceneTooltip,
                operations == null ? null : (Action)operations.FindReferencesInScene);
            GUILayout.Space(ButtonSpacing);
            DrawToolbarButton(FindReferencesProjectText, columnWidth, FindReferencesProjectTooltip,
                operations == null ? null : (Action)operations.FindReferencesInProject);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            DrawToolbarButton(RenameText, columnWidth, RenameTooltip,
                operations == null ? null : (Action)operations.RenameScript);
            GUILayout.Space(ButtonSpacing);
            DrawToolbarButton(DeleteText, columnWidth, DeleteTooltip,
                operations == null ? null : (Action)operations.DeleteScript);
            EditorGUILayout.EndHorizontal();

            if (scriptType != null && scriptType.IsSubclassOf(typeof(ScriptableObject)))
            {
                EditorGUILayout.BeginHorizontal();
                DrawToolbarButton(CreateAssetDialogText, columnWidth, CreateAssetDialogTooltip,
                    operations == null ? null : (Action)operations.CreateScriptableObjectWithDialog);
                GUILayout.Space(ButtonSpacing);
                DrawToolbarButton(CreateAssetHereText, columnWidth, CreateAssetHereTooltip,
                    operations == null ? null : (Action)operations.CreateScriptableObjectInSameFolder);
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawGeneralDetails()
        {
            EditorGUILayout.BeginVertical(GUI.skin.box);
            DrawSectionHeader(GeneralDetailsHeader);

            Type displayType = GetDisplayType();

            if (displayType != null)
            {
                DrawDetailRow(PrimaryTypeLabel, GetShortTypeName(displayType));
                DrawDetailRow(NamespaceLabel, displayType.Namespace ?? GlobalNamespace);
                DrawDetailRow(BaseTypeLabel, displayType.BaseType == null
                    ? BaseTypeNone
                    : TypeNameHelper.GetFriendlyTypeName(displayType.BaseType));
            }
            else
            {
                EditorGUILayout.HelpBox("Unity did not return a primary type for this file. " +
                                        "Other declarations may still be listed below when compilation data is available.",
                    MessageType.Info);
            }

            DrawDetailRow(TypeCountLabel, cachedTypeData.Length.ToString(CultureInfo.InvariantCulture));
            DrawDetailRow(ExecutionOrderLabel, MonoImporter.GetExecutionOrder(monoScript).ToString(CultureInfo.InvariantCulture));

            if (!string.IsNullOrEmpty(typeDiscoveryMessage))
            {
                EditorGUILayout.HelpBox(typeDiscoveryMessage, MessageType.Info);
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

                string displayLocation = asmdefPath ??
                    AssemblyInfoHelper.ToAssetsRelativePath(assembly.GetLoadedAssemblyPath());

                // Use the Assembly Definition when available.
                // Otherwise, fall back to the inspected script asset.
                string projectAssetPath = !string.IsNullOrEmpty(asmdefPath)
                    ? asmdefPath
                    : AssetDatabase.GetAssetPath(monoScript);

                EditorGUI.BeginDisabledGroup(true);

                DrawDetailRow(AssemblyNameLabel,
                    $"{assemblyName.Name}.{AssemblyInfoHelper.AssemblyExtension}");

                DrawDetailRow(AssemblyVersionLabel,
                    assemblyName.Version.ToString());

                DrawDetailRow(AssemblyLocationLabel, displayLocation);

                EditorGUI.EndDisabledGroup();

                EditorGUILayout.BeginHorizontal();

                EditorGUILayout.PrefixLabel(AssemblyFileLabel);

                using (new EditorGUI.DisabledGroupScope(
                        string.IsNullOrEmpty(projectAssetPath)))
                {
                    if (GUILayout.Button(SelectInProjectText, GUILayout.Width(ButtonWidth)))
                    {
                        operations.SelectAssemblyInProject(projectAssetPath);
                    }
                }

                EditorGUILayout.EndHorizontal();
            }
            else
            {
                EditorGUILayout.HelpBox(NoAssemblyInfoMessage, MessageType.Info);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawTypesSection()
        {
            showTypes = EditorGUILayout.BeginFoldoutHeaderGroup(showTypes, TypesHeader);

            if (showTypes)
            {
                EditorGUILayout.BeginVertical(GUI.skin.box);
                typesScroll = EditorGUILayout.BeginScrollView(typesScroll, GUILayout.Height(ScrollViewHeightSmall));

                if (cachedTypeData.Length == 0)
                {
                    EditorGUILayout.HelpBox(NoTypesMessage, MessageType.Info);
                }
                else
                {
                    foreach (TypeReflectionData typeData in cachedTypeData)
                    {
                        DrawTypeOverview(typeData.Type);
                    }
                }

                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void DrawTypeOverview(Type type)
        {
            EditorGUILayout.BeginVertical(GUI.skin.box);

            string kind = GetTypeKind(type);
            string modifiers = GetTypeModifiers(type);
            EditorGUILayout.LabelField(kind + "  " + GetShortTypeName(type), EditorStyles.boldLabel);

            if (!string.IsNullOrEmpty(modifiers))
            {
                EditorGUILayout.LabelField(modifiers, EditorStyles.miniLabel);
            }

            if (type.IsNested && type.DeclaringType != null)
            {
                DrawDetailRow(DeclaredInLabel, GetShortTypeName(type.DeclaringType));
            }

            if (type.IsEnum)
            {
                DrawDetailRow("Underlying Type", TypeNameHelper.GetFriendlyTypeName(Enum.GetUnderlyingType(type)));
                DrawBoolRow("[Flags] Enum", type.IsDefined(typeof(FlagsAttribute), false));
            }
            else if (type.BaseType != null && type.BaseType != typeof(object) && !type.IsInterface)
            {
                DrawDetailRow(BaseTypeLabel, TypeNameHelper.GetFriendlyTypeName(type.BaseType));
            }

            if (type.IsInterface && type.GetInterfaces().Length > 0)
            {
                DrawDetailRow("Inherited Interfaces", string.Join(", ",
                    type.GetInterfaces().Select(TypeNameHelper.GetFriendlyTypeName).ToArray()));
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

                if (cachedTypeData.Length == 0)
                {
                    EditorGUILayout.HelpBox(NoTypesMessage, MessageType.Info);
                }
                else
                {
                    bool hasAnyMembers = cachedTypeData.Any(data =>
                        data.Fields.Length > 0 || data.Properties.Length > 0 || data.Events.Length > 0 ||
                        data.EnumValues.Length > 0);

                    if (!hasAnyMembers)
                    {
                        EditorGUILayout.HelpBox(NoMembersMessage, MessageType.Info);
                    }

                    foreach (TypeReflectionData typeData in cachedTypeData)
                    {
                        DrawTypeOwnerHeader(typeData.Type);

                        if (typeData.Fields.Length > 0)
                        {
                            DrawMemberGroupHeader("Fields");

                            foreach (FieldInfo field in typeData.Fields)
                            {
                                DrawFieldInfo(field);
                            }
                        }

                        if (typeData.Properties.Length > 0)
                        {
                            DrawMemberGroupHeader("Properties");

                            foreach (PropertyInfo property in typeData.Properties)
                            {
                                DrawPropertyInfo(property);
                            }
                        }

                        if (typeData.Events.Length > 0)
                        {
                            DrawMemberGroupHeader("Events");

                            foreach (EventInfo eventInfo in typeData.Events)
                            {
                                DrawEventInfo(eventInfo);
                            }
                        }

                        if (typeData.EnumValues.Length > 0)
                        {
                            DrawMemberGroupHeader("Enum Values");

                            foreach (FieldInfo enumValue in typeData.EnumValues)
                            {
                                DrawEnumValueInfo(enumValue);
                            }
                        }
                    }
                }

                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void DrawFieldInfo(FieldInfo field)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            string modifiers = TypeNameHelper.GetAccessibilityModifier(field);

            if (field.IsStatic && !field.IsLiteral) modifiers += " static";
            if (field.IsLiteral) modifiers += " const";
            else if (field.IsInitOnly) modifiers += " readonly";

            EditorGUILayout.LabelField(modifiers + " " + TypeNameHelper.GetFriendlyTypeName(field.FieldType) +
                                       " " + field.Name, EditorStyles.boldLabel);

            if (field.IsLiteral)
            {
                DrawDetailRow(ValueLabel, FormatConstantValue(field.GetRawConstantValue()));
            }
            else if (field.IsStatic && field.IsInitOnly)
            {
                DrawDetailRow(ValueLabel, ReadOnlyValueMessage);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawPropertyInfo(PropertyInfo property)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            MethodInfo getter = property.GetGetMethod(true);
            MethodInfo setter = property.GetSetMethod(true);
            MethodInfo accessor = getter ?? setter;
            string modifiers = TypeNameHelper.GetAccessibilityModifier(property);

            if (accessor != null && accessor.IsStatic) modifiers += " static";
            if (accessor != null && accessor.IsAbstract) modifiers += " abstract";
            else if (accessor != null && accessor.IsVirtual && !accessor.IsFinal)
                modifiers += accessor.GetBaseDefinition() != accessor ? " override" : " virtual";

            string propertyName = property.Name;
            ParameterInfo[] indexParameters = property.GetIndexParameters();

            if (indexParameters.Length > 0)
            {
                string indexSignature = string.Join(", ", indexParameters.Select(FormatParameter).ToArray());
                propertyName = "this[" + indexSignature + "]";
            }

            EditorGUILayout.LabelField(modifiers + " " + TypeNameHelper.GetFriendlyTypeName(property.PropertyType) +
                                       " " + propertyName, EditorStyles.boldLabel);

            string accessors = string.Join("; ", new[]
            {
                getter == null ? null : GetAccessorDescription("get", getter),
                setter == null ? null : GetAccessorDescription("set", setter)
            }.Where(value => !string.IsNullOrEmpty(value)).ToArray());

            if (!string.IsNullOrEmpty(accessors))
            {
                EditorGUILayout.LabelField(accessors + ";", EditorStyles.miniLabel);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawEventInfo(EventInfo eventInfo)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            MethodInfo accessor = eventInfo.GetAddMethod(true) ?? eventInfo.GetRemoveMethod(true);
            string modifiers = TypeNameHelper.GetAccessibilityModifier(eventInfo);

            if (accessor != null && accessor.IsStatic) modifiers += " static";

            EditorGUILayout.LabelField(modifiers + " event " +
                                       TypeNameHelper.GetFriendlyTypeName(eventInfo.EventHandlerType) +
                                       " " + eventInfo.Name, EditorStyles.boldLabel);

            EditorGUILayout.EndVertical();
        }

        private void DrawEnumValueInfo(FieldInfo enumValue)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(enumValue.Name, EditorStyles.boldLabel);
            DrawDetailRow(ValueLabel, FormatConstantValue(enumValue.GetRawConstantValue()));
            EditorGUILayout.EndVertical();
        }

        private void DrawMethodsSection()
        {
            showMethods = EditorGUILayout.BeginFoldoutHeaderGroup(showMethods, MethodsHeader);

            if (showMethods)
            {
                EditorGUILayout.BeginVertical(GUI.skin.box);
                methodsScroll = EditorGUILayout.BeginScrollView(methodsScroll, GUILayout.Height(ScrollViewHeightSmall));

                if (cachedTypeData.Length == 0)
                {
                    EditorGUILayout.HelpBox(NoTypesMessage, MessageType.Info);
                }
                else
                {
                    bool hasMethods = cachedTypeData.Any(data =>
                        data.Methods.Length > 0 || data.Constructors.Length > 0 || data.Type.TypeInitializer != null);

                    if (!hasMethods)
                    {
                        EditorGUILayout.HelpBox("No methods or constructors were found in the discovered types.", MessageType.Info);
                    }

                    foreach (TypeReflectionData typeData in cachedTypeData)
                    {
                        DrawTypeOwnerHeader(typeData.Type);

                        if (typeData.Constructors.Length > 0 || typeData.Type.TypeInitializer != null)
                        {
                            DrawMemberGroupHeader("Constructors");

                            foreach (ConstructorInfo constructor in typeData.Constructors)
                            {
                                DrawConstructorInfo(constructor, typeData.Type);
                            }

                            if (typeData.Type.TypeInitializer != null)
                            {
                                DrawStaticConstructorInfo(typeData.Type.TypeInitializer, typeData.Type);
                            }
                        }

                        if (typeData.Methods.Length > 0)
                        {
                            DrawMemberGroupHeader("Methods");

                            foreach (MethodInfo method in typeData.Methods)
                            {
                                DrawMethodInfo(method);
                            }
                        }
                    }
                }

                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void DrawConstructorInfo(ConstructorInfo constructor, Type declaringType)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            string parameters = string.Join(", ", constructor.GetParameters().Select(FormatParameter).ToArray());
            string modifiers = TypeNameHelper.GetAccessibilityModifier(constructor);

            if (constructor.IsStatic) modifiers += " static";

            EditorGUILayout.LabelField(modifiers + " " + TypeNameHelper.GetFriendlyTypeName(declaringType) +
                                       "(" + parameters + ")", EditorStyles.boldLabel);

            EditorGUILayout.EndVertical();
        }

        private void DrawStaticConstructorInfo(ConstructorInfo constructor, Type declaringType)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("static " + TypeNameHelper.GetFriendlyTypeName(declaringType) + "()",
                EditorStyles.boldLabel);
            EditorGUILayout.EndVertical();
        }

        private void DrawMethodInfo(MethodInfo method)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            string modifiers = TypeNameHelper.GetAccessibilityModifier(method);

            if (method.IsStatic) modifiers += " static";
            if (method.IsAbstract) modifiers += " abstract";
            else if (method.IsVirtual && !method.IsFinal)
                modifiers += method.GetBaseDefinition() != method ? " override" : " virtual";
            if (method.IsFinal && method.IsVirtual) modifiers += " sealed";
            if ((method.Attributes & MethodAttributes.PinvokeImpl) != 0) modifiers += " extern";

            string methodName = GetMethodDisplayName(method);
            string genericArguments = method.IsGenericMethod
                ? "<" + string.Join(", ", method.GetGenericArguments().Select(argument => argument.Name).ToArray()) + ">"
                : string.Empty;
            string parameters = string.Join(", ", method.GetParameters().Select(FormatParameter).ToArray());

            EditorGUILayout.LabelField(modifiers + " " + TypeNameHelper.GetFriendlyTypeName(method.ReturnType) +
                                       " " + methodName + genericArguments + "(" + parameters + ")",
                EditorStyles.boldLabel);

            EditorGUILayout.EndVertical();
        }

        private void DrawTypeOwnerHeader(Type type)
        {
            EditorGUILayout.BeginVertical(GUI.skin.box);
            EditorGUILayout.LabelField(GetTypeKind(type) + ": " + GetShortTypeName(type), EditorStyles.boldLabel);
            EditorGUILayout.EndVertical();
        }

        private void DrawMemberGroupHeader(string title)
        {
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        }

        private static string GetTypeKind(Type type)
        {
            if (type.IsEnum) return "Enum";
            if (type.IsInterface) return "Interface";
            if (typeof(MulticastDelegate).IsAssignableFrom(type)) return "Delegate";
            if (type.IsValueType) return "Struct";
            return "Class";
        }

        private static string GetTypeModifiers(Type type)
        {
            string modifiers = TypeNameHelper.GetTypeAccessibilityModifier(type);

            if (type.IsAbstract && type.IsSealed) modifiers += " static";
            else
            {
                if (type.IsAbstract && !type.IsInterface) modifiers += " abstract";
                if (type.IsSealed && !type.IsValueType && !type.IsEnum) modifiers += " sealed";
            }

            return modifiers;
        }

        /// <summary>
        /// Returns the type's short display name without its namespace or declaring types.
        /// Generic arguments are retained, while nested types display only their own name.
        /// </summary>
        private static string GetShortTypeName(Type type)
        {
            if (type == null)
            {
                return "<unknown>";
            }

            string typeName = type.Name;
            int genericArityIndex = typeName.IndexOf('`');

            if (genericArityIndex >= 0)
            {
                typeName = typeName.Substring(0, genericArityIndex);
            }

            if (!type.IsGenericType)
            {
                return typeName;
            }

            Type[] genericArguments = type.GetGenericArguments();
            int inheritedGenericArgumentCount = type.IsNested && type.DeclaringType != null &&
                                                type.DeclaringType.IsGenericType
                ? type.DeclaringType.GetGenericArguments().Length
                : 0;
            int ownGenericArgumentCount = genericArguments.Length - inheritedGenericArgumentCount;

            if (ownGenericArgumentCount <= 0)
            {
                return typeName;
            }

            Type[] ownGenericArguments = genericArguments
                .Skip(inheritedGenericArgumentCount)
                .Take(ownGenericArgumentCount)
                .ToArray();

            string genericArgumentNames = string.Join(", ",
                ownGenericArguments.Select(TypeNameHelper.GetFriendlyTypeName).ToArray());

            return typeName + "<" + genericArgumentNames + ">";
        }

        private static string GetAccessorDescription(string name, MethodInfo accessor)
        {
            return TypeNameHelper.GetAccessibilityModifier(accessor) + " " + name;
        }

        private static string GetMethodDisplayName(MethodInfo method)
        {
            switch (method.Name)
            {
                case "op_Addition": return "operator +";
                case "op_Subtraction": return "operator -";
                case "op_Multiply": return "operator *";
                case "op_Division": return "operator /";
                case "op_Modulus": return "operator %";
                case "op_Equality": return "operator ==";
                case "op_Inequality": return "operator !=";
                case "op_GreaterThan": return "operator >";
                case "op_LessThan": return "operator <";
                case "op_GreaterThanOrEqual": return "operator >=";
                case "op_LessThanOrEqual": return "operator <=";
                case "op_BitwiseAnd": return "operator &";
                case "op_BitwiseOr": return "operator |";
                case "op_ExclusiveOr": return "operator ^";
                case "op_LeftShift": return "operator <<";
                case "op_RightShift": return "operator >>";
                case "op_UnaryNegation": return "operator -";
                case "op_UnaryPlus": return "operator +";
                case "op_LogicalNot": return "operator !";
                case "op_OnesComplement": return "operator ~";
                case "op_Increment": return "operator ++";
                case "op_Decrement": return "operator --";
                case "op_True": return "operator true";
                case "op_False": return "operator false";
                case "op_Implicit": return "implicit operator";
                case "op_Explicit": return "explicit operator";
                default: return method.Name;
            }
        }

        private static string FormatParameter(ParameterInfo parameter)
        {
            string modifier = string.Empty;
            Type parameterType = parameter.ParameterType;

            if (parameterType.IsByRef)
            {
                parameterType = parameterType.GetElementType();

                if (parameter.IsOut) modifier = "out ";
                else if (parameter.IsIn) modifier = "in ";
                else modifier = "ref ";
            }

            if (parameter.IsDefined(typeof(ParamArrayAttribute), false))
            {
                modifier = "params ";
            }

            string result = modifier + TypeNameHelper.GetFriendlyTypeName(parameterType) + " " + parameter.Name;

            if (parameter.IsOptional)
            {
                try
                {
                    result += " = " + FormatConstantValue(parameter.DefaultValue);
                }
                catch
                {
                    // Some metadata defaults cannot be represented as source constants.
                }
            }

            return result;
        }

        private static string FormatConstantValue(object value)
        {
            if (value == null) return "null";
            if (value == DBNull.Value) return "DBNull.Value";
            if (value == Missing.Value) return "Missing.Value";

            if (value is string) return "\"" + value + "\"";
            if (value is char) return "'" + value + "'";
            if (value is bool) return (bool)value ? "true" : "false";

            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private void DrawFullScriptPreview()
        {
            showFullScript = EditorGUILayout.BeginFoldoutHeaderGroup(showFullScript, FullScriptPreviewHeader);

            if (showFullScript)
            {
                EditorGUILayout.BeginVertical(GUI.skin.box);
                scriptScroll = EditorGUILayout.BeginScrollView(scriptScroll, GUILayout.Height(ScrollViewHeightLarge));

                if (cachedScriptContent != null)
                {
                    using (new EditorGUI.DisabledGroupScope(true))
                    {
                        EditorGUILayout.TextArea(cachedScriptContent, GUILayout.ExpandHeight(true));
                    }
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
            using (new EditorGUI.DisabledGroupScope(action == null))
            {
                if (GUILayout.Button(new GUIContent(text, tooltip), GUILayout.Width(width),
                    GUILayout.Height(ToolbarButtonHeight)))
                {
                    action();
                }
            }
        }
    }
}
