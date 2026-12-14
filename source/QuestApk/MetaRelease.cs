using System;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace QuestApk;

internal sealed class MetaReleaseInfo
{
	public string Version = string.Empty;

	public string Date = string.Empty;

	public string Checked = string.Empty;

	public string Error = string.Empty;

	public bool Ok => Version.Length > 0;
}

// Reads Meta's public release note page. Meta publishes a software version and a
// date there, not the incremental firmware build. The app must not invent a
// build comparison from a version name.
internal static class MetaRelease
{
	public const string Url = "https://www.meta.com/help/quest/articles/whats-new/release-notes/";

	private static MetaReleaseInfo data;

	public static string CachePath => Path.Combine(Adb.DataDir, "meta-release.json");

	public static MetaReleaseInfo Get()
	{
		if (data == null)
		{
			data = Load();
		}
		return data;
	}

	public static void RefreshIfOld(int hours)
	{
		try
		{
			MetaReleaseInfo releaseInfo = Get();
			DateTime result;
			if (DateTime.TryParse(releaseInfo.Checked, out result) && (DateTime.UtcNow - result.ToUniversalTime()).TotalHours < (double)hours)
			{
				return;
			}
			Refresh();
		}
		catch (Exception)
		{
		}
	}

	public static void Refresh()
	{
		MetaReleaseInfo releaseInfo = new MetaReleaseInfo();
					try
			{
				ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
				HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(Url);
			httpWebRequest.UserAgent = AppInfo.UserAgent;
			httpWebRequest.Timeout = 20000;
			httpWebRequest.ReadWriteTimeout = 20000;
			httpWebRequest.AllowAutoRedirect = true;
			using (HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse())
			using (StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream()))
			{
				string html = streamReader.ReadToEnd();
				releaseInfo = Parse(html);
			}
		}
		catch (Exception ex)
		{
			releaseInfo.Error = "The official Meta release page did not answer: " + ex.Message;
		}
		releaseInfo.Checked = DateTime.UtcNow.ToString("u");
		if (!releaseInfo.Ok)
		{
			MetaReleaseInfo old = Get();
			if (old.Ok)
			{
				releaseInfo.Version = old.Version;
				releaseInfo.Date = old.Date;
				releaseInfo.Error = "The check failed; the last saved release note is shown. " + releaseInfo.Error;
			}
		}
		data = releaseInfo;
		Save(releaseInfo);
	}

	// The page names the newest release in its heading and meta description, for
	// example "Week of November 9, 2026 Meta Quest version v2.10 release notes".
	public static MetaReleaseInfo Parse(string html)
	{
		MetaReleaseInfo releaseInfo = new MetaReleaseInfo();
		if (string.IsNullOrWhiteSpace(html))
		{
			releaseInfo.Error = "The official Meta release page did not answer.";
			return releaseInfo;
		}
		Match match = Regex.Match(html, "Week of\\s+([A-Za-z]+\\s+[0-9]{1,2},\\s+[0-9]{4})\\s+Meta Quest\\s+(?:build|version)\\s+(v?[0-9][0-9.]*)\\s+release notes", RegexOptions.IgnoreCase);
		if (!match.Success)
		{
			releaseInfo.Error = "The official page did not name a release version.";
			return releaseInfo;
		}
		releaseInfo.Date = match.Groups[1].Value.Trim();
		releaseInfo.Version = match.Groups[2].Value.Trim();
		if (!releaseInfo.Version.StartsWith("v", StringComparison.OrdinalIgnoreCase))
		{
			releaseInfo.Version = "v" + releaseInfo.Version;
		}
		return releaseInfo;
	}

	public static string Text()
	{
		MetaReleaseInfo releaseInfo = Get();
		string text = "META PUBLIC RELEASE\n";
		if (releaseInfo.Ok)
		{
			text = text + "Newest official release note: " + releaseInfo.Version + " (week of " + releaseInfo.Date + ").\n";
		}
		else
		{
			text += "Newest official release note: not read.\n";
		}
		text += "Exact public build: NOT PUBLISHED by Meta. The app will not guess an incremental build.\n";
		text += "A version name does not give an installable build number. Community metadata is shown separately and is not used for installation.\n";
		if (releaseInfo.Checked.Length > 0)
		{
			text = text + "Checked: " + releaseInfo.Checked + ".\n";
		}
		if (releaseInfo.Error.Length > 0)
		{
			text = text + "Problem: " + releaseInfo.Error + "\n";
		}
		return text;
	}

	private static MetaReleaseInfo Load()
	{
		try
		{
			if (!File.Exists(CachePath))
			{
				return new MetaReleaseInfo();
			}
			MetaCache metaCache = new JavaScriptSerializer().Deserialize<MetaCache>(File.ReadAllText(CachePath));
			if (metaCache == null)
			{
				return new MetaReleaseInfo();
			}
			return new MetaReleaseInfo
			{
				Version = (metaCache.Version ?? string.Empty),
				Date = (metaCache.Date ?? string.Empty),
				Checked = (metaCache.Checked ?? string.Empty),
				Error = (metaCache.Error ?? string.Empty)
			};
		}
		catch (Exception)
		{
			return new MetaReleaseInfo();
		}
	}

	private static void Save(MetaReleaseInfo releaseInfo)
	{
		try
		{
			Directory.CreateDirectory(Adb.DataDir);
			string contents = new JavaScriptSerializer().Serialize(new MetaCache
			{
				Version = releaseInfo.Version,
				Date = releaseInfo.Date,
				Checked = releaseInfo.Checked,
				Error = releaseInfo.Error
			});
			string text = CachePath + ".part";
			File.WriteAllText(text, contents);
			if (File.Exists(CachePath))
			{
				File.Delete(CachePath);
			}
			File.Move(text, CachePath);
		}
		catch (Exception)
		{
		}
	}

	private sealed class MetaCache
	{
		public string Version { get; set; } = string.Empty;

		public string Date { get; set; } = string.Empty;

		public string Checked { get; set; } = string.Empty;

		public string Error { get; set; } = string.Empty;
	}
}
