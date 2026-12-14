# Build Quest APK Installer 4.0.26

You need:

- Windows 10 or 11.
- The .NET SDK. The project targets .NET Framework 4.8 and uses the `Microsoft.NETFramework.ReferenceAssemblies` package, so you do not need the 4.8 Developer Pack to build. The app needs .NET Framework 4.8 to run.
- NSIS 3, to make the setup file.

## One command

Open Command Prompt in this folder. Then run:

    .\build.cmd

If `makensis` is not in PATH, give its full path:

    .\build.cmd "C:\Program Files (x86)\NSIS\makensis.exe"

The command does three steps:

1. Builds the app.
2. Runs the 293 checks.
3. Makes the setup file.

The last line of `%TEMP%\qai-selftest.txt` must be `293 passed, 0 failed`. The build stops if a check fails.

The first build downloads the .NET reference assemblies package from NuGet. Later builds can run offline. The build does not need a headset.

## Files

- App: `source\bin\Release\net48\Quest APK Installer.exe`
- Setup: `dist\Quest APK Installer Setup.exe`
- Test report: `%TEMP%\qai-selftest.txt`

The `bin`, `obj`, `installer\app` and `dist` folders are build output. They are not in the repository.

`build.cmd` uses `-t:Rebuild`, so a changed icon in `source/Assets/app.ico` is picked up. A plain `dotnet build` can keep the old icon.

## Install on this PC

    dist\Quest APK Installer Setup.exe /S

`/S` installs with no windows. It needs administrator rights.

## If the build fails

- `dotnet` was not found: install the .NET SDK, then open a new Command Prompt.
- `makensis` was not found: pass the full path to `makensis.exe`, as shown above.
- `293 passed, 0 failed` is not the last line: open `%TEMP%\qai-selftest.txt` and read the failed check.
- The setup says .NET Framework 4.8 is missing: install .NET Framework 4.8, then run the setup again.
