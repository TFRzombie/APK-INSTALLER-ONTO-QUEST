using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Management;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace QuestApk;

internal static class Doctor
{
	public const string DriverPage = "https://developers.meta.com/horizon/downloads/package/oculus-adb-drivers/";

	public static List<Check> Run(string apk)
	{
		List<Check> list = new List<Check>();
		Action<Level, string, string, string, string> Add = delegate(Level l, string t, string d, string fix, string act)
		{
			list.Add(new Check
			{
				Level = l,
				Title = t,
				Detail = d,
				Fix = fix,
				Action = act
			});
		};
		Action<string, Action> action = delegate(string name, Action test)
		{
			try
			{
				test();
			}
			catch (Exception ex5)
			{
				Add(Level.Warn, name, "This check could not run: " + ex5.Message, null, null);
			}
		};
		action("App data folder", delegate
		{
			try
			{
				Directory.CreateDirectory(Adb.DataDir);
				string path = Path.Combine(Adb.DataDir, "probe.tmp");
				File.WriteAllText(path, "ok");
				File.Delete(path);
				Add(Level.Ok, "App data folder", "The app can save its files.", null, null);
			}
			catch (Exception ex4)
			{
				Add(Level.Fail, "App data folder", "Cannot write to " + Adb.DataDir + ". Check antivirus or folder permissions. " + ex4.Message, null, null);
			}
		});
		action("Terminal", delegate
		{
			object obj = null;
			try
			{
				obj = Registry.GetValue("HKEY_CURRENT_USER\\Software\\Policies\\Microsoft\\Windows\\System", "DisableCMD", null);
			}
			catch (Exception)
			{
			}
			if (obj is int && (int)obj != 0)
			{
				Add(Level.Fail, "Terminal", "Command Prompt is blocked on this PC by a policy, so installing cannot run. Ask whoever manages this PC.", null, null);
			}
			else
			{
				Add(Level.Ok, "Terminal", "Command Prompt is available.", null, null);
			}
		});
		bool adbWorks = false;
		action("ADB", delegate
		{
			Adb.Path = Adb.Find();
			if (Adb.Path == null)
			{
				Add(Level.Fail, "ADB is missing", "Nothing can be installed without it.", "Download ADB", "download");
			}
			else
			{
				Result result = Adb.Run("version", 15000);
				if (result.Code != 0)
				{
					Add(Level.Fail, "ADB will not run", Adb.Path + "  -  " + result.Out.Trim(), "Download fresh ADB", "download");
				}
				else
				{
					Result result2 = Adb.Run("devices", 20000);
					if (result2.Code != 0)
					{
						Add(Level.Fail, "ADB server is stuck", result2.Out.Trim(), "Restart ADB", "restart");
					}
					else
					{
						adbWorks = true;
						Add(Level.Ok, "ADB works", Adb.Path, "Restart ADB", "restart");
					}
				}
			}
		});
		action("Other ADB programs", delegate
		{
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			Process[] processesByName = Process.GetProcessesByName("adb");
			foreach (Process process in processesByName)
			{
				try
				{
					hashSet.Add(process.MainModule.FileName);
				}
				catch (Exception)
				{
				}
			}
			if (hashSet.Count > 1)
			{
				Add(Level.Warn, "Two copies of ADB are running", "Another program (such as SideQuest or Unity) is also using ADB. Close it, then restart ADB.", "Restart ADB", "restart");
			}
		});
		action("Windows drivers", delegate
		{
			try
			{
				using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT Name, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE DeviceID LIKE 'USB\\\\VID_2833%'");
				foreach (ManagementObject item in managementObjectSearcher.Get())
				{
					int num3 = Convert.ToInt32(item["ConfigManagerErrorCode"] ?? ((object)0));
					if (num3 != 0)
					{
						Add(Level.Fail, "Driver problem: " + (item["Name"] ?? "Meta device"), "Windows reports error code " + num3 + ". Install the Oculus ADB Drivers, then replug the headset.", "Get drivers", "driver");
					}
				}
			}
			catch (Exception ex)
			{
				Add(Level.Warn, "Windows drivers", "Could not ask Windows about USB devices: " + ex.Message, null, null);
			}
		});
		List<Headset> headsets = new List<Headset>();
		action("Headsets", delegate
		{
			headsets = Adb.Scan();
			if (headsets.Count == 0)
			{
				Add(Level.Fail, "No headset detected", "Windows sees no Quest. Turn it on, use a USB cable that carries data (many only charge), and try another USB port.", "Get drivers", "driver");
			}
			foreach (Headset item2 in headsets)
			{
				string arg = item2.Name + " (" + item2.Serial + ")";
				if (item2.State == State.NeedsDevMode)
				{
					Add(Level.Fail, arg, "Plugged in, but ADB cannot use it. Developer Mode is off, or the ADB driver is missing.", "How to fix", "help-dev");
				}
				else if (item2.State == State.Unauthorized)
				{
					Add(Level.Fail, arg, "Waiting for you to allow USB debugging inside the headset.", "How to fix", "help-auth");
				}
				else if (item2.State == State.Offline)
				{
					Add(Level.Fail, arg, "The headset is offline. Restart it and replug.", "Restart ADB", "restart");
				}
				else
				{
					long num = ((!File.Exists(apk)) ? 0 : (new FileInfo(apk).Length * 3 / 1024));
					string input = ((!adbWorks) ? string.Empty : Adb.Run("-s \"" + item2.Serial + "\" shell df -k /data", 10000).Out);
					Match match = Regex.Match(input, "\\s(\\d+)\\s+(\\d+)\\s+(\\d+)\\s+\\d+%");
					long num2 = ((!match.Success) ? (-1) : long.Parse(match.Groups[3].Value));
					if (num2 >= 0 && (num2 < num || num2 < 500000))
					{
						Add(Level.Warn, arg, "Low storage: " + ((double)num2 / 1048576.0).ToString("0.0") + " GB free. Delete some apps on the headset.", null, null);
					}
					else
					{
						Add(Level.Ok, arg, "Ready" + ((num2 < 0) ? "." : (", " + ((double)num2 / 1048576.0).ToString("0.0") + " GB free.")), null, null);
					}
				}
			}
		});
		action("APK file", delegate
		{
			CheckApk(apk, Add);
		});
		string text = (from l in Log.Tail(40)
			where l.Contains("ERROR")
			select l).LastOrDefault();
		if (text != null)
		{
			Add(Level.Warn, "Last recorded error", text.Replace("ERROR ", string.Empty), null, null);
		}
		return list;
	}

	private static void CheckApk(string apk, Action<Level, string, string, string, string> Add)
	{
		if (apk.Length == 0)
		{
			Add(Level.Warn, "No APK chosen", "Pick one, or let the app look for the newest.", "Find newest APK", "find");
			return;
		}
		if (!File.Exists(apk))
		{
			Add(Level.Fail, "APK not found", "There is no file at " + apk, "Find newest APK", "find");
			return;
		}
		if (!apk.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
		{
			Add(Level.Fail, "Not an APK", "The file must end in .apk.", "Find newest APK", "find");
			return;
		}
		try
		{
			using ZipArchive zipArchive = ZipFile.OpenRead(apk);
			List<string> list = zipArchive.Entries.Select((ZipArchiveEntry e) => e.FullName).ToList();
			if (!list.Contains("AndroidManifest.xml"))
			{
				Add(Level.Fail, "APK is not a valid app", "It has no Android manifest. Build or download it again.", null, null);
			}
			else if (list.Any((string n) => n.StartsWith("lib/")) && !list.Any((string n) => n.StartsWith("lib/arm64-v8a/")))
			{
				Add(Level.Warn, "APK may not run on Quest", "It was built without arm64-v8a support.", null, null);
			}
			else
			{
				Add(Level.Ok, "APK looks good", Path.GetFileName(apk), null, null);
			}
		}
		catch (Exception ex)
		{
			Add(Level.Fail, "APK is damaged or locked", "Could not open it: " + ex.Message, null, null);
		}
	}

	public static string Report(List<Check> checks)
	{
		string text = typeof(Doctor).Assembly.GetName().Version.ToString(3);
		StringBuilder stringBuilder = new StringBuilder(string.Concat("Quest APK Installer " + text + " diagnosis, ", DateTime.Now, "\r\n", Environment.OSVersion, "\r\n\r\n"));
		foreach (Check check in checks)
		{
			stringBuilder.Append("[" + check.Level.ToString().ToUpper() + "] " + check.Title + ": " + check.Detail + "\r\n");
		}
		stringBuilder.Append("\r\nRecent log:\r\n" + string.Join("\r\n", Log.Tail(15)));
		return stringBuilder.ToString();
	}
}
