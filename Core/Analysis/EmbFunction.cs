using CppAst;
using Embarch.Core.Models;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Text.RegularExpressions;

namespace Embarch.Core.Analysis
{
    public partial class EmbFunction
    {
        public string Name { get; set; } = "";
        public string ReturnType { get; set; } = "";
        public string[] Parameters { get; set; } = [];
        public EmbFile SourceFile { get; set; } = new EmbFile();
        public EmbEntity Entity { get; set; } = new EmbEntity("");
        public int LineNumber { get; set; }
        public string Content { get; set; } = "";
        public List<string> InlineAssemblyBlocks { get; set; } = new();
        public List<string> CalledFunctions { get; set; } = new();
        public List<string> CallingFunctions { get; set; } = new();

        public bool IsCalled => CallingFunctions?.Count > 0;

        public bool IsEntryPoint => Name == "main";

        /// <summary>
        /// Gets a user-friendly display name for the function.
        /// For regular functions: "functionName(n)" where n is parameter count
        /// For C++ class methods: "MethodName(n)" (without class prefix)
        /// Assembly functions: "label"
        /// </summary>
        public string CoolName
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Name))
                    return "(unnamed)";

                // For C++ class methods, extract just the method name (after ::)
                var displayName = Name;
                var lastColonIndex = Name.LastIndexOf("::");
                if (lastColonIndex >= 0 && lastColonIndex + 2 < Name.Length)
                {
                    displayName = Name.Substring(lastColonIndex + 2);
                }

                // For assembly functions (N/A return type), just show the name
                if (ReturnType == "N/A")
                {
                    return displayName;
                }

                // Add parameter count indicator
                if (Parameters == null || Parameters.Length == 0)
                {
                    return $"{displayName}()";
                }
                else if (Parameters.Length == 1)
                {
                    return $"{displayName}(1)";
                }
                else
                {
                    return $"{displayName}({Parameters.Length})";
                }
            }
        }

        // Flag to control which parser to use
        private static bool _useCppAst = true;
        private static FunctionParserOptions _parserOptions = new();

        /// <summary>
        /// Sets whether to use CppAst parser (true) or regex-based parser (false).
        /// Defaults to true (CppAst).
        /// </summary>
        public static void SetParserMode(bool useCppAst)
        {
            _useCppAst = useCppAst;
            _parserOptions.UseCppAst = useCppAst;
        }

        /// <summary>
        /// Sets the parser options for function parsing.
        /// </summary>
        public static void SetParserOptions(FunctionParserOptions options)
        {
            _parserOptions = options ?? new FunctionParserOptions();
            _useCppAst = _parserOptions.UseCppAst;
        }

        /// <summary>
        /// Gets the current parser options.
        /// </summary>
        public static FunctionParserOptions GetParserOptions()
        {
            return _parserOptions;
        }

        // Compiled regex patterns using source generators (fallback mode)
        [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline | RegexOptions.Compiled)]
        private static partial Regex MultiLineCommentRegex();

        [GeneratedRegex(@"//[^\n]*", RegexOptions.Compiled)]
        private static partial Regex SingleLineCommentRegex();

        [GeneratedRegex(@"([a-zA-Z_][\w]*(?:::[a-zA-Z_][\w]*)?)\s*\(", RegexOptions.Compiled)]
        private static partial Regex FunctionCallRegex();

        [GeneratedRegex(@"\bbl\s+([a-zA-Z_][\w]*)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ArmBranchLinkRegex();

        [GeneratedRegex(@"\bblx\s+([a-zA-Z_][\w]*)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ArmBranchLinkExchangeRegex();

        [GeneratedRegex(@"\bcall\s+([a-zA-Z_][\w]*)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex X86CallRegex();

        [GeneratedRegex(@"\bjmp\s+([a-zA-Z_][\w]*)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex X86JumpRegex();

        [GeneratedRegex(@"^([a-zA-Z_][\w]*)\s*:", RegexOptions.Compiled)]
        private static partial Regex AssemblyLabelRegex();

        [GeneratedRegex(@"^([a-zA-Z_][\w]*)::", RegexOptions.Compiled)]
        private static partial Regex CppClassNameRegex();

        [GeneratedRegex(@"asm\s*\(([^)]*)\);", RegexOptions.Singleline | RegexOptions.Compiled)]
        private static partial Regex GccInlineAsmRegex();

        [GeneratedRegex(@"__asm\s*{([^}]*)}", RegexOptions.Singleline | RegexOptions.Compiled)]
        private static partial Regex MsvcInlineAsmRegex();

        /// <summary>
        /// Populate each function's CallingFunctions list based on the CalledFunctions of other functions.
        /// For every caller in <paramref name="functions"/>, each name in caller.CalledFunctions will cause
        /// the caller's name to be added to any function(s) with a matching Name.
        /// Existing CallingFunctions are cleared first. Duplicate entries are avoided.
        /// </summary>
        public static void PopulateCallingFunctions(List<EmbFunction> functions)
        {
            if (functions == null) return;

            // Ensure lists exist and clear previous data
            foreach (var f in functions)
            {
                if (f == null) continue;
                f.CallingFunctions ??= new List<string>();
                f.CallingFunctions.Clear();
            }

            // Build name -> functions map (multiple functions may share a name)
            var nameMap = new Dictionary<string, List<EmbFunction>>();
            foreach (var f in functions)
            {
                if (f == null || string.IsNullOrEmpty(f.Name)) continue;
                if (!nameMap.TryGetValue(f.Name, out var list))
                {
                    list = new List<EmbFunction>();
                    nameMap[f.Name] = list;
                }
                list.Add(f);
            }

            // For each caller, record its name on the Called functions' CallingFunctions lists
            foreach (var caller in functions)
            {
                if (caller == null || caller.CalledFunctions == null) continue;

                foreach (var calledName in caller.CalledFunctions)
                {
                    if (string.IsNullOrWhiteSpace(calledName)) continue;
                    if (!nameMap.TryGetValue(calledName, out var targets)) continue;

                    foreach (var target in targets)
                    {
                        target.CallingFunctions ??= new List<string>();
                        if (!target.CallingFunctions.Contains(caller.Name))
                            target.CallingFunctions.Add(caller.Name);
                    }
                }
            }
        }

        // Static method to parse functions from a file
        // Now takes an EmbFile instance so returned EmbFunction.SourceFile can reference the domain object.
        private static List<EmbFunction> ParseFunctionsFromFile(EmbFile embFile, ILogger? logger = null)
        {
            var functions = new List<EmbFunction>();

            try
            {
                // Assembly files always use regex-based parsing
                if (embFile.Name.EndsWith(".s") || embFile.Name.EndsWith(".asm"))
                {
                    return ParseAssemblyFile(embFile);
                }

                // C/C++ files: try CppAst first, fall back to regex if needed
                if (embFile.Name.EndsWith(".c") || embFile.Name.EndsWith(".cpp") ||
                    embFile.Name.EndsWith(".h") || embFile.Name.EndsWith(".hpp"))
                {
                    if (_useCppAst)
                    {
                        try
                        {
                            return ParseCppFileWithCppAst(embFile, logger);
                        }
                        catch (Exception ex)
                        {
                            // Log the CppAst failure and fall back to regex-based parsing
                            logger?.LogWarning(ex,
                                "CppAst parsing failed for {FileName}, falling back to regex parser. Error: {Message}",
                                embFile.Name, ex.Message);
                            return ParseCppFileWithRegex(embFile);
                        }
                    }
                    else
                    {
                        return ParseCppFileWithRegex(embFile);
                    }
                }
            }
            catch (IOException ioEx)
            {
                logger?.LogError(ioEx, "Failed to read file {FileName}: {Message}", embFile.Name, ioEx.Message);
                return new List<EmbFunction>();
            }

            return functions;
        }

        /// <summary>
        /// Parses C/C++ file using CppAst library (Clang-based, most accurate).
        /// </summary>
        private static List<EmbFunction> ParseCppFileWithCppAst(EmbFile embFile, ILogger? logger = null)
        {
            var functions = new List<EmbFunction>();

            // Use configured options or create defaults
            var options = _parserOptions?.ToCppParserOptions() ?? new CppParserOptions
            {
                ParseMacros = true,
                ParseComments = false,
                AutoSquashTypedef = true
            };

            logger?.LogDebug("Parsing {FileName} with CppAst (includes: {IncludeCount}, defines: {DefineCount})",
                embFile.Name, options.IncludeFolders.Count, options.Defines.Count);

            // Parse the file
            var compilation = CppParser.ParseFile(embFile.FullPath, options);

            // Check for parsing errors (warnings are OK)
            if (compilation.HasErrors)
            {
                var errorMessages = string.Join("; ",
                    compilation.Diagnostics.Messages
                        .Where(m => m.Type == CppLogMessageType.Error)
                        .Select(m => m.Text));

                logger?.LogWarning("CppAst parsing errors for {FileName}: {Errors}",
                    embFile.Name, errorMessages);

                throw new InvalidOperationException(
                    $"CppAst parsing failed with {compilation.Diagnostics.Messages.Count(m => m.Type == CppLogMessageType.Error)} errors: {errorMessages}");
            }

            // Read the file content once for extracting function bodies
            var fileContent = File.ReadAllText(embFile.FullPath);

            // Extract functions from the compilation (only actual function definitions)
            foreach (var cppFunction in compilation.Functions)
            {
                var functionName = cppFunction.Name;
                var returnType = cppFunction.ReturnType.GetDisplayName();

                // Extract parameters
                var parameters = cppFunction.Parameters
                    .Select(p => $"{p.Type.GetDisplayName()} {p.Name}".Trim())
                    .ToArray();

                // Get source location
                int lineNumber = cppFunction.Span.Start.Line;

                // Extract function body using span information
                string content = ExtractFunctionBody(fileContent, cppFunction.Span.Start.Offset, cppFunction.Span.End.Offset);

                // Extract inline assembly blocks
                var inlineAsmBlocks = new List<string>();
                foreach (Match asmMatch in GccInlineAsmRegex().Matches(content))
                    inlineAsmBlocks.Add(asmMatch.Value);
                foreach (Match asmMatch in MsvcInlineAsmRegex().Matches(content))
                    inlineAsmBlocks.Add(asmMatch.Value);

                // Extract called functions (this filters out keywords like 'if', 'sizeof', etc.)
                var calledFunctions = ExtractCalledFunctions(content);

                functions.Add(new EmbFunction
                {
                    Name = functionName,
                    ReturnType = returnType,
                    Parameters = parameters,
                    SourceFile = embFile,
                    LineNumber = lineNumber,
                    Content = content,
                    InlineAssemblyBlocks = inlineAsmBlocks,
                    CalledFunctions = calledFunctions
                });
            }

            logger?.LogDebug("CppAst successfully parsed {Count} function definitions from {FileName}",
                functions.Count, embFile.Name);

            return functions;
        }

        /// <summary>
        /// Extracts function body content from file text using span offsets.
        /// </summary>
        private static string ExtractFunctionBody(string fileContent, int startOffset, int endOffset)
        {
            if (startOffset < 0 || endOffset > fileContent.Length || startOffset >= endOffset)
                return "";

            // Find the opening brace after the function signature
            int braceIndex = fileContent.IndexOf('{', startOffset);
            if (braceIndex == -1 || braceIndex >= endOffset)
                return "";

            int closingBrace = FindMatchingBrace(fileContent, braceIndex);
            if (closingBrace == -1)
                return "";

            return fileContent.Substring(braceIndex, closingBrace - braceIndex + 1);
        }

        /// <summary>
        /// Parses C/C++ file using regex-based approach (fallback method).
        /// </summary>
        private static List<EmbFunction> ParseCppFileWithRegex(EmbFile embFile)
        {
            var functions = new List<EmbFunction>();
            var text = File.ReadAllText(embFile.FullPath);
            var lines = text.Split('\n');

            // Remove comments to avoid false matches
            var textWithoutComments = RemoveComments(text);

            // C/C++ keywords that should never be function names
            var reservedKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                // Control flow
                "if", "else", "while", "for", "do", "switch", "case", "default", "goto",
                // Operators and built-ins
                "return", "sizeof", "typeof", "offsetof", "alignof", "decltype",
                // Casts
                "static_cast", "dynamic_cast", "const_cast", "reinterpret_cast",
                // Assembly
                "asm", "__asm", "__asm__",
                // C++11+ keywords
                "noexcept", "static_assert", "typeid",
                // Exception handling
                "catch", "throw", "try",
                // Preprocessor-like
                "defined", "pragma",
                // Variadic macros
                "va_start", "va_end", "va_arg", "va_copy",
                // Storage and type keywords
                "auto", "const", "volatile", "static", "extern", "inline", "virtual",
                "register", "mutable", "explicit", "constexpr", "thread_local",
                // Type keywords
                "void", "int", "char", "short", "long", "float", "double", "bool",
                "signed", "unsigned", "struct", "class", "union", "enum", "typedef",
                // Memory and operators
                "new", "delete", "operator",
                // Other keywords
                "namespace", "using", "template", "typename", "public", "private", "protected",
                "friend", "this", "nullptr", "true", "false", "break", "continue"
            };

            // C/C++ function parsing (global and class/struct)
            var functionPattern = @"(?:(?:static|inline|extern|virtual|explicit|constexpr|const|volatile)\s+)*" +
                                 @"([a-zA-Z_][\w\s\*&<>,:\[\]]*?)\s+" +
                                 @"([a-zA-Z_][\w]*(?:::[a-zA-Z_][\w]*)?)\s*" +
                                 @"\(([^\{]*?)\)\s*" +
                                 @"(?:const|override|final|noexcept)?\s*" +
                                 @"\{";

            var functionMatches = Regex.Matches(textWithoutComments, functionPattern, RegexOptions.Multiline);

            foreach (Match match in functionMatches)
            {
                var returnType = match.Groups[1].Value.Trim();
                var functionName = match.Groups[2].Value;
                var paramsText = match.Groups[3].Value;

                // Skip if the function name is a reserved keyword
                if (reservedKeywords.Contains(functionName))
                    continue;

                // Skip if function name is empty or invalid
                if (string.IsNullOrWhiteSpace(functionName))
                    continue;

                var parameters = paramsText
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => p.Trim())
                    .Where(p => !string.IsNullOrWhiteSpace(p))
                    .ToArray();

                int startIndex = FindFunctionInOriginalText(text, functionName, returnType);
                if (startIndex == -1)
                {
                    startIndex = text.IndexOf(functionName + "(", StringComparison.Ordinal);
                    if (startIndex == -1) continue;
                }

                int startLine = CalculateLineNumber(lines, startIndex);
                int bodyStart = text.IndexOf('{', startIndex);
                int bodyEnd = bodyStart >= 0 ? FindMatchingBrace(text, bodyStart) : -1;

                string content = bodyStart >= 0 && bodyEnd > bodyStart
                    ? text.Substring(bodyStart, bodyEnd - bodyStart + 1)
                    : "";

                var inlineAsmBlocks = new List<string>();
                foreach (Match asmMatch in GccInlineAsmRegex().Matches(content))
                    inlineAsmBlocks.Add(asmMatch.Value);
                foreach (Match asmMatch in MsvcInlineAsmRegex().Matches(content))
                    inlineAsmBlocks.Add(asmMatch.Value);

                var calledFunctions = ExtractCalledFunctions(content);

                functions.Add(new EmbFunction
                {
                    Name = functionName,
                    ReturnType = returnType,
                    Parameters = parameters,
                    SourceFile = embFile,
                    LineNumber = startLine,
                    Content = content,
                    InlineAssemblyBlocks = inlineAsmBlocks,
                    CalledFunctions = calledFunctions
                });
            }

            return functions;
        }

        /// <summary>
        /// Parses assembly files (.s, .asm).
        /// </summary>
        private static List<EmbFunction> ParseAssemblyFile(EmbFile embFile)
        {
            var functions = new List<EmbFunction>();
            var text = File.ReadAllText(embFile.FullPath);
            var lines = text.Split('\n');

            for (int i = 0; i < lines.Length; i++)
            {
                var match = AssemblyLabelRegex().Match(lines[i]);
                if (match.Success)
                {
                    var functionName = match.Groups[1].Value;
                    int startLine = i;
                    int endLine = lines.Length;

                    for (int j = i + 1; j < lines.Length; j++)
                    {
                        if (AssemblyLabelRegex().IsMatch(lines[j]))
                        {
                            endLine = j;
                            break;
                        }
                    }

                    string content = string.Join("\n", lines[startLine..endLine]);
                    var calledFunctions = ExtractCalledFunctionsFromAssembly(content);

                    functions.Add(new EmbFunction
                    {
                        Name = functionName,
                        ReturnType = "N/A",
                        Parameters = [],
                        SourceFile = embFile,
                        LineNumber = i + 1,
                        Content = content,
                        CalledFunctions = calledFunctions
                    });
                }
            }

            return functions;
        }

        /// <summary>
        /// Removes C/C++ comments from the source text to avoid false matches.
        /// Handles both single-line (//) and multi-line (/* */) comments.
        /// </summary>
        private static string RemoveComments(string text)
        {
            // Remove multi-line comments /* ... */
            var result = MultiLineCommentRegex().Replace(text, " ");

            // Remove single-line comments //...
            result = SingleLineCommentRegex().Replace(result, " ");

            return result;
        }

        /// <summary>
        /// Finds the position of a function in the original text by matching both name and return type.
        /// </summary>
        private static int FindFunctionInOriginalText(string text, string functionName, string returnType)
        {
            // Try to find the function signature
            var escapedReturnType = Regex.Escape(returnType.Replace(" ", @"\s+"));
            var escapedFunctionName = Regex.Escape(functionName);

            // Look for pattern: returnType functionName(
            var pattern = escapedReturnType + @"\s+" + escapedFunctionName + @"\s*\(";
            var match = Regex.Match(text, pattern);

            return match.Success ? match.Index : -1;
        }

        /// <summary>
        /// Calculates the line number from character position in text.
        /// </summary>
        private static int CalculateLineNumber(string[] lines, int charPosition)
        {
            int charCount = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                charCount += lines[i].Length + 1; // +1 for newline
                if (charCount > charPosition)
                {
                    return i + 1;
                }
            }
            return 1;
        }

        /// <summary>
        /// Extracts function calls from C/C++ function content.
        /// Looks for patterns like: functionName(...) 
        /// Excludes keywords, control flow statements, and inline assembly.
        /// </summary>
        private static List<string> ExtractCalledFunctions(string content)
        {
            var calledFunctions = new HashSet<string>();

            if (string.IsNullOrWhiteSpace(content))
                return new List<string>();

            // Common C/C++ keywords and statements to exclude (case-insensitive)
            var excludedKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                // Control flow
                "if", "else", "while", "for", "do", "switch", "case", "default", "goto",
                // Operators and built-ins
                "return", "sizeof", "typeof", "offsetof", "alignof", "decltype",
                // Casts
                "static_cast", "dynamic_cast", "const_cast", "reinterpret_cast",
                // Assembly
                "asm", "__asm", "__asm__",
                // C++11+ keywords
                "noexcept", "static_assert", "typeid",
                // Exception handling
                "catch", "throw", "try",
                // Preprocessor-like
                "defined", "pragma",
                // Variadic macros
                "va_start", "va_end", "va_arg", "va_copy"
            };

            var matches = FunctionCallRegex().Matches(content);

            foreach (Match match in matches)
            {
                var funcName = match.Groups[1].Value;

                // Exclude empty or whitespace-only names
                if (string.IsNullOrWhiteSpace(funcName))
                    continue;

                // Exclude keywords (case-insensitive comparison)
                if (excludedKeywords.Contains(funcName))
                    continue;

                calledFunctions.Add(funcName);
            }

            return calledFunctions.OrderBy(f => f).ToList();
        }

        /// <summary>
        /// Extracts function calls from assembly code.
        /// Looks for branch/call instructions: bl, b, call, jmp, etc.
        /// </summary>
        private static List<string> ExtractCalledFunctionsFromAssembly(string content)
        {
            var calledFunctions = new HashSet<string>();

            if (string.IsNullOrWhiteSpace(content))
                return new List<string>();

            // Use generated regex patterns
            void AddMatches(Regex regex)
            {
                var matches = regex.Matches(content);
                foreach (Match match in matches)
                {
                    var funcName = match.Groups[1].Value;
                    calledFunctions.Add(funcName);
                }
            }

            AddMatches(ArmBranchLinkRegex());
            AddMatches(ArmBranchLinkExchangeRegex());
            AddMatches(X86CallRegex());
            AddMatches(X86JumpRegex());

            return calledFunctions.ToList();
        }

        // Helper to find matching closing brace for C/C++ function body
        private static int FindMatchingBrace(string text, int openBraceIndex)
        {
            int depth = 0;
            for (int i = openBraceIndex; i < text.Length; i++)
            {
                if (text[i] == '{') depth++;
                else if (text[i] == '}')
                {
                    depth--;
                    if (depth == 0) return i;
                }
            }
            return -1;
        }

        public static List<EmbFunction> ParseFiles(IEnumerable<EmbFile> files, ILogger? logger)
        {
            var result = new List<EmbFunction>();
            var fileCount = 0;

            foreach (var file in files)
            {
                if (file == null) continue;
                fileCount++;

                try
                {
                    var funcs = EmbFunction.ParseFunctionsFromFile(file, logger);
                    if (funcs?.Count > 0)
                    {
                        result.AddRange(funcs);

                        logger?.LogDebug("Parsed {Count} functions from {FileName} using {Parser}",
                            funcs.Count, file.Name, _useCppAst ? "CppAst" : "Regex");

                        // Log each function found in this file
                        logger?.LogDebug("  Functions in {FileName}: {FunctionNames}",
                            file.Name,
                            string.Join(", ", funcs.Select(f => $"{f.Name}({f.Parameters?.Length ?? 0})")));
                    }
                    else
                    {
                        logger?.LogDebug("No functions found in {FileName}", file.Name);
                    }
                }
                catch (Exception ex)
                {
                    logger?.LogWarning(ex, "Failed to parse {FileName} at {FilePath}: {Message}",
                        file.Name, file.FullPath, ex.Message);
                }
            }

            logger?.LogInformation("Parsed total of {TotalFunctions} functions from {FileCount} files",
                result.Count, fileCount);

            return result;
        }

        /// <summary>
        /// Extracts the C++ class name from a function name if it follows the ClassName::MethodName pattern.
        /// Returns null if no class name is found.
        /// </summary>
        public static string? GetClassNameCPP(string functionName)
        {
            if (string.IsNullOrWhiteSpace(functionName)) return null;

            // Check for C++ class member pattern: ClassName::MethodName
            var match = CppClassNameRegex().Match(functionName);
            if (match.Success)
            {
                return match.Groups[1].Value;
            }

            return null;
        }
    }
}