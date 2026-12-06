<#
.SYNOPSIS
    XWorld 包结构门禁：不需要 Unity，只检查"包里该有的东西是否齐、是否自洽"。

.DESCRIPTION
    检查项（任一失败即退出码 1）：
      1. 仓库工程：ProjectSettings/ProjectVersion.txt、Packages/manifest.json 的 testables 含本包
      2. package.json 必填字段、SemVer、unity 版本
      3. asmdef 可解析、名称非空、references 指向本包内的程序集或已登记的外部程序集
      4. 资源 .meta 完备（~ 目录与点开头条目除外），且没有孤儿 .meta
      5. 已跟踪文本文件是 LF
      6. 包根与仓库根的 Markdown 相对链接能落盘
      7. CHANGELOG 结构
      8. Samples~ 下的示例已登记（仅有说明文件的示例只告警）

.PARAMETER PackageRoot
    包根目录，默认是仓库根的 Assets/XWorld（不存在时退回仓库根）。

.EXAMPLE
    pwsh -File Tools/check-package.ps1
#>
[CmdletBinding()]
param(
    [string]$PackageRoot = ""
)

$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path -LiteralPath (Split-Path -Parent $PSScriptRoot)).Path
if ([string]::IsNullOrWhiteSpace($PackageRoot)) {
    $defaultPackageRoot = Join-Path $repoRoot 'Assets/XWorld'
    $PackageRoot = if (Test-Path -LiteralPath $defaultPackageRoot) { $defaultPackageRoot } else { $repoRoot }
}
$root = (Resolve-Path -LiteralPath $PackageRoot).Path

$problems = [System.Collections.Generic.List[string]]::new()
$warnings = [System.Collections.Generic.List[string]]::new()

function Add-Problem([string]$message) { $script:problems.Add($message) }
function Add-Warning([string]$message) { $script:warnings.Add($message) }

# 外部程序集引用白名单：references 里出现本包之外的 asmdef 名时必须登记在这里，
# 否则门禁无法区分"漏提交 asmdef"与"确实引用外部包"。新增依赖时同步本表。
$knownExternalReferences = @()

function Get-RelativePath([string]$full) {
    return [System.IO.Path]::GetRelativePath($root, $full).Replace('\', '/')
}

# ---------------------------------------------------------------- 1. 仓库工程
# 仓库根必须是可直接用 Unity 打开的工程；包测试只在 testables 登记后才编译（见 §2 末尾）。
$projectVersionPath = Join-Path $repoRoot 'ProjectSettings/ProjectVersion.txt'
if (-not (Test-Path -LiteralPath $projectVersionPath)) {
    Add-Problem '缺少 ProjectSettings/ProjectVersion.txt：仓库根不是可被 Unity 打开的工程'
}
$repoManifestPath = Join-Path $repoRoot 'Packages/manifest.json'
if (-not (Test-Path -LiteralPath $repoManifestPath)) {
    Add-Problem '缺少 Packages/manifest.json：仓库根不是可被 Unity 打开的工程'
}

# ---------------------------------------------------------------- 2. package.json
$packageJsonPath = Join-Path $root 'package.json'
if (-not (Test-Path -LiteralPath $packageJsonPath)) {
    Add-Problem '缺少 package.json'
    $manifest = $null
} else {
    try {
        $manifest = Get-Content -LiteralPath $packageJsonPath -Raw -Encoding UTF8 | ConvertFrom-Json
    } catch {
        Add-Problem "package.json 不是合法 JSON：$($_.Exception.Message)"
        $manifest = $null
    }
}

if ($null -ne $manifest) {
    foreach ($field in 'name', 'version', 'displayName', 'description', 'unity') {
        if ([string]::IsNullOrWhiteSpace([string]$manifest.$field)) {
            Add-Problem "package.json 缺少必填字段 '$field'"
        }
    }

    if (-not [string]::IsNullOrWhiteSpace([string]$manifest.name)) {
        if ($manifest.name -notmatch '^com\.[a-z0-9]+(\.[a-z0-9_-]+)+$') {
            Add-Problem "package.json 的 name '$( $manifest.name )' 不是合法的反向域名（应形如 com.author.package）"
        }
    }

    if (-not [string]::IsNullOrWhiteSpace([string]$manifest.version)) {
        if ($manifest.version -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?(\+[0-9A-Za-z.-]+)?$') {
            Add-Problem "package.json 的 version '$( $manifest.version )' 不是合法 SemVer"
        }
    }

    if (-not [string]::IsNullOrWhiteSpace([string]$manifest.unity)) {
        $minimumUnity = $null
        if (-not [version]::TryParse([string]$manifest.unity, [ref]$minimumUnity)) {
            Add-Problem "package.json 的 unity '$( $manifest.unity )' 不是合法版本号"
        } elseif ($minimumUnity -lt [version]'6000.3') {
            Add-Problem "package.json 的 unity '$( $manifest.unity )' 低于本包基线 6000.3"
        }
    }

    if (Test-Path -LiteralPath $repoManifestPath) {
        $testables = @()
        try {
            $repoManifest = Get-Content -LiteralPath $repoManifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
            if ($null -ne $repoManifest.testables) { $testables = @($repoManifest.testables | ForEach-Object { [string]$_ }) }
        } catch {
            Add-Problem "Packages/manifest.json 不是合法 JSON：$($_.Exception.Message)"
        }
        if (-not [string]::IsNullOrWhiteSpace([string]$manifest.name) -and $testables -notcontains [string]$manifest.name) {
            Add-Problem "Packages/manifest.json 的 testables 未登记 '$($manifest.name)'：包内测试不会编译"
        }
    }
}

# ---------------------------------------------------------------- 3. asmdef
$asmdefFiles = @(Get-ChildItem -LiteralPath $root -Recurse -File -Filter '*.asmdef' |
    Where-Object { $_.FullName -notmatch '[\\/](\.|__)[^\\/]*' -and $_.FullName -notmatch '~[\\/]' })

$asmdefNames = @{}
foreach ($file in $asmdefFiles) {
    $relative = Get-RelativePath $file.FullName
    try {
        $asmdef = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
    } catch {
        Add-Problem "$relative 不是合法 JSON：$($_.Exception.Message)"
        continue
    }
    if ([string]::IsNullOrWhiteSpace([string]$asmdef.name)) {
        Add-Problem "$relative 缺少 name"
    } else {
        $asmdefNames[[string]$asmdef.name] = $relative
    }
}

foreach ($file in $asmdefFiles) {
    $relative = Get-RelativePath $file.FullName
    try {
        $asmdef = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
    } catch { continue }
    foreach ($reference in @($asmdef.references)) {
        if ([string]::IsNullOrWhiteSpace([string]$reference)) { continue }
        $reference = [string]$reference
        if ($reference.StartsWith('GUID:')) {
            Add-Warning "$relative 使用 GUID 引用 '$reference'，本门禁无法校验 GUID 归属"
            continue
        }
        if ($asmdefNames.ContainsKey($reference)) { continue }
        if ($knownExternalReferences -contains $reference) { continue }
        Add-Problem "$relative 引用了 '$reference'：本包内没有同名程序集，也没有登记在 check-package.ps1 的外部引用白名单"
    }
}

# ---------------------------------------------------------------- 4. .meta
# Unity 只导入"不含点开头段、不含 ~ 结尾段"的路径；这些路径下的资源必须有 .meta。
function Test-UnityImported([string]$relative) {
    foreach ($segment in ($relative -split '[\\/]')) {
        if ([string]::IsNullOrEmpty($segment)) { continue }
        if ($segment.StartsWith('.')) { return $false }
        if ($segment.EndsWith('~')) { return $false }
        if ($segment -eq '__pycache__') { return $false }
    }
    return $true
}

$allItems = @(Get-ChildItem -LiteralPath $root -Recurse -Force | Where-Object { $_.FullName -ne $root })
$importedAssets = @()
$importedMetaPaths = @{}
foreach ($item in $allItems) {
    $relative = Get-RelativePath $item.FullName
    if (-not (Test-UnityImported $relative)) { continue }
    if ($item.Name.EndsWith('.meta')) {
        $importedMetaPaths[$item.FullName] = $true
        continue
    }
    $importedAssets += $item
}

$expectedMetaPaths = @{}
foreach ($asset in $importedAssets) {
    $relative = Get-RelativePath $asset.FullName
    $metaPath = $asset.FullName + '.meta'
    $expectedMetaPaths[$metaPath] = $true
    if (-not (Test-Path -LiteralPath $metaPath)) {
        Add-Problem "缺少 $relative.meta（Unity 会自行生成，但必须入库）"
    }
}

foreach ($metaPath in $importedMetaPaths.Keys) {
    if ($expectedMetaPaths.ContainsKey($metaPath)) { continue }
    Add-Problem "孤儿 meta：$(Get-RelativePath $metaPath) 没有对应的资源"
}

# ---------------------------------------------------------------- 5. 行尾
$textExtensions = @(
    '.cs', '.md', '.json', '.asmdef', '.asmref', '.meta', '.ps1', '.psm1',
    '.yml', '.yaml', '.txt', '.xml', '.sample', '.csproj', '.slnx'
)
$textFileNames = @('.editorconfig', '.gitattributes', '.gitignore')
if (Test-Path -LiteralPath (Join-Path $repoRoot '.git')) {
    $tracked = @(git -C $repoRoot -c core.quotepath=false ls-files)
    if ($LASTEXITCODE -ne 0) {
        Add-Problem 'git ls-files 失败，无法检查行尾'
    }
    foreach ($path in $tracked) {
        if ([string]::IsNullOrWhiteSpace($path)) { continue }
        $full = Join-Path $repoRoot $path
        if (-not (Test-Path -LiteralPath $full -PathType Leaf)) { continue }
        $extension = [System.IO.Path]::GetExtension($path).ToLowerInvariant()
        $fileName = [System.IO.Path]::GetFileName($path)
        if (($textExtensions -notcontains $extension) -and ($textFileNames -notcontains $fileName)) { continue }
        $bytes = [System.IO.File]::ReadAllBytes($full)
        if ($bytes.Length -eq 0) { continue }
        if ($bytes -contains [byte]0) { continue }
        for ($i = 0; $i -lt $bytes.Length; $i++) {
            if ($bytes[$i] -eq 13) {
                if ($i + 1 -lt $bytes.Length -and $bytes[$i + 1] -eq 10) {
                    Add-Problem "$path 含 CRLF 行尾（应为 LF）"
                }
                break
            }
        }
    }
} else {
    Add-Warning '不在 git 仓库内，跳过行尾检查'
}

# ---------------------------------------------------------------- 6. Markdown 链接
# 包根的使用方文档 + 仓库根的维护向文档：链接一律相对各自文件所在目录解析。
$markdownFiles = @(
    Join-Path $root 'README.md'
    Join-Path $root 'CHANGELOG.md'
    Join-Path $repoRoot 'README.md'
    Join-Path $repoRoot 'AGENTS.md'
    Join-Path $repoRoot 'CLAUDE.md'
)
foreach ($scanRoot in @((Join-Path $root 'Documentation~'), (Join-Path $root 'Samples~'))) {
    if (Test-Path -LiteralPath $scanRoot) {
        $markdownFiles += @(Get-ChildItem -LiteralPath $scanRoot -Recurse -File -Filter '*.md' |
            ForEach-Object { $_.FullName })
    }
}
$markdownFiles = @($markdownFiles | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -Unique)

foreach ($markdown in $markdownFiles) {
    if (-not (Test-Path -LiteralPath $markdown)) { continue }
    $relativeMarkdown = Get-RelativePath $markdown
    $lineNumber = 0
    foreach ($line in Get-Content -LiteralPath $markdown -Encoding UTF8) {
        $lineNumber++
        foreach ($match in [regex]::Matches($line, '\[[^\]]*\]\(([^()\s]+)\)')) {
            $target = $match.Groups[1].Value.Trim()
            if ($target -match '^(https?:|mailto:|#|ftp:)') { continue }
            if ($target.StartsWith('<')) { continue }
            $target = ($target -split '#')[0]
            if ([string]::IsNullOrWhiteSpace($target)) { continue }
            $decoded = [System.Uri]::UnescapeDataString($target)
            $resolved = [System.IO.Path]::GetFullPath((Join-Path (Split-Path -Parent $markdown) $decoded))
            if (-not (Test-Path -LiteralPath $resolved)) {
                Add-Problem "${relativeMarkdown}:${lineNumber} 链接目标不存在：$target"
            }
        }
    }
}

# ---------------------------------------------------------------- 7. CHANGELOG
$changelogPath = Join-Path $root 'CHANGELOG.md'
if (-not (Test-Path -LiteralPath $changelogPath)) {
    Add-Problem '缺少 CHANGELOG.md'
} else {
    $changelog = Get-Content -LiteralPath $changelogPath -Raw -Encoding UTF8
    if ($changelog -notmatch '(?m)^#\s+Changelog') {
        Add-Problem 'CHANGELOG.md 缺少 "# Changelog" 标题'
    }
    if ($changelog -notmatch '(?m)^##\s+\[') {
        Add-Problem 'CHANGELOG.md 没有任何 "## [版本]" 小节'
    }
}

# ---------------------------------------------------------------- 8. Samples 登记
$samplesRoot = Join-Path $root 'Samples~'
$registeredSamples = @()
if ($null -ne $manifest -and $null -ne $manifest.samples) {
    $registeredSamples = @($manifest.samples | ForEach-Object { [string]$_.path })
}

if (Test-Path -LiteralPath $samplesRoot) {
    foreach ($sampleDir in Get-ChildItem -LiteralPath $samplesRoot -Directory) {
        $relativeSample = 'Samples~/' + $sampleDir.Name
        $isRegistered = $registeredSamples -contains $relativeSample
        if (-not $isRegistered) {
            $hasContent = @(Get-ChildItem -LiteralPath $sampleDir.FullName -Recurse -File |
                Where-Object { $_.Name -notmatch '^readme(\..*)?$' } |
                Where-Object { $_.Name -ne '.sample.json' })
            if ($hasContent.Count -gt 0) {
                Add-Problem "$relativeSample 有内容但未在 package.json 的 samples 中登记（这样它不会出现在 Samples 页签）"
            } else {
                Add-Warning "$relativeSample 只有说明文件且未登记，因此不会出现在 Samples 页签"
            }
        }
    }

    foreach ($path in $registeredSamples) {
        if ([string]::IsNullOrWhiteSpace($path)) { continue }
        $full = Join-Path $root $path
        if (-not (Test-Path -LiteralPath $full)) {
            Add-Problem "package.json 的 samples 登记了不存在的路径：$path"
        }
    }
}

# ---------------------------------------------------------------- 输出
if ($warnings.Count -gt 0) {
    Write-Host ''
    Write-Host "告警 $($warnings.Count) 项：" -ForegroundColor Yellow
    foreach ($warning in $warnings) { Write-Host "  ! $warning" -ForegroundColor Yellow }
}

if ($problems.Count -gt 0) {
    Write-Host ''
    Write-Host "失败 $($problems.Count) 项：" -ForegroundColor Red
    foreach ($problem in $problems) { Write-Host "  x $problem" -ForegroundColor Red }
    Write-Host ''
    exit 1
}

Write-Host ''
Write-Host "包结构门禁通过：$root" -ForegroundColor Green
exit 0
