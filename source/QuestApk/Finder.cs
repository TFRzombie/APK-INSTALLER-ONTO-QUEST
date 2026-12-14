using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace QuestApk;

internal static class Finder
{
	private static readonly HashSet<string> Skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"AppData", "Windows", "Program Files", "Program Files (x86)", "ProgramData", "$Recycle.Bin", "System Volume Information", "node_modules", "Library", "Temp",
		"obj", "intermediates", ".gradle", ".git"
	};

	public static Found Newest()
	{
		Dictionary<string, int> seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, DateTime> dictionary = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
		Stopwatch stopwatch = Stopwatch.StartNew();
		string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
		foreach (string item in History.Load())
		{
			try
			{
				string directoryName = Path.GetDirectoryName(item);
				Walk(directoryName, 3, seen, dictionary, stopwatch, 25000);
				string directoryName2 = Path.GetDirectoryName(directoryName);
				if (directoryName2 != null && Path.GetDirectoryName(directoryName2) != null && !string.Equals(directoryName2, folderPath, StringComparison.OrdinalIgnoreCase))
				{
					Walk(directoryName2, 2, seen, dictionary, stopwatch, 25000);
				}
			}
			catch (Exception)
			{
			}
		}
		Walk(Path.Combine(folderPath, "Downloads"), 3, seen, dictionary, stopwatch, 25000);
		Walk(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), 3, seen, dictionary, stopwatch, 25000);
		Walk(Environment.GetFolderPath(Environment.SpecialFolder.Personal), 5, seen, dictionary, stopwatch, 25000);
		if (dictionary.Count == 0)
		{
			stopwatch.Restart();
			Walk(folderPath, 6, seen, dictionary, stopwatch, 20000);
			try
			{
				string pathRoot = Path.GetPathRoot(Environment.SystemDirectory);
				DriveInfo[] drives = DriveInfo.GetDrives();
				foreach (DriveInfo driveInfo in drives)
				{
					if (driveInfo.DriveType == DriveType.Fixed && driveInfo.IsReady && !string.Equals(driveInfo.Name, pathRoot, StringComparison.OrdinalIgnoreCase) && Environment.OSVersion.Platform == PlatformID.Win32NT)
					{
						Walk(driveInfo.Name, 5, seen, dictionary, stopwatch, 40000);
					}
				}
			}
			catch (Exception)
			{
			}
		}
		if (dictionary.Count == 0)
		{
			return null;
		}
		KeyValuePair<string, DateTime> keyValuePair = dictionary.OrderByDescending((KeyValuePair<string, DateTime> f) => f.Value).First();
		Found found = new Found();
		found.Path = keyValuePair.Key;
		found.When = keyValuePair.Value;
		found.Total = dictionary.Count;
		return found;
	}

	private static void Walk(string dir, int depth, Dictionary<string, int> seen, Dictionary<string, DateTime> files, Stopwatch clock, int limitMs)
	{
		if (string.IsNullOrEmpty(dir) || clock.ElapsedMilliseconds > limitMs || (seen.TryGetValue(dir, out var value) && value >= depth))
		{
			return;
		}
		seen[dir] = depth;
		try
		{
			DirectoryInfo directoryInfo = new DirectoryInfo(dir);
			if (!directoryInfo.Exists)
			{
				return;
			}
			FileInfo[] files2 = directoryInfo.GetFiles();
			foreach (FileInfo fileInfo in files2)
			{
				if (fileInfo.Name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
				{
					files[fileInfo.FullName] = ((!(fileInfo.CreationTime > fileInfo.LastWriteTime)) ? fileInfo.LastWriteTime : fileInfo.CreationTime);
				}
			}
			if (depth <= 0)
			{
				return;
			}
			DirectoryInfo[] directories = directoryInfo.GetDirectories();
			foreach (DirectoryInfo directoryInfo2 in directories)
			{
				if (!Skip.Contains(directoryInfo2.Name) && (directoryInfo2.Attributes & (FileAttributes.System | FileAttributes.ReparsePoint)) == 0)
				{
					Walk(directoryInfo2.FullName, depth - 1, seen, files, clock, limitMs);
				}
			}
		}
		catch (Exception)
		{
		}
	}
}
