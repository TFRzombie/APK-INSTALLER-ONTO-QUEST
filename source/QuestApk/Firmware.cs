using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace QuestApk;

	// The three decision labels used in 4.0.21. Keep these exact strings:
// they are shown in the app, the report and the tests.
internal sealed class FirmwareDecision
{
	public const string StatusPublicTooNew = "PUBLIC RELEASE TOO NEW";
	public const string StatusNoOfficial = "NO OFFICIAL ROLLBACK AVAILABLE";
	public const string StatusVerify = "VERIFICATION REQUIRED";

	public string Status = StatusVerify;

	public string Headline = string.Empty;

	public string Detail = string.Empty;

	public string Action = string.Empty;

	public string Target = "unknown";

	public string Ptc = "unknown";

	// No Meta-documented action selects an older build. PTC opt-out is not
	// treated as a downgrade route in 4.0.21.
	public bool CanDowngrade => false;

	public string Short => Status switch
	{
		StatusPublicTooNew => "The public release is newer; no downgrade",
		StatusNoOfficial => "No official rollback available",
		_ => "Check PTC status first"
	};
}

internal sealed class BackupCheck
{
	public bool Verified;

	public int Apps;

	public int Files;

	public long Bytes;

	public string Path = string.Empty;

	public string Error = string.Empty;

	public string Text => Verified
		? $"[PASS] App-file backup (structure only): {Apps} app folder(s), {Files} file(s), {Firmware.SizeText(Bytes)} at {Path}. This is not a full user-data backup."
		: "[WARN] No verified app-file backup. " + (Error.Length > 0 ? Error : "This is not a full user-data backup.");
}

internal static class Firmware
{
	public const string PtcOn = "on";

	public const string PtcOff = "off";

	public const string PtcUnknown = "unknown";

	public const string Policy = "This app reads firmware information only. It does not reset, flash, unlock, encrypt, repartition, gain root or install firmware. PTC opt-out is not a build picker and is not a route to the target. Meta's software update tool checks that the headset is up to date. OTA updates install a new release. No Meta page documents a version selector, a firmware archive, or a chosen older build. The app cannot install firmware for you.";

	public static string PtcPath => Path.Combine(Adb.DataDir, "ptc-status.txt");

	public static string Url(string key)
	{
		return (key ?? string.Empty).Trim().ToLowerInvariant() switch
		{
			"ptc" => "https://www.meta.com/help/quest/articles/headsets-and-accessories/using-your-headset/quest-ptc",
			"ptc-official" => "https://www.meta.com/help/quest/articles/headsets-and-accessories/using-your-headset/quest-ptc",
			"update-tool" => "https://www.meta.com/help/quest/software_update/",
			"update-help" => "https://www.meta.com/help/quest/540602136930952",
			"update-tool-about" => "https://www.meta.com/help/quest/articles/fix-a-problem/troubleshoot-headsets-and-accessories/quest-software-update-tool",
			"support" => "https://support.oculus.com/",
			"factory-reset" => "https://www.meta.com/help/quest/149134797159340/",
			"recovery" => "https://www.meta.com/help/quest/software_update/",
			"release-notes" => MetaRelease.Url,
			"avb" => "https://source.android.com/docs/security/features/verifiedboot/verified-boot#rollback-protection",
			"guide" => "https://guides.mxr.lol/guides/root-guide/",
			_ => "https://support.oculus.com/"
		};
	}

	public static string NormalizePtc(string value)
	{
		return (value ?? string.Empty).Trim().ToLowerInvariant() switch
		{
			"on" => PtcOn,
			"off" => PtcOff,
			_ => PtcUnknown
		};
	}

	public static string PtcSource(string value)
	{
		return NormalizePtc(value) == PtcOff ? "user-confirmed" : "user-reported";
	}

	public static string PtcLabel(string value)
	{
		return NormalizePtc(value) switch
		{
			PtcOn => "ON",
			PtcOff => "OFF",
			_ => "UNKNOWN"
		};
	}

	public static string LoadPtc()
	{
		try
		{
			if (!File.Exists(PtcPath))
			{
				return PtcUnknown;
			}
			return NormalizePtc(File.ReadAllText(PtcPath));
		}
		catch (Exception)
		{
			return PtcUnknown;
		}
	}

	public static bool SavePtc(string value)
	{
		try
		{
			Directory.CreateDirectory(Adb.DataDir);
			File.WriteAllText(PtcPath, NormalizePtc(value));
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	public static string PtcNote => "PTC is a user setting. ADB does not expose it on this headset. You can check it in the Meta Horizon app. Your confirmed answer is saved in this app. PTC opt-out is not a downgrade route: Meta says it returns an enrolled headset to the current public release, not a chosen older build, and it may factory reset. The app saves only your answer; it does not change PTC.";

	public static string TargetText(RootInfo info)
	{
		if (info?.Compat == null || info.Build.Length == 0)
		{
			return "unknown";
		}
		return info.Compat.Ceiling;
	}

	public static FirmwareDecision Decide(RootInfo info, string ptc)
{
	string text = NormalizePtc(ptc);
	FirmwareDecision firmwareDecision = new FirmwareDecision
	{
		Ptc = text,
		Target = TargetText(info)
	};
	if (info == null || info.Build.Length == 0)
	{
		firmwareDecision.Headline = "No firmware build was read";
		firmwareDecision.Detail = "Connect the headset and run the read-only check. The app will not guess a build.";
		firmwareDecision.Action = "Run the device check, then confirm PTC status in this page.";
		return firmwareDecision;
	}
	if (info.Compat == null || info.Compat.Status == "VERIFICATION REQUIRED" || info.Compat.Status == "UNKNOWN" || info.Compat.Stale)
	{
		firmwareDecision.Headline = "Compatibility is not confirmed";
		firmwareDecision.Detail = "The supported-firmware check is missing, stale, or did not answer. The app cannot confirm the target build.";
		firmwareDecision.Action = "Refresh supported firmware before any decision.";
		return firmwareDecision;
	}
	if (!IsFullBuild(info.Build) || (IsFullBuild(firmwareDecision.Target) && info.Build.Length != firmwareDecision.Target.Length))
	{
		firmwareDecision.Headline = "The firmware build format is not recognized";
		firmwareDecision.Detail = "The app did not get a full 16 or 17 digit incremental build number. It will not compare a partial reading.";
		firmwareDecision.Action = "Refresh diagnostics; check the ADB connection.";
		return firmwareDecision;
	}
	firmwareDecision.Target = info.Compat.Ceiling;
	if (info.Supported)
	{
		firmwareDecision.Status = FirmwareDecision.StatusNoOfficial;
		firmwareDecision.Headline = "No rollback is needed";
		firmwareDecision.Detail = "This build is within the confirmed support ceiling for Quest 2. No Meta tool can choose an older build, and you do not need one.";
		firmwareDecision.Action = "Stay on this build; do not update to restore root support.";
		return firmwareDecision;
	}
	if (text == PtcUnknown)
	{
		firmwareDecision.Headline = "PTC status is not known";
		firmwareDecision.Detail = "ADB does not expose PTC status. The app cannot confirm the PTC answer.";
		firmwareDecision.Action = "Check Public Test Channel in the Meta Horizon app, then record OFF or ON here.";
		return firmwareDecision;
	}
	if (text == PtcOn)
	{
		firmwareDecision.Status = FirmwareDecision.StatusNoOfficial;
		firmwareDecision.Headline = "PTC is ON; opt-out is not a downgrade route";
		firmwareDecision.Detail = "Meta documents leaving PTC only as a return to the current public release for an enrolled headset. It is not a build picker. It cannot install the older target, and Meta says it may factory reset. This app does not offer that action.";
		firmwareDecision.Action = "Do not use PTC to try to reach the target. Keep the headset as it is.";
		return firmwareDecision;
	}
	if (CompareBuilds(info.Build, firmwareDecision.Target) > 0)
	{
		firmwareDecision.Status = FirmwareDecision.StatusPublicTooNew;
		firmwareDecision.Headline = "The current public build is newer than the target";
		firmwareDecision.Detail = "PTC is OFF. The headset is on the public release line. The current build is newer than the confirmed target build. OTA and Meta's update tool move to the newest public software; neither offers an older build.";
		firmwareDecision.Action = "No official downgrade is available. Do not update or factory reset to try to reach the target.";
		return firmwareDecision;
	}
	firmwareDecision.Status = FirmwareDecision.StatusNoOfficial;
	firmwareDecision.Headline = "No official route to the target";
	firmwareDecision.Detail = "Meta documents OTA updates, the software update tool and factory reset only. None lets you select an older build or bypass verified boot. The current build is " + info.Build + ".";
	firmwareDecision.Action = "Keep the headset as it is; do not flash an unofficial image.";
	return firmwareDecision;
}

public static string Dashboard(RootInfo info)
	{
		FirmwareDecision firmwareDecision = Decide(info, info?.Ptc ?? PtcUnknown);
		return firmwareDecision.Status + " - " + firmwareDecision.Short;
	}

	public static string CurrentText(RootInfo info)
	{
		if (info == null || info.Build.Length == 0)
		{
			return "No headset firmware reading yet. Connect the headset and use Read-only check.";
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("Current firmware: " + info.Build);
		stringBuilder.AppendLine("Target firmware: " + (info.Compat?.Ceiling ?? "unknown"));
		stringBuilder.AppendLine("Device: " + (info.ModelName.Length > 0 ? info.ModelName : (info.Model.Length > 0 ? info.Model : "Quest")));
		stringBuilder.AppendLine("Bootloader: " + info.Boot + " / verified boot: " + info.Verified);
		stringBuilder.AppendLine("Android: " + info.Android + " / branch: " + (info.Branch.Length > 0 ? info.Branch : "not reported"));
		stringBuilder.AppendLine("AVB: " + info.Avb + " / vbmeta: " + info.Vbmeta + " / verity: " + info.Verity);
		stringBuilder.AppendLine("Rollback index: " + RollbackLine(info));
		stringBuilder.AppendLine("PTC: " + PtcLabel(info.Ptc) + " (" + PtcSource(info.Ptc) + "; ADB cannot read it)");
		stringBuilder.AppendLine("Free space: " + info.Storage + " / battery: " + info.Battery);
		stringBuilder.AppendLine("");
		stringBuilder.AppendLine("Supported ceiling: " + (info.Compat?.Ceiling ?? "unknown"));
		stringBuilder.AppendLine("Compatibility: " + (info.Compat?.Status ?? "not checked"));
		if (info.Compat != null && info.Compat.Detail.Length > 0)
		{
			stringBuilder.AppendLine(info.Compat.Detail);
		}
		return stringBuilder.ToString();
	}

	public static string RollbackLine(RootInfo info)
	{
		string text = RollbackText(info);
		return (text == "not reported") ? "not reported - not measured; the property is empty" : (text + " (reported property; not a full rollback analysis)");
	}

	public static string RollbackText(RootInfo info)
	{
		if (info == null || info.RollbackIndex.Length == 0 || info.RollbackIndex == "not reported")
		{
			return "not reported";
		}
		return info.RollbackIndex;
	}

	public static string BackupText(Headset h)
	{
		if (h == null || h.Serial.Length == 0)
		{
			return "[WARN] Backup: cannot verify without a headset serial.";
		}
		BackupCheck backupCheck = CheckBackup(Root.BackupDir(h.Serial));
		return backupCheck.Text;
	}

	// Verifies only the app-file backup that Root > Back up apps creates. It does
	// not verify saves, photos or other user data, and never calls it a full backup.
	public static BackupCheck CheckBackup(string path)
	{
		BackupCheck backupCheck = new BackupCheck
		{
			Path = path ?? string.Empty
		};
		if (string.IsNullOrEmpty(path) || !Directory.Exists(path))
		{
			backupCheck.Error = "The app-file backup folder is missing.";
			return backupCheck;
		}
		try
		{
			int apkFiles = 0;
			foreach (string directory in Directory.GetDirectories(path))
			{
				string[] files = Directory.GetFiles(directory, "*", SearchOption.AllDirectories);
				if (files.Length == 0)
				{
					continue;
				}
				int appApks = 0;
				foreach (string path2 in files)
				{
					long length = new FileInfo(path2).Length;
					backupCheck.Bytes += length;
					if (length > 0 && path2.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
					{
						apkFiles++;
						appApks++;
					}
				}
				if (appApks > 0)
				{
					backupCheck.Apps++;
					backupCheck.Files += files.Length;
				}
			}
			backupCheck.Verified = apkFiles > 0;
			if (!backupCheck.Verified)
			{
				backupCheck.Error = "No non-empty .apk file was found. This is not a full user-data backup.";
			}
		}
		catch (Exception ex)
		{
			backupCheck.Verified = false;
			backupCheck.Error = "Could not verify the backup: " + ex.Message;
		}
		return backupCheck;
	}

	public static string MetaText(RootInfo info)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine(MetaRelease.Text());
		stringBuilder.AppendLine(BuildEvidenceText(info));
		stringBuilder.AppendLine("Headset release branch: " + (info?.Branch.Length > 0 ? info.Branch : "not reported") + ".");
		stringBuilder.AppendLine("This branch is informational only. It does not prove PTC or public status.");
		return stringBuilder.ToString();
	}

	public static string BuildEvidenceText(RootInfo info)
	{
		string current = (info == null || info.Build.Length == 0) ? "not read" : info.Build;
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("BUILD EVIDENCE (read-only)");
		stringBuilder.AppendLine("Current build from this headset: " + current + ".");
		stringBuilder.AppendLine("Target build from the supported-firmware sources: 52371960014100150.");
		stringBuilder.AppendLine("Meta release note: v2.10, week of November 9, 2026. Meta does not publish incremental build numbers there.");
		stringBuilder.AppendLine("Community firmware archive metadata, not Meta and not used for installation: both builds are v2.10.0. The target is dated 2026-11-16; the current build is dated 2026-12-07.");
		stringBuilder.AppendLine("That makes the current build the newer v2.10 build. The target is an earlier v2.10 build.");
		stringBuilder.AppendLine("Exact official public build list: not published.");
		return stringBuilder.ToString();
	}

	public static string OtaText(string ptc)
	{
		string text = NormalizePtc(ptc);
		string ptcLine = text switch
		{
			PtcOff => "PTC (Public Test Channel) is OFF. Meta documents opt-out only for an enrolled headset. It returns to the current public release, not a chosen older build, and may factory reset. It cannot choose 52371960014100150. It is not a build picker and not a route for this headset.",
			PtcOn => "PTC (Public Test Channel) is ON. Meta documents opt-out as a return to the current public release, not a chosen older build, and it may factory reset. It cannot choose 52371960014100150. It is not a build picker.",
			_ => "PTC (Public Test Channel) is UNKNOWN. Confirm it in the Meta Horizon app. Opt-out is not a build picker."
		};
		return string.Join(Environment.NewLine, new string[]
		{
			"OFFICIAL OTA AND RESTORATION",
			"1. Headset OTA: Meta says a new software release updates automatically when the headset is on Wi-Fi. Meta does not document an OTA choice for an older build.",
			"2. Software update tool: Meta says it checks that the software is up to date. It installs current public software and keeps saved data. Meta does not document a version selector or a chosen older build.",
			"3. Factory reset: Meta says it removes account information, downloaded games and content. Meta does not document it as a firmware downgrade.",
			"4. " + ptcLine,
			"5. Meta support or service: no Meta page documents an older-build firmware service.",
			"ANSWER: no documented official route can install 52371960014100150 on this headset."
		});
	}

public static string Diagnostics(RootInfo info, Headset h)
	{
		if (info == null)
		{
			return "No headset reading yet. Connect the headset with ADB and run the read-only check.";
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("FIRMWARE DIAGNOSTICS (READ-ONLY)");
		stringBuilder.AppendLine("Build: " + info.Build);
		stringBuilder.AppendLine("Target: " + (info.Compat?.Ceiling ?? "unknown"));
		stringBuilder.AppendLine("Branch: " + (info.Branch.Length > 0 ? info.Branch : "not reported"));
		stringBuilder.AppendLine("Bootloader: " + info.Boot + " / Verified boot: " + info.Verified);
		stringBuilder.AppendLine("AVB version: " + info.Avb);
		stringBuilder.AppendLine("vbmeta device state: " + info.Vbmeta);
		stringBuilder.AppendLine("verity mode: " + info.Verity);
		stringBuilder.AppendLine("Rollback index: " + RollbackLine(info));
		stringBuilder.AppendLine("PTC: " + PtcLabel(info.Ptc) + (info.Ptc == PtcOff ? " (user-confirmed; ADB does not expose it)." : " (manual; ADB does not expose it)."));
		stringBuilder.AppendLine("Compatibility: " + (info.Compat?.Status ?? "not checked"));
		stringBuilder.AppendLine("Android: " + info.Android);
		string ceiling = info.Compat?.Ceiling ?? string.Empty;
		if (!IsFullBuild(info.Build) || (IsFullBuild(ceiling) && info.Build.Length != ceiling.Length))
		{
			stringBuilder.AppendLine("WARNING: the build does not have the same 16 or 17 digit length as the target. It will not be compared.");
		}
		stringBuilder.AppendLine("USB: " + (h == null ? "not selected" : h.State.ToString()));
		stringBuilder.AppendLine("Battery: " + info.Battery + " / free space: " + info.Storage);
		stringBuilder.AppendLine("ADB: " + (info.Pc.Contains("ADB:") && !info.Pc.Contains("not found") ? "connected" : "not connected"));
		stringBuilder.AppendLine("PC tools: " + (info.Pc.Length > 0 ? info.Pc.Replace("\r", string.Empty).Split('\n')[0] : "not read"));
		stringBuilder.AppendLine("Backup: " + BackupText(h));
		stringBuilder.AppendLine("");
		stringBuilder.AppendLine("A locked bootloader and green verified boot mean the device is verifying its boot chain. They do not measure the rollback index, prove which firmware should run, or make a downgrade possible.");
		stringBuilder.AppendLine("");
		if (PtcNote.Length > 0)
		{
			stringBuilder.AppendLine(PtcNote);
		}
		return stringBuilder.ToString();
	}

	public static string SupportedText()
	{
		string text = "unknown";
		CompatData list = CompatDb.Get();
		if (list?.Ceilings != null && list.Ceilings.TryGetValue("hollywood", out string value) && value.Length > 0)
		{
			text = value;
		}
		return "Confirmed Quest 2 ceiling: " + text + "\nA build at or below this ceiling is in the confirmed supported range.\nThe exact target is 52371960014100150.\nCompatibility is read from the same sources as the main page.\nNo supported-firmware data means no rollback decision.";
	}

	public static string BlockedText(RootInfo info, string ptc)
{
	StringBuilder stringBuilder = new StringBuilder();
	stringBuilder.AppendLine("WHY A DOWNGRADE IS BLOCKED");
	stringBuilder.AppendLine("");
	stringBuilder.AppendLine("1. Meta publishes a v2.10 release note, not an incremental public build. The exact public build list is not published.");
	stringBuilder.AppendLine("");
	stringBuilder.AppendLine("2. Both builds are v2.10. Community archive metadata puts the target at 2026-11-16 and the current build at 2026-12-07. The current build is newer. That metadata is not an official install source.");
	stringBuilder.AppendLine("");
	stringBuilder.AppendLine("3. OTA updates and Meta's software update tool move to the newest public software. Meta does not document a version selector or an older-build option.");
	stringBuilder.AppendLine("");
	stringBuilder.AppendLine("4. PTC is " + PtcLabel(ptc) + ". PTC opt-out only returns an enrolled headset to the current public release. It is not a build picker and cannot select 52371960014100150.");
	stringBuilder.AppendLine("");
	stringBuilder.AppendLine("5. The bootloader is " + (info?.Boot ?? "unknown") + " with verified boot " + (info?.Verified ?? "unknown") + ". AVB " + (info?.Avb ?? "unknown") + " enforces verified boot; there is no flashing or fastboot step in the app.");
	stringBuilder.AppendLine("");
	stringBuilder.AppendLine("6. The rollback index is " + RollbackLine(info) + ". A green verified-boot state does not prove an older image is accepted.");
	return stringBuilder.ToString();
}

public static string Report(RootInfo info, Headset h)
	{
		string text = NormalizePtc(info?.Ptc ?? PtcUnknown);
		FirmwareDecision firmwareDecision = Decide(info, text);
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("QUEST 2 FIRMWARE & ROLLBACK REPORT");
		stringBuilder.AppendLine("Generated: " + DateTime.Now.ToString("u"));
		stringBuilder.AppendLine("App: Quest APK Installer " + typeof(Firmware).Assembly.GetName().Version.ToString(3));
		stringBuilder.AppendLine("Device: " + (h == null ? "not connected" : h.Serial + " / " + h.Name + " / USB " + h.State));
		stringBuilder.AppendLine("Build: " + (info?.Build ?? "not read"));
		stringBuilder.AppendLine("Target: " + firmwareDecision.Target);
		stringBuilder.AppendLine("Branch: " + (info?.Branch ?? "not reported"));
		stringBuilder.AppendLine("PTC status (" + PtcSource(text) + "): " + PtcLabel(text));
		stringBuilder.AppendLine("Compatibility: " + (info?.Compat?.Status ?? "not checked"));
		stringBuilder.AppendLine("Bootloader: " + (info?.Boot ?? "unknown") + " / verified boot: " + (info?.Verified ?? "unknown"));
		stringBuilder.AppendLine("AVB: " + (info?.Avb ?? "unknown") + " / vbmeta: " + (info?.Vbmeta ?? "unknown") + " / verity: " + (info?.Verity ?? "unknown"));
		stringBuilder.AppendLine("Rollback index: " + RollbackLine(info));
		stringBuilder.AppendLine("");
		stringBuilder.AppendLine("DECISION: " + firmwareDecision.Status);
		stringBuilder.AppendLine(firmwareDecision.Headline);
		stringBuilder.AppendLine(firmwareDecision.Detail);
		stringBuilder.AppendLine("Action: " + firmwareDecision.Action);
		stringBuilder.AppendLine("Can select an older build: NO");
		stringBuilder.AppendLine("Data loss: no reset or firmware change is proposed.");
		stringBuilder.AppendLine("");
		stringBuilder.AppendLine(MetaRelease.Text());
		stringBuilder.AppendLine(BuildEvidenceText(info));
		stringBuilder.AppendLine(OtaText(text));
		stringBuilder.AppendLine(BackupText(h));
		stringBuilder.AppendLine("");
		stringBuilder.AppendLine("Supported firmware: " + SupportedText());
		stringBuilder.AppendLine("");
		stringBuilder.AppendLine("Official links:");
		stringBuilder.AppendLine("Meta PTC help: " + Url("ptc-official"));
		stringBuilder.AppendLine("Meta software update tool: " + Url("update-tool"));
		stringBuilder.AppendLine("Meta update behavior: " + Url("update-help"));
		stringBuilder.AppendLine("Meta update tool details: " + Url("update-tool-about"));
		stringBuilder.AppendLine("Meta release notes: " + Url("release-notes"));
		stringBuilder.AppendLine("Meta support: " + Url("support"));
		stringBuilder.AppendLine("Factory reset (only with approval): " + Url("factory-reset"));
		stringBuilder.AppendLine("AVB and rollback protection: " + Url("avb"));
		stringBuilder.AppendLine("");
		stringBuilder.AppendLine("This report is read-only. No factory reset, flash, partition change, bootloader unlock, exploit, root or firmware change was performed.");
		return stringBuilder.ToString();
	}

	public static List<ToolCard> Cards(RootInfo info, Headset h, string ptc, int width, Action<string> act)
	{
		string text = NormalizePtc(ptc);
		FirmwareDecision firmwareDecision = Decide(info, text);
		List<ToolCard> list = new List<ToolCard>();
		list.Add(new ToolCard("ROLLBACK DECISION", "STATUS: " + firmwareDecision.Status + "\nTARGET: " + firmwareDecision.Target + "\nYOUR BUILD: " + (info?.Build ?? "not read") + "\nPTC: " + PtcLabel(text) + "\n\n" + firmwareDecision.Headline + "\n\n" + firmwareDecision.Detail + "\n\n" + firmwareDecision.Action, "READ-ONLY: no firmware change proposed", Actions(
			("How to check PTC", "ptc"),
			("Official update tool", "update-tool"),
			("Release notes", "release-notes")
		), act, width));
		List<(string, string)> ptcActions = new List<(string, string)>();
		if (text == PtcOff)
		{
			ptcActions.Add(("PTC IS OFF (set)", "ptc-off"));
			ptcActions.Add(("PTC IS ON", "ptc-on"));
			ptcActions.Add(("NOT SURE", "ptc-unknown"));
		}
		else if (text == PtcOn)
		{
			ptcActions.Add(("PTC IS ON (set)", "ptc-on"));
			ptcActions.Add(("PTC IS OFF", "ptc-off"));
			ptcActions.Add(("NOT SURE", "ptc-unknown"));
		}
		else
		{
			ptcActions.Add(("NOT SURE (set)", "ptc-unknown"));
			ptcActions.Add(("PTC IS OFF", "ptc-off"));
			ptcActions.Add(("PTC IS ON", "ptc-on"));
		}
		ptcActions.Add(("How to check", "ptc"));
		list.Add(new ToolCard("PTC STATUS", "PTC setting: " + PtcLabel(text) + "\n\n" + PtcNote + "\n\nRecord your answer below. This does not change the headset.", text == PtcUnknown ? "NOT VERIFIED: ADB cannot read PTC." : (text == PtcOff ? "CONFIRMED BY YOU: OFF. NOT A DOWNGRADE ROUTE." : "ON: NOT A DOWNGRADE ROUTE."), Actions(ptcActions.ToArray()), act, width));
		list.Add(new ToolCard("YOUR FIRMWARE", CurrentText(info), info?.Supported == true ? "COMPATIBILITY: CONFIRMED" : "COMPATIBILITY: " + (info?.Compat?.Status ?? "NOT CHECKED"), Actions(
			("Read again", "firmware-refresh"),
			("Copy diagnostics", "copy-diag")
		), act, width));
		MetaReleaseInfo metaReleaseInfo = MetaRelease.Get();
		list.Add(new ToolCard("PUBLIC RELEASE", MetaText(info), metaReleaseInfo.Ok ? "VERSION RELEASE NOTE: " + metaReleaseInfo.Version + " - EXACT BUILD NOT PUBLISHED" : "NOT READ - EXACT BUILD NOT PUBLISHED", Actions(
			("Refresh release note", "meta-refresh"),
			("Open release notes", "release-notes")
		), act, width));
		list.Add(new ToolCard("SUPPORTED FIRMWARE", SupportedText(), "TARGET: 52371960014100150", Actions(
			("Refresh sources", "compat-refresh"),
			("Copy sources", "copy-compat"),
			("Open guide", "guide")
		), act, width));
		list.Add(new ToolCard("FIRMWARE DIAGNOSTICS", Diagnostics(info, h), "NO FLASH OR RESET TOOLS", Actions(
			("Copy report", "copy-firmware"),
			("Verify backup", "backup-check"),
			("Doctor", "doctor")
		), act, width));
		list.Add(new ToolCard("OFFICIAL OTA AND RECOVERY", OtaText(text), "FORWARD-ONLY; NO OLDER BUILD", Actions(
			("Update tool", "update-tool"),
			("Factory reset info", "factory-reset"),
			("PTC help", "ptc-official"),
			("Recovery Center", "recovery")
		), act, width));
		list.Add(new ToolCard("WHY A DOWNGRADE IS BLOCKED", BlockedText(info, text), "NO BYPASS ATTEMPTED", Actions(
			("Rollback protection", "avb"),
			("Meta support", "support"),
			("Copy report", "copy-firmware")
		), act, width));
		list.Add(new ToolCard("WHAT THIS APP WILL NOT DO", Policy + "\n\nNo factory reset, firmware change, flash, partition change, bootloader unlock, exploit or unofficial image is performed by this app.", "YOUR APPROVAL IS REQUIRED FOR ANY RESET", Actions(), act, width));
		return list;
	}

	private static string[][] Actions(params (string, string)[] actions)
	{
		return actions.Select(a => new string[2] { a.Item1, a.Item2 }).ToArray();
	}

	private static bool IsFullBuild(string value)
	{
		return Regex.IsMatch((value ?? string.Empty).Trim(), "^[0-9]{16,17}$");
	}

	private static int CompareBuilds(string a, string b)
	{
		if (!IsFullBuild(a) || !IsFullBuild(b))
		{
			return 0;
		}
		return ulong.Parse(a, CultureInfo.InvariantCulture).CompareTo(ulong.Parse(b, CultureInfo.InvariantCulture));
	}

	public static string SizeText(long bytes)
	{
		if (bytes >= 1073741824L)
		{
			return (bytes / 1073741824.0).ToString("0.0", CultureInfo.InvariantCulture) + " GB";
		}
		if (bytes >= 1048576)
		{
			return (bytes / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
		}
		if (bytes >= 1024)
		{
			return (bytes / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " KB";
		}
		return bytes.ToString(CultureInfo.InvariantCulture) + " B";
	}
}
