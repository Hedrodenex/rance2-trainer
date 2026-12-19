[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$sourceDir = Join-Path $projectRoot 'src'
$buildDir = Join-Path $projectRoot 'build'
New-Item -ItemType Directory -Path $buildDir -Force | Out-Null

$frameworkCompiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if (Test-Path -LiteralPath $frameworkCompiler) {
    $csc = $frameworkCompiler
} else {
    $command = Get-Command csc.exe -ErrorAction SilentlyContinue
    if (-not $command) {
        throw '找不到 .NET Framework C# 编译器 csc.exe。请先安装 .NET Framework 4.x。'
    }
    $csc = $command.Source
}

$trainerOut = Join-Path $buildDir 'R2Trainer.exe'
$trainerSources = @(
    (Join-Path $sourceDir 'AssemblyInfo.cs'),
    (Join-Path $sourceDir 'R2SaveFile.cs'),
    (Join-Path $sourceDir 'R2SaveWriter.cs'),
    (Join-Path $sourceDir 'R2ProcessGuard.cs'),
    (Join-Path $sourceDir 'R2GameRules.cs'),
    (Join-Path $sourceDir 'R2BackupHistory.cs'),
    (Join-Path $sourceDir 'R2Equipment.cs'),
    (Join-Path $sourceDir 'R2Diagnostics.cs'),
    (Join-Path $sourceDir 'R2Progress.cs'),
    (Join-Path $sourceDir 'R2StoryItems.cs'),
    (Join-Path $sourceDir 'R2Trainer.cs')
)
$trainerArgs = @(
    '/nologo',
    '/optimize+',
    '/codepage:65001',
    '/target:winexe',
    '/platform:anycpu',
    "/out:$trainerOut",
    "/win32manifest:$(Join-Path $sourceDir 'app.manifest')",
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll'
) + $trainerSources

& $csc @trainerArgs
if ($LASTEXITCODE -ne 0) {
    throw "R2Trainer 编译失败，退出码 $LASTEXITCODE。"
}

$checkOut = Join-Path $buildDir 'R2Check.exe'
$checkSources = @(
    (Join-Path $sourceDir 'AssemblyInfo.cs'),
    (Join-Path $sourceDir 'R2SaveFile.cs'),
    (Join-Path $sourceDir 'R2SaveWriter.cs'),
    (Join-Path $sourceDir 'R2Check.cs')
)
$checkArgs = @(
    '/nologo',
    '/optimize+',
    '/codepage:65001',
    '/target:exe',
    '/platform:anycpu',
    "/out:$checkOut",
    '/r:System.dll',
    '/r:System.Core.dll'
) + $checkSources

& $csc @checkArgs
if ($LASTEXITCODE -ne 0) {
    throw "R2Check 编译失败，退出码 $LASTEXITCODE。"
}

Write-Output "已生成：$trainerOut"
Write-Output "已生成：$checkOut"
