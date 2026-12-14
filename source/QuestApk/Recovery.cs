using System;
using System.Collections.Generic;
using System.Text;

namespace QuestApk;

// The Recovery Center. It opens official pages only. It never resets, flashes,
// unlocks or erases anything, and it never promises that a headset can be saved.
internal static class Recovery
{
	public const string HelpUrl = "https://www.meta.com/help/quest/";

	public const string FactoryUrl = "https://www.meta.com/help/quest/149134797159340/";

	public const string UpdateToolUrl = "https://www.meta.com/help/quest/software_update/";

	public const string UpdateInfoUrl = "https://www.meta.com/help/quest/articles/fix-a-problem/troubleshoot-headsets-and-accessories/quest-software-update-tool/";

	public const string PtcUrl = "https://www.meta.com/help/422880102681019";

	public const string RollbackDocsUrl = "https://source.android.com/docs/security/features/verifiedboot/verified-boot#rollback-protection";

	public const string AdbUrl = "https://developers.meta.com/horizon/documentation/native/android/ts-adb";

	public const string DeviceUrl = "https://developers.meta.com/horizon/documentation/native/android/mobile-device-setup";

	public const string DriversUrl = "https://developers.meta.com/horizon/downloads/package/oculus-adb-drivers/";

	public const string AndroidUrl = "https://developer.android.com/studio/run/device";

	public static string Url(string key)
	{
		switch (key)
		{
		case "help":
			return HelpUrl;
		case "factory":
			return FactoryUrl;
		case "update-tool":
			return UpdateToolUrl;
		case "update-info":
			return UpdateInfoUrl;
		case "ptc":
			return PtcUrl;
		case "rollback-doc":
			return RollbackDocsUrl;
		case "adb":
			return AdbUrl;
		case "device":
			return DeviceUrl;
		case "drivers":
			return DriversUrl;
		case "android":
			return AndroidUrl;
		default:
			return string.Empty;
		}
	}

	public static List<ToolCard> Cards(int width, Action<string> act)
	{
		List<ToolCard> list = new List<ToolCard>();
		list.Add(new ToolCard("READ THIS FIRST", "A factory reset erases all data on the headset. That includes accounts, games, saves, photos and recordings. It cannot be undone.\n\nRecovery is not guaranteed. A software fault can often be fixed with the official update tool or a factory reset. A hardware fault cannot be fixed by software.\n\nThis center only opens official pages. It does not reset, flash, unlock, downgrade or erase anything. No tool here can promise that a headset will start again.", "Read-only. Nothing on this screen changes the headset.", new string[2][]
		{
			new string[2] { "Meta help", "help" },
			new string[2] { "Copy recovery info", "copy" }
		}, act, width));
		list.Add(new ToolCard("OFFICIAL UPDATE AND RESTORATION", Firmware.OtaText(Firmware.LoadPtc()) + "\n\nA locked bootloader only boots software signed by Meta. Android Verified Boot rollback protection rejects an older system image. ADB and Developer Mode cannot write the boot or system partitions.\n\nThis app does not flash, downgrade, unlock or erase anything.", "No documented official route installs the older target.", new string[3][]
		{
			new string[2] { "PTC help", "ptc" },
			new string[2] { "Android rollback doc", "rollback-doc" },
			new string[2] { "Update tool", "update-tool" }
		}, act, width));
		list.Add(new ToolCard("FACTORY RESET", "A factory reset returns the headset to its first-start state. It erases all user data.\n\nMeta says to keep at least 50% battery. The reset can be started from the headset, from the Meta Horizon phone app, or from your Meta account.\n\nUse it only when other steps fail. Back up what you can first. This app never starts a reset for you.", "Data loss: everything on the headset is erased.", new string[2][]
		{
			new string[2] { "Factory reset page", "factory" },
			new string[2] { "Update tool", "update-tool" }
		}, act, width));
		list.Add(new ToolCard("BOOT SCREEN AND RECOVERY", "The boot screen is the black menu with Factory reset and other choices.\n\nTo open it: turn the headset off, then hold the power and volume (-) buttons together until the menu appears. Use the volume buttons to move and the power button to choose.\n\nThe boot screen is not a service mode and it cannot repair partitions. It can start a factory reset, which erases all data. If the menu does not appear, charge the headset and try again.", "The boot screen can erase data. It cannot repair hardware.", new string[2][]
		{
			new string[2] { "Boot steps", "factory" },
			new string[2] { "Software update tool", "update-tool" }
		}, act, width));
		list.Add(new ToolCard("ADB TROUBLESHOOTING", "1. Check that Developer Mode is on in the Meta Horizon phone app.\n2. Use a USB-C cable that carries data, not a charge-only cable.\n3. Allow the USB debugging prompt inside the headset.\n4. Run adb kill-server, then adb devices again.\n5. Close other programs that use ADB, such as SideQuest or Unity.\n\nIf the list says unauthorized, put on the headset and approve the prompt. If it is empty, change the cable or port, then check the Windows driver.", "If ADB cannot see the headset, root cannot start. This is not a brick.", new string[2][]
		{
			new string[2] { "ADB help", "adb" },
			new string[2] { "Device setup", "device" }
		}, act, width));
		list.Add(new ToolCard("USB CONNECTION", "Windows must see the headset as a Meta device. A charge-only cable is a common cause of a missing device.\n\nTry another USB-C data cable and another USB port on the PC. Do not use a hub for the first test. Install Meta's Oculus ADB Drivers if Windows shows a driver error.\n\nIn the headset, turn on Developer > MTP Notification so the USB debugging prompt can appear.", "A cable or driver problem is not a broken headset.", new string[2][]
		{
			new string[2] { "Oculus ADB drivers", "drivers" },
			new string[2] { "Android device help", "android" }
		}, act, width));
		list.Add(new ToolCard("SOFT BRICK OR HARDWARE FAILURE?", "SOFT BRICK: the headset powers on, shows a logo, the boot screen or the Meta Horizon logo, or ADB answers, but Android does not finish starting. This is often a software fault. The official update tool or a factory reset may fix it. Data may be lost.\n\nHARDWARE FAILURE: there is no power, no light, no USB device, no boot screen, or the headset gets very hot or has physical damage. Software cannot fix this. Contact Meta support.\n\nA headset that only shows a black screen can be either one. Test the cable, the port and the charge first. Do not open the headset.", "No one can promise a repair from a description alone.", new string[1][]
		{
			new string[2] { "Meta support", "help" }
		}, act, width));
		list.Add(new ToolCard("WHAT THIS APP DOES NOT DO", "It does not execute a root exploit here.\nIt does not downgrade firmware.\nIt does not flash partitions or firmware.\nIt does not unlock the bootloader.\nIt does not erase data or start a factory reset.\nIt does not bypass the compatibility checks.\nIt does not guarantee recovery.\n\nFor a headset that will not start, use the official Meta steps and support. Keep the headset charged and do not install files from unknown sources.", string.Empty, new string[0][], act, width));
		return list;
	}

	public static string Report()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("QUEST RECOVERY CENTER");
		stringBuilder.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
		stringBuilder.AppendLine("Read-only. This screen did not change the headset.");
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("DATA LOSS WARNING");
		stringBuilder.AppendLine("A factory reset erases all data: accounts, games, saves, photos and recordings. It cannot be undone.");
		stringBuilder.AppendLine("Recovery is not guaranteed. Software faults may be fixable. Hardware faults are not.");
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("OFFICIAL UPDATE AND RESTORATION");
		stringBuilder.AppendLine(Firmware.OtaText(Firmware.LoadPtc()));
		stringBuilder.AppendLine("A locked bootloader only boots Meta-signed software. Android Verified Boot rollback protection rejects older system images.");
		stringBuilder.AppendLine("No flash, downgrade, bootloader unlock or erase is offered here.");
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("SOFT BRICK");
		stringBuilder.AppendLine("The headset powers on, shows a logo or the boot screen, or ADB answers, but Android does not finish starting.");
		stringBuilder.AppendLine("Possible causes: a damaged update, a bad app, or a failed system change. No repair is promised.");
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("HARDWARE FAILURE");
		stringBuilder.AppendLine("No power, no light, no USB device, no boot screen, heavy heat, or physical damage. Software cannot fix this.");
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("BOOT SCREEN");
		stringBuilder.AppendLine("Turn the headset off. Hold power and volume (-) until the menu appears. Use volume to move and power to choose.");
		stringBuilder.AppendLine("The boot screen can start a factory reset, which erases all data. It cannot repair hardware.");
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("ADB TROUBLESHOOTING");
		stringBuilder.AppendLine("Check Developer Mode, use a data cable, allow the prompt in the headset, run adb kill-server, then adb devices.");
		stringBuilder.AppendLine("Close other ADB programs such as SideQuest or Unity. Check the Meta Oculus ADB Drivers on Windows.");
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("USB TROUBLESHOOTING");
		stringBuilder.AppendLine("Try another data cable and another USB port. Do not use a hub for the first test. Turn on Developer > MTP Notification.");
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("OFFICIAL LINKS");
		stringBuilder.AppendLine("Meta Quest help: " + HelpUrl);
		stringBuilder.AppendLine("Factory reset: " + FactoryUrl);
		stringBuilder.AppendLine("Software update tool: " + UpdateToolUrl);
		stringBuilder.AppendLine("Update tool help: " + UpdateInfoUrl);
		stringBuilder.AppendLine("PTC help: " + PtcUrl);
		stringBuilder.AppendLine("Android Verified Boot: " + RollbackDocsUrl);
		stringBuilder.AppendLine("ADB help: " + AdbUrl);
		stringBuilder.AppendLine("Device setup: " + DeviceUrl);
		stringBuilder.AppendLine("Oculus ADB drivers: " + DriversUrl);
		stringBuilder.AppendLine("Android device help: " + AndroidUrl);
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("WHAT THIS APP DOES NOT DO");
		stringBuilder.AppendLine("No root execution, no downgrade, no flash, no bootloader unlock, no data erase, no compatibility bypass, no recovery guarantee.");
		return stringBuilder.ToString();
	}
}
