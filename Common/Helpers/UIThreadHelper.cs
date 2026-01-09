using System.Windows;

namespace Embarch.Common.Helpers
{
    /// <summary>
    /// Provides reusable utilities for UI thread operations and error handling.
    /// Eliminates duplicated patterns across services and ViewModels.
    /// </summary>
    public static class UIThreadHelper
    {
        /// <summary>
        /// Ensures the dispatcher is available and invokes the specified function on the UI thread.
        /// </summary>
        /// <typeparam name="TResult">The return type of the function.</typeparam>
        /// <param name="action">The function to invoke on the UI thread.</param>
        /// <returns>The result of the function.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the application dispatcher is not available.</exception>
        public static async Task<TResult> InvokeOnUIThreadAsync<TResult>(Func<TResult> action)
        {
            if (Application.Current?.Dispatcher == null)
                throw new InvalidOperationException("Application dispatcher is not available. Ensure this is called from a WPF application context.");

            return await Application.Current.Dispatcher.InvokeAsync(action);
        }

        /// <summary>
        /// Ensures the dispatcher is available and invokes the specified action on the UI thread.
        /// </summary>
        /// <param name="action">The action to invoke on the UI thread.</param>
        /// <exception cref="InvalidOperationException">Thrown when the application dispatcher is not available.</exception>
        public static async Task InvokeOnUIThreadAsync(Action action)
        {
            if (Application.Current?.Dispatcher == null)
                throw new InvalidOperationException("Application dispatcher is not available. Ensure this is called from a WPF application context.");

            await Application.Current.Dispatcher.InvokeAsync(action);
        }

        /// <summary>
        /// Invokes an action on the UI thread if the dispatcher is available, otherwise invokes directly.
        /// This is useful for scenarios that may run in non-UI contexts (e.g., unit tests).
        /// </summary>
        /// <param name="action">The action to invoke.</param>
        public static void InvokeOnUIThreadIfAvailable(Action action)
        {
            if (Application.Current?.Dispatcher != null)
            {
                Application.Current.Dispatcher.Invoke(action);
            }
            else
            {
                action();
            }
        }
    }
}
