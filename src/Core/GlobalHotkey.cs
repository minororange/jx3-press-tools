using System.Runtime.InteropServices;
using System.Windows.Forms;
using AutoKeyPresser.Services;

namespace AutoKeyPresser.Core
{

/// <summary>
/// 全局热键管理器 - 使用 RegisterHotKey API
/// </summary>
public class GlobalHotkey : IDisposable
{
    #region Win32 API 声明

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_NOREPEAT = 0x4000;
    private const int WM_HOTKEY = 0x0312;

    #endregion

    private readonly IntPtr _windowHandle;
    private int _hotKeyId;
    private bool _isRegistered;
    private bool _disposed;

    /// <summary>
    /// 热键触发事件
    /// </summary>
    public event Action? HotkeyPressed;

    /// <summary>
    /// 是否已注册热键
    /// </summary>
    public bool IsRegistered => _isRegistered;

    public GlobalHotkey(IntPtr windowHandle)
    {
        _windowHandle = windowHandle;
        _hotKeyId = 0;
    }

    /// <summary>
    /// 添加热键监听器（便捷方法）
    /// </summary>
    public void AddListener(Action callback)
    {
        HotkeyPressed += callback;
    }

    /// <summary>
    /// 注册全局热键
    /// </summary>
    /// <param name="keys">组合键，如 Keys.F6 | Keys.Control</param>
    /// <returns>是否注册成功</returns>
    public bool Register(Keys keys)
    {
        if (_isRegistered)
        {
            Unregister();
        }

        uint modifiers = 0;
        uint keyCode = 0;

        // 解析修饰键
        if ((keys & Keys.Modifiers) != 0)
        {
            if ((keys & Keys.Control) == Keys.Control) modifiers |= MOD_CONTROL;
            if ((keys & Keys.Alt) == Keys.Alt) modifiers |= MOD_ALT;
            if ((keys & Keys.Shift) == Keys.Shift) modifiers |= MOD_SHIFT;
        }

        // 提取主键码
        keyCode = (uint)(keys & ~Keys.Modifiers);

        _isRegistered = RegisterHotKey(_windowHandle, _hotKeyId, modifiers | MOD_NOREPEAT, keyCode);
        
        if (!_isRegistered)
        {
            // 尝试不带 MOD_NOREPEAT（兼容旧版 Windows 7/8）
            _isRegistered = RegisterHotKey(_windowHandle, _hotKeyId, modifiers, keyCode);
            
            if (!_isRegistered)
            {
                // 获取具体错误码
                var err = Marshal.GetLastWin32Error();
                LogService.Warn($"RegisterHotKey 失败，Win32 错误码: {err} (0x{err:X8})");
                
                switch (err)
                {
                    case 1409: // ERROR_HOTKEY_ALREADY_REGISTERED
                        LogService.Error("失败原因: 热键已被其他程序注册占用！尝试换一个热键组合（如 Ctrl+F6）");
                        break;
                    case 5:   // ERROR_ACCESS_DENIED
                        LogService.Error("失败原因: 权限不足！需要以【管理员身份】运行此程序");
                        break;
                    case 87:  // ERROR_INVALID_PARAMETER
                        LogService.Error("失败原因: 无效的热键参数（不支持该组合键）");
                        break;
                    default:
                        LogService.Error($"失败原因: 未知错误 (错误码={err})，建议以管理员身份重试");
                        break;
                }
            }
        }

        return _isRegistered;
    }

    /// <summary>
    /// 注销热键
    /// </summary>
    public void Unregister()
    {
        if (_isRegistered)
        {
            UnregisterHotKey(_windowHandle, _hotKeyId);
            _isRegistered = false;
        }
    }

    /// <summary>
    /// 处理窗口消息，检查是否为热键消息
    /// </summary>
    /// <returns>是否处理了热键消息</returns>
    public bool ProcessMessage(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == _hotKeyId)
        {
            HotkeyPressed?.Invoke();
            return true;
        }
        return false;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            Unregister();
            _disposed = true;
        }
    }
}
}
