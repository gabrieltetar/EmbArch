using Embarch.Core.Analysis;
using Embarch.Features.Graph.Canvas.Elements;
using Embarch.Features.Graph.Models;
using System.Windows.Media;
using System.Xml.Serialization;
using System.Linq;
using System.IO;

namespace Embarch.Core.Services
{
    [XmlRoot("Graph")]
    public class GraphDto
    {
        public GraphMetadataDto? Metadata { get; set; }

        [XmlArray("Elements")]
        [XmlArrayItem("UmlClass", typeof(UmlClassElementDto))]
        [XmlArrayItem("ConnectionBeam", typeof(ConnectionBeamDto))]
        [XmlArrayItem("Connector", typeof(ConnectorElementDto))]
        [XmlArrayItem("FunctionConnector", typeof(FunctionConnectorDto))]
        public List<CanvasElementDto> Elements { get; set; } = new();
    }

    public class GraphMetadataDto
    {
        public string Name { get; set; } = "";
        public string Type { get; set; } = "";
        public DateTime Created { get; set; }
        public string Description { get; set; } = "";
    }

    [XmlInclude(typeof(UmlClassElementDto))]
    [XmlInclude(typeof(ConnectionBeamDto))]
    [XmlInclude(typeof(ConnectorElementDto))]
    [XmlInclude(typeof(FunctionConnectorDto))]
    public abstract class CanvasElementDto
    {
        public double X { get; set; }
        public double Y { get; set; }
        public int Z { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public string Border { get; set; } = "None";
        public string Title { get; set; } = "";
        public string Text { get; set; } = "";
        public double TitleFontSize { get; set; } = 14.0;
        public double TextFontSize { get; set; } = 12.0;
    }

    public class UmlClassElementDto : CanvasElementDto
    {
        public string EntityName { get; set; } = "";
        public string Family { get; set; } = "";

        [XmlArray("Functions")]
        [XmlArrayItem("Function")]
        public List<FunctionElementDto> Functions { get; set; } = new();
    }

    public class FunctionElementDto
    {
        public string DisplayName { get; set; } = "";
        public string FunctionName { get; set; } = "";
        public double FontSize { get; set; } = 12.0;
        public double OffsetYFromClassTop { get; set; }
    }

    public class ConnectionBeamDto : CanvasElementDto
    {
        public double X1 { get; set; }
        public double Y1 { get; set; }
        public double X2 { get; set; }
        public double Y2 { get; set; }
        public double BeamWidth { get; set; }
        public string BeamColor { get; set; } = "#6496FF";
        public double BeamOpacity { get; set; }
    }

    public class ConnectorElementDto : CanvasElementDto
    {
        public double X1 { get; set; }
        public double Y1 { get; set; }
        public double X2 { get; set; }
        public double Y2 { get; set; }
        public double StrokeThickness { get; set; }
    }

    public class FunctionConnectorDto : CanvasElementDto
    {
        public double SourceX { get; set; }
        public double SourceY { get; set; }
        public double TargetX { get; set; }
        public double TargetY { get; set; }
        public double SourceRightEdge { get; set; }
        public double TargetLeftEdge { get; set; }
        public double StrokeThickness { get; set; }
    }

    public static class GraphSerializationExtensions
    {
        public static GraphDto ToDto(this GraphModel model)
        {
            return new GraphDto
            {
                Metadata = model.Metadata.ToDto(),
                Elements = model.CanvasElements.Select(e => e.ToDto()).Where(e => e != null).Cast<CanvasElementDto>().ToList()
            };
        }

        public static GraphMetadataDto ToDto(this ItemMetadata metadata)
        {
            return new GraphMetadataDto
            {
                Name = metadata.Name,
                Type = metadata.Type,
                Created = metadata.Created,
                Description = metadata.Description
            };
        }

        public static CanvasElementDto? ToDto(this CanvasElementModel element)
        {
            CanvasElementDto? baseDto = element switch
            {
                UmlClassElement uml => uml.ToDto(),
                ConnectionBeam beam => beam.ToDto(),
                ConnectorElement connector => connector.ToDto(),
                FunctionConnector funcConnector => funcConnector.ToDto(),
                _ => null
            };

            if (baseDto != null)
            {
                baseDto.X = element.X;
                baseDto.Y = element.Y;
                baseDto.Z = element.Z;
                baseDto.Width = element.Width;
                baseDto.Height = element.Height;
                baseDto.Border = element.Border.ToString();
                baseDto.Title = element.Title;
                baseDto.Text = element.Text;
                baseDto.TitleFontSize = element.TitleFontSize;
                baseDto.TextFontSize = element.TextFontSize;
            }

            return baseDto;
        }

        private static UmlClassElementDto ToDto(this UmlClassElement element)
        {
            var entity = element.GetType().GetMethod("GetBackendEntity",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.Invoke(element, null) as Embarch.Core.Analysis.EmbEntity;

            return new UmlClassElementDto
            {
                EntityName = entity?.Name ?? element.Title,
                Family = element.GetFamilyType().ToString(),
                Functions = element.Functions.Select(f => new FunctionElementDto
                {
                    DisplayName = f.DisplayName,
                    FunctionName = f.GetBackendFunction()?.Name ?? f.DisplayName,
                    FontSize = f.FontSize,
                    OffsetYFromClassTop = f.OffsetYFromClassTop
                }).ToList()
            };
        }

        private static ConnectionBeamDto ToDto(this ConnectionBeam beam)
        {
            // Convert Brush to hex color string
            var colorString = "#6496FF"; // default
            if (beam.BeamColor is SolidColorBrush solidBrush)
            {
                var color = solidBrush.Color;
                colorString = $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
            }

            return new ConnectionBeamDto
            {
                X1 = beam.X1,
                Y1 = beam.Y1,
                X2 = beam.X2,
                Y2 = beam.Y2,
                BeamWidth = beam.BeamWidth,
                BeamColor = colorString,
                BeamOpacity = beam.BeamOpacity
            };
        }

        private static ConnectorElementDto ToDto(this ConnectorElement connector)
        {
            return new ConnectorElementDto
            {
                X1 = connector.X1,
                Y1 = connector.Y1,
                X2 = connector.X2,
                Y2 = connector.Y2,
                StrokeThickness = connector.StrokeThickness
            };
        }

        private static FunctionConnectorDto ToDto(this FunctionConnector connector)
        {
            return new FunctionConnectorDto
            {
                SourceX = connector.SourceX,
                SourceY = connector.SourceY,
                TargetX = connector.TargetX,
                TargetY = connector.TargetY,
                SourceRightEdge = connector.SourceRightEdge,
                TargetLeftEdge = connector.TargetLeftEdge,
                StrokeThickness = connector.StrokeThickness
            };
        }
    }

    // Analysis DTOs for lightweight persistence of analysis instances
    public class AnalysisDto
    {
        public AnalysisLevel Level { get; set; } = AnalysisLevel.Alpha;
        public GraphMetadataDto? Metadata { get; set; }

        [XmlArray("Entities")]
        [XmlArrayItem("Entity")]
        public List<EntityDto> Entities { get; set; } = new();

        [XmlArray("Functions")]
        [XmlArrayItem("Function")]
        public List<FunctionDto> Functions { get; set; } = new();
    }

    public class EntityDto
    {
        public string Name { get; set; } = "";
        public string Family { get; set; } = "";

        [XmlArray("Methods")]
        [XmlArrayItem("Method")]
        public List<string> MethodNames { get; set; } = new();
    }

    public class FunctionDto
    {
        public string Name { get; set; } = "";
        public string CoolName { get; set; } = "";
        public string SourceFile { get; set; } = "";

        // Expanded fields for better round-trip fidelity
        public string ReturnType { get; set; } = "";
        [XmlArray("Parameters")]
        [XmlArrayItem("Parameter")]
        public List<string> Parameters { get; set; } = new();
        public int LineNumber { get; set; }
        public string Content { get; set; } = "";

        [XmlArray("InlineAssemblyBlocks")]
        [XmlArrayItem("Block")]
        public List<string> InlineAssemblyBlocks { get; set; } = new();

        [XmlArray("CalledFunctions")]
        [XmlArrayItem("Function")]
        public List<string> CalledFunctions { get; set; } = new();

        [XmlArray("CallingFunctions")]
        [XmlArrayItem("Function")]
        public List<string> CallingFunctions { get; set; } = new();

        // Optional reference to owning entity (by name)
        public string? EntityName { get; set; }

        // File name used when saving function bodies in a package
        public string? FileName { get; set; }
    }

    public static class AnalysisSerializationExtensions
    {
        public static AnalysisDto ToDto(this Embarch.Core.Analysis.EmbAnalysis analysis)
        {
            if (analysis == null) return new AnalysisDto();

            var dto = new AnalysisDto
            {
                Level = analysis.Level,
                Metadata = analysis.Metadata?.ToDto()
            };

            // Serialize entity summaries
            if (analysis.Entities != null)
            {
                dto.Entities = analysis.Entities.Select(e => new EntityDto
                {
                    Name = e.Name,
                    Family = e.Family.ToString(),
                    MethodNames = e.Methods?.Select(m => m.Name).ToList() ?? new List<string>()
                }).ToList();
            }

            // Serialize top-level functions (optional)
            var allFunctions = new List<Embarch.Core.Analysis.EmbFunction>();
            if (analysis.ApplicationFunctions != null) allFunctions.AddRange(analysis.ApplicationFunctions);
            if (analysis.MiddlewaresFunctions != null) allFunctions.AddRange(analysis.MiddlewaresFunctions);
            if (analysis.DriversFunctions != null) allFunctions.AddRange(analysis.DriversFunctions);

            dto.Functions = allFunctions.Select(f => new FunctionDto
            {
                Name = f.Name,
                CoolName = f.CoolName,
                SourceFile = f.SourceFile?.FullPath ?? string.Empty,
                ReturnType = f.ReturnType,
                Parameters = f.Parameters?.ToList() ?? new List<string>(),
                LineNumber = f.LineNumber,
                Content = f.Content ?? string.Empty,
                InlineAssemblyBlocks = f.InlineAssemblyBlocks?.ToList() ?? new List<string>(),
                CalledFunctions = f.CalledFunctions?.ToList() ?? new List<string>(),
                CallingFunctions = f.CallingFunctions?.ToList() ?? new List<string>(),
                EntityName = f.Entity?.Name
            }).ToList();

            return dto;
        }

        public static Embarch.Core.Analysis.EmbAnalysis ToDomain(this AnalysisDto dto)
        {
            var analysis = new Embarch.Core.Analysis.EmbAnalysis
            {
                Level = dto?.Level ?? Embarch.Core.Analysis.AnalysisLevel.Alpha
            };

            if (dto?.Metadata != null)
            {
                analysis.Metadata = new Embarch.Features.Graph.Models.ItemMetadata
                {
                    Name = dto.Metadata.Name,
                    Type = dto.Metadata.Type,
                    Created = dto.Metadata.Created,
                    Description = dto.Metadata.Description
                };
            }

            if (dto?.Entities != null)
            {
                analysis.Entities = dto.Entities.Select(ed => new Embarch.Core.Analysis.EmbEntity(ed.Name)).ToList();
                // Note: methods are not reconstructed in detail here; this is a lightweight restore
            }

            // Functions restored as minimal shells if necessary
            if (dto?.Functions != null)
            {
                analysis.ApplicationFunctions = dto.Functions.Select(f =>
                {
                    var fn = new Embarch.Core.Analysis.EmbFunction
                    {
                        Name = f.Name,
                        ReturnType = f.ReturnType ?? string.Empty,
                        Parameters = f.Parameters?.ToArray() ?? Array.Empty<string>(),
                        LineNumber = f.LineNumber,
                        Content = f.Content ?? string.Empty,
                        InlineAssemblyBlocks = f.InlineAssemblyBlocks?.ToList() ?? new List<string>(),
                        CalledFunctions = f.CalledFunctions?.ToList() ?? new List<string>(),
                        CallingFunctions = f.CallingFunctions?.ToList() ?? new List<string>(),
                        SourceFile = string.IsNullOrWhiteSpace(f.SourceFile) ? new Embarch.Core.Models.EmbFile() : new Embarch.Core.Models.EmbFile(f.SourceFile),
                    };

                    if (!string.IsNullOrWhiteSpace(f.EntityName))
                    {
                        fn.Entity = new Embarch.Core.Analysis.EmbEntity(f.EntityName);
                    }

                    return fn;
                }).ToList();
            }

            return analysis;
        }
    }

}
