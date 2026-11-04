# 語言只傳給本次設定與捷徑腳本，不修改已儲存的安裝位置或系統語言。
$ErrorActionPreference='Stop'
$Root=Split-Path -Parent $PSScriptRoot
[Console]::InputEncoding=[Text.UTF8Encoding]::new($false)
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
Write-Host "1. English`n2. 繁體中文`n3. 简体中文" -ForegroundColor Cyan
do {
    Write-Host 'Select language / 選擇語言 / 选择语言 [1-3]: ' -NoNewline
    $choice=[Console]::ReadLine()
    if($null -eq $choice){exit 1}
    $lang=@{'1'='en';'2'='zh-TW';'3'='zh-CN'}[$choice.Trim()]
} until($lang)
function Local($tw,$en,$cn){if($lang -eq 'en'){$en}elseif($lang -eq 'zh-CN'){$cn}else{$tw}}
$code=1
try {
    $appPath=Join-Path $Root 'app\GugaLauncher.exe'
    if(!(Test-Path -LiteralPath $appPath -PathType Leaf)) {
        throw (Local '缺少 app\GugaLauncher.exe。請完整解壓 Release ZIP；若使用原始碼，請依 docs/repository-layout.md 建置。' 'Missing app\GugaLauncher.exe. Extract the complete Release ZIP, or build the source as described in docs/repository-layout.md.' '缺少 app\GugaLauncher.exe。请完整解压 Release ZIP；若使用源代码，请按 docs/repository-layout.md 构建。')
    }
    & $appPath setup $lang
    $code=$LASTEXITCODE
    if($code -eq 0){ & (Join-Path $PSScriptRoot 'New-GugaShortcut.ps1') -Root $Root -SetupExitCode 0 -Language $lang }
}
catch {
    $code=1
    $detail=if($_.Exception -is [System.Management.Automation.RuntimeException] -and $_.FullyQualifiedErrorId -eq $_.Exception.Message){$_.Exception.Message}else{(Local '請檢查檔案及資料夾存取權限。' 'Check the files and folder permissions.' '请检查文件和文件夹的访问权限。')+' ('+$_.Exception.GetType().Name+')'}
    Write-Host ((Local '設定未完成：' 'Setup incomplete: ' '设置未完成：')+$detail) -ForegroundColor Red
}
Write-Host (Local '按任意鍵結束視窗。' 'Press any key to close this window.' '按任意键关闭窗口。') -ForegroundColor Yellow
if(![Console]::IsInputRedirected){[void][Console]::ReadKey($true)}
exit $code
