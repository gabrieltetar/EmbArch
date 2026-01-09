using Embarch.Core.Constants;

namespace Embarch.Core.Models
{
    public enum EmbFileType
    {
        SourceC,
        SourceCPP,
        HeaderC,
        HeaderCPP,
        Linkerscript,
        RegisterMemoryMap,
        Documentation,
        Batch,
        Workspace,
        Makefile,
        Binaries,
        StartupCode,
        Other
    }

    public class EmbFile
    {
        private static readonly Dictionary<string, EmbFileType> ExtensionMap = new(StringComparer.OrdinalIgnoreCase)
        {
            [".c"] = EmbFileType.SourceC,
            [".cpp"] = EmbFileType.SourceCPP,
            [".h"] = EmbFileType.HeaderC,
            [".hpp"] = EmbFileType.HeaderCPP,
            [".ld"] = EmbFileType.Linkerscript,
            [".svd"] = EmbFileType.RegisterMemoryMap,
            [".txt"] = EmbFileType.Documentation,
            [".bat"] = EmbFileType.Batch,
            [".cmd"] = EmbFileType.Batch,
            [".vbs"] = EmbFileType.Batch,
            [".code-workspace"] = EmbFileType.Workspace,
            [WorkspaceConstants.WorkspaceFileExtension] = EmbFileType.Workspace, // ✅ Now references shared constant!
            [".bin"] = EmbFileType.Binaries,
            [".hex"] = EmbFileType.Binaries,
            [".d"] = EmbFileType.Binaries,
            [".o"] = EmbFileType.Binaries,
            [".s"] = EmbFileType.StartupCode
        };

        // Parameterless constructor for serialization
        public EmbFile()
        {
            Name = string.Empty;
            FullPath = string.Empty;
            Type = EmbFileType.Other;
        }

        public EmbFile(string file_name)
        {
            if (string.IsNullOrWhiteSpace(file_name))
                throw new ArgumentException("File name cannot be null or empty.", nameof(file_name));

            FullPath = file_name;
            Name = System.IO.Path.GetFileName(file_name);
            Type = GetFileType(file_name, Name);
        }

        public string Name { get; set; }
        public string FullPath { get; set; }
        public EmbFileType Type { get; set; }

        public string FileType => GetFileTypeDisplay(Type);

        private static EmbFileType GetFileType(string filePath, string fileName)
        {
            var ext = System.IO.Path.GetExtension(filePath);

            if (ExtensionMap.TryGetValue(ext, out var type))
                return type;

            if (string.Equals(fileName, "Makefile", StringComparison.OrdinalIgnoreCase))
                return EmbFileType.Makefile;

            return EmbFileType.Other;
        }

        private static string GetFileTypeDisplay(EmbFileType type) => type switch
        {
            EmbFileType.SourceC => "C Source",
            EmbFileType.SourceCPP => "C++ Source",
            EmbFileType.HeaderC => "C Header",
            EmbFileType.HeaderCPP => "C++ Header",
            EmbFileType.Linkerscript => "Linker Script",
            EmbFileType.RegisterMemoryMap => "Register Memory Map",
            EmbFileType.Documentation => "Documentation",
            EmbFileType.Batch => "Batch Script",
            EmbFileType.Workspace => "Workspace",
            EmbFileType.Makefile => "Makefile",
            EmbFileType.Binaries => "Binary",
            EmbFileType.StartupCode => "Startup Code",
            EmbFileType.Other => "Other",
            _ => "Other"
        };
    }

}