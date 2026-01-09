using Embarch.Core.Analysis;
using Embarch.Core.Services;
using Embarch.Core.Models;
using Microsoft.Extensions.Logging;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml.Serialization;
using System;
using System.Collections.Generic;
using Embarch.Features.Workspace.Models;

namespace Embarch.Features.Graph.Services
{
    public interface IAnalysisPersistenceService
    {
        void SaveAnalysis(EmbAnalysis analysis, string workspacePath, string? fileName = null);
        EmbAnalysis? LoadAnalysis(string analysisFilePath);
        string GenerateAnalysisFilePath(string workspacePath, string analysisName);
    }

    public class AnalysisPersistenceService : IAnalysisPersistenceService
    {
        private const string GraphsSubfolder = ".embarch";
        private const string AnalysisFileExtension = ".analysis";
        private static readonly XmlSerializer _analysisSerializer = new XmlSerializer(typeof(EmbAnalysis));

        private readonly ILogger<AnalysisPersistenceService> _logger;

        public AnalysisPersistenceService(ILogger<AnalysisPersistenceService> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void SaveAnalysis(EmbAnalysis analysis, string workspacePath, string? fileName = null)
        {
            if (string.IsNullOrEmpty(workspacePath))
                throw new ArgumentException("Workspace path cannot be null or empty", nameof(workspacePath));

            if (analysis == null)
                throw new ArgumentNullException(nameof(analysis));

            var graphsFolder = WorkspaceModel.GetEmbarchFolder(workspacePath);
            Directory.CreateDirectory(graphsFolder);

            var useZip = false;
            string analysisFilePath;

            if (!string.IsNullOrEmpty(fileName))
            {
                // Decide based on the provided fileName suffix
                if (fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    analysisFilePath = Path.Combine(graphsFolder, fileName);
                    useZip = true;
                }
                else if (fileName.EndsWith(AnalysisFileExtension, StringComparison.OrdinalIgnoreCase))
                {
                    analysisFilePath = Path.Combine(graphsFolder, fileName);
                    useZip = false;
                }
                else
                {
                    // No recognized extension provided - assume zipped analysis by default
                    analysisFilePath = Path.Combine(graphsFolder, fileName);
                    analysisFilePath = Path.ChangeExtension(analysisFilePath, ".analysis.zip");
                    useZip = true;
                }
            }
            else
            {
                // No filename provided - generate a unique zipped analysis file path
                analysisFilePath = GenerateAnalysisFilePath(workspacePath, analysis.Metadata?.Name ?? analysis.Level.ToString());
                useZip = true;
            }

            string? tempFilePath = null;
            try
            {
                if (useZip)
                {
                    tempFilePath = analysisFilePath + ".tmp";

                    using (var fs = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                    using (var archive = new ZipArchive(fs, ZipArchiveMode.Create))
                    {
                        var dto = analysis.ToDto();

                        foreach (var f in dto.Functions)
                        {
                            if (string.IsNullOrWhiteSpace(f.FileName))
                            {
                                f.FileName = SanitizeFileName(f.Name);
                                if (string.IsNullOrWhiteSpace(f.FileName))
                                    f.FileName = $"func_{Guid.NewGuid():N}.txt";
                                else
                                    f.FileName = f.FileName + ".txt";
                            }
                        }

                        var metadataEntry = archive.CreateEntry("analysis.xml");
                        using (var entryStream = metadataEntry.Open())
                        using (var writer = new StreamWriter(entryStream, Encoding.UTF8))
                        {
                            var ns = new XmlSerializerNamespaces();
                            ns.Add("", "");
                            var xmlSerializer = new XmlSerializer(typeof(AnalysisDto));
                            xmlSerializer.Serialize(writer, dto, ns);
                        }

                        foreach (var f in dto.Functions)
                        {
                            var name = Path.Combine("functions", f.FileName ?? $"func_{Guid.NewGuid():N}.txt");
                            var entry = archive.CreateEntry(name);
                            using var es = entry.Open();
                            using var w = new StreamWriter(es, Encoding.UTF8);
                            w.Write(f.Content ?? string.Empty);
                        }
                    }

                    if (File.Exists(analysisFilePath)) File.Delete(analysisFilePath);
                    File.Move(tempFilePath, analysisFilePath);
                    _logger.LogInformation("Analysis package saved: {Level} to {FilePath}", analysis.Level, analysisFilePath);
                }
                else
                {
                    tempFilePath = analysisFilePath + ".tmp";
                    using (var writer = new StreamWriter(tempFilePath))
                    {
                        _analysisSerializer.Serialize(writer, analysis);
                    }

                    File.Move(tempFilePath, analysisFilePath, overwrite: true);
                    _logger.LogInformation("Analysis saved: {Level} to {FilePath}", analysis.Level, analysisFilePath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save analysis: {Level}", analysis.Level);
                if (tempFilePath != null && File.Exists(tempFilePath))
                {
                    try { File.Delete(tempFilePath); }
                    catch { /* Ignore cleanup errors */ }
                }
                throw;
            }
        }

        public EmbAnalysis? LoadAnalysis(string analysisFilePath)
        {
            if (!File.Exists(analysisFilePath))
            {
                _logger.LogWarning("Analysis file not found: {FilePath}", analysisFilePath);
                return null;
            }

            try
            {
                if (analysisFilePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ||
                    (analysisFilePath.EndsWith(AnalysisFileExtension, StringComparison.OrdinalIgnoreCase) && analysisFilePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)))
                {
                    using var fs = new FileStream(analysisFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    using var archive = new ZipArchive(fs, ZipArchiveMode.Read);
                    var metaEntry = archive.GetEntry("analysis.xml");
                    if (metaEntry == null)
                    {
                        _logger.LogWarning("analysis.xml not found in package: {Path}", analysisFilePath);
                        return null;
                    }

                    AnalysisDto? dto;
                    using (var entryStream = metaEntry.Open())
                    using (var metaReader = new StreamReader(entryStream, Encoding.UTF8))
                    {
                        var xmlSerializer = new XmlSerializer(typeof(AnalysisDto));
                        dto = xmlSerializer.Deserialize(metaReader) as AnalysisDto;
                    }

                    if (dto == null)
                    {
                        _logger.LogWarning("Failed to read analysis metadata from package: {Path}", analysisFilePath);
                        return null;
                    }

                    foreach (var f in dto.Functions)
                    {
                        if (string.IsNullOrWhiteSpace(f.FileName))
                            continue;

                        var entry = archive.GetEntry(Path.Combine("functions", f.FileName));
                        if (entry == null)
                            continue;

                        using var es = entry.Open();
                        using var sr = new StreamReader(es, Encoding.UTF8);
                        f.Content = sr.ReadToEnd();
                    }

                    var loadedAnalysis = dto.ToDomain();
                    _logger.LogInformation("Analysis package loaded: {Level} from {Path}", loadedAnalysis.Level, analysisFilePath);
                    return loadedAnalysis;
                }

                using var plainReader = new StreamReader(analysisFilePath);
                var plainAnalysis = _analysisSerializer.Deserialize(plainReader) as EmbAnalysis;

                if (plainAnalysis == null)
                {
                    _logger.LogWarning("Invalid analysis DTO in file: {FilePath}", analysisFilePath);
                    return null;
                }

                _logger.LogInformation("Analysis loaded: {Level} from {FilePath}", plainAnalysis.Level, analysisFilePath);
                return plainAnalysis;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load analysis from: {FilePath}", analysisFilePath);
                return null;
            }
        }

        public string GenerateAnalysisFilePath(string workspacePath, string analysisName)
        {
            var graphsFolder = WorkspaceModel.GetEmbarchFolder(workspacePath);
            var safeName = SanitizeFileName(analysisName);
            var baseFileName = string.IsNullOrEmpty(safeName) ? "analysis" : safeName;

            // Default to a zipped analysis filename
            var filePath = Path.Combine(graphsFolder, baseFileName + AnalysisFileExtension + ".zip");

            int counter = 1;
            while (File.Exists(filePath))
            {
                filePath = Path.Combine(graphsFolder, $"{baseFileName}_{counter}{AnalysisFileExtension}.zip");
                counter++;
            }

            return filePath;
        }

        private static string SanitizeFileName(string name)
        {
            var invalidChars = Path.GetInvalidFileNameChars();
            var sanitized = string.Join("_", name.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
            return sanitized.Trim();
        }
    }
}
