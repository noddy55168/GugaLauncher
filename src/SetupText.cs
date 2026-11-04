using System.Globalization;
using System.Text.Json;
namespace GugaLauncher;

/// <summary>語言限本次設定程序；不寫入玩家設定，不改變實際啟動流程。</summary>
internal static class SetupText
{
    private static string language="zh-TW";
    public static void Select(string value)
    {
        language=value switch {"en" or "zh-TW" or "zh-CN"=>value,_=>throw new ArgumentException("Unsupported setup language.")};
        CultureInfo.CurrentUICulture=CultureInfo.GetCultureInfo(language);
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
