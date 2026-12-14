using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace QuestApk;

internal static class Terminal
{
	private static string Safe(string s)
	{
		return Regex.Replace(s, "[^A-Za-z0-9 ._:\\-]", string.Empty);
	}

	// Start the batch by full path. A relative name fails when Windows is told
	// not to search the current folder for programs.
	public static string Command(string path)
	{
		return "/d /s /c \"\"" + path + "\"\"";
	}

	public static string Script(List<Headset> targets, string appName, string url)
	{
		StringBuilder b = new StringBuilder();
		Action<string> L = delegate(string line)
		{
			b.Append(line).Append("\r\n");
		};
		Action<string> action = delegate(string text)
		{
			L("echo " + text);
		};
		string label = Safe((appName == null) ? "app" : appName);
		bool download = !string.IsNullOrEmpty(url);
		L("@echo off");
		L("title Quest APK Installer - Terminal");
		L("color 0C");
		L("cd /d \"%WORK%\"");
		L("echo.");
		action("  ###   #   #  #####   ####  #####");
		action(" #   #  #   #  #      #        #");
		action(" #   #  #   #  ####    ###     #");
		action(" #  ##  #   #  #          #    #");
		action("  ####   ###   #####  ####     #");
		L("echo.");
		action("============================================================");
		// No bare & here: cmd would run the word after it as a second command.
		action("   QUEST//INSTALLER   LIVE " + (download ? "DOWNLOAD AND INSTALL" : "INSTALL"));
		action("   INSTALLING: " + label);
		action("============================================================");
		L("echo.");
		action("This window shows every step. Do not close it.");
		if (download)
		{
			L("echo.");
			action("------------------------------------------------------------");
			action("  DOWNLOAD");
			action("------------------------------------------------------------");
			action("The app downloads first. Percent, speed and time left are below.");
			action("$ curl -L --fail -o \"%APK%\" \"%URL%\"");
			L("\"%CURL%\" -L --fail --retry 2 --retry-delay 2 --connect-timeout 20 --max-time 900 -A \"" + AppInfo.UserAgent + "\" -o \"%APK%\" \"%URL%\"");
			L("if errorlevel 1 (echo DOWNLOAD_FAILED> download.failed & goto downloadfail)");
			action("Download finished. Checking the file...");
			L("echo done> download.done");
			L("set /a qai=0");
			L(":waitcheck");
			L("if exist go.txt goto checked");
			L("if exist stop.txt goto notapk");
			L("set /a qai+=1");
			L("if %qai% GEQ 120 goto notapk");
			L("ping -n 2 127.0.0.1 >nul");
			L("goto waitcheck");
			L(":checked");
			action("The file is checked. Installing...");
		}
		L("echo.");
		action("$ adb version");
		L("\"%ADB%\" version");
		L("echo.");
		action("$ adb devices -l");
		L("\"%ADB%\" devices -l");
		action("$ dir \"%APK%\"");
		L("for %%F in (\"%APK%\") do echo    %%~nxF   %%~zF bytes");
		for (int i = 0; i < targets.Count; i++)
		{
			string text2 = "\"" + Safe(targets[i].Serial) + "\"";
			string text3 = "\"%ADB%\" -s " + text2 + " ";
			string text4 = "$ adb -s " + Safe(targets[i].Serial) + " ";
			string text5 = "\"" + i + ".txt\"";
			L("echo.");
			action("------------------------------------------------------------");
			action("  HEADSET " + (i + 1) + " of " + targets.Count + ":  " + Safe(targets[i].Name) + "  [" + Safe(targets[i].Serial) + "]");
			action("------------------------------------------------------------");
			L("echo start> \"" + i + ".start\"");
			action("[1/6] Checking the headset");
			action(text4 + "get-state");
			L(text3 + "get-state");
			L("if errorlevel 1 (echo NOT_CONNECTED> " + text5 + "& goto done" + i + ")");
			action("[2/6] Reading headset info");
			action(text4 + "shell getprop ro.product.model");
			L(text3 + "shell getprop ro.product.model");
			action(text4 + "shell getprop ro.build.version.release");
			L(text3 + "shell getprop ro.build.version.release");
			action(text4 + "shell df -h /data");
			L(text3 + "shell df -h /data");
			action("[3/6] Copying the app. This is the slow part.");
			action(text4 + "push -p \"%APK%\" /data/local/tmp/quest_installer.apk");
			L(text3 + "push -p \"%APK%\" /data/local/tmp/quest_installer.apk");
			L("if errorlevel 1 (echo COPY_FAILED> " + text5 + "& goto done" + i + ")");
			action(text4 + "shell ls -l /data/local/tmp/quest_installer.apk");
			L(text3 + "shell ls -l /data/local/tmp/quest_installer.apk");
			action("[4/6] Installing the app. This can take a minute.");
			action(text4 + "shell pm install -r -g /data/local/tmp/quest_installer.apk");
			L(text3 + "shell pm install -r -g /data/local/tmp/quest_installer.apk > " + text5 + " 2>&1");
			L("type " + text5);
			action("[5/6] Cleaning up");
			action(text4 + "shell rm -f /data/local/tmp/quest_installer.apk");
			L(text3 + "shell rm -f /data/local/tmp/quest_installer.apk");
			action("[6/6] Apps on this headset (for reference)");
			action(text4 + "shell pm list packages -3");
			L(text3 + "shell pm list packages -3");
			L(":done" + i);
			L("echo done> \"" + i + ".done\"");
		}
		L("echo.");
		action("============================================================");
		action("   FINISHED");
		action("   Look above for each headset's result. Press Done in the installer window.");
		action("   This window closes in 10 seconds. You can close it now.");
		action("============================================================");
		L("ping -n 11 127.0.0.1 >nul");
		L("exit");
		if (download)
		{
			L(":downloadfail");
			L("echo.");
			action("============================================================");
			action("   DOWNLOAD FAILED");
			action("   The file did not download. Check the internet and try again.");
			action("   Press Done in the installer window, then press INSTALL again.");
			action("   This window closes in 10 seconds. You can close it now.");
			action("============================================================");
			L("ping -n 11 127.0.0.1 >nul");
			L("exit");
			L(":notapk");
			L("echo.");
			action("============================================================");
			action("   NO APK FILE");
			action("   The download is not an app file. Go back to the installer window.");
			action("   Press OPEN PAGE for this app.");
			action("   This window closes in 10 seconds. You can close it now.");
			action("============================================================");
			L("ping -n 11 127.0.0.1 >nul");
			L("exit");
		}
		return b.ToString();
	}
}
