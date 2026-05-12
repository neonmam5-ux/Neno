using System;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;

namespace WhatsAppDesktop
{
    public partial class MainWindow : Window
    {
        private NotifyIcon? _notifyIcon;
        private bool _isClosing = false;
        private bool _minimizeToTray = true;

        public MainWindow()
        {
            InitializeComponent();
            InitializeSystemTray();
            InitializeWebView();
        }

        #region WebView2 Initialization

        private async void InitializeWebView()
        {
            try
            {
                StatusText.Text = "Loading WhatsApp Web...";

                // Set up user data folder for persistent login
                var userDataFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "WhatsAppDesktop", "WebView2Data");

                var env = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
                await WhatsAppWebView.EnsureCoreWebView2Async(env);

                // Configure WebView2 settings
                var settings = WhatsAppWebView.CoreWebView2.Settings;
                settings.IsStatusBarEnabled = false;
                settings.AreDefaultContextMenusEnabled = true;
                settings.IsZoomControlEnabled = true;
                settings.AreDevToolsEnabled = false;
                settings.IsWebMessageEnabled = true;
                settings.AreDefaultScriptDialogsEnabled = true;

                // Set User-Agent to mimic Chrome desktop browser
                settings.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";

                // Handle navigation events
                WhatsAppWebView.CoreWebView2.NavigationStarting += WebView_NavigationStarting;
                WhatsAppWebView.CoreWebView2.NavigationCompleted += WebView_NavigationCompleted;
                WhatsAppWebView.CoreWebView2.NewWindowRequested += WebView_NewWindowRequested;
                WhatsAppWebView.CoreWebView2.DocumentTitleChanged += WebView_DocumentTitleChanged;

                // Enable notifications
                WhatsAppWebView.CoreWebView2.PermissionRequested += WebView_PermissionRequested;

                StatusText.Text = "WhatsApp Web loaded successfully";
                ConnectionStatus.Text = "Connected";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Error: {ex.Message}";
                ConnectionStatus.Text = "Disconnected";
                ConnectionStatus.Foreground = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(255, 80, 80));

                System.Windows.MessageBox.Show(
                    $"Failed to initialize WebView2.\n\nPlease ensure WebView2 Runtime is installed.\n\nError: {ex.Message}",
                    "WhatsApp Desktop - Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        #endregion

        #region WebView2 Event Handlers

        private void WebView_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
        {
            StatusText.Text = "Loading...";
            ConnectionStatus.Text = "Connecting...";
            ConnectionStatus.Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(255, 193, 7));
        }

        private void WebView_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (e.IsSuccess)
            {
                StatusText.Text = "Ready";
                ConnectionStatus.Text = "Connected";
                ConnectionStatus.Foreground = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(37, 211, 102));

                // Inject script to monitor for new messages (notification badge)
                InjectNotificationScript();
            }
            else
            {
                StatusText.Text = $"Navigation failed: {e.WebErrorStatus}";
                ConnectionStatus.Text = "Error";
                ConnectionStatus.Foreground = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(255, 80, 80));
            }
        }

        private void WebView_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            // Open external links in default browser
            e.Handled = true;
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = e.Uri,
                UseShellExecute = true
            });
        }

        private void WebView_DocumentTitleChanged(object? sender, object e)
        {
            var title = WhatsAppWebView.CoreWebView2.DocumentTitle;
            this.Title = string.IsNullOrEmpty(title) ? "WhatsApp Desktop" : title;

            // Update tray icon tooltip
            if (_notifyIcon != null)
            {
                _notifyIcon.Text = this.Title.Length > 63
                    ? this.Title.Substring(0, 63)
                    : this.Title;
            }
        }

        private void WebView_PermissionRequested(object? sender, CoreWebView2PermissionRequestedEventArgs e)
        {
            // Auto-allow notifications
            if (e.PermissionKind == CoreWebView2PermissionKind.Notifications)
            {
                e.State = CoreWebView2PermissionState.Allow;
            }
        }

        #endregion

        #region Notification Script

        private async void InjectNotificationScript()
        {
            try
            {
                // Script to observe title changes for unread message count
                string script = @"
                    (function() {
                        // Monitor title changes for unread messages
                        var observer = new MutationObserver(function(mutations) {
                            var title = document.title;
                            if (title && title !== 'WhatsApp') {
                                window.chrome.webview.postMessage(JSON.stringify({
                                    type: 'titleChange',
                                    title: title
                                }));
                            }
                        });

                        var titleElement = document.querySelector('title');
                        if (titleElement) {
                            observer.observe(titleElement, { childList: true });
                        }
                    })();
                ";

                await WhatsAppWebView.CoreWebView2.ExecuteScriptAsync(script);

                // Handle web messages
                WhatsAppWebView.CoreWebView2.WebMessageReceived += (s, args) =>
                {
                    try
                    {
                        var message = args.WebMessageAsJson;
                        // Show balloon notification if window is minimized
                        if (this.WindowState == WindowState.Minimized || !this.IsActive)
                        {
                            ShowTrayNotification("WhatsApp", "You have new messages");
                        }
                    }
                    catch { }
                };
            }
            catch { }
        }

        #endregion

        #region System Tray

        private void InitializeSystemTray()
        {
            _notifyIcon = new NotifyIcon();
            _notifyIcon.Text = "WhatsApp Desktop";
            _notifyIcon.Visible = true;

            // Create a simple icon programmatically (green circle)
            _notifyIcon.Icon = CreateDefaultIcon();

            // Double-click to restore
            _notifyIcon.DoubleClick += (s, e) => RestoreFromTray();

            // Context menu
            var contextMenu = new ContextMenuStrip();
            contextMenu.Items.Add("Open WhatsApp", null, (s, e) => RestoreFromTray());
            contextMenu.Items.Add("-");
            contextMenu.Items.Add("Refresh", null, (s, e) => RefreshButton_Click(s!, null!));
            contextMenu.Items.Add("-");
            contextMenu.Items.Add("Exit", null, (s, e) => ExitApplication());

            _notifyIcon.ContextMenuStrip = contextMenu;
        }

        private Icon CreateDefaultIcon()
        {
            // Create a simple 16x16 green icon
            var bitmap = new Bitmap(16, 16);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.FromArgb(7, 94, 84)); // WhatsApp green
                g.FillEllipse(new SolidBrush(Color.FromArgb(37, 211, 102)), 2, 2, 12, 12);
                g.DrawEllipse(new Pen(Color.White, 1), 2, 2, 12, 12);
            }
            var handle = bitmap.GetHicon();
            return Icon.FromHandle(handle);
        }

        private void ShowTrayNotification(string title, string message)
        {
            if (_notifyIcon != null)
            {
                _notifyIcon.BalloonTipTitle = title;
                _notifyIcon.BalloonTipText = message;
                _notifyIcon.BalloonTipIcon = ToolTipIcon.Info;
                _notifyIcon.ShowBalloonTip(3000);
            }
        }

        private void RestoreFromTray()
        {
            this.Show();
            this.WindowState = WindowState.Normal;
            this.Activate();
            this.Focus();
        }

        private void MinimizeToTray()
        {
            this.Hide();
            ShowTrayNotification("WhatsApp Desktop", "App minimized to system tray. Double-click to restore.");
        }

        #endregion

        #region Title Bar & Window Controls

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                MaximizeButton_Click(sender, e);
            }
            else
            {
                this.DragMove();
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            if (_minimizeToTray)
            {
                MinimizeToTray();
            }
            else
            {
                this.WindowState = WindowState.Minimized;
            }
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
            {
                this.WindowState = WindowState.Normal;
            }
            else
            {
                this.WindowState = WindowState.Maximized;
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            // Minimize to tray instead of closing
            MinimizeToTray();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (WhatsAppWebView.CoreWebView2?.CanGoBack == true)
            {
                WhatsAppWebView.CoreWebView2.GoBack();
            }
        }

        private void ForwardButton_Click(object sender, RoutedEventArgs e)
        {
            if (WhatsAppWebView.CoreWebView2?.CanGoForward == true)
            {
                WhatsAppWebView.CoreWebView2.GoForward();
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            WhatsAppWebView.CoreWebView2?.Reload();
        }

        #endregion

        #region Window Events

        private void Window_StateChanged(object? sender, EventArgs e)
        {
            if (this.WindowState == WindowState.Minimized && _minimizeToTray)
            {
                MinimizeToTray();
            }
        }

        private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_isClosing && _minimizeToTray)
            {
                e.Cancel = true;
                MinimizeToTray();
            }
            else
            {
                CleanUp();
            }
        }

        private void ExitApplication()
        {
            _isClosing = true;
            CleanUp();
            System.Windows.Application.Current.Shutdown();
        }

        private void CleanUp()
        {
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
                _notifyIcon = null;
            }

            WhatsAppWebView?.Dispose();
        }

        #endregion
    }
}
