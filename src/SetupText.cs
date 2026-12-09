using System.Globalization;
using System.Text.Json;
namespace GugaLauncher;

/// <summary>介面語言：Setup 選擇後保存在 settings.json，Check／Instructions／啟動流程沿用；只影響顯示文字，不改變協同流程。</summary>
internal static class SetupText
{
    private static string language="zh-TW";
    public static string Language=>language;
    public static bool IsSupported(string? value)=>value is "en" or "zh-TW" or "zh-CN";
    public static void Select(string value)
    {
        if(!IsSupported(value)) throw new ArgumentException("Unsupported language. Use en, zh-TW or zh-CN.");
        language=value;
        CultureInfo.CurrentUICulture=CultureInfo.GetCultureInfo(language);
    }

    /// <summary>尚未保存語言時依 Windows 介面語言推定；非中文一律英文。</summary>
    public static string SystemDefault()
    {
        string name=CultureInfo.CurrentUICulture.Name;
        if(!name.StartsWith("zh",StringComparison.OrdinalIgnoreCase)) return "en";
        return name.Contains("Hant",StringComparison.OrdinalIgnoreCase) || name.EndsWith("-TW",StringComparison.OrdinalIgnoreCase)
            || name.EndsWith("-HK",StringComparison.OrdinalIgnoreCase) || name.EndsWith("-MO",StringComparison.OrdinalIgnoreCase) ? "zh-TW" : "zh-CN";
    }

    /// <summary>只為顯示語言讀取已保存設定；讀取失敗不阻擋流程，實際設定仍由 Settings.Load 嚴格驗證。</summary>
    public static void SelectSaved()
    {
        string? saved=null;
        try
        {
            if(File.Exists(Settings.FilePath))
            {
                using var doc=JsonDocument.Parse(File.ReadAllText(Settings.FilePath));
                if(doc.RootElement.ValueKind==JsonValueKind.Object && doc.RootElement.TryGetProperty("Language",out var value) && value.ValueKind==JsonValueKind.String)
                    saved=value.GetString();
            }
        }
        catch(IOException){}catch(UnauthorizedAccessException){}catch(JsonException){}
        Select(IsSupported(saved)?saved!:SystemDefault());
    }

    public static string T(string traditional,string english,string simplified)=>language switch
    { "en"=>english,"zh-CN"=>simplified,_=>traditional };

    // 系統元件未必有對應語言資源；保留錯誤類型／代碼供回報，用所選語言說明下一步。
    public static string Error(Exception e)
    {
        if(e.TargetSite?.DeclaringType?.Assembly==typeof(SetupText).Assembly) return e.Message;
        var reason=e switch {
            JsonException or KeyNotFoundException or InvalidOperationException or FormatException => T("請檢查 XXMI 設定檔的格式與欄位。","Check the format and fields of the XXMI configuration file.","请检查 XXMI 配置文件的格式与字段。"),
            UnauthorizedAccessException => T("無法存取檔案或資料夾，請檢查權限。","Access denied. Check file and folder permissions.","无法访问文件或文件夹，请检查权限。"),
            _=>T("請檢查路徑、檔案與存取權限。","Check the paths, files, and access permissions.","请检查路径、文件和访问权限。")
        };
        return $"{reason} ({e.GetType().Name}, 0x{e.HResult:X8})";
    }
}
