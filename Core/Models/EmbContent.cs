using System.IO;

namespace Embarch.Core.Models
{
    public class EmbContent
    {
        public EmbContent()
        {
            ExternalFolders = [];
            MainFolder = new EmbFolder();
        }

        public EmbContent(string folder_name, bool loadChildren = false)
        {
            ExternalFolders = [];

            string? folder = Directory.Exists(folder_name) ? folder_name : Path.GetDirectoryName(folder_name);
            if (folder is string str)
            {
                MainFolder = new EmbFolder(str, loadChildren);
            }
            else
            {
                MainFolder = new EmbFolder();
            }
        }

        public EmbFolder MainFolder { get; set; }
        public List<EmbFolder> ExternalFolders { get; set; }

        /// <summary>
        /// Returns all folders recursively from the content tree.
        /// This includes MainFolder, ExternalFolders, and all their subfolders.
        /// Subfolders inherit the Family type from their parent folder.
        /// </summary>
        public IEnumerable<EmbFolder> AllFolders
        {
            get
            {
                foreach (var folder in GetAllFoldersRecursive(MainFolder))
                    yield return folder;

                foreach (var externalFolder in ExternalFolders)
                {
                    foreach (var folder in GetAllFoldersRecursive(externalFolder))
                        yield return folder;
                }
            }
        }

        /// <summary>
        /// Recursively gets all folders from a root folder, ensuring children inherit parent's Family.
        /// </summary>
        private IEnumerable<EmbFolder> GetAllFoldersRecursive(EmbFolder rootFolder)
        {
            if (rootFolder == null)
                yield break;

            // Ensure the folder's children are loaded
            if (!rootFolder.Folders.Any())
                rootFolder.LoadChildren();

            // Return the root folder itself
            yield return rootFolder;

            // Recursively get all subfolders and propagate the Family type
            foreach (var subfolder in rootFolder.Folders)
            {
                // Skip placeholder folders
                if (subfolder is PlaceholderFolder)
                    continue;

                // Inherit family from parent if subfolder is "Other"
                if (subfolder.Family == Analysis.EmbFamily.Other && rootFolder.Family != Analysis.EmbFamily.Other)
                {
                    subfolder.Family = rootFolder.Family;
                }

                foreach (var folder in GetAllFoldersRecursive(subfolder))
                    yield return folder;
            }
        }

        public bool IsEquivalentTo(EmbContent other)
        {
            if (other == null)
                return false;

            // Check MainFolder equivalence
            if (!MainFolder.IsEquivalentTo(other.MainFolder))
                return false;

            // Check ExternalFolders count and equivalence
            if (ExternalFolders.Count != other.ExternalFolders.Count)
                return false;

            // Compare external folders (order-independent)
            var thisExternalNames = ExternalFolders.Select(f => f.Name).OrderBy(n => n);
            var otherExternalNames = other.ExternalFolders.Select(f => f.Name).OrderBy(n => n);

            return thisExternalNames.SequenceEqual(otherExternalNames);
        }
    }
}