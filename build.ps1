[CmdletBinding()]
param(
    [string]$ZigPath = "zig",
    [switch]$WithTests
)

$ErrorActionPreference = "Stop"
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Path "build" -Force | Out-Null
    & $ZigPath rc /fo build\icon.res icon.rc
    if ($LASTEXITCODE -ne 0) { throw "Resource compilation failed." }

    $flags = @("-target", "x86_64-windows-gnu", "-Oz", "-s", "-fno-exceptions",
        "-fno-rtti", "-fno-unwind-tables", "-fno-asynchronous-unwind-tables",
        "-municode", "-ffunction-sections", "-fdata-sections",
        "-Wl,--gc-sections", "-Wl,--subsystem,windows")
    $libraries = @("build\icon.res", "-luser32", "-lgdi32", "-lbcrypt")
    & $ZigPath c++ @flags amalgam.cpp @libraries -o build\ReplayArc.exe
    if ($LASTEXITCODE -ne 0) { throw "Release compilation failed." }

    if ($WithTests) {
        & $ZigPath c++ @flags -DRA_QA amalgam.cpp test.cpp @libraries -lshell32 -o build\ReplayArc-QA.exe
        if ($LASTEXITCODE -ne 0) { throw "Test runner compilation failed." }
    }
    Get-FileHash -LiteralPath "build\ReplayArc.exe" -Algorithm SHA256
} finally {
    Pop-Location
}
