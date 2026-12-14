# Build Quest APK Installer 4.0.26

You need:

- Windows 10 or 11.
- The .NET SDK. The app uses .NET Framework 4.8.
- NSIS 3, to make the setup file.

## One command

Open Command Prompt in this folder. Then run:

    .\build.cmd

If `makensis` is not in PATH, give its full path:

    .\build.cmd "C:\Program Files (x86)\NSIS\makensis.exe"

The command does three steps:

1. Builds the app.
2. Runs the 293 self-tests.
3. Makes the setup file.

The last line must be `293 passed, 0 failed`.

## Files

- App: `source\bin\Release\net48\Quest APK Installer.exe`
- Setup: `dist\Quest APK Installer Setup.exe`
- Test report: `%TEMP%\qai-selftest.txt`

## Install on this PC

    dist\Quest APK Installer Setup.exe /S

`/S` installs with no windows. It needs administrator rights.
