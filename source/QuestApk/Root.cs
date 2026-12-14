using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace QuestApk;

internal sealed class RootInfo
{
	public string Model = string.Empty;

	public string ModelName = string.Empty;

	public string Android = string.Empty;

	public string Build = string.Empty;

	public string Firmware = string.Empty;

	public string Boot = string.Empty;

	public string Verified = "unknown";

	public string Vbmeta = "unknown";

	public string Verity = "unknown";

	public string Avb = "unknown";

	public string RollbackIndex = "not reported";

	public string Branch = string.Empty;

	// PTC is a user setting. ADB does not expose it on Quest 2, so this value is
	// loaded from the saved answer in the app, never from the headset.
	public string Ptc = "unknown";

	public string Root = string.Empty;

	public string Support = string.Empty;

	// True only when the fresh, confirmed list covers this exact build.
	public bool Supported;

	public string Status = "UNKNOWN";

	public string Method = "none";

	public string Newest = "unknown";

	public string DataOrigin = string.Empty;

	public string CheckedOn = string.Empty;

	public string Storage = "unknown";

	public string Battery = "unknown";

	// Free space on /data in MB. -1 means it was not read.
	public long FreeMb = -1L;

	public List<string> Prep = new List<string>();

	public bool PrepOk;

	public bool Rooted;

	public bool Cable;

	public string Pc = string.Empty;

	public CompatData Data;

	public CompatResult Compat;
}

internal static class Root
{
	public const string GuideUrl = "https://guides.mxr.lol/guides/root-guide/";

	public const string ProjectUrl = "https://github.com/Lumince/singularity/releases";

	private const string ApkUrl = "https://github.com/Lumince/singularity/releases/latest/download/Singularity.apk";

	// From the project README and the APK manifest. The app can be opened by ADB even
	// when Unknown Sources does not list it.
	public const string Package = "com.lumi.singularity";

	public const string MainActivity = "com.lumi.singularity/com.lumi.singularity.ui.activities.MainActivity";

	public const string MagiskActivity = "com.singularity.magisk/com.topjohnwu.magisk.ui.MainActivity";

	private static readonly Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		{ "hollywood", "Quest 2" },
		{ "seacliff", "Quest Pro" },
		{ "eureka", "Quest 3" },
		{ "panther", "Quest 3S" }
	};

	public static string ApkPath => Path.Combine(Adb.DataDir, "root", "Singularity.apk");

	public static bool HasApk => File.Exists(ApkPath);

	// Set from the UI when the user leaves the screen; the one-click wait stops at the next check.
	public static volatile bool RunCancel;

	public static bool Installed(string serial)
	{
		return Tools.Sh(serial, "pm list packages " + Package, 8000).Contains("package:" + Package);
	}

	public static bool WifiUp(string serial)
	{
		// Wireless ADB needs a Wi-Fi address; the USB link alone is not enough.
		return Regex.IsMatch(Tools.Sh(serial, "ip route", 8000), "wlan0");
	}

	// Root only starts on a USB connection. A Wi-Fi serial has a colon. The Windows
	// USB list is the main check because ADB can drop while the root app restarts it.
	public static bool OnCable(string serial)
	{
		if (serial.Contains(":"))
		{
			return false;
		}
		try
		{
			if (Adb.UsbQuests().ContainsKey(serial))
			{
				return true;
			}
		}
		catch (Exception)
		{
		}
		// Some Windows setups do not list the USB device by its ADB serial.
		return Regex.IsMatch(Adb.Run("devices", 8000).Out, "^" + Regex.Escape(serial) + "\\s+device", RegexOptions.Multiline);
	}

	public static string CableNeeded(string serial, string action = "Do everything")
	{
		if (serial.Contains(":"))
		{
			return "This entry is the Wi-Fi connection. Plug the USB cable into the PC, go Back, and pick the entry that does not show an IP address. Root only starts on the cable.";
		}
		return "Plug the headset into the PC with the USB cable. Root only starts on the cable. Then press " + action + " again.";
	}

	private static string PcTools(out bool adbOk)
	{
		string text = "App: " + typeof(Root).Assembly.GetName().Version.ToString(3);
		adbOk = false;
		if (Adb.Path == null)
		{
			return "ADB: not found\n" + text + "\nOpen Doctor on the main screen and press Download ADB for Google's official Platform Tools.";
		}
		Result result = Adb.Run("version", 8000);
		string[] array = result.Out.Split('\n');
		string text2 = ((array.Length > 0) ? array[0].Trim() : string.Empty);
		adbOk = result.Code == 0 && text2.Length > 0;
		string text3 = (adbOk ? text2 : "not answering");
		return "ADB: " + text3 + "\nADB path: " + Adb.Path + "\n" + text;
	}

	public static string OpenActivity(string serial, string activity, string name)
	{
		Result result = Adb.Run("-s \"" + serial + "\" shell am start -n " + activity, 20000);
		if (result.Code != 0 || (result.Out.Contains("Error") && result.Out.Contains("does not exist")))
		{
			// A fresh install can be missing from the package list for a moment.
			System.Threading.Thread.Sleep(1500);
			result = Adb.Run("-s \"" + serial + "\" shell am start -n " + activity, 20000);
		}
		if (result.Code == 0 && !result.Out.Contains("Error"))
		{
			return "Opened " + name + " in the headset.";
		}
		return "Could not open " + name + ". In the headset open Library > Unknown Sources.";
	}

	public static string Name(string model)
	{
		return Names.TryGetValue(model, out string value) ? value : (model.Length == 0 ? "Quest" : model);
	}

	public static RootInfo Check(string serial)
	{
		RootInfo info = new RootInfo();
		info.Cable = OnCable(serial);
		// One shell call reads the full identity. The firmware build is the complete
		// incremental number, not a short version.
		string text = Tools.Sh(serial, "echo @M; getprop ro.product.device; echo @N; getprop ro.product.model; echo @A; getprop ro.build.version.release; echo @B; getprop ro.build.version.incremental; echo @D; getprop ro.build.display.id; echo @V; getprop ro.boot.verifiedbootstate; echo @L; getprop ro.boot.flash.locked; echo @T; getprop ro.boot.vbmeta.device_state; echo @Y; getprop ro.boot.veritymode; echo @Z; getprop ro.boot.vbmeta.avb_version; echo @C; getprop ro.build.branch; echo @R; getprop ro.boot.rollback_index; getprop ro.boot.vbmeta.rollback_index; echo @S; which su; echo @F; df -k /data; echo @P; dumpsys battery; echo @E; getprop ro.build.version.sdk", 25000);
		ParseIdentity(text, info);
		info.Ptc = Firmware.LoadPtc();
		string text4 = Section(text, "@S", "@F").Trim();
		info.Rooted = Tools.Sh(serial, "su -c id", 4000).Contains("uid=0(");
		info.Root = info.Rooted ? "yes, root shell works" : ((text4.Length > 0) ? "su is there, but it did not grant root (approve the prompt in the headset)" : "no");
		info.Storage = FreeStorage(Section(text, "@F", "@P"), out info.FreeMb);
		info.Battery = BatteryLevel(Section(text, "@P", "@E"));
		info.Data = CompatDb.Get();
		info.Compat = CompatDb.Assess(info.Data, info.Model, info.Build, DateTime.UtcNow);
		info.Status = info.Compat.Status;
		info.Supported = info.Compat.Supported;
		info.Method = info.Compat.Method;
		info.Newest = info.Compat.Ceiling;
		info.DataOrigin = info.Data.Origin;
		info.CheckedOn = info.Data.Verified.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
		info.Support = info.Compat.Summary + " " + info.Compat.Detail;
		// A name and a device code that do not agree means the report is not whole.
		// The app does not pick one and trust it.
		if (NameMismatch(info.Model, info.ModelName))
		{
			info.Status = "VERIFICATION REQUIRED";
			info.Supported = false;
			info.Support = "The model name (" + info.ModelName + ") and the device code (" + info.Model + ") do not match. The app cannot confirm which headset this is.";
			info.Compat.Status = info.Status;
			info.Compat.Supported = false;
			info.Compat.Summary = info.Support;
			info.Compat.NextStep = "Reconnect the USB cable and press Check again. If it stays, do not start root.";
		}
		info.Pc = PcTools(out bool adbOk);
		info.Prep = PrepChecks(info, adbOk);
		info.PrepOk = !info.Prep.Exists(delegate(string line)
		{
			return line.StartsWith("[FAIL]", StringComparison.Ordinal);
		});
		return info;
	}

	// A short build check for the last moment before install. It uses the same
	// confirmed list as Check, so a build that lost support cannot be installed.
	public static string QuickBlock(string serial, out string status)
	{
		string text = Tools.Sh(serial, "getprop ro.product.device; getprop ro.product.model; getprop ro.build.version.incremental", 8000);
		string[] array = text.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
		string model = ((array.Length > 0) ? array[0].Trim() : string.Empty);
		string modelName = ((array.Length > 1) ? array[1].Trim() : string.Empty);
		string build = ((array.Length > 2) ? array[2].Trim() : string.Empty);
		if (NameMismatch(model, modelName))
		{
			status = "VERIFICATION REQUIRED";
			return "Blocked: VERIFICATION REQUIRED. The model name (" + modelName + ") and the device code (" + model + ") do not match. Nothing was installed.";
		}
		CompatResult compatResult = CompatDb.Assess(CompatDb.Get(), model, build, DateTime.UtcNow);
		status = compatResult.Status;
		if (compatResult.Supported)
		{
			return string.Empty;
		}
		return "Blocked: " + compatResult.Status + ". " + compatResult.Summary + " Nothing was installed. " + compatResult.NextStep;
	}

	public static string Report(RootInfo info, Headset h)
	{
		return "QUEST ROOT REPORT\nModel: " + h.Name + " (" + info.Model + ")\nSerial: " + h.Serial + "\nUSB cable: " + CableText(info, h) + "\nAndroid: " + info.Android + "\nBuild: " + info.Build + "\nFirmware: " + info.Firmware + "\nBootloader: " + info.Boot + "\nVerified boot: " + info.Verified + "\nAVB: " + info.Avb + " / vbmeta: " + info.Vbmeta + " / verity: " + info.Verity + "\nRelease branch: " + ((info.Branch.Length > 0) ? info.Branch : "not reported") + "\nRollback index: " + Firmware.RollbackText(info) + " (not measured)\nPTC: " + Firmware.PtcLabel(info.Ptc) + " (" + Firmware.PtcSource(info.Ptc) + ")\nRoot now: " + info.Root + "\n\n" + DashboardText(info) + "\nProject: " + ProjectUrl + "\nGuide: " + GuideUrl + "\n";
	}

	public static string SafeReport(RootInfo info, Headset h)
	{
		string text = ((info.Cable) ? "in" : (h.Serial.Contains(":") ? "this is the Wi-Fi entry" : "NOT IN - plug it in"));
		string text2 = ((info.Compat == null) ? "Press Check again." : info.Compat.NextStep);
		return "QUEST SAFE ROOT REPORT\n" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\nRead-only. This check changed nothing on the headset.\n\n" + DashboardText(info) + "\nHEADSET\nModel: " + Name(info.Model) + " (" + info.Model + ")\nSerial: " + h.Serial + "\nBuild: " + info.Build + "\nAndroid: " + info.Android + "\nBootloader: " + info.Boot + "\nVerified boot: " + info.Verified + "\nAVB: " + info.Avb + " / vbmeta: " + info.Vbmeta + " / verity: " + info.Verity + "\nRollback index: " + Firmware.RollbackText(info) + " (not measured)\nPTC: " + Firmware.PtcLabel(info.Ptc) + " (" + Firmware.PtcSource(info.Ptc) + "; ADB cannot read it)\nRoot now: " + info.Root + "\nUSB cable: " + text + "\n\nFIRMWARE ROLLBACK\n" + Firmware.Dashboard(info) + "\nNo firmware is downloaded, flashed, downgraded or erased by this app.\n\nPREPARATION CHECK\n" + string.Join("\n", info.Prep.ToArray()) + "\n\nRECOVERY\nOfficial Meta support can help with a headset that will not start. The official update keeps the headset current.\nNo downgrade, no firmware flash, no bootloader unlock.\nA factory reset erases all data and is not done here.\nhttps://www.meta.com/help/quest/\n\nPLAN\n" + text2 + "\n\nPC TOOLS\n" + info.Pc + "\nFull PC check: open Doctor on the main screen.\nIf ADB is missing: Doctor > Download ADB (Google's official Platform Tools).";
	}

	// The rows on the dashboard card. Each row has a label and a value.
	public static List<string[]> DashboardRows(RootInfo info)
	{
		List<string[]> list = new List<string[]>();
		string text = ((info.Compat == null) ? "no result" : info.Compat.Summary);
		string text2 = ((info.Compat == null) ? "Press Check again." : info.Compat.NextStep);
		string text3 = Name(info.Model) + " (" + ((info.Model.Length == 0) ? "not read" : info.Model) + ")";
		if (info.ModelName.Length > 0 && !info.ModelName.Equals(Name(info.Model), StringComparison.OrdinalIgnoreCase))
		{
			text3 = text3 + " / " + info.ModelName;
		}
		list.Add(new string[2] { "HEADSET", text3 });
		list.Add(new string[2] { "FIRMWARE", ((info.Build.Length == 0) ? "not read" : info.Build) + " / Android " + ((info.Android.Length == 0) ? "unknown" : info.Android) });
		list.Add(new string[2] { "HIGHEST CONFIRMED", ((info.Newest.Length == 0 || info.Newest == "unknown") ? "none listed" : info.Newest + " (" + MethodName(info.Method) + ")") });
		list.Add(new string[2] { "ROOT METHOD", info.Method });
		list.Add(new string[2] { "COMPATIBILITY", info.Status + " - " + text });
		list.Add(new string[2] { "PTC", Firmware.PtcLabel(info.Ptc) + " (" + Firmware.PtcSource(info.Ptc) + "; ADB cannot read it)" });
		list.Add(new string[2] { "ROLLBACK", Firmware.Dashboard(info) });
		list.Add(new string[2] { "SOURCE", ClaimText(info) });
		list.Add(new string[2] { "LAST VERIFIED", info.CheckedOn + " - " + info.DataOrigin + ((info.Data != null && info.Data.Error.Length > 0) ? " - last refresh problem: " + info.Data.Error : "") });
		list.Add(new string[2] { "ALL SOURCES", SourcesText(info.Data) });
		list.Add(new string[2] { "CHANGE", ChangeText(info) });
		list.Add(new string[2] { "CONFIRMATION", ((info.Compat == null || info.Compat.ConfirmNote.Length == 0) ? "not checked" : info.Compat.ConfirmNote) });
		list.Add(new string[2] { "NEXT STEP", text2 });
		return list;
	}

	public static string DashboardText(RootInfo info)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("ROOT COMPATIBILITY DASHBOARD");
		foreach (string[] item in DashboardRows(info))
		{
			stringBuilder.AppendLine(item[0] + ": " + item[1]);
		}
		return stringBuilder.ToString();
	}

	private static string CableText(RootInfo info, Headset h)
	{
		if (info.Cable)
		{
			return "in";
		}
		return h.Serial.Contains(":") ? "this is the Wi-Fi entry" : "out";
	}

	private static string MethodName(string method)
	{
		int num = method.IndexOf(" / ", StringComparison.Ordinal);
		return (num > 0) ? method.Substring(0, num) : method;
	}

	private static string ClaimText(RootInfo info)
	{
		if (info.Compat == null || info.Compat.ClaimRelease.Length == 0)
		{
			return "no release claim for this build";
		}
		return info.Compat.ClaimPublisher + " / " + info.Compat.ClaimSource + " " + info.Compat.ClaimRelease + " - " + info.Compat.ClaimUrl + " (published " + info.Compat.ClaimDate + ")";
	}

	private static string SourcesText(CompatData list)
	{
		if (list == null || list.SourceList.Count == 0)
		{
			return "none";
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (CompatSource source in list.SourceList)
		{
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append("\n");
			}
			string health = (!source.Ok) ? "FAILED" : ((source.Claims == 0) ? "NO BUILD LIST" : (source.Outdated ? "OUTDATED" : "OK"));
			if (source.Cached)
			{
				health += " (saved claims kept)";
			}
			stringBuilder.Append(source.Name + " (" + source.Publisher + "): " + health);
			if (source.Release.Length > 0)
			{
				stringBuilder.Append(", " + source.Release);
			}
			if (source.Published != DateTime.MinValue)
			{
				stringBuilder.Append(" (published " + source.Published.ToString("yyyy-MM-dd") + ")");
			}
			if (source.Checked != DateTime.MinValue)
			{
				stringBuilder.Append(", checked " + source.Checked.ToLocalTime().ToString("yyyy-MM-dd"));
			}
			stringBuilder.Append(" - " + source.Url);
			if (!source.Ok && source.Error.Length > 0)
			{
				stringBuilder.Append(" - " + source.Error);
			}
		}
		return stringBuilder.ToString();
	}

	private static string ChangeText(RootInfo info)
	{
		if (info.Data == null)
		{
			return "not checked";
		}
		if (info.Data.Changes != null && info.Data.Changes.Count > 0)
		{
			return string.Join("\n", info.Data.Changes.ToArray());
		}
		if (info.Data.LastChange.Length > 0)
		{
			return "last: " + info.Data.LastChange;
		}
		return "no supported build change since the saved list";
	}

	private static List<string> PrepChecks(RootInfo info, bool adbOk)
	{
		List<string> list = new List<string>();
		string text = info.Pc.Replace("\r", string.Empty).Split('\n')[0];
		list.Add((adbOk ? "[PASS] " : "[FAIL] ") + text + (adbOk ? " (" + Adb.Path + ")" : ". Open Doctor > Download ADB."));
		list.Add((info.Cable ? "[PASS] " : "[FAIL] ") + "USB cable: " + (info.Cable ? "in." : "out. Root needs the cable."));
		bool flag = info.Model.Length > 0 && info.Build.Length > 0;
		list.Add((flag ? "[PASS] " : "[FAIL] ") + "Model and build: " + (flag ? (Name(info.Model) + " " + info.Build) : "not read. Reconnect the cable and press Check again."));
		if (info.FreeMb < 0)
		{
			list.Add("[WARN] Headset storage: not read.");
		}
		else
		{
			list.Add(((info.FreeMb >= 500) ? "[PASS] " : "[FAIL] ") + "Headset storage: " + info.Storage + ".");
		}
		long num = 0L;
		try
		{
			num = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)).AvailableFreeSpace / 1048576;
		}
		catch (Exception)
		{
		}
		list.Add(((num >= 300) ? "[PASS] " : "[WARN] ") + "PC disk space: " + ((num > 0) ? (num + " MB free.") : "not read."));
		list.Add((HasApk ? "[PASS] " : "[INFO] ") + (HasApk ? "Root app file: downloaded." : "Root app file: not downloaded yet (about 20 MB on the first run)."));
		Match match = Regex.Match(info.Battery, "(\\d+)%");
		if (match.Success && int.TryParse(match.Groups[1].Value, out int result) && result < 20)
		{
			list.Add("[WARN] Battery: " + info.Battery + ". Charge the headset before root.");
		}
		else
		{
			list.Add("[PASS] Battery: " + info.Battery + ".");
		}
		return list;
	}

	public static void OpenUrl(string url)
	{
		try
		{
			Process.Start(new ProcessStartInfo(url)
			{
				UseShellExecute = true
			});
		}
		catch (Exception)
		{
		}
	}

	public static string DownloadApk(Action<int> progress)
	{
		string directoryName = Path.GetDirectoryName(ApkPath);
		Directory.CreateDirectory(directoryName);
		string text = ApkPath + ".part";
		try
		{
			// A fixed timeout means a stalled link cannot leave the screen on
			// "Downloading..." forever.
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(ApkUrl);
			httpWebRequest.UserAgent = AppInfo.UserAgent;
			httpWebRequest.Timeout = 20000;
			httpWebRequest.ReadWriteTimeout = 20000;
			httpWebRequest.AllowAutoRedirect = true;
			long num = 0L;
			long num2 = 0L;
			int num3 = -1;
			using (HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse())
			{
				num2 = httpWebResponse.ContentLength;
				using Stream stream = httpWebResponse.GetResponseStream();
				using FileStream fileStream = new FileStream(text, FileMode.Create, FileAccess.Write);
				byte[] array = new byte[81920];
				int num4;
				while ((num4 = stream.Read(array, 0, array.Length)) > 0)
				{
					fileStream.Write(array, 0, num4);
					num += num4;
					if (num2 > 0)
					{
						int num5 = (int)(num * 100 / num2);
						if (num5 != num3)
						{
							num3 = num5;
							progress?.Invoke(num5);
						}
					}
				}
			}
			if (File.Exists(ApkPath))
			{
				File.Delete(ApkPath);
			}
			File.Move(text, ApkPath);
			return "Root app downloaded (" + (new FileInfo(ApkPath).Length / 1048576) + " MB). Press Install root app.";
		}
		catch (Exception ex)
		{
			try
			{
				File.Delete(text);
			}
			catch (Exception)
			{
			}
			return "Download failed: " + ex.Message;
		}
	}

	public static string InstallApk(string serial)
	{
		if (!OnCable(serial))
		{
			return CableNeeded(serial, "Install root app");
		}
		if (!HasApk)
		{
			return "Download the root app first.";
		}
		// Last gate before a file is pushed to the headset. The confirmed list is
		// read again, so a build that lost support cannot be installed.
		string text2 = QuickBlock(serial, out string _);
		if (text2.Length > 0)
		{
			return text2;
		}
		Result result = Adb.Run("-s \"" + serial + "\" install -g \"" + ApkPath + "\"", 180000);
		if (!OnCable(serial))
		{
			return "The USB cable came out during the install. Plug it back in and press Do everything again.";
		}
		return (result.Code == 0 && result.Out.Contains("Success")) ? "Root app installed. In the headset open Library > Unknown Sources > Singularity. Run its Wireless ADB setup, press Root Now, then press Check again." : ("Install failed: " + result.Out.Trim());
	}

	private static volatile bool OneClickBusy;

	// One press does every PC step. The taps inside the headset (Wireless ADB setup and
	// Root Now) are the user's, because ADB cannot press them safely.
	public static string OneClick(string serial, int waitSeconds, Action<string> progress)
	{
		// Leaving the screen cancels the wait but the old thread can take a few seconds to stop.
		if (OneClickBusy)
		{
			return "The last one-click run is still stopping. Press Do everything again in a few seconds.";
		}
		OneClickBusy = true;
		try
		{
			return OneClickCore(serial, waitSeconds, progress);
		}
		finally
		{
			OneClickBusy = false;
		}
	}

	private static string OneClickCore(string serial, int waitSeconds, Action<string> progress)
	{
		if (!OnCable(serial))
		{
			return CableNeeded(serial);
		}
		RunCancel = false;
		progress?.Invoke("Checking the build...");
		// A saved list older than the refresh window gets one network look before
		// the gate. If it fails, the saved date still decides; an old list blocks.
		CompatDb.RefreshIfOld(CompatDb.RefreshAfterHours);
		RootInfo info = Check(serial);
		if (!info.Supported)
		{
			return info.Support + " Nothing was downloaded or installed.";
		}
		if (info.Rooted)
		{
			return "Root is already on. Nothing to do.";
		}
		if (!WifiUp(serial))
		{
			return "The headset is not on Wi-Fi. In the headset go Settings (the gear) > Wi-Fi and join a network. Then press Do everything again.";
		}
		Tools.Wake(serial);
		if (!Installed(serial))
		{
			if (!HasApk)
			{
				progress?.Invoke("Downloading the root app...");
				string text = DownloadApk(delegate(int p)
				{
					progress?.Invoke("Downloading the root app... " + p + "%");
				});
				if (!HasApk)
				{
					return text;
				}
			}
			progress?.Invoke("Installing the root app...");
			string text2 = InstallApk(serial);
			if (!text2.StartsWith("Root app installed"))
			{
				return text2;
			}
			System.Threading.Thread.Sleep(1500);
		}
		if (RunCancel)
		{
			return "Stopped on the PC. The root app is installed but not open. Press Do everything again to open it and wait for root.";
		}
		progress?.Invoke("Opening the root app in the headset...");
		Tools.Wake(serial);
		string text3 = OpenActivity(serial, MainActivity, "the root app");
		progress?.Invoke(text3.StartsWith("Opened") ? "PUT ON THE HEADSET: tap SETUP WIRELESS ADB, then ROOT NOW." : "Singularity did not open. In the headset: Home > Library > Unknown Sources > Singularity.");
		Stopwatch watch = Stopwatch.StartNew();
		int gone = 0;
		while (watch.Elapsed.TotalSeconds < waitSeconds)
		{
			System.Threading.Thread.Sleep(8000);
			if (RunCancel)
			{
				return "Stopped on the PC. In the headset finish SETUP WIRELESS ADB and ROOT NOW, then press Check again.";
			}
			if (!OnCable(serial))
			{
				gone++;
				if (gone <= 6)
				{
					// A normal restart removes the USB device for a while. Wait through it
					// before calling the cable lost. No root step runs in this window.
					progress?.Invoke("The USB cable is not seen. If the headset is restarting, wait. Root needs the cable.");
					continue;
				}
				return "The USB cable stayed out for about a minute. Root stopped for safety. Plug it in, wait for the Home screen, and press Check again.";
			}
			gone = 0;
			if (Tools.Sh(serial, "su -c id", 8000).Contains("uid=0("))
			{
				return "Root is on. The headset may restart by itself. Then open Sing Magisk: Home > Library > Unknown Sources > Sing Magisk. Tap Grant for Singularity, and Grant again if the headset asks to let ADB use root. Root is temporary: after a restart, open Singularity and tap Root Now again. The AFTER ROOT card has the notes.";
			}
			progress?.Invoke("Waiting for root... " + (int)watch.Elapsed.TotalSeconds + " s of " + waitSeconds + " s. Tap ROOT NOW in the headset.");
		}
		return "No root after " + waitSeconds / 60 + " minutes. In the headset: Home > Library > Unknown Sources > Singularity. Tap SETUP WIRELESS ADB, tap Allow on the prompts, then tap ROOT NOW. Press Do everything again when you are ready.";
	}

	// Set from the UI when the user leaves the screen; the backup loop stops at the next app.
	public static volatile bool BackupCancel;

	public static string BackupDir(string serial)
	{
		return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Quest APK Installer", "app-backups", serial);
	}

	public static string BackupApps(string serial, int limit, Action<int, int> progress)
	{
		string text = BackupDir(serial);
		Directory.CreateDirectory(text);
		string text2 = Tools.Sh(serial, "pm list packages -3", 20000);
		List<string> list = new List<string>();
		foreach (Match item in Regex.Matches(text2, "package:(\\S+)"))
		{
			list.Add(item.Groups[1].Value);
		}
		list.Sort(StringComparer.OrdinalIgnoreCase);
		int num = Math.Min(list.Count, limit);
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		BackupCancel = false;
		for (int i = 0; i < num && !BackupCancel; i++)
		{
			string text3 = list[i];
			string text4 = Tools.Sh(serial, "pm path " + text3, 8000);
			List<string> list2 = new List<string>();
			foreach (Match item2 in Regex.Matches(text4, "package:(\\S+\\.apk)"))
			{
				list2.Add(item2.Groups[1].Value);
			}
			if (list2.Count == 0)
			{
				num3++;
				progress?.Invoke(num3, num);
				continue;
			}
			string text5 = Path.Combine(text, text3);
			Directory.CreateDirectory(text5);
			bool flag = true;
			foreach (string item3 in list2)
			{
				string text6 = Path.Combine(text5, Path.GetFileName(item3));
				Result result = Adb.Run("-s \"" + serial + "\" pull \"" + item3 + "\" \"" + text6 + "\"", 120000);
				if (result.Code != 0 || !File.Exists(text6))
				{
					flag = false;
				}
				else
				{
					num4++;
				}
			}
			if (flag)
			{
				num2++;
			}
			num3++;
			progress?.Invoke(num3, num);
		}
		return "Backed up " + num2 + " of " + num3 + " apps (" + num4 + " files) to " + text + (BackupCancel ? ". Stopped early; the files copied so far are in that folder." : ".");
	}

	public static string WifiOn(string serial)
	{
		string text = Tools.Sh(serial, "ip route | grep -m1 wlan0", 8000);
		Match match = Regex.Match(text, "src (\\d+\\.\\d+\\.\\d+\\.\\d+)");
		if (!match.Success)
		{
			return "The headset is not on Wi-Fi.";
		}
		string value = match.Groups[1].Value;
		Adb.Run("-s \"" + serial + "\" tcpip 5555", 15000);
		System.Threading.Thread.Sleep(2000);
		// The USB serial can disappear while adbd restarts, so connect without -s.
		Adb.Run("connect " + value + ":5555", 12000);
		System.Threading.Thread.Sleep(800);
		Result result = Adb.Run("devices", 8000);
		if (!Regex.IsMatch(result.Out, Regex.Escape(value + ":5555") + "\\s+device"))
		{
			return "Wireless ADB did not connect. Keep the cable in and try again.";
		}
		return "Wireless ADB on: " + value + ":5555. The cable can come out.";
	}

	public static string WifiOff(string serial)
	{
		// Find the TCP serials first: after tcpip the USB serial is often gone, so a
		// command aimed at it would do nothing.
		Result result = Adb.Run("devices", 8000);
		List<string> list = new List<string>();
		foreach (Match item in Regex.Matches(result.Out, "(?m)^(\\S+:\\d+)\\s+device"))
		{
			list.Add(item.Groups[1].Value);
		}
		foreach (string item2 in list)
		{
			Adb.Run("-s \"" + item2 + "\" usb", 10000);
		}
		// adbd restarts and the USB serial can take several seconds to return.
		bool flag = false;
		for (int i = 0; i < 15; i++)
		{
			System.Threading.Thread.Sleep(1000);
			if (Regex.IsMatch(Adb.Run("devices", 8000).Out, Regex.Escape(serial) + "\\s+device"))
			{
				flag = true;
				break;
			}
		}
		foreach (string item3 in list)
		{
			Adb.Run("disconnect " + item3, 8000);
		}
		ClearOffline();
		if (!flag && !Regex.IsMatch(Adb.Run("devices", 8000).Out, Regex.Escape(serial) + "\\s+device"))
		{
			return "Wireless ADB off. ADB has not seen the cable yet; unplug and plug the cable if it stays missing.";
		}
		return "Wireless ADB off. ADB is back on the cable.";
	}

	// A TCP entry can stay in the list as "offline" after the USB link comes back.
	// Left alone it shows up as a phantom headset, so clear it.
	private static void ClearOffline()
	{
		Result result = Adb.Run("devices", 8000);
		if (!Regex.IsMatch(result.Out, "(?m)^\\S+:\\d+\\s+offline"))
		{
			return;
		}
		foreach (Match item in Regex.Matches(result.Out, "(?m)^(\\S+:\\d+)\\s+offline"))
		{
			Adb.Run("disconnect " + item.Groups[1].Value, 6000);
		}
		System.Threading.Thread.Sleep(600);
		if (Regex.IsMatch(Adb.Run("devices", 8000).Out, "(?m)^\\S+:\\d+\\s+offline"))
		{
			Adb.Run("kill-server", 8000);
			Adb.Run("start-server", 15000);
		}
	}

	public static void RootShell(string serial)
	{
		string directoryName = Path.GetDirectoryName(Adb.Path);
		Process.Start(new ProcessStartInfo("cmd.exe", "/k title Quest root shell & set \"PATH=" + directoryName + ";%PATH%\" & adb -s " + serial + " shell su")
		{
			UseShellExecute = true
		});
	}

	public static void AdbWindow(string serial)
	{
		string directoryName = Path.GetDirectoryName(Adb.Path);
		string text = BackupDir(serial);
		Directory.CreateDirectory(text);
		Process.Start(new ProcessStartInfo("cmd.exe", "/k title Quest ADB & cd /d \"" + text + "\" & set \"PATH=" + directoryName + ";%PATH%\" & adb devices")
		{
			UseShellExecute = true
		});
	}

	public static string Reboot(string serial)
	{
		Adb.Run("-s \"" + serial + "\" reboot", 8000);
		return "Headset restarting. Temporary root is gone until you run the root app again.";
	}

	internal static void ParseIdentity(string text, RootInfo info)
	{
		info.Model = Section(text, "@M", "@N").Trim();
		info.ModelName = Section(text, "@N", "@A").Trim();
		info.Android = Section(text, "@A", "@B").Trim();
		info.Build = Section(text, "@B", "@D").Trim();
		info.Firmware = Section(text, "@D", "@V").Trim();
		string text2 = Section(text, "@V", "@L").Trim();
		string text3 = Section(text, "@L", "@T").Trim();
		info.Verified = (text2.Length > 0) ? text2 : "unknown";
		info.Boot = (text3 == "1") ? "locked" : ("unlocked" + ((text2.Length > 0) ? (" (" + text2 + ")") : string.Empty));
		info.Vbmeta = Value(Section(text, "@T", "@Y"));
		info.Verity = Value(Section(text, "@Y", "@Z"));
		info.Avb = Value(Section(text, "@Z", "@C"));
		info.Branch = Value(Section(text, "@C", "@R"));
		info.RollbackIndex = Value(Section(text, "@R", "@S"));
		if (info.RollbackIndex.Length == 0)
		{
			info.RollbackIndex = "not reported";
		}
	}

	private static string Value(string value)
	{
		string text = (value ?? string.Empty).Replace("\r", " ").Replace("\n", " ").Trim();
		return (text.Length > 0) ? text : "not reported";
	}

	internal static bool NameMismatch(string model, string modelName)
	{
		string text = CodeFromName(modelName);
		return text.Length > 0 && model.Length > 0 && !text.Equals(model, StringComparison.OrdinalIgnoreCase);
	}

	internal static string CodeFromName(string name)
	{
		string text = (name ?? string.Empty).Trim().ToLowerInvariant();
		if (text.Contains("quest 3s"))
		{
			return "panther";
		}
		if (text.Contains("quest pro"))
		{
			return "seacliff";
		}
		if (text.Contains("quest 2"))
		{
			return "hollywood";
		}
		if (text.Contains("quest 3"))
		{
			return "eureka";
		}
		return string.Empty;
	}

	private static string FreeStorage(string df, out long freeMb)
	{
		freeMb = -1L;
		long num = 0L;
		bool flag = false;
		string[] array = df.Replace("\r", string.Empty).Split('\n');
		foreach (string line in array)
		{
			string[] array2 = line.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			// Android can report the same storage as /data/user/0 instead of /data.
			if (array2.Length >= 6 && array2[array2.Length - 1].StartsWith("/data", StringComparison.Ordinal) && long.TryParse(array2[3], out long result))
			{
				num = result;
				flag = true;
			}
		}
		if (!flag)
		{
			return "unknown";
		}
		freeMb = num / 1024;
		return (freeMb >= 1024) ? ((freeMb / 1024.0).ToString("0.0") + " GB free") : (freeMb + " MB free");
	}

	private static string BatteryLevel(string battery)
	{
		Match match = Regex.Match(battery, "level:\\s*(\\d+)");
		return match.Success ? (match.Groups[1].Value + "%") : "unknown";
	}

	private static string Section(string text, string start, string end)
	{
		int num = text.IndexOf(start);
		if (num < 0)
		{
			return string.Empty;
		}
		num += start.Length;
		int num2 = ((end == null) ? text.Length : text.IndexOf(end, num));
		if (num2 < 0)
		{
			num2 = text.Length;
		}
		return text.Substring(num, num2 - num);
	}
}
