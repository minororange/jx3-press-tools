using System.Text.Json;
using AutoKeyPresser.Models;

namespace AutoKeyPresser.Services;

/// <summary>
/// 配置持久化服务 - JSON 文件保存/加载用户设置
/// </summary>
public static class ConfigService
{
    private static readonly string ConfigPath = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory, "config.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// 从文件加载配置，如果不存在则返回默认配置
    /// </summary>
    public static KeyConfig Load()
    {
        if (!File.Exists(ConfigPath))
        {
            LogService.Info($"配置文件不存在: {ConfigPath}，使用默认配置");
            return new KeyConfig();
        }

        try
        {
            var json = File.ReadAllText(ConfigPath);
            var config = JsonSerializer.Deserialize<KeyConfig>(json, JsonOptions);

            if (config == null)
            {
                LogService.Warn("配置文件解析失败，使用默认配置");
                return new KeyConfig();
            }

            LogService.Info($"已加载配置文件");
            return config;
        }
        catch (Exception ex)
        {
            LogService.Error($"读取配置失败: {ex.Message}");
            return new KeyConfig();
        }
    }

    /// <summary>
    /// 保存配置到文件
    /// </summary>
    public static bool Save(KeyConfig config)
    {
        try
        {
            var json = JsonSerializer.Serialize(config, JsonOptions);
            File.WriteAllText(ConfigPath, json);
            LogService.Debug($"配置已保存到: {ConfigPath}");
            return true;
        }
        catch (Exception ex)
        {
            LogService.Error($"保存配置失败: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 获取配置文件的完整路径
    /// </summary>
    public static string GetConfigPath() => ConfigPath;
}
