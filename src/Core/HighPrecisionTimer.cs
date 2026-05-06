using System.Runtime.InteropServices;

namespace AutoKeyPresser.Core;

/// <summary>
/// 高精度定时器 - 使用多媒体定时器 (timeSetEvent)
/// 精度可达 1ms，远优于 System.Timers.Timer (~15ms)
/// </summary>
public sealed class HighPrecisionTimer : IDisposable
{
    #region Win32 API 声明

    [DllImport("winmm.dll")]
    private static extern uint timeSetEvent(
        uint uDelay,
        uint uResolution,
        TimerCallback fpCallback,
        IntPtr dwUser,
        uint fuEvent);

    [DllImport("winmm.dll")]
    private static extern uint timeKillEvent(uint uTimerID);

    [DllImport("winmm.dll")]
    private static extern uint timeBeginPeriod(uint uPeriod);

    [DllImport("winmm.dll")]
    private static extern uint timeEndPeriod(uint uPeriod);

    private delegate void TimerCallback(uint uTimerID, uint uMsg, IntPtr dwUser, IntPtr dw1, IntPtr dw2);

    private const uint TIME_ONESHOT = 0x0000;
    private const uint TIME_PERIODIC = 0x0001;
    private const uint TIME_KILL_SYNCHRONOUS = 0x0100;

    #endregion

    private uint? _timerId;
    private Action? _callback;
    private bool _disposed;
    private static int _timerCount;

    /// <summary>
    /// 定时器是否正在运行
    /// </summary>
    public bool IsRunning => _timerId.HasValue;

    /// <summary>
    /// 设置定时器的间隔（毫秒）
    /// </summary>
    public uint Interval { get; set; } = 100;

    public HighPrecisionTimer()
    {
        // 提高系统计时器精度到 1ms
        if (Interlocked.Increment(ref _timerCount) == 1)
        {
            timeBeginPeriod(1);
        }
    }

    /// <summary>
    /// 启动定时器
    /// </summary>
    public void Start(Action callback)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(HighPrecisionTimer));

        Stop();

        _callback = callback ?? throw new ArgumentNullException(nameof(callback));

        _timerId = timeSetEvent(
            Interval,
            1, // 最小分辨率 1ms
            TimerCallbackHandler,
            IntPtr.Zero,
            TIME_PERIODIC);

        if (_timerId == null || _timerId.Value == 0)
        {
            _timerId = null;
            throw new InvalidOperationException("无法创建高精度定时器");
        }
    }

    /// <summary>
    /// 停止定时器
    /// </summary>
    public void Stop()
    {
        if (_timerId.HasValue)
        {
            timeKillEvent(_timerId.Value);
            _timerId = null;
        }
        _callback = null;
    }

    private void TimerCallbackHandler(uint uTimerID, uint uMsg, IntPtr dwUser, IntPtr dw1, IntPtr dw2)
    {
        try
        {
            _callback?.Invoke();
        }
        catch
        {
            // 忽略回调异常，防止崩溃
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            Stop();
            
            if (Interlocked.Decrement(ref _timerCount) == 0)
            {
                timeEndPeriod(1);
            }
            
            _disposed = true;
        }
    }
}
