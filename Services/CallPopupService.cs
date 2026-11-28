using Avalonia.Threading;
using ClassIsland.MqttCaller.Models;
using ClassIsland.MqttCaller.Views;

namespace ClassIsland.MqttCaller.Services;

/// <summary>
/// Coordinates popup display, speech, and auto-close.
/// A new call replaces the currently displayed one.
/// The popup shows a countdown bar and closes when it runs out;
/// when speech is enabled, the countdown starts after speech finishes.
/// </summary>
public class CallPopupService
{
    private readonly CallSpeechService _speech;
    private readonly PluginSettings _settings;
    private CallPopupWindow? _window;
    private CancellationTokenSource? _sessionCts;

    public CallPopupService(CallSpeechService speech, PluginSettings settings)
    {
        _speech = speech;
        _settings = settings;
    }

    /// <summary>
    /// Show a call popup. If repeat &gt; 0, speak the content that many times,
    /// then start the countdown. If speech is disabled, countdown starts at once.
    /// </summary>
    public void Show(CallMessage message, int repeat)
    {
        Dispatcher.UIThread.Post(() =>
        {
            // Dismiss previous popup + cancel its pending speech/close.
            _sessionCts?.Cancel();
            _speech.Cancel();
            _window?.Close();
            _window = null;

            var win = new CallPopupWindow(_settings);
            win.SetContent(message.Content);
            _window = win;
            win.Show();

            var cts = new CancellationTokenSource();
            _sessionCts = cts;

            var display = TimeSpan.FromSeconds(Math.Clamp(_settings.DisplaySeconds, 3, 300));
            var startCountdown = () =>
            {
                if (cts.IsCancellationRequested) return;
                win.StartCountdown(display, () => CloseWindow(win, cts));
            };

            if (repeat > 0)
            {
                _speech.Speak(message.Content, repeat, () =>
                    Dispatcher.UIThread.Post(startCountdown));
            }
            else
            {
                startCountdown();
            }
        });
    }

    private void CloseWindow(CallPopupWindow win, CancellationTokenSource cts)
    {
        if (cts.IsCancellationRequested) return;
        cts.Cancel();
        _speech.Cancel();
        win.Close();
        if (ReferenceEquals(_window, win))
            _window = null;
    }
}
