using System.Speech.Synthesis;
using Microsoft.Extensions.Logging;

namespace ClassIsland.MqttCaller.Services;

/// <summary>
/// speaks a message N times using Windows SAPI, with an accurate completion
/// callback. ClassIsland's own ISpeechService has no completion event, so we
/// use SAPI directly to guarantee "auto-close after speech finishes".
/// </summary>
public class CallSpeechService : IDisposable
{
    private readonly ILogger<CallSpeechService> _logger;
    private readonly SpeechSynthesizer _synth;
    private int _remaining;
    private string _currentText = "";
    private Action? _onAllDone;

    public CallSpeechService(ILogger<CallSpeechService> logger)
    {
        _logger = logger;
        _synth = new SpeechSynthesizer();
        _synth.SetOutputToDefaultAudioDevice();
        _synth.SpeakCompleted += OnSpeakCompleted;
    }

    /// <summary>
    /// Speak text <paramref name="times"/> times, then invoke <paramref name="onDone"/>.
    /// </summary>
    public void Speak(string text, int times, Action? onDone)
    {
        if (string.IsNullOrWhiteSpace(text) || times <= 0)
        {
            onDone?.Invoke();
            return;
        }

        Cancel();
        _currentText = text;
        _remaining = times;
        _onAllDone = onDone;
        _synth.SpeakAsync(text);
        _logger.LogInformation("[MqttCaller] Speaking x{Times}: {Text}", times, text);
    }

    private void OnSpeakCompleted(object? sender, SpeakCompletedEventArgs e)
    {
        if (_remaining <= 0) return;
        _remaining--;
        if (_remaining > 0)
        {
            _synth.SpeakAsync(_currentText);
        }
        else
        {
            var done = _onAllDone;
            _onAllDone = null;
            done?.Invoke();
        }
    }

    /// <summary>
    /// Cancel any pending speech.
    /// </summary>
    public void Cancel()
    {
        _remaining = 0;
        _onAllDone = null;
        _synth.SpeakAsyncCancelAll();
    }

    public void SetVolume(int volume) => _synth.Volume = Math.Clamp(volume, 0, 100);

    public void Dispose()
    {
        Cancel();
        _synth.SpeakCompleted -= OnSpeakCompleted;
        _synth.Dispose();
    }
}
