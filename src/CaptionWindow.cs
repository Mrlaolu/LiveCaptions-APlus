using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Win32;

namespace LiveCaptionsOverlay
{
    internal sealed class CaptionWindow : Window
    {
        private readonly TextBox caption;
        private readonly TextBlock title;
        private readonly Button sourceButton;
        private readonly CaptionReader reader;
        private readonly OverlaySettings settings;
        private readonly UiText ui;
        private readonly string settingsPath;
        private IntPtr minimizedByOverlay;
        private IntPtr backgroundHandled;
        private IntPtr readySource;
        private SettingsWindow settingsWindow;
        private ServiceStartupWindow startupWindow;
        private UiLabel sourceAction = UiLabel.OpenCaptionService;
        private UiLabel emptyCaption = UiLabel.FindingCaptions;
        private bool launchPending;
        private bool hideWhenReady;
        private string latestCaption;
        private bool displayingCaption;
        private bool closed;

        public CaptionWindow(OverlaySettings settings, string settingsPath)
        {
            this.settings = settings;
            this.settingsPath = settingsPath;
            ui = new UiText(settings.Language);
            ui.PropertyChanged += delegate { RefreshSourceLabels(); };
            ui.Bind(this, TitleProperty, UiLabel.AppTitle);
            Icon = LoadIcon();
            Topmost = true;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            ResizeMode = ResizeMode.CanResize;
            MinWidth = OverlaySettings.MinWidth;
            MinHeight = OverlaySettings.MinHeight;
            UseLayoutRounding = true;
            FontFamily = new FontFamily("Microsoft YaHei UI");
            WindowChrome.SetWindowChrome(this, new WindowChrome
            {
                CaptionHeight = 44,
                ResizeBorderThickness = new Thickness(6),
                GlassFrameThickness = new Thickness(0),
                UseAeroCaptionButtons = false
            });

            Rect area = SystemParameters.WorkArea;
            SetWindowSize(settings.Width, settings.Height);
            var desktop = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
            bool locationIsVisible = settings.Left.HasValue && settings.Top.HasValue
                && desktop.Contains(settings.Left.Value + 48, settings.Top.Value + 22);
            Left = locationIsVisible ? settings.Left.Value : area.Left + (area.Width - Width) / 2;
            Top = locationIsVisible ? settings.Top.Value : area.Bottom - Height - 24;

            var toolbar = new DockPanel
            {
                Height = 44,
                Background = Brushes.Transparent,
                LastChildFill = true
            };
            DockPanel.SetDock(toolbar, Dock.Top);

            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 9, 0)
            };
            DockPanel.SetDock(actions, Dock.Right);
            toolbar.Children.Add(actions);

            var brand = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(13, 0, 0, 0)
            };
            brand.Children.Add(new Image { Source = Icon, Width = 29, Height = 29, Margin = new Thickness(0, 0, 7, 0) });
            title = new TextBlock
            {
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            ui.Bind(title, TextBlock.TextProperty, UiLabel.AppTitle);
            brand.Children.Add(title);
            toolbar.Children.Add(brand);

            var buttonStyle = (Style)XamlReader.Parse(@"
                <Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                       xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                       TargetType='{x:Type Button}'>
                    <Setter Property='Template'>
                        <Setter.Value>
                            <ControlTemplate TargetType='{x:Type Button}'>
                                <Border x:Name='Surface' CornerRadius='5' BorderThickness='1'
                                        BorderBrush='Transparent' Background='Transparent'
                                        Padding='{TemplateBinding Padding}'>
                                    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property='IsMouseOver' Value='True'>
                                        <Setter TargetName='Surface' Property='Background' Value='#408F9BB0'/>
                                    </Trigger>
                                    <Trigger Property='IsKeyboardFocused' Value='True'>
                                        <Setter TargetName='Surface' Property='BorderBrush' Value='#9DC2FF'/>
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>");

            sourceButton = AddButton(actions, buttonStyle, ui.Get(sourceAction), "SourceWindow", ToggleSource);
            var smaller = AddButton(actions, buttonStyle, "A−", "FontDecrease", () => ResizeText(-2));
            var larger = AddButton(actions, buttonStyle, "A+", "FontIncrease", () => ResizeText(2));
            var openSettings = AddButton(actions, buttonStyle, "", "OpenSettings", OpenSettings);
            var close = AddButton(actions, buttonStyle, "×", "CloseOverlay", Close);
            ui.Bind(openSettings, ContentControl.ContentProperty, UiLabel.Settings);
            SetButtonName(smaller, UiLabel.SmallerText);
            SetButtonName(larger, UiLabel.LargerText);
            SetButtonName(close, UiLabel.CloseOverlay);

            caption = new TextBox
            {
                Padding = new Thickness(17, 12, 17, 12),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                IsReadOnly = true,
                IsUndoEnabled = false,
                IsInactiveSelectionHighlightEnabled = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Text = ui.Get(emptyCaption)
            };
            AutomationProperties.SetAutomationId(caption, "OverlayCaption");
            ui.Bind(caption, AutomationProperties.NameProperty, UiLabel.Captions);
            caption.ContextMenu = new ContextMenu
            {
                PlacementTarget = caption,
                CustomPopupPlacementCallback = (popupSize, targetSize, offset) => new[]
                {
                    new CustomPopupPlacement(new Point(6, 0), PopupPrimaryAxis.Horizontal),
                    new CustomPopupPlacement(new Point(-popupSize.Width - 6, 0), PopupPrimaryAxis.Horizontal)
                }
            };
            caption.ContextMenuOpening += PositionCaptionMenu;
            AddCaptionMenuItem(UiLabel.Copy, ApplicationCommands.Copy, "Ctrl+C");
            AddCaptionMenuItem(UiLabel.SelectAll, ApplicationCommands.SelectAll, "Ctrl+A");
            caption.SelectionChanged += delegate { ResumeCaptionUpdates(); };
            caption.IsMouseCaptureWithinChanged += delegate { ResumeCaptionUpdates(); };
            caption.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(CaptionViewportChanged));
            caption.PreviewKeyDown += (sender, args) =>
            {
                if (args.Key == Key.Escape && caption.SelectionLength > 0)
                {
                    caption.Select(caption.SelectionStart, 0);
                    args.Handled = true;
                }
            };

            var root = new DockPanel();
            root.Children.Add(toolbar);
            root.Children.Add(caption);
            Content = root;
            ApplyAppearance();

            reader = new CaptionReader((window, isMinimized, ready, text) =>
                Dispatcher.BeginInvoke(new Action(() => UpdateCaption(window, isMinimized, ready, text))));
            Loaded += delegate
            {
                reader.Start();
                if (NativeWindow.FindCaptions() == IntPtr.Zero)
                    ShowStartupPrompt();
            };
            SizeChanged += delegate { if (settingsWindow != null) settingsWindow.SyncWindowSize(); };
            Closed += delegate
            {
                closed = true;
                reader.Stop();
                RestoreSource();
                SaveSettings();
            };
        }

        private static BitmapSource LoadIcon()
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LiveCaptionsAPlus.png"))
            {
                return stream == null ? null : BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            }
        }

        private static SolidColorBrush ColorBrush(byte red, byte green, byte blue)
        {
            return new SolidColorBrush(Color.FromRgb(red, green, blue));
        }

        private static Button AddButton(Panel panel, Style style, string text, string id, Action action)
        {
            var button = new Button
            {
                Content = text,
                Style = style,
                Height = 30,
                MinWidth = 33,
                Padding = new Thickness(8, 0, 8, 0),
                Margin = new Thickness(2, 0, 0, 0)
            };
            AutomationProperties.SetAutomationId(button, id);
            button.SetBinding(Control.ForegroundProperty, new Binding("Foreground")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(CaptionWindow), 1)
            });
            WindowChrome.SetIsHitTestVisibleInChrome(button, true);
            button.Click += delegate { action(); };
            panel.Children.Add(button);
            return button;
        }

        private void SetButtonName(Button button, UiLabel label)
        {
            ui.Bind(button, AutomationProperties.NameProperty, label);
            ui.Bind(button, ToolTipProperty, label);
        }

        private void AddCaptionMenuItem(UiLabel label, ICommand command, string shortcut)
        {
            var item = new MenuItem { Command = command, CommandTarget = caption, InputGestureText = shortcut };
            ui.Bind(item, HeaderedItemsControl.HeaderProperty, label);
            caption.ContextMenu.Items.Add(item);
        }

        private void PositionCaptionMenu(object sender, ContextMenuEventArgs args)
        {
            // WPF assigns the menu's Placement on open. The owner's placement takes precedence.
            if (args.CursorLeft == -1)
            {
                ContextMenuService.SetPlacementRectangle(caption, Rect.Empty);
                ContextMenuService.SetPlacement(caption, PlacementMode.Center);
                return;
            }

            ContextMenuService.SetPlacementRectangle(caption, new Rect(Mouse.GetPosition(caption), new Size()));
            ContextMenuService.SetPlacement(caption, PlacementMode.Custom);
        }

        private void ResizeText(int amount)
        {
            settings.FontSize = Math.Max(OverlaySettings.MinFontSize,
                Math.Min(OverlaySettings.MaxFontSize, settings.FontSize + amount));
            ApplyAppearance();
            if (settingsWindow != null)
                settingsWindow.SyncFontSize();
        }

        private void CaptionViewportChanged(object sender, ScrollChangedEventArgs args)
        {
            if (args.ViewportWidthChange == 0 && args.ViewportHeightChange == 0)
                return;

            double previousOffset = args.VerticalOffset - args.VerticalChange;
            double previousViewport = args.ViewportHeight - args.ViewportHeightChange;
            double previousExtent = args.ExtentHeight - args.ExtentHeightChange;
            if (previousOffset + previousViewport >= previousExtent - 1)
                RestoreCaptionScroll(null);
        }

        private double? GetCaptionReadingOffset()
        {
            double offset = caption.VerticalOffset;
            return offset + caption.ViewportHeight >= caption.ExtentHeight - 1 ? (double?)null : offset;
        }

        private void RestoreCaptionScroll(double? readingOffset)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => ScrollCaption(readingOffset)));
        }

        private void ScrollCaption(double? readingOffset)
        {
            if (closed || CaptionSelectionInProgress)
                return;

            if (readingOffset.HasValue)
                caption.ScrollToVerticalOffset(readingOffset.Value);
            else
                caption.ScrollToEnd();

            // Apply the queued scroll before WPF paints the updated text.
            caption.UpdateLayout();
        }

        private bool CaptionSelectionInProgress
        {
            get { return caption.IsMouseCaptureWithin || caption.SelectionLength > 0; }
        }

        private void ResumeCaptionUpdates()
        {
            // Let the text box finish processing the selection or mouse release before replacing its text.
            if (!CaptionSelectionInProgress)
                Dispatcher.BeginInvoke(new Action(RefreshCaption));
        }

        private void ToggleSource()
        {
            IntPtr source = NativeWindow.FindCaptions();
            if (source == IntPtr.Zero)
            {
                ShowStartupPrompt();
                StartSource();
                return;
            }

            hideWhenReady = false;
            backgroundHandled = source;
            if (NativeWindow.IsIconic(source) || source != readySource)
            {
                if (NativeWindow.ShowWindowAsync(source, NativeWindow.Restore))
                    minimizedByOverlay = IntPtr.Zero;
            }
            else
            {
                MinimizeSource(source);
            }
        }

        private void ShowStartupPrompt()
        {
            if (startupWindow != null)
            {
                startupWindow.Activate();
                return;
            }

            startupWindow = new ServiceStartupWindow(ui, StartSource) { Owner = this, Icon = Icon };
            startupWindow.Closed += delegate { startupWindow = null; };
            startupWindow.Show();
        }

        private async void StartSource()
        {
            if (closed || launchPending)
                return;

            hideWhenReady = true;
            backgroundHandled = IntPtr.Zero;
            if (NativeWindow.FindCaptions() != IntPtr.Zero)
            {
                if (startupWindow != null)
                    startupWindow.Close();
                ApplyBackgroundMode();
                return;
            }

            launchPending = true;
            emptyCaption = UiLabel.StartServicePending;
            if (startupWindow != null)
                startupWindow.ShowStarting();
            RefreshSourceLabels();

            var trace = new StringBuilder();
            trace.AppendLine(DateTimeOffset.Now.ToString("O"));
            try
            {
                var result = await LaunchNativeWindow(trace);
                if (result == StartupResult.Connected)
                    return;
                if (!closed && NativeWindow.FindCaptions() == IntPtr.Zero)
                {
                    hideWhenReady = false;
                    emptyCaption = result == StartupResult.WindowTimedOut ? UiLabel.StartServiceTimedOut : UiLabel.StartServiceFailed;
                    if (startupWindow != null)
                        startupWindow.ShowFailure(emptyCaption);
                }
            }
            finally
            {
                SaveStartupTrace(trace);
                launchPending = false;
                if (!closed)
                    RefreshSourceLabels();
            }
        }

        private enum StartupResult { Connected, Exited, WindowTimedOut }

        private async Task<StartupResult> LaunchNativeWindow(StringBuilder trace)
        {
            const int maximumWait = 20000;
            var startInfo = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "LiveCaptions.exe"))
            {
                UseShellExecute = true,
                WorkingDirectory = Environment.SystemDirectory
            };

            var total = Stopwatch.StartNew();
            var previousProcesses = SnapshotNativeProcesses(trace);
            int cleanExits = 0;
            for (int attempt = 1; attempt <= 3 && !closed && total.ElapsedMilliseconds < maximumWait; attempt++)
            {
                if (NativeWindow.FindCaptions() != IntPtr.Zero)
                {
                    trace.AppendLine("An existing Live Captions window became available.");
                    return StartupResult.Connected;
                }

                try
                {
                    using (var process = Process.Start(startInfo))
                    {
                        trace.AppendLine("Attempt " + attempt + ", PID " + (process == null ? "unavailable" : process.Id.ToString()));
                        var result = await WaitForSourceWindow(process, total, maximumWait);
                        trace.AppendLine("Result: " + result + " at " + total.ElapsedMilliseconds + " ms");
                        if (process != null && process.HasExited)
                        {
                            trace.AppendLine("Exit code: 0x" + process.ExitCode.ToString("X8"));
                            if (result == StartupResult.Exited && process.ExitCode == 0)
                                cleanExits++;
                        }
                        if (result != StartupResult.Exited)
                            return result;
                    }
                }
                catch (Win32Exception error)
                {
                    trace.AppendLine("Attempt " + attempt + ", Windows error " + error.NativeErrorCode);
                }

                if (attempt == 2 && cleanExits == 2 && !closed &&
                    await ResetStaleProcess(previousProcesses, startInfo.FileName, trace))
                    continue;

                // The previous Windows instance can still be releasing its single-instance lock.
                if (attempt < 3 && !closed)
                    await Task.Delay(attempt * 1000);
            }
            return StartupResult.Exited;
        }

        private async Task<StartupResult> WaitForSourceWindow(Process process, Stopwatch total, int maximumWait)
        {
            var elapsed = Stopwatch.StartNew();
            while (!closed && total.ElapsedMilliseconds < maximumWait)
            {
                if (NativeWindow.FindCaptions() != IntPtr.Zero)
                    return StartupResult.Connected;
                // Give Windows time to finish handling a launch forwarded to another process.
                if (elapsed.ElapsedMilliseconds >= 1200 && process != null && process.HasExited)
                    return StartupResult.Exited;
                await Task.Delay(150);
            }
            return StartupResult.WindowTimedOut;
        }

        private static Dictionary<int, DateTime> SnapshotNativeProcesses(StringBuilder trace)
        {
            var processes = new Dictionary<int, DateTime>();
            int session;
            using (var self = Process.GetCurrentProcess())
                session = self.SessionId;
            foreach (var process in Process.GetProcessesByName("LiveCaptions"))
            {
                using (process)
                {
                    try
                    {
                        if (process.SessionId == session && !process.HasExited)
                        {
                            trace.AppendLine("Live Captions PID already present: " + process.Id);
                            processes.Add(process.Id, process.StartTime);
                        }
                    }
                    catch (InvalidOperationException) { }
                    catch (Win32Exception) { }
                }
            }
            return processes;
        }

        private async Task<bool> ResetStaleProcess(Dictionary<int, DateTime> previous, string nativePath, StringBuilder trace)
        {
            if (previous.Count != 1 || NativeWindow.FindCaptions() != IntPtr.Zero)
                return false;

            foreach (var candidate in previous)
            {
                try
                {
                    using (var process = Process.GetProcessById(candidate.Key))
                    using (var state = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\LiveCaptions"))
                    {
                        if (process.HasExited || process.StartTime != candidate.Value ||
                            DateTime.Now - candidate.Value < TimeSpan.FromSeconds(20) ||
                            !string.Equals(process.MainModule.FileName, nativePath, StringComparison.OrdinalIgnoreCase) ||
                            state == null || !Equals(state.GetValue("RunningState"), 0) ||
                            NativeWindow.FindCaptions() != IntPtr.Zero)
                        {
                            trace.AppendLine("Previous process could not be confirmed to be stopped and windowless.");
                            return false;
                        }

                        trace.AppendLine("Resetting stopped, windowless instance PID " + process.Id);
                        process.Kill();
                        for (int poll = 0; poll < 20 && !closed; poll++)
                        {
                            if (process.HasExited)
                                return true;
                            await Task.Delay(100);
                        }
                        trace.AppendLine("Reset did not finish within two seconds.");
                    }
                }
                catch (ArgumentException) { trace.AppendLine("The previous process already exited."); }
                catch (InvalidOperationException) { trace.AppendLine("The previous process changed state."); }
                catch (Win32Exception error) { trace.AppendLine("Reset failed, Windows error " + error.NativeErrorCode); }
                catch (UnauthorizedAccessException) { trace.AppendLine("No access to the previous process or its state."); }
                catch (System.Security.SecurityException) { trace.AppendLine("Windows denied access to the previous instance."); }
            }
            return false;
        }

        private void SaveStartupTrace(StringBuilder trace)
        {
            try
            {
                string folder = Path.GetDirectoryName(settingsPath);
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "last-startup.log"), trace.ToString());
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private void OnSourceConnected(IntPtr window)
        {
            if (startupWindow != null && window != IntPtr.Zero)
            {
                hideWhenReady = true;
                startupWindow.Close();
            }
        }

        private void MinimizeSource(IntPtr source)
        {
            if (!NativeWindow.IsIconic(source)
                && NativeWindow.ShowWindowAsync(source, NativeWindow.MinimizeWithoutActivating))
            {
                minimizedByOverlay = source;
            }
        }

        private void RestoreSource()
        {
            if (minimizedByOverlay != IntPtr.Zero && minimizedByOverlay == NativeWindow.FindCaptions()
                && NativeWindow.IsIconic(minimizedByOverlay))
            {
                NativeWindow.ShowWindowAsync(minimizedByOverlay, NativeWindow.Restore);
            }
            minimizedByOverlay = IntPtr.Zero;
        }

        internal void SetBackgroundMode(bool enabled)
        {
            settings.BackgroundMode = enabled;
            backgroundHandled = IntPtr.Zero;
            if (!enabled)
            {
                hideWhenReady = false;
                RestoreSource();
            }
            else if (NativeWindow.FindCaptions() == IntPtr.Zero)
                ShowStartupPrompt();
            else
                ApplyBackgroundMode();
        }

        private void ApplyBackgroundMode()
        {
            if ((!settings.BackgroundMode && !hideWhenReady) || readySource == IntPtr.Zero || readySource == backgroundHandled)
                return;
            backgroundHandled = readySource;
            hideWhenReady = false;
            MinimizeSource(readySource);
        }

        internal void SetWindowSize(double width, double height)
        {
            Width = Math.Max(MinWidth, Math.Min(SystemParameters.VirtualScreenWidth, width));
            Height = Math.Max(MinHeight, Math.Min(SystemParameters.VirtualScreenHeight, height));
        }

        internal void ApplyAppearance()
        {
            double? readingOffset = GetCaptionReadingOffset();
            Color surface = OverlaySettings.ParseColor(settings.BackgroundColor);
            // A one-alpha background leaves the window draggable at 0% without a visible fill.
            surface.A = (byte)Math.Max(1, Math.Round(255 * settings.BackgroundOpacity / 100.0));
            Background = new SolidColorBrush(surface);

            bool lightBackdrop = settings.BackgroundOpacity > 55
                && (surface.R * 299 + surface.G * 587 + surface.B * 114) > 158000;
            Foreground = lightBackdrop ? ColorBrush(25, 31, 43) : ColorBrush(236, 239, 245);
            title.Foreground = Foreground;
            caption.FontFamily = new FontFamily(settings.FontName);
            caption.FontSize = settings.FontSize;
            ApplyTextColor();
            RestoreCaptionScroll(readingOffset);
        }

        private void ApplyTextColor()
        {
            Color color = OverlaySettings.ParseColor(settings.FontColor);
            color.A = (byte)Math.Round(255 * settings.FontOpacity / 100.0);
            caption.Foreground = displayingCaption ? new SolidColorBrush(color) : Foreground;
        }

        private void OpenSettings()
        {
            if (settingsWindow != null)
            {
                settingsWindow.Activate();
                return;
            }

            settingsWindow = new SettingsWindow(this, settings, ui) { Owner = this, Icon = Icon };
            settingsWindow.Closed += delegate { settingsWindow = null; };
            settingsWindow.Show();
        }

        private void RefreshSourceLabels()
        {
            sourceButton.Content = ui.Get(sourceAction);
            sourceButton.IsEnabled = !launchPending || sourceAction != UiLabel.OpenCaptionService;
            RefreshCaption();
        }

        private void RefreshCaption()
        {
            if (closed || CaptionSelectionInProgress)
                return;

            bool isCaption = !string.IsNullOrEmpty(latestCaption);
            if (displayingCaption != isCaption)
            {
                displayingCaption = isCaption;
                ApplyTextColor();
            }

            string text = isCaption ? latestCaption : ui.Get(emptyCaption);
            string previous = caption.Text;
            if (text == previous)
                return;

            double? readingOffset = GetCaptionReadingOffset();
            int retained = CaptionTranscript.CommonPrefixLength(previous, 0, text);
            if (retained == previous.Length)
            {
                caption.AppendText(text.Substring(retained));
            }
            else
            {
                // WPF brings a moved caret into view later. Keep it within the intended viewport.
                int caret = text.Length;
                if (readingOffset.HasValue)
                {
                    var readingPoint = new Point(caption.Padding.Left, caption.Padding.Top + caption.FontSize);
                    caret = Math.Max(0, caption.GetCharacterIndexFromPoint(readingPoint, true));
                    caret = Math.Min(caret, text.Length);
                }
                if (retained > 0 && (char.IsHighSurrogate(previous[retained - 1]) || previous[retained - 1] == '\r'))
                    retained--;

                caption.BeginChange();
                try
                {
                    caption.Select(retained, previous.Length - retained);
                    caption.SelectedText = text.Substring(retained);
                    caption.CaretIndex = caret;
                }
                finally
                {
                    caption.EndChange();
                }
            }
            ScrollCaption(readingOffset);
        }

        internal bool SaveSettings()
        {
            settings.Left = Left;
            settings.Top = Top;
            settings.Width = Width;
            settings.Height = Height;
            return settings.Save(settingsPath);
        }

        private void UpdateCaption(IntPtr window, bool isMinimized, bool ready, string text)
        {
            if (closed)
                return;

            readySource = ready ? window : IntPtr.Zero;
            if (window == IntPtr.Zero)
                backgroundHandled = IntPtr.Zero;
            OnSourceConnected(window);
            ApplyBackgroundMode();

            sourceAction = window == IntPtr.Zero
                ? UiLabel.OpenCaptionService
                : isMinimized || !ready ? UiLabel.ShowServiceWindow : UiLabel.HideServiceWindow;
            if (window != IntPtr.Zero)
                emptyCaption = ready ? UiLabel.WaitingForSpeech : UiLabel.FinishServiceSetup;
            else if (!launchPending)
                emptyCaption = UiLabel.NoCaptionSource;

            latestCaption = text;
            RefreshSourceLabels();
        }
    }
}
