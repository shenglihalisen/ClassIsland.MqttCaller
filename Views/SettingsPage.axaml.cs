using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;
using ClassIsland.Core.Controls;
using ClassIsland.Core.Enums.SettingsWindow;
using ClassIsland.MqttCaller.Models;
using ClassIsland.MqttCaller.Services;
using ClassIsland.Shared.Helpers;
using System.IO;

namespace ClassIsland.MqttCaller.Views;

[SettingsPageInfo("classisland.mqttcaller.settings", "MQTT 喊人",
    SettingsPageCategory.External)]
public partial class SettingsPage : SettingsPageBase
{
    private readonly PluginSettings _settings;
    private readonly MqttCallService _mqtt;
    private readonly string _configFolder;

    public SettingsPage(PluginSettings settings, MqttCallService mqtt, PluginContext context)
    {
        _settings = settings;
        _mqtt = mqtt;
        _configFolder = context.ConfigFolder;
        InitializeComponent();

        BrokerBox.Text = _settings.Broker;
        PortBox.Value = _settings.Port;
        TlsCheck.IsChecked = _settings.UseTls;
        UserBox.Text = _settings.User;
        PasswordBox.Text = _settings.Password;
        ProjectBox.Text = _settings.Project;
        TopicBox.Text = _settings.Topic;
        SpeechCheck.IsChecked = _settings.SpeechEnabled;
        RepeatBox.Value = _settings.DefaultRepeat;
        DisplaySecondsBox.Value = _settings.DisplaySeconds;
        OpacityBox.Value = (decimal)_settings.Opacity;
        CornerRadiusBox.Value = _settings.CornerRadius;
        AckCheck.IsChecked = _settings.AckEnabled;
        AckTopicBox.Text = _settings.AckTopic;
        UpdateFullTopicHint();
        UpdateStatus();

        TopicBox.TextChanged += (_, _) => UpdateFullTopicHint();
        if (AckTopicBox is not null)
            AckTopicBox.TextChanged += (_, _) => UpdateFullTopicHint();
        UserBox.TextChanged += (_, _) => UpdateFullTopicHint();
        ProjectBox.TextChanged += (_, _) => UpdateFullTopicHint();
        _mqtt.StatusChanged += (_, _) => Dispatcher.UIThread.Post(UpdateStatus);
    }

    private void UpdateFullTopicHint()
    {
        var user = UserBox.Text?.Trim() ?? "";
        var project = ProjectBox.Text?.Trim() ?? "";
        var topic = TopicBox.Text?.Trim() ?? "";
        FullTopicHint.Text = !string.IsNullOrWhiteSpace(user) && !string.IsNullOrWhiteSpace(project)
            ? $"完整主题：{user}/{project}/{topic}"
            : $"完整主题：{topic}（填写账号和项目名后自动拼接）";

        if (AckHint is not null)
        {
            var callTopic = !string.IsNullOrWhiteSpace(user) && !string.IsNullOrWhiteSpace(project)
                ? $"{user}/{project}/{topic}"
                : topic;
            var ack = AckTopicBox?.Text?.Trim() ?? "";
            AckHint.Text = $"回执将发布到：{(ack.Length > 0 ? ack : callTopic + "_ack")}";
        }
    }

    private void UpdateStatus() => StatusText.Text = _mqtt.Status;

    private void SaveButton_OnClick(object? sender, RoutedEventArgs e)
    {
        _settings.Broker = BrokerBox.Text?.Trim() ?? "mixio.mixly.cn";
        _settings.Port = (int)(PortBox.Value ?? 1883);
        _settings.UseTls = TlsCheck.IsChecked ?? false;
        _settings.User = UserBox.Text?.Trim() ?? "";
        _settings.Password = PasswordBox.Text ?? "";
        _settings.Project = ProjectBox.Text?.Trim() ?? "";
        _settings.Topic = TopicBox.Text?.Trim() ?? "call";
        _settings.SpeechEnabled = SpeechCheck.IsChecked ?? true;
        _settings.DefaultRepeat = Math.Clamp((int)(RepeatBox.Value ?? 1), 1, 10);
        _settings.DisplaySeconds = Math.Clamp((int)(DisplaySecondsBox.Value ?? 15), 3, 300);
        _settings.Opacity = Math.Clamp((double)(OpacityBox.Value ?? 1m), 0.3, 1.0);
        _settings.CornerRadius = Math.Clamp((int)(CornerRadiusBox.Value ?? 18), 0, 32);
        _settings.AckEnabled = AckCheck.IsChecked ?? true;
        _settings.AckTopic = AckTopicBox.Text?.Trim() ?? "";

        var path = Path.Combine(_configFolder, "Settings.json");
        ConfigureFileHelper.SaveConfig(path, _settings);
        _ = CommonTaskDialogs.ShowDialog("MQTT 喊人", "设置已保存，正在重连 MQTT…");

        _ = _mqtt.RestartAsync();
    }
}
