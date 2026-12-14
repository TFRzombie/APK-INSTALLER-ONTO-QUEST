using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace QuestApk;

internal static class History
{
	private static string Store => Path.Combine(Adb.DataDir, "history.txt");

	public static List<string> Load()
	{
		try
		{
			return (from l in File.ReadAllLines(Store, Encoding.UTF8)
				where l.Length > 0
				select l).ToList();
		}
		catch (Exception)
		{
			return new List<string>();
		}
	}

	public static void Add(string apk)
	{
		try
		{
			List<string> list = Load();
			list.RemoveAll((string p) => string.Equals(p, apk, StringComparison.OrdinalIgnoreCase));
			list.Insert(0, apk);
			Directory.CreateDirectory(Adb.DataDir);
			File.WriteAllLines(Store, list.Take(10).ToArray(), Encoding.UTF8);
		}
		catch (Exception)
		{
		}
	}
}
