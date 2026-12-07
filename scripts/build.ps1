$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$distDir = Join-Path $projectRoot 'dist'
$sourceFile = Join-Path $projectRoot 'src\BenLiTie.cs'
$installerSource = Join-Path $projectRoot 'src\Installer.cs'
$zhibaiWhite = Join-Path $projectRoot 'assets\zhibai-white.png'
$zhibaiRed = Join-Path $projectRoot 'assets\zhibai-red.png'
$zhibaiYellow = Join-Path $projectRoot 'assets\zhibai-yellow.png'
$zhibaiBlue = Join-Path $projectRoot 'assets\zhibai-blue.png'
$zhibaiGreen = Join-Path $projectRoot 'assets\zhibai-green.png'
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw 'The 64-bit .NET Framework C# compiler was not found.'
}

New-Item -ItemType Directory -Force -Path $distDir | Out-Null

$asciiExe = Join-Path $distDir 'BenLiTie.release.exe'
& $compiler /nologo /target:winexe /optimize+ /codepage:65001 "/out:$asciiExe" `
    "/resource:$zhibaiWhite,Zhibai.White.png" "/resource:$zhibaiRed,Zhibai.Red.png" `
    "/resource:$zhibaiYellow,Zhibai.Yellow.png" "/resource:$zhibaiBlue,Zhibai.Blue.png" `
    "/resource:$zhibaiGreen,Zhibai.Green.png" /reference:System.dll /reference:System.Core.dll `
    /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Runtime.Serialization.dll $sourceFile
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE" }

$installerExe = Join-Path $distDir 'BenLiTie-Setup.exe'
& $compiler /nologo /target:winexe /optimize+ /codepage:65001 "/out:$installerExe" `
    "/resource:$asciiExe,BenLiTie.Payload.exe" /reference:System.dll /reference:System.Core.dll `
    /reference:System.Windows.Forms.dll /reference:Microsoft.CSharp.dll $installerSource
if ($LASTEXITCODE -ne 0) { throw "Installer build failed with exit code $LASTEXITCODE" }

Write-Host "Built app: $asciiExe"
Write-Host "Built installer: $installerExe"
