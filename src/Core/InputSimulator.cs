using System.Runtime.InteropServices;
using AutoKeyPresser.Services;

namespace AutoKeyPresser.Core;

/// <summary>
/// 输入模拟器 - 多策略输入模拟
/// 策略1（主）: SendInput + AttachThreadInput + ScanCode（修复 union 布局后对原生应用有效）
/// 策略2（备）: PostMessage 到焦点子窗口（对 Electron/Chromium 应用）
/// </summary>
public static class InputSimulator
{
    #region Win32 API 声明

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern ushort MapVirtualKey(uint uCode, uint uMapType);

    [DllImport("user32.dll")]
    private static extern IntPtr FindWindow(string? lpClassName, string? lpWindowName);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern uint GetLastError();

    // 获取目标线程中拥有焦点的子窗口
    [DllImport("user32.dll")]
    private static extern IntPtr GetFocus();

    [StructLayout(LayoutKind.Sequential)]
    private struct GUITHREADINFO
    {
        public int cbSize;
        public int flags;
        public IntPtr hwndActive;
        public IntPtr hwndFocus;
        public IntPtr hwndCapture;
        public IntPtr hwndMenuOwner;
        public IntPtr hwndMoveSize;
        public IntPtr hwndCaret;
        public int rectLeft;
        public int rectTop;
        public int rectRight;
        public int rectBottom;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);

    private const uint MAPVK_VK_TO_VSC = 0;
    private const uint GW_CHILD = 5;

    #endregion

    #region 结构体定义

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public int type;
        public INPUTUNION union;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct INPUTUNION
    {
        [FieldOffset(0)]
        public MOUSEINPUT mi;
        [FieldOffset(0)]
        public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    private const int INPUT_MOUSE = 0;
    private const int INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_SCANCODE = 0x0008;
    private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;
    private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
    private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
    private const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
    private const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
    private const uint MOUSEEVENTF_XDOWN = 0x0080;
    private const uint MOUSEEVENTF_XUP = 0x0100;
    private const uint XBUTTON1 = 0x0001;
    private const uint XBUTTON2 = 0x0002;

    // 消息常量
    private const uint WM_KEYDOWN = 0x0100;
    private const uint WM_KEYUP = 0x0101;
    private const uint WM_CHAR = 0x0102;
    private const uint WM_SYSKEYDOWN = 0x0104;
    private const uint WM_SYSKEYUP = 0x0105;

    #endregion

    /// <summary>
    /// 模拟键盘按键（按下并释放）
    /// 策略优先级：SendInput(系统级注入) → PostMessage(窗口消息)
    /// </summary>
    public static bool PressKey(ushort virtualKeyCode)
    {
        var fgHwnd = GetForegroundWindow();
        if (fgHwnd == IntPtr.Zero)
            return SendKeyRaw(virtualKeyCode);

        // ===== 策略1（主力）: SendInput + AttachThreadInput =====
        var sendResult = PressKeyViaSendInput(fgHwnd, virtualKeyCode);
        if (sendResult)
            return true;

        LogService.Warn($"SendInput 返回失败，尝试 PostMessage 方式...");

        // ===== 策略2（备选）: PostMessage 到焦点子窗口 =====
        try
        {
            return PostMessageToFocussedChild(fgHwnd, virtualKeyCode);
        }
        catch (Exception ex)
        {
            LogService.Error($"所有输入方式均失败: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 使用 SendInput + AttachThreadInput 发送按键（系统级输入注入）
    /// 对记事本、VSCode 等原生 Win32 应用最有效
    /// </summary>
    private static bool PressKeyViaSendInput(IntPtr targetHwnd, ushort virtualKeyCode)
    {
        var targetThreadId = GetWindowThreadProcessId(targetHwnd, out _);
        var currentThreadId = GetCurrentThreadId();
        var attached = false;

        try
        {
            // 合并线程输入队列，确保跨进程输入可达
            if (targetThreadId != currentThreadId)
            {
                AttachThreadInput(currentThreadId, targetThreadId, true);
                attached = true;
            }

            // 确保目标在前台
            SetForegroundWindow(targetHwnd);

            // 使用 ScanCode 方式发送（兼容性最好）
            return SendKeyWithScanCode(virtualKeyCode);
        }
        finally
        {
            if (attached)
            {
                try { AttachThreadInput(currentThreadId, targetThreadId, false); }
                catch { /* 忽略分离错误 */ }
            }
        }
    }

    /// <summary>
    /// 使用 PostMessage 向拥有焦点的子窗口发送键盘消息
    /// 用于 Electron/Chromium 等绕过标准输入队列的应用
    /// </summary>
    private static bool PostMessageToFocussedChild(IntPtr topLevelHwnd, ushort virtualKeyCode)
    {
        // 找到目标线程中真正拥有焦点的子窗口
        var focusWnd = GetFocusChild(topLevelHwnd);

        if (focusWnd == IntPtr.Zero)
            focusWnd = topLevelHwnd; // 回退到顶层窗口

        ushort scanCode = MapVirtualKey(virtualKeyCode, MAPVK_VK_TO_VSC);
        var extended = IsExtendedKey(virtualKeyCode) ? 1u : 0u;

        var keyDownLParam = (IntPtr)(1u | ((uint)scanCode << 16) | ((uint)extended << 24));
        var keyUpLParam = (IntPtr)(1u | ((uint)scanCode << 16) | ((uint)extended << 24) | (1u << 30) | (1u << 31));
        var wParam = new IntPtr(virtualKeyCode);

        // WM_KEYDOWN
        if (!PostMessage(focusWnd, WM_KEYDOWN, wParam, keyDownLParam))
        {
            LogService.Debug($"PostMessage WM_KEYDOWN 失败, Error={GetLastError()}");
            return false;
        }

        Thread.Sleep(10);

        // 可打印字符额外发送 WM_CHAR
        if (IsPrintableChar(virtualKeyCode))
        {
            char ch = (char)virtualKeyCode;
            var charLParam = (IntPtr)(1u | ((uint)scanCode << 16) | ((uint)extended << 24));
            PostMessage(focusWnd, WM_CHAR, new IntPtr(ch), charLParam);
            Thread.Sleep(5);
        }

        // WM_KEYUP
        PostMessage(focusWnd, WM_KEYUP, wParam, keyUpLParam);
        return true;
    }

    /// <summary>
    /// 获取指定窗口所在线程的焦点子窗口
    /// 需要先 AttachThreadInput 才能跨线程获取
    /// </summary>
    private static IntPtr GetFocusChild(IntPtr targetHwnd)
    {
        var targetThreadId = GetWindowThreadProcessId(targetHwnd, out _);
        var currentThreadId = GetCurrentThreadId();
        var attached = false;

        try
        {
            if (targetThreadId != currentThreadId)
            {
                AttachThreadInput(currentThreadId, targetThreadId, true);
                attached = true;
            }

            // 使用 GUITHREADINFO 获取精确的焦点窗口
            var info = new GUITHREADINFO { cbSize = Marshal.SizeOf<GUITHREADINFO>() };
            if (GetGUIThreadInfo(targetThreadId, ref info) && info.hwndFocus != IntPtr.Zero)
            {
                return info.hwndFocus;
            }

            // 回退到 GetFocus
            return GetFocus();
        }
        finally
        {
            if (attached)
            {
                try { AttachThreadInput(currentThreadId, targetThreadId, false); }
                catch { }
            }
        }
    }

    /// <summary>
    /// 使用 ScanCode 方式通过 SendInput 发送按键
    /// </summary>
    private static bool SendKeyWithScanCode(ushort virtualKeyCode)
    {
        ushort scanCode = MapVirtualKey(virtualKeyCode, MAPVK_VK_TO_VSC);
        
        var inputs = new INPUT[2];
        
        // KeyDown
        inputs[0].type = INPUT_KEYBOARD;
        inputs[0].union.ki.wVk = virtualKeyCode;
        inputs[0].union.ki.wScan = scanCode;
        inputs[0].union.ki.dwFlags = KEYEVENTF_SCANCODE;
        if (IsExtendedKey(virtualKeyCode))
            inputs[0].union.ki.dwFlags |= KEYEVENTF_EXTENDEDKEY;
        inputs[0].union.ki.time = 0;
        inputs[0].union.ki.dwExtraInfo = IntPtr.Zero;

        // KeyUp
        inputs[1].type = INPUT_KEYBOARD;
        inputs[1].union.ki.wVk = virtualKeyCode;
        inputs[1].union.ki.wScan = scanCode;
        inputs[1].union.ki.dwFlags = KEYEVENTF_SCANCODE | KEYEVENTF_KEYUP;
        if (IsExtendedKey(virtualKeyCode))
            inputs[1].union.ki.dwFlags |= KEYEVENTF_EXTENDEDKEY;
        inputs[1].union.ki.time = 0;
        inputs[1].union.ki.dwExtraInfo = IntPtr.Zero;

        var result = SendInput(2, inputs, Marshal.SizeOf<INPUT>());
        return result == 2;
    }

    /// <summary>
    /// 纯 VK 方式发送按键（备用方案）
    /// </summary>
    private static bool SendKeyRaw(ushort virtualKeyCode)
    {
        var inputs = new INPUT[2];
        inputs[0].type = INPUT_KEYBOARD;
        inputs[0].union.ki.wVk = virtualKeyCode;
        inputs[0].union.ki.wScan = 0;
        inputs[0].union.ki.dwFlags = 0;
        inputs[0].union.ki.time = 0;
        inputs[0].union.ki.dwExtraInfo = IntPtr.Zero;

        inputs[1].type = INPUT_KEYBOARD;
        inputs[1].union.ki.wVk = virtualKeyCode;
        inputs[1].union.ki.wScan = 0;
        inputs[1].union.ki.dwFlags = KEYEVENTF_KEYUP;
        inputs[1].union.ki.time = 0;
        inputs[1].union.ki.dwExtraInfo = IntPtr.Zero;

        var result = SendInput(2, inputs, Marshal.SizeOf<INPUT>());
        return result == 2;
    }

    private static bool IsPrintableChar(ushort vk) => vk is >= 0x20 and <= 0x7E;

    private static bool IsExtendedKey(ushort vk) => vk switch
    {
        0x25 or 0x26 or 0x27 or 0x28 => true,
        0x6A or 0x6B or 0x6C or 0x6D or 0x6E or 0x6F => true,
        0x90 or 0x91 => true,
        0x24 => true,
        0x23 => true,
        0x21 or 0x22 => true,
        0x2D or 0x2E => true,
        _ => false
    };

    /// <summary>
    /// 获取当前前台窗口标题
    /// </summary>
    public static string GetForegroundWindowTitle()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return "(无窗口)";
        var sb = new System.Text.StringBuilder(256);
        GetWindowText(hwnd, sb, sb.Capacity);
        return sb.Length > 0 ? sb.ToString() : "(无标题)";
    }

    /// <summary>
    /// 保持按键按下状态
    /// </summary>
    public static void KeyDown(ushort virtualKeyCode)
    {
        var sendResult = PressKeyViaSendInput(GetForegroundWindow(), virtualKeyCode);
        if (!sendResult)
        {
            var fgHwnd = GetForegroundWindow();
            if (fgHwnd != IntPtr.Zero)
            {
                var scanCode = MapVirtualKey(virtualKeyCode, MAPVK_VK_TO_VSC);
                PostMessage(fgHwnd, WM_KEYDOWN, new IntPtr(virtualKeyCode), (IntPtr)(1 | (scanCode << 16)));
            }
        }
    }

    /// <summary>
    /// 释放按键
    /// </summary>
    public static void KeyUp(ushort virtualKeyCode)
    {
        var sendResult = PressKeyViaSendInput(GetForegroundWindow(), virtualKeyCode);
        if (!sendResult)
        {
            var fgHwnd = GetForegroundWindow();
            if (fgHwnd != IntPtr.Zero)
            {
                var scanCode = MapVirtualKey(virtualKeyCode, MAPVK_VK_TO_VSC);
                PostMessage(fgHwnd, WM_KEYUP, new IntPtr(virtualKeyCode), (IntPtr)(1u | ((uint)scanCode << 16) | (1u << 30) | (1u << 31)));
            }
        }
    }

    /// <summary>
    /// 模拟鼠标点击
    /// </summary>
    public static void ClickMouse(KeyType mouseButton)
    {
        var (downFlag, upFlag, xData) = mouseButton switch
        {
            KeyType.MouseLeft => (MOUSEEVENTF_LEFTDOWN, MOUSEEVENTF_LEFTUP, 0u),
            KeyType.MouseRight => (MOUSEEVENTF_RIGHTDOWN, MOUSEEVENTF_RIGHTUP, 0u),
            KeyType.MouseMiddle => (MOUSEEVENTF_MIDDLEDOWN, MOUSEEVENTF_MIDDLEUP, 0u),
            KeyType.MouseX1 => (MOUSEEVENTF_XDOWN, MOUSEEVENTF_XUP, XBUTTON1),
            KeyType.MouseX2 => (MOUSEEVENTF_XDOWN, MOUSEEVENTF_XUP, XBUTTON2),
            _ => throw new ArgumentException($"不支持的鼠标按钮: {mouseButton}")
        };

        var inputs = new INPUT[2];

        inputs[0].type = INPUT_MOUSE;
        inputs[0].union.mi.dx = 0;
        inputs[0].union.mi.dy = 0;
        inputs[0].union.mi.mouseData = xData;
        inputs[0].union.mi.dwFlags = downFlag;
        inputs[0].union.mi.time = 0;
        inputs[0].union.mi.dwExtraInfo = IntPtr.Zero;

        inputs[1].type = INPUT_MOUSE;
        inputs[1].union.mi.dx = 0;
        inputs[1].union.mi.dy = 0;
        inputs[1].union.mi.mouseData = xData;
        inputs[1].union.mi.dwFlags = upFlag;
        inputs[1].union.mi.time = 0;
        inputs[1].union.mi.dwExtraInfo = IntPtr.Zero;

        SendInput(2, inputs, Marshal.SizeOf<INPUT>());
    }
}
