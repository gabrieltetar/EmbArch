using System.IO;

namespace Embarch.Core.Analysis
{
    /// <summary>
    /// Entity represents a C module or a C++ class.
    /// Concept of related methods and functions
    /// </summary>
    public class EmbEntity(string name)
    {
        public EmbFamily Family { get; set; } = CurrentFamilyEntityCreation;
        public string Name { get; set; } = name;
        public List<EmbFunction> Methods { get; set; } = new List<EmbFunction>();
        private List<EmbEntity> RelatedEntities { get; set; } = new List<EmbEntity>();

        public void AddRelatedEntity(EmbEntity entity)
        {
            if (!RelatedEntities.Contains(entity))
            {
                RelatedEntities.Add(entity);
            }
        }
        public List<EmbEntity> GetRelatedEntities() => RelatedEntities;
        /// <summary>
        /// Used to not have to specify family type everywhere.
        /// Change it before creating entities.
        /// </summary>
        private static EmbFamily CurrentFamilyEntityCreation = EmbFamily.Other;
        /// <summary>
        /// Build a list of <see cref="EmbEntity"/> from a list of <see cref="EmbFunction"/>.
        /// This method first constructs entities and fills their Methods (CreateEntitiesFromFunctions),
        /// then populates inter-entity relationships based on CalledFunctions (PopulateEntitiesRelatedEntities).
        /// </summary>
        public static List<EmbEntity> BuildEntitiesFromFunctions(List<EmbFunction> functions, EmbFamily type)
        {
            if (functions == null) return new List<EmbEntity>();
            CurrentFamilyEntityCreation = type;
            var entities = CreateEntitiesFromFunctions(functions);
            PopulateEntitiesRelatedEntities(entities);
            return entities;
        }

        /// <summary>
        /// Create a list of <see cref="EmbEntity"/> from a list of <see cref="EmbFunction"/>.
        /// Grouping rules:
        /// - For C++ files (.cpp, .hpp): use GetClassNameCPP to extract class name from function name
        /// - For other files: use the source file name as the entity name
        /// If an entity with the same name already exists, add the function to its Methods list.
        /// </summary>
        private static List<EmbEntity> CreateEntitiesFromFunctions(List<EmbFunction> functions)
        {
            var entitiesByKey = new Dictionary<string, EmbEntity>(StringComparer.Ordinal);

            foreach (var f in functions)
            {
                if (f == null) continue;

                string key;
                var fileName = f.SourceFile?.Name ?? "Unknown";

                // Check if this is a C++ file
                if (fileName.EndsWith(".cpp", StringComparison.OrdinalIgnoreCase) ||
                    fileName.EndsWith(".hpp", StringComparison.OrdinalIgnoreCase))
                {
                    // Try to extract C++ class name
                    var className = EmbFunction.GetClassNameCPP(f.Name);
                    if (!string.IsNullOrWhiteSpace(className))
                    {
                        key = className;
                    }
                    else
                    {
                        // No class name found, use file name without extension
                        key = Path.GetFileNameWithoutExtension(fileName);
                    }
                }
                else
                {
                    // For non-C++ files, use file name without extension
                    key = Path.GetFileNameWithoutExtension(fileName);
                }

                // Find or create the entity
                if (!entitiesByKey.TryGetValue(key, out var entity))
                {
                    entity = new EmbEntity(key);
                    entitiesByKey[key] = entity;
                }

                // Add the function to the entity's Methods list
                entity.Methods.Add(f);

                // Set the function's Entity reference
                f.Entity = entity;
            }

            return entitiesByKey.Values.ToList();
        }

        /// <summary>
        /// Populate inter-entity relationships by looking up each entity's method's called function's entity.
        /// For each method in each entity, find which entity contains each called function,
        /// and add that entity as a related entity.
        /// </summary>
        public static void PopulateEntitiesRelatedEntities(List<EmbEntity> entities)
        {
            // Build a map: function name -> entity
            var functionToEntity = new Dictionary<string, EmbEntity>(StringComparer.Ordinal);
            foreach (var e in entities)
            {
                foreach (var m in e.Methods)
                {
                    var funcName = m.Name ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(funcName))
                    {
                        // Note: If multiple entities have functions with the same name,
                        // this will only keep the last one. Consider using a List<EmbEntity> if needed.
                        functionToEntity[funcName] = e;
                    }
                }
            }

            // For each entity, scan its methods' CalledFunctions
            foreach (var entity in entities)
            {
                foreach (var method in entity.Methods)
                {
                    if (method.CalledFunctions == null) continue;

                    foreach (var calledFunctionName in method.CalledFunctions)
                    {
                        if (string.IsNullOrWhiteSpace(calledFunctionName)) continue;

                        // Look up which entity contains this called function
                        if (functionToEntity.TryGetValue(calledFunctionName, out var relatedEntity))
                        {
                            // Don't add self as related entity
                            if (relatedEntity != entity)
                            {
                                entity.AddRelatedEntity(relatedEntity);
                            }
                        }
                    }
                }
            }
        }
    }
}
