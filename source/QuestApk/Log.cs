using System;
using System.IO;
using System.Linq;

namespace QuestApk;

internal static class Log
{
	private static string File_ => Path.Combine(Adb.DataDir, "log.txt");

	public static void Write(string text)
	{
		try
		{
			Directory.CreateDirectory(Adb.DataDir);
			if (File.Exists(File_) && new FileInfo(File_).Length > 200000)
			{
				File.Delete(File_);
			}
			File.AppendAllText(File_, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + text.Replace("\r", " ").Replace("\n", " ") + Environment.NewLine);
		}
		catch (Exception)
		{
		}
	}

	public static string[] Tail(int n)
	{
		try
		{
			string[] array = File.ReadAllLines(File_);
			return array.Skip(Math.Max(0, array.Length - n)).ToArray();
		}
		catch (Exception)
		{
			return new string[0];
		}
	}
}
