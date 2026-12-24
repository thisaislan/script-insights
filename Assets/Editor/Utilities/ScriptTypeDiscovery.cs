using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEditor.Compilation;
using ReflectionAssembly = System.Reflection.Assembly;

namespace Thisaislan.ScriptInsights.Editor.Utilities
{
    /// <summary>
    /// Finds the compiled types declared in one C# source file.
    /// Unity's compilation pipeline identifies the assembly containing a source file,
    /// while the source scanner identifies the declarations belonging to that file.
    /// Reflection is then used to inspect the compiled declarations.
    /// </summary>
    internal static class ScriptTypeDiscovery
    {
        internal static Type[] DiscoverTypes(string absoluteFilePath, Type primaryType, out string message)
        {
            message = null;

            if (string.IsNullOrEmpty(absoluteFilePath) || !File.Exists(absoluteFilePath))
            {
                message = "The source file could not be found.";
                return GetPrimaryTypeFallback(primaryType);
            }

            string source;

            try
            {
                source = File.ReadAllText(absoluteFilePath);
            }
            catch (Exception exception)
            {
                message = "Unable to read the source file: " + exception.Message;
                return GetPrimaryTypeFallback(primaryType);
            }

            List<string> declaredMetadataNames = CSharpTypeDeclarationParser.Parse(source);
            ReflectionAssembly reflectionAssembly = FindReflectionAssembly(absoluteFilePath, primaryType);

            if (reflectionAssembly == null)
            {
                message = "The compiled assembly for this source file could not be located. " +
                          "Only the primary MonoScript type, when available, can be inspected.";
                return GetPrimaryTypeFallback(primaryType);
            }

            Type[] assemblyTypes = GetLoadableTypes(reflectionAssembly);
            Dictionary<string, Type> typesByMetadataName = new Dictionary<string, Type>(StringComparer.Ordinal);

            foreach (Type type in assemblyTypes)
            {
                if (type == null || string.IsNullOrEmpty(type.FullName))
                {
                    continue;
                }

                if (!typesByMetadataName.ContainsKey(type.FullName))
                {
                    typesByMetadataName.Add(type.FullName, type);
                }
            }

            List<Type> discoveredTypes = new List<Type>();
            HashSet<string> addedNames = new HashSet<string>(StringComparer.Ordinal);

            foreach (string metadataName in declaredMetadataNames)
            {
                Type type;

                if (typesByMetadataName.TryGetValue(metadataName, out type) && addedNames.Add(type.FullName))
                {
                    discoveredTypes.Add(type);
                }
            }

            // MonoScript.GetClass() is Unity's authoritative primary type. Keep it as a
            // fallback if a valid source declaration was not understood by the scanner.
            if (primaryType != null && primaryType.Assembly == reflectionAssembly)
            {
                if (declaredMetadataNames.Count == 0)
                {
                    AddTypeAndNestedTypes(primaryType, discoveredTypes, addedNames);
                }
                else if (addedNames.Add(primaryType.FullName))
                {
                    discoveredTypes.Add(primaryType);
                }
            }

            if (discoveredTypes.Count == 0)
            {
                message = declaredMetadataNames.Count == 0
                    ? "No class, struct, interface, enum, delegate, or record declarations were found in this file."
                    : "The declarations were found in the source, but their compiled types could not be resolved. " +
                      "Check the Unity Console for compilation errors.";
            }

            return discoveredTypes.ToArray();
        }

        private static Type[] GetPrimaryTypeFallback(Type primaryType)
        {
            if (primaryType == null)
            {
                return Array.Empty<Type>();
            }

            List<Type> types = new List<Type>();
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            AddTypeAndNestedTypes(primaryType, types, names);
            return types.ToArray();
        }

        private static void AddTypeAndNestedTypes(Type type, List<Type> types, HashSet<string> addedNames)
        {
            if (type == null || string.IsNullOrEmpty(type.FullName) || !addedNames.Add(type.FullName))
            {
                return;
            }

            types.Add(type);

            Type[] nestedTypes;

            try
            {
                nestedTypes = type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic);
            }
            catch
            {
                return;
            }

            foreach (Type nestedType in nestedTypes.OrderBy(t => t.MetadataToken))
            {
                if (!nestedType.IsDefined(typeof(CompilerGeneratedAttribute), false))
                {
                    AddTypeAndNestedTypes(nestedType, types, addedNames);
                }
            }
        }

        private static ReflectionAssembly FindReflectionAssembly(string absoluteFilePath, Type primaryType)
        {
            if (primaryType != null)
            {
                return primaryType.Assembly;
            }

            string normalizedPath = NormalizePath(absoluteFilePath);
            List<UnityEditor.Compilation.Assembly> compilationAssemblies = new List<UnityEditor.Compilation.Assembly>();

            AddCompilationAssemblies(compilationAssemblies, AssembliesType.Editor);
            AddCompilationAssemblies(compilationAssemblies, AssembliesType.Player);

            UnityEditor.Compilation.Assembly matchingCompilationAssembly = compilationAssemblies.FirstOrDefault(
                compilationAssembly => compilationAssembly.sourceFiles != null &&
                                       compilationAssembly.sourceFiles.Any(sourceFile =>
                                           string.Equals(NormalizePath(sourceFile), normalizedPath,
                                               PathComparison)));

            if (matchingCompilationAssembly == null)
            {
                return null;
            }

            // Unity 6.5+ exposes the assemblies that are currently loaded by the active
            // execution context. This avoids stale Assembly references during code reloads.
            // Keep the legacy path for older Unity versions where CurrentAssemblies is unavailable.
#if UNITY_6000_5_OR_NEWER
            IEnumerable<ReflectionAssembly> loadedAssemblies =
                UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies();
#else
            IEnumerable<ReflectionAssembly> loadedAssemblies = AppDomain.CurrentDomain.GetAssemblies();
#endif

            return loadedAssemblies.FirstOrDefault(assembly =>
                string.Equals(assembly.GetName().Name, matchingCompilationAssembly.name,
                    StringComparison.Ordinal));
        }

        private static readonly StringComparison PathComparison =
            Path.DirectorySeparatorChar == '\\' ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        private static string NormalizePath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            try
            {
                return Path.GetFullPath(path).Replace('\\', '/');
            }
            catch
            {
                return path.Replace('\\', '/');
            }
        }

        private static void AddCompilationAssemblies(
            List<UnityEditor.Compilation.Assembly> destination,
            AssembliesType assembliesType)
        {
            try
            {
                UnityEditor.Compilation.Assembly[] assemblies = CompilationPipeline.GetAssemblies(assembliesType);

                if (assemblies == null)
                {
                    return;
                }

                foreach (UnityEditor.Compilation.Assembly assembly in assemblies)
                {
                    if (assembly != null && !destination.Any(existing => existing.name == assembly.name))
                    {
                        destination.Add(assembly);
                    }
                }
            }
            catch
            {
                // A compilation target may not be available in every Unity editor state.
            }
        }

        private static Type[] GetLoadableTypes(ReflectionAssembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                return exception.Types.Where(type => type != null).ToArray();
            }
            catch
            {
                return Array.Empty<Type>();
            }
        }

        /// <summary>
        /// A small declaration scanner rather than a full C# parser. It ignores comments,
        /// character/string literals and preprocessor directive lines, and understands
        /// namespaces, nested types, generic arity, records and delegate declarations.
        /// Only declarations that also exist in the compiled assembly are returned.
        /// </summary>
        private static class CSharpTypeDeclarationParser
        {
            private enum ScopeKind
            {
                Other,
                Namespace,
                Type
            }

            private sealed class Scope
            {
                internal ScopeKind Kind;
                internal string Name;
            }

            private sealed class Token
            {
                internal string Text;
                internal bool IsIdentifier;
                internal bool IsEscapedIdentifier;
            }

            internal static List<string> Parse(string source)
            {
                List<Token> tokens = Tokenize(source);
                List<string> declarations = new List<string>();
                List<Scope> scopes = new List<Scope>();
                Dictionary<int, Scope> scopesToOpen = new Dictionary<int, Scope>();
                string fileScopedNamespace = null;

                for (int index = 0; index < tokens.Count; index++)
                {
                    Token token = tokens[index];

                    if (token.Text == "}")
                    {
                        if (scopes.Count > 0)
                        {
                            scopes.RemoveAt(scopes.Count - 1);
                        }

                        continue;
                    }

                    if (token.Text == "{")
                    {
                        Scope openingScope;

                        if (!scopesToOpen.TryGetValue(index, out openingScope))
                        {
                            openingScope = new Scope { Kind = ScopeKind.Other, Name = null };
                        }

                        scopes.Add(openingScope);
                        continue;
                    }

                    if (IsKeyword(token, "namespace"))
                    {
                        int terminatorIndex;
                        string namespaceName = ReadQualifiedName(tokens, index + 1, out terminatorIndex);

                        if (!string.IsNullOrEmpty(namespaceName) && terminatorIndex < tokens.Count)
                        {
                            if (tokens[terminatorIndex].Text == ";")
                            {
                                fileScopedNamespace = JoinNamespace(GetCurrentNamespace(scopes, fileScopedNamespace), namespaceName);
                            }
                            else if (tokens[terminatorIndex].Text == "{")
                            {
                                scopesToOpen[terminatorIndex] = new Scope
                                {
                                    Kind = ScopeKind.Namespace,
                                    Name = namespaceName
                                };
                            }
                        }

                        continue;
                    }

                    if (IsKeyword(token, "class") || IsKeyword(token, "struct") ||
                        IsKeyword(token, "interface") || IsKeyword(token, "enum") || IsKeyword(token, "record"))
                    {
                        int nameIndex = index + 1;

                        if (IsKeyword(token, "record") && nameIndex < tokens.Count &&
                            (IsKeyword(tokens[nameIndex], "class") || IsKeyword(tokens[nameIndex], "struct")))
                        {
                            nameIndex++;
                        }

                        if (nameIndex >= tokens.Count || !tokens[nameIndex].IsIdentifier)
                        {
                            continue;
                        }

                        string metadataTypeName = BuildMetadataTypeName(tokens, nameIndex, scopes, fileScopedNamespace);

                        if (!string.IsNullOrEmpty(metadataTypeName) && !declarations.Contains(metadataTypeName))
                        {
                            declarations.Add(metadataTypeName);
                        }

                        int bodyIndex = FindTypeBody(tokens, nameIndex);

                        if (bodyIndex >= 0)
                        {
                            scopesToOpen[bodyIndex] = new Scope
                            {
                                Kind = ScopeKind.Type,
                                Name = GetMetadataIdentifier(tokens, nameIndex)
                            };
                        }

                        continue;
                    }

                    if (IsKeyword(token, "delegate"))
                    {
                        int nameIndex = FindDelegateName(tokens, index + 1);

                        if (nameIndex >= 0)
                        {
                            string metadataTypeName = BuildMetadataTypeName(tokens, nameIndex, scopes, fileScopedNamespace);

                            if (!string.IsNullOrEmpty(metadataTypeName) && !declarations.Contains(metadataTypeName))
                            {
                                declarations.Add(metadataTypeName);
                            }
                        }
                    }
                }

                return declarations;
            }

            private static string BuildMetadataTypeName(
                List<Token> tokens,
                int nameIndex,
                List<Scope> scopes,
                string fileScopedNamespace)
            {
                List<string> typeNames = new List<string>();

                foreach (Scope scope in scopes)
                {
                    if (scope.Kind == ScopeKind.Type && !string.IsNullOrEmpty(scope.Name))
                    {
                        typeNames.Add(scope.Name);
                    }
                }

                typeNames.Add(GetMetadataIdentifier(tokens, nameIndex));
                string typePath = string.Join("+", typeNames.ToArray());
                string namespaceName = GetCurrentNamespace(scopes, fileScopedNamespace);

                return string.IsNullOrEmpty(namespaceName) ? typePath : namespaceName + "." + typePath;
            }

            private static string GetCurrentNamespace(List<Scope> scopes, string fileScopedNamespace)
            {
                List<string> namespaceNames = new List<string>();

                if (!string.IsNullOrEmpty(fileScopedNamespace))
                {
                    namespaceNames.Add(fileScopedNamespace);
                }

                foreach (Scope scope in scopes)
                {
                    if (scope.Kind == ScopeKind.Namespace && !string.IsNullOrEmpty(scope.Name))
                    {
                        namespaceNames.Add(scope.Name);
                    }
                }

                return string.Join(".", namespaceNames.ToArray());
            }

            private static string JoinNamespace(string parent, string child)
            {
                if (string.IsNullOrEmpty(parent))
                {
                    return child;
                }

                return parent + "." + child;
            }

            private static string ReadQualifiedName(List<Token> tokens, int startIndex, out int terminatorIndex)
            {
                StringBuilder builder = new StringBuilder();
                int index = startIndex;

                while (index < tokens.Count)
                {
                    Token token = tokens[index];

                    if (token.IsIdentifier)
                    {
                        if (builder.Length > 0 && builder[builder.Length - 1] != '.')
                        {
                            break;
                        }

                        builder.Append(token.Text);
                        index++;
                        continue;
                    }

                    if (token.Text == ".")
                    {
                        builder.Append('.');
                        index++;
                        continue;
                    }

                    break;
                }

                terminatorIndex = index;
                return builder.ToString().Trim('.');
            }

            private static int FindTypeBody(List<Token> tokens, int nameIndex)
            {
                int genericDepth = 0;
                int parenthesisDepth = 0;
                int bracketDepth = 0;

                for (int index = nameIndex + 1; index < tokens.Count; index++)
                {
                    string value = tokens[index].Text;

                    if (value == "<") genericDepth++;
                    else if (value == ">" && genericDepth > 0) genericDepth--;
                    else if (value == "(") parenthesisDepth++;
                    else if (value == ")" && parenthesisDepth > 0) parenthesisDepth--;
                    else if (value == "[") bracketDepth++;
                    else if (value == "]" && bracketDepth > 0) bracketDepth--;
                    else if (genericDepth == 0 && parenthesisDepth == 0 && bracketDepth == 0)
                    {
                        if (value == "{") return index;
                        if (value == ";") return -1;
                    }
                }

                return -1;
            }

            private static int FindDelegateName(List<Token> tokens, int startIndex)
            {
                for (int index = startIndex; index < tokens.Count && tokens[index].Text != ";"; index++)
                {
                    if (!tokens[index].IsIdentifier)
                    {
                        continue;
                    }

                    int nextIndex = index + 1;

                    if (nextIndex < tokens.Count && tokens[nextIndex].Text == "<")
                    {
                        nextIndex = FindMatchingAngleBracket(tokens, nextIndex);
                    }

                    if (nextIndex >= 0 && nextIndex < tokens.Count && tokens[nextIndex].Text == "(")
                    {
                        return index;
                    }
                }

                return -1;
            }

            private static int FindMatchingAngleBracket(List<Token> tokens, int openingIndex)
            {
                int depth = 0;

                for (int index = openingIndex; index < tokens.Count; index++)
                {
                    if (tokens[index].Text == "<") depth++;
                    else if (tokens[index].Text == ">")
                    {
                        depth--;

                        if (depth == 0)
                        {
                            return index + 1;
                        }
                    }
                }

                return -1;
            }

            private static string GetMetadataIdentifier(List<Token> tokens, int nameIndex)
            {
                string name = tokens[nameIndex].Text;
                int genericStart = nameIndex + 1;

                if (genericStart >= tokens.Count || tokens[genericStart].Text != "<")
                {
                    return name;
                }

                int depth = 0;
                int arity = 1;

                for (int index = genericStart; index < tokens.Count; index++)
                {
                    string value = tokens[index].Text;

                    if (value == "<") depth++;
                    else if (value == ">")
                    {
                        depth--;

                        if (depth == 0)
                        {
                            break;
                        }
                    }
                    else if (value == "," && depth == 1)
                    {
                        arity++;
                    }
                }

                return name + "`" + arity;
            }

            private static bool IsKeyword(Token token, string keyword)
            {
                return token != null && token.IsIdentifier && !token.IsEscapedIdentifier && token.Text == keyword;
            }

            private static List<Token> Tokenize(string source)
            {
                List<Token> tokens = new List<Token>();
                int index = 0;

                while (index < source.Length)
                {
                    char current = source[index];

                    if (char.IsWhiteSpace(current))
                    {
                        index++;
                        continue;
                    }

                    if (current == '#' && IsStartOfLine(source, index))
                    {
                        while (index < source.Length && source[index] != '\n') index++;
                        continue;
                    }

                    if (current == '/' && index + 1 < source.Length && source[index + 1] == '/')
                    {
                        index += 2;
                        while (index < source.Length && source[index] != '\n') index++;
                        continue;
                    }

                    if (current == '/' && index + 1 < source.Length && source[index + 1] == '*')
                    {
                        index += 2;

                        while (index + 1 < source.Length && !(source[index] == '*' && source[index + 1] == '/')) index++;
                        index = Math.Min(source.Length, index + 2);
                        continue;
                    }

                    int stringPrefixLength;
                    int quoteCount;
                    bool verbatimString;

                    if (TryGetStringPrefix(source, index, out stringPrefixLength, out verbatimString, out quoteCount))
                    {
                        index = SkipString(source, index + stringPrefixLength, verbatimString, quoteCount);
                        continue;
                    }

                    if (current == '\'')
                    {
                        index = SkipCharacter(source, index + 1);
                        continue;
                    }

                    if (current == '@' && index + 1 < source.Length && IsIdentifierStart(source[index + 1]) ||
                        IsIdentifierStart(current))
                    {
                        bool escaped = current == '@';

                        if (escaped)
                        {
                            index++;
                        }

                        int start = index;
                        index++;

                        while (index < source.Length && IsIdentifierPart(source[index])) index++;

                        tokens.Add(new Token
                        {
                            Text = source.Substring(start, index - start),
                            IsIdentifier = true,
                            IsEscapedIdentifier = escaped
                        });
                        continue;
                    }

                    tokens.Add(new Token { Text = current.ToString(), IsIdentifier = false });
                    index++;
                }

                return tokens;
            }

            private static bool IsStartOfLine(string source, int index)
            {
                for (int cursor = index - 1; cursor >= 0; cursor--)
                {
                    if (source[cursor] == '\n') return true;
                    if (!char.IsWhiteSpace(source[cursor])) return false;
                }

                return true;
            }

            private static bool TryGetStringPrefix(
                string source,
                int index,
                out int prefixLength,
                out bool verbatim,
                out int quoteCount)
            {
                prefixLength = 0;
                quoteCount = 0;
                verbatim = false;
                int cursor = index;

                while (cursor < source.Length && (source[cursor] == '$' || source[cursor] == '@'))
                {
                    if (source[cursor] == '@') verbatim = true;
                    cursor++;
                }

                if (cursor >= source.Length || source[cursor] != '"')
                {
                    return false;
                }

                while (cursor + quoteCount < source.Length && source[cursor + quoteCount] == '"')
                {
                    quoteCount++;
                }

                quoteCount = Math.Max(1, quoteCount);
                prefixLength = cursor - index + quoteCount;
                return true;
            }

            private static int SkipString(string source, int index, bool verbatim, int quoteCount)
            {

                while (index < source.Length)
                {
                    if (source[index] == '"')
                    {
                        if (verbatim && index + 1 < source.Length && source[index + 1] == '"')
                        {
                            index += 2;
                            continue;
                        }

                        int consecutiveQuotes = 0;

                        while (index + consecutiveQuotes < source.Length &&
                               source[index + consecutiveQuotes] == '"')
                        {
                            consecutiveQuotes++;
                        }

                        if (consecutiveQuotes >= quoteCount)
                        {
                            return index + quoteCount;
                        }
                    }

                    if (!verbatim && source[index] == '\\' && index + 1 < source.Length)
                    {
                        index += 2;
                    }
                    else
                    {
                        index++;
                    }
                }

                return source.Length;
            }

            private static int SkipCharacter(string source, int index)
            {
                while (index < source.Length)
                {
                    if (source[index] == '\\' && index + 1 < source.Length)
                    {
                        index += 2;
                    }
                    else if (source[index++] == '\'')
                    {
                        break;
                    }
                }

                return index;
            }

            private static bool IsIdentifierStart(char character)
            {
                return character == '_' || char.IsLetter(character);
            }

            private static bool IsIdentifierPart(char character)
            {
                return character == '_' || char.IsLetterOrDigit(character);
            }
        }
    }
}
