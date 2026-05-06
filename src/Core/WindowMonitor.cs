using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace AutoKeyPresser.Core;

/// <summary>
/// 窗口进程监视器 - 检测当前前台窗口是否为目标进程
/// </summary>
public static class WindowMonitor
{
    #region Win32 API 声明

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("kernel32.dll")]
    private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr hObject);

    [DllImport("psapi.dll")]
    private static extern uint GetModuleFileNameEx(IntPtr hProcess, IntPtr hModule, [Out] StringBuilder lpBaseName, uint nSize);

    private const uint PROCESS_QUERY_INFORMATION = 0x0400;
    private const uint PROCESS_VM_READ = 0x0010;

    #endregion

    #region 自动跟踪模式状态

    /// <summary>
    /// 自动跟踪模式下绑定的目标进程名
    /// </summary>
    private static string? _autoTrackedProcess;
    
    /// <summary>
    /// 上一次检测到的前台窗口句柄（用于检测变化）
    /// </summary>
    private static IntPtr _lastForegroundHwnd = IntPtr.Zero;

    /// <summary>
    /// 是否处于自动跟踪模式
    /// </summary>
    public static bool IsAutoTrackingMode { get; private set; }

    #endregion

    /// <summary>
    /// 获取当前前台窗口的进程名（不含路径）
    /// </summary>
    public static string? GetCurrentForegroundProcessName()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
            return null;

        if (GetWindowThreadProcessId(hwnd, out var processId) == 0)
            return null;

        if (processId == 0)
            return null;

        try
        {
            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 获取当前前台窗口标题
    /// </summary>
    public static string? GetCurrentForegroundWindowTitle()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return null;
        
        // 使用 Process 获取主窗口标题更可靠
        if (GetWindowThreadProcessId(hwnd, out var processId) != 0 && processId > 0)
        {
            try
            {
                using var process = Process.GetProcessById((int)processId);
                if (!string.IsNullOrEmpty(process.MainWindowTitle))
                    return process.MainWindowTitle;
            }
            catch { }
        }
        return "(无标题)";
    }

    /// <summary>
    /// 启用自动跟踪模式 - 绑定到启动时的前台窗口进程
    /// </summary>
    public static void StartAutoTracking()
    {
        IsAutoTrackingMode = true;
        _autoTrackedProcess = GetCurrentForegroundProcessName();
        _lastForegroundHwnd = GetForegroundWindow();
    }

    /// <summary>
    /// 停止自动跟踪模式
    /// </summary>
    public static void StopAutoTracking()
    {
        IsAutoTrackingMode = false;
        _autoTrackedProcess = null;
        _lastForegroundHwnd = IntPtr.Zero;
    }

    /// <summary>
    /// 检查前台窗口是否发生变化
    /// </summary>
    /// <returns>变化信息：(是否变化, 当前进程名, 当前窗口标题)</returns>
    public static (bool Changed, string? ProcessName, string? WindowTitle) CheckForegroundChanged()
    {
        var currentHwnd = GetForegroundWindow();
        var currentProcess = GetCurrentForegroundProcessName();
        var currentTitle = GetCurrentForegroundWindowTitle();
        
        var changed = (currentHwnd != _lastForegroundHwnd);
        _lastForegroundHwnd = currentHwnd;
        
        return (changed, currentProcess, currentTitle);
    }

    /// <summary>
    /// 获取当前自动跟踪的目标进程名
    /// </summary>
    public static string? GetAutoTrackedProcess() => _autoTrackedProcess;

    /// <summary>
    /// 手动更新跟踪的目标进程（用于窗口变化时重新绑定）
    /// </summary>
    public static void UpdateTrackedProcess(string? processName)
    {
        _autoTrackedProcess = processName;
    }

    /// <summary>
    /// 检查当前前台窗口是否匹配目标进程
    /// </summary>
    /// <param name="targetProcessName">目标进程名（如 "notepad"），不区分大小写</param>
    /// <param name="restrictToTarget">是否限制只在目标进程中生效</param>
    /// <returns>如果不需要限制或当前窗口匹配则返回 true</returns>
    public static bool IsTargetProcessActive(string? targetProcessName, bool restrictToTarget)
    {
        // 不限制模式 → 检查自动跟踪的进程
        if (!restrictToTarget)
        {
            // 如果在自动跟踪模式，检查当前前台窗口是否是跟踪的进程
            if (IsAutoTrackingMode && !string.IsNullOrEmpty(_autoTrackedProcess))
            {
                var currentProcess = GetCurrentForegroundProcessName();
                if (currentProcess == null)
                    return false;
                return string.Equals(currentProcess, _autoTrackedProcess, StringComparison.OrdinalIgnoreCase);
            }
            // 未启用自动跟踪，允许所有窗口
            return true;
        }

        // 手动指定模式 → 匹配指定的目标进程
        if (string.IsNullOrWhiteSpace(targetProcessName))
            return true;

        var targetProcess = GetCurrentForegroundProcessName();
        if (targetProcess == null)
            return false;

        return string.Equals(targetProcess, targetProcessName, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 获取所有可见窗口的进程名列表（用于下拉选择）
    /// </summary>
    public static List<string> GetRunningProcessNames()
    {
        return Process.GetProcesses()
            .Where(p => !string.IsNullOrEmpty(p.MainWindowTitle))
            .Select(p => p.ProcessName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(n => n)
            .ToList();
    }
}
