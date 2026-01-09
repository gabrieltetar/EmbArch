using CommunityToolkit.Mvvm.ComponentModel;
using Embarch.Core.Constants;
using Embarch.Core.Models;
using Embarch.Core.Services;
using Embarch.Features.Graph.Models;
using Embarch.Core.Analysis;
using System.IO;
using System.Xml.Linq;
using System.Xml.Serialization;
using static Embarch.Core.Constants.DialogConstants;
using System.Windows; // for Application.Current.Dispatcher

namespace Embarch.Features.Workspace.Models
{
    [XmlRoot("WorkspaceModel")]
    public partial class WorkspaceModel : ObservableObject
    {
        // Workspace file naming constants - now reference shared constants
        public const string WorkspaceFileExtension = WorkspaceConstants.WorkspaceFileExtension;
        public const string DefaultWorkspaceFileName = WorkspaceConstants.DefaultWorkspaceFileName;

        // Internal constants for XML serialization
        private const string WorkspaceIdentifier = WorkspaceConstants.WorkspaceIdentifier;
        private const string ActualVersion = WorkspaceConstants.WorkspaceVersion;

        // Cache the serializer to avoid repeated reflection costs
        private static readonly XmlSerializer _serializer = new XmlSerializer(typeof(WorkspaceModel));

        // Modern async event pattern using Func<Task<bool>>
        // Replaces outdated callback-based Action<Action<bool>> pattern
        public event Func<Task<bool>>? RequestProcessChangedContent;

        public event Action<WorkspaceModel>? WorkspaceChanged;

        public string Identifier { get; set; } = WorkspaceIdentifier;
        public string Version { get; set; } = ActualVersion;

        [ObservableProperty]
        private string? _workspacePath = null;

        /// <summary>
        /// API content representation of the workspace's files.
        /// Not directly serialized; use SerializableContent to persist.
        /// </summary>
        [property: XmlIgnore]
        [ObservableProperty]
        private EmbContent? _content = null;

        /// <summary>
        /// Serializable DTO representation of <see cref="Content"/>.
        /// XmlSerializer will persist this property.
        /// </summary>
        [XmlElement("Content")]
        public EmbContentDto? SerializableContent { get; set; }

        /// <summary>
        /// Graph models are not serialized here because GraphModel does not expose
        /// a public parameterless constructor for XmlSerializer to instantiate.
        /// Serialize graphs separately if needed.
        /// </summary>
        [XmlIgnore]
        public List<GraphModel> Graphs { get; set; } = new();

        /// <summary>
        /// Paths to saved graph files relative to the workspace directory.
        /// Serialized to remember which graphs belong to this workspace.
        /// </summary>
        [XmlArray("GraphFiles")]
        [XmlArrayItem("GraphFile")]
        public List<string> GraphFilePaths { get; set; } = new();

        /// <summary>
        /// Paths to saved analysis files relative to the workspace directory.
        /// Serialized to remember which analyses belong to this workspace.
        /// </summary>
        [XmlArray("AnalysisFiles")]
        [XmlArrayItem("AnalysisFile")]
        public List<string> AnalysisFilePaths { get; set; } = new();

        /// <summary>
        /// Runtime-loaded analysis instances. Not serialized; stored separately on disk.
        /// </summary>
        [property: XmlIgnore]
        public List<EmbAnalysis> Analyses { get; set; } = new();

        [ObservableProperty]
        private DateTime _lastSaved;

        // LastModified is runtime-only; ignore for XML serialization.
        [property: XmlIgnore]
        [ObservableProperty]
        private DateTime _lastModified;

        // IsDirty is runtime state; do not serialize.
        [property: XmlIgnore]
        [ObservableProperty]
        private bool _isDirty;

        // Allow serialization of change history if desired (public setter required).
        public List<string> ChangeHistory { get; set; } = new();

        protected void OnWorkspaceChanged() => WorkspaceChanged?.Invoke(this);

        public WorkspaceModel()
        {
        }

        // Constructor to create a new workspace with a specified path
        public WorkspaceModel(string workspaceFilePath)
        {
            WorkspacePath = workspaceFilePath;
            var workspaceFolderPath = Path.GetDirectoryName(workspaceFilePath);
            if (workspaceFolderPath != null)
                Content = new EmbContent(workspaceFolderPath) { MainFolder = new EmbFolder(workspaceFolderPath, loadChildren: true) };
        }

        private static (string fileVersion, string actualVersion) GetWorkspaceVersions(string filepath)
        {
            string fileVersion;
            try
            {
                var doc = XDocument.Load(filepath);
                var versionElement = doc.Root?.Element(nameof(Version));
                fileVersion = versionElement?.Value ?? "";
            }
            catch (Exception ex)
            {
                // Log exceptions for diagnostics - helps troubleshoot corrupted or invalid XML files
                System.Diagnostics.Debug.WriteLine($"Failed to read workspace version from {filepath}: {ex.Message}");
                fileVersion = UnknownValue;
            }
            return (fileVersion, ActualVersion);
        }

        /// <summary>
        /// Returns a null WorkspaceModel if loading fails.
        /// </summary>
        public static WorkspaceModel? Load(string filepath)
        {
            WorkspaceModel workspace;

            if (!IsWorkspaceFile(filepath))
                throw new InvalidDataException("Invalid workspace file");

            var (fileVersion, actualVersion) = GetWorkspaceVersions(filepath);
            if (fileVersion != actualVersion)
                throw new InvalidDataException($"Workspace version mismatch: file version {fileVersion}, expected {actualVersion}");

            using var reader = new StreamReader(filepath);
            var workspaceObj = _serializer.Deserialize(reader);
            workspace = workspaceObj as WorkspaceModel ?? new WorkspaceModel();

            // Store the file path immediately after loading
            workspace.WorkspacePath = filepath;

            // If the file contained a serialized Content DTO, convert it to runtime embContent
            if (workspace.SerializableContent != null)
            {
                try
                {
                    workspace.Content = workspace.SerializableContent.ToDomain();
                }
                catch (Exception ex)
                {
                    throw new InvalidDataException($"Failed to deserialize workspace content: {ex.Message}", ex);
                }
                finally
                {
                    // Clear the DTO after conversion to avoid keeping duplicate data.
                    workspace.SerializableContent = null;
                }
            }

            // Rebuild runtime-only content (Content, Graphs, etc.) from WorkspacePath if needed.
            workspace.UpdateContent();
            return workspace;
        }

        private void UpdateContent()
        {
            // Ensure UI-bound operations happen on the WPF UI thread
            if (Application.Current != null && !Application.Current.Dispatcher.CheckAccess())
            {
                Application.Current.Dispatcher.Invoke(UpdateContent);
                return;
            }

            if (WorkspacePath == null) return;

            var workspaceFolderPath = Path.GetDirectoryName(WorkspacePath);
            if (workspaceFolderPath == null) return;

            // If Content was just deserialized and has data, preserve it
            // Only create new content if Content is null
            if (Content == null)
            {
                Content = new EmbContent(workspaceFolderPath, loadChildren: false);
            }

            // Verify main folder path matches workspace location
            if (Content.MainFolder == null || Content.MainFolder.Name != workspaceFolderPath)
            {
                // Main folder is missing or points to wrong location - recreate it
                Content.MainFolder = new EmbFolder(workspaceFolderPath, loadChildren: false);
            }

            // Always load root level to show initial content
            Content.MainFolder.LoadChildren();

            // Also load children for external folders if they exist
            // LoadChildren is idempotent - safe to call multiple times
            foreach (var externalFolder in Content.ExternalFolders)
            {
                externalFolder.LoadChildren();
            }
        }

        public static bool IsWorkspaceFile(string filepath)
        {
            try
            {
                var doc = XDocument.Load(filepath);
                var identifierElement = doc.Root?.Element(nameof(Identifier));
                return identifierElement != null && identifierElement.Value == WorkspaceIdentifier;
            }
            catch (Exception ex)
            {
                // Log exceptions for diagnostics - helps identify invalid file formats
                System.Diagnostics.Debug.WriteLine($"Failed to validate workspace file {filepath}: {ex.Message}");
                return false;
            }
        }

        public void Save()
        {
            if (string.IsNullOrEmpty(WorkspacePath))
                throw new InvalidOperationException("WorkspacePath cannot be null or empty when saving.");

            string? tempFilePath = null;
            try
            {
                // Populate DTO before serializing
                SerializableContent = Content?.ToDto();

                // Write to temporary file first for atomic save
                tempFilePath = WorkspacePath + WorkspaceConstants.TempFileExtension;
                using (var writer = new StreamWriter(tempFilePath))
                {
                    _serializer.Serialize(writer, this);
                }

                // Atomically replace original file with temp file
                // This is safer than File.Delete + File.Move as it's atomic and handles races
                File.Move(tempFilePath, WorkspacePath, overwrite: true);

                // Only update state after successful save
                IsDirty = false;
                LastSaved = DateTime.Now;
            }
            catch
            {
                // Clean up temp file if it exists
                if (tempFilePath != null && File.Exists(tempFilePath))
                {
                    try
                    {
                        File.Delete(tempFilePath);
                    }
                    catch (Exception cleanupEx)
                    {
                        // Log cleanup failures but don't throw - the original exception is more important
                        System.Diagnostics.Debug.WriteLine($"Failed to delete temp file {tempFilePath}: {cleanupEx.Message}");
                    }
                }
                throw; // Re-throw to let caller handle the error
            }
            finally
            {
                // Always clear DTO to avoid keeping duplicate data in memory
                SerializableContent = null;
            }
        }

        public static bool TryLoad(string filepath, out WorkspaceModel? workspace)
        {
            try
            {
                workspace = Load(filepath);
                if (workspace == null) return false;
                return true;
            }
            catch (Exception ex)
            {
                // Log exceptions for diagnostics - helps troubleshoot loading failures
                System.Diagnostics.Debug.WriteLine($"Failed to load workspace from {filepath}: {ex.Message}");
                workspace = null;
                return false;
            }
        }

        public void MarkDirty() => IsDirty = true;

        public void RefreshContent()
        {
            if (WorkspacePath == null) return;

            void refreshAction()
            {
                var workspaceFolderPath = Path.GetDirectoryName(WorkspacePath);
                if (workspaceFolderPath != null)
                {
                    Content = new EmbContent(workspaceFolderPath, loadChildren: false);
                    // Load root level children immediately for refresh
                    Content.MainFolder.LoadChildren();
                }
            }

            if (Application.Current != null && !Application.Current.Dispatcher.CheckAccess())
            {
                Application.Current.Dispatcher.BeginInvoke((Action)refreshAction);
            }
            else
            {
                refreshAction();
            }
        }

        public bool Validate()
        {
            // Implement validation logic
            return Content != null && Graphs != null;
        }

        public void AddGraph(GraphModel graph)
        {
            Graphs.Add(graph);
            MarkDirty();
            OnWorkspaceChanged();
        }

        public void RemoveGraph(GraphModel graph)
        {
            Graphs.Remove(graph);
            MarkDirty();
            OnWorkspaceChanged();
        }

        /// <summary>
        /// Returns the path to the ".embarch" folder that should be used to store graphs/analyses for
        /// the provided workspace path. The workspacePath may be either the path to the workspace file
        /// or the workspace folder. If the path points to a file the parent directory is used.
        /// </summary>
        /// <param name="workspacePath">Path to workspace file or workspace directory.</param>
        /// <returns>Absolute path to the .embarch folder.</returns>
        public static string GetEmbarchFolder(string workspacePath)
        {
            if (string.IsNullOrEmpty(workspacePath))
                throw new ArgumentException("Invalid workspace path", nameof(workspacePath));

            string workspaceDir = workspacePath;
            try
            {
                if (File.Exists(workspacePath))
                {
                    var dir = Path.GetDirectoryName(workspacePath);
                    if (string.IsNullOrEmpty(dir))
                        throw new ArgumentException("Invalid workspace path", nameof(workspacePath));

                    workspaceDir = dir;
                }
                else if (!Directory.Exists(workspacePath))
                {
                    var dir = Path.GetDirectoryName(workspacePath);
                    if (!string.IsNullOrEmpty(dir))
                        workspaceDir = dir;
                }
            }
            catch
            {
                var dir = Path.GetDirectoryName(workspacePath);
                if (!string.IsNullOrEmpty(dir))
                    workspaceDir = dir;
            }

            return Path.Combine(workspaceDir, ".embarch");
        }
    }
}
