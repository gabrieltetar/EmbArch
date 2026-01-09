namespace Embarch.Core.Analysis
{
    /// <summary>
    /// Lightweight analysis implementation that builds EmbEntity objects from parsed functions.
    /// Delegates to EmbEntity.BuildEntitiesFromFunctions for the work.
    /// Updated to return EmbAnalysis.
    /// </summary>
    public class EmbAnalysisAlpha : IEmbAnalysis
    {
        public EmbAnalysis Analyze(List<EmbFunction> application, List<EmbFunction> middlewares, List<EmbFunction> drivers)
        {
            EmbAnalysis result = new EmbAnalysis();
            result.Level = AnalysisLevel.Alpha;
            application ??= new List<EmbFunction>();
            middlewares ??= new List<EmbFunction>();
            drivers ??= new List<EmbFunction>();

            var entities = new List<EmbEntity>();
            entities.AddRange(EmbEntity.BuildEntitiesFromFunctions(application, EmbFamily.Application));
            entities.AddRange(EmbEntity.BuildEntitiesFromFunctions(middlewares, EmbFamily.Middlewares));
            entities.AddRange(EmbEntity.BuildEntitiesFromFunctions(drivers, EmbFamily.Drivers));
            EmbEntity.PopulateEntitiesRelatedEntities(entities);
            result.Entities = entities;
            result.ApplicationFunctions = application;
            result.MiddlewaresFunctions = middlewares;
            result.DriversFunctions = drivers;
            return result;
        }
    }
}