# DriveCare

DriveCare is a Windows desktop interface for checking and optimising local fixed drives. It displays drive space and a readable Windows report.

## Build

Run `.\build.ps1` on Windows with the .NET Framework compiler available. The executable is written to `build\DriveCare.exe`.

## Use

Choose a local drive, then select **Analyze** or **Optimize drive**. Windows requests administrator permission when needed. The app asks for confirmation before starting an operation.

Analyze invokes the Windows drive analysis. Optimize uses Windows' media-aware optimisation. DriveCare does not run either operation automatically. Windows may reject unsupported or busy volumes.

The app does not digitally sign its executable. Verify the source and build provenance before sharing it. Keep backups of important data.

The included Windows executable is in `build/DriveCare.exe`. Its SHA-256 is recorded in `SHA256SUMS.txt`. You can also build it from the included source.

DriveCare is released under the MIT License. See `LICENSE`.

## Reference

[Microsoft's defrag command documentation](https://learn.microsoft.com/windows-server/administration/windows-commands/defrag)
