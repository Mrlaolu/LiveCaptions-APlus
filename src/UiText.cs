using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;

namespace LiveCaptionsOverlay
{
    internal enum UiLabel
    {
        AppTitle, OpenCaptionService, ShowServiceWindow, HideServiceWindow, Settings, SmallerText, LargerText, CloseOverlay,
        Copy, SelectAll,
        FindingCaptions, NoCaptionSource, WaitingForSpeech, FinishServiceSetup,
        StartupTitle, StartupExplanation, StartService, StartServicePending, StartServiceFailed, StartServiceTimedOut, OpenWindowsCaptionSettings, Later,
        SettingsTitle, Done, General, Language, AutoBackground, Captions, FontFamily, FontSize, TextColor, TextOpacity,
        WindowAppearance, BackgroundColor, BackgroundOpacity, Width, Height, PickTextColor, PickBackgroundColor,
        TextColorHex, BackgroundColorHex, SaveFailed
    }

    internal sealed class UiText : INotifyPropertyChanged
    {
        internal const string English = "en";
        internal const string Chinese = "zh-CN";
        private string language;

        internal UiText(string language)
        {
            this.language = language;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        internal void SelectLanguage(string value)
        {
            if (value == language)
                return;
            language = value;
            var changed = PropertyChanged;
            if (changed != null)
                changed(this, new PropertyChangedEventArgs(Binding.IndexerName));
        }

        public string this[string key]
        {
            get { return Get((UiLabel)Enum.Parse(typeof(UiLabel), key)); }
        }

        internal void Bind(DependencyObject element, DependencyProperty property, UiLabel label)
        {
            BindingOperations.SetBinding(element, property, new Binding("[" + label + "]") { Source = this });
        }

        internal string Get(UiLabel label)
        {
            bool chinese = language == Chinese;
            switch (label)
            {
                case UiLabel.AppTitle: return chinese ? "实时字幕 A+" : "Live Captions A+";
                case UiLabel.OpenCaptionService: return chinese ? "打开实时字幕服务" : "Open Live Captions service";
                case UiLabel.ShowServiceWindow: return chinese ? "显示服务窗口" : "Show service window";
                case UiLabel.HideServiceWindow: return chinese ? "收起服务窗口" : "Hide service window";
                case UiLabel.Settings: return chinese ? "设置" : "Settings";
                case UiLabel.SmallerText: return chinese ? "缩小字号" : "Decrease font size";
                case UiLabel.LargerText: return chinese ? "放大字号" : "Increase font size";
                case UiLabel.CloseOverlay: return chinese ? "关闭浮窗" : "Close overlay";
                case UiLabel.Copy: return chinese ? "复制" : "Copy";
                case UiLabel.SelectAll: return chinese ? "全选" : "Select all";
                case UiLabel.FindingCaptions: return chinese ? "正在查找实时字幕服务…" : "Looking for the Live Captions service…";
                case UiLabel.NoCaptionSource:
                    return chinese ? "打开实时字幕服务后，这里会显示识别结果。" : "Start the Live Captions service to show its captions here.";
                case UiLabel.WaitingForSpeech: return chinese ? "正在等待识别结果…" : "Waiting for speech…";
                case UiLabel.FinishServiceSetup:
                    return chinese ? "请在实时字幕服务窗口完成首次设置。" : "Finish setup in the Live Captions service window.";
                case UiLabel.StartupTitle: return chinese ? "实时字幕服务未启动" : "Live Captions service is off";
                case UiLabel.StartupExplanation:
                    return chinese ? "浮窗需要实时字幕服务才能显示识别结果。服务就绪后会自动收起窗口。"
                        : "The overlay reads captions from the Windows Live Captions service. Its window will be hidden once it’s ready.";
                case UiLabel.StartService: return chinese ? "一键启动" : "Start service";
                case UiLabel.StartServicePending: return chinese ? "正在启动实时字幕服务…" : "Starting the Live Captions service…";
                case UiLabel.StartServiceFailed:
                    return chinese ? "未检测到实时字幕服务。可以重试，或按 Win + Ctrl + L 启动。"
                        : "The Live Captions service didn’t open. Try again or press Win + Ctrl + L.";
                case UiLabel.StartServiceTimedOut:
                    return chinese ? "Windows 实时字幕仍未打开窗口。可以打开 Windows 字幕设置检查，或稍后重试。"
                        : "Windows Live Captions hasn’t opened a window. Check Windows caption settings or try again.";
                case UiLabel.OpenWindowsCaptionSettings: return chinese ? "Windows 字幕设置" : "Windows caption settings";
                case UiLabel.Later: return chinese ? "稍后" : "Later";
                case UiLabel.SettingsTitle: return chinese ? "实时字幕 A+ 设置" : "Live Captions A+ Settings";
                case UiLabel.Done: return chinese ? "完成" : "Done";
                case UiLabel.General: return chinese ? "常规" : "General";
                case UiLabel.Language: return chinese ? "界面语言" : "Interface language";
                case UiLabel.AutoBackground:
                    return chinese ? "自动收起实时字幕服务窗口" : "Automatically hide the Live Captions service window";
                case UiLabel.Captions: return chinese ? "字幕" : "Captions";
                case UiLabel.FontFamily: return chinese ? "字体" : "Font";
                case UiLabel.FontSize: return chinese ? "字号" : "Font size";
                case UiLabel.TextColor: return chinese ? "文字颜色" : "Text color";
                case UiLabel.TextOpacity: return chinese ? "文字不透明度" : "Text opacity";
                case UiLabel.WindowAppearance: return chinese ? "浮窗背景与尺寸" : "Window background and size";
                case UiLabel.BackgroundColor: return chinese ? "背景颜色" : "Background color";
                case UiLabel.BackgroundOpacity: return chinese ? "背景不透明度" : "Background opacity";
                case UiLabel.Width: return chinese ? "宽度" : "Width";
                case UiLabel.Height: return chinese ? "高度" : "Height";
                case UiLabel.PickTextColor: return chinese ? "选择文字颜色" : "Choose text color";
                case UiLabel.PickBackgroundColor: return chinese ? "选择背景颜色" : "Choose background color";
                case UiLabel.TextColorHex: return chinese ? "文字颜色十六进制值" : "Text color hex value";
                case UiLabel.BackgroundColorHex: return chinese ? "背景颜色十六进制值" : "Background color hex value";
                case UiLabel.SaveFailed: return chinese ? "无法保存设置。" : "Couldn't save the settings.";
                default: throw new ArgumentOutOfRangeException("label");
            }
        }
    }
}
