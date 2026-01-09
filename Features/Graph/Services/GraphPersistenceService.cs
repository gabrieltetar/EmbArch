using Embarch.Core.Analysis;
using Embarch.Core.Models;
using Embarch.Core.Services;
using Embarch.Features.Graph.Canvas.Elements;
using Embarch.Features.Graph.Models;
using Microsoft.Extensions.Logging;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml.Serialization;
using Embarch.Features.Workspace.Models;

namespace Embarch.Features.Graph.Services
{
    public interface IGraphPersistenceService
    {
        void SaveGraph(GraphModel graph, string workspacePath);
        GraphModel? LoadGraph(string graphFilePath, EmbContent workspaceContent);
        string GetGraphsFolder(string workspacePath);
        string GenerateGraphFilePath(string workspacePath, string graphName);
    }

    public class GraphPersistenceService : IGraphPersistenceService
    {
        private const string GraphsSubfolder = ".embarch";
        private const string GraphFileExtension = ".graph";
        private static readonly XmlSerializer _serializer = new XmlSerializer(typeof(GraphDto));

        private readonly IGraphFactory _graphFactory;
        private readonly ILogger<GraphPersistenceService> _logger;

        public GraphPersistenceService(IGraphFactory graphFactory, ILogger<GraphPersistenceService> logger)
        {
            _graphFactory = graphFactory ?? throw new ArgumentNullException(nameof(graphFactory));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void SaveGraph(GraphModel graph, string workspacePath)
        {
            if (string.IsNullOrEmpty(workspacePath))
                throw new ArgumentException("Workspace path cannot be null or empty", nameof(workspacePath));

            if (graph?.Metadata == null)
                throw new ArgumentNullException(nameof(graph));

            var graphsFolder = GetGraphsFolder(workspacePath);
            Directory.CreateDirectory(graphsFolder);

            var graphFilePath = GenerateGraphFilePath(workspacePath, graph.Metadata.Name);
            var dto = graph.ToDto();

            string? tempFilePath = null;
            try
            {
                tempFilePath = graphFilePath + ".tmp";
                using (var writer = new StreamWriter(tempFilePath))
                {
                    _serializer.Serialize(writer, dto);
                }

                File.Move(tempFilePath, graphFilePath, overwrite: true);
                _logger.LogInformation("Graph saved: {GraphName} to {FilePath}", graph.Metadata.Name, graphFilePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save graph: {GraphName}", graph.Metadata.Name);
                if (tempFilePath != null && File.Exists(tempFilePath))
                {
                    try { File.Delete(tempFilePath); }
                    catch { /* Ignore cleanup errors */ }
                }
                throw;
            }
        }

        public GraphModel? LoadGraph(string graphFilePath, EmbContent workspaceContent)
        {
            if (!File.Exists(graphFilePath))
            {
                _logger.LogWarning("Graph file not found: {FilePath}", graphFilePath);
                return null;
            }

            try
            {
                using var reader = new StreamReader(graphFilePath);
                var dto = _serializer.Deserialize(reader) as GraphDto;

                if (dto?.Metadata == null)
                {
                    _logger.LogWarning("Invalid graph DTO in file: {FilePath}", graphFilePath);
                    return null;
                }

                _logger.LogDebug("Loading graph: {GraphName} from {FilePath}", dto.Metadata.Name, graphFilePath);

                // Recreate the graph by re-analyzing the workspace content
                var recreatedGraph = RecreateGraphFromDto(dto, workspaceContent);

                if (recreatedGraph != null)
                {
                    _logger.LogInformation("Graph loaded successfully: {GraphName} with {ElementCount} elements",
                        recreatedGraph.Metadata.Name, recreatedGraph.CanvasElements.Count);
                }

                return recreatedGraph;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load graph from: {FilePath}", graphFilePath);
                return null;
            }
        }

        private GraphModel? RecreateGraphFromDto(GraphDto dto, EmbContent workspaceContent)
        {
            try
            {
                // Recreate the graph using the graph factory
                var newGraph = _graphFactory.CreateUmlGraphModel(workspaceContent);

                // Restore metadata from saved graph
                newGraph.Metadata.Name = dto.Metadata.Name;
                newGraph.Metadata.Type = dto.Metadata.Type;
                newGraph.Metadata.Created = dto.Metadata.Created;
                newGraph.Metadata.Description = dto.Metadata.Description;

                // Restore element positions from saved graph
                RestoreElementPositions(newGraph, dto);

                return newGraph;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to recreate graph from DTO: {GraphName}", dto.Metadata?.Name ?? "Unknown");
                return null;
            }
        }

        private void RestoreElementPositions(GraphModel graph, GraphDto dto)
        {
            if (dto.Elements == null || dto.Elements.Count == 0)
            {
                _logger.LogDebug("No elements to restore positions for");
                return;
            }

            // Create a lookup of saved UML class positions by entity name
            var savedPositions = dto.Elements
                .OfType<UmlClassElementDto>()
                .ToDictionary(e => e.EntityName, e => (e.X, e.Y, e.Z));

            int restoredCount = 0;

            // Restore positions for matching elements
            foreach (var element in graph.CanvasElements.OfType<UmlClassElement>())
            {
                var entityName = element.Title;
                if (savedPositions.TryGetValue(entityName, out var position))
                {
                    element.X = position.X;
                    element.Y = position.Y;
                    element.Z = position.Z;
                    restoredCount++;
                }
            }

            _logger.LogDebug("Restored positions for {Count}/{Total} elements",
                restoredCount, savedPositions.Count);
        }

        public string GetGraphsFolder(string workspacePath)
        {
            return WorkspaceModel.GetEmbarchFolder(workspacePath);
        }

        public string GenerateGraphFilePath(string workspacePath, string graphName)
        {
            var graphsFolder = GetGraphsFolder(workspacePath);
            var safeGraphName = SanitizeFileName(graphName);
            var baseFileName = string.IsNullOrEmpty(safeGraphName) ? "graph" : safeGraphName;

            var filePath = Path.Combine(graphsFolder, baseFileName + GraphFileExtension);

            int counter = 1;
            while (File.Exists(filePath))
            {
                filePath = Path.Combine(graphsFolder, $"{baseFileName}_{counter}{GraphFileExtension}");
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
