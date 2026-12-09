using System.Security.Principal;
using System.Text;
using System.Text.Json;
namespace GugaLauncher;
/// <summary>預設僅說明；只有明確 start --live 會走原版 XXMI，bridge 必須持有本次會話。</summary>
internal static class Program
{
    public static int Main(string[] args)
    {
        Console.OutputEncoding=Encoding.UTF8; Console.InputEncoding=Encoding.UTF8;
        try
        {
            if(args.SequenceEqual(new[]{"--self-test"})){OfflineTests.Run();return 0;}
            // Setup 使用本次選擇的語言；其他指令沿用 Setup 保存的語言。
            if(args.Length is 1 or 2 && args[0]=="setup"){SetupText.Select(args.Length==2?args[1]:SetupText.SystemDefault());Setup();return 0;}
            SetupText.SelectSaved();
            if(args.Length==0||args.SequenceEqual(new[]{"--help"})){Help();return 0;}
            if(args.SequenceEqual(new[]{"guide"})){Guide();return 0;}
            if(args.SequenceEqual(new[]{"bridge"})){WindowsHost.Bridge();return 0;}
            if(args.SequenceEqual(new[]{"command"})){Console.WriteLine(Settings.BridgeCommand(Environment.ProcessPath!));return 0;}
            if(args.SequenceEqual(new[]{"check"}))
            {
                ConsoleGuide.Write(SetupText.T("GugaEFMI | 唯讀檢查","GugaEFMI | Read-only check","GugaEFMI | 只读检查"),ConsoleColor.Cyan);
                Console.WriteLine(SetupText.T("檢查已儲存的資料夾與 XXMI 設定；不會開啟 XXMI、官方啟動器或遊戲。","Checks the saved folders and XXMI settings. XXMI, the official launcher, and the game will not be started.","检查已保存的文件夹与 XXMI 设置；不会打开 XXMI、官方启动器或游戏。"));
                WindowsHost.RejectNamed("Endfield");WindowsHost.RejectNamed("XXMI Launcher");
                var settings=Settings.Load();settings.ValidateFiles();settings.ValidateXxmi();
                ConsoleGuide.Write(SetupText.T("OK，設定與前置檢查通過。未開啟 XXMI／官方程序／遊戲，也未測試管理員權限下的原生存取。","OK, settings and preflight checks passed. XXMI, the official launcher, and the game were not started, and administrator-level native access was not tested.","OK，设置与前置检查通过。未打开 XXMI／官方程序／游戏，也未测试管理员权限下的原生访问。"),ConsoleColor.Green);
                return 0;
            }
            if(args.SequenceEqual(new[]{"start","--live"}))
            {
                // 同一使用者／session 跨本版所有路徑共用鎖；不從另一實例接管。
                using var identity=WindowsIdentity.GetCurrent();
                using var gate=new Mutex(false,"Local\\GugaLauncher-Coordinator-"+identity.User!.Value);
                bool owned;
                try{owned=gate.WaitOne(0);}catch(AbandonedMutexException){owned=true;}
                if(!owned)throw new InvalidOperationException(SetupText.T("已有協同流程執行中，不重複啟動。","Another GugaEFMI launch is already in progress. A second one was not started.","已有协同流程正在运行，不会重复启动。"));
                try
                {
                    // 在讀設定或任何其他副作用前就檢查，避免先行打開原版 XXMI。
                    WindowsHost.RejectNamed("Endfield");WindowsHost.RejectNamed("XXMI Launcher");
                    using var host=new WindowsHost(Settings.Load());
                    uint pid=Coordinator.Run(host);
                    Console.WriteLine(SetupText.T($"已建立遊戲 PID {pid}；注入由原版 EFMI 處理，請確認遊戲畫面。",$"Game process created (PID {pid}). EFMI handles mod injection; check in-game that your mods are visible.",$"已创建游戏 PID {pid}；注入由原版 EFMI 处理，请确认游戏画面。"));
                }
                finally{gate.ReleaseMutex();}
                return 0;
            }
            throw new ArgumentException(SetupText.T("不支援的參數；請使用 --help。未啟動任何程序。","Unsupported arguments. Use --help. Nothing was started.","不支持的参数；请使用 --help。未启动任何程序。"));
        }
        catch(Exception error)
        {
            string message=error is OperationCanceledException && args.FirstOrDefault() is "start" or "bridge"?SetupText.T("協同等待逾時，已停止；不會延遲建立遊戲。","Timed out waiting for XXMI. Stopped; the game will not be created late.","协同等待超时，已停止；不会延迟创建游戏。"):error.Message;
            Console.Error.WriteLine(SetupText.T("已停止：","Stopped: ","已停止：")+(args.FirstOrDefault() is "setup" or "check"?SetupText.Error(error):message));
            // XXMI 的 CUSTOM 會隱藏 stdout/stderr；錯誤仍留在本版本機日誌。
            if(args.Length>0&&args[0] is "start" or "bridge")
            {
                try{File.AppendAllText(Path.Combine(AppContext.BaseDirectory,"local-errors.log"),DateTimeOffset.Now.ToString("o")+" "+message+Environment.NewLine);}
                catch(IOException){}catch(UnauthorizedAccessException){}
            }
            return 1;
        }
    }
    private static void Help()=>Console.WriteLine(SetupText.T(
        "GugaLauncher C# 協同工具\nsetup [en|zh-TW|zh-CN]：保存安裝位置與介面語言，並顯示 XXMI 設定說明\nguide：顯示逐步設定說明\ncommand：顯示要貼入「启动命令」的整行文字\ncheck：唯讀檢查，不啟動程序\n--self-test：離線假宿主測試\nstart --live：前置防重複檢查後呼叫原版 XXMI\nbridge：僅供本次 XXMI 回呼，不可直接使用\n請勿直接按原版 XXMI 啟動鈕繞過前置入口。原版自身的關閉遊戲行為未修改。",
        "GugaLauncher C# coordinator\nsetup [en|zh-TW|zh-CN]: save installation folders and interface language, then show XXMI setup instructions\nguide: show step-by-step setup instructions\ncommand: show the full line to paste into Launch Command\ncheck: read-only check; starts nothing\n--self-test: offline tests with a simulated host\nstart --live: run preflight checks, then call the original XXMI\nbridge: XXMI callback for the current launch only; do not run it directly\nDo not use the original XXMI Start button to bypass these checks. XXMI's own game-closing behavior is unchanged.",
        "GugaLauncher C# 协同工具\nsetup [en|zh-TW|zh-CN]：保存安装位置与界面语言，并显示 XXMI 设置说明\nguide：显示分步设置说明\ncommand：显示要粘贴到“启动命令”的整行文字\ncheck：只读检查，不启动程序\n--self-test：离线模拟测试\nstart --live：前置防重复检查后调用原版 XXMI\nbridge：仅供本次 XXMI 回调，不可直接使用\n请勿直接点击原版 XXMI 的启动按钮绕过前置入口。原版自身的关闭游戏行为未修改。"));
    private static void Setup()
    {
        ConsoleGuide.Write(SetupText.T("GugaEFMI | 首次設定","GugaEFMI | First-time setup","GugaEFMI | 首次设置"),ConsoleColor.Cyan);
        ConsoleGuide.Write(SetupText.T("[1/3] 指定三個安裝資料夾","[1/3] Select three installation folders","[1/3] 指定三个安装文件夹"),ConsoleColor.Cyan);
        Console.WriteLine(SetupText.T("請輸入資料夾，不是 .exe；可貼上含雙引號的路徑。Enter 留空取消。\n","Enter folder paths, not .exe files. Quoted paths are accepted. Press Enter on a blank line to cancel.\n","请输入文件夹路径，而不是 .exe 文件。可粘贴带双引号的路径。直接按 Enter 可取消。\n"));
        string Folder(string label,string example)
        {
            ConsoleGuide.Write("\n"+label,ConsoleColor.Yellow);
            Console.WriteLine(SetupText.T("範例：","Example: ","示例：")+example+SetupText.T("（僅示意，請輸入自己的實際安裝位置）"," (example only; enter your own installation path)","（仅供参考，请输入自己的实际安装位置）"));
            ConsoleGuide.Write(SetupText.T("實際資料夾：","Your folder: ","实际文件夹："),ConsoleColor.Yellow,false);string text=Console.ReadLine()?.Trim().Trim('"')??"";
            if(text.Length==0)throw new InvalidOperationException(SetupText.T("已取消設定。","Setup cancelled.","已取消设置。"));
            return Path.GetFullPath(text);
        }
        var settings=new Settings(Folder(SetupText.T("① XXMI 根目錄（內含 Resources 資料夾）","① XXMI root folder (contains Resources)","① XXMI 根目录（包含 Resources 文件夹）"),@"C:\XXMI Launcher"),Folder(SetupText.T("② Endfield 目錄（內含 Endfield.exe）","② Endfield folder (contains Endfield.exe)","② Endfield 目录（包含 Endfield.exe）"),@"C:\Arknights Endfield"),Folder(SetupText.T("③ GRYPHLINK 目錄（內含 Launcher.exe）","③ GRYPHLINK folder (contains Launcher.exe)","③ GRYPHLINK 目录（包含 Launcher.exe）"),@"C:\GRYPHLINK"),SetupText.Language);
        settings.ValidateFiles();_=settings.Command;
        // 不修改 XXMI；重設時只備份自己的設定，避免覆蓋使用者原有資料。
        if(File.Exists(Settings.FilePath))
            File.Copy(Settings.ExistingFile(Settings.FilePath),Settings.FilePath+".backup-"+Guid.NewGuid().ToString("N"));
        File.WriteAllText(Settings.FilePath,JsonSerializer.Serialize(settings,new JsonSerializerOptions{WriteIndented=true,IgnoreReadOnlyProperties=true}),new UTF8Encoding(false));
        ConsoleGuide.Write(SetupText.T("\n三個路徑已儲存。接著請在 XXMI 介面設定。","\nPaths saved. Next, configure XXMI.","\n三个路径已保存。接下来请在 XXMI 中设置。"),ConsoleColor.Green);
        Guide();
        ReviewSetup(Console.In,Console.Out,()=>
        {
            // XXMI 的設定需先儲存並正常退出；不替玩家終止它。
            WindowsHost.RejectNamed("Endfield");WindowsHost.RejectNamed("XXMI Launcher");
            settings.ValidateFiles();settings.ValidateXxmi();
        });
    }

    /// <summary>同一視窗按 Enter 檢查，失敗保留流程供修正後重試；輸入結束即取消。</summary>
    internal static void ReviewSetup(TextReader input,TextWriter output,Action validate)
    {
        while(true)
        {
            ConsoleGuide.Write(SetupText.T("\n按 Enter 檢查設定；輸入 Q 取消：","\nPress Enter to check the settings, or type Q to cancel: ","\n按 Enter 检查设置，或输入 Q 取消："),ConsoleColor.Yellow,output:output);
            string? answer=input.ReadLine();
            if(answer is null || answer.Trim().Equals("Q",StringComparison.OrdinalIgnoreCase))
                throw new OperationCanceledException(SetupText.T("已取消檢查，已儲存的路徑會保留。","Check cancelled. Your saved paths have been kept.","已取消检查，已保存的路径会保留。"));
            try{validate();}
            catch(Exception error) when(error is InvalidOperationException or InvalidDataException or IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException or FormatException or ArgumentException)
            {ConsoleGuide.Write(SetupText.T("尚未完成：","Check failed: ","尚未完成：")+SetupText.Error(error),ConsoleColor.Red,output:output);continue;}
            ConsoleGuide.Write(SetupText.T("OK，基本設定檢查通過。接著會建立 GugaEFMI 捷徑。","OK, setup checks passed. The GugaEFMI shortcut will now be created.","OK，基本设置检查通过。接下来将创建 GugaEFMI 快捷方式。"),ConsoleColor.Green,output:output);
            return;
        }
    }

    /// <summary>顯示與目前執行檔位置一致的命令及彩色首次設定指引。</summary>
    private static void Guide()=>ConsoleGuide.Show(Settings.BridgeCommand(Environment.ProcessPath!));
}
