using System.Speech.Synthesis;

namespace AutoKeyPresser.Services;

/// <summary>
/// TTS 语音服务
/// </summary>
public class TtsService : IDisposable
{
    private readonly SpeechSynthesizer _synth;
    private bool _disposed;

    public TtsService()
    {
        _synth = new SpeechSynthesizer();
        // 设置中文语音
        try
        {
            var voice = _synth.GetInstalledVoices()
                .FirstOrDefault(v => v.VoiceInfo.Culture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase));
            if (voice != null)
            {
                _synth.SelectVoice(voice.VoiceInfo.Name);
            }
        }
        catch
        {
            // 使用默认语音
        }
        
        _synth.Rate = 0; // 正常语速
        _synth.Volume = 100;
    }

    /// <summary>
    /// 语音播报
    /// </summary>
    public void Speak(string text)
    {
        if (_disposed)
            return;

        try
        {
            // 使用异步播报避免阻塞
            _synth.SpeakAsyncCancelAll();
            _synth.SpeakAsync(text);
        }
        catch
        {
            // 忽略语音异常
        }
    }

    /// <summary>
    /// 播报开启状态
    /// </summary>
    public void SpeakEnabled() => Speak("自动按键已开启");

    /// <summary>
    /// 播报关闭状态
    /// </summary>
    public void SpeakDisabled() => Speak("自动按键已关闭");

    public void Dispose()
    {
        if (!_disposed)
        {
            _synth?.Dispose();
            _disposed = true;
        }
    }
}
