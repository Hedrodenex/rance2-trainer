[CmdletBinding()]
param(
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'

$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not $SkipBuild) {
    & (Join-Path $projectRoot 'scripts\build.ps1')
    if (-not $? -or $LASTEXITCODE -ne 0) {
        throw '构建失败。'
    }
}

$buildDir = Join-Path $projectRoot 'build'
$checkExe = Join-Path $buildDir 'R2Check.exe'
$trainerExe = Join-Path $buildDir 'R2Trainer.exe'
foreach ($file in $checkExe, $trainerExe) {
    if (-not (Test-Path -LiteralPath $file)) {
        throw "找不到测试所需文件：$file"
    }
}

function Write-Int32 {
    param([byte[]]$Buffer, [int]$Offset, [int]$Value)
    $bytes = [BitConverter]::GetBytes($Value)
    [Array]::Copy($bytes, 0, $Buffer, $Offset, 4)
}

function Set-UInt16 {
    param([byte[]]$Buffer, [int]$Offset, [int]$Value)
    $Buffer[$Offset] = [byte]($Value -band 0xff)
    $Buffer[$Offset + 1] = [byte](($Value -shr 8) -band 0xff)
}

function New-SyntheticSave {
    param([string]$Path)

    $headerSize = 0x1000
    $stackOffset = 0x1000
    $stringOffset = 0x1010
    $pageOffset = 0x1020
    $valueCount = 65536
    $pageSize = $valueCount * 2
    $bytes = New-Object byte[] ($pageOffset + 16 + $pageSize)

    $signature = [Text.Encoding]::ASCII.GetBytes('System3.5 SavaData(c)ALICE-SOFT')
    [Array]::Copy($signature, 0, $bytes, 0, $signature.Length)
    Write-Int32 $bytes 0x20 0x350200
    Write-Int32 $bytes 0x860 $stackOffset
    Write-Int32 $bytes 0x864 $stringOffset
    Write-Int32 $bytes 0x870 $pageOffset
    Write-Int32 $bytes $pageOffset $pageSize
    Write-Int32 $bytes ($pageOffset + 4) 0

    $valueOffset = $pageOffset + 16
    Set-UInt16 $bytes ($valueOffset + 94 * 2) 240
    Set-UInt16 $bytes ($valueOffset + 198 * 2) 7
    Set-UInt16 $bytes ($valueOffset + 95 * 2) 3
    Set-UInt16 $bytes ($valueOffset + 96 * 2) 150
    Set-UInt16 $bytes ($valueOffset + 97 * 2) 1
    Set-UInt16 $bytes ($valueOffset + 98 * 2) 28
    Set-UInt16 $bytes ($valueOffset + 115 * 2) 15
    Set-UInt16 $bytes ($valueOffset + 116 * 2) 15

    [IO.File]::WriteAllBytes($Path, $bytes)
}

$tempRoot = [IO.Path]::GetFullPath((Join-Path ([IO.Path]::GetTempPath()) ('rance2-trainer-tests-' + [Guid]::NewGuid().ToString('N'))))
$systemTemp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
if (-not $tempRoot.StartsWith($systemTemp, [StringComparison]::OrdinalIgnoreCase)) {
    throw '临时测试目录校验失败。'
}

try {
    $gameDir = Join-Path $tempRoot 'game'
    New-Item -ItemType Directory -Path $gameDir -Force | Out-Null
    $savePath = Join-Path $gameDir 'asleep.asd'
    New-SyntheticSave -Path $savePath
    $hashBefore = (Get-FileHash -LiteralPath $savePath -Algorithm SHA256).Hash

    $checkOutput = & $checkExe $savePath --selftest 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "存档逻辑自检失败：$($checkOutput -join [Environment]::NewLine)"
    }
    if (-not (($checkOutput | Out-String) -match '(?m)^selftest=OK\r?$')) {
        throw '存档逻辑自检没有输出 selftest=OK。'
    }

    $hashAfter = (Get-FileHash -LiteralPath $savePath -Algorithm SHA256).Hash
    if ($hashBefore -ne $hashAfter) {
        throw '自检修改了原始合成存档。'
    }

    $frameworkCompiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
    if (-not (Test-Path -LiteralPath $frameworkCompiler)) {
        $command = Get-Command csc.exe -ErrorAction SilentlyContinue
        if (-not $command) {
            throw '找不到 .NET Framework C# 编译器 csc.exe。'
        }
        $frameworkCompiler = $command.Source
    }

    $uiSmokeExe = Join-Path $buildDir 'R2UiSmoke.exe'
    $uiSmokeArgs = @(
        '/nologo',
        '/codepage:65001',
        '/target:exe',
        '/platform:anycpu',
        '/main:R2Trainer.Tests.UiSmoke',
        "/out:$uiSmokeExe",
        '/r:System.dll',
        '/r:System.Core.dll',
        '/r:System.Drawing.dll',
        '/r:System.Windows.Forms.dll',
        (Join-Path $projectRoot 'src\R2SaveFile.cs'),
        (Join-Path $projectRoot 'src\R2SaveWriter.cs'),
        (Join-Path $projectRoot 'src\R2ProcessGuard.cs'),
        (Join-Path $projectRoot 'src\R2GameRules.cs'),
        (Join-Path $projectRoot 'src\R2BackupHistory.cs'),
        (Join-Path $projectRoot 'src\R2Equipment.cs'),
        (Join-Path $projectRoot 'src\R2Diagnostics.cs'),
        (Join-Path $projectRoot 'src\R2Progress.cs'),
        (Join-Path $projectRoot 'src\R2StoryItems.cs'),
        (Join-Path $projectRoot 'src\R2Trainer.cs'),
        (Join-Path $PSScriptRoot 'R2UiSmoke.cs')
    )
    & $frameworkCompiler @uiSmokeArgs
    if ($LASTEXITCODE -ne 0) {
        throw '界面烟雾测试编译失败。'
    }

    $uiOutput = & $uiSmokeExe $gameDir $savePath 2>&1
    if ($LASTEXITCODE -ne 0 -or -not (($uiOutput | Out-String) -match '(?m)^ui=OK\r?$')) {
        throw "界面烟雾测试失败：$($uiOutput -join [Environment]::NewLine)"
    }

    $dpiSmokeExe = Join-Path $buildDir 'R2DpiSmoke.exe'
    $dpiSmokeArgs = @(
        '/nologo',
        '/codepage:65001',
        '/target:winexe',
        '/platform:anycpu',
        '/main:R2Trainer.Tests.DpiSmoke',
        "/out:$dpiSmokeExe",
        '/r:System.dll',
        '/r:System.Core.dll',
        '/r:System.Drawing.dll',
        '/r:System.Windows.Forms.dll',
        "/win32manifest:$(Join-Path $projectRoot 'src\app.manifest')",
        (Join-Path $projectRoot 'src\R2SaveFile.cs'),
        (Join-Path $projectRoot 'src\R2SaveWriter.cs'),
        (Join-Path $projectRoot 'src\R2ProcessGuard.cs'),
        (Join-Path $projectRoot 'src\R2GameRules.cs'),
        (Join-Path $projectRoot 'src\R2BackupHistory.cs'),
        (Join-Path $projectRoot 'src\R2Equipment.cs'),
        (Join-Path $projectRoot 'src\R2Diagnostics.cs'),
        (Join-Path $projectRoot 'src\R2Progress.cs'),
        (Join-Path $projectRoot 'src\R2StoryItems.cs'),
        (Join-Path $projectRoot 'src\R2Trainer.cs'),
        (Join-Path $PSScriptRoot 'R2DpiSmoke.cs')
    )
    & $frameworkCompiler @dpiSmokeArgs
    if ($LASTEXITCODE -ne 0) {
        throw 'DPI 界面烟雾测试编译失败。'
    }
    $dpiResult = Join-Path $tempRoot 'dpi-smoke.txt'
    $dpiShots = Join-Path $tempRoot 'dpi-shot'
    $dpiArguments = '"{0}" "{1}" "{2}" "{3}"' -f $gameDir, $savePath, $dpiShots, $dpiResult
    $dpiProcess = Start-Process -FilePath $dpiSmokeExe -ArgumentList $dpiArguments -PassThru -Wait
    $dpiText = if (Test-Path -LiteralPath $dpiResult) { Get-Content -LiteralPath $dpiResult -Raw } else { '' }
    if ($dpiProcess.ExitCode -ne 0 -or $dpiText -notmatch '(?m)^dpi\.layout=OK\r?$') {
        throw "DPI 界面烟雾测试失败：$dpiText"
    }

    $featureExe = Join-Path $buildDir 'R2FeatureTests.exe'
    $featureArgs = @(
        '/nologo',
        '/codepage:65001',
        '/target:exe',
        '/platform:anycpu',
        '/main:R2Trainer.Tests.FeatureTests',
        "/out:$featureExe",
        '/r:System.dll',
        '/r:System.Core.dll',
        (Join-Path $projectRoot 'src\R2SaveFile.cs'),
        (Join-Path $projectRoot 'src\R2SaveWriter.cs'),
        (Join-Path $projectRoot 'src\R2ProcessGuard.cs'),
        (Join-Path $projectRoot 'src\R2GameRules.cs'),
        (Join-Path $projectRoot 'src\R2BackupHistory.cs'),
        (Join-Path $projectRoot 'src\R2Equipment.cs'),
        (Join-Path $projectRoot 'src\R2Diagnostics.cs'),
        (Join-Path $projectRoot 'src\R2Progress.cs'),
        (Join-Path $projectRoot 'src\R2StoryItems.cs'),
        (Join-Path $PSScriptRoot 'R2FeatureTests.cs')
    )
    & $frameworkCompiler @featureArgs
    if ($LASTEXITCODE -ne 0) {
        throw '功能测试编译失败。'
    }

    $featureOutput = & $featureExe $gameDir $savePath 2>&1
    if ($LASTEXITCODE -ne 0 -or -not (($featureOutput | Out-String) -match '(?m)^features=OK\r?$')) {
        throw "功能测试失败：$($featureOutput -join [Environment]::NewLine)"
    }

    $leftovers = @(Get-ChildItem -LiteralPath $gameDir -Force | Where-Object { $_.Name -ne 'asleep.asd' })
    if ($leftovers.Count -ne 0) {
        throw '测试在合成游戏目录中留下了额外文件。'
    }

    Write-Output 'save.selftest=OK'
    Write-Output 'ui.load=OK'
    Write-Output 'dpi.layout=OK'
    Write-Output 'features=OK'
    Write-Output 'original.unchanged=OK'
}
finally {
    if (Test-Path -LiteralPath $tempRoot) {
        if (-not $tempRoot.StartsWith($systemTemp, [StringComparison]::OrdinalIgnoreCase)) {
            throw '拒绝清理未通过路径校验的临时目录。'
        }
        Remove-Item -LiteralPath $tempRoot -Recurse -Force
    }
}
