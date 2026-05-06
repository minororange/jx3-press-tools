using AutoKeyPresser.Core;

using System.Text.Json.Serialization;

namespace AutoKeyPresser.Models;

/// <summary>
/// 按键配置模型（支持 JSON 序列化持久化）
/// </summary>
public class KeyConfig
{
    /// <summary>
    /// 按键类型（键盘或鼠标）
    /// </summary>
    [JsonPropertyName("keyType")]
    public KeyType KeyType { get; set; } = KeyType.Keyboard;

    /// <summary>
    /// 虚拟键码（键盘按键时使用）
    /// </summary>
    [JsonPropertyName("virtualKeyCode")]
    public ushort VirtualKeyCode { get; set; }

    /// <summary>
    /// 按键显示名称
    /// </summary>
    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; } = "Space";

    /// <summary>
    /// 间隔时间（毫秒）
    /// </summary>
    [JsonPropertyName("intervalMs")]
    public int IntervalMs { get; set; } = 100;

    /// <summary>
    /// 开启/关闭热键组合键
    /// </summary>
    [JsonPropertyName("toggleHotkey")]
    public int ToggleHotkeyCode { get; set; } = 0x75; // F6

    /// <summary>
    /// 热键显示名称
    /// </summary>
    [JsonPropertyName("hotkeyDisplay")]
    public string HotkeyDisplay { get; set; } = "F6";

    /// <summary>
    /// 是否启用语音/铃声提示
    /// </summary>
    [JsonPropertyName("enableSoundPrompt")]
    public bool EnableVoicePrompt { get; set; } = true;

    /// <summary>
    /// 是否限制只在目标窗口生效
    /// </summary>
    [JsonPropertyName("restrictToTargetWindow")]
    public bool RestrictToTargetWindow { get; set; } = false;

    /// <summary>
    /// 目标进程名（如 "notepad"）
    /// </summary>
    [JsonPropertyName("targetProcessName")]
    public string? TargetProcessName { get; set; }

    /// <summary>
    /// 开启提示音路径（空=使用内置默认音）
    /// </summary>
    [JsonPropertyName("soundOnPath")]
    public string? SoundOnPath { get; set; }

    /// <summary>
    /// 关闭提示音路径（空=使用内置默认音）
    /// </summary>
    [JsonPropertyName("soundOffPath")]
    public string? SoundOffPath { get; set; }
}
