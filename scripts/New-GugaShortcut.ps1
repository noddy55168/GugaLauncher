param(
    [Parameter(Mandatory=$true)][string]$Root,
    [Parameter(Mandatory=$true)][int]$SetupExitCode,
    [ValidateSet("en","zh-TW","zh-CN")][string]$Language="zh-TW"
)
# 只有 C# 設定與驗證成功後才產生本程式的捷徑；完全不搜尋或修改原版捷徑。
$ErrorActionPreference='Stop'
function ShortcutText($tw,$en,$cn){if($Language -eq 'en'){$en}elseif($Language -eq 'zh-CN'){$cn}else{$tw}}
if($SetupExitCode -ne 0) { return }
$Root=[IO.Path]::GetFullPath($Root)
$config=Get-Content -LiteralPath (Join-Path $Root 'app\settings.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$sourceIcon=Join-Path $config.XxmiFolder 'Themes\Default\Shortcuts\EFMI.ico'
$launcher=Join-Path $Root 'scripts\QuickStart.ps1'
$icon=Join-Path $Root 'GugaEFMI.ico'
$link=Join-Path $Root 'GugaEFMI.lnk'
foreach($file in @($sourceIcon,$launcher)) {
    if(!(Test-Path -LiteralPath $file -PathType Leaf)) { throw (ShortcutText "無法建立 GugaEFMI，缺少檔案：$file。設定已保留。" "Cannot create GugaEFMI. Missing file: $file. Your settings have been kept." "无法创建 GugaEFMI，缺少文件：$file。设置已保留。") }
}
# 引號不允許進入 -File 的雙引號包圍參數；一般 Windows 檔名本身不允許雙引號。
if($launcher.Contains('"')) { throw (ShortcutText '程式位置含不支援的雙引號。' 'The program path contains an unsupported quotation mark.' '程序路径包含不支持的双引号。') }
Copy-Item -LiteralPath $sourceIcon -Destination $icon -Force
$shell=New-Object -ComObject WScript.Shell
$shortcut=$shell.CreateShortcut($link)
$shortcut.TargetPath=Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
$shortcut.Arguments='-NoProfile -ExecutionPolicy Bypass -File "'+$launcher+'"'
$shortcut.WorkingDirectory=$Root
$shortcut.IconLocation=$icon+',0'
$shortcut.Description=(ShortcutText 'GugaEFMI：透過 C# 協同入口啟動原版 EFMI' 'GugaEFMI: launch EFMI through the C# coordinator' 'GugaEFMI：通过 C# 协同工具启动原版 EFMI')
$shortcut.WindowStyle=1
$shortcut.Save()
$check=$shell.CreateShortcut($link)
if($check.TargetPath -ne $shortcut.TargetPath -or $check.Arguments -ne $shortcut.Arguments -or $check.IconLocation -ne $shortcut.IconLocation) {
    throw (ShortcutText 'GugaEFMI 捷徑讀回檢查失敗，設定已保留。' 'GugaEFMI shortcut verification failed. Your settings have been kept.' 'GugaEFMI 快捷方式验证失败，设置已保留。')
}
Write-Host (ShortcutText '已建立 GugaEFMI 捷徑（終末地圖示）。日常遊玩請雙擊主資料夾內的 GugaEFMI。' 'GugaEFMI shortcut created with the Endfield icon. Double-click GugaEFMI in the main folder to play.' '已创建带有终末地图标的 GugaEFMI 快捷方式。日常游玩请双击主文件夹中的 GugaEFMI。') -ForegroundColor Green
