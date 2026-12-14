# APK-INSTALLER-ONTO-QUEST

Quest APK Installer puts APK files on a Meta Quest headset from a Windows PC. An APK is an Android app file. The app uses ADB (Android Debug Bridge) to talk to the headset.

This repository has the app source code. It does not include the built setup file. To make the setup, see [BUILD.md](BUILD.md).

Current version: 4.0.26.

## What it does

- Installs APK files on one or more headsets.
- Finds free apps in the SideQuest catalog and installs them.
- Shows the headset model, software build, battery, storage and ADB state.
- Shows a live screen picture, FPS and performance numbers.
- Stops or allows the headset's system updates.
- Checks root support against live sources and guides the steps on supported builds.

It does not flash firmware, unlock the bootloader, factory reset the headset or bypass a root check.

## What you need

- A Windows 10 or 11 PC.
- .NET Framework 4.8. Windows 11 has it. The setup checks for it.
- A Meta Quest headset in Developer Mode. Turn on Developer Mode in the Meta Horizon phone app.
- A USB cable that can carry data.
- Permission for USB debugging from this PC.

The app sets up its own copy of ADB. You do not need to install ADB.

## Install the app

If you have `Quest APK Installer Setup.exe`, run it. The setup asks for administrator rights and installs the app in `C:\Program Files\Quest APK Installer`.

The setup needs .NET Framework 4.8. If it is missing, install it from Microsoft, then run the setup again.

To make the setup from this source, see [BUILD.md](BUILD.md).

To remove the app, use **Settings > Apps > Installed apps > Quest APK Installer > Uninstall**.

## First run

1. Connect the headset to the PC with the USB cable.
2. Put on the headset. If it asks to allow USB debugging, press **Allow**. Select **Always allow from this computer** if you want.
3. Open Quest APK Installer. The splash video plays first. Click it or press a key to skip it.
4. Wait for the headset card. It shows the model and the software build.
5. If the card is not ready, press **Dev mode** on the card or **Diagnose** at the top. The screen shows the steps.

## The headset card

- Click a headset card to open its details: model, Android build, firmware, battery, storage, RAM, display, Wi-Fi, app counts and the list of apps installed from outside the store. **Copy report** saves the page as text.
- Click the small box on the card to pick the headset for an install.
- A ready card has **Tools** and **Root** buttons. A card that is not ready has **Dev mode** and **How to fix**.
- The app scans for headsets by itself. **Refresh** is only for a forced look.

## Install an APK file

1. Open the **APK INSTALLER** tab.
2. Drag an APK into the **SELECT PAYLOAD (APK)** box, paste its file path, or press **Browse** and choose the file.
3. Pick the headset: click the small box on its card. **Select all** picks every ready headset.
4. Press **INSTALL APK ONTO HEADSET**.
5. Put on the headset and open **Library > Unknown Sources** to start the app.

With more than one headset, the app installs on all selected headsets. It shows one status line for each headset and ends with **APP INSTALLED**.

If the APK is already installed with a different signature, the install fails. Uninstall the old copy first. That removes its app data.

## Find free apps

The **FIND APKS** tab reads the public SideQuest catalog.

1. Type an app name in the search box and press **Search**.
2. Press **INSTALL** on an app row. A click anywhere on the row does the same.
3. Pick the headset and press the big install button.

The **INSTALL TO** chips at the top choose the headsets for the picker. **All** picks every ready headset.

The app downloads and installs only a free app with one direct `https://` APK file. The row shows **INSTALL** when it finds one. It shows **NO FILE** for a paid app or an app with no direct file, and **CHECK FAILED** if the check fails. Press **CHECK FAILED** to try the check again. **OPEN PAGE** opens the app's page. The app does not install a paid app, an extra data file (OBB), a multi-part download or a page link.

**INSTALL SIDEQUEST** puts the SideQuest app on the headset. **Use newest APK** loads the newest APK from your Downloads folder and goes back to the installer tab.

The app does not buy apps and does not download paid apps.

## Headset tools

Click **Tools** on a ready headset card.

- **Stop system updates**: turns off the headset's own updater. See below.
- **Keep screen on**: keeps the screen awake until the next restart, or changes the headset sleep settings until you turn it off. This uses more battery and makes the headset warmer.
- **FPS and stats overlay**: shows an FPS graph over games. It uses Meta's OVR Metrics service. Nothing is installed, and the setting clears when the headset restarts.
- **Screen and performance**: shows a left-eye picture, ping, refresh rate, battery, temperature, free RAM and the foreground app.

### Stop system updates

The **STOP SYSTEM UPDATES** card is at the top of the Tools screen. It reads the headset and shows:

- **Updates: on**
- **Updates: STOPPED**
- **Updates: unknown. Check the cable.**

The card has two buttons:

- **Stop updates** runs `adb shell pm disable-user --user 0 com.oculus.updater`.
- **Allow updates** runs `adb shell pm enable --user 0 com.oculus.updater`.

The stop button asks first. The warning starts on **No**, so Enter does not stop updates.

Stopping updates keeps the software, games, apps and saves on the headset. The headset keeps its current software and does not take system updates until you allow them again. Do not stop updates while an update is downloading or installing.

A stopped updater does not block app installs from this installer.

The card reads the headset's disabled app list, so it shows the headset's state, not the app's last action.

## Root and firmware

Root is optional. It can remove the headset's safety limits, and a mistake can stop the headset from starting. Read the warnings first.

The **Root** screen checks the headset model and software build against live release notes. It offers one-click root only when the build is **SUPPORTED**. On a newer build it shows why root is blocked. It does not bypass the check.

The screen also has read-only pages for recovery, firmware and rollback. They do not change the headset.

See [ROOT-AND-FIRMWARE.md](ROOT-AND-FIRMWARE.md) for the full rules and sources.

## Tests

The app has 293 built-in checks. They do not need a headset and do not change one.

```
# 293 checks: parsing, labels, cache, network failures, screen layout
"source/bin/Release/net48/Quest APK Installer.exe" --selftest
# result: %TEMP%\qai-selftest.txt

# one live read of the root sources
"source/bin/Release/net48/Quest APK Installer.exe" --compatcheck
# result: %TEMP%\qai-compat-live.txt

# one live read of the SideQuest app data
"source/bin/Release/net48/Quest APK Installer.exe" --sidequestcheck
# result: %TEMP%\qai-sidequest-live.txt

# one read-only check of every connected headset
"source/bin/Release/net48/Quest APK Installer.exe" --check
# result: %TEMP%\qai-device-check.txt
```

`--check` reads the model, software build, bootloader, battery, storage, ADB and the PC disk. It writes a report. It does not install or change anything.

## Build

To build the app and the setup, see [BUILD.md](BUILD.md).

You need the .NET SDK and NSIS 3.

```
.\build.cmd
```

The app lands in `source\bin\Release\net48\`. The setup lands in `dist\`. The build runs the 293 checks and stops if one fails.

## Folders

| Path | What it is |
|---|---|
| `source/` | The app source (C#, .NET Framework 4.8, WinForms) |
| `source/Assets/` | The icon, logo and splash video |
| `installer/installer.nsi` | The setup script |
| `installer/app/` | The app exe for the setup (the build makes it) |
| `dist/` | The setup (the build makes it) |
| `build.cmd` | Builds the app, runs the tests and makes the setup |
| `BUILD.md` | Build steps |
| `ROOT-AND-FIRMWARE.md` | Root, recovery and firmware details |

The `bin`, `obj`, `installer/app` and `dist` folders are not in the repository. `build.cmd` makes them.

## Troubleshooting

**No headset card appears.**
- Use a USB data cable, not a charge-only cable.
- Put on the headset and unlock it.
- Press **Allow** when the headset asks about USB debugging.
- Turn on Developer Mode in the Meta Horizon phone app.
- Press **Diagnose** or **Dev mode** and follow the steps.

**The headset says "unauthorized".**
Put on the headset and press **Allow**. If no prompt appears, turn USB debugging off and on in the headset's developer settings, then reconnect the cable.

**An APK will not install.**
- Check that the file is a complete APK for Android.
- Check the headset storage.
- If the app is already installed with a different signature, uninstall the old copy first. This removes its data.
- Close other programs that use ADB, such as SideQuest, then try again.

**The updates card says "unknown".**
Check the cable and the connection, then open Tools again. Both buttons still work.

**The setup says .NET Framework 4.8 is missing.**
Install .NET Framework 4.8 from Microsoft, then run the setup again.

## Project history

The app started as a decompiled copy of the original Quest APK Installer. The source was rebuilt, screens were added, and a splash video was embedded in the exe. The splash plays for about 6 seconds. Click it or press a key to skip it. If the video cannot play, the app opens at once.

To change the video, replace `source/Assets/splash.mp4`, re-encode it with `-map_metadata -1`, and rebuild.

The exe is about 14 MB because the video is embedded.

## License

BSD-2-Clause. See [LICENSE](LICENSE).
