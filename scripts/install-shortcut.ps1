$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$exePath = Join-Path $projectRoot 'dist\BenLiTie.release.exe'
$desktop = [Environment]::GetFolderPath('Desktop')
$appName = ([char]0x7B28) + ([char]0x5229) + ([char]0x8D34)
$shortcutPath = Join-Path $desktop ($appName + '.lnk')

if (-not (Test-Path -LiteralPath $exePath)) { throw "找不到程序：$exePath" }

$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $exePath
$shortcut.WorkingDirectory = Split-Path -Parent $exePath
$shortcut.IconLocation = "$exePath,0"
$shortcut.Description = $appName
$shortcut.Save()

Write-Host "已创建桌面快捷方式：$shortcutPath"
