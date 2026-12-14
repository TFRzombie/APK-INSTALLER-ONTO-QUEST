using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace QuestApk;

internal sealed class DevStatus
{
	public string Kind = "offline";

	public string Serial = "";

	public string Text = "";
}

internal static class DevMode
{
	public const string HelpUrl = "https://developers.meta.com/horizon/documentation/android-apps/enable-developer-mode/";

	public const string DashboardUrl = "https://developers.meta.com/horizon/";

	public const string Steps = "1. Join a Meta developer team at developers.meta.com and finish the account check.\n2. Put the Meta Horizon app on your phone and sign in with the same account as the headset.\n3. In the app: Devices > your headset > Headset settings > Developer Mode > On.\n4. Restart the headset. Plug in the cable. Put it on and choose \"Always allow from this computer\".";

	public static DevStatus Check(Headset h)
	{
		DevStatus devStatus = new DevStatus();
		Result result = Adb.Run("devices", 8000);
		string text = null;
		string text2 = null;
		string[] array = result.Out.Split('\n');
		foreach (string text3 in array)
		{
			Match match = Regex.Match(text3.Trim(), "^(\\S+)\\s+(device|unauthorized|offline)$");
			if (!match.Success)
			{
				continue;
			}
			string value = match.Groups[1].Value;
			string value2 = match.Groups[2].Value;
			// Only the card's own headset counts. Another headset on the PC must not
			// make this screen say "ready" or send settings to it.
			if (!string.Equals(value, h.Serial, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			if (value2 == "device")
			{
				text = value;
				break;
			}
			if (value2 == "unauthorized")
			{
				text2 = value;
			}
		}
		if (text != null)
		{
			devStatus.Kind = "ready";
			devStatus.Serial = text;
			devStatus.Text = "Developer mode is on. ADB sees " + text + ". You can install apps now.";
			return devStatus;
		}
		if (text2 != null)
		{
			devStatus.Kind = "unauthorized";
			devStatus.Serial = text2;
			devStatus.Text = "Developer mode is on, but this PC is not allowed yet. Put on the headset and choose \"Always allow from this computer\".";
			return devStatus;
		}
		bool flag = false;
		try
		{
			flag = Adb.UsbQuests().Count > 0;
		}
		catch (Exception)
		{
		}
		if (h.State == State.Ready)
		{
			devStatus.Kind = flag ? "no-adb" : "offline";
			devStatus.Text = (flag ? "The headset is on the cable but does not answer ADB right now." : "The headset is not on USB now.");
			return devStatus;
		}
		if (flag)
		{
			devStatus.Kind = "no-adb";
			devStatus.Text = "The cable is connected, but this headset ignores ADB. Developer mode is off, or USB debugging is off.";
			return devStatus;
		}
		devStatus.Kind = "offline";
		devStatus.Text = "No headset on USB. Plug in the cable and turn the headset on.";
		return devStatus;
	}

	public static string Force(string serial)
	{
		if (serial.Length == 0)
		{
			return "No ADB link, so there is nothing to send. Turn developer mode on in the phone app first.";
		}
		Tools.Sh(serial, "settings put global development_settings_enabled 1; settings put global adb_enabled 1", 10000);
		System.Threading.Thread.Sleep(800);
		string text = Tools.Sh(serial, "settings get global adb_enabled", 6000).Trim();
		string text2 = Tools.Sh(serial, "settings get global development_settings_enabled", 6000).Trim();
		Result result = Adb.Run("devices", 8000);
		bool flag = Regex.IsMatch(result.Out, Regex.Escape(serial) + "\\s+device");
		return (flag ? "ADB still answers. " : "ADB lost the headset; unplug and plug the cable. ") + "ADB setting: " + text + ", developer setting: " + text2 + ". Meta's developer mode switch is not changed by this.";
	}
}
