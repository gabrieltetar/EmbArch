using Embarch.Core.Analysis;
using Embarch.Core.Models;
using System.Xml.Serialization;

namespace Embarch.Core.Services
{
    // DTOs used to persist EmbContent / EmbFolder / EmbFile without modifying domain types.

    [XmlRoot("EmbContent")]
    public class EmbContentDto
    {
        public EmbFolderDto? MainFolder { get; set; }

        [XmlArray("ExternalFolders")]
        [XmlArrayItem("Folder")]
        public List<EmbFolderDto> ExternalFolders { get; set; } = new();
    }

    public class EmbFolderDto
    {
        public string? Family { get; set; }
        public string? Name { get; set; }
        public string? CoolName { get; set; }
        public bool IsExternal { get; set; }

        [XmlArray("Folders")]
        [XmlArrayItem("Folder")]
        public List<EmbFolderDto> Folders { get; set; } = new();

        [XmlArray("Files")]
        [XmlArrayItem("File")]
        public List<EmbFileDto> Files { get; set; } = new();
    }

    public class EmbFileDto
    {
        public string? Name { get; set; }
        public string? Type { get; set; }
    }

    public static class SerializationExtensions
    {
        public static EmbContentDto ToDto(this EmbContent domain)
        {
            return new EmbContentDto
            {
                MainFolder = domain.MainFolder?.ToDto(),
                ExternalFolders = domain.ExternalFolders?.Select(f => f.ToDto()).ToList() ?? new List<EmbFolderDto>()
            };
        }

        public static EmbFolderDto ToDto(this EmbFolder domain)
        {
            return new EmbFolderDto
            {
                Family = domain.Family.ToString(),
                Name = domain.Name,
                CoolName = domain.CoolName,
                IsExternal = domain.IsExternal,
                Folders = domain.Folders?.Select(f => f.ToDto()).ToList() ?? new List<EmbFolderDto>(),
                Files = domain.Files?.Select(f => f.ToDto()).ToList() ?? new List<EmbFileDto>()
            };
        }

        public static EmbFileDto ToDto(this EmbFile domain)
        {
            return new EmbFileDto
            {
                Name = domain.Name,
                Type = domain.Type.ToString()
            };
        }

        public static EmbContent ToDomain(this EmbContentDto dto)
        {
            if (dto.MainFolder == null) throw new InvalidOperationException("MainFolder cannot be null in EmbContentDto.");
            var content = new EmbContent
            {
                MainFolder = dto.MainFolder.ToDomain(),
                ExternalFolders = new List<EmbFolder>(dto.ExternalFolders.Select(f => f.ToDomain()))
            };
            return content;
        }

        public static EmbFolder ToDomain(this EmbFolderDto dto)
        {
            var folder = new EmbFolder();

            // Parse enum safely
            if (!string.IsNullOrEmpty(dto.Family) &&
                Enum.TryParse(typeof(EmbFamily), dto.Family, out var parsed))
            {
                folder.Family = (EmbFamily)parsed;
            }

            folder.Name = dto.Name ?? string.Empty;
            folder.CoolName = dto.CoolName ?? string.Empty;
            folder.IsExternal = dto.IsExternal;

            // Clear and populate collections instead of replacing them
            // This maintains WPF bindings if the collections were already bound
            folder.Folders.Clear();
            foreach (var childDto in dto.Folders)
            {
                folder.Folders.Add(childDto.ToDomain());
            }

            folder.Files.Clear();
            foreach (var fileDto in dto.Files)
            {
                folder.Files.Add(fileDto.ToDomain());
            }

            return folder;
        }

        public static EmbFile ToDomain(this EmbFileDto dto)
        {
            var file = new EmbFile
            {
                Name = dto.Name ?? string.Empty
            };

            // Parse FileType enum if provided
            if (!string.IsNullOrEmpty(dto.Type) &&
                Enum.TryParse(typeof(EmbFileType), dto.Type, out var parsedType))
            {
                file.Type = (EmbFileType)parsedType;
            }

            return file;
        }
    }
}