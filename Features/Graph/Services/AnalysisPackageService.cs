using Embarch.Core.Services;
using Microsoft.Extensions.Logging;
using System.IO.Compression;
using System.Text;
using System.Xml.Serialization;
using System;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Embarch.Features.Graph.Services
{
    public record FunctionIndex(
        string FileName,
        string Name,
        string CoolName,
        string SourceFile,
        int LineNumber,
        long Size,
        bool IsPresent,
        bool IsLarge,
        string? Warning
    );

    public record ReadFunctionResult(string? Content, string? Warning);

    public interface IAnalysisPackageService
    {
        /// <summary>
        /// Lists functions contained in the analysis package without extracting bodies.
        /// Returns basic metadata and size/presence flags.
        /// </summary>
        Task<List<FunctionIndex>> ListFunctionsInPackageAsync(string packagePath, long largeThresholdBytes = 2_000_000);

        /// <summary>
        /// Reads the function body from the package. If the body is large, a warning is returned
        /// but the content is still returned (caller should handle it appropriately).
        /// </summary>
        Task<ReadFunctionResult> ReadFunctionBodyAsync(string packagePath, string functionFileName, long largeThresholdBytes = 5_000_000);
    }

    public class AnalysisPackageService : IAnalysisPackageService
    {
        private readonly ILogger<AnalysisPackageService> _logger;

        public AnalysisPackageService(ILogger<AnalysisPackageService> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<List<FunctionIndex>> ListFunctionsInPackageAsync(string packagePath, long largeThresholdBytes = 2_000_000)
        {
            var result = new List<FunctionIndex>();

            if (!File.Exists(packagePath))
            {
                _logger.LogWarning("Package not found: {Path}", packagePath);
                return result;
            }

            try
            {
                using var fs = new FileStream(packagePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                using var archive = new ZipArchive(fs, ZipArchiveMode.Read);
                var metaEntry = archive.GetEntry("analysis.xml");
                if (metaEntry == null)
                {
                    _logger.LogWarning("analysis.xml not found in package: {Path}", packagePath);
                    return result;
                }

                AnalysisDto? dto;
                using (var entryStream = metaEntry.Open())
                using (var reader = new StreamReader(entryStream, Encoding.UTF8))
                {
                    var xmlSerializer = new XmlSerializer(typeof(AnalysisDto));
                    dto = xmlSerializer.Deserialize(reader) as AnalysisDto;
                }

                if (dto == null)
                {
                    _logger.LogWarning("Failed to read analysis metadata from package: {Path}", packagePath);
                    return result;
                }

                foreach (var f in dto.Functions)
                {
                    var fileName = f.FileName ?? string.Empty;
                    var entry = archive.GetEntry(Path.Combine("functions", fileName));
                    bool present = entry != null;
                    long size = present ? entry!.Length : 0;
                    bool isLarge = size > largeThresholdBytes;
                    string? warning = null;

                    if (!present)
                    {
                        warning = "Function body missing in package.";
                        _logger.LogWarning("Function file missing in package '{Package}': {File}", packagePath, fileName);
                    }
                    else if (isLarge)
                    {
                        warning = $"Function body is large ({size} bytes).";
                        _logger.LogInformation("Function body large in package '{Package}': {File} ({Size} bytes)", packagePath, fileName, size);
                    }

                    result.Add(new FunctionIndex(
                        FileName: fileName,
                        Name: f.Name ?? string.Empty,
                        CoolName: f.CoolName ?? string.Empty,
                        SourceFile: f.SourceFile ?? string.Empty,
                        LineNumber: f.LineNumber,
                        Size: size,
                        IsPresent: present,
                        IsLarge: isLarge,
                        Warning: warning
                    ));
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to list functions in package: {Path}", packagePath);
                return result;
            }
        }

        public async Task<ReadFunctionResult> ReadFunctionBodyAsync(string packagePath, string functionFileName, long largeThresholdBytes = 5_000_000)
        {
            if (!File.Exists(packagePath))
            {
                var msg = "Package not found.";
                _logger.LogWarning(msg + " {Path}", packagePath);
                return new ReadFunctionResult(null, msg);
            }

            try
            {
                using var fs = new FileStream(packagePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                using var archive = new ZipArchive(fs, ZipArchiveMode.Read);
                var entry = archive.GetEntry(Path.Combine("functions", functionFileName));
                if (entry == null)
                {
                    var msg = "Function body not found in package.";
                    _logger.LogWarning(msg + " {Package}:{File}", packagePath, functionFileName);
                    return new ReadFunctionResult(null, msg);
                }

                var size = entry.Length;
                string? warning = null;
                if (size > largeThresholdBytes)
                {
                    warning = $"Function body is large ({size} bytes).";
                    _logger.LogInformation("Reading large function body from package: {Package}:{File} ({Size} bytes)", packagePath, functionFileName, size);
                }

                using var es = entry.Open();
                using var sr = new StreamReader(es, Encoding.UTF8);
                var content = await sr.ReadToEndAsync().ConfigureAwait(false);
                return new ReadFunctionResult(content, warning);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to read function body from package: {Package}:{File}", packagePath, functionFileName);
                return new ReadFunctionResult(null, ex.Message);
            }
        }
    }
}
