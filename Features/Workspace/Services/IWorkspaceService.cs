using Embarch.Features.Workspace.Models;

namespace Embarch.Features.Workspace.Services
{
    public interface IWorkspaceService
    {
        WorkspaceModel? Current { get; }
        Task<bool> TryLoadAsync(string path, CancellationToken cancellationToken = default);
        Task<bool> TryLoadLastAsync(CancellationToken cancellationToken = default);
        void SaveLastPath(string path);
        Task<bool> CreateNewAsync(string path, CancellationToken cancellationToken = default);
    }
}