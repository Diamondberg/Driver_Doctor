$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /codepage:65001 /optimize+ /r:System.Management.dll /r:Microsoft.CSharp.dll /out:DriverDoctor.exe Doctor.cs
if ($LASTEXITCODE) {throw 'Compile failed'}
$p=Start-Process -FilePath "$PSScriptRoot\DriverDoctor.exe" -ArgumentList '--test' -WindowStyle Hidden -Wait -PassThru
if ($p.ExitCode -ne 0) {throw 'Filter tests failed'}
Get-FileHash DriverDoctor.exe
