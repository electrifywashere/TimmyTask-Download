# ReplayArc

ReplayArc is a portable Windows keyboard and mouse recorder for supervised, authorised desktop automation. It is free and open source under the MIT licence.

## Download

The Windows x64 build is in [downloads/ReplayArc.exe](downloads/ReplayArc.exe). Save it and check the [SHA-256 checksum](downloads/SHA256SUMS.txt) before running it. The executable is unsigned and Windows may show a publisher warning. A checksum verifies file integrity, not publisher identity or safety.

## Features

- Record and replay keyboard, mouse and wheel actions.
- Arrange up to five recordings in a playlist.
- Set playback speed, repeat counts and global shortcuts.
- Stop playback with the configured emergency key.
- Save and load recordings in supported formats, including compact and JSON formats.
- Export a standalone macro executable with integrity verification.

Recordings can contain sensitive input. Review them before sharing and avoid recording passwords. Only automate software and systems you are authorised to use. Some protected or elevated applications may reject synthetic input.

## Build on Windows

Install Zig 0.15.2, then run PowerShell from this directory:

```powershell
.\build.ps1 -ZigPath "C:\path\to\zig.exe"
```

The executable is written to `build\ReplayArc.exe`. To also compile the test runner:

```powershell
.\build.ps1 -ZigPath "C:\path\to\zig.exe" -WithTests
```

The test runner supports `--self-test <report-path>`. Tests generate synthetic files in `qa-native`. Review the source before running it.

## Licence and notices

The project source and original artwork are available under [MIT](LICENSE). Toolchains and Windows components retain their own licences. See [third-party notices](THIRD_PARTY_NOTICES.md) and the [included licence notices](licenses).

ReplayArc is independently developed and is not affiliated with TinyTask or Microsoft. Windows may warn about unsigned executables. Verify the source and build provenance before running one.
