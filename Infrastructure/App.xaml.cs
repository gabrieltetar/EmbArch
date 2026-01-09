using CommunityToolkit.Mvvm.Messaging;
using Embarch.Core.Analysis;
using Embarch.Features.Entity.ViewModels;
using Embarch.Features.Graph.Canvas;
using Embarch.Features.Graph.Services;
using Embarch.Features.Graph.ViewModels;
using Embarch.Features.MainWindow;
using Embarch.Features.Workspace.Services;
using Embarch.Features.Workspace.ViewModels;
using Embarch.Infrastructure.Logging;
using Embarch.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;

namespace Embarch.Infrastructure
{
    public partial class App : Application
    {
        public static IHost AppHost { get; private set; } = null!;

        // Convenience accessor for debugging / quick inspection
        public static AppState CurrentAppState => AppHost.Services.GetRequiredService<AppState>();

        [STAThread]
        public static void Main()
        {
            // Ensure process DPI awareness early (before any windows are created)
            TryEnablePerMonitorDpiAwareness();

            // Use synchronous Main but delegate to async initialization
            MainAsync().GetAwaiter().GetResult();
        }

        private static void TryEnablePerMonitorDpiAwareness()
        {
            try
            {
                // Try SetProcessDpiAwarenessContext (Per-Monitor V2)
                var pmv2 = new IntPtr(-4); // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2
                if (SetProcessDpiAwarenessContext(pmv2))
                {
                    return;
                }

                // Fallback to SetProcessDpiAwareness (Per-Monitor)
                // PROCESS_DPI_AWARENESS: 2 == Process_Per_Monitor_DPI_Aware
                _ = SetProcessDpiAwareness(2);
            }
            catch
            {
                // Ignore failures - best-effort only
            }
        }

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        [DllImport("shcore.dll")]
        private static extern int SetProcessDpiAwareness(int value);

        private static async Task MainAsync()
        {
            // determine log file location (in AppData/Local/Embarch)
            var logDir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Embarch", "Logs");
            var logFile = System.IO.Path.Combine(logDir, "embarch.log");

            // Build the generic host and register services. Do NOT register WorkspaceModel as a singleton.
            AppHost = Host.CreateDefaultBuilder()
                .ConfigureLogging((context, logging) =>
                {
                    logging.ClearProviders();
                    logging.AddProvider(new FileLoggerProvider(logFile));
#if DEBUG
                    logging.SetMinimumLevel(LogLevel.Debug);
#else
                    logging.SetMinimumLevel(LogLevel.Information);
#endif
                })
                .ConfigureServices((context, services) =>
                {
                    services.AddSingleton<AppState>();

                    // Register CommunityToolkit.Mvvm.Messaging services
                    services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);

                    // Register analysis and graph factory
                    services.AddSingleton<IEmbAnalysis, EmbAnalysisAlpha>();
                    services.AddSingleton<IGraphFactory, GraphFactory>();
                    // Register dedicated analysis factory
                    services.AddSingleton<IAnalysisFactory, AnalysisFactory>();
                    services.AddSingleton<IGraphPersistenceService>(sp =>
                        new GraphPersistenceService(
                            sp.GetRequiredService<IGraphFactory>(),
                            sp.GetRequiredService<ILogger<GraphPersistenceService>>()
                        ));

                    // Register standalone analysis persistence as its own singleton
                    services.AddSingleton<IAnalysisPersistenceService, AnalysisPersistenceService>();

                    // Register canvas selection manager
                    services.AddSingleton<SelectionManager>();

                    // Register AnalysisViewModel as a singleton service
                    services.AddSingleton<Embarch.Features.Analysis.ViewModels.AnalysisViewModel>();

                    // Register AnalysisPackageService
                    services.AddSingleton<IAnalysisPackageService, AnalysisPackageService>();

                    // WorkspaceModel is intentionally not registered as a singleton.
                    // ViewModels read/write AppState.CurrentWorkspace instead.

                    services.AddSingleton<IWorkspaceService>(sp =>
                        new WorkspaceService(
                            sp.GetRequiredService<AppState>(),
                            sp.GetRequiredService<ILogger<WorkspaceService>>(),
                            sp.GetRequiredService<IGraphPersistenceService>(),
                            sp.GetRequiredService<IAnalysisPersistenceService>()
                        ));

                    // Register WorkspaceInitializer as a hosted service (BackgroundService)
                    services.AddHostedService<WorkspaceInitializer>();

                    // Register ViewModels as singletons BUT with lazy initialization
                    // They won't be created until first access, which happens after Application.Current exists
                    services.AddSingleton<WorkspaceViewModel>(sp =>
                        new WorkspaceViewModel(
                            sp.GetRequiredService<IWorkspaceService>(),
                            sp.GetRequiredService<AppState>(),
                            sp.GetRequiredService<IDialogService>(),
                            sp.GetRequiredService<ILogger<WorkspaceViewModel>>(),
                            sp.GetRequiredService<IMessenger>()
                        ));

                    services.AddSingleton<GraphViewModel>(sp =>
                        new GraphViewModel(
                            sp.GetRequiredService<IDialogService>(),
                            sp.GetRequiredService<IGraphFactory>(),
                            sp.GetRequiredService<AppState>(),
                            sp.GetRequiredService<ILogger<GraphViewModel>>(),
                            sp.GetRequiredService<IMessenger>(),
                            sp.GetRequiredService<IGraphPersistenceService>(),
                            sp.GetRequiredService<Embarch.Features.Analysis.ViewModels.AnalysisViewModel>(),
                            sp.GetRequiredService<SelectionManager>()
                        ));

                    services.AddSingleton<EntityViewModel>(sp =>
                        new EntityViewModel(
                            sp.GetRequiredService<AppState>(),
                            sp.GetRequiredService<IMessenger>()
                        ));

                    services.AddSingleton<MainWindowViewModel>(sp =>
                        new MainWindowViewModel(
                            sp.GetRequiredService<WorkspaceViewModel>(),
                            sp.GetRequiredService<GraphViewModel>(),
                            sp.GetRequiredService<EntityViewModel>(),
                            sp.GetRequiredService<Embarch.Features.Analysis.ViewModels.AnalysisViewModel>()
                        ));

                    // Register AnalysisConfigurationViewModel as transient (created per dialog instance)
                    services.AddTransient<Embarch.Features.Analysis.ViewModels.AnalysisConfigurationViewModel>();

                    services.AddSingleton<MainWindowView>();
                    services.AddSingleton<IDialogService, DialogService>();
                })
                .Build();

            Exception? startupException = null;

            try
            {
                // Start the host asynchronously (WorkspaceInitializer will run automatically)
                await AppHost.StartAsync();

                // Create the WPF application instance
                var app = new App();
                app.InitializeComponent();

                // Get the main window (this will trigger ViewModel creation on the STA thread)
                var mainWindow = AppHost.Services.GetRequiredService<MainWindowView>();

                // Show the window - workspace loading happens in background via WorkspaceInitializer
                mainWindow.Show();

                app.Run(mainWindow);
            }
            catch (Exception ex)
            {
                // Capture the original exception to preserve it
                startupException = ex;

                // Log the exception before attempting cleanup
                try
                {
                    var logger = AppHost.Services.GetService<ILogger<App>>();
                    logger?.LogCritical(ex, "Application startup or execution failed");
                }
                catch
                {
                    // If logging fails, continue with cleanup
                }
            }
            finally
            {
                // Ensure host is properly disposed
                try
                {
                    await AppHost.StopAsync();
                    AppHost.Dispose();
                }
                catch (Exception cleanupEx)
                {
                    // Log cleanup exception separately if possible
                    try
                    {
                        var logger = AppHost.Services.GetService<ILogger<App>>();
                        logger?.LogError(cleanupEx, "Error during application cleanup");
                    }
                    catch
                    {
                        // Swallow any exceptions during cleanup logging
                    }
                }
            }

            // Re-throw the original startup exception after cleanup is complete
            if (startupException != null)
            {
                throw startupException;
            }
        }

        protected override async void OnExit(ExitEventArgs e)
        {
            // Ensure host is stopped and disposed
            try
            {
                await AppHost.StopAsync();
                AppHost.Dispose();
            }
            catch (Exception ex)
            {
                // Log shutdown exceptions but don't crash the exit path
                try
                {
                    var logger = AppHost.Services.GetService<ILogger<App>>();
                    logger?.LogError(ex, "Error during application shutdown");
                }
                catch
                {
                    // Swallow any exceptions during shutdown logging
                }
            }

            base.OnExit(e);
        }
    }
}
