# Root, recovery and firmware

Root is optional. It can remove the headset's safety limits. A mistake can stop the headset from starting. Read this page before you start.

The app does not flash firmware, change partitions, unlock the bootloader, factory reset the headset, erase data, force a downgrade or bypass a compatibility check.

The pages below are mostly read-only. They explain what the app checks and why it blocks some builds.

## Root compatibility dashboard

The **Root** screen starts with the **ROOT COMPATIBILITY DASHBOARD**. It shows the headset model, the full firmware build, the highest confirmed build, the root method, the status, every source link and the last verification date.

The build list is live, not a hard-coded number:

- The app reads the official release notes of `Lumince/singularity` and `Lumince/kugel` from the GitHub API. It uses only the newest release that has a `Highest supported builds` block.
- The independent **Root Guide by Fwooffy** (`guides.mxr.lol`) is the third source. Its dated build table is read from `root_guide_by_fwooffy.md`. It has a different publisher from the Lumince projects, so it can confirm a claim independently.
- Each source has a health state: `OK`, `FAILED`, `NO BUILD LIST` or `OUTDATED`.
  - `FAILED`: the page did not answer. Its last saved claims stay in force, the verification date does not advance, and no ceiling change is reported. A failed fetch is not a change.
  - `NO BUILD LIST`: the page answered, but its newest release has no build table. Older releases are never used as a fallback. A withdrawn list must not stay in force.
  - `OUTDATED`: the newest release or guide snapshot is older than 45 days. It can describe an old build, but it cannot confirm a new ceiling.
- Missing data never counts as support. Only `SUPPORTED` opens the root path.
- Each claim keeps its release tag, release page, publish date and source name. The screen shows them, so you can check a claim by hand.
- A release marked as a prerelease is **EXPERIMENTAL**. It never starts the one-click root.
- The list is saved to `%LOCALAPPDATA%\QuestApkInstaller\compat-cache.json` with its verification date. The app refreshes it in the background when it is older than 6 hours.
- A list older than 14 days is **VERIFICATION REQUIRED** and blocks root. A network failure keeps the last saved list and names the error. It never invents a claim.
- Support uses a full numeric compare against the documented highest supported build. A short, partial or non-numeric build is **UNKNOWN**, not a pass. There is no prefix or fuzzy matching.
- A **new ceiling** (a build above the last hand-checked list) is **VERIFICATION REQUIRED** until two independent, current publishers list it. Two pages from Lumince count as one publisher. An `OUTDATED` guide cannot confirm a new ceiling. The dashboard shows the publisher count and names them.
- The app compares the new ceiling with the saved ceiling after every refresh. A raised, lowered, new or removed ceiling is named on the dashboard, for example `Quest 2: 52371960014100150 -> 52371960023100150 (raised)`. The last change is saved.
- The saved cache is checked on load. Only a full numeric build for a known model, with a source, is kept. A verification date from the future is rejected and the list counts as stale.
- The model code and the model name must agree. A mismatch is **VERIFICATION REQUIRED**, and the same check runs again right before an install.
- Statuses: `SUPPORTED`, `UNSUPPORTED`, `EXPERIMENTAL`, `UNKNOWN`, `VERIFICATION REQUIRED`. Only `SUPPORTED` can enter the one-click flow. The install also re-reads the build right before it starts, so a blocked build cannot slip through.

At the time of writing, build `52371960023100150` is **UNSUPPORTED**. Release v1.0.12 lists `52371960014100150` as the highest Quest 2 build (Kugel). The Kugel v1.0 notes agree.

## One-click root

The **ONE CLICK ROOT** card only starts when the headset is plugged into the PC with a USB cable. The Wi-Fi entry and the manual root app install are refused without the cable, and the run stops if the cable comes out.

On a supported build, one press does the PC steps:

1. Check the build.
2. Check Wi-Fi.
3. Download the root app from the project releases if it is missing.
4. Install it with `adb install -g`.
5. Open it with `am start`.
6. Run `su -c id` every 8 seconds for up to 5 minutes and report when root is on.

The card lists the exact headset taps and where to find them (**Home > Library > Unknown Sources > Singularity**). The line at the top of the screen names the current step.

The headset taps stay with you, because the exploit needs taps the PC cannot make. **Back** stops the wait.

Root is temporary and goes away when the headset restarts. When root is on, the **AFTER ROOT** card shows the notes:

- Open Sing Magisk and grant root.
- Open the root app after each restart.
- Use the PC tools: root shell, app backup and wireless ADB.

The same screen backs up app files to Documents, turns wireless ADB on or off, opens a root shell or an ADB window on the PC, and restarts the headset.

## Safe root check

On a build that is not `SUPPORTED`, the Root screen shows the **SAFE ROOT CHECK** card and the full **SAFE ROOT REPORT**. It shows:

- The headset and build.
- The compatibility result and its sources.
- A preparation check: ADB, USB, model and build, headset storage, PC disk, root app file and battery.
- The official recovery limits.
- The next step.

**Copy report** saves the same text. The cards are read-only. They do not download, install or change anything.

## Recovery Center

The Root screen has a **Recovery Center** card. The Doctor screen has a **Recovery center** button.

The center is a read-only page with official Meta links and plain guidance:

- Data loss warning and what a factory reset erases.
- Factory reset steps and the official software update tool.
- Boot screen access: power off, then hold power and volume down.
- ADB troubleshooting and USB connection troubleshooting.
- The difference between a soft brick and a hardware failure.
- What the app does not do: no root execution, downgrade, flash, bootloader unlock, data erase, compatibility bypass or recovery promise.

Every button opens an official page or copies the text. Nothing on the page resets or changes the headset.

## Firmware and rollback

The Root screen has a **FIRMWARE & RECOVERY** card. The Doctor screen has a **Firmware & recovery** button. The page is read-only. It shows:

- **Rollback decision:** one of three labels: `PUBLIC RELEASE TOO NEW`, `NO OFFICIAL ROLLBACK AVAILABLE` or `VERIFICATION REQUIRED`.
- **PTC status:** confirmed **OFF** for this headset and saved in the app. ADB does not expose PTC, so the app never presents it as an automatic reading. The PTC card still lets you correct the saved answer. PTC opt-out is not offered as a downgrade route.
- **Current firmware:** model, exact build, display ID, Android, release branch, bootloader, verified boot, AVB version, vbmeta state, verity mode, rollback index and the confirmed ceiling. A missing rollback index is shown as `not reported`, never as measured.
- **Public release:** the newest official Meta release note (`v2.10`, week of 9 November 2026) and the plain statement that Meta does not publish the exact public build.
- **Build evidence:** current `52371960023100150` and target `52371960014100150` are both v2.10. Community archive metadata dates the target 2026-11-16 and the current build 2026-12-07, so the current build is newer. That metadata is not Meta and is not used for installation.
- **Supported firmware:** every build the live sources list, with release, publisher, date and source link. The dated guide is marked `OUTDATED`.
- **Diagnostics:** ADB, USB cable, device state, full build format, bootloader, verified boot, AVB, PTC, battery, storage, build-list age and source health. Every line is read-only.
- **Backup verification:** counts the app-file backup under Documents and sizes it. It says `[PASS]` only when at least one non-empty `.apk` exists. It is a structural check, not a full user-data backup, and the app says so.
- **Official OTA and recovery:** Meta's update behavior, the software update tool, factory reset, PTC help and the existing Recovery Center. It states that no documented official route installs the older target.
- **Why a downgrade is blocked:** the newer build, no version selector, no official firmware archive, PTC OFF, the locked bootloader and Android Verified Boot rollback protection.

The terms:

- **PTC** is Meta's Public Test Channel. It gives beta software. It is not a build picker.
- **AVB** is Android Verified Boot. **vbmeta** is the verified boot metadata. **Verity** checks the system files.
- The **rollback index** is the number that stops an older build from starting.

### Official findings

- Meta's **software update tool** checks that the headset software is up to date. It installs current public software and keeps saved data. Meta does not document a version selector or an older-build option.
- **OTA updates** install a new release. Meta does not document an OTA choice for an older build.
- A **factory reset** removes account information, downloaded games and content. Meta does not document it as a firmware downgrade.
- **PTC opt-out** returns an enrolled headset to the current public release and may factory reset it. It is not a build picker. PTC is already OFF, so it is not a route for this headset.
- **Meta support or service** has no documented older-build firmware service.
- The exact target is supported by Kugel/Singularity. Community metadata confirms it is an earlier v2.10 build. No official Meta page publishes the incremental build number or a download.

Kugel's README says it is patched as of 2026-11-18, and newer builds above its ceiling should be treated as patched. Kugel is a command-line exploit project. The one-click app uses Singularity.

### Result for this Quest 2

Build `52371960023100150` is above the highest confirmed build `52371960014100150`.

With PTC `OFF` the decision is **PUBLIC RELEASE TOO NEW**. The headset reports `locked` bootloader, `green` verified boot, AVB `1.0`, `vbmeta` locked and verity `enforcing`. The rollback index is `not reported`.

No official route installs the target build. The app keeps root blocked.
