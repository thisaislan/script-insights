using System;
using System.Linq;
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
            if (type == null)
            {
                return "<unknown>";
            }

            if (type.IsByRef)
            {
                return GetFriendlyTypeName(type.GetElementType()) + "&";
            }

            if (type.IsPointer)
            {
                return GetFriendlyTypeName(type.GetElementType()) + "*";
            }

            if (type.IsArray)
            {
                int rank = type.GetArrayRank();
                return GetFriendlyTypeName(type.GetElementType()) + "[" + new string(',', rank - 1) + "]";
            }

            if (type.IsGenericParameter)
            {
                return type.Name;
            }

            if (type == typeof(int)) return "int";
            if (type == typeof(uint)) return "uint";
            if (type == typeof(long)) return "long";
            if (type == typeof(ulong)) return "ulong";
            if (type == typeof(short)) return "short";
            if (type == typeof(ushort)) return "ushort";
            if (type == typeof(byte)) return "byte";
            if (type == typeof(sbyte)) return "sbyte";
            if (type == typeof(float)) return "float";
            if (type == typeof(double)) return "double";
            if (type == typeof(decimal)) return "decimal";
            if (type == typeof(bool)) return "bool";
            if (type == typeof(char)) return "char";
            if (type == typeof(string)) return "string";
            if (type == typeof(object)) return "object";
            if (type == typeof(void)) return "void";

            Type nullableUnderlyingType = Nullable.GetUnderlyingType(type);

            if (nullableUnderlyingType != null)
            {
                return GetFriendlyTypeName(nullableUnderlyingType) + "?";
            }

            if (type.IsNested && type.DeclaringType != null)
            {
                return GetNestedTypeName(type);
            }

            if (!type.IsGenericType)
            {
                return type.Name;
            }

            return GetGenericTypeName(type);
        }

        private static string GetNestedTypeName(Type type)
        {
            string name = StripGenericArity(type.Name);
            Type declaringType = type.DeclaringType;
            int inheritedGenericArguments = declaringType != null && declaringType.IsGenericType
                ? declaringType.GetGenericArguments().Length
                : 0;
            Type[] genericArguments = type.IsGenericType ? type.GetGenericArguments() : Type.EmptyTypes;
            int ownGenericArgumentCount = Math.Max(0, genericArguments.Length - inheritedGenericArguments);

            if (ownGenericArgumentCount > 0)
            {
                Type[] ownArguments = genericArguments.Skip(genericArguments.Length - ownGenericArgumentCount).ToArray();
                name += "<" + string.Join(", ", ownArguments.Select(GetFriendlyTypeName).ToArray()) + ">";
            }

            return GetFriendlyTypeName(declaringType) + "." + name;
        }

        private static string GetGenericTypeName(Type type)
        {
            string name = StripGenericArity(type.Name);
            Type[] genericArguments = type.GetGenericArguments();

            if (genericArguments.Length == 0)
            {
                return name;
            }

            return name + "<" + string.Join(", ", genericArguments.Select(GetFriendlyTypeName).ToArray()) + ">";
        }

        private static string StripGenericArity(string name)
        {
            int arityIndex = name.IndexOf('`');
            return arityIndex >= 0 ? name.Substring(0, arityIndex) : name;
        }

        internal static string GetAccessibilityModifier(FieldInfo field)
        {
            return GetAccessibilityModifier(field.IsPublic, field.IsPrivate, field.IsFamily, field.IsAssembly,
                field.IsFamilyOrAssembly, field.IsFamilyAndAssembly);
        }

        internal static string GetAccessibilityModifier(MethodBase method)
        {
            return GetAccessibilityModifier(method.IsPublic, method.IsPrivate, method.IsFamily, method.IsAssembly,
                method.IsFamilyOrAssembly, method.IsFamilyAndAssembly);
        }

        internal static string GetAccessibilityModifier(PropertyInfo property)
        {
            MethodInfo getter = property.GetGetMethod(true);
            MethodInfo setter = property.GetSetMethod(true);
            MethodInfo accessor = GetMostAccessibleAccessor(getter, setter);
            return accessor == null ? InternalModifier : GetAccessibilityModifier(accessor);
        }

        internal static string GetAccessibilityModifier(EventInfo eventInfo)
        {
            MethodInfo addMethod = eventInfo.GetAddMethod(true);
            MethodInfo removeMethod = eventInfo.GetRemoveMethod(true);
            MethodInfo accessor = GetMostAccessibleAccessor(addMethod, removeMethod);
            return accessor == null ? InternalModifier : GetAccessibilityModifier(accessor);
        }

        private static MethodInfo GetMostAccessibleAccessor(MethodInfo first, MethodInfo second)
        {
            if (first == null) return second;
            if (second == null) return first;
            if (first.IsPublic || second.IsPublic) return first.IsPublic ? first : second;
            if (first.IsFamilyOrAssembly || second.IsFamilyOrAssembly)
                return first.IsFamilyOrAssembly ? first : second;
            if (first.IsFamily || second.IsFamily) return first.IsFamily ? first : second;
            if (first.IsAssembly || second.IsAssembly) return first.IsAssembly ? first : second;
            return first;
        }

        internal static string GetTypeAccessibilityModifier(Type type)
        {
            TypeAttributes visibility = type.Attributes & TypeAttributes.VisibilityMask;

            switch (visibility)
            {
                case TypeAttributes.Public:
                case TypeAttributes.NestedPublic:
                    return PublicModifier;
                case TypeAttributes.NestedPrivate:
                    return PrivateModifier;
                case TypeAttributes.NestedFamily:
                    return ProtectedModifier;
                case TypeAttributes.NotPublic:
                case TypeAttributes.NestedAssembly:
                    return InternalModifier;
                case TypeAttributes.NestedFamORAssem:
                    return "protected internal";
                case TypeAttributes.NestedFamANDAssem:
                    return "private protected";
                default:
                    return InternalModifier;
            }
        }

        private static string GetAccessibilityModifier(
            bool isPublic,
            bool isPrivate,
            bool isFamily,
            bool isAssembly,
            bool isFamilyOrAssembly,
            bool isFamilyAndAssembly)
        {
            if (isPublic) return PublicModifier;
            if (isFamilyOrAssembly) return "protected internal";
            if (isFamilyAndAssembly) return "private protected";
            if (isFamily) return ProtectedModifier;
            if (isPrivate) return PrivateModifier;
            if (isAssembly) return InternalModifier;
            return InternalModifier;
        }
    }
}
