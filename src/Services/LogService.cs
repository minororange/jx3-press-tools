namespace AutoKeyPresser.Services;

/// <summary>
/// 运行时日志服务 - 记录按键操作的详细过程用于调试
/// </summary>
public static class LogService
{
    private static readonly List<string> _logs = new();
    private const int MaxLogs = 100;
    private static object _lock = new();

    /// <summary>
    /// 新日志事件（UI 可订阅此事件更新界面）
    /// </summary>
    public static event Action<string>? NewLog;

    public static void Info(string message)
    {
        var log = $"[{DateTime.Now:HH:mm:ss.fff}] [INFO] {message}";
        AddLog(log);
    }

    public static void Warn(string message)
    {
        var log = $"[{DateTime.Now:HH:mm:ss.fff}] [WARN] {message}";
        AddLog(log);
    }

    public static void Error(string message)
    {
        var log = $"[{DateTime.Now:HH:mm:ss.fff}] [ERROR] {message}";
        AddLog(log);
    }

    public static void Debug(string message)
    {
        var log = $"[{DateTime.Now:HH:mm:ss.fff}] [DEBUG] {message}";
        AddLog(log);
    }

    private static void AddLog(string log)
    {
        lock (_lock)
        {
            _logs.Add(log);
            if (_logs.Count > MaxLogs)
            {
                _logs.RemoveAt(0);
            }
        }
        
        try { NewLog?.Invoke(log); } catch { }
    }

    /// <summary>
    /// 获取所有日志
    /// </summary>
    public static List<string> GetAll()
    {
        lock (_lock)
        {
            return _logs.ToList();
        }
    }

    /// <summary>
    /// 清空日志
    /// </summary>
    public static void Clear()
    {
        lock (_lock)
        {
            _logs.Clear();
        }
    }
}
