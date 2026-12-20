[CmdletBinding()]
param()
$ErrorActionPreference = "Stop"
$compiler = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path -LiteralPath $compiler)) { throw "The .NET Framework compiler is required." }
$build = Join-Path $PSScriptRoot "build"
New-Item -ItemType Directory -Path $build -Force | Out-Null
& $compiler /nologo /target:winexe /optimize+ "/out:$build\DriveCare.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Core.dll (Join-Path $PSScriptRoot "DriveCare.cs")
if ($LASTEXITCODE -ne 0) { throw "Compilation failed." }
Get-FileHash -LiteralPath (Join-Path $build "DriveCare.exe") -Algorithm SHA256
