using AutoKeyPresser.Core;
using AutoKeyPresser.Models;
using AutoKeyPresser.Services;

namespace AutoKeyPresser.Services;

/// <summary>
/// 自动按键主服务 - 协调所有核心模块
/// </summary>
public class AutoPressService : IDisposable
{
    private readonly HighPrecisionTimer _timer = new();
    private readonly GlobalHotkey? _hotkey;
    private KeyConfig _config;
    private bool _isRunning;
    private bool _disposed;
    private DateTime _lastPressTime = DateTime.MinValue;
    private object _lock = new();

    /// <summary>
    /// 状态变化事件
    /// </summary>
    public event Action<bool>? StateChanged;

    /// <summary>
    /// 当前是否正在运行
    /// </summary>
    public bool IsRunning => _isRunning;

    public AutoPressService(GlobalHotkey? hotkey, KeyConfig config)
    {
        _hotkey = hotkey;
        _config = config;
        _hotkey?.AddListener(Toggle);
        LogService.Info("AutoPressService 初始化完成");
    }

    /// <summary>
    /// 更新配置
    /// </summary>
    public void UpdateConfig(KeyConfig config)
    {
        lock (_lock)
        {
            _config = config;
            
            if (_isRunning && _timer.IsRunning)
            {
                _timer.Interval = (uint)_config.IntervalMs;
            }
        }
    }

    /// <summary>
    /// 切换开关状态
    /// </summary>
    public void Toggle()
    {
        lock (_lock)
        {
            if (_isRunning)
            {
                StopInternal();
            }
            else
            {
                StartInternal();
            }
        }
    }

    /// <summary>
    /// 强制停止
    /// </summary>
    public void Stop()
    {
        lock (_lock)
        {
            StopInternal();
        }
    }

    private void StartInternal()
    {
        _isRunning = true;
        _tickCount = 0;
        _sendFailCount = 0;
        _windowChangedLogged = false;
        _autoTrackBound = false;   // 延迟绑定标志
        _lastPressTime = DateTime.Now;
        _timer.Interval = (uint)_config.IntervalMs;

        LogService.Info($"启动自动按键 | 类型={_config.KeyType} 键位={_config.DisplayName}(0x{_config.VirtualKeyCode:X2}) 间隔={_config.IntervalMs}ms 热键={_config.HotkeyDisplay}");
        
        if (_config.RestrictToTargetWindow)
        {
            // 手动指定模式：立即生效
            LogService.Info($"[手动指定] 目标进程: {_config.TargetProcessName ?? "未设置"}");
            WindowMonitor.StopAutoTracking();
            _autoTrackBound = true; // 非跟踪模式视为已绑定
        }
        else
        {
            // 自动跟踪模式：延迟绑定（等窗口最小化后再捕获前台窗口）
            WindowMonitor.StopAutoTracking();
            LogService.Info("[自动跟踪] 延迟绑定模式 - 等待窗口稳定后自动检测目标");
        }
        
        try
        {
            _timer.Start(OnTimerTick);
            LogService.Debug("定时器已启动，等待目标窗口...");
        }
        catch (Exception ex)
        {
            LogService.Error($"定时器启动失败: {ex.Message}");
            _isRunning = false;
            return;
        }
        
        StateChanged?.Invoke(true);
    }

    private void StopInternal()
    {
        _isRunning = false;
        _timer.Stop();
        WindowMonitor.StopAutoTracking();
        LogService.Info("已停止自动按键");
        StateChanged?.Invoke(false);
    }

    private int _tickCount;
    private int _sendFailCount;
    private bool _windowChangedLogged;
    private bool _autoTrackBound;       // 自动跟踪是否已完成首次绑定
    private const int BIND_DELAY_TICKS = 3; // 延迟3个tick（约300ms）再绑定，等窗口最小化完成

    private void OnTimerTick()
    {
        _tickCount++;
        
        // 每 50 次输出一次调试日志（避免日志过多）
        var shouldLogDebug = _tickCount % 50 == 1;

        // ===== 自动跟踪模式：延迟绑定 =====
        if (!_config.RestrictToTargetWindow && !_autoTrackBound)
        {
            if (_tickCount <= BIND_DELAY_TICKS)
            {
                // 前几个 tick 等待窗口最小化完成
                if (_tickCount == 1)
                    LogService.Debug("等待窗口稳定后绑定目标...");
                return;
            }
            
            // 执行延迟绑定：此时前台窗口应该是用户的目标窗口（程序已最小化）
            var currentProcess = WindowMonitor.GetCurrentForegroundProcessName();
            var currentWnd = InputSimulator.GetForegroundWindowTitle();
            
            // 如果还是绑定到自己，说明最小化还没生效或用户没切走
            if (string.Equals(currentProcess, "AutoKeyPresser", StringComparison.OrdinalIgnoreCase))
            {
                LogService.Warn("[自动跟踪] 当前前台仍是本程序窗口，请在目标窗口中点击一下，将自动重新绑定");
                // 不标记为已绑定，下次 tick 继续尝试
                // 但不要无限等待，最多等20次
                if (_tickCount > BIND_DELAY_TICKS + 20)
                {
                    LogService.Error("[自动跟踪] 超时无法自动绑定！请使用热键停止后重新启动");
                    StopInternal();
                    return;
                }
                return;
            }
            
            // 绑定成功
            WindowMonitor.StartAutoTracking();
            WindowMonitor.UpdateTrackedProcess(currentProcess);
            _autoTrackBound = true;
            LogService.Info($"[自动跟踪] 已绑定到: {currentWnd} (进程: {currentProcess ?? "未知"})");
            LogService.Info("[自动跟踪] 切换到其他窗口时暂停，切回时自动恢复");
            return; // 本次 tick 只做绑定，不发按键
        }

        // 自动跟踪模式下的窗口变化检测
        if (!_config.RestrictToTargetWindow && WindowMonitor.IsAutoTrackingMode && _autoTrackBound)
        {
            var (changed, processName, windowTitle) = WindowMonitor.CheckForegroundChanged();
            
            if (changed && processName != null)
            {
                var trackedProcess = WindowMonitor.GetAutoTrackedProcess();
                var isMatch = string.Equals(processName, trackedProcess, StringComparison.OrdinalIgnoreCase);
                
                if (isMatch && _windowChangedLogged)
                {
                    // 切回目标窗口
                    LogService.Info($"[跟踪恢复] 切回目标: {windowTitle} → 恢复按键");
                    _windowChangedLogged = false;
                }
                else if (!isMatch && !_windowChangedLogged)
                {
                    // 切离目标窗口
                    LogService.Info($"[跟踪暂停] 切到其他窗口: {windowTitle} (进程: {processName})");
                    LogService.Info($"[跟踪暂停] 目标进程: {trackedProcess}");
                    _windowChangedLogged = true;
                }
            }
        }

        // 窗口限制检查
        if (!WindowMonitor.IsTargetProcessActive(_config.TargetProcessName, _config.RestrictToTargetWindow))
        {
            if (shouldLogDebug)
            {
                var currentProcess = WindowMonitor.GetCurrentForegroundProcessName();
                LogService.Debug($"定时器触发 #{_tickCount} | 跳过 - 前台窗口进程: {currentProcess ?? "未知"}");
            }
            return;
        }
        
        if (shouldLogDebug)
        {
            var fgWnd = InputSimulator.GetForegroundWindowTitle();
            LogService.Debug($"定时器触发 #{_tickCount} | 执行按键 | 前台窗口: {fgWnd}");
        }

        // 执行按键
        try
        {
            bool success;
            switch (_config.KeyType)
            {
                case KeyType.Keyboard:
                    success = InputSimulator.PressKey(_config.VirtualKeyCode);
                    break;
                case KeyType.MouseLeft:
                case KeyType.MouseRight:
                case KeyType.MouseMiddle:
                case KeyType.MouseX1:
                case KeyType.MouseX2:
                    InputSimulator.ClickMouse(_config.KeyType);
                    success = true;
                    break;
                default:
                    success = false;
                    break;
            }

            if (!success)
            {
                _sendFailCount++;
                if (_sendFailCount <= 3 || _sendFailCount % 50 == 0)
                    LogService.Warn($"SendInput 返回异常! 累计失败次数: {_sendFailCount} (可能需要以管理员身份运行)");
            }

            if (shouldLogDebug && success)
                LogService.Debug($"按键已发送 | 类型={_config.KeyType} 键位={_config.DisplayName}(0x{_config.VirtualKeyCode:X2})");
        }
        catch (Exception ex)
        {
            LogService.Error($"按键发送失败: {ex.Message}");
        }

        _lastPressTime = DateTime.Now;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            lock (_lock)
            {
                StopInternal();
            }
            _timer.Dispose();
            _disposed = true;
        }
    }
}
