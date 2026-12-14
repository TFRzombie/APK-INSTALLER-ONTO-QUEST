using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace QuestApk;

internal static class Tools
{
	private const string Script = "/data/local/tmp/qai_keepon.sh";

	private const string Pid = "/data/local/tmp/qai_keepon.pid";

	public static string Sh(string serial, string command, int timeoutMs)
	{
		try
		{
			Result result = Adb.Run("-s \"" + serial + "\" shell " + command, timeoutMs);
			// A command can fail at the end (for example "which su") and still print
			// everything before it, so only a timeout is treated as no answer.
			return (result.Code >= 0) ? result.Out : string.Empty;
		}
		catch (Exception)
		{
			return string.Empty;
		}
	}

	public static void Wake(string serial)
	{
		Sh(serial, "input keyevent 224", 8000);
	}

	public static string KeepState(string serial)
	{
		string text = Sh(serial, "settings get system screen_off_timeout", 8000).Trim();
		string text2 = Sh(serial, "settings get global stay_on_while_plugged_in", 8000).Trim();
		string text3 = Sh(serial, "[ -f " + Pid + " ] && kill -0 $(cat " + Pid + ") 2>/dev/null && echo on || echo off", 8000).Trim();
		string text4 = "Sleep timer: " + ((text == "2147483647") ? "never" : (text.Length > 0 ? (int.TryParse(text, out int result) ? (result / 60000 + " min") : text) : "unknown"));
		string text5 = "Stay awake while plugged in: " + ((text2 == "7") ? "on" : "off");
		string text6 = "Wake loop: " + ((text3 == "on") ? "on (stops at restart)" : "off");
		return text4 + "\n" + text5 + "\n" + text6;
	}

	public static string KeepUntilRestart(string serial)
	{
		string text = Path.Combine(Path.GetTempPath(), "qai_keepon.sh");
		File.WriteAllText(text, "#!/system/bin/sh\necho $$ > " + Pid + "\nwhile true; do\n  input keyevent 224\n  sleep 15\ndone\n");
		try
		{
			Adb.Run("-s \"" + serial + "\" push \"" + text + "\" " + Script, 15000);
			Sh(serial, "chmod 755 " + Script + "; kill $(cat " + Pid + ") 2>/dev/null; rm -f " + Pid + "; setsid " + Script + " >/dev/null 2>&1 &", 12000);
			string text2 = Sh(serial, "sleep 1; [ -f " + Pid + " ] && kill -0 $(cat " + Pid + ") && echo ok", 8000);
			return text2.Contains("ok") ? "Wake loop on. It stops when the headset restarts." : "The wake loop did not start. Try again.";
		}
		catch (Exception ex)
		{
			return "Could not start the wake loop: " + ex.Message;
		}
		finally
		{
			try
			{
				File.Delete(text);
			}
			catch (Exception)
			{
			}
		}
	}

	public static string KeepForever(string serial)
	{
		// A busy headset can drop the first settings write, so write and read back a few times.
		string text = string.Empty;
		for (int i = 0; i < 3; i++)
		{
			Sh(serial, "settings put global stay_on_while_plugged_in 7; settings put system screen_off_timeout 2147483647", 10000);
			text = Sh(serial, "settings get system screen_off_timeout", 8000).Trim();
			if (text == "2147483647")
			{
				return "The headset will not sleep, even after a restart. Turn it off here when you are done.";
			}
			System.Threading.Thread.Sleep(300);
		}
		return "The headset did not take the setting (it reads " + ((text.Length == 0) ? "nothing" : text) + "). Try again.";
	}

	public static string KeepOff(string serial)
	{
		// Only the loop this app started is stopped. A pkill pattern would also match
		// the shell that runs this command and cut it off before the settings apply.
		Sh(serial, "kill $(cat " + Pid + ") 2>/dev/null; rm -f " + Pid + "; settings put global stay_on_while_plugged_in 0; settings put system screen_off_timeout 120000", 12000);
		string text = Sh(serial, "settings get system screen_off_timeout", 8000).Trim();
		return (text == "120000") ? "Sleep is back to normal: screen off after 2 minutes." : "Asked the headset to reset sleep, but it still reads " + text + ".";
	}

	public const string UpdaterPackage = "com.oculus.updater";

	public const string StopUpdatesCommand = "pm disable-user --user 0 " + UpdaterPackage;

	public const string AllowUpdatesCommand = "pm enable --user 0 " + UpdaterPackage;

	// The disabled list is the headset's own record, so the card shows the real
	// state and not the state the app last set.
	public static bool UpdatesStoppedIn(string list)
	{
		return Regex.IsMatch(list ?? string.Empty, "(?m)^\\s*package:" + Regex.Escape(UpdaterPackage) + "\\s*$");
	}

	public const string DisabledListCommand = "pm list packages -d --user 0";

	// Null means the list did not answer, not "updates are on". The card shows
	// unknown then, and both buttons stay available.
	public static bool? UpdatesStoppedOrNull(string serial)
	{
		try
		{
			Result result = Adb.Run("-s \"" + serial + "\" shell " + DisabledListCommand, 8000);
			return (result.Code == 0) ? UpdatesStoppedIn(result.Out) : (bool?)null;
		}
		catch (Exception)
		{
			return null;
		}
	}

	public static bool UpdatesStopped(string serial)
	{
		return UpdatesStoppedOrNull(serial) == true;
	}

	public static string Updates(string serial, bool stop)
	{
		Result result = Adb.Run("-s \"" + serial + "\" shell " + (stop ? StopUpdatesCommand : AllowUpdatesCommand), 15000);
		string output = result.Out.Trim();
		string done = (stop ? "Updates are stopped. This headset will not download or install system updates until you allow them again. Apps and games are not removed." : "Updates are on again. The headset can download and install system updates.");
		bool? now = UpdatesStoppedOrNull(serial);
		if (now.HasValue && stop == now.Value)
		{
			return done;
		}
		// The read can fail while the command still works. Its own answer is enough.
		bool answered = stop ? (output.IndexOf("new state: disabled", StringComparison.OrdinalIgnoreCase) >= 0) : (output.IndexOf("new state: enabled", StringComparison.OrdinalIgnoreCase) >= 0);
		if (answered)
		{
			return done;
		}
		string last = LastLine(output);
		return "The headset did not " + (stop ? "stop updates" : "allow updates") + ". " + ((last.Length > 0) ? last : "Check the cable and try again.");
	}

	private static string LastLine(string text)
	{
		string[] lines = text.Split(new char[1] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
		string last = ((lines.Length > 0) ? lines[lines.Length - 1].Trim() : string.Empty);
		return (last.Length <= 160) ? last : (last.Substring(0, 157) + "...");
	}

	public static string Overlay(string serial, bool on)
	{
		string text = on ? "ENABLE_OVERLAY" : "DISABLE_OVERLAY";
		Sh(serial, "am broadcast -n com.oculus.ovrmonitormetricsservice/.SettingsBroadcastReceiver -a com.oculus.ovrmonitormetricsservice." + text, 10000);
		Sh(serial, "setprop debug.oculus.omms.enableGraph " + (on ? "true" : "false") + "; setprop debug.oculus.omms.enableStats " + (on ? "true" : "false"), 8000);
		return on ? "Asked Meta's metrics service to show its overlay. A headset restart may be needed." : "Asked Meta's metrics service to hide the overlay.";
	}

	public static bool OverlayOn(string serial)
	{
		return Sh(serial, "getprop debug.oculus.omms.enableGraph", 6000).Trim() == "true";
	}

	public static string ScreenState(string serial)
	{
		// The display state is the one that matters for a screenshot. dumpsys power can
		// still say Awake while the display is off (the headset is not worn), and a
		// screencap then waits on the display for a long time.
		string text = Sh(serial, "dumpsys display", 4000);
		Match match = Regex.Match(text, "Display State=(\\w+)");
		if (match.Success && !match.Groups[1].Value.Equals("UNKNOWN", StringComparison.OrdinalIgnoreCase))
		{
			return match.Groups[1].Value;
		}
		text = Sh(serial, "dumpsys power", 3000);
		match = Regex.Match(text, "mWakefulness=(\\w+)");
		return match.Success ? match.Groups[1].Value : string.Empty;
	}

	public static byte[] Shot(string serial)
	{
		// The caller checks the display first. A USB link is fast, so a stalled
		// screencap gets a shorter cap. A Wi-Fi link needs longer for the 2 MB picture.
		int timeoutMs = ((serial.IndexOf(':') >= 0) ? 25000 : 12000);
		byte[] array = Adb.RunBytes("-s \"" + serial + "\" exec-out screencap -p", timeoutMs);
		if (array == null || array.Length < 1000)
		{
			return null;
		}
		if (array[0] != 137 || array[1] != 80 || array[2] != 78 || array[3] != 71)
		{
			return null;
		}
		return array;
	}

	public static List<string[]> Perf(string serial)
	{
		string text = Sh(serial, "echo @P; ping -c 1 -W 1 8.8.8.8; echo @R; dumpsys SurfaceFlinger --latency; echo @B; dumpsys battery; echo @M; cat /proc/meminfo; echo @A; dumpsys activity activities | grep -m1 ResumedActivity; echo @F; dumpsys window | grep -m1 mCurrentFocus", 25000);
		List<string[]> list = new List<string[]>();
		Match match = Regex.Match(text, "time=([\\d.]+) ms");
		if (!match.Success)
		{
			match = Regex.Match(text, "rtt min/avg/max/mdev = ([\\d.]+)/");
		}
		list.Add(new string[2] { "Ping", match.Success ? (match.Groups[1].Value + " ms to 8.8.8.8") : "No reply" });
		string text2 = Section(text, "@R", "@B").Trim();
		if (long.TryParse(text2.Split(' ')[0], out long result) && result > 0)
		{
			list.Add(new string[2] { "Display refresh", Math.Round(1000000000.0 / (double)result) + " Hz" });
		}
		string section = Section(text, "@B", "@M");
		Match match2 = Regex.Match(section, "(?m)^\\s*level:\\s*(\\d+)");
		Match match3 = Regex.Match(section, "(?m)^\\s*temperature:\\s*(\\d+)");
		if (match2.Success)
		{
			list.Add(new string[2] { "Battery", match2.Groups[1].Value + "%" + (match3.Success ? ("  " + (double.Parse(match3.Groups[1].Value) / 10.0).ToString("0.0") + " C") : string.Empty) });
		}
		Match match4 = Regex.Match(Section(text, "@M", "@A"), "MemAvailable:\\s+(\\d+) kB");
		long result2;
		if (match4.Success && long.TryParse(match4.Groups[1].Value, out result2))
		{
			list.Add(new string[2] { "Free RAM", ((double)result2 / 1048576.0).ToString("0.0") + " GB" });
		}
		string section2 = Section(text, "@A", null);
		Match match5 = Regex.Match(section2, "ResumedActivity: ActivityRecord\\{\\S+ u0 ([\\w.]+)/");
		if (!match5.Success)
		{
			match5 = Regex.Match(section2, "topResumedActivity=ActivityRecord\\{\\S+ u0 ([\\w.]+)/");
		}
		if (!match5.Success)
		{
			match5 = Regex.Match(section2, "mCurrentFocus=Window\\{\\S+ u0 ([\\w.]+)/");
		}
		if (match5.Success)
		{
			list.Add(new string[2] { "Foreground app", match5.Groups[1].Value });
		}
		string text3 = Sh(serial, "getprop debug.oculus.cpuLevel; getprop debug.oculus.gpuLevel", 6000).Trim();
		string[] array = text3.Split('\n');
		if (array.Length > 1 && array[0].Trim().Length > 0)
		{
			list.Add(new string[2] { "CPU / GPU level", array[0].Trim() + " / " + array[1].Trim() });
		}
		return list;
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
