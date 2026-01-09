using Embarch.Features.Graph.Models;

namespace Embarch.Core.Analysis
{
    /// <summary>
    /// Analysis container produced by analysis: keeps parsed functions and the entities produced by the analyzer.
    /// Replaces the old EmbAnalysisResult to include a level and represent an analysis instance.
    /// </summary>
    public enum AnalysisLevel
    {
        Alpha = 0,
        Beta = 1,
        // future levels can be added here
    }

    public class EmbAnalysis
    {
        public AnalysisLevel Level { get; set; } = AnalysisLevel.Alpha;

        public ItemMetadata Metadata { get; set; } = new ItemMetadata();

        public List<EmbFunction> ApplicationFunctions { get; set; } = new();
        public List<EmbFunction> MiddlewaresFunctions { get; set; } = new();
        public List<EmbFunction> DriversFunctions { get; set; } = new();

        public List<EmbEntity> Entities { get; set; } = new();

        public EmbAnalysis()
        {
        }
    }
}
