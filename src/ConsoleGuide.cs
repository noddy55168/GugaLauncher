namespace GugaLauncher;

/// <summary>以主控台色彩凸顯操作；重導向與測試輸出維持純文字，不加入 ANSI 控制字元。</summary>
internal static class ConsoleGuide
{
    public static void Write(string text, ConsoleColor color, bool newLine=true, TextWriter? output=null)
    {
        output ??= Console.Out;
        bool useColor=ReferenceEquals(output,Console.Out) && !Console.IsOutputRedirected;
        ConsoleColor previous=default;
        if(useColor){previous=Console.ForegroundColor;Console.ForegroundColor=color;}
        try {if(newLine)output.WriteLine(text);else output.Write(text);}
        finally {if(useColor)Console.ForegroundColor=previous;}
    }

    /// <summary>依步驟分組，讓設定名稱與可複製命令各自獨立，不混入內部列舉名稱。</summary>
    public static void Show(string command)
    {
        Write(SetupText.T("\n[2/3] 在 XXMI 完成設定","\n[2/3] Configure XXMI","\n[2/3] 在 XXMI 中完成设置"),ConsoleColor.Cyan);
        Console.WriteLine(SetupText.T("選擇 EFMI → 齒輪「设置」。請依下列頁籤調整：\n","Select EFMI and open Settings (gear icon). Configure these tabs:\n","选择 EFMI，点击齿轮打开“设置”。请按以下标签页调整：\n"));
        Write(SetupText.T("通用 → 启动设置","General → Launch Settings","通用 → 启动设置"),ConsoleColor.Cyan);
        Console.WriteLine(SetupText.T("  先將「游戏启动」暫選「直接」，把「启动方式」設為 Native。","  Temporarily set Game Launch to Direct, then set Game Executable Run Method to Native.","  先将“游戏启动”暂时设为“直接”，再将“启动方式”设为 Native。"));
        Write(SetupText.T("  再將「游戏启动」改回「自定义」。Native 欄位隨後隱藏，屬正常。","  Switch Game Launch back to Custom. Game Executable Run Method will be hidden; this is expected.","  再将“游戏启动”改回“自定义”。此时 Native 字段会隐藏，这是正常现象。"),ConsoleColor.Yellow);
        Console.WriteLine(SetupText.T("  「启动命令」貼上下面整行（保留雙引號與最後的 bridge）：\n","  Paste the entire line below into Launch Command, including the quotes and the final word bridge:\n","  将下面一整行粘贴到“启动命令”，保留双引号和末尾的 bridge：\n"));
        Write(command,ConsoleColor.Yellow);
        Console.WriteLine(SetupText.T("\n  「游戏进程启动等待超时」：60 或更大（秒）。","\n  Set Game Process Launch Wait Timeout to at least 60 seconds.","\n  将“游戏进程启动等待超时”设为 60 秒或更长。"));
        Console.WriteLine(SetupText.T("  「自定义游戏进程可执行文件名称」：不勾選，保留 Endfield.exe。\n","  Leave Custom Game Process Executable Name unchecked and keep Endfield.exe.\n","  不要勾选“自定义游戏进程可执行文件名称”，保留 Endfield.exe。\n"));
        Write("EFMI",ConsoleColor.Cyan);
        Console.WriteLine(SetupText.T("  「XXMI DLL 注入模式」：選「注入」（英文 Direct）。\n","  Set XXMI DLL Injection Mode to Direct.\n","  将“XXMI DLL 注入模式”设为“注入”（Direct）。\n"));
        Write(SetupText.T("启动器","Launcher","启动器"),ConsoleColor.Cyan);
        Console.WriteLine(SetupText.T("  取消勾選「自动更新」。\n","  Uncheck Auto Update.\n","  取消勾选“自动更新”。\n"));
        Write(SetupText.T("高级","Advanced","高级"),ConsoleColor.Cyan);
        Console.WriteLine(SetupText.T("  取消啟用「启动前命令」「加载后命令」「注入库」；不用刪除原有文字。\n","  Uncheck Pre-Launch Command, Post-Load Command, and Inject Libraries. You can keep their existing values.\n","  关闭“启动前命令”“加载后命令”和“注入库”，无需删除已有内容。\n"));
        Write(SetupText.T("啟動時會看到什麼？","What to expect at startup","启动时会看到什么？"),ConsoleColor.Cyan);
        Console.WriteLine(SetupText.T("  UAC 管理員提示：本機協同需要權限存取官方程序，這是預期的提權流程。","  Windows may show a UAC prompt: the coordinator needs administrator access to the official launcher process.","  Windows 可能显示 UAC 管理员提示：协同工具需要管理员权限才能访问官方启动器进程。"));
        Console.WriteLine(SetupText.T("  可能短暫看到兩個視窗：一般視窗交接給管理員視窗，交接後即關閉。","  Two windows may appear briefly while control passes to the administrator window.","  普通窗口将控制权交给管理员窗口时，可能会短暂出现两个窗口。"));
        Console.WriteLine(SetupText.T("  遊戲程序建立成功後，啟動視窗自動關閉；不代表 mod 畫面已驗收。","  The launch window closes once the game process is created. Check in-game to confirm your mods are visible.","  游戏进程创建后，启动窗口会自动关闭。请在游戏内确认 mod 是否生效。"));
        Console.WriteLine(SetupText.T("  啟動失敗或取消 UAC 時保留訊息，按任意鍵關閉。\n","  If startup fails or UAC is cancelled, the message stays visible. Press any key to close.\n","  启动失败或取消 UAC 时会保留提示，按任意键关闭。\n"));
        Write(SetupText.T("防毒／安全提示","Antivirus and security alerts","杀毒软件与安全提示"),ConsoleColor.Yellow);
        Console.WriteLine(SetupText.T("  本工具使用 PowerShell 與管理員權限；原版 EFMI 使用 DLL 注入載入 mod。","  This tool uses PowerShell and administrator access. EFMI loads mods using DLL injection.","  本工具使用 PowerShell 和管理员权限；原版 EFMI 通过 DLL 注入加载 mod。"));
        Console.WriteLine(SetupText.T("  這些行為或未簽章檔案可能觸發安全警示，但警示本身不等於已確認誤報。","  These actions or unsigned files may trigger an alert. Do not assume an alert is a false positive.","  这些行为或未签名文件可能触发安全警报。请勿直接认定为误报。"));
        Console.WriteLine(SetupText.T("  請核對檔案來源、警示名稱與路徑；不確定時先停止並保留訊息。","  Check the file source, alert name, and path. If unsure, stop and keep the message.","  请核对文件来源、警报名称和路径；不确定时请先停止并保留提示。"));
        Write(SetupText.T("  不需要停用防毒或加入整個磁碟排除。","  You do not need to disable antivirus or exclude an entire drive.","  无需关闭杀毒软件或将整个磁盘加入排除列表。"),ConsoleColor.Yellow);
        Write(SetupText.T("\n[3/3] 回到這裡檢查","\n[3/3] Return here to check the settings","\n[3/3] 返回此窗口检查"),ConsoleColor.Cyan);
        Console.WriteLine(SetupText.T("關閉設定視窗並正常退出 XXMI（包含系統匣），再回此視窗按 Enter。","Close Settings and fully exit XXMI, including its system tray icon. Return here and press Enter.","关闭设置窗口并正常退出 XXMI（包括系统托盘），然后返回此窗口按 Enter。"));
        Console.WriteLine(SetupText.T("通過後自動建立 GugaEFMI 捷徑。日常使用 GugaEFMI，不直接按 XXMI 的「启动」。","After the check passes, setup creates the GugaEFMI shortcut. Use it for normal launches instead of the XXMI Start button.","检查通过后会自动创建 GugaEFMI 快捷方式。日常请使用该快捷方式，不要直接点击 XXMI 的“启动”。"));
    }
}
