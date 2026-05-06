namespace AutoKeyPresser.Core;

/// <summary>
/// 按键类型枚举
/// </summary>
public enum KeyType
{
    Keyboard,
    MouseLeft,
    MouseRight,
    MouseMiddle,
    MouseX1,
    MouseX2
}

/// <summary>
/// 虚拟键码常量
/// </summary>
public static class VirtualKeyCodes
{
    // 鼠标按键
    public const uint VK_LBUTTON = 0x01;
    public const uint VK_RBUTTON = 0x02;
    public const uint VK_MBUTTON = 0x04;
    public const uint VK_XBUTTON1 = 0x05;
    public const uint VK_XBUTTON2 = 0x06;

    // 修饰键
    public const uint VK_SHIFT = 0x10;
    public const uint VK_CONTROL = 0x11;
    public const uint VK_MENU = 0x12;  // Alt
}
