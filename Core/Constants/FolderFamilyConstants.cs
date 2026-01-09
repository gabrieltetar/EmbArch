namespace Embarch.Core.Constants
{
    /// <summary>
    /// Centralized constants for folder family type detection.
    /// Maps folder name patterns to EmbFamily types.
    /// </summary>
    public static class FolderFamilyConstants
    {
        /// <summary>
        /// Folder name patterns that indicate Application family.
        /// </summary>
        public static class Application
        {
            public const string App = "app";
            public const string Main = "main";
            public const string Core = "core";
            public const string Src = "src";
            public const string Source = "source";

            /// <summary>
            /// All patterns for Application family detection (lowercase).
            /// </summary>
            public static readonly string[] Patterns =
            {
                App,
                Main,
                Core,
                Src,
                Source
            };
        }

        /// <summary>
        /// Folder name patterns that indicate Middlewares family.
        /// </summary>
        public static class Middlewares
        {
            public const string Middleware = "middleware";
            public const string MiddlewaresFolder = "middlewares";
            public const string Mw = "mw";

            /// <summary>
            /// All patterns for Middlewares family detection (lowercase).
            /// </summary>
            public static readonly string[] Patterns =
            {
                Middleware,
                MiddlewaresFolder,
                Mw
            };
        }

        /// <summary>
        /// Folder name patterns that indicate Drivers family.
        /// </summary>
        public static class Drivers
        {
            public const string Driver = "driver";
            public const string DriversFolder = "drivers";
            public const string Drv = "drv";
            public const string Bsp = "bsp";
            public const string Hal = "hal";

            /// <summary>
            /// All patterns for Drivers family detection (lowercase).
            /// </summary>
            public static readonly string[] Patterns =
            {
                Driver,
                DriversFolder,
                Drv,
                Bsp,
                Hal
            };
        }
    }
}
