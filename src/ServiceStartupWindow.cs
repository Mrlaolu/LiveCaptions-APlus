using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace LiveCaptionsOverlay
{
    internal sealed class ServiceStartupWindow : Window
    {
        private readonly UiText ui;
        private readonly TextBlock message;
        private readonly Button launch;
        private readonly Button windowsSettings;

        internal ServiceStartupWindow(UiText ui, Action start)
        {
            this.ui = ui;
            ui.Bind(this, TitleProperty, UiLabel.StartupTitle);
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            SizeToContent = SizeToContent.Height;
            Width = 435;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            FontFamily = new FontFamily("Microsoft YaHei UI");
            FontSize = 14;
            Background = new SolidColorBrush(Color.FromRgb(246, 248, 252));

            var layout = new StackPanel { Margin = new Thickness(22, 20, 22, 18) };
            message = new TextBlock { TextWrapping = TextWrapping.Wrap, MinHeight = 48 };
            AutomationProperties.SetAutomationId(message, "ServiceStartupMessage");
            SetMessage(UiLabel.StartupExplanation);
            layout.Children.Add(message);

            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 0)
            };
            windowsSettings = new Button
            {
                Height = 32, Padding = new Thickness(8, 0, 8, 0),
                Margin = new Thickness(0, 0, 8, 0), Visibility = Visibility.Collapsed
            };
            ui.Bind(windowsSettings, ContentControl.ContentProperty, UiLabel.OpenWindowsCaptionSettings);
            windowsSettings.Click += delegate
            {
                try
                {
                    using (Process.Start(new ProcessStartInfo("ms-settings:easeofaccess-closedcaptioning") { UseShellExecute = true })) { }
                }
                catch (Win32Exception) { }
            };
            actions.Children.Add(windowsSettings);
            var later = new Button { MinWidth = 83, Height = 32, IsCancel = true };
            ui.Bind(later, ContentControl.ContentProperty, UiLabel.Later);
            later.Click += delegate { Close(); };
            actions.Children.Add(later);
            launch = new Button
            {
                MinWidth = 104, Height = 32, Margin = new Thickness(8, 0, 0, 0), IsDefault = true,
                Background = new SolidColorBrush(Color.FromRgb(220, 233, 253))
            };
            AutomationProperties.SetAutomationId(launch, "StartLiveCaptionService");
            ui.Bind(launch, ContentControl.ContentProperty, UiLabel.StartService);
            launch.Click += delegate { start(); };
            actions.Children.Add(launch);
            layout.Children.Add(actions);
            Content = layout;
        }

        internal void ShowStarting()
        {
            launch.IsEnabled = false;
            windowsSettings.Visibility = Visibility.Collapsed;
            SetMessage(UiLabel.StartServicePending);
        }

        internal void ShowFailure(UiLabel message)
        {
            launch.IsEnabled = true;
            windowsSettings.Visibility = Visibility.Visible;
            SetMessage(message);
        }

        private void SetMessage(UiLabel label)
        {
            ui.Bind(message, TextBlock.TextProperty, label);
        }
    }
}
