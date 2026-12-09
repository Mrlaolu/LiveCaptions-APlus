using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace LiveCaptionsOverlay
{
    internal sealed class SettingsWindow : Window
    {
        private readonly CaptionWindow overlay;
        private readonly TextBox widthField;
        private readonly TextBox heightField;
        private readonly Slider fontSizeSlider;
        private readonly OverlaySettings settings;
        private readonly TextBlock saveStatus;
        private readonly UiText ui;

        internal SettingsWindow(CaptionWindow overlay, OverlaySettings settings, UiText ui)
        {
            this.overlay = overlay;
            this.settings = settings;
            this.ui = ui;
            ui.Bind(this, TitleProperty, UiLabel.SettingsTitle);
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Width = 535;
            Height = 620;
            MinWidth = 475;
            MinHeight = 350;
            MaxHeight = SystemParameters.WorkArea.Height;
            FontFamily = new FontFamily("Microsoft YaHei UI");
            FontSize = 13;
            UseLayoutRounding = true;
            Background = Brush("#F2F4F8");
            Foreground = Brush("#202735");

            var layout = new DockPanel();
            var footer = new DockPanel { Margin = new Thickness(20, 9, 20, 15) };
            DockPanel.SetDock(footer, Dock.Bottom);
            layout.Children.Add(footer);
            var done = new Button
            {
                Width = 84,
                Height = 31,
                Background = Brush("#DCE9FD")
            };
            ui.Bind(done, ContentControl.ContentProperty, UiLabel.Done);
            AutomationProperties.SetAutomationId(done, "SettingsDone");
            done.Click += delegate { Close(); };
            DockPanel.SetDock(done, Dock.Right);
            footer.Children.Add(done);
            saveStatus = new TextBlock
            {
                VerticalAlignment = VerticalAlignment.Center, Foreground = Brush("#9C2724"), Visibility = Visibility.Collapsed
            };
            ui.Bind(saveStatus, TextBlock.TextProperty, UiLabel.SaveFailed);
            footer.Children.Add(saveStatus);

            var stack = new StackPanel { Margin = new Thickness(19, 16, 19, 0) };
            layout.Children.Add(new ScrollViewer
            {
                Content = stack,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            });
            Content = layout;

            var general = Section(stack, UiLabel.General);
            var language = new ComboBox { SelectedValuePath = "Tag", MinHeight = 28 };
            language.Items.Add(new ComboBoxItem { Content = "English", Tag = UiText.English });
            language.Items.Add(new ComboBoxItem { Content = "简体中文", Tag = UiText.Chinese });
            language.SelectedValue = settings.Language;
            AutomationProperties.SetAutomationId(language, "UiLanguage");
            language.SelectionChanged += delegate
            {
                var selected = language.SelectedItem as ComboBoxItem;
                if (selected == null)
                    return;
                settings.Language = (string)selected.Tag;
                ui.SelectLanguage(settings.Language);
            };
            AddRow(general, UiLabel.Language, language);
            var backgroundMode = new CheckBox
            {
                IsChecked = settings.BackgroundMode,
                Margin = new Thickness(0, 8, 0, 4)
            };
            ui.Bind(backgroundMode, ContentControl.ContentProperty, UiLabel.AutoBackground);
            AutomationProperties.SetAutomationId(backgroundMode, "BackgroundMode");
            backgroundMode.Checked += delegate { overlay.SetBackgroundMode(true); };
            backgroundMode.Unchecked += delegate { overlay.SetBackgroundMode(false); };
            general.Children.Add(backgroundMode);

            var text = Section(stack, UiLabel.Captions);
            var fonts = new ComboBox
            {
                ItemsSource = Fonts.SystemFontFamilies.Select(font => font.Source).Distinct().OrderBy(name => name),
                SelectedItem = settings.FontName,
                MaxDropDownHeight = 285,
                MinHeight = 28
            };
            AutomationProperties.SetAutomationId(fonts, "FontName");
            fonts.SelectionChanged += delegate
            {
                if (fonts.SelectedItem == null)
                    return;
                settings.FontName = (string)fonts.SelectedItem;
                overlay.ApplyAppearance();
            };
            AddRow(text, UiLabel.FontFamily, fonts);
            fontSizeSlider = AddSlider(text, UiLabel.FontSize, "FontSize", OverlaySettings.MinFontSize,
                OverlaySettings.MaxFontSize, settings.FontSize, "", value => settings.FontSize = value);
            AddColor(text, UiLabel.TextColor, "FontColor", settings.FontColor, value => settings.FontColor = value,
                UiLabel.PickTextColor, UiLabel.TextColorHex);
            AddSlider(text, UiLabel.TextOpacity, "FontOpacity", 0, 100, settings.FontOpacity, "%", value => settings.FontOpacity = value);

            var surface = Section(stack, UiLabel.WindowAppearance);
            AddColor(surface, UiLabel.BackgroundColor, "BackgroundColor", settings.BackgroundColor, value => settings.BackgroundColor = value,
                UiLabel.PickBackgroundColor, UiLabel.BackgroundColorHex);
            AddSlider(surface, UiLabel.BackgroundOpacity, "BackgroundOpacity", 0, 100, settings.BackgroundOpacity, "%",
                value => settings.BackgroundOpacity = value);
            widthField = AddDimension(surface, UiLabel.Width, "WindowWidth", false);
            heightField = AddDimension(surface, UiLabel.Height, "WindowHeight", true);
            SyncWindowSize();
        }

        private static Brush Brush(string color)
        {
            return new SolidColorBrush(OverlaySettings.ParseColor(color));
        }

        private StackPanel Section(Panel page, UiLabel heading)
        {
            var card = new StackPanel();
            var label = new TextBlock { FontSize = 14, FontWeight = FontWeights.SemiBold };
            ui.Bind(label, TextBlock.TextProperty, heading);
            card.Children.Add(label);
            page.Children.Add(new Border
            {
                Background = Brushes.White, BorderBrush = Brush("#DDE3ED"), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8), Padding = new Thickness(13, 10, 13, 10),
                Margin = new Thickness(0, 0, 0, 9), Child = card
            });
            return card;
        }

        private void AddRow(Panel section, UiLabel label, Control input)
        {
            var row = new Grid { Margin = new Thickness(0, 4, 0, 0), MinHeight = 27 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(142) });
            row.ColumnDefinitions.Add(new ColumnDefinition());
            var heading = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            ui.Bind(heading, TextBlock.TextProperty, label);
            row.Children.Add(heading);
            Grid.SetColumn(input, 1);
            row.Children.Add(input);
            ui.Bind(input, AutomationProperties.NameProperty, label);
            section.Children.Add(row);
        }

        private Slider AddSlider(Panel section, UiLabel label, string id, int min, int max, int value, string unit,
            Action<int> assign)
        {
            var strip = new DockPanel();
            var number = new TextBlock
            {
                Width = 43, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
                Text = value + unit
            };
            DockPanel.SetDock(number, Dock.Right);
            strip.Children.Add(number);
            var slider = new Slider
            {
                Minimum = min, Maximum = max, Value = value, IsSnapToTickEnabled = true,
                TickFrequency = 1, SmallChange = 1, LargeChange = 5, VerticalAlignment = VerticalAlignment.Center
            };
            AutomationProperties.SetAutomationId(slider, id);
            ui.Bind(slider, AutomationProperties.NameProperty, label);
            slider.ValueChanged += delegate
            {
                int selected = (int)slider.Value;
                number.Text = selected + unit;
                assign(selected);
                overlay.ApplyAppearance();
            };
            strip.Children.Add(slider);
            AddRow(section, label, new ContentControl { Content = strip, HorizontalContentAlignment = HorizontalAlignment.Stretch });
            return slider;
        }

        private void AddColor(Panel section, UiLabel label, string id, string value, Action<string> assign,
            UiLabel pickerName, UiLabel hexName)
        {
            var strip = new StackPanel { Orientation = Orientation.Horizontal };
            var sample = new Border { Background = Brush(value), Width = 18, Height = 13, CornerRadius = new CornerRadius(2) };
            var pick = new Button { Content = sample, Width = 38, Height = 25, Margin = new Thickness(0, 0, 8, 0) };
            ui.Bind(pick, AutomationProperties.NameProperty, pickerName);
            ui.Bind(pick, ToolTipProperty, pickerName);
            var input = new TextBox { Text = value, Width = 91, MaxLength = 7, VerticalContentAlignment = VerticalAlignment.Center };
            ui.Bind(input, AutomationProperties.NameProperty, hexName);
            AutomationProperties.SetAutomationId(input, id);
            var normalBorder = input.BorderBrush;
            input.TextChanged += delegate
            {
                string color = OverlaySettings.NormalizeColor(input.Text);
                input.BorderBrush = color == null ? Brush("#C13330") : normalBorder;
                if (color == null)
                    return;
                value = color;
                sample.Background = Brush(color);
                assign(color);
                overlay.ApplyAppearance();
            };
            input.LostKeyboardFocus += delegate { input.Text = value; };
            pick.Click += delegate
            {
                Color color = OverlaySettings.ParseColor(value);
                using (var dialog = new Forms.ColorDialog { FullOpen = true, Color = System.Drawing.Color.FromArgb(color.R, color.G, color.B) })
                {
                    if (dialog.ShowDialog(new PickerOwner(new WindowInteropHelper(this).Handle)) == Forms.DialogResult.OK)
                        input.Text = string.Format("#{0:X2}{1:X2}{2:X2}", dialog.Color.R, dialog.Color.G, dialog.Color.B);
                }
            };
            strip.Children.Add(pick);
            strip.Children.Add(input);
            AddRow(section, label, new ContentControl { Content = strip });
        }

        private TextBox AddDimension(Panel section, UiLabel label, string id, bool isHeight)
        {
            var entry = new TextBox
            {
                Width = 91, MaxLength = 5, HorizontalAlignment = HorizontalAlignment.Left,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            AutomationProperties.SetAutomationId(entry, id);
            Action commit = delegate
            {
                int size;
                if (int.TryParse(entry.Text, out size))
                    overlay.SetWindowSize(isHeight ? overlay.Width : size, isHeight ? size : overlay.Height);
                entry.Text = Dimension(isHeight ? overlay.Height : overlay.Width);
            };
            entry.LostKeyboardFocus += delegate { commit(); };
            entry.KeyDown += (sender, args) =>
            {
                if (args.Key != Key.Enter)
                    return;
                commit();
                args.Handled = true;
            };
            AddRow(section, label, entry);
            return entry;
        }

        private static string Dimension(double value)
        {
            return Math.Round(value).ToString(CultureInfo.InvariantCulture);
        }

        internal void SyncWindowSize()
        {
            if (!widthField.IsKeyboardFocusWithin)
                widthField.Text = Dimension(overlay.Width);
            if (!heightField.IsKeyboardFocusWithin)
                heightField.Text = Dimension(overlay.Height);
        }

        internal void SyncFontSize()
        {
            fontSizeSlider.Value = settings.FontSize;
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!overlay.SaveSettings())
            {
                saveStatus.Visibility = Visibility.Visible;
                e.Cancel = true;
            }
            base.OnClosing(e);
        }

        private sealed class PickerOwner : Forms.IWin32Window
        {
            internal PickerOwner(IntPtr handle) { Handle = handle; }
            public IntPtr Handle { get; private set; }
        }
    }
}
