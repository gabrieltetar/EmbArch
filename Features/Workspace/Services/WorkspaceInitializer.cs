using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Embarch.Features.Workspace.Services
{
    public sealed class WorkspaceInitializer : BackgroundService
    {
        private readonly IWorkspaceService _workspaceService;
        private readonly ILogger<WorkspaceInitializer> _logger;

        public WorkspaceInitializer(IWorkspaceService workspaceService, ILogger<WorkspaceInitializer> logger)
        {
            _workspaceService = workspaceService ?? throw new ArgumentNullException(nameof(workspaceService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                _logger.LogInformation("WorkspaceInitializer starting - attempting to load last workspace");

                var success = await _workspaceService.TryLoadLastAsync(stoppingToken);

                if (success)
                {
                    _logger.LogInformation("Last workspace loaded successfully");
                }
                else
                {
                    _logger.LogInformation("No previous workspace loaded");
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Workspace initialization was cancelled");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during workspace initialization");
            }
        }
    }
}