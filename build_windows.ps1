<#
.SYNOPSIS
Windows-only build automation for NetworkMonitorAgent and QuantumSecure.

.DESCRIPTION
Runs any combination of these Windows-only stages:
  -UpdatePackages  Update NuGet packages in every Windows-targeting csproj in the workspace
                   (apps and shared Windows projects such as NetworkMonitorMaui,
                   NetworkMonitorLib, NetworkMonitorProcessorAgent, NetworkMonitorChatRazorLib
                   and Windows test projects). Major version bumps are skipped unless
                   -IncludeMajor is supplied.
  -MakeDlls        Run make_dlls_windows.ps1 to build NetworkMonitor-Maui for win-x64 and
                   copy the runtime DLLs into both apps' Resources\Raw\windowsdlls.
  -Publish <app>   Publish the Windows app using the steps from publish.NetworkMonitorMaui.txt
                   (Agent, Quantum or Both).

With no stage switches the script runs everything: package updates, DLLs, then both apps.

.EXAMPLE
.\build_windows.ps1
.EXAMPLE
.\build_windows.ps1 -MakeDlls
.EXAMPLE
.\build_windows.ps1 -UpdatePackages -DryRun
.EXAMPLE
.\build_windows.ps1 -Publish Quantum
.EXAMPLE
.\build_windows.ps1 -UpdatePackages -MakeDlls -Publish Agent
#>
[CmdletBinding()]
param(
    [Alias('Packages')]
    [switch]$UpdatePackages,

    [Alias('Dlls')]
    [switch]$MakeDlls,

    [Alias('App')]
    [ValidateSet('None', 'Agent', 'Quantum', 'Both')]
    [string]$Publish = 'None',

    [switch]$All,

    [Alias('Major')]
    [switch]$IncludeMajor,

    [string[]]$ExcludePackages = @('Microsoft.Toolkit.Mvvm'),

    [switch]$DryRun,

    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$scriptDir = $PSScriptRoot
$workspaceRoot = Split-Path -Path $scriptDir -Parent
$logFile = Join-Path $scriptDir 'windows_build.log'
$libProject = Join-Path $workspaceRoot 'NetworkMonitorLib\NetworkMonitor-Maui.csproj'

$apps = @(
    [pscustomobject]@{
        Key         = 'Agent'
        DisplayName = 'NetworkMonitorAgent'
        RepoPath    = Join-Path $workspaceRoot 'NetworkMonitorAgent'
        ProjectPath = Join-Path $workspaceRoot 'NetworkMonitorAgent\NetworkMonitorAgent.csproj'
    },
    [pscustomobject]@{
        Key         = 'Quantum'
        DisplayName = 'QuantumSecure'
        RepoPath    = Join-Path $workspaceRoot 'QuantumSecure'
        ProjectPath = Join-Path $workspaceRoot 'QuantumSecure\NetworkMonitorQuantumSecure.csproj'
    }
)

"Windows build started at $(Get-Date)" | Out-File -FilePath $logFile -Encoding utf8

function Log {
    param([string]$Message)
    $line = "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss'): $Message"
    Write-Host $line
    $line | Out-File -FilePath $logFile -Append -Encoding utf8
}

function Fail {
    param([string]$Message)
    Log "ERROR: $Message"
    exit 1
}

function Invoke-NativeStreamed {
    param(
        [Parameter(Mandatory = $true)][string]$FilePath,
        [string[]]$Arguments = @(),
        [Parameter(Mandatory = $true)][string]$Activity,
        [string]$WorkingDirectory
    )
    if ($WorkingDirectory) {
        Log "Running in ${WorkingDirectory}: $FilePath $($Arguments -join ' ')"
    } else {
        Log "Running: $FilePath $($Arguments -join ' ')"
    }
    $previousErrorActionPreference = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    $pushedLocation = $false
    try {
        if ($WorkingDirectory) {
            Push-Location -LiteralPath $WorkingDirectory
            $pushedLocation = $true
        }
        & $FilePath @Arguments 2>&1 | ForEach-Object {
            $line = $_.ToString()
            Write-Host $line
            Add-Content -Path $logFile -Value $line -Encoding utf8
        }
        $exitCode = $LASTEXITCODE
    } finally {
        if ($pushedLocation) { Pop-Location }
        $ErrorActionPreference = $previousErrorActionPreference
    }
    if ($exitCode -ne 0) {
        Fail "$Activity failed with exit code $exitCode"
    }
}

function Invoke-DotnetCapture {
    param(
        [Parameter(Mandatory = $true)][string[]]$Arguments,
        [Parameter(Mandatory = $true)][string]$Activity
    )
    $previousErrorActionPreference = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $rawOutput = & dotnet @Arguments 2>&1
        $exitCode = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $previousErrorActionPreference
    }
    $lines = @($rawOutput | ForEach-Object { $_.ToString() })
    return [pscustomobject]@{ ExitCode = $exitCode; Lines = $lines }
}

function Get-ProjectTargetFramework {
    param([Parameter(Mandatory = $true)][string]$ProjectPath)
    if (-not (Test-Path -LiteralPath $ProjectPath)) { return $null }
    $projectXml = [xml](Get-Content -LiteralPath $ProjectPath -Raw)
    $tfm = $projectXml.Project.PropertyGroup.TargetFramework |
        Where-Object { $_ -and $_.Trim() } |
        Select-Object -First 1
    if (-not $tfm) {
        $propertyGroup = $projectXml.Project.PropertyGroup |
            Where-Object { $_.TargetFramework -and $_.TargetFramework.Trim() } |
            Select-Object -First 1
        if ($propertyGroup) { $tfm = $propertyGroup.TargetFramework }
    }
    if ($tfm) { return $tfm.Trim() }
    return $null
}

function Get-NumericVersionParts {
    param([string]$VersionText)
    if (-not $VersionText) { return $null }
    if ($VersionText -notmatch '^\s*(\d+)(?:\.(\d+))?(?:\.(\d+))?(?:\.(\d+))?') { return $null }
    $minor = if ($Matches[2]) { [int]$Matches[2] } else { 0 }
    $patch = if ($Matches[3]) { [int]$Matches[3] } else { 0 }
    $revision = if ($Matches[4]) { [int]$Matches[4] } else { 0 }
    return [pscustomobject]@{
        Major    = [int]$Matches[1]
        Minor    = $minor
        Patch    = $patch
        Revision = $revision
    }
}

function Get-WindowsProjects {
    param([Parameter(Mandatory = $true)][string]$Root)
    $excludedDirPattern = '\\(bin|obj|\.git|\.vs|AppPackages|node_modules)\\|\\$'
    $files = Get-ChildItem -LiteralPath $Root -Recurse -File -Filter '*.csproj' -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -notmatch $excludedDirPattern } |
        Sort-Object FullName
    $projects = @()
    foreach ($file in $files) {
        $raw = [System.IO.File]::ReadAllText($file.FullName)
        $tfms = [regex]::Matches($raw, '<TargetFrameworks?>(.*?)</TargetFrameworks?>') |
            ForEach-Object { $_.Groups[1].Value }
        if (($tfms -join ';') -match '(?i)-windows') {
            $projects += $file.FullName
        }
    }
    return $projects
}

function Get-OutdatedPackages {
    param([Parameter(Mandatory = $true)][string]$ProjectPath)
    $result = Invoke-DotnetCapture -Arguments @('list', $ProjectPath, 'package', '--outdated') -Activity 'dotnet list package --outdated'
    if ($result.ExitCode -ne 0) {
        foreach ($line in $result.Lines) { Log $line }
        Fail "dotnet list package --outdated failed for $ProjectPath (exit code $($result.ExitCode))"
    }
    $byName = @{}
    foreach ($line in $result.Lines) {
        if ($line -match '^\s*>\s+(\S+)\s+(\S+)\s+(\S+)\s+(.+?)\s*$') {
            $package = [pscustomobject]@{
                Name      = $Matches[1]
                Requested = $Matches[2]
                Resolved  = $Matches[3]
                Latest    = $Matches[4].Trim()
            }
            $existing = $byName[$package.Name]
            if ($null -eq $existing) {
                $byName[$package.Name] = $package
                continue
            }
            $newParts = Get-NumericVersionParts -VersionText $package.Latest
            $oldParts = Get-NumericVersionParts -VersionText $existing.Latest
            $isNewer = $false
            if ($newParts -and $oldParts) {
                foreach ($prop in @('Major', 'Minor', 'Patch', 'Revision')) {
                    if ($newParts.$prop -gt $oldParts.$prop) { $isNewer = $true; break }
                    if ($newParts.$prop -lt $oldParts.$prop) { break }
                }
            } elseif ($package.Latest -ne $existing.Latest) {
                $isNewer = $true
            }
            if ($isNewer) { $byName[$package.Name] = $package }
        }
    }
    return @($byName.Values | Sort-Object Name)
}

function Update-CsprojPackageVersion {
    param(
        [Parameter(Mandatory = $true)][string]$ProjectPath,
        [Parameter(Mandatory = $true)][string]$PackageName,
        [Parameter(Mandatory = $true)][string]$NewVersion,
        [switch]$DryRun
    )
    $bytes = [System.IO.File]::ReadAllBytes($ProjectPath)
    $hasBom = ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF)
    $text = [System.IO.File]::ReadAllText($ProjectPath)
    $pattern = '(<PackageReference\s+Include="' + [regex]::Escape($PackageName) + '"\s+Version=")([^"]*)(")'
    if ($text -notmatch $pattern) { return $false }
    $updatedText = [regex]::Replace($text, $pattern, ('${1}' + $NewVersion + '${3}'), [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
    if ($updatedText -eq $text) { return $false }
    if (-not $DryRun) {
        $encoding = New-Object System.Text.UTF8Encoding($hasBom)
        [System.IO.File]::WriteAllText($ProjectPath, $updatedText, $encoding)
    }
    return $true
}

function Update-WindowsPackages {
    Log '=== Stage: update Windows packages in all Windows csproj files ==='
    $projects = @(Get-WindowsProjects -Root $workspaceRoot)
    if ($projects.Count -eq 0) {
        Fail "No Windows-targeting csproj files found under $workspaceRoot"
    }
    Log "Found $($projects.Count) Windows project(s):"
    foreach ($project in $projects) { Log "  $project" }

    # Phase 1: collect all plans before editing anything, so cross-project pinned versions stay restorable.
    $plans = @()
    foreach ($project in $projects) {
        $projectName = Split-Path -Leaf $project
        Log "Checking outdated Windows packages for $projectName ($project)"
        $outdated = @(Get-OutdatedPackages -ProjectPath $project)
        $planned = @()
        if ($outdated.Count -eq 0) {
            Log "  No outdated packages reported for $projectName"
        } else {
            foreach ($package in $outdated) {
                if ($ExcludePackages -contains $package.Name) {
                    Log "  skip (excluded): $($package.Name)"
                    continue
                }
                $currentParts = Get-NumericVersionParts -VersionText $package.Resolved
                $latestParts = Get-NumericVersionParts -VersionText $package.Latest
                if (-not $latestParts) {
                    Log "  skip (no numeric latest version '$($package.Latest)'): $($package.Name)"
                    continue
                }
                if (-not $currentParts) {
                    Log "  skip (cannot parse current version '$($package.Resolved)'): $($package.Name)"
                    continue
                }
                if (-not $IncludeMajor -and $latestParts.Major -gt $currentParts.Major) {
                    Log "  skip (major bump, use -IncludeMajor): $($package.Name) $($package.Resolved) -> $($package.Latest)"
                    continue
                }
                $planned += $package
                Log "  update: $($package.Name) $($package.Resolved) -> $($package.Latest)"
            }
            if ($planned.Count -eq 0) { Log "  Nothing to update for $projectName" }
        }
        $plans += [pscustomobject]@{
            Project  = $project
            Name     = $projectName
            Packages = @($planned)
        }
    }

    # Phase 2: apply all edits.
    $changedPlans = @()
    foreach ($plan in $plans) {
        if ($plan.Packages.Count -eq 0) { continue }
        if ($DryRun) {
            Log "Dry run: would update $($plan.Packages.Count) package(s) in $($plan.Project)"
            continue
        }
        $changedCount = 0
        foreach ($package in $plan.Packages) {
            if (Update-CsprojPackageVersion -ProjectPath $plan.Project -PackageName $package.Name -NewVersion $package.Latest) {
                $changedCount++
            } else {
                Log "  WARNING: could not find PackageReference for $($package.Name) in $($plan.Project)"
            }
        }
        Log "Updated $changedCount package reference(s) in $($plan.Project)"
        if ($changedCount -gt 0) { $changedPlans += $plan }
    }
    if ($DryRun) { return }

    # Phase 3: dotnet restore updated projects.
    foreach ($plan in $changedPlans) {
        Invoke-NativeStreamed -FilePath 'dotnet' -Arguments @('restore', $plan.Project) -Activity "Restore $($plan.Name)"
    }
}

function Invoke-MakeDlls {
    Log '=== Stage: build Windows DLLs for both app repos ==='
    $makeDllsScript = Join-Path $scriptDir 'make_dlls_windows.ps1'
    if (-not (Test-Path -LiteralPath $makeDllsScript)) {
        Fail "Missing DLL script: $makeDllsScript"
    }
    if ($DryRun) {
        Log "Dry run: would run $makeDllsScript"
        return
    }
    $powerShellExe = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
    if (-not (Test-Path -LiteralPath $powerShellExe)) { $powerShellExe = 'powershell' }
    Invoke-NativeStreamed -FilePath $powerShellExe -Arguments @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $makeDllsScript) -Activity 'make_dlls_windows.ps1'
}

function Invoke-PublishApp {
    param([Parameter(Mandatory = $true)]$App)
    Log "=== Stage: publish $($App.DisplayName) (Windows) ==="
    if (-not (Test-Path -LiteralPath $App.ProjectPath)) {
        Fail "Missing Windows project: $($App.ProjectPath)"
    }
    $appTfm = Get-ProjectTargetFramework -ProjectPath $App.ProjectPath
    $libTfm = Get-ProjectTargetFramework -ProjectPath $libProject
    if (-not $appTfm) { Fail "Could not read TargetFramework from $($App.ProjectPath)" }
    if (-not $libTfm) { Fail "Could not read TargetFramework from $libProject" }
    $ridOverrideArg = '/p:RuntimeIdentifierOverride=win10-x64'

    $liveSettings = Join-Path $App.RepoPath 'Resources\Raw\appsettings-live.json'
    $targetSettings = Join-Path $App.RepoPath 'Resources\Raw\appsettings.json'
    $libDll = Join-Path $scriptDir "bin\$Configuration\$libTfm\NetworkMonitor.dll"
    $dllDestDir = Join-Path $App.RepoPath 'Resources\Raw\windowsdlls'
    $dllDest = Join-Path $dllDestDir 'NetworkMonitor.dll'

    if ($DryRun) {
        Log "Dry run (cwd $($App.RepoPath)): copy '.\Resources\Raw\appsettings-live.json' -> '.\Resources\Raw\appsettings.json'"
        Log "Dry run (cwd $($App.RepoPath)): dotnet publish '..\NetworkMonitorLib\NetworkMonitor-Maui.csproj' -f $libTfm -c $Configuration $ridOverrideArg"
        Log "Dry run (cwd $($App.RepoPath)): copy '..\NetworkMonitorLib\bin\$Configuration\$libTfm\NetworkMonitor.dll' -> '.\Resources\Raw\windowsdlls\NetworkMonitor.dll'"
        Log "Dry run (cwd $($App.RepoPath)): dotnet publish '.\$(Split-Path -Leaf $App.ProjectPath)' -f $appTfm -c $Configuration $ridOverrideArg"
        return
    }

    if (-not (Test-Path -LiteralPath $liveSettings)) {
        Fail "Missing settings file: $liveSettings"
    }
    Copy-Item -LiteralPath $liveSettings -Destination $targetSettings -Force
    Log "Copied appsettings-live.json -> appsettings.json for $($App.DisplayName)"

    Invoke-NativeStreamed -FilePath 'dotnet' -Arguments @('publish', '..\NetworkMonitorLib\NetworkMonitor-Maui.csproj', '-f', $libTfm, '-c', $Configuration, $ridOverrideArg) -Activity 'Publish NetworkMonitor-Maui' -WorkingDirectory $App.RepoPath

    if (-not (Test-Path -LiteralPath $libDll)) {
        Fail "Published library DLL not found: $libDll"
    }
    if (-not (Test-Path -LiteralPath $dllDestDir)) {
        New-Item -ItemType Directory -Path $dllDestDir -Force | Out-Null
    }
    Copy-Item -LiteralPath $libDll -Destination $dllDest -Force
    Log "Copied NetworkMonitor.dll -> $dllDest"

    Invoke-NativeStreamed -FilePath 'dotnet' -Arguments @('publish', ".\$(Split-Path -Leaf $App.ProjectPath)", '-f', $appTfm, '-c', $Configuration, $ridOverrideArg) -Activity "Publish $($App.DisplayName)" -WorkingDirectory $App.RepoPath

    $appPackages = Join-Path $App.RepoPath 'AppPackages'
    if (Test-Path -LiteralPath $appPackages) {
        $latestPackage = Get-ChildItem -LiteralPath $appPackages -Directory | Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if ($latestPackage) {
            Log "Latest package folder: $($latestPackage.FullName)"
        }
    }
}

function Get-PublishTargets {
    param([string]$Selection)
    switch ($Selection) {
        'Agent' { return @($apps | Where-Object { $_.Key -eq 'Agent' }) }
        'Quantum' { return @($apps | Where-Object { $_.Key -eq 'Quantum' }) }
        'Both' { return $apps }
        default { return @() }
    }
}

$hasExplicitStages = $UpdatePackages -or $MakeDlls -or ($Publish -ne 'None')
if ($All) {
    $UpdatePackages = $true
    $MakeDlls = $true
    $Publish = 'Both'
} elseif (-not $hasExplicitStages) {
    # No switches: full one-shot run (packages + DLLs + both Windows apps)
    $UpdatePackages = $true
    $MakeDlls = $true
    $Publish = 'Both'
}

Log "Workspace root: $workspaceRoot"
Log "Stages: UpdatePackages=$UpdatePackages MakeDlls=$MakeDlls Publish=$Publish DryRun=$DryRun IncludeMajor=$IncludeMajor Configuration=$Configuration"

if (-not (Test-Path -LiteralPath $libProject)) {
    Fail "Missing library project: $libProject"
}
foreach ($app in $apps) {
    if (-not (Test-Path -LiteralPath $app.ProjectPath)) {
        Fail "Missing Windows project: $($app.ProjectPath)"
    }
}

if ($UpdatePackages) { Update-WindowsPackages }
if ($MakeDlls) { Invoke-MakeDlls }
if ($Publish -ne 'None') {
    foreach ($targetApp in (Get-PublishTargets -Selection $Publish)) {
        Invoke-PublishApp -App $targetApp
    }
}

Log 'Windows build automation finished successfully.'
