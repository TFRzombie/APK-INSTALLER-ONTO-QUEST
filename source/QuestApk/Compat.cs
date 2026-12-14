using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace QuestApk;

// One build claim from one official page. A claim is "confirmed" unless the
// release is marked as a prerelease. No claim is guessed or filled in.
internal sealed class CompatClaim
{
	public string Model { get; set; } = string.Empty;

	public string Build { get; set; } = string.Empty;

	public string Method { get; set; } = string.Empty;

	public string Release { get; set; } = string.Empty;

	public string Url { get; set; } = string.Empty;

	public string Source { get; set; } = string.Empty;

	// The group that published the page. Two pages from one publisher are one view,
	// not independent proof.
	public string Publisher { get; set; } = string.Empty;

	public DateTime Published { get; set; }

	public bool Experimental { get; set; }
}

// The health of one page that the app reads. A failed page is shown as failed;
// it never adds support by being absent.
internal sealed class CompatSource
{
	public string Name { get; set; } = string.Empty;

	public string Url { get; set; } = string.Empty;

	public string Publisher { get; set; } = string.Empty;

	public string Kind { get; set; } = string.Empty;

	public bool Ok { get; set; }

	public string Release { get; set; } = string.Empty;

	public DateTime Published { get; set; }

	public DateTime Checked { get; set; }

	public int Claims { get; set; }

	public string Error { get; set; } = string.Empty;

	// The page is a dated snapshot older than the source window. It can describe
	// an old build, but it cannot confirm a new ceiling.
	public bool Outdated { get; set; }

	// The page did not answer, so the last saved claims from this source are used.
	public bool Cached { get; set; }
}

internal sealed class CompatData
{
	public int Version { get; set; } = 2;

	public List<CompatClaim> Claims { get; set; } = new List<CompatClaim>();

	public List<CompatSource> SourceList { get; set; } = new List<CompatSource>();

	// The moment this list was last confirmed against the live pages.
	public DateTime Verified { get; set; }

	// The last time a network refresh was tried, good or bad.
	public DateTime Attempt { get; set; }

	public string Origin { get; set; } = "built-in snapshot";

	public string Error { get; set; } = string.Empty;

	public string Latest { get; set; } = string.Empty;

	// Highest stable build per model in this list.
	public Dictionary<string, string> Ceilings { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	// A ceiling change found by the last refresh.
	public List<string> Changes { get; set; } = new List<string>();

	public string LastChange { get; set; } = string.Empty;

	public bool HasClaims => Claims != null && Claims.Count > 0;
}

internal sealed class CompatResult
{
	public string Status = "UNKNOWN";

	public bool Supported;

	public string Method = "none";

	public string Ceiling = "unknown";

	public string ClaimRelease = string.Empty;

	public string ClaimSource = string.Empty;

	public string ClaimUrl = string.Empty;

	public string ClaimDate = string.Empty;

	public string ClaimPublisher = string.Empty;

	public string Summary = string.Empty;

	public string Detail = string.Empty;

	public string NextStep = string.Empty;

	public bool Stale;

	public int Confirmations;

	public string ConfirmNote = string.Empty;

	internal void Mark(CompatClaim claim)
	{
		if (claim == null)
		{
			return;
		}
		ClaimRelease = claim.Release;
		ClaimSource = claim.Source;
		ClaimUrl = claim.Url;
		ClaimPublisher = claim.Publisher;
		ClaimDate = claim.Published.ToString("yyyy-MM-dd");
	}
}

// The live compatibility list. The app reads the official Singularity and Kugel
// release notes and the independent root guide, keeps the newest list that names
// supported builds, and saves it. An old list never claims support.
internal static class CompatDb
{
	public const int MaxAgeDays = 14;

	public const int RefreshAfterHours = 6;

	public const int OutdatedDays = 45;

	public const string SingularityUrl = "https://github.com/Lumince/singularity/releases";

	public const string KugelUrl = "https://github.com/Lumince/kugel/releases";

	public const string GuideUrl = "https://guides.mxr.lol/guides/root-guide/";

	private const string GuideMarkdownUrl = "https://guides.mxr.lol/root_guide_by_fwooffy.md";

	private const string SingularityApi = "https://api.github.com/repos/Lumince/singularity/releases?per_page=10";

	private const string KugelApi = "https://api.github.com/repos/Lumince/kugel/releases?per_page=10";

	private const string Lumince = "Lumince";

	private const string GuidePublisher = "guides.mxr.lol";

	private static readonly object Gate = new object();

	private static CompatData data;

	private static readonly Dictionary<string, string> Codes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		{ "2", "hollywood" },
		{ "pro", "seacliff" },
		{ "3", "eureka" },
		{ "3s", "panther" }
	};

	private static readonly Dictionary<string, string> ModelNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		{ "hollywood", "Quest 2" },
		{ "seacliff", "Quest Pro" },
		{ "eureka", "Quest 3" },
		{ "panther", "Quest 3S" }
	};

	// The last list checked by hand. A newer ceiling than this needs two
	// independent publishers before the app calls it SUPPORTED.
	private static readonly Dictionary<string, string> Baseline = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		{ "hollywood", "52371960014100150" },
		{ "seacliff", "51583910014400340" },
		{ "eureka", "52433670036000520" },
		{ "panther", "3814840024700610" }
	};

	public static string CachePath => Path.Combine(Adb.DataDir, "compat-cache.json");

	public static CompatData Get()
	{
		lock (Gate)
		{
			if (data == null)
			{
				data = Load();
			}
			return data;
		}
	}

	// Best effort. It runs on a background thread and never throws.
	public static void RefreshIfOld(int hours)
	{
		try
		{
			CompatData current = Get();
			if ((DateTime.UtcNow - current.Attempt).TotalHours < (double)hours)
			{
				return;
			}
			Refresh(force: false);
		}
		catch (Exception)
		{
		}
	}

	public static void Refresh(bool force)
	{
		lock (Gate)
		{
			CompatData current = data ?? (data = Load());
			if (!force && (DateTime.UtcNow - current.Attempt).TotalMinutes < 10.0)
			{
				return;
			}
			current.Attempt = DateTime.UtcNow;
			GetText(SingularityApi, out string text, out string error);
			GetText(KugelApi, out string text2, out string error2);
			GetText(GuideMarkdownUrl, out string text3, out string error3);
			if (text.Length == 0 && text2.Length == 0 && text3.Length == 0)
			{
				current.Error = "Could not reach any build source. " + Join(error, error2, error3);
				Save(current);
				return;
			}
			CompatData fresh = Parse(text, text2, text3, DateTime.UtcNow, out string error4);
			if (!fresh.HasClaims)
			{
				current.Error = "The live pages did not list any supported builds. " + error4 + " " + Join(error, error2, error3);
				Save(current);
				return;
			}
			if (fresh.SourceList.Any((CompatSource s) => !s.Ok))
			{
				// A page did not answer. Its saved claims stay in force and the list
				// keeps its old verification date. No ceiling change is reported,
				// because a failed fetch is not a change by a publisher.
				fresh = MergeFailed(fresh, current);
			}
			else
			{
				// Compare ceilings only when every source answered with a build list.
				// An answered page without a list is reported as NO BUILD LIST, not
				// as a project change.
				bool allListed = fresh.SourceList.All((CompatSource s) => s.Ok && s.Claims > 0);
				fresh.Changes = (allListed ? DetectChanges(fresh.Ceilings, current.Ceilings) : new List<string>());
				fresh.LastChange = ((fresh.Changes.Count > 0) ? (DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " - " + string.Join("; ", fresh.Changes.ToArray())) : current.LastChange);
			}
			fresh.Error = Join(error, error2, error3);
			data = fresh;
			Save(fresh);
		}
	}

	// Keeps the last saved claims for each source that did not answer. The caller
	// keeps the old verification date, so the 14 day stale rule still applies.
	internal static CompatData MergeFailed(CompatData fresh, CompatData previous)
	{
		if (previous == null)
		{
			return fresh;
		}
		foreach (CompatSource source in fresh.SourceList.Where((CompatSource s) => !s.Ok))
		{
			List<CompatClaim> list = previous.Claims.Where((CompatClaim c) => c.Source == source.Name).ToList();
			foreach (CompatClaim item in list)
			{
				if (!fresh.Claims.Any((CompatClaim c) => c.Source == item.Source && c.Model == item.Model && c.Build == item.Build && c.Release == item.Release))
				{
					fresh.Claims.Add(item);
				}
			}
			if (list.Count > 0)
			{
				source.Cached = true;
			}
		}
		fresh.Ceilings = CeilingsFromClaims(fresh.Claims);
		if (previous.Verified != DateTime.MinValue)
		{
			fresh.Verified = previous.Verified;
		}
		fresh.Changes = new List<string>();
		fresh.LastChange = previous.LastChange;
		fresh.Origin = "live sources with saved fallback";
		return fresh;
	}

	internal static CompatData Parse(string singularityJson, string kugelJson, string guideMarkdown, DateTime now, out string error)
	{
		error = string.Empty;
		CompatData compatData = new CompatData();
		compatData.Verified = now;
		compatData.Attempt = now;
		compatData.Origin = "live sources";
		List<CompatClaim> list = ParseRepo(singularityJson, "Singularity releases", Lumince, "Singularity", SingularityUrl, out string error2, out string release, out DateTime published, out bool answered);
		List<CompatClaim> list2 = ParseRepo(kugelJson, "Kugel releases", Lumince, "Kugel", KugelUrl, out string error3, out string release2, out DateTime published2, out bool answered2);
		List<CompatClaim> list3 = ParseGuide(guideMarkdown, out string error4, out DateTime snapshot);
		foreach (CompatClaim item in list.Concat(list2).Concat(list3))
		{
			if (!compatData.Claims.Any((CompatClaim c) => c.Model == item.Model && c.Build == item.Build && c.Method == item.Method && c.Release == item.Release && c.Source == item.Source))
			{
				compatData.Claims.Add(item);
			}
		}
		compatData.Ceilings = CeilingsFromClaims(compatData.Claims);
		compatData.SourceList.Add(Source("Singularity releases", SingularityUrl, Lumince, "release notes", list.Count, release, published, now, error2, answered));
		compatData.SourceList.Add(Source("Kugel releases", KugelUrl, Lumince, "release notes", list2.Count, release2, published2, now, error3, answered2));
		compatData.SourceList.Add(Source("Root guide", GuideUrl, GuidePublisher, "dated build table", list3.Count, ((snapshot == DateTime.MinValue) ? "snapshot" : ("snapshot " + snapshot.ToString("yyyy-MM-dd"))), snapshot, now, error4, answered: guideMarkdown.Length > 0));
		if (compatData.Claims.Count == 0)
		{
			error = "No page listed supported builds. " + Join(error2, error3, error4);
			return compatData;
		}
		compatData.Latest = ((release.Length > 0) ? release : ((release2.Length > 0) ? release2 : "unknown"));
		error = Join(error2, error3, error4);
		return compatData;
	}

	private static CompatSource Source(string name, string url, string publisher, string kind, int claims, string release, DateTime published, DateTime checkedAt, string error, bool answered)
	{
		return new CompatSource
		{
			Name = name,
			Url = url,
			Publisher = publisher,
			Kind = kind,
			Ok = answered,
			Release = release,
			Published = published,
			Checked = checkedAt,
			Claims = claims,
			Error = error,
			Outdated = answered && published != DateTime.MinValue && (checkedAt - published).TotalDays > (double)OutdatedDays,
			Cached = false
		};
	}

	// Only the newest release is read. If it has no build list, the source adds
	// no claims. An older release is never used as a fallback, because that would
	// hide a withdrawn or changed support list.
	private static List<CompatClaim> ParseRepo(string json, string sourceName, string publisher, string methodFallback, string url, out string error, out string release, out DateTime published, out bool answered)
	{
		error = string.Empty;
		release = string.Empty;
		published = DateTime.MinValue;
		answered = false;
		List<CompatClaim> list = new List<CompatClaim>();
		if (string.IsNullOrWhiteSpace(json))
		{
			error = sourceName + ": no answer.";
			return list;
		}
		List<ReleaseDto> list2;
		try
		{
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer
			{
				MaxJsonLength = 8388608
			};
			list2 = javaScriptSerializer.Deserialize<List<ReleaseDto>>(json);
		}
		catch (Exception ex)
		{
			error = sourceName + ": " + ex.Message;
			return list;
		}
		if (list2 == null || list2.Count == 0)
		{
			error = sourceName + ": no releases.";
			return list;
		}
		ReleaseDto releaseDto = list2.FirstOrDefault((ReleaseDto r) => r != null && !r.draft);
		if (releaseDto == null)
		{
			error = sourceName + ": no released version.";
			return list;
		}
		answered = true;
		release = releaseDto.tag_name;
		DateTime.TryParse(releaseDto.published_at, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out published);
		list = ParseBuilds(releaseDto.body, sourceName, publisher, methodFallback, releaseDto.html_url, releaseDto.tag_name, published, releaseDto.prerelease);
		if (list.Count == 0)
		{
			error = sourceName + ": the newest release (" + releaseDto.tag_name + ") does not list supported builds.";
		}
		return list;
	}

	// Reads the "Highest supported builds" block only. Each line must name a Quest
	// model and a full numeric build. A shortened or partial build is ignored.
	internal static List<CompatClaim> ParseBuilds(string body, string source, string publisher, string methodFallback, string releaseUrl, string tag, DateTime published, bool experimental)
	{
		List<CompatClaim> claims = new List<CompatClaim>();
		if (string.IsNullOrEmpty(body))
		{
			return claims;
		}
		int num = body.IndexOf("Highest supported builds", StringComparison.OrdinalIgnoreCase);
		if (num < 0)
		{
			return claims;
		}
		int startIndex = body.IndexOf('\n', num);
		if (startIndex < 0)
		{
			return claims;
		}
		string text = body.Substring(startIndex + 1);
		int num2 = text.IndexOf("\n##", StringComparison.Ordinal);
		if (num2 >= 0)
		{
			text = text.Substring(0, num2);
		}
		foreach (string item in text.Split('\n'))
		{
			string line = item.Replace("\r", string.Empty).Trim();
			if (line.Length == 0)
			{
				continue;
			}
			// Remove markup so "* **Quest 2: ...**" still reads as a plain line.
			line = line.Replace("*", string.Empty).Replace("`", string.Empty).Trim();
			int num3 = line.IndexOf(':');
			if (num3 <= 0)
			{
				continue;
			}
			string text2 = line.Substring(0, num3).Trim();
			string text3 = line.Substring(num3 + 1).Trim();
			if (!text2.StartsWith("Quest", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			string key = text2.Substring(5).Trim().ToLowerInvariant();
			if (!Codes.TryGetValue(key, out string value))
			{
				continue;
			}
			string[] array = text3.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
			if (array.Length == 0)
			{
				continue;
			}
			string build = array[0].TrimEnd('.', ',');
			if (!IsFullBuild(build))
			{
				continue;
			}
			// The repo name is the default method. A bracket in the note can name it.
			string text4 = methodFallback;
			int num4 = text3.IndexOf('(');
			int num5 = text3.LastIndexOf(')');
			if (num4 >= 0 && num5 > num4)
			{
				text4 = text3.Substring(num4 + 1, num5 - num4 - 1).Trim();
			}
			if (!claims.Any((CompatClaim c) => c.Model == value))
			{
				claims.Add(new CompatClaim
				{
					Model = value,
					Build = build,
					Method = text4,
					Release = tag,
					Url = releaseUrl,
					Source = source,
					Publisher = publisher,
					Published = published,
					Experimental = experimental
				});
			}
		}
		return claims;
	}

	// The independent guide keeps a dated table. Its rows are read as claims with
	// the guide date, so a newer release can still govern the model.
	internal static List<CompatClaim> ParseGuide(string markdown, out string error, out DateTime snapshot)
	{
		error = string.Empty;
		snapshot = DateTime.MinValue;
		List<CompatClaim> list = new List<CompatClaim>();
		if (string.IsNullOrWhiteSpace(markdown))
		{
			error = "Root guide: no answer.";
			return list;
		}
		Match match = Regex.Match(markdown, "checked on\\s+\\**([0-9]{1,2}\\s+[A-Za-z]{3,9}\\s+[0-9]{4})", RegexOptions.IgnoreCase);
		if (match.Success)
		{
			DateTime.TryParseExact(match.Groups[1].Value, new[] { "d MMM yyyy", "d MMMM yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out snapshot);
		}
		string release = ((snapshot == DateTime.MinValue) ? "guide" : ("guide " + snapshot.ToString("yyyy-MM-dd")));
		foreach (string item in markdown.Replace("\r", string.Empty).Split('\n'))
		{
			string line = item.Trim();
			Match match2 = Regex.Match(line, "^\\|\\s*Quest\\s*(2|Pro|3S|3)\\s*\\|[^|]*\\|\\s*`?(\\d{10,20})`?\\s*\\|", RegexOptions.IgnoreCase);
			if (!match2.Success)
			{
				continue;
			}
			string key = match2.Groups[1].Value.ToLowerInvariant();
			string build = match2.Groups[2].Value;
			if (!Codes.TryGetValue(key, out string value) || !IsFullBuild(build))
			{
				continue;
			}
			if (!list.Any((CompatClaim c) => c.Model == value))
			{
				list.Add(new CompatClaim
				{
					Model = value,
					Build = build,
					Method = "Singularity",
					Release = release,
					Url = GuideUrl,
					Source = "Root guide",
					Publisher = GuidePublisher,
					Published = snapshot,
					Experimental = false
				});
			}
		}
		if (list.Count == 0)
		{
			error = "Root guide: no build table found.";
		}
		else if (snapshot == DateTime.MinValue)
		{
			error = "Root guide: the checked date was not found. Its rows do not govern the ceiling.";
		}
		return list;
	}

	internal static Dictionary<string, string> CeilingsFromClaims(List<CompatClaim> claims)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (CompatClaim claim in claims.Where((CompatClaim c) => !c.Experimental && IsFullBuild(c.Build)))
		{
			string value = claim.Build;
			if (!dictionary.TryGetValue(claim.Model, out string value2) || CompareBuilds(value, value2) > 0)
			{
				dictionary[claim.Model] = value;
			}
		}
		return dictionary;
	}

	// A change is named in plain words and shown once. A new build or a removed
	// build is as important as a raised or lowered ceiling.
	internal static List<string> DetectChanges(Dictionary<string, string> fresh, Dictionary<string, string> previous)
	{
		List<string> list = new List<string>();
		if (fresh == null)
		{
			return list;
		}
		previous = previous ?? new Dictionary<string, string>();
		foreach (string item in fresh.Keys.Union(previous.Keys, StringComparer.OrdinalIgnoreCase))
		{
			fresh.TryGetValue(item, out string value);
			previous.TryGetValue(item, out string value2);
			value = value ?? string.Empty;
			value2 = value2 ?? string.Empty;
			if (value == value2)
			{
				continue;
			}
			string text = Friendly(item);
			if (value2.Length == 0)
			{
				list.Add(text + ": new supported build " + value);
			}
			else if (value.Length == 0)
			{
				list.Add(text + ": build list removed (was " + value2 + ")");
			}
			else
			{
				int num = CompareBuilds(value, value2);
				list.Add(text + ": " + value2 + " -> " + value + ((num > 0) ? " (raised)" : " (lowered)"));
			}
		}
		return list;
	}

	// The assessment uses exact model and build data, and a full numeric compare.
	// It never uses a prefix, a shortened build or an "about" match.
	public static CompatResult Assess(CompatData list, string model, string build, DateTime now)
	{
		CompatResult compatResult = new CompatResult();
		string text = (build ?? string.Empty).Trim();
		if (model.Length == 0 || text.Length == 0)
		{
			compatResult.Status = "UNKNOWN";
			compatResult.Summary = "The model or the build is missing.";
			compatResult.Detail = "The app cannot compare an incomplete headset report. Nothing that changes the headset is allowed.";
			compatResult.NextStep = "Reconnect the USB cable and press Check again. If the build stays empty, update the headset with the official Meta update.";
			return compatResult;
		}
		if (!IsFullBuild(text))
		{
			compatResult.Status = "UNKNOWN";
			compatResult.Summary = "The build is not a full firmware number.";
			compatResult.Detail = "Read build: " + text + ". The project lists full numeric builds only, so the app cannot match it.";
			compatResult.NextStep = "Check the build in the headset settings. Do not start root.";
			return compatResult;
		}
		if (list == null || !list.HasClaims)
		{
			compatResult.Status = "UNKNOWN";
			compatResult.Summary = "No compatibility list is available.";
			compatResult.Detail = "The app has no confirmed build list from Kugel, Singularity, or the root guide.";
			compatResult.NextStep = "Connect to the internet and press Refresh data.";
			return compatResult;
		}
		List<CompatClaim> list2 = list.Claims.Where((CompatClaim c) => string.Equals(c.Model, model, StringComparison.OrdinalIgnoreCase) && !c.Experimental).ToList();
		List<CompatClaim> list3 = list.Claims.Where((CompatClaim c) => string.Equals(c.Model, model, StringComparison.OrdinalIgnoreCase) && c.Experimental).ToList();
		CompatClaim compatClaim = Newest(list2);
		CompatClaim compatClaim2 = Newest(list3);
		compatResult.Mark(compatClaim ?? compatClaim2);
		if (compatClaim == null && compatClaim2 == null)
		{
			compatResult.Status = "UNKNOWN";
			compatResult.Summary = "This model is not in any official page.";
			compatResult.Detail = "The app found no Quest claim for device code \"" + model + "\".";
			compatResult.NextStep = "Open the project page. Do not use a build list for a different headset.";
			return compatResult;
		}
		bool flag = (now.ToUniversalTime() - list.Verified.ToUniversalTime()).TotalDays > (double)MaxAgeDays;
		compatResult.Stale = flag;
		string text2 = ((compatClaim != null) ? compatClaim.Build : "none");
		compatResult.Ceiling = text2;
		if (flag)
		{
			compatResult.Status = "VERIFICATION REQUIRED";
			compatResult.Summary = "The saved list is older than " + MaxAgeDays + " days.";
			compatResult.Detail = "Last confirmed " + list.Verified.ToLocalTime().ToString("yyyy-MM-dd HH:mm") + " (" + list.Origin + "). A newer release can change support, so an old list is not used for a root claim.";
			compatResult.NextStep = "Connect to the internet and press Refresh data. Then press Check again. Root stays blocked until the list is current.";
			return compatResult;
		}
		ulong result;
		bool flag2 = ulong.TryParse(text, out result);
		ulong result2 = 0uL;
		bool flag3 = compatClaim != null && ulong.TryParse(compatClaim.Build, out result2);
		ulong result3 = 0uL;
		bool flag4 = compatClaim2 != null && ulong.TryParse(compatClaim2.Build, out result3);
		// A short or extended number is a different, incomplete report. It is never
		// compared as a smaller number, because that could turn a cut build into a pass.
		if (compatClaim != null && text.Length != compatClaim.Build.Length)
		{
			compatResult.Status = "UNKNOWN";
			compatResult.Supported = false;
			compatResult.Summary = "The build does not have the full firmware length.";
			compatResult.Detail = "Read " + text.Length + " digits. The confirmed build " + compatClaim.Build + " has " + compatClaim.Build.Length + " digits.";
			compatResult.NextStep = "Read the build again in the headset settings. Do not start root.";
			return compatResult;
		}
		// How many separate current publishers list the governing build. Two pages
		// from the same publisher are still one view. An old snapshot cannot
		// confirm a new ceiling.
		HashSet<string> currentSources = new HashSet<string>(list.SourceList.Where((CompatSource s) => s.Ok && s.Claims > 0 && !s.Outdated).Select((CompatSource s) => s.Name), StringComparer.OrdinalIgnoreCase);
		bool haveHealth = list.SourceList.Count > 0;
		List<string> publishers = ((compatClaim == null) ? new List<string>() : list2.Where((CompatClaim c) => c.Build == compatClaim.Build && (!haveHealth || currentSources.Contains(c.Source))).Select((CompatClaim c) => c.Publisher).Where((string p) => p.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList());
		compatResult.Confirmations = publishers.Count;
		compatResult.ConfirmNote = ((compatClaim == null) ? "no stable source lists a build for this model" : ((publishers.Count == 0) ? "no current publisher lists the ceiling build" : (publishers.Count + " current independent publisher" + ((publishers.Count == 1) ? " lists" : "s list") + " the ceiling build " + compatClaim.Build + " (" + string.Join(", ", publishers.ToArray()) + ")")));
		if (compatClaim != null && IsAboveBaseline(compatClaim.Model, compatClaim.Build) && publishers.Count < 2 && flag2 && flag3 && result <= result2)
		{
			compatResult.Status = "VERIFICATION REQUIRED";
			compatResult.Supported = false;
			compatResult.Summary = "One current publisher lists newer support. A second publisher must confirm it.";
			compatResult.Detail = "Release " + compatClaim.Release + " from " + compatClaim.Publisher + " lists build " + compatClaim.Build + ". The last hand-checked list stops at " + BaselineValue(compatClaim.Model) + ". A new ceiling is not trusted from one publisher, and an old snapshot cannot confirm it.";
			compatResult.NextStep = "Wait for a second independent page to list this build, then press Refresh data. Root stays blocked until then.";
			return compatResult;
		}
		if (flag2 && flag3 && result <= result2)
		{
			compatResult.Status = "SUPPORTED";
			compatResult.Supported = true;
			compatResult.Method = compatClaim.Method + " / Singularity " + compatClaim.Release;
			compatResult.Summary = "This build is inside the confirmed support range.";
			compatResult.Detail = "Highest confirmed build: " + compatClaim.Build + " (" + compatClaim.Method + ", " + compatClaim.Release + ", " + compatClaim.Publisher + ", published " + compatClaim.Published.ToString("yyyy-MM-dd") + ").";
			compatResult.NextStep = "Keep the USB cable in. Press Do everything. Approve every step that changes the headset.";
			return compatResult;
		}
		if (flag2 && flag4 && result <= result3 && (compatClaim == null || compatClaim2.Published > compatClaim.Published))
		{
			compatResult.Status = "EXPERIMENTAL";
			compatResult.Supported = false;
			compatResult.Method = compatClaim2.Method + " / Singularity " + compatClaim2.Release + " (test release)";
			compatResult.Ceiling = compatClaim2.Build;
			compatResult.Summary = "Only a test release lists this build.";
			compatResult.Detail = "Test release " + compatClaim2.Release + " lists build " + compatClaim2.Build + ". A test release is not a stable root method.";
			compatResult.NextStep = "Wait for a stable release that lists this build. Do not start root from a test release here.";
			return compatResult;
		}
		if (compatClaim == null && compatClaim2 != null && flag2 && flag4 && result > result3)
		{
			compatResult.Status = "UNSUPPORTED";
			compatResult.Supported = false;
			compatResult.Method = compatClaim2.Method + " / Singularity " + compatClaim2.Release + " (test release, does not cover this build)";
			compatResult.Ceiling = compatClaim2.Build;
			compatResult.Summary = "This build is newer than the newest test release.";
			compatResult.Detail = "Read build: " + text + ". Highest test build: " + compatClaim2.Build + " (" + compatClaim2.Release + "). No release lists this build.";
			compatResult.NextStep = "Wait for a release that lists this exact build. Do not downgrade or flash.";
			return compatResult;
		}
		if (flag2 && flag3 && result > result2)
		{
			compatResult.Status = "UNSUPPORTED";
			compatResult.Supported = false;
			compatResult.Method = compatClaim.Method + " / Singularity " + compatClaim.Release + " (does not cover this build)";
			compatResult.Summary = "This build is newer than the confirmed support range.";
			compatResult.Detail = "Read build: " + text + ". Highest confirmed: " + compatClaim.Build + " (" + compatClaim.Method + ", " + compatClaim.Release + ", " + compatClaim.Publisher + ", published " + compatClaim.Published.ToString("yyyy-MM-dd") + "). The exploit is probably fixed on this build.";
			compatResult.NextStep = "Keep the headset on the official update. A newer root release must list this exact build. Do not downgrade or flash.";
			return compatResult;
		}
		compatResult.Status = "UNKNOWN";
		compatResult.Summary = "The build could not be compared safely.";
		compatResult.Detail = "The app did not get a full numeric build and ceiling.";
		compatResult.NextStep = "Press Check again. If it stays unknown, open the project page.";
		return compatResult;
	}

	private static bool IsFullBuild(string build)
	{
		return !string.IsNullOrEmpty(build) && build.Length >= 10 && build.Length <= 20 && build.All(char.IsDigit);
	}

	private static int CompareBuilds(string a, string b)
	{
		if (!ulong.TryParse(a, out ulong result) || !ulong.TryParse(b, out ulong result2))
		{
			return string.CompareOrdinal(a, b);
		}
		return result.CompareTo(result2);
	}

	private static string Friendly(string model)
	{
		return ModelNames.TryGetValue(model, out string value) ? value : model;
	}

	private static bool IsAboveBaseline(string model, string build)
	{
		if (!Baseline.TryGetValue(model, out string value))
		{
			return true;
		}
		return CompareBuilds(build, value) > 0;
	}

	private static string BaselineValue(string model)
	{
		return Baseline.TryGetValue(model, out string value) ? value : "no known build";
	}

	private static CompatClaim Newest(List<CompatClaim> claims)
	{
		return claims.OrderByDescending((CompatClaim c) => c.Published).ThenByDescending((CompatClaim c) => c.Build, StringComparer.Ordinal).FirstOrDefault();
	}

	private static void GetText(string url, out string text, out string error)
	{
		text = string.Empty;
		error = string.Empty;
		try
		{
			ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
			httpWebRequest.UserAgent = AppInfo.UserAgent;
			httpWebRequest.Accept = (url.StartsWith("https://api.github.com/", StringComparison.OrdinalIgnoreCase) ? "application/vnd.github+json" : "text/plain");
			httpWebRequest.Timeout = 8000;
			httpWebRequest.ReadWriteTimeout = 8000;
			httpWebRequest.AllowAutoRedirect = false;
			using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			if (httpWebResponse.StatusCode != HttpStatusCode.OK)
			{
				error = url + ": HTTP " + (int)httpWebResponse.StatusCode;
				return;
			}
			if (httpWebResponse.ContentLength > 8388608)
			{
				error = url + ": answer is too large.";
				return;
			}
			using Stream stream = httpWebResponse.GetResponseStream();
			using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
			char[] array = new char[8192];
			StringBuilder stringBuilder = new StringBuilder();
			int num;
			while ((num = streamReader.Read(array, 0, array.Length)) > 0)
			{
				stringBuilder.Append(array, 0, num);
				if (stringBuilder.Length > 8388608)
				{
					error = url + ": answer is too large.";
					return;
				}
			}
			text = stringBuilder.ToString();
			if (text.TrimStart().StartsWith("<", StringComparison.Ordinal))
			{
				text = string.Empty;
				error = url + ": the answer was a web page, not data.";
			}
		}
		catch (Exception ex)
		{
			error = url + ": " + ex.Message;
		}
	}

	internal static string ToJson(CompatData list)
	{
		JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer
		{
			MaxJsonLength = 8388608
		};
		return javaScriptSerializer.Serialize(new CacheDto
		{
			Version = list.Version,
			Claims = list.Claims,
			SourceList = list.SourceList,
			Verified = list.Verified,
			Attempt = list.Attempt,
			Origin = list.Origin,
			Error = list.Error,
			Latest = list.Latest,
			Changes = list.Changes,
			LastChange = list.LastChange
		});
	}

	internal static CompatData FromJson(string json)
	{
		try
		{
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer
			{
				MaxJsonLength = 8388608
			};
			CacheDto cacheDto = javaScriptSerializer.Deserialize<CacheDto>(json);
			if (cacheDto == null || cacheDto.Version != 2 || cacheDto.Claims == null || cacheDto.Claims.Count == 0)
			{
				return null;
			}
			// A hand-edited cache must not create a claim. Only full numeric builds
			// for a known model, with a source and a publisher, are kept.
			List<CompatClaim> list = new List<CompatClaim>();
			foreach (CompatClaim claim in cacheDto.Claims)
			{
				if (claim == null || !IsFullBuild(claim.Build) || claim.Model == null || !Codes.Values.Any((string value) => value.Equals(claim.Model, StringComparison.OrdinalIgnoreCase)) || string.IsNullOrEmpty(claim.Source) || claim.Published > DateTime.UtcNow.AddDays(1.0))
				{
					continue;
				}
				if (string.IsNullOrEmpty(claim.Publisher))
				{
					claim.Publisher = ((claim.Source == "Root guide") ? GuidePublisher : Lumince);
				}
				// A hand-edited cache must not invent a publisher. Only the three
				// known source, publisher and URL pairs are accepted.
				if (!KnownClaim(claim))
				{
					continue;
				}
				list.Add(claim);
			}
			if (list.Count == 0)
			{
				return null;
			}
			cacheDto.Claims = list;
			// A date from the future would keep an old list fresh forever.
			if (cacheDto.Verified > DateTime.UtcNow.AddDays(1.0))
			{
				cacheDto.Verified = DateTime.UtcNow.AddDays(-(double)(MaxAgeDays + 1));
			}
			if (cacheDto.Attempt > DateTime.UtcNow.AddDays(1.0))
			{
				cacheDto.Attempt = DateTime.MinValue;
			}
			List<CompatSource> list2 = new List<CompatSource>();
			foreach (CompatSource item in cacheDto.SourceList ?? new List<CompatSource>())
			{
				if (item != null && KnownSource(item))
				{
					// Health is recomputed, so an old cache cannot hide an outdated page.
					item.Outdated = item.Ok && item.Published != DateTime.MinValue && (DateTime.UtcNow - item.Published).TotalDays > (double)OutdatedDays;
					if (item.Checked == DateTime.MinValue || item.Checked > DateTime.UtcNow.AddDays(1.0))
					{
						item.Checked = cacheDto.Verified;
					}
					list2.Add(item);
				}
			}
			if (list2.Count == 0)
			{
				for (int i = 0; i < 3; i++)
				{
					CompatSource compatSource = ((i == 0) ? Source("Singularity releases", SingularityUrl, Lumince, "release notes", 1, "", DateTime.MinValue, cacheDto.Verified, "source health was not saved", answered: false) : ((i == 1) ? Source("Kugel releases", KugelUrl, Lumince, "release notes", 1, "", DateTime.MinValue, cacheDto.Verified, "source health was not saved", answered: false) : Source("Root guide", GuideUrl, GuidePublisher, "dated build table", 1, "", DateTime.MinValue, cacheDto.Verified, "source health was not saved", answered: false)));
					compatSource.Cached = true;
					list2.Add(compatSource);
				}
			}
			return new CompatData
			{
				Version = 2,
				Claims = cacheDto.Claims,
				SourceList = list2,
				Verified = cacheDto.Verified,
				Attempt = cacheDto.Attempt,
				Origin = ((cacheDto.Origin.Length > 0) ? cacheDto.Origin : "saved list"),
				Error = cacheDto.Error ?? string.Empty,
				Latest = cacheDto.Latest ?? string.Empty,
				Ceilings = CeilingsFromClaims(cacheDto.Claims),
				Changes = ((cacheDto.Changes != null) ? cacheDto.Changes.Take(10).Where((string s) => s.Length > 0 && s.Length <= 300).ToList() : new List<string>()),
				LastChange = ((cacheDto.LastChange != null) ? cacheDto.LastChange : string.Empty)
			};
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static bool KnownClaim(CompatClaim claim)
	{
		string text;
		if (claim.Source == "Singularity releases")
		{
			if (claim.Publisher != Lumince) return false;
			text = SingularityUrl;
		}
		else if (claim.Source == "Kugel releases")
		{
			if (claim.Publisher != Lumince) return false;
			text = KugelUrl;
		}
		else
		{
			if (claim.Source != "Root guide" || claim.Publisher != GuidePublisher) return false;
			text = GuideUrl;
		}
		return claim.Url != null && claim.Url.StartsWith(text, StringComparison.OrdinalIgnoreCase);
	}

	private static bool KnownSource(CompatSource source)
	{
		return (source.Name == "Singularity releases" && source.Url == SingularityUrl && source.Publisher == Lumince) || (source.Name == "Kugel releases" && source.Url == KugelUrl && source.Publisher == Lumince) || (source.Name == "Root guide" && source.Url == GuideUrl && source.Publisher == GuidePublisher);
	}

	private static CompatData Load()
	{
		try
		{
			if (File.Exists(CachePath))
			{
				CompatData compatData = FromJson(File.ReadAllText(CachePath));
				if (compatData != null)
				{
					return compatData;
				}
			}
		}
		catch (Exception)
		{
		}
		return BuiltIn();
	}

	private static void Save(CompatData list)
	{
		try
		{
			Directory.CreateDirectory(Adb.DataDir);
			string text = CachePath + ".part";
			File.WriteAllText(text, ToJson(list));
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

	// The list checked by hand on 2026-12-13, plus the guide snapshot that was
	// read the same day. It is used only before the first live check.
	public static CompatData BuiltIn()
	{
		DateTime published = new DateTime(2026, 12, 12, 22, 55, 43, DateTimeKind.Utc);
		DateTime published2 = new DateTime(2026, 11, 18, 14, 58, 26, DateTimeKind.Utc);
		DateTime published3 = new DateTime(2026, 9, 24, 0, 0, 0, DateTimeKind.Utc);
		string text = SingularityUrl + "/tag/v1.0.12";
		string text2 = KugelUrl + "/tag/v1.0";
		List<CompatClaim> list = new List<CompatClaim>
		{
			new CompatClaim { Model = "hollywood", Build = "52371960014100150", Method = "Kugel", Release = "v1.0.12", Url = text, Source = "Singularity releases", Publisher = Lumince, Published = published },
			new CompatClaim { Model = "seacliff", Build = "51583910014400340", Method = "Kugel", Release = "v1.0.12", Url = text, Source = "Singularity releases", Publisher = Lumince, Published = published },
			new CompatClaim { Model = "eureka", Build = "52433670036000520", Method = "Fugu", Release = "v1.0.12", Url = text, Source = "Singularity releases", Publisher = Lumince, Published = published },
			new CompatClaim { Model = "panther", Build = "3814840024700610", Method = "Fugu", Release = "v1.0.12", Url = text, Source = "Singularity releases", Publisher = Lumince, Published = published },
			new CompatClaim { Model = "hollywood", Build = "52371960014100150", Method = "Kugel", Release = "v1.0", Url = text2, Source = "Kugel releases", Publisher = Lumince, Published = published2 },
			new CompatClaim { Model = "seacliff", Build = "51583910014400340", Method = "Kugel", Release = "v1.0", Url = text2, Source = "Kugel releases", Publisher = Lumince, Published = published2 },
			new CompatClaim { Model = "hollywood", Build = "52242990024200150", Method = "Singularity", Release = "guide 2026-09-24", Url = GuideUrl, Source = "Root guide", Publisher = GuidePublisher, Published = published3 },
			new CompatClaim { Model = "seacliff", Build = "51503870024400340", Method = "Singularity", Release = "guide 2026-09-24", Url = GuideUrl, Source = "Root guide", Publisher = GuidePublisher, Published = published3 },
			new CompatClaim { Model = "eureka", Build = "52433670036000520", Method = "Singularity", Release = "guide 2026-09-24", Url = GuideUrl, Source = "Root guide", Publisher = GuidePublisher, Published = published3 },
			new CompatClaim { Model = "panther", Build = "3814840024700610", Method = "Singularity", Release = "guide 2026-09-24", Url = GuideUrl, Source = "Root guide", Publisher = GuidePublisher, Published = published3 }
		};
		DateTime verified = new DateTime(2026, 12, 13, 0, 0, 0, DateTimeKind.Utc);
		return new CompatData
		{
			Claims = list,
			Ceilings = CeilingsFromClaims(list),
			Verified = verified,
			Attempt = DateTime.MinValue,
			Origin = "built-in snapshot",
			Latest = "v1.0.12",
			SourceList = new List<CompatSource>
			{
				new CompatSource { Name = "Singularity releases", Url = SingularityUrl, Publisher = Lumince, Kind = "release notes", Ok = true, Release = "v1.0.12", Published = published, Checked = verified, Claims = 4, Outdated = (DateTime.UtcNow - published).TotalDays > (double)OutdatedDays },
				new CompatSource { Name = "Kugel releases", Url = KugelUrl, Publisher = Lumince, Kind = "release notes", Ok = true, Release = "v1.0", Published = published2, Checked = verified, Claims = 2, Outdated = (DateTime.UtcNow - published2).TotalDays > (double)OutdatedDays },
				new CompatSource { Name = "Root guide", Url = GuideUrl, Publisher = GuidePublisher, Kind = "dated build table", Ok = true, Release = "snapshot 2026-09-24", Published = published3, Checked = verified, Claims = 4, Outdated = (DateTime.UtcNow - published3).TotalDays > (double)OutdatedDays }
			}
		};
	}

	private static string Join(params string[] parts)
	{
		return string.Join(" ", parts.Where((string s) => !string.IsNullOrEmpty(s)));
	}

	private sealed class ReleaseDto
	{
		public string tag_name { get; set; } = string.Empty;

		public string html_url { get; set; } = string.Empty;

		public string body { get; set; } = string.Empty;

		public string published_at { get; set; } = string.Empty;

		public bool prerelease { get; set; }

		public bool draft { get; set; }
	}

	private sealed class CacheDto
	{
		public int Version { get; set; }

		public List<CompatClaim> Claims { get; set; } = new List<CompatClaim>();

		public List<CompatSource> SourceList { get; set; } = new List<CompatSource>();

		public DateTime Verified { get; set; }

		public DateTime Attempt { get; set; }

		public string Origin { get; set; } = string.Empty;

		public string Error { get; set; } = string.Empty;

		public string Latest { get; set; } = string.Empty;

		public List<string> Changes { get; set; } = new List<string>();

		public string LastChange { get; set; } = string.Empty;
	}
}
