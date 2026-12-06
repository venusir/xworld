<#
.SYNOPSIS
    在宿主 Unity 工程里运行本包的测试（Unity batchmode）。

.DESCRIPTION
    本仓是 UPM 包（仓库根即包根），本身不能编译；测试需要一个宿主工程：
      - 在 Packages/manifest.json 里用 "file:" 引用本仓路径；
      - 在 manifest 的 "testables" 里加入 com.venusy609.xworld（否则包内 Tests 不编译）。

    门禁判据：全量 0 失败。本脚本不写固定例数，只报告实际统计。

.PARAMETER ProjectPath
    宿主 Unity 工程目录。省略时依次尝试 $env:XWORLD_TEST_PROJECT、本仓同级的 XWorld.TestRun/。

.PARAMETER Platform
    All（默认，先 EditMode 后 PlayMode）/ EditMode / PlayMode。

.PARAMETER Filter
    Unity 的测试过滤正则（不是子串匹配），例如 "MyNamespace\..*"。

.PARAMETER Fixture
    按类名精确匹配，等价于 Filter '\.<类名>\.'。与 -Filter 互斥。

.PARAMETER UnityPath
    Unity.exe 路径。省略时依次尝试 $env:UNITY_PATH、工程 ProjectVersion.txt 对应的 Hub 安装。

.PARAMETER TimeoutSeconds
    单次 Unity 运行的上限秒数，0 表示不设上限。超时后杀掉进程并以失败退出。

.EXAMPLE
    pwsh -File Tools/run-tests.ps1 -ProjectPath ..\XWorld.TestRun

.EXAMPLE
    pwsh -File Tools/run-tests.ps1 -ProjectPath ..\XWorld.TestRun -Platform EditMode -Fixture WorldClockTests
#>
[CmdletBinding()]
param(
    [string]$ProjectPath = "",
    [ValidateSet('All', 'EditMode', 'PlayMode')]
    [string]$Platform = 'All',
    [string]$Filter = "",
    [string]$Fixture = "",
    [string]$UnityPath = "",
    [ValidateRange(0, 86400)]
    [int]$TimeoutSeconds = 0
)

$ErrorActionPreference = 'Stop'
$packageName = 'com.venusy609.xworld'
$packageRoot = Split-Path -Parent $PSScriptRoot

if (-not [string]::IsNullOrWhiteSpace($Filter) -and -not [string]::IsNullOrWhiteSpace($Fixture)) {
    throw '-Filter 与 -Fixture 互斥，请只给一个。'
}

function Resolve-ProjectPath {
    param([string]$candidate, [string]$source)
    if ([string]::IsNullOrWhiteSpace($candidate)) { return $null }
    $resolved = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($candidate)
    if (-not (Test-Path -LiteralPath (Join-Path $resolved 'ProjectSettings/ProjectVersion.txt'))) {
        throw "$source 指向的目录不是 Unity 工程（缺少 ProjectSettings/ProjectVersion.txt）：$resolved"
    }
    return $resolved
}

$project = $null
if (-not [string]::IsNullOrWhiteSpace($ProjectPath)) {
    $project = Resolve-ProjectPath $ProjectPath '-ProjectPath'
} elseif (-not [string]::IsNullOrWhiteSpace($env:XWORLD_TEST_PROJECT)) {
    $project = Resolve-ProjectPath $env:XWORLD_TEST_PROJECT '$env:XWORLD_TEST_PROJECT'
} else {
    $candidate = Join-Path (Split-Path -Parent $packageRoot) 'XWorld.TestRun'
    if (Test-Path -LiteralPath (Join-Path $candidate 'ProjectSettings/ProjectVersion.txt')) {
        $project = $candidate
    }
}

if ($null -eq $project) {
    Write-Host '找不到宿主 Unity 工程。' -ForegroundColor Red
    Write-Host '本仓是 UPM 包，不能直接编译测试；请准备一个宿主工程并用 -ProjectPath 指定，例如：' -ForegroundColor Red
    Write-Host '  pwsh -File Tools/run-tests.ps1 -ProjectPath ..\XWorld.TestRun' -ForegroundColor Red
    Write-Host '宿主工程要求：Packages/manifest.json 用 "file:" 引用本仓，并在 testables 里加入 com.venusy609.xworld。' -ForegroundColor Red
    exit 2
}

# 宿主工程的 manifest 必须把本包列进 testables，否则包内 Tests 不参与编译。
$manifestPath = Join-Path $project 'Packages/manifest.json'
if (-not (Test-Path -LiteralPath $manifestPath)) {
    throw "宿主工程缺少 Packages/manifest.json：$manifestPath"
}
$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
$testables = @($manifest.testables)
if ($testables -notcontains $packageName) {
    throw "宿主工程的 testables 未包含 '$packageName'，包内测试不会编译：$manifestPath"
}

function Resolve-Unity {
    param([string]$explicitPath, [string]$projectPath)
    if (-not [string]::IsNullOrWhiteSpace($explicitPath)) {
        if (-not (Test-Path -LiteralPath $explicitPath)) { throw "UnityPath 不存在：$explicitPath" }
        return $explicitPath
    }
    if (-not [string]::IsNullOrWhiteSpace($env:UNITY_PATH)) {
        if (-not (Test-Path -LiteralPath $env:UNITY_PATH)) { throw "`$env:UNITY_PATH 不存在：$($env:UNITY_PATH)" }
        return $env:UNITY_PATH
    }

    $versions = @()
    $versionFile = Join-Path $projectPath 'ProjectSettings/ProjectVersion.txt'
    if (Test-Path -LiteralPath $versionFile) {
        $line = Select-String -LiteralPath $versionFile -Pattern 'm_EditorVersion:\s*(\S+)' | Select-Object -First 1
        if ($null -ne $line) { $versions += $line.Matches[0].Groups[1].Value }
    }

    foreach ($root in 'C:\Program Files\Unity\Hub\Editor', 'C:\Program Files\Unity Hub\Editor') {
        if (-not (Test-Path -LiteralPath $root)) { continue }
        $versions += @(Get-ChildItem -LiteralPath $root -Directory | ForEach-Object { $_.Name })
    }

    foreach ($version in $versions) {
        foreach ($root in 'C:\Program Files\Unity\Hub\Editor', 'C:\Program Files\Unity Hub\Editor') {
            $candidate = Join-Path $root "$version/Editor/Unity.exe"
            if (Test-Path -LiteralPath $candidate) { return $candidate }
        }
    }

    throw '找不到 Unity.exe：请用 -UnityPath 指定，或把 Unity 安装到默认的 Hub 目录。'
}

$unity = Resolve-Unity $UnityPath $project
$platforms = if ($Platform -eq 'All') { @('EditMode', 'PlayMode') } else { @($Platform) }

$effectiveFilter = $Filter
if (-not [string]::IsNullOrWhiteSpace($Fixture)) {
    $effectiveFilter = '\.' + [regex]::Escape($Fixture) + '\.'
}

$failedRuns = [System.Collections.Generic.List[string]]::new()
$summaries = @()

foreach ($currentPlatform in $platforms) {
    $resultsFile = Join-Path ([System.IO.Path]::GetTempPath()) ("xworld-tests-" + $currentPlatform + "-" + [guid]::NewGuid().ToString('N') + '.xml')
    $logFile = Join-Path ([System.IO.Path]::GetTempPath()) ("xworld-tests-" + $currentPlatform + "-" + [guid]::NewGuid().ToString('N') + '.log')

    $arguments = @(
        '-batchmode', '-nographics'
        '-projectPath', $project
        '-runTests'
        '-testPlatform', $currentPlatform
        '-testResults', $resultsFile
        '-logFile', $logFile
    )
    if (-not [string]::IsNullOrWhiteSpace($effectiveFilter)) {
        $arguments += @('-testFilter', $effectiveFilter)
    }

    Write-Host "==> $currentPlatform：$unity $($arguments -join ' ')" -ForegroundColor Cyan
    $process = Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -NoNewWindow
    $timedOut = $false
    if ($TimeoutSeconds -gt 0) {
        if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
            $timedOut = $true
            try { $process.Kill() } catch { }
        }
    } else {
        $process.WaitForExit()
    }

    if ($timedOut) {
        $failedRuns.Add("$currentPlatform 超时（$TimeoutSeconds s），日志：$logFile")
        continue
    }

    $exitCode = $process.ExitCode
    if (-not (Test-Path -LiteralPath $resultsFile)) {
        $failedRuns.Add("$currentPlatform 没有产出测试结果（退出码 $exitCode），日志：$logFile")
        continue
    }

    try {
        [xml]$xml = Get-Content -LiteralPath $resultsFile -Raw -Encoding UTF8
    } catch {
        $failedRuns.Add("$currentPlatform 测试结果无法解析，日志：$logFile")
        continue
    }

    $run = $xml.'test-run'
    $total = [int]$run.total
    $passed = [int]$run.passed
    $failed = [int]$run.failed
    $skipped = [int]$run.skipped
    $summaries += "  $currentPlatform`: 共 $total，通过 $passed，失败 $failed，跳过 $skipped（退出码 $exitCode）"

    if ($failed -gt 0 -or $exitCode -ne 0) {
        $failedRuns.Add("$currentPlatform 失败（失败 $failed，退出码 $exitCode），结果：$resultsFile，日志：$logFile")
        foreach ($case in $xml.SelectNodes('//test-case[@result="Failed"]')) {
            $message = $case.failure.message.InnerText
            Write-Host "  [失败] $($case.fullname)" -ForegroundColor Red
            if (-not [string]::IsNullOrWhiteSpace($message)) { Write-Host "         $message" -ForegroundColor Red }
        }
    }
}

Write-Host ''
if ($summaries.Count -gt 0) {
    Write-Host '测试统计：'
    $summaries | ForEach-Object { Write-Host $_ }
}

if ($failedRuns.Count -gt 0) {
    Write-Host ''
    Write-Host '测试门禁失败：' -ForegroundColor Red
    $failedRuns | ForEach-Object { Write-Host "  x $_" -ForegroundColor Red }
    exit 1
}

Write-Host ''
Write-Host "测试门禁通过：$($platforms -join ' + ')" -ForegroundColor Green
exit 0
