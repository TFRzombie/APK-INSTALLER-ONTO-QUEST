using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace QuestApk;

internal static class Store
{
	// The SideQuest app for the headset, from the SideQuest catalog. The file
	// link changes with each release, so the app reads the detail answer before
	// an install. The package check keeps a changed listing from installing a
	// different app.
	public const int SideQuestId = 9473;

	public const string SideQuestPackage = "quest.side.vr";

	internal sealed class App
	{
		public int Id;

		public string Name = string.Empty;

		public string Author = string.Empty;

		public string Summary = string.Empty;

		public string License = string.Empty;

		public long Downloads;

		public string Url = string.Empty;

		public string ApkUrl = string.Empty;

		public string Package = string.Empty;

		public string Version = string.Empty;
	}

	private static readonly JavaScriptSerializer Json = new JavaScriptSerializer
	{
		MaxJsonLength = 10000000
	};

	public static App SideQuest()
	{
		return new App
		{
			Id = SideQuestId,
			Name = "SideQuest",
			Author = "SideQuest",
			Summary = "The SideQuest store, in your headset.",
			License = "FREE",
			Url = "https://sidequestvr.com/app/" + SideQuestId
		};
	}

	// A SideQuest app is ready to install only when the detail answer has one
	// APK file and the package is the SideQuest VR app.
	public static bool IsSideQuestDetail(string json)
	{
		return PackageFromDetail(json).Equals(SideQuestPackage, StringComparison.OrdinalIgnoreCase) && ApkFromDetail(json).Length > 0;
	}

	public static List<App> Search(string query, int limit)
	{
		string url = "https://api.sidequestvr.com/v2/apps?limit=" + limit;
		if (query.Length > 0)
		{
			url = url + "&search=" + Uri.EscapeDataString(query);
		}
		string input = Get(url);
		List<Dictionary<string, object>> list = Json.Deserialize<List<Dictionary<string, object>>>(input);
		List<App> apps = new List<App>();
		foreach (Dictionary<string, object> item in list)
		{
			// WebXR pages have no APK, and phone-only apps do not run on the headset.
			if (Value(item, "is_webxr") == "True" || Value(item, "supports_quest") != "True")
			{
				continue;
			}
			App app = new App
			{
				Name = Value(item, "name"),
				Author = Value(item, "user_name"),
				Summary = Value(item, "summary"),
				License = Value(item, "license")
			};
			int.TryParse(Value(item, "apps_id"), out app.Id);
			app.Url = "https://sidequestvr.com/app/" + Value(item, "apps_id");
			long.TryParse(Value(item, "downloads"), out app.Downloads);
			apps.Add(app);
		}
		return apps;
	}

	// The list answer has no file link. The detail answer has the links, and a
	// SideQuest-hosted app has one with the provider APK. That link is the file
	// the app can download and install.
	public static string Detail(int id)
	{
		return Get("https://api.sidequestvr.com/v2/apps/" + id);
	}

	// Returns the single direct APK link, or an empty string when the app has no
	// file link the app can install by itself. A link that needs a browser, a
	// paid checkout, a login, an OBB or several parts returns empty.
	public static string ApkFromDetail(string json)
	{
		if (json == null || json.Length == 0)
		{
			return string.Empty;
		}
		Dictionary<string, object> detail;
		try
		{
			detail = Json.Deserialize<Dictionary<string, object>>(json);
		}
		catch (Exception)
		{
			return string.Empty;
		}
		// JavaScriptSerializer turns a JSON array into an ArrayList. Accept any
		// list, so the parser does not depend on that detail.
		if (detail == null || !detail.TryGetValue("urls", out object raw) || raw == null || raw is string || !(raw is IEnumerable urls))
		{
			return string.Empty;
		}
		string apk = string.Empty;
		int apkFiles = 0;
		bool extra = false;
		foreach (object item in urls)
		{
			if (!(item is Dictionary<string, object> link))
			{
				continue;
			}
			string provider = Value(link, "provider");
			// An OBB is a data file that goes with the APK. The app can install
			// an APK only, so an APK with an OBB must stay on the app page.
			if (provider.Equals("OBB", StringComparison.OrdinalIgnoreCase))
			{
				extra = true;
				continue;
			}
			bool isApk = provider.Equals("APK", StringComparison.OrdinalIgnoreCase) || (provider.Equals("Github Release", StringComparison.OrdinalIgnoreCase) && Value(link, "extn").Equals("apk", StringComparison.OrdinalIgnoreCase));
			if (!isApk)
			{
				continue;
			}
			if (Value(link, "is_multi_url").Equals("True", StringComparison.OrdinalIgnoreCase))
			{
				extra = true;
				continue;
			}
			List<string> parts = Links(Value(link, "link_url"));
			// Several files in one APK entry are split APKs or extra parts. One
			// install command cannot put them together, so the page is the safe path.
			if (parts.Count != 1)
			{
				extra = true;
				continue;
			}
			string direct = Direct(parts[0]);
			if (direct.Length == 0)
			{
				// An unusable file entry (a release page, a plain http link) is not
				// an APK. Do not let another entry hide it.
				extra = true;
				continue;
			}
			apkFiles++;
			apk = direct;
		}
		return ((apkFiles == 1 && !extra) ? apk : string.Empty);
	}

	public static string PackageFromDetail(string json)
	{
		return FieldFromDetail(json, "packagename");
	}

	public static string VersionFromDetail(string json)
	{
		return FieldFromDetail(json, "versionname");
	}

	private static string FieldFromDetail(string json, string key)
	{
		if (json == null || json.Length == 0)
		{
			return string.Empty;
		}
		try
		{
			Dictionary<string, object> detail = Json.Deserialize<Dictionary<string, object>>(json);
			return Value(detail, key);
		}
		catch (Exception)
		{
			return string.Empty;
		}
	}

	private static string Get(string url)
	{
		// A fixed timeout keeps a bad Wi-Fi link from hiding the panel behind a spinner.
		HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
		request.UserAgent = AppInfo.UserAgent;
		request.Timeout = 15000;
		request.ReadWriteTimeout = 15000;
		string text;
		using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
		using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
		{
			text = reader.ReadToEnd();
		}
		return text;
	}

	private static List<string> Links(string link)
	{
		List<string> parts = new List<string>();
		link = (link ?? string.Empty).Trim();
		if (link.StartsWith("{", StringComparison.Ordinal))
		{
			try
			{
				Dictionary<string, object> map = Json.Deserialize<Dictionary<string, object>>(link);
				if (map != null)
				{
					foreach (KeyValuePair<string, object> item in map)
					{
						string value = ((item.Value == null) ? string.Empty : item.Value.ToString()).Trim();
						if (value.Length > 0)
						{
							parts.Add(value);
						}
					}
				}
			}
			catch (Exception)
			{
				return parts;
			}
		}
		else if (link.Length > 0)
		{
			parts.Add(link);
		}
		return parts;
	}

	private static string Direct(string url)
	{
		if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
		{
			return string.Empty;
		}
		try
		{
			Uri uri = new Uri(url);
			// A release page is not a file. The path must name an APK.
			if (!uri.AbsolutePath.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
			{
				return string.Empty;
			}
			if (uri.Host.EndsWith("dropbox.com", StringComparison.OrdinalIgnoreCase) && uri.Query.Contains("dl=0"))
			{
				// The Dropbox preview page is HTML. dl=1 sends the file.
				url = url.Replace("dl=0", "dl=1");
			}
		}
		catch (Exception)
		{
			return string.Empty;
		}
		return url;
	}

	private static string Value(Dictionary<string, object> row, string key)
	{
		if (row == null || !row.TryGetValue(key, out object value) || value == null)
		{
			return string.Empty;
		}
		if (value is bool)
		{
			return ((bool)value) ? "True" : "False";
		}
		return value.ToString();
	}
}
