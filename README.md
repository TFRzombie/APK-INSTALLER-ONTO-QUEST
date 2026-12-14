# APK-INSTALLER-ONTO-QUEST

It installs APKs from your PC onto your Quest headset. It also does rooting for you, and it downloads many APKs for you, like SideQuest.

To build it, see [BUILD.md](BUILD.md). The sections below cover the app, its screens and the tests.

The installer app now plays `Red Skull Hack Load.mp4` full screen when it starts, then opens
the normal window. Click, press a key, or the end of the clip closes the video.

## Folders

| Path | What it is |
|---|---|
| `source/` | The app source (C#, .NET Framework 4.8, WinForms) |
| `source/Assets/splash.mp4` | The loading video, embedded into the exe |
| `source/Assets/app.ico` | The app, setup and uninstall icon (16 to 256 px) |
| `source/Assets/logo.png` | The mark shown at the top right of the app window |
| `source/Assets/logo-source.webp` | The original logo picture |
| `source/QuestApk/Splash.cs` | The full-screen video window |
| `source/QuestApk/Compat.cs` | The live compatibility list, cache and status rules |
| `source/QuestApk/CompatCard.cs` | The compatibility dashboard card |
| `source/QuestApk/InstallPicker.cs` | The guided headset picker for the Find APKs tab |
| `source/QuestApk/SelfTest.cs` | Simulated tests and the read-only checks |
| `installer/installer.nsi` | The setup script (NSIS) |
| `installer/app/` | The built exe that goes into the setup |
| `dist/Quest APK Installer Setup.exe` | The setup to run |

## How it was made

There was no project folder for the app, only the finished setup, so the app was decompiled
from the original `Quest APK Installer.exe` into `source/`, then the loading video was added.

The video is inside the exe. On the first run the app writes it to
`%TEMP%\quest-apk-installer-splash.mp4` and plays it from there with the Windows media engine
(WPF `MediaElement`). If the video cannot play, the app opens straight away, so the splash can
never block the installer.

## Build

```
cd source
dotnet build -c Release -t:Rebuild
```

Use `-t:Rebuild` after you change `Assets\app.ico`. A normal build can keep the old icon.

The exe lands in `source/bin/Release/net48/`.

## Build the setup

Install NSIS 3.13 (nsis.sourceforge.io), then from this folder:

```
cp "source/bin/Release/net48/Quest APK Installer.exe" installer/app/
makensis installer/installer.nsi
```

The setup installs to `C:\Program Files\Quest APK Installer`, adds a
Start Menu entry and a desktop shortcut, and writes an uninstaller. It needs .NET Framework 4.8,
which Windows 11 has. It closes a running copy, waits for the old file to unlock, and stops with
a message if the installed exe is still not 4.0.26.0 after the copy.

## Find APKs: one guided install (4.0.26)

The **Find APKs** tab searches SideQuest. The flow has three steps:

1. Find the app.
2. Press **INSTALL** on the row. A click anywhere on the row does the same.
3. Pick the headset in the window that opens, then press the big red install button.

The **headset picker** shows one large row for each ready headset. With one headset it is already
picked, so the whole job is two clicks. With several, tap the rows or **SELECT ALL**. The list
stays live while the window is open, so a headset that is plugged in late appears by itself. If
no headset is ready, the window shows the four steps: cable, power, put it on, press Allow for
USB debugging. It also points to the **DIAGNOSE** button at the top of the app.

After the picker, the terminal opens and downloads the app's direct file with `curl`. It shows
the download percent, speed and time left, then the app name and six numbered copy/install steps
for each headset. The copy step uses `adb push -p`, so it shows its own percent. The app screen
shows one status line per headset and ends with **APP INSTALLED**. A download error is shown in
the terminal and on the app screen. Windows 11 includes `curl.exe`; the app checks for it first.

**INSTALL TO** chips and **All** / **None** are still there. They preselect the picker and use the
same set as the checkboxes on the APK Installer tab.

### The SideQuest button

The **INSTALL SIDEQUEST** button under **SIDEQUEST AND MORE PLACES** puts the SideQuest app on a
headset. It has its own guided flow:

1. Press **INSTALL SIDEQUEST**. The app asks: “Install the SideQuest app in your headset?”
2. Press **Yes**. The headset picker opens.
3. Pick the headset, then press the big red install button.
4. The terminal and the panel show the download and the six install steps.
5. The panel ends with **SIDEQUEST INSTALLED** and one line per headset. Press **GO BACK** to
   return to Find APKs. The note says where to find SideQuest in the headset.

The app reads the SideQuest app detail from the SideQuest catalog when the tab opens. It checks
the package (`quest.side.vr`) and needs one `https://` APK file, because the file link changes with
every release. The button says **CHECKING SIDEQUEST** while it reads and **RETRY SIDEQUEST** if the
read fails. The itch.io, GitHub and Meta buttons still open their web page.

**OPEN PAGE** opens the SideQuest page. It is the fallback for a paid app, an OBB companion, a
multi-part download, an external host, a failed check, or an app with no direct file.

Every result is checked in the background against the SideQuest app detail answer. The app
installs only one `https://` file whose path ends in `.apk`, from `provider: "APK"` or a
`Github Release` entry with `extn: "apk"`. It does not install a paid app, an APK with an OBB,
a multi-part entry, a release page, a plain `http://` link, or a page link. A paid app shows
**NO FILE**, because the app has no checkout. A failed detail read shows **CHECK FAILED**; press
it to try the read again. A failed check is not reported as “no file”.

The downloaded file is kept in `%LOCALAPPDATA%\QuestApkInstaller\store\<app id>.apk`. The install
uses the same ADB terminal flow as a manual APK, with a separate status line for each headset.

The install panel's code rain keeps falling on the finish screen. The ring stops spinning when the
run ends, and the rain stops when you press **DONE** or **GO BACK**.

## Stop updates (4.0.26)

Every ready headset's **Tools** screen has a **STOP SYSTEM UPDATES** card at the top. It shows the
real state from the headset: **Updates: on** or **Updates: STOPPED**.

- **Stop updates** asks first. Then it runs `adb shell pm disable-user --user 0 com.oculus.updater`.
  The headset keeps its software, apps, games and saves. It will not take system updates until you
  allow them again. The warning starts on **No**, so Enter does not stop updates.
- **Allow updates** runs `adb shell pm enable --user 0 com.oculus.updater`.
- Both buttons are always on the card. If the state read fails, the card says
  **Updates: unknown** and both buttons still work.
- The card reads the headset's disabled app list (`pm list packages -d --user 0`), so the state
  is the headset's, not the app's last action.

Do not stop updates while an update is downloading or installing. A stopped update service does
not block app installs from this installer.

## Compatibility (4.0.21)

The Root screen starts with a **ROOT COMPATIBILITY DASHBOARD**. It shows the headset model, the
full firmware build, the highest confirmed build, the root method, the status, every source link,
and the last verification date.

The build list is **live**, not a hard-coded number:

- The app reads the official release notes of `Lumince/singularity` and `Lumince/kugel` from the
  GitHub API. It uses only the newest release that has a `Highest supported builds` block.
- The independent **Root Guide by Fwooffy** (`guides.mxr.lol`) is the third source. Its dated
  build table is read from `root_guide_by_fwooffy.md`. It has a different publisher from the
  Lumince projects, so it can confirm a claim independently.
- Each source has a health state: `OK`, `FAILED`, `NO BUILD LIST` or `OUTDATED`.
  - `FAILED`: the page did not answer. Its last saved claims stay in force, the verification
    date does not advance, and no ceiling change is reported. A failed fetch is not a change.
  - `NO BUILD LIST`: the page answered, but its newest release has no build table. Older
    releases are never used as a fallback. A withdrawn list must not stay in force.
  - `OUTDATED`: the newest release or guide snapshot is older than 45 days. It can describe
    an old build, but it cannot confirm a new ceiling.
- Missing data never counts as support. Only `SUPPORTED` opens the root path.
- Each claim keeps its release tag, release page, publish date and source name. The screen shows
  them, so a claim can be checked by hand.
- A release marked as a prerelease is **EXPERIMENTAL**. It never starts the one-click root.
- The list is saved to `%LOCALAPPDATA%\QuestApkInstaller\compat-cache.json` with its verification
  date. The app refreshes it in the background when it is older than 6 hours.
- A list older than 14 days is **VERIFICATION REQUIRED** and blocks root. A network failure keeps
  the last saved list and names the error; it never invents a claim.
- Support uses a full numeric compare against the documented "highest supported build". A short,
  partial or non-numeric build is **UNKNOWN**, not a pass. There is no prefix or fuzzy matching.
- A **new ceiling** (a build above the last hand-checked list) is **VERIFICATION REQUIRED** until
  **two independent, current publishers** list it. Two pages from Lumince count as one publisher.
  An `OUTDATED` guide cannot confirm a new ceiling. The dashboard shows the publisher count and
  names them.
- The app compares the new ceiling with the saved ceiling after every refresh. A raised, lowered,
  new or removed ceiling is named on the dashboard, for example
  `Quest 2: 52371960014100150 -> 52371960023100150 (raised)`. The last change is saved.
- The saved cache is checked on load. Only a full numeric build for a known model, with a source,
  is kept. A verification date from the future is rejected and the list counts as stale.
- The model code and the model name must agree. A mismatch is **VERIFICATION REQUIRED**, and the
  same check runs again right before an install.
- Statuses: `SUPPORTED`, `UNSUPPORTED`, `EXPERIMENTAL`, `UNKNOWN`, `VERIFICATION REQUIRED`.
  Only `SUPPORTED` can enter the one-click flow. `InstallApk` also re-reads the build right
  before the install, so a blocked build cannot slip through.

Build 52371960023100150 is **still UNSUPPORTED**. Release v1.0.12 lists 52371960014100150 as the
highest Quest 2 build (Kugel). The Kugel v1.0 notes agree.

## Recovery Center (4.0.21)

The Root screen has a **Recovery Center** card. The Doctor screen has a **Recovery center**
button. The center is a
read-only page with official Meta links and plain guidance:

- Data loss warning and what a factory reset erases.
- Factory reset steps and the official software update tool.
- Boot screen access: power off, then hold power and volume (-).
- ADB troubleshooting and USB connection troubleshooting.
- The difference between a soft brick and a hardware failure.
- What the app does not do: no root execution, downgrade, flash, bootloader unlock, data erase,
  compatibility bypass, or recovery promise.

Every button opens an official page or copies the text. Nothing on the page resets or changes
the headset.

## Firmware compatibility and rollback (4.0.21)

The Root screen has a **FIRMWARE & RECOVERY** card and the Doctor screen has a
**Firmware & recovery** button. The page is read-only. It shows:

- **Rollback decision:** one of three labels: `PUBLIC RELEASE TOO NEW`,
  `NO OFFICIAL ROLLBACK AVAILABLE` or `VERIFICATION REQUIRED`.
- **PTC status:** confirmed **OFF** for this headset and saved in the app. ADB does not expose
  PTC, so the app never presents it as an automatic reading. The PTC card still lets you correct
  the saved answer. PTC opt-out is not offered as a downgrade route.
- **Current firmware:** model, exact build, display ID, Android, release branch, bootloader,
  verified boot, AVB version, vbmeta state, verity mode, rollback index and the confirmed ceiling.
  A missing rollback index is shown as `not reported`, never as measured.
- **Public release:** the newest official Meta release note (`v2.10`, week of 9 November 2026)
  and the plain statement that Meta does not publish the exact public build.
- **Build evidence:** current `52371960023100150` and target `52371960014100150` are both v2.10.
  Community archive metadata dates the target 2026-11-16 and the current build 2026-12-07, so the
  current build is newer. That metadata is not Meta and is not used for installation.
- **Supported firmware:** every build the live sources list, with release, publisher, date and
  source link. The dated guide is marked `OUTDATED`.
- **Diagnostics:** ADB, USB cable, device state, full build format, bootloader, verified boot,
  AVB, PTC, battery, storage, build-list age and source health. Every line is read-only.
- **Backup verification:** counts the app-file backup under Documents and sizes it. It says
  `[PASS]` only when at least one non-empty `.apk` exists. It is a structural check, not a full
  user-data backup, and the app says so.
- **Official OTA and recovery:** Meta's update behavior, the software update tool, factory reset,
  PTC help and the existing Recovery Center. It states that no documented official route installs
  the older target.
- **Why a downgrade is blocked:** the newer build, no version selector, no official firmware
  archive, PTC OFF, the locked bootloader and Android Verified Boot rollback protection.

### Official findings

- Meta's **software update tool** checks that the headset software is up to date. It installs
  current public software and keeps saved data. Meta does not document a version selector or an
  older-build option.
- **OTA updates** install a new release. Meta does not document an OTA choice for an older
  build.
- A **factory reset** removes account information, downloaded games and content. Meta does not
  document it as a firmware downgrade.
- **PTC opt-out** returns an enrolled headset to the current public release and may factory
  reset it. It is not a build picker. PTC is already OFF, so it is not a route for this headset.
- **Meta support or service** has no documented older-build firmware service.
- The exact target is supported by Kugel/Singularity. Community metadata confirms it is an
  earlier v2.10 build. No official Meta page publishes the incremental build number or a download.

Kugel's README says it is patched as of 2026-11-18, and newer builds above its ceiling should be
treated as patched. Kugel is a command-line exploit project; the one-click app uses Singularity.

The app does not flash firmware, change partitions, unlock the bootloader, reset the headset,
run a root exploit on this page, erase data, force a downgrade or bypass a compatibility check.

### Result for this Quest 2

Build `52371960023100150` is above the highest confirmed build `52371960014100150`.
With PTC `OFF` the decision is **PUBLIC RELEASE TOO NEW**. The headset reports `locked`
bootloader, `green` verified boot, AVB `1.0`, `vbmeta` locked and verity `enforcing`.
The rollback index is `not reported`. No official route installs the target build. The app keeps
root blocked.

## Tests

The app has built-in, read-only checks. They do not change the headset. The suite covers the
three decision labels, PTC simulations, OTA findings, build evidence, every dashboard and
Recovery Center button, source failures, cache corruption, change detection, and card layouts
from 75% to 150% display scale.

```
# 293 simulated checks: release parsing, three decision labels, PTC simulations,
# Meta release and OTA evidence, build metadata, backup pass/fail, AVB parsing, stale data,
# failed network, sources, cache, dashboard text and control layout
"source/bin/Release/net48/Quest APK Installer.exe" --selftest
# result: %TEMP%\qai-selftest.txt, exit code 0 when all pass

# one real read of both GitHub release pages, then the saved cache
"source/bin/Release/net48/Quest APK Installer.exe" --compatcheck
# result: %TEMP%\qai-compat-live.txt

# one live read of the SideQuest app detail, then the button decision
"source/bin/Release/net48/Quest APK Installer.exe" --sidequestcheck
# result: %TEMP%\qai-sidequest-live.txt

# one read-only check of every ready headset with ADB
"source/bin/Release/net48/Quest APK Installer.exe" --check
# result: %TEMP%\qai-device-check.txt
```

`--check` reads the model, firmware, release branch, bootloader, verified boot, AVB, vbmeta,
verity, rollback index, battery, free storage, ADB and PC disk. It writes the safe report and the
full firmware report. It does not download, install or change anything. PTC is your saved answer
(`OFF` on this PC); the app never reads it from ADB.

## Notes

- The exe is about 14 MB because the video is embedded.
- Click a headset card to open its details: model, Android build, firmware properties, battery,
  storage, RAM, display, Wi-Fi, app counts and the sideloaded app list. Copy report saves the whole
  page as text. Click the small square on the card to pick the headset for install instead.
- The title bar has two tabs: APK INSTALLER (the existing screen) and FIND APKS. FIND APKS
  searches the public SideQuest catalog (20 results per search, name, author, downloads and a
  summary), marks paid and free apps, and has a Use newest APK button that loads the newest file
  from Downloads and switches back to the installer tab. INSTALL SIDEQUEST installs the SideQuest
  app in the headset through the same picker and terminal flow. itch.io VR, GitHub's Quest topic
  and Meta's store open their page. It only lists free and open Quest apps with an APK path; paid
  store games are not there and are not downloaded by this app.
- A card that is not ready has a Dev mode button. Its screen says why ADB is blocked, checks
  again every 3 seconds while it is open, and puts the phone steps, the official links and a
  Copy steps button in one place. Meta switches developer mode on only in the Meta Horizon phone
  app, so the PC cannot do that part. When the headset starts answering ADB the screen says so.
  Try force now sends the developer and ADB settings with ADB; it works only when the headset
  already answers ADB.
- Every ready card has a Root button. Its screen checks the headset before anything: model,
  build, bootloader lock and whether a root shell answers. It compares the build with the live
  release list and shows the source and the date. If the build is newer, it says so and does not
  offer the root app.
- The Root screen has a ONE CLICK ROOT card. It only starts when the headset is plugged into the
  PC with a USB cable. The Wi-Fi entry and the manual root app install are refused without the
  cable, and the run stops if the cable comes out. On a supported build one press does all the
  PC steps:
  check the build, check Wi-Fi, download the root app from the project releases if it is missing,
  install it with `adb install -g`, open it with `am start`, then run `su -c id` every 8 seconds for
  up to 5 minutes and report when root is on. The card lists the exact headset taps and where to
  find them (Home > Library > Unknown Sources > Singularity), and the line at the top of the screen
  names the current step, so no guide must be looked up. The headset taps stay with the user,
  because the exploit needs taps the PC cannot make. Back stops the wait. Root is temporary and
  goes away when the headset restarts. When root is on, an AFTER ROOT card shows the notes for
  using it: open Sing Magisk and grant, open the root app after each restart, and the PC tools
  (root shell, app backup, wireless ADB). The same screen backs up app files to Documents, turns
  wireless ADB on or off, opens a root shell or an ADB window on the PC, and restarts the headset.
- On a build that is not SUPPORTED, the Root screen shows the SAFE ROOT CHECK card and the full
  SAFE ROOT REPORT. It lists the headset and build, the compatibility result and its sources, a
  preparation check (ADB, USB, model and build, headset storage, PC disk, root app file, battery),
  the official recovery limits and the next step. Copy report saves the same text. The cards are
  read-only: they do not download, install or change anything.
- Every ready card has a Tools button. Its screen holds four tools, and each one has a short
  description of what it does to the headset:
  - **Stop system updates**: turns off the headset's own updater. The headset keeps its software,
    apps and saves. The card shows Updates: on, Updates: STOPPED or Updates: unknown, and has both
    **Stop updates** and **Allow updates**. It asks before it stops updates, with **No** as the
    first choice. See the section above for the exact commands.
  - **Keep screen on**: "Until restart" runs a wake loop on the headset and stops when the
    headset restarts. "Forever" changes the headset's own sleep settings, so it survives a
    restart until you press Turn off. Both use more battery and make the headset warmer.
  - **FPS and stats overlay**: uses Meta's OVR Metrics service that is already in the headset
    to draw an FPS graph over games. Nothing is installed. The setting clears when the headset
    restarts. The first graph may need a headset restart.
  - **Screen and performance**: a left-eye picture that refreshes every few seconds. It does
    not ask for a picture while the headset screen is off, so it fills in as soon as the screen
    wakes. Press Wake screen if it stays black. It also shows ping, display refresh, battery,
    temperature, free RAM and the foreground app.
- The headset list looks after itself. It scans every 1.5 s while no headset is ready and every
  3 s after one is ready. It also scans when Windows reports a USB device change, so a headset
  shows up faster than the next tick. The Refresh button is only there for a forced look.
- The splash plays for the length of the clip (6 seconds). To change the clip, replace
  `source/Assets/splash.mp4`, re-encode it with `-map_metadata -1`, and rebuild.
