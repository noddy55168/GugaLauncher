using System.Text.Json;
namespace GugaLauncher;

/// <summary>只保存協同所需的安裝資料夾與介面語言，不包含 mod、注入器或 XXMI 設定副本。舊設定檔沒有 Language 時沿用系統語言。</summary>
internal sealed record Settings(string XxmiFolder, string GameFolder, string OfficialFolder, string? Language=null)
{
    public static string FilePath => Path.Combine(AppContext.BaseDirectory,"settings.json");
    public string XxmiExe => ExistingFile(Path.Combine(XxmiFolder,"Resources","Bin","XXMI Launcher.exe"));
    public string GameExe => ExistingFile(Path.Combine(GameFolder,"Endfield.exe"));
    public string LauncherExe => ExistingFile(Path.Combine(OfficialFolder,"Launcher.exe"));
    public string OfficialExe => Directory.EnumerateDirectories(OfficialFolder)
        .Select(p => (Path:p, Version:Version.TryParse(Path.GetFileName(p),out var v)?v:null))
        .Where(p=>p.Version is not null && File.Exists(Path.Combine(p.Path,"Games.exe")))
        .OrderByDescending(p=>p.Version).Select(p=>ExistingFile(Path.Combine(p.Path,"Games.exe"))).FirstOrDefault()
        ?? throw new InvalidDataException(SetupText.T("找不到官方版本資料夾中的 Games.exe。","Games.exe was not found in the official launcher's version folders.","在官方启动器的版本文件夹中找不到 Games.exe。"));
    public static Settings Load()
    {
        if(!File.Exists(FilePath)) throw new InvalidDataException(SetupText.T("尚未設定，請先執行 Setup.cmd。","Setup has not been completed. Run Setup.cmd first.","尚未设置，请先运行 Setup.cmd。"));
        return JsonSerializer.Deserialize<Settings>(File.ReadAllText(ExistingFile(FilePath)))
            ?? throw new InvalidDataException(SetupText.T("請先執行 Setup.cmd。","Run Setup.cmd first.","请先运行 Setup.cmd。"));
    }
    public void ValidateFiles(){ _=XxmiExe;_=GameExe;_=LauncherExe;_=OfficialExe; }
    /// <summary>拒絕重新解析點，不將使用者路徑拼入 shell 命令。</summary>
    public static string ExistingFile(string path)
    {
        path=Path.GetFullPath(path);
        if(!File.Exists(path)) throw new FileNotFoundException(SetupText.T("找不到必要檔案：","Required file not found: ","找不到必要文件：")+path,path);
        for(string? p=path;p is not null;p=Path.GetDirectoryName(p))
            if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0) throw new InvalidDataException(SetupText.T("不接受連結路徑：","Linked paths are not supported: ","不支持链接路径：")+p);
        return path;
    }
    /// <summary>CUSTOM 經 cmd 解釋，拒絕有環境展開或特殊 shell 字元的程式位置。</summary>
    public static string BridgeCommand(string exe)
    {
        if(exe.IndexOfAny(['%','!','^','&','|','<','>','\r','\n','"'])>=0)
            throw new InvalidDataException(SetupText.T("協同工具路徑含特殊 shell 字元，請改放一般資料夾。","The coordinator path contains shell metacharacters. Move the tool to a folder with a simpler name.","协同工具的路径包含特殊 shell 字符，请将工具放入普通文件夹。"));
        return '"'+exe+"\" bridge";
    }
    public string Command => BridgeCommand(Environment.ProcessPath!);
    /// <summary>唯讀確認原版 UI 已完成設定；不代寫 XXMI 的簽章或設定。</summary>
    public void ValidateXxmi()
    {
        using var doc=JsonDocument.Parse(File.ReadAllText(ExistingFile(Path.Combine(XxmiFolder,"XXMI Launcher Config.json"))));
        var root=doc.RootElement;var imp=root.GetProperty("Importers").GetProperty("EFMI").GetProperty("Importer");
        string Read(string key)=>imp.GetProperty(key).GetString()??"";
        if(root.GetProperty("Launcher").GetProperty("auto_update").GetBoolean())
            throw new InvalidDataException(SetupText.T("原型需要先在 XXMI 關閉自動更新，避免受測版本在協同途中改變。","Uncheck Auto Update under Launcher so the version cannot change during startup.","请先在 XXMI 中关闭自动更新，避免启动时版本发生变化。"));
        if(Read("game_launch")!="CUSTOM" || Read("start_method")!="NATIVE" || Read("xxmi_dll_inject_mode")!="DIRECT")
            throw new InvalidDataException(SetupText.T("請依 Instructions.cmd 設定：「通用」的「游戏启动」=自定义、「启动方式」=Native；「EFMI」的「XXMI DLL 注入模式」=注入。启动方式僅在暫選「直接」時顯示。","Under General → Launch Settings, temporarily set Game Launch to Direct, set Game Executable Run Method to Native, then switch Game Launch back to Custom. Under EFMI, set XXMI DLL Injection Mode to Direct.","请在“通用”中将“游戏启动”设为“自定义”、“启动方式”设为 Native（仅暂选“直接”时可见）；在 EFMI 中将“XXMI DLL 注入模式”设为“注入”。"));
        if(Read("custom_launch")!=Command || string.IsNullOrWhiteSpace(Read("custom_launch_signature")))
            throw new InvalidDataException(SetupText.T("請將 Instructions.cmd 顯示的完整命令貼到「通用」→「启动命令」，包含雙引號與 bridge；完成後正常退出 XXMI 再檢查。","Paste the full command shown above or by Instructions.cmd into General → Launch Settings → Launch Command, including the quotes and bridge. Exit XXMI normally and check again.","将上方或 Instructions.cmd 显示的完整命令粘贴到“通用”→“启动命令”，包括双引号和 bridge；正常退出 XXMI 后再次检查。"));
        if(!Path.GetFullPath(Read("game_folder")).Equals(Path.GetFullPath(GameFolder),StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(SetupText.T("XXMI 遊戲資料夾與協同設定不符。","The XXMI game folder does not match the folder entered during setup.","XXMI 游戏文件夹与协同工具的设置不一致。"));
        if(imp.GetProperty("process_timeout").GetInt32()<60) throw new InvalidDataException(SetupText.T("請將「通用」→「游戏进程启动等待超时」設為 60 或更大。","Under General → Launch Settings, set Game Process Launch Wait Timeout to at least 60 seconds.","请将“通用”→“游戏进程启动等待超时”设为 60 秒或更长。"));
        foreach(string key in new[]{"run_pre_launch_enabled","run_post_load_enabled","extra_libraries_enabled"})
            if(imp.TryGetProperty(key,out var value)&&value.ValueKind==JsonValueKind.True)
                throw new InvalidDataException(SetupText.T("原型請先在 XXMI 關閉額外命令／DLL：","Under Advanced, uncheck "+ (key switch {"run_pre_launch_enabled"=>"Pre-Launch Command", "run_post_load_enabled"=>"Post-Load Command", _=>"Inject Libraries"})+". Setting: ","请先在 XXMI 中关闭额外命令或 DLL 选项：")+key);
        string version=System.Diagnostics.FileVersionInfo.GetVersionInfo(XxmiExe).FileVersion??"";
        // 不限制版本：只在非已驗證版本時提示，實際設定欄位錯誤才會擋下。
        if(version!=VerifiedXxmiVersion)
            ConsoleGuide.Write(SetupText.T($"提示：偵測到 XXMI {version}，已驗證版本為 {VerifiedXxmiVersion}；仍會繼續。若啟動異常，請先回報此版本。",$"Note: detected XXMI {version}; verified version is {VerifiedXxmiVersion}. Continuing anyway. If startup fails, report this version.",$"提示：检测到 XXMI {version}，已验证版本为 {VerifiedXxmiVersion}；仍会继续。若启动异常，请先反馈此版本。"),ConsoleColor.DarkYellow);
    }
    public const string VerifiedXxmiVersion="2.4.9.0";
}
