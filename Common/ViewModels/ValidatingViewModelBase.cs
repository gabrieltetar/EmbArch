using CommunityToolkit.Mvvm.ComponentModel;

namespace Embarch.Common.ViewModels
{
    /// <summary>
    /// Base class for ViewModels that require validation support.
    /// Provides both validation from ObservableValidator and dispose pattern from ViewModelBase.
    /// </summary>
    public abstract class ValidatingViewModelBase : ObservableValidator, IDisposable
    {
        private bool _disposed;

        /// <summary>
        /// Disposes the ViewModel and suppresses finalization.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Disposes managed resources. Override this in derived classes to clean up resources.
        /// </summary>
        /// <param name="disposing">True if disposing managed resources.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed)
                return;

            if (disposing)
            {
                DisposeManagedResources();
            }

            _disposed = true;
        }

        /// <summary>
        /// Override this method in derived classes to dispose managed resources.
        /// Called only once when disposing.
        /// </summary>
        protected virtual void DisposeManagedResources()
        {
            // Override in derived classes
        }

        /// <summary>
        /// Gets whether this ViewModel has been disposed.
        /// </summary>
        protected bool IsDisposed => _disposed;
    }
}
