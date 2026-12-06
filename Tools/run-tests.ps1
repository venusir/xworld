<#
.SYNOPSIS
    在宿主 Unity 工程里运行本包的测试（Unity batchmode）。

.DESCRIPTION
    默认宿主就是本仓：仓库根是一个可直接用 Unity 打开的工程，包在 Assets/XWorld/，
    Packages/manifest.json 的 testables 已含 com.venusy609.xworld，所以测试随仓编译。

    验证其它宿主工程时用 -ProjectPath 指定，该工程需：
      - 在 Packages/manifest.json 里用 "file:" 指向本仓的 Assets/XWorld；
      - 在 manifest 的 "testables" 里加入 com.venusy609.xworld（否则包内 Tests 不编译）。

    门禁判据：全量 0 失败。本脚本不写固定例数，只报告实际统计。

.PARAMETER ProjectPath
    Unity 工程目录。省略时依次尝试 $env:XWORLD_TEST_PROJECT、本仓根（若它有 ProjectSettings/）。

.PARAMETER Platform
    All（默认，先 EditMode 后 PlayMode）/ EditMode / PlayMode。

.PARAMETER Filter
    Unity 的测试过滤正则（不是子串匹配），例如 "MyNamespace\..*"。

.PARAMETER Fixture
    按类名精确匹配，等价于 Filter '\.<类名>\.'。与 -Filter 互斥。

.PARAMETER UnityPath
    Unity.exe 路径。省略时依次尝试 $env:UNITY_PATH、工程 ProjectVersion.txt 对应的安装
    （Unity Hub 默认目录、Unity Hub 的 editors.json、非默认安装目录）。

.PARAMETER TimeoutSeconds
    单次 Unity 运行的上限秒数，0 表示不设上限。超时后杀掉进程并以失败退出。

.EXAMPLE
    pwsh -File Tools/run-tests.ps1

.EXAMPLE
    pwsh -File Tools/run-tests.ps1 -Platform EditMode -Fixture WorldClockTests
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
$repoRoot = Split-Path -Parent $PSScriptRoot
$packageRoot = Join-Path $repoRoot 'Assets/XWorld'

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
} elseif (Test-Path -LiteralPath (Join-Path $repoRoot 'ProjectSettings/ProjectVersion.txt')) {
    $project = (Resolve-Path -LiteralPath $repoRoot).Path
}

if ($null -eq $project) {
    Write-Host '找不到 Unity 工程。' -ForegroundColor Red
    Write-Host '本仓根应当是一个 Unity 工程（含 ProjectSettings/）；若已被裁剪，请用 -ProjectPath 指定宿主工程：' -ForegroundColor Red
    Write-Host '  pwsh -File Tools/run-tests.ps1 -ProjectPath ..\SomeHostProject' -ForegroundColor Red
    Write-Host '外部宿主工程要求：Packages/manifest.json 用 "file:" 指向本仓的 Assets/XWorld，并在 testables 里加入 com.venusy609.xworld。' -ForegroundColor Red
    exit 2
}

$isRepoProject = ((Resolve-Path -LiteralPath $project).Path -eq (Resolve-Path -LiteralPath $repoRoot).Path)

# 本仓工程的 manifest 已登记本包；外部宿主工程必须自行登记 testables，否则包内 Tests 不编译。
$manifestPath = Join-Path $project 'Packages/manifest.json'
if (-not (Test-Path -LiteralPath $manifestPath)) {
    throw "工程缺少 Packages/manifest.json：$manifestPath"
}
$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
$testables = @($manifest.testables)
if ($testables -notcontains $packageName) {
    if ($isRepoProject) {
        throw "本仓 Packages/manifest.json 的 testables 未包含 '$packageName'：包内测试不会编译"
    }
    throw "宿主工程的 testables 未包含 '$packageName'，包内测试不会编译：$manifestPath"
}

# Unity 安装位置：Hub 默认目录、Hub 记录的安装、以及常见的手动安装目录。
$installRoots = [System.Collections.Generic.List[string]]::new()
foreach ($root in @(
        'C:\Program Files\Unity\Hub\Editor'
        'C:\Program Files\Unity Hub\Editor'
        'C:\Program Files\Unity'
        'D:\Program Files\Unity'
    )) {
    if (-not $installRoots.Contains($root)) { $installRoots.Add($root) }
}
$editorsJson = Join-Path $env:APPDATA 'UnityHub/editors.json'
if (Test-Path -LiteralPath $editorsJson) {
    try {
        $editors = Get-Content -LiteralPath $editorsJson -Raw -Encoding UTF8 | ConvertFrom-Json
        foreach ($entry in $editors.data.PSObject.Properties) {
            $location = [string]$entry.Value.location
            if ([string]::IsNullOrWhiteSpace($location)) { continue }
            $parent = [System.IO.Path]::GetDirectoryName([System.IO.Path]::GetDirectoryName([System.IO.Path]::GetDirectoryName($location)))
            if ($null -ne $parent -and -not $installRoots.Contains($parent)) { $installRoots.Add($parent) }
        }
    } catch {
        Write-Host "警告：无法解析 Unity Hub 的 editors.json（$editorsJson）：$($_.Exception.Message)" -ForegroundColor Yellow
    }
}

function Resolve-Unity {
    param([string]$explicitPath, [string]$projectPath)    if (-not [string]::IsNullOrWhiteSpace($explicitPath)) {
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

    foreach ($root in $installRoots) {
        if (-not (Test-Path -LiteralPath $root)) { continue }
        $versions += @(Get-ChildItem -LiteralPath $root -Directory | ForEach-Object { $_.Name })
    }

    foreach ($version in ($versions | Select-Object -Unique)) {
        foreach ($root in $installRoots) {
            $candidate = Join-Path $root "$version/Editor/Unity.exe"
            if (Test-Path -LiteralPath $candidate) { return $candidate }
        }
    }

    throw "找不到 Unity.exe：请用 -UnityPath 指定，或设置 `$env:UNITY_PATH。已找过：$($installRoots -join '; ')"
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
