using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace QuestApk;

internal class InfoGroup
{
	public string Title;

	public bool Show = true;

	public List<string[]> Rows = new List<string[]>();

	public void Add(string label, string value)
	{
		if (value != null && value.Trim().Length > 0)
		{
			Rows.Add(new string[2] { label, value.Trim() });
		}
	}
}

internal static class Info
{
	public static List<InfoGroup> Read(Headset h)
	{
		string serial = h.Serial;
		List<InfoGroup> list = new List<InfoGroup>();
		Dictionary<string, string> props = ReadProps(Sh(serial, "getprop", 20000));
		string Prop(string key)
		{
			return props.TryGetValue(key, out string value) ? value : string.Empty;
		}
		InfoGroup group = new InfoGroup
		{
			Title = "HEADSET"
		};
		group.Add("Name", h.Name);
		group.Add("Model", Prop("ro.product.model"));
		group.Add("Manufacturer", Prop("ro.product.manufacturer"));
		group.Add("Device code", Prop("ro.product.device"));
		group.Add("Serial", serial);
		group.Add("Connection", (h.State == State.Ready) ? "Ready (ADB allowed)" : h.State.ToString());
		string friendly = Sh(serial, "settings get global device_name", 5000).Trim();
		if (friendly != "null" && friendly.Length > 0)
		{
			group.Add("Name in headset", friendly);
		}
		list.Add(group);
		InfoGroup group2 = new InfoGroup
		{
			Title = "SYSTEM"
		};
		string text = Prop("ro.build.version.release");
		string text2 = Prop("ro.build.version.sdk");
		group2.Add("Android", (text2.Length > 0) ? (text + "  (API " + text2 + ")") : text);
		group2.Add("Build", Prop("ro.build.display.id"));
		group2.Add("Build type", Prop("ro.build.type") + ((Prop("ro.build.tags").Length > 0) ? (", " + Prop("ro.build.tags")) : string.Empty));
		group2.Add("Build date", Prop("ro.build.date"));
		group2.Add("Security patch", Prop("ro.build.version.security_patch"));
		group2.Add("First API level", Prop("ro.product.first_api_level"));
		group2.Add("Debuggable build", (Prop("ro.debuggable") == "1") ? "Yes" : "No");
		group2.Add("Boot verified", Prop("ro.boot.verifiedbootstate"));
		group2.Add("Fingerprint", Prop("ro.build.fingerprint"));
		group2.Add("Hardware", Prop("ro.hardware"));
		group2.Add("Board", Prop("ro.board.platform"));
		group2.Add("SoC", Prop("ro.soc.model"));
		group2.Add("USB mode", Prop("sys.usb.state"));
		list.Add(group2);
		InfoGroup group3 = new InfoGroup
		{
			Title = "CHIP AND SOFTWARE"
		};
		string text3 = Sh(serial, "nproc", 5000).Trim();
		string text4 = Sh(serial, "uname -r", 5000).Trim();
		string text5 = Sh(serial, "cat /proc/uptime", 5000).Trim();
		group3.Add("CPU cores", text3);
		group3.Add("Processor ABIs", Prop("ro.product.cpu.abilist"));
		group3.Add("Kernel", text4);
		group3.Add("Uptime", Uptime(text5));
		list.Add(group3);
		InfoGroup group4 = new InfoGroup
		{
			Title = "BATTERY"
		};
		string text6 = Sh(serial, "dumpsys battery", 8000);
		int num = Num(text6, "level");
		int num2 = Num(text6, "status");
		int num3 = Num(text6, "temperature");
		int num4 = Num(text6, "voltage");
		int num5 = Num(text6, "health");
		group4.Add("Charge", (num >= 0) ? (num + "%") : string.Empty);
		group4.Add("State", (num2 < 0) ? string.Empty : BatteryState(num2));
		group4.Add("Temperature", (num3 < 0) ? string.Empty : ((double)num3 / 10.0).ToString("0.0") + " C");
		group4.Add("Voltage", (num4 < 0) ? string.Empty : ((double)num4 / 1000.0).ToString("0.00") + " V");
		group4.Add("Health", (num5 < 0) ? string.Empty : BatteryHealth(num5));
		list.Add(group4);
		InfoGroup group5 = new InfoGroup
		{
			Title = "STORAGE"
		};
		string text7 = Sh(serial, "df -k /data", 8000);
		Match match = Regex.Match(text7, "(?m)^\\S+\\s+(\\d+)\\s+(\\d+)\\s+(\\d+)\\s+\\d+%\\s+/data(?:/\\S+)?\\s*$");
		if (match.Success)
		{
			long num6 = long.Parse(match.Groups[1].Value);
			long num7 = long.Parse(match.Groups[2].Value);
			long num8 = long.Parse(match.Groups[3].Value);
			group5.Add("Total", Gb(num6));
			group5.Add("Used", Gb(num7) + ((num6 > 0) ? ("  (" + (100 * num7 / num6) + "%)") : string.Empty));
			group5.Add("Free", Gb(num8));
		}
		list.Add(group5);
		InfoGroup group6 = new InfoGroup
		{
			Title = "MEMORY"
		};
		string text8 = Sh(serial, "cat /proc/meminfo", 8000);
		long num9 = Num(text8, "MemTotal");
		long num10 = Num(text8, "MemAvailable");
		group6.Add("Total RAM", (num9 > 0) ? Gb(num9) : string.Empty);
		group6.Add("Available RAM", (num10 > 0) ? Gb(num10) : string.Empty);
		group6.Add("Used RAM", (num9 > 0 && num10 >= 0) ? Gb(num9 - num10) : string.Empty);
		list.Add(group6);
		InfoGroup group7 = new InfoGroup
		{
			Title = "DISPLAY"
		};
		string text9 = Sh(serial, "wm size", 8000);
		string text10 = Sh(serial, "wm density", 8000);
		Match match2 = Regex.Match(text9, "(\\d+)x(\\d+)");
		Match match3 = Regex.Match(text10, "(\\d+)");
		group7.Add("Resolution", match2.Success ? (match2.Groups[1].Value + " x " + match2.Groups[2].Value + " px") : string.Empty);
		group7.Add("Density", match3.Success ? (match3.Groups[1].Value + " dpi") : string.Empty);
		list.Add(group7);
		InfoGroup group8 = new InfoGroup
		{
			Title = "NETWORK"
		};
		Match match4 = Regex.Match(Sh(serial, "ip -4 addr show wlan0", 8000), "inet (\\d+\\.\\d+\\.\\d+\\.\\d+)");
		Match match5 = Regex.Match(Sh(serial, "ip link show wlan0", 8000), "link/ether ([0-9a-fA-F:]{17})");
		group8.Add("Wi-Fi IP", match4.Success ? match4.Groups[1].Value : string.Empty);
		group8.Add("Wi-Fi MAC", match5.Success ? match5.Groups[1].Value.ToUpperInvariant() : string.Empty);
		string text11 = Sh(serial, "cmd wifi status", 6000);
		Match match6 = Regex.Match(text11, "SSID: ([^,\\r\\n]+)");
		if (match6.Success)
		{
			group8.Add("Wi-Fi name", match6.Groups[1].Value.Trim().Trim('"'));
		}
		list.Add(group8);
		InfoGroup group9 = new InfoGroup
		{
			Title = "APPS"
		};
		string text12 = Sh(serial, "pm list packages -3 -i", 30000);
		List<string> list2 = new List<string>();
		List<string> list3 = new List<string>();
		foreach (string item in text12.Split('\n'))
		{
			string text15 = item.Trim();
			if (!text15.StartsWith("package:"))
			{
				continue;
			}
			string[] array = text15.Substring(8).Split(new char[2] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
			if (array.Length == 0)
			{
				continue;
			}
			string text16 = array[0];
			list2.Add(text16);
			string text17 = string.Empty;
			for (int num11 = 1; num11 < array.Length; num11++)
			{
				if (array[num11].StartsWith("installer="))
				{
					text17 = array[num11].Substring(10);
				}
			}
			if (text17.Length == 0 || text17 == "null")
			{
				list3.Add(text16);
			}
		}
		list2.Sort(StringComparer.Ordinal);
		list3.Sort(StringComparer.Ordinal);
		string text13 = Sh(serial, "pm list packages | wc -l", 30000).Trim();
		group9.Add("All apps", text13);
		group9.Add("Non-system apps", list2.Count.ToString());
		group9.Add("Sideloaded (no installer)", list3.Count.ToString());
		foreach (string item2 in list2.Take(40))
		{
			group9.Add(string.Empty, list3.Contains(item2) ? ("* " + item2) : item2);
		}
		if (list2.Count > 40)
		{
			group9.Add(string.Empty, "+" + (list2.Count - 40) + " more. Use Copy report for the full list.");
		}
		group9.Add(string.Empty, "* = installed without an app store installer");
		list.Add(group9);
		InfoGroup group10 = new InfoGroup
		{
			Title = "META / VR"
		};
		group10.Add("Reality mode", Prop("ro.oculus.reality_mode"));
		group10.Add("VR OS build", Prop("ro.vros.build.version"));
		group10.Add("OS API version", Prop("ro.ovr.os.api.version"));
		group10.Add("Boot state", Prop("ro.boot.vbmeta.device_state"));
		group10.Add("Display density", Prop("ro.ovr.displaydensity"));
		group10.Add("Focus expansion", Prop("ro.ovr.focusview_expansion"));
		group10.Add("Sleep timeout", Prop("persist.ovr.prefs_overrides.autosleep_time"));
		group10.Add("Idle threshold", Prop("persist.ovr.prefs_overrides.idle_time_threshold"));
		group10.Add("Wi-Fi 2.4G time", Prop("ovr.wifi.band_2g.ota.sta.mcc_time_percent"));
		group10.Add("Wi-Fi MCC time", Prop("ovr.wifi.sta.mcc_time_percent"));
		group10.Add("XRSP status", Prop("ovr.xrspd.status"));
		group10.Add("XRSP streaming", Prop("ovr.xrspd.streaming_active"));
		group10.Add("Audio tap consent", Prop("ovr.audiotapper.monitor.consent"));
		group10.Add("Force chroma", Prop("debug.oculus.forceChroma"));
		group10.Add("User type", Prop("ovr.user.authenticated_user_type"));
		list.Add(group10);
		InfoGroup group12 = new InfoGroup
		{
			Title = "ALL PROPERTIES",
			Show = false
		};
		foreach (KeyValuePair<string, string> item2 in props.OrderBy((KeyValuePair<string, string> p) => p.Key, StringComparer.Ordinal))
		{
			if (item2.Value.Length > 0)
			{
				group12.Add(item2.Key, item2.Value);
			}
		}
		list.Add(group12);
		InfoGroup group11 = new InfoGroup
		{
			Title = "ADB"
		};
		string text14 = Adb.Run("version", 8000).Out.Trim();
		group11.Add("Version", text14.Split('\n')[0].Trim());
		group11.Add("Path", Adb.Path);
		list.Add(group11);
		return list;
	}

	public static string Report(List<InfoGroup> groups, Headset h)
	{
		StringBuilder stringBuilder = new StringBuilder("Quest APK Installer device report, " + DateTime.Now + "\r\n" + h.Name + "  id: " + h.Serial + "\r\n");
		foreach (InfoGroup group in groups)
		{
			stringBuilder.Append("\r\n[" + group.Title + "]\r\n");
			foreach (string[] row in group.Rows)
			{
				stringBuilder.Append((row[0].Length > 0) ? (row[0] + ": " + row[1]) : ("  " + row[1])).Append("\r\n");
			}
		}
		return stringBuilder.ToString();
	}

	private static string Sh(string serial, string command, int timeoutMs)
	{
		try
		{
			Result result = Adb.Run("-s \"" + serial + "\" shell " + command, timeoutMs);
			return (result.Code == 0) ? result.Out : string.Empty;
		}
		catch (Exception)
		{
			return string.Empty;
		}
	}

	private static Dictionary<string, string> ReadProps(string raw)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (string item in raw.Split('\n'))
		{
			Match match = Regex.Match(item.Trim(), "^\\[([^\\]]+)\\]: \\[(.*)\\]$");
			if (match.Success)
			{
				dictionary[match.Groups[1].Value] = match.Groups[2].Value;
			}
		}
		return dictionary;
	}

	private static int Num(string text, string key)
	{
		Match match = Regex.Match(text, "(?m)^\\s*" + Regex.Escape(key) + ":\\s*(-?\\d+)");
		return match.Success ? int.Parse(match.Groups[1].Value) : (-1);
	}

	private static string Gb(long kb)
	{
		return ((double)kb / 1048576.0).ToString("0.0") + " GB";
	}

	private static string Uptime(string raw)
	{
		if (!double.TryParse(raw.Split(' ')[0], out double result))
		{
			return string.Empty;
		}
		TimeSpan timeSpan = TimeSpan.FromSeconds(result);
		if (timeSpan.TotalDays >= 1.0)
		{
			return $"{(int)timeSpan.TotalDays} d {timeSpan.Hours} h {timeSpan.Minutes} m";
		}
		return $"{timeSpan.Hours} h {timeSpan.Minutes} m";
	}

	private static string BatteryState(int code)
	{
		switch (code)
		{
		case 2:
			return "Charging";
		case 3:
			return "Discharging";
		case 4:
			return "Not charging";
		case 5:
			return "Full";
		default:
			return "Unknown";
		}
	}

	private static string BatteryHealth(int code)
	{
		switch (code)
		{
		case 2:
			return "Good";
		case 3:
			return "Overheat";
		case 4:
			return "Dead";
		case 5:
			return "Over voltage";
		case 6:
			return "Failure";
		case 7:
			return "Cold";
		default:
			return "Unknown";
		}
	}
}
