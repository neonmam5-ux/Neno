using System;
using System.Threading;
using System.Windows;

namespace WhatsAppDesktop
{
    public partial class App : Application
    {
        private static Mutex? _mutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            // Ensure only one instance of the app runs at a time
            const string appName = "WhatsAppDesktop_SingleInstance";
            _mutex = new Mutex(true, appName, out bool createdNew);

            if (!createdNew)
            {
                MessageBox.Show(
                    "WhatsApp Desktop is already running.\nCheck your system tray.",
                    "WhatsApp Desktop",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                Current.Shutdown();
                return;
            }

            // Handle unhandled exceptions
            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
            {
                var ex = args.ExceptionObject as Exception;
                MessageBox.Show(
                    $"An unexpected error occurred:\n{ex?.Message}",
                    "WhatsApp Desktop - Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            };

            DispatcherUnhandledException += (sender, args) =>
            {
                MessageBox.Show(
                    $"An unexpected error occurred:\n{args.Exception.Message}",
                    "WhatsApp Desktop - Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                args.Handled = true;
            };

            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _mutex?.ReleaseMutex();
            _mutex?.Dispose();
            base.OnExit(e);
        }
    }
}
