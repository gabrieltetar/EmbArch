namespace Embarch.Core.Analysis
{
    /// <summary>
    /// Analysis service contract that produces domain entities from parsed functions.
    /// Updated to return EmbAnalysis instances.
    /// </summary>
    public interface IEmbAnalysis
    {
        EmbAnalysis Analyze(List<EmbFunction> application,
            List<EmbFunction> middlewares,
            List<EmbFunction> drivers);
    }
}