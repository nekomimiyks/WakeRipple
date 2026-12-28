using System;
#if STORE_BUILD
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Windows.Foundation;
#endif

namespace WakeRipple
{
    internal static class StartupRegistration
    {
#if STORE_BUILD
        private const string StartupTaskId = "WakeRippleStartup";

        internal static async Task<bool> IsPackageStartupEnabledAsync()
        {
            var task = await CompleteAsync(StartupTask.GetAsync(StartupTaskId));
            return IsEnabled(task.State);
        }

        internal static async Task<bool> SetPackageStartupEnabledAsync(bool enabled)
        {
            var task = await CompleteAsync(StartupTask.GetAsync(StartupTaskId));
            if (enabled && task.State == StartupTaskState.Disabled)
                return IsEnabled(await CompleteAsync(task.RequestEnableAsync()));
            if (!enabled && task.State == StartupTaskState.Enabled)
                task.Disable();
            return IsEnabled(task.State);
        }

        private static bool IsEnabled(StartupTaskState state)
        {
            return state == StartupTaskState.Enabled || state == StartupTaskState.EnabledByPolicy;
        }

        private static Task<T> CompleteAsync<T>(IAsyncOperation<T> operation)
        {
            var completion = new TaskCompletionSource<T>();
            operation.Completed = (result, status) =>
            {
                try { completion.SetResult(result.GetResults()); }
                catch (Exception error) { completion.SetException(error); }
            };
            return completion.Task;
        }
#endif

    }
}
