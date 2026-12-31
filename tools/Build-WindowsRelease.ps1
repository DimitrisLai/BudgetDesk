[CmdletBinding()]
param([string]$ReviewedPackage = '')

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Set-Location (Split-Path $PSScriptRoot -Parent)
$root = (Get-Location).Path
$version = (Get-Content -LiteralPath 'VERSION' -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'VERSION must contain a stable three-part version.' }
$assemblyVersion = "$version.0"
$program = Get-Content -LiteralPath 'Source/Program.cs' -Raw
foreach ($attribute in @('AssemblyVersion', 'AssemblyFileVersion')) {
    if ($program -notmatch ($attribute + '\("' + [regex]::Escape($assemblyVersion) + '"\)')) {
        throw "$attribute does not match VERSION."
    }
}
$manifest = [xml](Get-Content -LiteralPath 'Source/app.manifest' -Raw)
if ($manifest.assembly.assemblyIdentity.version -ne $assemblyVersion) { throw 'Manifest version does not match VERSION.' }

$temporary = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { [IO.Path]::GetTempPath() }
$work = Join-Path $temporary ('budgetdesk-release-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
$referenceZip = Join-Path $work 'net45-reference-assemblies.zip'
Invoke-WebRequest -Uri 'https://api.nuget.org/v3-flatcontainer/microsoft.netframework.referenceassemblies.net45/1.0.3/microsoft.netframework.referenceassemblies.net45.1.0.3.nupkg' -OutFile $referenceZip
$referenceHash = '23a9f94ea3e2cb88cd8341af75b811c6fb5cb82516fc696e95ed4620279128e3'
if ((Get-FileHash -LiteralPath $referenceZip -Algorithm SHA256).Hash.ToLowerInvariant() -ne $referenceHash) {
    throw 'Microsoft .NET Framework reference package checksum mismatch.'
}
Expand-Archive -LiteralPath $referenceZip -DestinationPath (Join-Path $work 'references')
$referenceFolder = Join-Path $work 'references/build/.NETFramework/v4.5'
$csc = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET/Framework/v4.0.30319/csc.exe' }
if (-not (Test-Path -LiteralPath $csc)) { throw 'Windows .NET Framework C# compiler is missing.' }
$references = @('mscorlib.dll', 'System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll', 'System.Security.dll', 'System.Web.Extensions.dll', 'System.Xml.dll')
$common = @('/nologo', '/noconfig', '/nostdlib+', '/warn:4', '/warnaserror+', '/langversion:5', '/codepage:65001', '/platform:anycpu', '/optimize+')
foreach ($reference in $references) {
    $path = Join-Path $referenceFolder $reference
    if (-not (Test-Path -LiteralPath $path)) { throw "Reference assembly missing: $reference" }
    $common += "/reference:$path"
}
$sources = @(Get-ChildItem -LiteralPath 'Source' -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)

$staging = Join-Path $work 'package'
$package = Join-Path $staging 'BudgetDesk'
New-Item -ItemType Directory -Path $package | Out-Null
$tracked = @(& git ls-files)
if ($LASTEXITCODE -ne 0 -or $tracked.Count -eq 0) { throw 'Cannot enumerate tracked source files.' }
# Only the ten reviewed synthetic fixtures are permitted in TestData.
$fixtures = @{}
foreach ($line in Get-Content -LiteralPath 'tools/Synthetic-Inputs.sha256') {
    $digest, $sample = $line -split '  ', 2
    if ($sample -cnotmatch '^TestData/0[0-9]-[A-Za-z0-9-]+\.fixture$' -or
        $sample -cnotin $tracked -or $fixtures.ContainsKey($sample) -or
        (Get-FileHash -LiteralPath $sample -Algorithm SHA256).Hash.ToLowerInvariant() -cne $digest) {
        throw "Unexpected or altered fixture: $sample"
    }
    $fixtures[$sample] = $digest
}
if ($fixtures.Count -ne 10) { throw 'Expected ten isolated test fixtures.' }
foreach ($relative in $tracked) {
    if (($relative -like 'TestData/*' -or $relative -like '*.fixture') -and !$fixtures.ContainsKey($relative)) {
        throw "Unreviewed sample: $relative"
    }
    if ($relative -match '(?i)(\.exe|\.dll|\.zip|\.json)$') { throw "Unexpected generated or data file tracked in source: $relative" }
    $destination = Join-Path $package $relative
    New-Item -ItemType Directory -Path (Split-Path $destination -Parent) -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $root $relative) -Destination $destination
}
$executable = Join-Path $package 'BudgetDesk.exe'
if ($ReviewedPackage) {
    # Promote the exact Windows-tested 1.0.1 binary, preserving its reviewed hash.
    if ($version -ne '1.0.1') { throw 'Reviewed-package promotion is restricted to version 1.0.1.' }
    $reviewedZip = (Get-Item -LiteralPath $ReviewedPackage).FullName
    if ((Get-FileHash -LiteralPath $reviewedZip -Algorithm SHA256).Hash.ToLowerInvariant() -ne '7003cf18e4de56a5c6712adf8165fda70fe28c1357dac244409a8bb249dff390') {
        throw 'Reviewed candidate archive checksum mismatch.'
    }
    $reviewedRoot = Join-Path $work 'reviewed'
    Expand-Archive -LiteralPath $reviewedZip -DestinationPath $reviewedRoot
    $reviewed = Join-Path $reviewedRoot 'BudgetDesk'
    foreach ($line in Get-Content -LiteralPath (Join-Path $reviewed 'SHA256SUMS.txt')) {
        $digest, $relative = $line -split '  ', 2
        if ((Get-FileHash -LiteralPath (Join-Path $reviewed $relative) -Algorithm SHA256).Hash.ToLowerInvariant() -ne $digest) {
            throw "Reviewed package file checksum mismatch: $relative"
        }
    }
    $sourceNames = @(Get-ChildItem -LiteralPath 'Source' -File | Sort-Object Name | ForEach-Object Name)
    $reviewedNames = @(Get-ChildItem -LiteralPath (Join-Path $reviewed 'Source') -File | Sort-Object Name | ForEach-Object Name)
    if (Compare-Object $sourceNames $reviewedNames) { throw 'Reviewed and current source file sets differ.' }
    foreach ($relative in @($sourceNames | ForEach-Object { 'Source/' + $_ }) + @('BudgetDesk.exe.config', 'VERSION')) {
        if ((Get-FileHash -LiteralPath (Join-Path $root $relative) -Algorithm SHA256).Hash -ne
            (Get-FileHash -LiteralPath (Join-Path $reviewed $relative) -Algorithm SHA256).Hash) {
            throw "Current application input differs from reviewed candidate: $relative"
        }
    }
    $reviewedExecutable = Join-Path $reviewed 'BudgetDesk.exe'
    if ((Get-FileHash -LiteralPath $reviewedExecutable -Algorithm SHA256).Hash.ToLowerInvariant() -ne '2b312bd79f3a835296d8f3f7b0386911a7c449e46f1b3106850de93c968fa7cd') {
        throw 'Reviewed executable checksum mismatch.'
    }
    Copy-Item -LiteralPath $reviewedExecutable -Destination $executable
    Write-Host 'Retained the exact reviewed 1.0.1 executable; application source/configuration match.'
} else {
    & $csc @common '/target:winexe' '/main:BudgetDesk.Program' '/win32manifest:Source/app.manifest' '/win32icon:Source/BudgetDesk.ico' "/out:$executable" @sources
    if ($LASTEXITCODE -ne 0) { throw 'Windows application compilation failed.' }
}
if ([Diagnostics.FileVersionInfo]::GetVersionInfo($executable).FileVersion -ne $assemblyVersion) { throw 'Compiled executable version is incorrect.' }

$checks = Join-Path $work 'checks'
New-Item -ItemType Directory -Path $checks | Out-Null
function Run-CheckedProcess {
    param([string]$Executable, [string[]]$Arguments, [string]$Name, [int]$TimeoutSeconds = 180)
    $stdout = Join-Path $checks "$Name.stdout.txt"
    $stderr = Join-Path $checks "$Name.stderr.txt"
    $start = @{ FilePath = $Executable; PassThru = $true; NoNewWindow = $true; RedirectStandardOutput = $stdout; RedirectStandardError = $stderr }
    if ($Arguments.Count -gt 0) { $start.ArgumentList = $Arguments }
    $elapsed = [Diagnostics.Stopwatch]::StartNew()
    Write-Host "Running $Name on Windows"
    $process = Start-Process @start
    if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
        Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
        foreach ($log in @($stdout, $stderr)) {
            if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Tail 30 | ForEach-Object { Write-Host $_ } }
        }
        throw "$Name exceeded its timeout."
    }
    $process.WaitForExit()
    $elapsed.Stop()
    $exitCode = $process.ExitCode
    Write-Host "$Name exited with $exitCode after $($elapsed.ElapsedMilliseconds) ms"
    $lines = @()
    foreach ($log in @($stdout, $stderr)) {
        if (Test-Path -LiteralPath $log) { $lines += @(Get-Content -LiteralPath $log) }
    }
    $lines | ForEach-Object { Write-Host $_ }
    $lines | Set-Content -LiteralPath (Join-Path $package "Tests/Windows-CI-$Name.txt") -Encoding utf8
    if ($exitCode -ne 0) { throw "$Name failed with exit code $exitCode." }
}
function Build-Test {
    param([string]$Name, [string[]]$TestSources)
    $output = Join-Path $checks "$Name.exe"
    $resolvedSources = @($TestSources | ForEach-Object { (Get-Item -LiteralPath $_).FullName })
    $diagnostics = @(& $csc @common '/target:exe' "/main:$Name" "/out:$output" @resolvedSources 2>&1)
    $compilerExit = $LASTEXITCODE
    $diagnostics | ForEach-Object { Write-Host $_ }
    if ($compilerExit -ne 0) { throw "$Name compilation failed." }
    return $output
}

$exeHash = (Get-FileHash -LiteralPath $executable -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $package 'EXE-SHA256.txt'), "$exeHash`n", [Text.UTF8Encoding]::new($false))
Add-Type -AssemblyName System.Windows.Forms
$workArea = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea
$desktopInfo = "Windows UI working area: $($workArea.Width) x $($workArea.Height)"
Write-Host $desktopInfo
$suites = @(Get-ChildItem -LiteralPath Tests -Filter '*Tests.cs' -File | Sort-Object Name | ForEach-Object BaseName)
if ($suites.Count -ne 21) { throw 'Expected 21 suites.' }
$runner = [IO.File]::ReadAllText((Join-Path $root 'WindowsRunner.cs'))
foreach ($name in $suites) {
    if (!$runner.Contains('"' + $name + '"')) { throw "Local runner missing $name." }
}
$null = Build-Test -Name 'WindowsRunner' -TestSources @('WindowsRunner.cs')
foreach ($name in $suites) {
    $test = Build-Test -Name $name -TestSources @($sources + "Tests/$name.cs")
    $inputs = @()
    if ($name -eq 'FrameworkCompatibilityTests') { $inputs = @("`"$executable`"", '--ci', $exeHash) }
    elseif ($name -eq 'StartupSmokeTests') { $inputs = @("`"$executable`"") }
    elseif ($name -in @('SampleTests','FinalTests','FinalUiTests','PatchTests')) {
        $inputs = @('"' + (Join-Path $root 'TestData') + '"')
    }
    Run-CheckedProcess -Executable $test -Arguments $inputs -Name $name -TimeoutSeconds 300
}
if ((Get-FileHash -LiteralPath $executable).Hash.ToLowerInvariant() -ne $exeHash) { throw 'EXE changed while testing.' }
$evidence = @(
    "Budget Desk $version — native Windows release checks",
    "Commit: $env:GITHUB_SHA",
    "Run: https://github.com/$env:GITHUB_REPOSITORY/actions/runs/$env:GITHUB_RUN_ID",
    'Application and test sources use the Microsoft Windows C# compiler and checksum-verified .NET Framework 4.5 references.',
    $(if ($ReviewedPackage) { 'Promoted the unchanged reviewed 1.0.1 executable after checking archive, source, configuration and executable hashes.' } else { 'Compiled a new application executable for this release.' }),
    '21 suites completed. Source, UI, accounting, EXE compatibility and four packaged EXE startup checks passed.',
    ('Suite inventory: ' + ($suites -join ', ')),
    ('UTC: ' + [DateTime]::UtcNow.ToString('o')),
    ('OS: ' + [Environment]::OSVersion + ' / locale: ' + [CultureInfo]::CurrentCulture.Name),
    $desktopInfo,
    'History checks verify every displayed transaction ID across all pages after clearing filters.',
    'Retention checks cover rapid saves, equal timestamps, a backward clock step and preservation of manual backups.',
    'Screenshot helpers run only in separate test executables; the public executable contains no screen-capture API calls.',
    'Checks use synthetic data only. The ZIP includes the ten reviewed fixtures. No live budgets or test executables are included.',
    ('Executable SHA-256: ' + (Get-FileHash -LiteralPath $executable -Algorithm SHA256).Hash.ToLowerInvariant())
)
$evidence | Set-Content -LiteralPath (Join-Path $package 'Tests/Windows-CI-summary.txt') -Encoding utf8
$evidence | Add-Content -LiteralPath (Join-Path $package 'VALIDATION.md') -Encoding utf8

# The launch folder exposes only the executable, its configuration and two named folders.
$support = Join-Path $package 'Support'
New-Item -ItemType Directory -Path $support | Out-Null
Get-ChildItem -LiteralPath $package -Force | Where-Object { $_.Name -notin @('BudgetDesk.exe', 'BudgetDesk.exe.config', 'Manuals', 'Support') } | ForEach-Object {
    Move-Item -LiteralPath $_.FullName -Destination $support
}
foreach ($language in @('English', 'Cesky', 'Ellinika')) {
    foreach ($extension in @('html', 'pdf')) {
        $relative = "Manuals/$language.$extension"
        if ((Get-FileHash -LiteralPath (Join-Path $package $relative)).Hash -ne (Get-FileHash -LiteralPath (Join-Path $root $relative)).Hash) {
            throw "Manual differs from the release source: $relative"
        }
    }
}
foreach ($manual in Get-ChildItem -LiteralPath (Join-Path $package 'Manuals') -Filter '*.html') {
    foreach ($match in [regex]::Matches([IO.File]::ReadAllText($manual.FullName), '<img src="([^"]+)"')) {
        $relative = 'Manuals/' + $match.Groups[1].Value
        if ((Get-FileHash -LiteralPath (Join-Path $package $relative)).Hash -ne (Get-FileHash -LiteralPath (Join-Path $root $relative)).Hash) {
            throw "Illustration differs from the manual source: $relative"
        }
    }
}
if ((Get-FileHash -LiteralPath (Join-Path $support 'IDEAS.md')).Hash -ne (Get-FileHash -LiteralPath (Join-Path $root 'IDEAS.md')).Hash) {
    throw 'The packaged future ideas differ from the release source.'
}
$manifestLines = @(Get-ChildItem -LiteralPath $package -Recurse -File -Force | Sort-Object FullName | ForEach-Object {
    $relative = [IO.Path]::GetRelativePath($package, $_.FullName).Replace('\', '/')
    ((Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + $relative)
})
[IO.File]::WriteAllLines((Join-Path $support 'SHA256SUMS.txt'), $manifestLines, [Text.UTF8Encoding]::new($false))
foreach ($line in $manifestLines) {
    $digest, $relative = $line -split '  ', 2
    if ((Get-FileHash -LiteralPath (Join-Path $package $relative) -Algorithm SHA256).Hash.ToLowerInvariant() -ne $digest) { throw "Package checksum mismatch: $relative" }
}

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$zip = Join-Path $dist "BudgetDesk_v${version}_Windows.zip"
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($staging, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    $entries = @($archive.Entries | Where-Object { -not $_.FullName.EndsWith('/') })
    if ($entries.Count -ne $manifestLines.Count + 1) { throw 'ZIP entry count differs from the checked package.' }
    if (@($entries | Where-Object { $_.FullName -match '(?i)\.(json|dll)$' }).Count -ne 0) { throw 'Runtime data or reference DLLs leaked into the ZIP.' }
    if (@($entries | Where-Object { $_.FullName -match '(?i)\.exe$' }).FullName -ne 'BudgetDesk/BudgetDesk.exe') { throw 'Unexpected executable in release ZIP.' }
} finally { $archive.Dispose() }
$zipHash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $dist 'SHA256SUMS.txt'), "$zipHash  $([IO.Path]::GetFileName($zip))`n", [Text.UTF8Encoding]::new($false))
Write-Host "Ready: $zip"
