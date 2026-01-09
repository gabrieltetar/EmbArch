using Embarch.Core.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Embarch.Core.Analysis
{
    /// <summary>
    /// Factory for creating EmbAnalysis instances from workspace content.
    /// Implements analysis creation directly using IEmbAnalysis.
    /// </summary>
    public interface IAnalysisFactory
    {
        EmbAnalysis CreateAnalysis(EmbContent content, AnalysisLevel level = AnalysisLevel.Alpha);
    }

    public class AnalysisFactory : IAnalysisFactory
    {
        private readonly IEmbAnalysis _analyzer;
        private readonly ILogger<AnalysisFactory> _logger;

        public AnalysisFactory(IEmbAnalysis analyzer, ILogger<AnalysisFactory> logger)
        {
            _analyzer = analyzer ?? throw new ArgumentNullException(nameof(analyzer));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public EmbAnalysis CreateAnalysis(EmbContent content, AnalysisLevel level = AnalysisLevel.Alpha)
        {
            if (content == null)
            {
                _logger.LogWarning("CreateAnalysis called with null content. Returning empty analysis.");
                return new EmbAnalysis { Level = level };
            }

            try
            {
                _logger.LogInformation("Starting analysis creation (level: {Level})", level);

                var (applicationFunctions, middlewaresFunctions, driversFunctions) = ParseFunctionsFromContent(content);

                var allFunctions = CombineFunctions(applicationFunctions, middlewaresFunctions, driversFunctions);

                PopulateCallingRelationships(allFunctions);

                var analysis = AnalyzeFunctions(applicationFunctions, middlewaresFunctions, driversFunctions, level);

                _logger.LogInformation("Analysis creation completed successfully");
                return analysis ?? new EmbAnalysis { Level = level };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating analysis. Returning empty analysis.");
                return new EmbAnalysis
                {
                    Level = level,
                    ApplicationFunctions = new List<EmbFunction>(),
                    MiddlewaresFunctions = new List<EmbFunction>(),
                    DriversFunctions = new List<EmbFunction>(),
                    Entities = new List<EmbEntity>()
                };
            }
        }

        /// <summary>
        /// Parses functions from the content organized by family (Application, Middlewares, Drivers).
        /// </summary>
        private (List<EmbFunction> Application, List<EmbFunction> Middlewares, List<EmbFunction> Drivers)
            ParseFunctionsFromContent(EmbContent content)
        {
            var folders = content.AllFolders ?? new List<EmbFolder>();
            var lookup = folders.Where(f => f != null).ToLookup(f => f.Family);

            var applicationFiles = GetSourceFiles(lookup[EmbFamily.Application]);
            var middlewaresFiles = GetSourceFiles(lookup[EmbFamily.Middlewares]);
            var driversFiles = GetSourceFiles(lookup[EmbFamily.Drivers]);

            // Remove duplicates - same file might be reached through different folder paths
            applicationFiles = applicationFiles.Distinct(new EmbFileEqualityComparer()).ToList();
            middlewaresFiles = middlewaresFiles.Distinct(new EmbFileEqualityComparer()).ToList();
            driversFiles = driversFiles.Distinct(new EmbFileEqualityComparer()).ToList();

            _logger.LogDebug("Found {AppFiles} application files, {MwFiles} middleware files, {DrvFiles} driver files",
                applicationFiles.Count, middlewaresFiles.Count, driversFiles.Count);

            var applicationFunctions = GetFunctionsFromFiles(applicationFiles);
            var middlewaresFunctions = GetFunctionsFromFiles(middlewaresFiles);
            var driversFunctions = GetFunctionsFromFiles(driversFiles);

            _logger.LogDebug("Parsed {AppFuncs} application functions, {MwFuncs} middleware functions, {DrvFuncs} driver functions",
                applicationFunctions.Count, middlewaresFunctions.Count, driversFunctions.Count);

            // Log detailed breakdown of functions by file for each family
            LogFunctionsByFamily("Application", applicationFunctions);
            LogFunctionsByFamily("Middlewares", middlewaresFunctions);
            LogFunctionsByFamily("Drivers", driversFunctions);

            return (applicationFunctions, middlewaresFunctions, driversFunctions);
        }

        /// <summary>
        /// Extracts source files (C/C++) from folders.
        /// </summary>
        private List<EmbFile> GetSourceFiles(IEnumerable<EmbFolder> folders) =>
            folders.SelectMany(folder => folder.GetAllFiles(true, EmbFileType.SourceC, EmbFileType.SourceCPP))
                   .ToList();

        /// <summary>
        /// Parses functions from a collection of files.
        /// </summary>
        private List<EmbFunction> GetFunctionsFromFiles(List<EmbFile> files)
        {
            if (files is not { Count: > 0 })
                return new List<EmbFunction>();

            return EmbFunction.ParseFiles(files, _logger);
        }

        /// <summary>
        /// Populates calling relationships between functions.
        /// </summary>
        private void PopulateCallingRelationships(List<EmbFunction> allFunctions)
        {
            if (allFunctions.Count > 0)
            {
                _logger.LogDebug("Populating calling relationships for {Count} total functions", allFunctions.Count);
                EmbFunction.PopulateCallingFunctions(allFunctions);
            }
            else
            {
                _logger.LogWarning("No functions found to analyze. The analysis will be empty.");
            }
        }

        /// <summary>
        /// Analyzes functions and creates entities from them.
        /// </summary>
        private EmbAnalysis AnalyzeFunctions(
            List<EmbFunction> applicationFunctions,
            List<EmbFunction> middlewaresFunctions,
            List<EmbFunction> driversFunctions,
            AnalysisLevel level)
        {
            var analysis = _analyzer.Analyze(applicationFunctions, middlewaresFunctions, driversFunctions);

            if (analysis?.Entities is not { Count: > 0 })
            {
                _logger.LogWarning("Analysis produced no entities.");
            }
            else
            {
                _logger.LogInformation("Analysis complete. Created {Count} entities", analysis.Entities.Count);

                // Log entity details
                LogEntityDetails(analysis.Entities);
            }

            return analysis;
        }

        /// <summary>
        /// Logs a detailed breakdown of functions grouped by their source file.
        /// </summary>
        private void LogFunctionsByFamily(string familyName, List<EmbFunction> functions)
        {
            if (functions == null || functions.Count == 0)
            {
                _logger.LogDebug("{FamilyName}: No functions", familyName);
                return;
            }

            var functionsByFile = functions
                .GroupBy(f => f.SourceFile?.Name ?? "Unknown")
                .OrderBy(g => g.Key);

            _logger.LogDebug("{FamilyName} functions breakdown by file:", familyName);

            foreach (var fileGroup in functionsByFile)
            {
                var functionList = string.Join(", ", fileGroup.Select(f => f.CoolName));
                _logger.LogDebug("  {FileName} ({Count}): {Functions}",
                    fileGroup.Key, fileGroup.Count(), functionList);
            }
        }

        /// <summary>
        /// Logs detailed information about each entity and its methods.
        /// </summary>
        private void LogEntityDetails(List<EmbEntity> entities)
        {
            _logger.LogDebug("Entity breakdown ({Count} total):", entities.Count);

            var entitiesByFamily = entities.GroupBy(e => e.Family).OrderBy(g => g.Key);

            foreach (var familyGroup in entitiesByFamily)
            {
                _logger.LogDebug("  {Family} entities ({Count}):", familyGroup.Key, familyGroup.Count());

                foreach (var entity in familyGroup.OrderBy(e => e.Name))
                {
                    var methodNames = string.Join(", ", entity.Methods.Select(m => m.CoolName));
                    var relatedCount = entity.GetRelatedEntities()?.Count ?? 0;

                    _logger.LogDebug("    {EntityName} ({MethodCount} methods, {RelatedCount} relationships): {Methods}",
                        entity.Name, entity.Methods.Count, relatedCount, methodNames);
                }
            }
        }

        /// <summary>
        /// Combines function lists from all families into a single collection.
        /// </summary>
        private List<EmbFunction> CombineFunctions(
            List<EmbFunction> applicationFunctions,
            List<EmbFunction> middlewaresFunctions,
            List<EmbFunction> driversFunctions)
        {
            var totalCapacity = (applicationFunctions?.Count ?? 0) + (middlewaresFunctions?.Count ?? 0) + (driversFunctions?.Count ?? 0);
            var allFunctions = new List<EmbFunction>(totalCapacity);

            if (applicationFunctions != null) allFunctions.AddRange(applicationFunctions);
            if (middlewaresFunctions != null) allFunctions.AddRange(middlewaresFunctions);
            if (driversFunctions != null) allFunctions.AddRange(driversFunctions);

            return allFunctions;
        }

        /// <summary>
        /// Equality comparer for EmbFile that compares files by their full path.
        /// Used to remove duplicate files when collecting from folder hierarchies.
        /// </summary>
        private class EmbFileEqualityComparer : IEqualityComparer<EmbFile>
        {
            public bool Equals(EmbFile? x, EmbFile? y)
            {
                if (ReferenceEquals(x, y)) return true;
                if (x is null || y is null) return false;

                // Compare by full file path (case-insensitive on Windows)
                return string.Equals(x.FullPath, y.FullPath, StringComparison.OrdinalIgnoreCase);
            }

            public int GetHashCode(EmbFile obj)
            {
                if (obj?.FullPath == null) return 0;
                return StringComparer.OrdinalIgnoreCase.GetHashCode(obj.FullPath);
            }
        }
    }
}
