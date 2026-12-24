# Enable error handling
$ErrorActionPreference = "Stop"
# Allow PowerShell script execution for this session
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass -Force

# Log file for debugging
$LOG_FILE = Join-Path $PSScriptRoot 'script_debug.log'
"Script started at $(Get-Date)" | Out-File -FilePath $LOG_FILE -Encoding utf8

# Function to log messages to both the log file and the console
function Log {
    param ([string]$message)
    $line = "$(Get-Date): $message"
    $line | Out-File -FilePath $LOG_FILE -Append -Encoding utf8
    Write-Host $line
}

# Publish NetworkMonitor for win-x64
Log "Publishing NetworkMonitor for win-x64"
# Use project path relative to script so publish runs even when invoked from another cwd
$projectPath = Join-Path -Path $PSScriptRoot -ChildPath 'NetworkMonitor-Maui.csproj'
if (!(Test-Path $projectPath)) {
    Log "ERROR: Project file not found at $projectPath"
    exit 1
}

# Run dotnet publish and stop if it fails to avoid copying stale files
Log "Running: dotnet publish \"$projectPath\" -c Release -r win-x64 --self-contained true"
# PowerShell 5.1 turns redirected native stderr into terminating errors when
# ErrorActionPreference is Stop; pause that for native commands and check exit codes.
$previousErrorActionPreference = $ErrorActionPreference
$ErrorActionPreference = "Continue"
try {
    $publishOutput = & dotnet publish "$projectPath" -c Release -r win-x64 --self-contained true 2>&1
    $publishExitCode = $LASTEXITCODE
} finally {
    $ErrorActionPreference = $previousErrorActionPreference
}
$publishOutput | Out-String | Out-File -Append -Encoding utf8 $LOG_FILE
if ($publishExitCode -ne 0) {
    Log "ERROR: dotnet publish failed with exit code $publishExitCode"
    Log "Publish output: $publishOutput"
    exit 1
}

Log "Publish completed with output: $publishOutput"

# Resolve the active publish output so the script keeps working if the project framework changes
$projectXml = [xml](Get-Content -Path $projectPath -Raw)
$targetFramework = $projectXml.Project.PropertyGroup.TargetFramework |
    Where-Object { $_ -and $_.Trim() } |
    Select-Object -First 1

if (-not $targetFramework) {
    $targetFramework = ($projectXml.Project.PropertyGroup | Where-Object { $_.TargetFramework -and $_.TargetFramework.Trim() } | Select-Object -First 1).TargetFramework
}

if (-not $targetFramework) {
    Log "ERROR: Could not determine TargetFramework from $projectPath"
    exit 1
}

$windowsSourcePath = Join-Path $PSScriptRoot "bin\Release\$targetFramework\win-x64\publish"
if (!(Test-Path $windowsSourcePath)) {
    $fallback = Get-ChildItem -Path (Join-Path $PSScriptRoot 'bin\Release') -Directory -Recurse -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -match '\\win-x64\\publish$' } |
        Sort-Object LastWriteTime -Descending |
        Select-Object -First 1

    if ($fallback) {
        $windowsSourcePath = $fallback.FullName
    }
}

if (!(Test-Path $windowsSourcePath)) {
    Log "ERROR: Source path '$windowsSourcePath' does not exist!"
    exit 1
}

Log "Using publish source path: $windowsSourcePath"

# Files to copy
$filesToCopy = @( "NetworkMonitor.dll","System*.dll", "PuppeteerSharp.dll", "RestSharp.dll", "Nito*.dll", "Nanoid.dll", "mscorlib.dll", "netstandard.dll", "HtmlAgilityPack.dll", "FluentFTP.dll", "Betalgo.Ranul.OpenAI.dll", "BouncyCastle.Cryptography.dll", "Microsoft.Extensions*.dll", "Microsoft.IdentityModel*.dll", "Microsoft.Bcl.AsyncInterfaces.dll", "Microsoft.CodeAnalysis.CSharp.dll", "Microsoft.CodeAnalysis.dll", "Microsoft.CSharp.dll", "Markdig.dll", "MessagePack*.dll")

# Windows DLL destinations
$workspaceRoot = Split-Path -Path $PSScriptRoot -Parent
$windowsDestinations = @(
    (Join-Path $workspaceRoot 'NetworkMonitorAgent\Resources\Raw\windowsdlls'),
    (Join-Path $workspaceRoot 'QuantumSecure\Resources\Raw\windowsdlls')
)

# Copy Windows DLLs directly to both apps' resource folders
foreach ($dest in $windowsDestinations) {
    if (!(Test-Path $dest)) {
        Log "WARNING: Destination path '$dest' does not exist. Creating it."
        New-Item -ItemType Directory -Path $dest -Force | Out-Null
    }

    Log "Copying files to $dest"
    $copiedCount = 0
    foreach ($file in $filesToCopy) {
        $matchedFiles = Get-ChildItem -Path $windowsSourcePath -Filter $file -File -ErrorAction SilentlyContinue
        if ($matchedFiles) {
            foreach ($match in $matchedFiles) {
                Copy-Item -Path $match.FullName -Destination $dest -Force -ErrorAction Stop
                $copiedCount++
                Log "Copied: $($match.Name) to $dest"
            }
        } else {
            Log "WARNING: File pattern not found: $file"
        }
    }

    if ($copiedCount -eq 0) {
        Log "ERROR: No files were copied from '$windowsSourcePath' to '$dest'"
        exit 1
    }
    Log "Copied $copiedCount files to $dest"

    $targetFile = "System.IO.Compression.Native.dll"
    $filePath = Join-Path -Path $dest -ChildPath $targetFile
    if (Test-Path $filePath) {
        Remove-Item -Path $filePath -Force -ErrorAction Stop
        Log "Deleted: $filePath"
    }
}

# Use the Agent manifest generator for both destinations; it writes the current folder's manifest
$manifestScript = Join-Path -Path $windowsDestinations[0] -ChildPath 'create-manifest-windows.ps1'
if (!(Test-Path $manifestScript)) {
    Log "ERROR: Manifest script not found: $manifestScript"
    exit 1
}

foreach ($dest in $windowsDestinations) {
    Log "Running create-manifest for $dest using $manifestScript"
    Push-Location $dest
    $previousErrorActionPreference = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        $manifestOutput = powershell -ExecutionPolicy Bypass -File $manifestScript 2>&1
        $manifestExitCode = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $previousErrorActionPreference
        Pop-Location
    }
    $manifestOutput | Out-String | Out-File -Append -Encoding utf8 $LOG_FILE
    if ($manifestExitCode -ne 0) {
        Log "ERROR: Manifest generation failed for '$dest' with exit code $manifestExitCode"
        exit 1
    }
    Log "Manifest generated for $dest"
}

Log "Script completed successfully"
"Script completed successfully. Check $LOG_FILE for details." | Out-File -Append -Encoding utf8 $LOG_FILE
Write-Host "Script completed successfully. Check $LOG_FILE for details."
