using AutoKeyPresser.Core;
using AutoKeyPresser.Models;
using AutoKeyPresser.Services;

namespace AutoKeyPresser.UI;

/// <summary>
/// 主窗体 - 带运行时日志面板
/// </summary>
public class MainForm : Form
{
    #region 控件声明

    private GroupBox grpKeySettings = null!;
    private Label lblKeyType = null!;
    private ComboBox cmbKeyType = null!;
    private Label lblKeyValue = null!;
    private ComboBox cmbKeyValue = null!;
    private Label lblInterval = null!;
    private NumericUpDown numInterval = null!;
    private Label lblIntervalUnit = null!;

    private GroupBox grpHotkeySettings = null!;
    private Label lblHotkey = null!;
    private ComboBox cmbHotkeyKeys = null!;
    private CheckBox chkCtrl = null!;
    private CheckBox chkAlt = null!;
    private CheckBox chkShift = null!;

    private GroupBox grpAdvancedSettings = null!;
    private CheckBox chkVoicePrompt = null!;
    private CheckBox chkRestrictWindow = null!;
    private Label lblTargetProcess = null!;
    private ComboBox cmbProcessList = null!;
    private Button btnRefreshProcesses = null!;

    // 铃声设置控件
    private Label lblSoundOn = null!;
    private TextBox txtSoundOnPath = null!;
    private Button btnBrowseSoundOn = null!;
    private Label lblSoundOff = null!;
    private TextBox txtSoundOffPath = null!;
    private Button btnBrowseSoundOff = null!;
    private Button btnSaveConfig = null!;

    // 日志面板控件
    private GroupBox grpLogPanel = null!;
    private TextBox txtLogView = null!;
    private Button btnClearLog = null!;

    private Button btnToggle = null!;
    private Label lblStatus = null!;
    private NotifyIcon notifyIcon = null!;
    private ContextMenuStrip trayMenu = null!;
    private ToolStripMenuItem menuItemToggle = null!;
    private ToolStripMenuItem menuItemExit = null!;

    #endregion

    #region 服务实例

    private KeyConfig _config = null!;
    private TtsService? _ttsService;
    private GlobalHotkey? _globalHotkey;
    private AutoPressService? _autoPressService;

    #endregion

    #region 常用键位映射

    private static readonly Dictionary<string, (ushort KeyCode, string Name)> KeyboardKeys = new()
    {
        { "Space", (0x20, "Space") },
        { "Enter", (0x0D, "Enter") },
        { "Tab", (0x09, "Tab") },
        { "Escape", (0x1B, "Escape") },
        { "Backspace", (0x08, "Backspace") },
        { "A", (0x41, "A") }, { "B", (0x42, "B") }, { "C", (0x43, "C") },
        { "D", (0x44, "D") }, { "E", (0x45, "E") }, { "F", (0x46, "F") },
        { "G", (0x47, "G") }, { "H", (0x48, "H") }, { "I", (0x49, "I") },
        { "J", (0x4A, "J") }, { "K", (0x4B, "K") }, { "L", (0x4C, "L") },
        { "M", (0x4D, "M") }, { "N", (0x4E, "N") }, { "O", (0x4F, "O") },
        { "P", (0x50, "P") }, { "Q", (0x51, "Q") }, { "R", (0x52, "R") },
        { "S", (0x53, "S") }, { "T", (0x54, "T") }, { "U", (0x55, "U") },
        { "V", (0x56, "V") }, { "W", (0x57, "W") }, { "X", (0x58, "X") },
        { "Y", (0x59, "Y") }, { "Z", (0x5A, "Z") },
        { "0", (0x30, "0") }, { "1", (0x31, "1") }, { "2", (0x32, "2") },
        { "3", (0x33, "3") }, { "4", (0x34, "4") }, { "5", (0x35, "5") },
        { "6", (0x36, "6") }, { "7", (0x37, "7") }, { "8", (0x38, "8") },
        { "9", (0x39, "9") },
        { "F1", (0x70, "F1") }, { "F2", (0x71, "F2") }, { "F3", (0x72, "F3") },
        { "F4", (0x73, "F4") }, { "F5", (0x74, "F5") }, { "F6", (0x75, "F6") },
        { "F7", (0x76, "F7") }, { "F8", (0x77, "F8") }, { "F9", (0x78, "F9") },
        { "F10", (0x79, "F10") }, { "F11", (0x7A, "F11") }, { "F12", (0x7B, "F12") },
        { "↑ Up", (0x26, "Up") }, { "↓ Down", (0x28, "Down") },
        { "← Left", (0x25, "Left") }, { "→ Right", (0x27, "Right") },
    };

    private static readonly Dictionary<string, Keys> HotkeyKeys = new()
    {
        { "F1", Keys.F1 }, { "F2", Keys.F2 }, { "F3", Keys.F3 }, { "F4", Keys.F4 },
        { "F5", Keys.F5 }, { "F6", Keys.F6 }, { "F7", Keys.F7 }, { "F8", Keys.F8 },
        { "F9", Keys.F9 }, { "F10", Keys.F10 }, { "F11", Keys.F11 }, { "F12", Keys.F12 },
        { "` ~", Keys.Oemtilde }, { "1!", Keys.D1 }, { "2@", Keys.D2 }, { "3#", Keys.D3 },
        { "4$", Keys.D4 }, { "5%", Keys.D5 }, { "6^", Keys.D6 }, { "7&", Keys.D7 },
        { "8*", Keys.D8 }, { "9(", Keys.D9 }, { "0)", Keys.D0 }, { "-_", Keys.OemMinus },
        { "=+", Keys.Oemplus }, { "[{", Keys.OemOpenBrackets }, { "]}", Keys.OemCloseBrackets },
        { "\\|", Keys.OemPipe }, { ";:", Keys.OemSemicolon }, { "'\"", Keys.OemQuotes },
        { ",<", Keys.Oemcomma }, { ".>", Keys.OemPeriod }, { "/?", Keys.OemQuestion },
        { "A", Keys.A }, { "B", Keys.B }, { "C", Keys.C }, { "D", Keys.D },
        { "E", Keys.E }, { "F", Keys.F }, { "G", Keys.G }, { "H", Keys.H },
        { "I", Keys.I }, { "J", Keys.J }, { "K", Keys.K }, { "L", Keys.L },
        { "M", Keys.M }, { "N", Keys.N }, { "O", Keys.O }, { "P", Keys.P },
        { "Q", Keys.Q }, { "R", Keys.R }, { "S", Keys.S }, { "T", Keys.T },
        { "U", Keys.U }, { "V", Keys.V }, { "W", Keys.W }, { "X", Keys.X },
        { "Y", Keys.Y }, { "Z", Keys.Z },
    };

    #endregion

    public MainForm()
    {
        InitializeComponent();
        _config = ConfigService.Load();
        InitServices();
        LoadConfig();
        BindLogEvent();
    }

    private void InitializeComponent()
    {
        this.Text = "自动按键工具";
        this.Size = new Size(480, 755);
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        this.MinimizeBox = true;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.ShowInTaskbar = true;

        CreateKeySettingsGroup();
        CreateHotkeySettingsGroup();
        CreateAdvancedSettingsGroup();
        CreateLogPanel();          // 新增：日志面板
        CreateControlButtons();
        CreateStatusBar();
        CreateTrayIcon();

        // 绑定事件
        cmbKeyType.SelectedIndexChanged += CmbKeyType_SelectedIndexChanged;
        cmbKeyValue.SelectedIndexChanged += CmbKeyValue_SelectedIndexChanged;
        btnToggle.Click += BtnToggle_Click;
        chkRestrictWindow.CheckedChanged += ChkRestrictWindow_CheckedChanged;
        btnRefreshProcesses.Click += BtnRefreshProcesses_Click;
        btnClearLog.Click += BtnClearLog_Click;  // 新增
        btnBrowseSoundOn.Click += BtnBrowseSoundOn_Click;
        btnBrowseSoundOff.Click += BtnBrowseSoundOff_Click;
        btnSaveConfig.Click += BtnSaveConfig_Click;
    }

    private void CreateKeySettingsGroup()
    {
        grpKeySettings = new GroupBox
        {
            Text = "按键设置",
            Location = new Point(15, 15),
            Size = new Size(440, 100)
        };

        lblKeyType = new Label { Text = "类型:", Location = new Point(15, 28), Size = new Size(40, 23) };
        cmbKeyType = new ComboBox
        {
            Location = new Point(60, 25),
            Size = new Size(120, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        cmbKeyType.Items.AddRange(new[] { "键盘", "鼠标左键", "鼠标右键", "鼠标中键", "鼠标侧键1", "鼠标侧键2" });
        cmbKeyType.SelectedIndex = 0;

        lblKeyValue = new Label { Text = "键位:", Location = new Point(195, 28), Size = new Size(40, 23) };
        cmbKeyValue = new ComboBox
        {
            Location = new Point(240, 25),
            Size = new Size(200, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        FillKeyboardKeys();

        lblInterval = new Label { Text = "间隔:", Location = new Point(15, 63), Size = new Size(40, 23) };
        numInterval = new NumericUpDown
        {
            Location = new Point(60, 60),
            Size = new Size(80, 25),
            Minimum = 10,
            Maximum = 10000,
            Value = 100,
            Increment = 10
        };
        lblIntervalUnit = new Label { Text = "ms", Location = new Point(145, 63), Size = new Size(30, 23) };

        grpKeySettings.Controls.AddRange(new Control[] { lblKeyType, cmbKeyType, lblKeyValue, cmbKeyValue, lblInterval, numInterval, lblIntervalUnit });
        this.Controls.Add(grpKeySettings);
    }

    private void CreateHotkeySettingsGroup()
    {
        grpHotkeySettings = new GroupBox
        {
            Text = "快捷键设置（开启/关闭）",
            Location = new Point(15, 125),
            Size = new Size(440, 80)
        };

        lblHotkey = new Label { Text = "热键:", Location = new Point(15, 32), Size = new Size(40, 23) };

        chkCtrl = new CheckBox { Text = "Ctrl", Location = new Point(60, 30), Size = new Size(50, 23) };
        chkAlt = new CheckBox { Text = "Alt", Location = new Point(115, 30), Size = new Size(40, 23) };
        chkShift = new CheckBox { Text = "Shift", Location = new Point(160, 30), Size = new Size(55, 23) };

        cmbHotkeyKeys = new ComboBox
        {
            Location = new Point(225, 27),
            Size = new Size(100, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        FillHotkeyKeys();
        cmbHotkeyKeys.SelectedIndex = 5;

        grpHotkeySettings.Controls.AddRange(new Control[] { lblHotkey, chkCtrl, chkAlt, chkShift, cmbHotkeyKeys });
        this.Controls.Add(grpHotkeySettings);
    }

    private void CreateAdvancedSettingsGroup()
    {
        grpAdvancedSettings = new GroupBox
        {
            Text = "高级设置",
            Location = new Point(15, 215),
            Size = new Size(440, 200)
        };

        chkVoicePrompt = new CheckBox
        {
            Text = "启用铃声提示",
            Location = new Point(15, 25),
            Size = new Size(120, 24),
            Checked = true
        };

        chkRestrictWindow = new CheckBox
        {
            Text = "手动指定目标窗口",
            Location = new Point(150, 25),
            Size = new Size(160, 24),
            Checked = false
        };

        lblTargetProcess = new Label { Text = "目标进程:", Location = new Point(30, 58), Size = new Size(70, 23) };
        cmbProcessList = new ComboBox
        {
            Location = new Point(105, 55),
            Size = new Size(200, 25),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Enabled = false
        };
        
        btnRefreshProcesses = new Button
        {
            Text = "刷新",
            Location = new Point(320, 53),
            Size = new Size(65, 27)
        };

        // 铃声设置 - 开启音
        lblSoundOn = new Label { Text = "开启铃声:", Location = new Point(15, 90), Size = new Size(70, 23) };
        txtSoundOnPath = new TextBox
        {
            Location = new Point(85, 87),
            Size = new Size(240, 25),
            ReadOnly = true,
            PlaceholderText = "使用内置默认铃声"
        };
        btnBrowseSoundOn = new Button
        {
            Text = "...",
            Location = new Point(335, 86),
            Size = new Size(35, 27)
        };

        // 铃声设置 - 关闭音
        lblSoundOff = new Label { Text = "关闭铃声:", Location = new Point(15, 125), Size = new Size(70, 23) };
        txtSoundOffPath = new TextBox
        {
            Location = new Point(85, 122),
            Size = new Size(240, 25),
            ReadOnly = true,
            PlaceholderText = "使用内置默认铃声"
        };
        btnBrowseSoundOff = new Button
        {
            Text = "...",
            Location = new Point(335, 121),
            Size = new Size(35, 27)
        };

        // 保存配置按钮
        btnSaveConfig = new Button
        {
            Text = "💾 保存配置",
            Location = new Point(140, 160),
            Size = new Size(130, 30),
            Font = new Font("Microsoft YaHei UI", 9f),
            BackColor = Color.FromArgb(66, 133, 244),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        btnSaveConfig.FlatAppearance.BorderColor = Color.FromArgb(45, 105, 217);

        grpAdvancedSettings.Controls.AddRange(new Control[] { 
            chkVoicePrompt, chkRestrictWindow, 
            lblTargetProcess, cmbProcessList, btnRefreshProcesses,
            lblSoundOn, txtSoundOnPath, btnBrowseSoundOn,
            lblSoundOff, txtSoundOffPath, btnBrowseSoundOff,
            btnSaveConfig
        });
        this.Controls.Add(grpAdvancedSettings);
    }

    /// <summary>
    /// 创建运行时日志面板（新增）
    /// </summary>
    private void CreateLogPanel()
    {
        grpLogPanel = new GroupBox
        {
            Text = "运行日志",
            Location = new Point(15, 425),
            Size = new Size(440, 200)
        };

        txtLogView = new TextBox
        {
            Location = new Point(10, 22),
            Size = new Size(360, 185),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            ReadOnly = true,
            Font = new Font("Consolas", 9f),
            BackColor = Color.FromArgb(30, 30, 30),
            ForeColor = Color.FromArgb(0, 255, 128),
            Text = "等待启动...\r\n"
        };

        btnClearLog = new Button
        {
            Text = "清空",
            Location = new Point(380, 20),
            Size = new Size(50, 26),
            Font = new Font("Microsoft YaHei UI", 8f)
        };

        grpLogPanel.Controls.AddRange(new Control[] { txtLogView, btnClearLog });
        this.Controls.Add(grpLogPanel);
    }

    private void CreateControlButtons()
    {
        btnToggle = new Button
        {
            Text = "▶ 启动 (F6)",
            Location = new Point(155, 638),
            Size = new Size(170, 45),
            Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold),
            BackColor = Color.FromArgb(76, 175, 80),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        btnToggle.FlatAppearance.BorderColor = Color.FromArgb(56, 142, 60);

        this.Controls.Add(btnToggle);
    }

    private void CreateStatusBar()
    {
        lblStatus = new Label
        {
            Text = "状态: 已停止",
            Location = new Point(15, 688),
            Size = new Size(440, 23),
            ForeColor = Color.Gray
        };
        this.Controls.Add(lblStatus);
    }

    private void CreateTrayIcon()
    {
        trayMenu = new ContextMenuStrip();
        menuItemToggle = new ToolStripMenuItem("启动");
        menuItemExit = new ToolStripMenuItem("退出");

        menuItemToggle.Click += (_, _) => ToggleAutoPress();
        menuItemExit.Click += (_, _) => Application.Exit();

        trayMenu.Items.AddRange(new ToolStripItem[] { menuItemToggle, new ToolStripSeparator(), menuItemExit });

        notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "自动按键工具",
            Visible = true,
            ContextMenuStrip = trayMenu
        };
        notifyIcon.DoubleClick += (_, _) => { this.Show(); this.WindowState = FormWindowState.Normal; this.Activate(); };
    }

    #region 日志相关

    private const int MaxLogLines = 500;

    private void BindLogEvent()
    {
        LogService.NewLog += OnNewLog;
        LogService.Info("程序已启动，等待配置...");
    }

    private void OnNewLog(string message)
    {
        if (this.InvokeRequired)
        {
            try { this.BeginInvoke(() => AppendLogLine(message)); }
            catch (ObjectDisposedException) { }
            return;
        }
        AppendLogLine(message);
    }

    private void AppendLogLine(string message)
    {
        txtLogView.AppendText(message + Environment.NewLine);

        // 限制行数防止内存膨胀
        var lines = txtLogView.Lines;
        if (lines.Length > MaxLogLines)
        {
            var trimmed = lines.Skip(lines.Length - MaxLogLines).ToArray();
            txtLogView.Lines = trimmed;
        }

        // 自动滚动到底部
        txtLogView.SelectionStart = txtLogView.TextLength;
        txtLogView.ScrollToCaret();
    }

    private void BtnClearLog_Click(object? sender, EventArgs e)
    {
        txtLogView.Clear();
        LogService.Clear();
        LogService.Info("日志已清空");
    }

    #endregion

    #region 填充下拉框数据

    private void FillKeyboardKeys()
    {
        // 先添加常用按键到前面
        var orderedKeys = new[] { "Space", "Enter", "← Left", "→ Right", "↑ Up", "↓ Down" };
        var added = new HashSet<string>();
        
        foreach (var key in orderedKeys)
        {
            if (KeyboardKeys.ContainsKey(key))
            {
                cmbKeyValue.Items.Add(key);
                added.Add(key);
            }
        }
        
        // 添加其余按键（按名称排序）
        foreach (var key in KeyboardKeys.OrderBy(k => k.Key))
        {
            if (!added.Contains(key.Key))
            {
                cmbKeyValue.Items.Add(key.Key);
            }
        }
        
        // 默认选中 Space
        if (cmbKeyValue.Items.Count > 0)
            cmbKeyValue.SelectedIndex = 0;
    }

    private void FillHotkeyKeys()
    {
        foreach (var key in HotkeyKeys)
        {
            cmbHotkeyKeys.Items.Add(key.Key);
        }
    }

    private void RefreshProcessList()
    {
        var currentSelection = cmbProcessList.SelectedItem?.ToString();
        cmbProcessList.Items.Clear();
        
        var processes = WindowMonitor.GetRunningProcessNames();
        foreach (var proc in processes)
        {
            cmbProcessList.Items.Add(proc);
        }

        if (!string.IsNullOrEmpty(currentSelection))
        {
            var idx = cmbProcessList.Items.IndexOf(currentSelection);
            if (idx >= 0) cmbProcessList.SelectedIndex = idx;
        }
        else if (cmbProcessList.Items.Count > 0)
        {
            cmbProcessList.SelectedIndex = 0;
        }
        
        LogService.Info($"进程列表已刷新，共 {processes.Count} 个进程");
    }

    #endregion

    #region 初始化服务

    private void InitServices()
    {
        _ttsService = new TtsService();
        _globalHotkey = new GlobalHotkey(this.Handle);
        _autoPressService = new AutoPressService(_globalHotkey, _config);
        _autoPressService.StateChanged += OnStateChanged;
    }

    #endregion

    #region 事件处理

    private void CmbKeyType_SelectedIndexChanged(object? sender, EventArgs e)
    {
        cmbKeyValue.Items.Clear();
        
        switch (cmbKeyType.SelectedIndex)
        {
            case 0: FillKeyboardKeys(); break;
            case 1: cmbKeyValue.Items.Add("左键点击"); cmbKeyValue.SelectedIndex = 0; break;
            case 2: cmbKeyValue.Items.Add("右键点击"); cmbKeyValue.SelectedIndex = 0; break;
            case 3: cmbKeyValue.Items.Add("中键点击"); cmbKeyValue.SelectedIndex = 0; break;
            case 4: cmbKeyValue.Items.Add("侧键1 点击"); cmbKeyValue.SelectedIndex = 0; break;
            case 5: cmbKeyValue.Items.Add("侧键2 点击"); cmbKeyValue.SelectedIndex = 0; break;
        }
        
        SaveConfigFromUI();
    }

    private void CmbKeyValue_SelectedIndexChanged(object? sender, EventArgs e)
    {
        SaveConfigFromUI();
    }

    private void ChkRestrictWindow_CheckedChanged(object? sender, EventArgs e)
    {
        cmbProcessList.Enabled = chkRestrictWindow.Checked;
        btnRefreshProcesses.Enabled = chkRestrictWindow.Checked;
        if (chkRestrictWindow.Checked && cmbProcessList.Items.Count == 0)
        {
            RefreshProcessList();
        }
        SaveConfigFromUI();
    }

    private void BtnRefreshProcesses_Click(object? sender, EventArgs e)
    {
        RefreshProcessList();
    }

    private void BtnBrowseSoundOn_Click(object? sender, EventArgs e)
    {
        BrowseWavFile(txtSoundOnPath);
    }

    private void BtnBrowseSoundOff_Click(object? sender, EventArgs e)
    {
        BrowseWavFile(txtSoundOffPath);
    }

    /// <summary>
    /// 浏览选择 WAV 文件
    /// </summary>
    private void BrowseWavFile(TextBox targetTextBox)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "选择 WAV 铃声文件",
            Filter = "WAV 音频文件 (*.wav)|*.wav",
            CheckFileExists = true,
            RestoreDirectory = true
        };

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            var filePath = dialog.FileName;
            if (!SoundService.IsValidWav(filePath))
            {
                MessageBox.Show("请选择有效的 WAV 格式文件", "格式错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            targetTextBox.Text = filePath;
            LogService.Info($"已选择铃声: {Path.GetFileName(filePath)}");
        }
    }

    private void BtnSaveConfig_Click(object? sender, EventArgs e)
    {
        SaveConfigFromUI();
        
        if (ConfigService.Save(_config))
        {
            LogService.Info("配置已保存，下次启动时将自动加载");
            MessageBox.Show("配置已保存成功！", "保存配置",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            MessageBox.Show("配置保存失败！请检查文件权限。", "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnToggle_Click(object? sender, EventArgs e)
    {
        ApplyConfigAndToggle();
    }

    #endregion

    #region 配置管理

    private void SaveConfigFromUI()
    {
        _config.KeyType = cmbKeyType.SelectedIndex switch
        {
            0 => KeyType.Keyboard,
            1 => KeyType.MouseLeft,
            2 => KeyType.MouseRight,
            3 => KeyType.MouseMiddle,
            4 => KeyType.MouseX1,
            5 => KeyType.MouseX2,
            _ => KeyType.Keyboard
        };

        if (_config.KeyType == KeyType.Keyboard && cmbKeyValue.SelectedItem != null)
        {
            var selectedName = cmbKeyValue.SelectedItem.ToString() ?? "Space";
            if (KeyboardKeys.TryGetValue(selectedName, out var keyInfo))
            {
                _config.VirtualKeyCode = keyInfo.KeyCode;
                _config.DisplayName = keyInfo.Name;
            }
        }
        else
        {
            _config.DisplayName = cmbKeyValue.SelectedItem?.ToString() ?? "";
        }

        _config.IntervalMs = (int)numInterval.Value;

        var hotkeyMod = Keys.None;
        if (chkCtrl.Checked) hotkeyMod |= Keys.Control;
        if (chkAlt.Checked) hotkeyMod |= Keys.Alt;
        if (chkShift.Checked) hotkeyMod |= Keys.Shift;

        if (cmbHotkeyKeys.SelectedItem is string hotkeyStr && HotkeyKeys.TryGetValue(hotkeyStr, out var hotkeyCode))
        {
            var fullKey = hotkeyMod | hotkeyCode;
            _config.ToggleHotkeyCode = (int)fullKey;
            
            var modStr = hotkeyMod != Keys.None ? $"{hotkeyMod} + " : "";
            _config.HotkeyDisplay = $"{modStr}{hotkeyStr}";
        }

        _config.EnableVoicePrompt = chkVoicePrompt.Checked;
        _config.RestrictToTargetWindow = chkRestrictWindow.Checked;
        _config.TargetProcessName = cmbProcessList.SelectedItem?.ToString();

        // 铃声路径
        var soundOnPath = txtSoundOnPath.Text.Trim();
        _config.SoundOnPath = !string.IsNullOrEmpty(soundOnPath) ? soundOnPath : null;

        var soundOffPath = txtSoundOffPath.Text.Trim();
        _config.SoundOffPath = !string.IsNullOrEmpty(soundOffPath) ? soundOffPath : null;
    }

    private void ApplyConfigAndToggle()
    {
        SaveConfigFromUI();

        // 更新热键注册并记录结果
        if (_globalHotkey != null)
        {
            _globalHotkey.Unregister();
            var registered = _globalHotkey.Register((Keys)_config.ToggleHotkeyCode);
            if (registered)
                LogService.Info($"全局热键 {_config.HotkeyDisplay} 注册成功");
            else
                LogService.Warn($"全局热键 {_config.HotkeyDisplay} 注册失败！原因：热键已被其他程序占用 或 需要以管理员身份运行");
        }

        _autoPressService?.Toggle();
    }

    private void LoadConfig()
    {
        // 按键类型
        cmbKeyType.SelectedIndex = _config.KeyType switch
        {
            KeyType.Keyboard => 0,
            KeyType.MouseLeft => 1,
            KeyType.MouseRight => 2,
            KeyType.MouseMiddle => 3,
            KeyType.MouseX1 => 4,
            KeyType.MouseX2 => 5,
            _ => 0
        };

        // 恢复键位（需要先触发类型切换填充列表，再选中具体键位）
        Application.DoEvents();
        
        if (_config.KeyType == KeyType.Keyboard)
        {
            var keyMatch = KeyboardKeys.FirstOrDefault(k => k.Value.KeyCode == _config.VirtualKeyCode);
            if (keyMatch.Key != null)
            {
                var idx = cmbKeyValue.Items.IndexOf(keyMatch.Key);
                if (idx >= 0) cmbKeyValue.SelectedIndex = idx;
            }
        }

        // 间隔
        numInterval.Value = _config.IntervalMs;

        // 热键设置
        var hotkey = (Keys)_config.ToggleHotkeyCode;
        chkCtrl.Checked = (hotkey & Keys.Control) == Keys.Control;
        chkAlt.Checked = (hotkey & Keys.Alt) == Keys.Alt;
        chkShift.Checked = (hotkey & Keys.Shift) == Keys.Shift;
        
        var mainKey = hotkey & ~Keys.Modifiers;
        foreach (var hk in HotkeyKeys)
        {
            if (hk.Value == mainKey)
            {
                cmbHotkeyKeys.SelectedItem = hk.Key;
                break;
            }
        }

        // 高级选项
        chkVoicePrompt.Checked = _config.EnableVoicePrompt;
        chkRestrictWindow.Checked = _config.RestrictToTargetWindow;

        if (_config.RestrictToTargetWindow && !string.IsNullOrEmpty(_config.TargetProcessName))
        {
            RefreshProcessList();
            var idx = cmbProcessList.Items.IndexOf(_config.TargetProcessName);
            if (idx >= 0) cmbProcessList.SelectedIndex = idx;
        }
        else
        {
            cmbProcessList.Enabled = false;
            btnRefreshProcesses.Enabled = false;
        }

        // 铃声路径
        txtSoundOnPath.Text = _config.SoundOnPath ?? "";
        txtSoundOffPath.Text = _config.SoundOffPath ?? "";

        LogService.Info($"已加载配置: 按键={_config.DisplayName} 间隔={_config.IntervalMs}ms 热键={_config.HotkeyDisplay}");
    }

    #endregion

    #region 状态变化处理

    private void OnStateChanged(bool isRunning)
    {
        if (this.InvokeRequired)
        {
            this.BeginInvoke(() => UpdateUIState(isRunning));
            return;
        }
        UpdateUIState(isRunning);
    }

    private void UpdateUIState(bool isRunning)
    {
        if (isRunning)
        {
            btnToggle.Text = $"⏹ 停止 ({_config.HotkeyDisplay})";
            btnToggle.BackColor = Color.FromArgb(244, 67, 54);
            btnToggle.FlatAppearance.BorderColor = Color.FromArgb(198, 40, 40);
            lblStatus.Text = $"状态: 运行中 | 按键: {_config.DisplayName} | 间隔: {_config.IntervalMs}ms";
            lblStatus.ForeColor = Color.FromArgb(46, 125, 50);
            menuItemToggle.Text = "停止";

            if (_config.EnableVoicePrompt)
            {
                SoundService.PlayOn(_config.SoundOnPath);
                _ttsService?.SpeakEnabled();
            }

            // 启动后自动最小化，使焦点回到之前的窗口
            this.WindowState = FormWindowState.Minimized;
        }
        else
        {
            btnToggle.Text = $"▶ 启动 ({_config.HotkeyDisplay})";
            btnToggle.BackColor = Color.FromArgb(76, 175, 80);
            btnToggle.FlatAppearance.BorderColor = Color.FromArgb(56, 142, 60);
            lblStatus.Text = "状态: 已停止";
            lblStatus.ForeColor = Color.Gray;
            menuItemToggle.Text = "启动";

            if (_config.EnableVoicePrompt)
            {
                SoundService.PlayOff(_config.SoundOffPath);
                _ttsService?.SpeakDisabled();
            }
        }
    }

    private void ToggleAutoPress()
    {
        ApplyConfigAndToggle();
    }

    #endregion

    #region 窗口消息处理（全局热键）

    protected override void WndProc(ref Message m)
    {
        if (_globalHotkey != null && _globalHotkey.ProcessMessage(ref m))
        {
            return;
        }
        base.WndProc(ref m);
    }

    #endregion

    #region 窗口关闭/退出

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            this.Hide();
            notifyIcon?.ShowBalloonTip(2000, "提示", "程序已最小化到托盘，双击图标恢复窗口", ToolTipIcon.Info);
            return;
        }

        LogService.Info("程序正在退出...");
        _autoPressService?.Dispose();
        _ttsService?.Dispose();
        _globalHotkey?.Dispose();
        notifyIcon?.Dispose();
        base.OnFormClosing(e);
    }

    #endregion
}
