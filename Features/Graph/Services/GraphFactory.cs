using Embarch.Core.Analysis;
using Embarch.Core.Models;
using Embarch.Features.Graph.UmlGraph;
using Microsoft.Extensions.Logging;
using System;

namespace Embarch.Features.Graph.Services
{
    /// <summary>
    /// Factory service for creating graph models from an existing analysis.
    /// GraphFactory no longer performs parsing; it builds UML graph models from EmbAnalysis instances.
    /// </summary>
    public interface IGraphFactory
    {
        /// <summary>
        /// Creates a UML graph model from the provided workspace content using the provided analysis level.
        /// </summary>
        UmlGraphModel CreateUmlGraphModel(EmbContent content, AnalysisLevel level = AnalysisLevel.Alpha);

        /// <summary>
        /// Runs analysis only and returns the resulting EmbAnalysis instance.
        /// Implementation delegates to IAnalysisFactory.
        /// </summary>
        EmbAnalysis CreateUmlAnalysis(EmbContent content, AnalysisLevel level = AnalysisLevel.Alpha);

        /// <summary>
        /// Creates a UML graph model from a precomputed analysis.
        /// </summary>
        UmlGraphModel CreateUmlGraphModelFromAnalysis(EmbAnalysis analysis);
    }

    public class GraphFactory : IGraphFactory
    {
        private readonly IAnalysisFactory _analysisFactory;
        private readonly ILogger<GraphFactory> _logger;

        public GraphFactory(IAnalysisFactory analysisFactory, ILogger<GraphFactory> logger)
        {
            _analysisFactory = analysisFactory ?? throw new ArgumentNullException(nameof(analysisFactory));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public UmlGraphModel CreateUmlGraphModel(EmbContent content, AnalysisLevel level = AnalysisLevel.Alpha)
        {
            if (content == null)
            {
                _logger.LogWarning("CreateUmlGraphModel called with null content. Returning empty graph model.");
                return CreateEmptyGraphModel();
            }

            try
            {
                _logger.LogInformation("Starting UML graph model creation (level: {Level})", level);

                var analysis = CreateUmlAnalysis(content, level);

                var umlGraphModel = CreateGraphModelFromAnalysis(analysis ?? new EmbAnalysis { Level = level });

                _logger.LogInformation("UML graph model creation completed successfully");
                return umlGraphModel;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating UML graph model. Returning empty graph model.");
                return CreateEmptyGraphModel();
            }
        }

        public EmbAnalysis CreateUmlAnalysis(EmbContent content, AnalysisLevel level = AnalysisLevel.Alpha)
        {
            // Delegate analysis creation to the dedicated factory
            return _analysisFactory.CreateAnalysis(content, level);
        }

        public UmlGraphModel CreateUmlGraphModelFromAnalysis(EmbAnalysis analysis)
        {
            if (analysis == null)
            {
                _logger.LogWarning("CreateUmlGraphModelFromAnalysis called with null analysis. Returning empty graph model.");
                return CreateEmptyGraphModel();
            }

            return CreateGraphModelFromAnalysis(analysis);
        }

        /// <summary>
        /// Creates a UML graph model from analysis results with default metadata.
        /// </summary>
        private UmlGraphModel CreateGraphModelFromAnalysis(EmbAnalysis analysis)
        {
            var umlGraphModel = new UmlGraphModel(analysis);

            umlGraphModel.Metadata.Type = "UML";
            umlGraphModel.Metadata.Name = "New UML Graph";
            umlGraphModel.Metadata.Description = "UML diagram generated from workspace analysis";

            return umlGraphModel;
        }

        /// <summary>
        /// Creates an empty graph model with default metadata.
        /// </summary>
        private UmlGraphModel CreateEmptyGraphModel()
        {
            var emptyAnalysis = new EmbAnalysis
            {
                ApplicationFunctions = new System.Collections.Generic.List<EmbFunction>(),
                MiddlewaresFunctions = new System.Collections.Generic.List<EmbFunction>(),
                DriversFunctions = new System.Collections.Generic.List<EmbFunction>(),
                Entities = new System.Collections.Generic.List<EmbEntity>(),
                Level = AnalysisLevel.Alpha
            };

            var umlGraphModel = new UmlGraphModel(emptyAnalysis);
            umlGraphModel.Metadata.Type = "UML";
            umlGraphModel.Metadata.Name = "Empty UML Graph";
            umlGraphModel.Metadata.Description = "Empty graph model created due to no content or error";

            return umlGraphModel;
        }
    }
}
