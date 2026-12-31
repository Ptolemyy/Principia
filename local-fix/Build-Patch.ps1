param(
    [Parameter(Mandatory=$true)][string]$KspDir,
    [string]$Original
)
$ErrorActionPreference='Stop'
$KspDir=(Resolve-Path -LiteralPath $KspDir).Path
$managed=Join-Path $KspDir 'KSP_x64_Data\Managed'
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$dir=Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
Copy-Item -LiteralPath "$managed\Mono.Cecil.dll" -Destination $dir -Force
& $csc /nologo /target:exe "/out:$dir\patch.exe" "/reference:$dir\Mono.Cecil.dll" "$PSScriptRoot\PrincipiaPrecalcPatch.cs"
if ($LASTEXITCODE -ne 0) { throw 'Patcher compilation failed.' }
& $csc /nologo /target:exe "/out:$dir\fixture.exe" "$PSScriptRoot\PrincipiaPrecalcFixture.cs"
if ($LASTEXITCODE -ne 0) { throw 'Fixture compilation failed.' }
$before = & "$dir\fixture.exe"
if ($LASTEXITCODE -eq 0 -or ($before -join ' ') -notmatch 'parts_.empty') { throw 'Regression fixture did not reproduce the original issue.' }
& "$dir\patch.exe" "$dir\fixture.exe" "$dir\fixture-patched.exe" $managed
if ($LASTEXITCODE -ne 0) { throw 'Test patch failed.' }
& "$dir\fixture-patched.exe"
if ($LASTEXITCODE -ne 0) { throw 'Regression failed.' }
if ($Original) {
    $Original=(Resolve-Path -LiteralPath $Original).Path
    if ((Get-FileHash -LiteralPath $Original).Hash -ne '93E2F0E986EAAFB97F164A53ECDB15D2A59534453BBBEA3A9189244A8F25A28C') {
        throw 'Expected the original Windows Lie 2026110907 adapter. Other builds are unsupported.'
    }
    & "$dir\patch.exe" $Original "$dir\ksp_plugin_adapter.dll" $managed
    if ($LASTEXITCODE -ne 0) { throw 'Adapter patch failed.' }
    Get-FileHash -LiteralPath "$dir\ksp_plugin_adapter.dll"
}
