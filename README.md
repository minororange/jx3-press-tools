# AutoKeyPresser - Windows 自动按键工具

> **免责声明**：本工具由 AI 辅助生成代码，仅作为技术学习与编程研究用途。使用者应遵守相关法律法规及软件使用协议，作者不对因使用本工具造成的任何后果承担责任。请勿用于任何违规或非法用途。

## 功能特性

- **按键设置**：支持键盘所有键位 + 鼠标左/右/中键及侧键1、侧键2
- **延迟控制**：10ms ~ 10000ms 精确间隔，使用多媒体定时器实现 1ms 级精度
- **全局热键**：支持 Ctrl/Alt/Shift 任意组合，F1-F12 及字母键
- **语音提示**：开启/关闭时 TTS 语音播报
- **窗口限制**：
  - 手动指定目标进程窗口
  - 自动跟踪前台窗口变化，动态绑定/暂停/恢复
- **系统托盘**：最小化到托盘运行，双击恢复

## 技术栈

| 模块 | 技术 |
|------|------|
| UI | WinForms (.NET 8.0) |
| 键鼠模拟 | PostMessage (WM_KEYDOWN/WM_KEYUP) + SendInput (ScanCode) 双策略 |
| 全局热键 | RegisterHotKey / WM_HOTKEY |
| 高精度定时器 | timeSetEvent (多媒体定时器) |
| 进程检测 | GetForegroundWindow + AttachThreadInput |
| 语音合成 | System.Speech.Synthesis |

## 输入模拟策略

程序采用双策略发送机制，优先级从高到低：

1. **PostMessage（主）**：直接向目标窗口发送 `WM_KEYDOWN` / `WM_KEYUP` / `WM_CHAR` 消息，兼容 Electron/VSCode/记事本等所有应用
2. **SendInput（备）**：通过 `AttachThreadInput` 合并线程输入队列后使用 ScanCode 方式发送，作为回退方案

## 构建要求

- .NET 8.0 SDK
- Windows 10+ (64位)
- Visual Studio 2022 或 VS Code

## 构建步骤

```bash
# 克隆或下载项目后
cd src

# 还原依赖
dotnet restore

# 构建
dotnet build

# 运行
dotnet run

# 发布为单文件 EXE
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish

# 打包安装程序 (需 Inno Setup 6)
iscc AutoKeyPresserSetup.iss
```

## 项目结构

```
AutoKeyPresser/
├── src/
│   ├── Program.cs              # 程序入口
│   ├── AutoKeyPresser.csproj   # 项目配置
│   ├── Core/                   # 核心模块
│   │   ├── VirtualKeyCodes.cs  # 虚拟键码定义
│   │   ├── InputSimulator.cs   # 键鼠模拟 (PostMessage + SendInput)
│   │   ├── GlobalHotkey.cs     # 全局热键管理
│   │   ├── HighPrecisionTimer.cs # 高精度定时器
│   │   └── WindowMonitor.cs    # 窗口进程检测 & 自动跟踪
│   ├── Models/
│   │   └── KeyConfig.cs        # 配置模型
│   ├── Services/
│   │   ├── AutoPressService.cs # 主服务逻辑 (含延迟绑定)
│   │   ├── LogService.cs       # 日志服务
│   │   └── TtsService.cs       # 语音服务
│   └── UI/
│       └── MainForm.cs         # 主窗体界面
├── installer/                  # 安装包输出目录
├── publish/                    # 发布输出目录
├── AutoKeyPresser.sln          # 解决方案文件
└── AutoKeyPresserSetup.iss     # Inno Setup 安装脚本
```

## 使用说明

### 基本操作
1. **选择按键类型**：键盘 / 鼠标左键 / 鼠标右键 / 鼠标中键 / 鼠标侧键1 / 鼠标侧键2
2. **选择具体键位**：从下拉框中选择要自动按下的按键（常用键如 Space/Enter 排在前面）
3. **设置间隔时间**：输入每次按下的间隔毫秒数
4. **配置快捷键**：勾选 Ctrl/Alt/Shift 修饰键 + 选择主键（默认 F6）
5. **点击「启动」** 或按下设置的快捷键开始自动按键
6. **再次点击「停止」** 或按下相同快捷键停止

### 窗口绑定模式

#### 手动指定模式（勾选"手动指定目标窗口"）
- 从进程列表选择目标程序
- 仅在该进程为前台窗口时发送按键
- 切换到其他窗口时自动暂停

#### 自动跟踪模式（不勾选指定窗口）
- 启动后自动延迟约 300ms 绑定当前前台窗口（等待自身最小化完成）
- 动态跟踪前台窗口变化：
  - 切离目标窗口 → 自动暂停
  - 切回目标窗口 → 自动恢复
- 日志中显示 `[自动跟踪]` / `[跟踪暂停]` / `[跟踪恢复]` 状态

### 高级选项
- **语音提示**：勾选后在启动/停止时会语音播报状态

### 托盘功能
- 点击关闭按钮会最小化到系统托盘
- 双击托盘图标恢复主窗口
- 右键托盘图标可快速切换开关或退出程序

## 安装打包

项目提供 Inno Setup 脚本用于创建 Windows 安装程序：

```bash
# 发布 + 打包一键完成
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
iscc AutoKeyPresserSetup.iss

# 输出: installer/AutoKeyPresser-Setup-1.0.0.exe
```

安装程序特性：
- 桌面快捷方式（可选）
- 开机自启动（可选）
- 安装完成后可立即运行

## 注意事项
- 以管理员权限运行可获得最佳兼容性（尤其是跨进程输入场景）
- 鼠标侧键需要硬件支持（游戏鼠标通常有）
- 间隔过短可能导致输入卡顿，建议不低于 20ms
- 自动跟踪模式下启动后会自动最小化，请确保已切换到目标窗口
