using System;
using System.Reflection;

namespace Thisaislan.ScriptInsights.Editor.Utilities
{
    internal static class TypeNameHelper
    {
        internal const string PublicModifier = "public";
        internal const string PrivateModifier = "private";
        internal const string ProtectedModifier = "protected";
        internal const string InternalModifier = "internal";
        internal const string StaticModifier = "static ";

        internal static string GetFriendlyTypeName(Type type)
        {
            if (type == typeof(int))
            {
                return "int";
            }

            if (type == typeof(uint))
            {
                return "uint";
            }

            if (type == typeof(long))
            {
                return "long";
            }

            if (type == typeof(ulong))
            {
                return "ulong";
            }

            if (type == typeof(short))
            {
                return "short";
            }

            if (type == typeof(ushort))
            {
                return "ushort";
            }

            if (type == typeof(byte))
            {
                return "byte";
            }

            if (type == typeof(sbyte))
            {
                return "sbyte";
            }

            if (type == typeof(float))
            {
                return "float";
            }

            if (type == typeof(double))
            {
                return "double";
            }

            if (type == typeof(decimal))
            {
                return "decimal";
            }

            if (type == typeof(bool))
            {
                return "bool";
            }

            if (type == typeof(char))
            {
                return "char";
            }

            if (type == typeof(string))
            {
                return "string";
            }

            if (type == typeof(object))
            {
                return "object";
            }

            if (type == typeof(void))
            {
                return "void";
            }

            return type.Name;
        }

        internal static string GetAccessibilityModifier(FieldInfo field)
        {
            return GetAccessibilityModifier(field.IsPublic, field.IsPrivate, field.IsFamily);
        }

        internal static string GetAccessibilityModifier(MethodInfo method)
        {
            return GetAccessibilityModifier(method.IsPublic, method.IsPrivate, method.IsFamily);
        }

        private static string GetAccessibilityModifier(bool isPublic, bool isPrivate, bool isFamily)
        {
            if (isPublic)
            {
                return PublicModifier;
            }

            if (isPrivate)
            {
                return PrivateModifier;
            }

            if (isFamily)
            {
                return ProtectedModifier;
            }

            return InternalModifier;
        }
    }
}
