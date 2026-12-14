using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace QuestApk;

internal static class Adb
{
	public static string Path;

	private static readonly object Gate = new object();

	private static readonly List<Process> Running = new List<Process>();

	private static readonly Dictionary<string, string> Makers = new Dictionary<string, string>();

	public static string DataDir => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuestApkInstaller");

	public static string Find()
	{
		List<string> list = new List<string>();
		string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
		string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
		list.Add(System.IO.Path.Combine(baseDirectory, "adb.exe"));
		list.Add(System.IO.Path.Combine(baseDirectory, "platform-tools", "adb.exe"));
		list.Add(System.IO.Path.Combine(DataDir, "platform-tools", "adb.exe"));
		list.Add(System.IO.Path.Combine(folderPath, "Android", "Sdk", "platform-tools", "adb.exe"));
		string[] array = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(new[] { System.IO.Path.PathSeparator }, StringSplitOptions.None);
		foreach (string text in array)
		{
			try
			{
				if (text.Length > 0)
				{
					list.Add(System.IO.Path.Combine(text.Trim('"'), "adb.exe"));
				}
			}
			catch (ArgumentException)
			{
			}
		}
		return list.FirstOrDefault(File.Exists);
	}

	public static Result Run(string args, int timeoutMs)
	{
		StringBuilder sb = new StringBuilder();
		Process process = new Process();
		process.StartInfo = new ProcessStartInfo(Path, args)
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		};
		ManualResetEvent outDone = new ManualResetEvent(initialState: false);
		ManualResetEvent errDone = new ManualResetEvent(initialState: false);
		process.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
		{
			if (e.Data == null)
			{
				outDone.Set();
				return;
			}
			lock (sb)
			{
				sb.AppendLine(e.Data);
			}
		};
		process.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
		{
			if (e.Data == null)
			{
				errDone.Set();
				return;
			}
			lock (sb)
			{
				sb.AppendLine(e.Data);
			}
		};
		try
		{
			process.Start();
			lock (Gate)
			{
				Running.Add(process);
			}
			process.BeginOutputReadLine();
			process.BeginErrorReadLine();
			if (!process.WaitForExit(timeoutMs))
			{
				try
				{
					process.Kill();
				}
				catch (Exception)
				{
				}
				Result result = new Result();
				result.Code = -1;
				result.Out = "Timed out";
				return result;
			}
			outDone.WaitOne(1000);
			errDone.WaitOne(1000);
			lock (sb)
			{
				Result result = new Result();
				result.Code = process.ExitCode;
				result.Out = sb.ToString();
				return result;
			}
		}
		catch (Exception ex2)
		{
			Result result = new Result();
			result.Code = -1;
			result.Out = ex2.Message;
			return result;
		}
		finally
		{
			lock (Gate)
			{
				Running.Remove(process);
			}
		}
	}

	// Screenshots are PNG bytes, not text lines, so they get their own runner.
	public static byte[] RunBytes(string args, int timeoutMs)
	{
		try
		{
			Process process = new Process();
			process.StartInfo = new ProcessStartInfo(Path, args)
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			};
			MemoryStream memoryStream = new MemoryStream();
			process.Start();
			Thread thread = new Thread((ThreadStart)delegate
			{
				try
				{
					process.StandardOutput.BaseStream.CopyTo(memoryStream);
				}
				catch (Exception)
				{
				}
			});
			thread.IsBackground = true;
			thread.Start();
			Thread thread2 = new Thread((ThreadStart)delegate
			{
				try
				{
					process.StandardError.ReadToEnd();
				}
				catch (Exception)
				{
				}
			});
			thread2.IsBackground = true;
			thread2.Start();
			if (!process.WaitForExit(timeoutMs))
			{
				try
				{
					process.Kill();
				}
				catch (Exception)
				{
				}
				return null;
			}
			thread.Join(2000);
			return memoryStream.ToArray();
		}
		catch (Exception)
		{
			return null;
		}
	}

	public static void KillAll()
	{
		lock (Gate)
		{
			foreach (Process item in Running)
			{
				try
				{
					item.Kill();
				}
				catch (Exception)
				{
				}
			}
		}
	}

	public static Dictionary<string, string> UsbQuests()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			ReadUsb(dictionary);
		}
		catch (Exception)
		{
		}
		return dictionary;
	}

	private static void ReadUsb(Dictionary<string, string> found)
	{
		using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT DeviceID, Name FROM Win32_PnPEntity WHERE DeviceID LIKE 'USB\\\\VID_2833%'");
		foreach (ManagementObject item in managementObjectSearcher.Get())
		{
			string text = (item["DeviceID"] as string) ?? string.Empty;
			string text2 = (item["Name"] as string) ?? string.Empty;
			string text3 = text.Substring(text.LastIndexOf('\\') + 1);
			if (!text.Contains("&MI_") && !text3.Contains("&") && !Regex.IsMatch(text2, "Rift|Sensor|Hub|Audio|Camera", RegexOptions.IgnoreCase))
			{
				found[text3] = ((text2.IndexOf("Quest", StringComparison.OrdinalIgnoreCase) < 0) ? "Quest headset" : text2);
			}
		}
	}

	public static List<Headset> Scan()
	{
		Dictionary<string, string> dictionary = UsbQuests();
		List<Headset> list = new List<Headset>();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (Path != null)
		{
			Result result = Run("devices -l", 15000);
			string[] array = result.Out.Split(new[] { '\n' }, StringSplitOptions.None);
			foreach (string text in array)
			{
				Match match = Regex.Match(text.Trim(), "^(\\S+)\\s+(device|unauthorized|offline|authorizing|no permissions)\\b(.*)$");
				if (!match.Success)
				{
					continue;
				}
				string value = match.Groups[1].Value;
				string value2 = match.Groups[2].Value;
				hashSet.Add(value);
				Match match2 = Regex.Match(match.Groups[3].Value, "model:(\\S+)");
				string text2 = ((!match2.Success) ? string.Empty : match2.Groups[1].Value.Replace('_', ' '));
				bool flag = dictionary.ContainsKey(value) || text2.IndexOf("Quest", StringComparison.OrdinalIgnoreCase) >= 0;
				if (value2 == "device")
				{
					if (flag || IsMeta(value))
					{
						list.Add(new Headset
						{
							Serial = value,
							Name = ((text2.Length <= 0) ? "Quest headset" : text2),
							State = State.Ready
						});
					}
				}
				else
				{
					list.Add(new Headset
					{
						Serial = value,
						Name = ((!flag) ? "Unidentified device (possibly a headset)" : "Quest headset"),
						State = ((!(value2 == "unauthorized") && !(value2 == "authorizing")) ? State.Offline : State.Unauthorized)
					});
				}
			}
		}
		foreach (KeyValuePair<string, string> item in dictionary)
		{
			if (!hashSet.Contains(item.Key))
			{
				list.Add(new Headset
				{
					Serial = item.Key,
					Name = item.Value,
					State = State.NeedsDevMode
				});
			}
		}
		return (from h in list
			orderby h.State, h.Serial
			select h).ToList();
	}

	private static bool IsMeta(string serial)
	{
		if (!Makers.TryGetValue(serial, out var value))
		{
			Result result = Run("-s \"" + serial + "\" shell getprop ro.product.manufacturer", 5000);
			if (result.Code != 0)
			{
				return false;
			}
			value = (Makers[serial] = result.Out.Trim());
		}
		return Regex.IsMatch(value, "Oculus|Meta", RegexOptions.IgnoreCase);
	}

	public static string Explain(string output)
	{
		if (output.Contains("COPY_FAILED"))
		{
			return "Could not copy the file to the headset. Check the cable and free space.";
		}
		if (output.Contains("NOT_CONNECTED"))
		{
			return "Headset disconnected. Reconnect the cable and try again.";
		}
		if (output.Contains("INSTALL_FAILED_UPDATE_INCOMPATIBLE"))
		{
			return "A copy signed with a different key is already installed. Uninstall it on the headset first (this erases its save data).";
		}
		if (output.Contains("INSTALL_FAILED_VERSION_DOWNGRADE"))
		{
			return "A newer version is already installed. Uninstall it on the headset first (this erases its save data).";
		}
		if (output.Contains("INSTALL_FAILED_INSUFFICIENT_STORAGE"))
		{
			return "Not enough storage on the headset.";
		}
		if (output.Contains("INSTALL_FAILED_NO_MATCHING_ABIS"))
		{
			return "This APK is not built for the Quest's processor (needs arm64).";
		}
		if (output.Contains("INSTALL_PARSE_FAILED") || output.Contains("INSTALL_FAILED_INVALID_APK"))
		{
			return "The APK file is damaged or not a valid app.";
		}
		if (output.Contains("INSTALL_FAILED_OLDER_SDK"))
		{
			return "This app needs a newer headset software version.";
		}
		if (output.Contains("not found") || output.Contains("offline"))
		{
			return "Headset disconnected. Reconnect the cable and try again.";
		}
		Match match = Regex.Match(output, "INSTALL_[A-Z_]+");
		if (match.Success)
		{
			return match.Value;
		}
		string[] array = output.Trim().Split(new[] { '\n' }, StringSplitOptions.None);
		return array[array.Length - 1].Trim();
	}
}
