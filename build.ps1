param([switch]$SelfTest)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$csc = "$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe"
$out = Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory $out -Force | Out-Null

$sources = @('Program.cs', 'GameOptions.cs', 'Lang.cs', 'LiveAssist.cs', 'TrainerForm.cs', 'OptionRow.cs', 'EulaForm.cs', 'PlayerTrail.cs', 'Properties\AssemblyInfo.cs') |
    ForEach-Object { Join-Path $PSScriptRoot "src\$_" }
$flags = @('/nologo', '/codepage:65001', '/optimize+', '/platform:x86', "/win32manifest:$PSScriptRoot\src\app.manifest")

$resources = @()
$assets = Join-Path $PSScriptRoot 'assets'
foreach ($pack in 'gore', 'limb', 'dgvoodoo', 'patch11') {
    $dir = Join-Path $assets $pack
    if (!(Test-Path $dir)) {
        Write-Warning "assets\$pack is missing. The matching trainer option will not work in this build."
        continue
    }
    foreach ($file in Get-ChildItem $dir -Recurse -File) {
        $name = $file.FullName.Substring($assets.Length + 1).Replace('\', '/')
        $resources += "/resource:$($file.FullName),$name"
    }
}
$icon = Join-Path $assets 'trainer.ico'
if (Test-Path $icon) { $flags += "/win32icon:$icon" }

$exe = Join-Path $out 'PaybackTrainer.exe'
& $csc @flags /target:winexe "/out:$exe" @resources @sources
if ($LASTEXITCODE) { throw 'Build failed' }

if ($SelfTest) {
    $check = Start-Process -FilePath $exe -ArgumentList '--selftest' -Wait -PassThru
    if ($check.ExitCode) { throw "Self-test failed with exit code $($check.ExitCode)" }
}
Write-Host "Built $exe"
