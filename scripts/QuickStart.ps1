# Quick Start 始終先進入協同前置檢查，不直接啟動 XXMI 或獨立 bridge。
$ErrorActionPreference='Stop'
# 腳本位於 scripts；應用程式與玩家設定仍位於專案根目錄的 app。
$Root=Split-Path -Parent $PSScriptRoot
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
# 介面語言沿用 Setup 保存的設定；讀不到時依 Windows 介面語言，非中文一律英文。
$lang=$null
try {
 $settingsPath=Join-Path $Root 'app\settings.json'
 if(Test-Path -LiteralPath $settingsPath -PathType Leaf) {
   $saved=(Get-Content -LiteralPath $settingsPath -Raw -Encoding UTF8 | ConvertFrom-Json).Language
   if(@('en','zh-TW','zh-CN') -contains $saved) { $lang=$saved }
 }
} catch {}
if(!$lang) {
 $ui=[Globalization.CultureInfo]::CurrentUICulture.Name
 $lang=if($ui -notlike 'zh*'){'en'}elseif($ui -match 'Hant|-TW$|-HK$|-MO$'){'zh-TW'}else{'zh-CN'}
}
function Local($tw,$en,$cn){if($lang -eq 'en'){$en}elseif($lang -eq 'zh-CN'){$cn}else{$tw}}
try {
 # 先檢查交付檔案，再進行設定或提權，避免原始碼下載被誤當作可執行包。
 $appPath=Join-Path $Root 'app\GugaLauncher.exe'
 if(!(Test-Path -LiteralPath $appPath -PathType Leaf)) {
   throw (Local '缺少 app\GugaLauncher.exe。若下載的是 GitHub 原始碼，請先建置，或改從 Releases 下載完整程式 ZIP 並全部解壓。建置方式請見 docs/repository-layout.md。' 'Missing app\GugaLauncher.exe. If you downloaded the GitHub source, build it first, or download the complete Release ZIP and extract all files. See docs/repository-layout.md for build steps.' '缺少 app\GugaLauncher.exe。若下载的是 GitHub 源代码，请先构建，或改从 Releases 下载完整程序 ZIP 并全部解压。构建方式请见 docs/repository-layout.md。')
 }
 $identity=[Security.Principal.WindowsIdentity]::GetCurrent()
 $admin=([Security.Principal.WindowsPrincipal]::new($identity)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
 if(!$admin) {
   $arguments='-NoProfile -ExecutionPolicy Bypass -File "'+$PSCommandPath+'"'
   Write-Host (Local '正在要求管理員權限（UAC）；核准後會交接到啟動視窗。' 'Requesting administrator access (UAC). After approval, a new launch window takes over.' '正在请求管理员权限（UAC）；批准后会交接到启动窗口。') -ForegroundColor Yellow
   # 交接後結束此啟動視窗，不讓未提權視窗持續等待。
   Start-Process -FilePath "$PSHOME\powershell.exe" -Verb RunAs -ArgumentList $arguments
   exit
 }
 Write-Host (Local 'GugaEFMI | 正在檢查並啟動遊戲…' 'GugaEFMI | Checking and starting the game...' 'GugaEFMI | 正在检查并启动游戏…') -ForegroundColor Cyan
 Write-Host (Local '遊戲程序建立成功後，本視窗會自動關閉；mod 由原版 EFMI 載入。' 'This window closes automatically once the game process is created. EFMI loads your mods.' '游戏进程创建成功后，本窗口会自动关闭；mod 由原版 EFMI 加载。') -ForegroundColor DarkGray
 & $appPath start --live
 # 只在成功結束時關閉；非零結束碼留住畫面，避免錯誤一閃而過。
 if($LASTEXITCODE -eq 0) { exit 0 }
 Write-Host (Local '啟動未完成，請依上方訊息處理後再試。' 'Startup did not complete. Follow the message above, then try again.' '启动未完成，请按上方提示处理后再试。') -ForegroundColor Yellow
} catch { Write-Host ((Local '無法啟動：' 'Cannot start: ' '无法启动：')+$_.Exception.Message) -ForegroundColor Red }
Write-Host (Local '按任意鍵結束視窗。' 'Press any key to close this window.' '按任意键关闭窗口。')
# 重導向輸入（例如離線驗證）時不等待按鍵；一般玩家視窗仍保留提示。
if(![Console]::IsInputRedirected) { [void][Console]::ReadKey($true) }
