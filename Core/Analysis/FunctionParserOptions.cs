using CppAst;

namespace Embarch.Core.Analysis
{
    /// <summary>
    /// Configuration options for the C/C++ function parser.
    /// </summary>
    public class FunctionParserOptions
    {
        /// <summary>
        /// Use CppAst (Clang-based) parser. If false, uses regex-based parser.
        /// Default: true
        /// </summary>
        public bool UseCppAst { get; set; } = true;

        /// <summary>
        /// Additional include directories for CppAst parsing.
        /// </summary>
        public List<string> IncludeDirectories { get; set; } = new();

        /// <summary>
        /// Additional preprocessor defines for CppAst parsing.
        /// Example: "DEBUG", "NDEBUG", "MY_MACRO=1"
        /// </summary>
        public List<string> Defines { get; set; } = new();

        /// <summary>
        /// System include directories (e.g., compiler standard library paths).
        /// </summary>
        public List<string> SystemIncludeDirectories { get; set; } = new();

        /// <summary>
        /// Target platform for parsing (e.g., "win32", "linux", "arm").
        /// Default: auto-detect
        /// </summary>
        public string? TargetPlatform { get; set; }

        /// <summary>
        /// Whether to parse macros in CppAst.
        /// Default: true
        /// </summary>
        public bool ParseMacros { get; set; } = true;

        /// <summary>
        /// Whether to parse comments in CppAst.
        /// Default: false
        /// </summary>
        public bool ParseComments { get; set; } = false;

        /// <summary>
        /// Creates CppParserOptions from these settings.
        /// </summary>
        internal CppParserOptions ToCppParserOptions()
        {
            var options = new CppParserOptions
            {
                ParseMacros = ParseMacros,
                ParseComments = ParseComments,
                AutoSquashTypedef = true
            };

            // Add include directories
            foreach (var includeDir in IncludeDirectories)
            {
                options.IncludeFolders.Add(includeDir);
            }

            // Add system include directories
            foreach (var sysIncludeDir in SystemIncludeDirectories)
            {
                options.SystemIncludeFolders.Add(sysIncludeDir);
            }

            // Add defines
            foreach (var define in Defines)
            {
                options.Defines.Add(define);
            }

            return options;
        }

        /// <summary>
        /// Creates default options for embedded C projects.
        /// </summary>
        public static FunctionParserOptions CreateEmbeddedDefaults()
        {
            return new FunctionParserOptions
            {
                UseCppAst = true,
                ParseMacros = true,
                ParseComments = false,
                Defines = new List<string>
                {
                    // Common embedded defines
                    "__GNUC__",
                    "__arm__",
                    "NDEBUG"
                }
            };
        }

        /// <summary>
        /// Creates options that use regex-based parsing (for compatibility/fallback).
        /// </summary>
        public static FunctionParserOptions CreateRegexMode()
        {
            return new FunctionParserOptions
            {
                UseCppAst = false
            };
        }
    }
}
