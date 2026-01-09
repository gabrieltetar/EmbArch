using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Embarch.Features.Graph.Services;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System;
using Embarch.Common.ViewModels;

namespace Embarch.Features.Analysis.ViewModels
{
    public partial class AnalysisPackageViewModel : ViewModelBase
    {
        private readonly IAnalysisPackageService _packageService;
        private readonly ILogger<AnalysisPackageViewModel> _logger;
        private string? _currentPackagePath;

        public AnalysisPackageViewModel(IAnalysisPackageService packageService, ILogger<AnalysisPackageViewModel> logger)
        {
            _packageService = packageService ?? throw new ArgumentNullException(nameof(packageService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public ObservableCollection<FunctionIndex> Functions { get; } = new();

        [ObservableProperty]
        private FunctionIndex? _selectedFunction;

        [ObservableProperty]
        private string _selectedFunctionContent = string.Empty;

        [ObservableProperty]
        private string _selectedFunctionWarning = string.Empty;

        public async Task<bool> LoadPackageAsync(string packagePath)
        {
            if (string.IsNullOrWhiteSpace(packagePath))
                return false;

            _currentPackagePath = packagePath;

            try
            {
                Functions.Clear();
                var list = await _packageService.ListFunctionsInPackageAsync(packagePath).ConfigureAwait(false);
                foreach (var f in list)
                    Functions.Add(f);

                return true;
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Failed to load analysis package index");
                return false;
            }
        }

        partial void OnSelectedFunctionChanged(FunctionIndex? oldValue, FunctionIndex? newValue)
        {
            _ = LoadSelectedFunctionBodyAsync(newValue);
        }

        private async Task LoadSelectedFunctionBodyAsync(FunctionIndex? function)
        {
            SelectedFunctionContent = string.Empty;
            SelectedFunctionWarning = string.Empty;

            if (function == null || string.IsNullOrWhiteSpace(_currentPackagePath))
                return;

            var res = await _packageService.ReadFunctionBodyAsync(_currentPackagePath, function.FileName ?? string.Empty).ConfigureAwait(false);
            SelectedFunctionContent = res.Content ?? string.Empty;
            SelectedFunctionWarning = res.Warning ?? string.Empty;
        }
    }
}
