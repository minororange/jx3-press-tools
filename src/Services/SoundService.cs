using System.Media;

namespace AutoKeyPresser.Services;

/// <summary>
/// WAV 铃声播放服务 - 支持内置默认音和自定义铃声
/// </summary>
public static class SoundService
{
    private static readonly string AssetsDir = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory, "Assets");

    private static readonly string DefaultSoundOn = Path.Combine(AssetsDir, "sound_on.wav");
    private static readonly string DefaultSoundOff = Path.Combine(AssetsDir, "sound_off.wav");

    /// <summary>
    /// 播放开启提示音
    /// </summary>
    public static void PlayOn(string? customPath = null)
    {
        PlaySound(customPath ?? DefaultSoundOn);
    }

    /// <summary>
    /// 播放关闭提示音
    /// </summary>
    public static void PlayOff(string? customPath = null)
    {
        PlaySound(customPath ?? DefaultSoundOff);
    }

    /// <summary>
    /// 播放指定路径的 WAV 文件（异步不阻塞）
    /// </summary>
    private static void PlaySound(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return;

        if (!File.Exists(filePath))
        {
            LogService.Warn($"铃声文件不存在: {filePath}");
            return;
        }

        try
        {
            // 使用异步播放避免阻塞主线程
            using var player = new SoundPlayer(filePath);
            player.Play();
        }
        catch (Exception ex)
        {
            LogService.Error($"播放铃声失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 检查文件是否为有效的 WAV 格式
    /// </summary>
    public static bool IsValidWav(string filePath)
    {
        if (!File.Exists(filePath) || !filePath.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
            return false;

        try
        {
            // 检查 WAV 文件头 RIFF 标识
            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            byte[] header = new byte[12];
            return fs.Read(header, 0, 12) == 12
                   && header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                   && header[8] == 'W' && header[9] == 'A' && header[10] == 'V' && header[11] == 'E';
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 获取默认开启铃声路径
    /// </summary>
    public static string GetDefaultSoundOnPath() => DefaultSoundOn;

    /// <summary>
    /// 获取默认关闭铃声路径
    /// </summary>
    public static string GetDefaultSoundOffPath() => DefaultSoundOff;
}
