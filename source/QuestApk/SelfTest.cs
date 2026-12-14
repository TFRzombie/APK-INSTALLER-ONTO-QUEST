using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace QuestApk;

// Simulated tests for the compatibility rules, the dashboard buttons and the
// Recovery Center. They use release text and build numbers, so no headset and no
// network are needed. Run: Quest APK Installer.exe --selftest
internal static class SelfTest
{
	private static int passed;

	private static int failed;

	private static readonly List<string> lines = new List<string>();

	public static int Run()
	{
		lines.Clear();
		passed = 0;
		failed = 0;
		DateTime now = new DateTime(2026, 12, 13, 12, 0, 0, DateTimeKind.Utc);
		try
		{
			Tests(now);
		}
		catch (Exception ex)
		{
			failed++;
			lines.Add("FAIL  self test stopped: " + ex.Message + "\n" + ex.StackTrace);
		}
		lines.Add(string.Empty);
		lines.Add(passed + " passed, " + failed + " failed");
		string text = string.Join("\n", lines.ToArray()) + "\n";
		try
		{
			File.WriteAllText(Path.Combine(Path.GetTempPath(), "qai-selftest.txt"), text);
		}
		catch (Exception)
		{
		}
		return failed;
	}

	// Reads the real pages once and writes what it got. Run:
	// Quest APK Installer.exe --compatcheck
	public static int Live()
	{
		CompatDb.Refresh(force: true);
		CompatData compatData = CompatDb.Get();
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("origin: " + compatData.Origin);
		stringBuilder.AppendLine("verified: " + compatData.Verified.ToString("u"));
		stringBuilder.AppendLine("latest: " + compatData.Latest);
		stringBuilder.AppendLine("error: " + ((compatData.Error.Length > 0) ? compatData.Error : "none"));
		stringBuilder.AppendLine("claims: " + compatData.Claims.Count);
		foreach (CompatClaim claim in compatData.Claims)
		{
			stringBuilder.AppendLine("  " + claim.Model + "  " + claim.Build + "  " + claim.Method + "  " + claim.Release + "  " + claim.Publisher + "  " + claim.Published.ToString("yyyy-MM-dd") + "  test=" + claim.Experimental);
			stringBuilder.AppendLine("    " + claim.Url);
		}
		stringBuilder.AppendLine("ceilings:");
		foreach (KeyValuePair<string, string> item in compatData.Ceilings)
		{
			stringBuilder.AppendLine("  " + item.Key + " = " + item.Value);
		}
		stringBuilder.AppendLine("changes: " + ((compatData.Changes.Count == 0) ? "none" : string.Join("; ", compatData.Changes.ToArray())));
		stringBuilder.AppendLine("last change: " + ((compatData.LastChange.Length == 0) ? "none" : compatData.LastChange));
		stringBuilder.AppendLine("sources:");
		foreach (CompatSource source in compatData.SourceList)
		{
			stringBuilder.AppendLine("  " + source.Name + " [" + source.Publisher + "] " + (source.Ok ? (source.Outdated ? "OUTDATED" : "OK") : "FAILED") + " release=" + source.Release + " checked=" + source.Checked.ToString("u") + " claims=" + source.Claims + ((source.Cached) ? " CACHED" : string.Empty));
			stringBuilder.AppendLine("    " + source.Url);
			if (source.Error.Length > 0)
			{
				stringBuilder.AppendLine("    error: " + source.Error);
			}
		}
		File.WriteAllText(Path.Combine(Path.GetTempPath(), "qai-compat-live.txt"), stringBuilder.ToString());
		return (compatData.HasClaims && compatData.Origin.StartsWith("live", StringComparison.Ordinal)) ? 0 : 1;
	}

	// Reads the live SideQuest app detail once and says whether the install
	// button would turn on. Run: Quest APK Installer.exe --sidequestcheck
	public static int SideQuestLive()
	{
		StringBuilder stringBuilder = new StringBuilder();
		string json = string.Empty;
		string error = string.Empty;
		try
		{
			json = Store.Detail(Store.SideQuestId);
		}
		catch (Exception ex)
		{
			error = ex.Message;
		}
		string apk = Store.ApkFromDetail(json);
		string package = Store.PackageFromDetail(json);
		string version = Store.VersionFromDetail(json);
		bool ok = Store.IsSideQuestDetail(json);
		stringBuilder.AppendLine("http: " + ((error.Length == 0) ? "ok" : ("failed: " + error)));
		stringBuilder.AppendLine("package: " + ((package.Length == 0) ? "none" : package));
		stringBuilder.AppendLine("version: " + ((version.Length == 0) ? "none" : version));
		stringBuilder.AppendLine("apk: " + ((apk.Length == 0) ? "none" : apk));
		stringBuilder.AppendLine("button: " + (ok ? "INSTALL SIDEQUEST" : "RETRY SIDEQUEST"));
		File.WriteAllText(Path.Combine(Path.GetTempPath(), "qai-sidequest-live.txt"), stringBuilder.ToString());
		return ok ? 0 : 1;
	}

	// Read-only check of every ready headset. Run: Quest APK Installer.exe --check
	public static int Device()
	{
		StringBuilder stringBuilder = new StringBuilder();
		Adb.Path = Adb.Find();
		stringBuilder.AppendLine("ADB: " + (Adb.Path ?? "not found"));
		List<Headset> list = Adb.Scan();
		stringBuilder.AppendLine("entries: " + list.Count);
		int num = 0;
		foreach (Headset item in list)
		{
			stringBuilder.AppendLine("  " + item.Name + "  " + item.Serial + "  " + item.State);
			if (item.State != State.Ready)
			{
				continue;
			}
			num++;
			RootInfo info = Root.Check(item.Serial);
			string gate = Root.QuickBlock(item.Serial, out string gateStatus);
			stringBuilder.AppendLine("last gate: " + gateStatus + " " + ((gate.Length == 0) ? "ALLOWED" : "BLOCKED"));
			stringBuilder.AppendLine();
			stringBuilder.AppendLine(Root.SafeReport(info, item));
			stringBuilder.AppendLine();
			stringBuilder.AppendLine(Firmware.Report(info, item));
		}
		File.WriteAllText(Path.Combine(Path.GetTempPath(), "qai-device-check.txt"), stringBuilder.ToString());
		return (num > 0) ? 0 : 2;
	}

	private static void Tests(DateTime now)
	{
		string body = "## Whats New\n* Fixed some issues with the new UI\n\n## Highest supported builds\n**Quest 2: 52371960014100150** (Kugel)\n**Quest Pro: 51583910014400340** (Kugel)\n**Quest 3: 52433670036000520** (Fugu)\n**Quest 3s: 3814840024700610** (Fugu)\n";
		string kugelBody = "## Highest supported builds\n**Quest 2: 52371960014100150**\n**Quest Pro: 51583910014400340**\n";
		string json = Releases("v1.0.12", body, pre: false, "2026-12-12T22:55:43Z", "https://github.com/Lumince/singularity/releases/tag/v1.0.12");
		string kugel = Releases("v1.0", kugelBody, pre: false, "2026-11-18T14:58:26Z", "https://github.com/Lumince/kugel/releases/tag/v1.0");
		string guide = Guide("52242990024200150", "24 Sep 2026");
		CompatData data = CompatDb.Parse(json, kugel, guide, now, out string error);
		Check("parse: four Singularity, two Kugel and four guide claims", data.Claims.Count == 10, data.Claims.Count.ToString());
		Check("parse: no error from three good pages", error.Length == 0, error);
		Check("parse: every claim has a source link", data.Claims.TrueForAll((CompatClaim c) => c.Url.StartsWith("https://", StringComparison.Ordinal)));
		Check("parse: every claim has a publisher", data.Claims.TrueForAll((CompatClaim c) => c.Publisher.Length > 0));
		Check("parse: the guide date is read", data.Claims.Exists((CompatClaim c) => c.Source == "Root guide" && c.Published == new DateTime(2026, 9, 24, 0, 0, 0, DateTimeKind.Utc)));
		Check("parse: the 80 day old guide is OUTDATED", data.SourceList.Exists((CompatSource s) => s.Name == "Root guide" && s.Outdated && s.Ok), string.Join(" ", data.SourceList.Select((CompatSource s) => s.Name + "=" + s.Outdated).ToArray()));
		Check("parse: the guide uses its own publisher", data.Claims.Exists((CompatClaim c) => c.Source == "Root guide" && c.Publisher == "guides.mxr.lol"));
		Check("parse: every claim is a full build", data.Claims.TrueForAll((CompatClaim c) => c.Build.Length >= 16 && c.Build.Length <= 17));
		Check("parse: three sources are listed", data.SourceList.Count == 3, data.SourceList.Count.ToString());
		Check("parse: all three sources are OK", data.SourceList.TrueForAll((CompatSource s) => s.Ok), string.Join(" ", data.SourceList.Select((CompatSource s) => s.Name + "=" + s.Ok).ToArray()));
		Check("parse: the source list has links and dates", data.SourceList.TrueForAll((CompatSource s) => s.Url.StartsWith("https://", StringComparison.Ordinal) && s.Checked != DateTime.MinValue));
		Check("parse: the latest release is named", data.Latest == "v1.0.12", data.Latest);
		Check("parse: Kugel claims use the Kugel method", data.Claims.Exists((CompatClaim c) => c.Source == "Kugel releases" && c.Method == "Kugel"));
		Check("parse: the Quest 2 ceiling is the newest stable build", data.Ceilings["hollywood"] == "52371960014100150", data.Ceilings.ContainsKey("hollywood") ? data.Ceilings["hollywood"] : "missing");

		CompatResult supported = CompatDb.Assess(data, "hollywood", "52371960014100150", now);
		Check("assess: newest confirmed build is SUPPORTED", supported.Status == "SUPPORTED" && supported.Supported, supported.Status);
		Check("assess: supported names the method", supported.Method.Contains("Kugel"), supported.Method);
		Check("assess: supported shows one publisher for this build", supported.Confirmations == 1 && supported.ConfirmNote.Contains("Lumince"), supported.ConfirmNote);

		CompatResult blocked = CompatDb.Assess(data, "hollywood", "52371960023100150", now);
		Check("assess: user build 52371960023100150 is UNSUPPORTED", blocked.Status == "UNSUPPORTED" && !blocked.Supported, blocked.Status);
		Check("assess: user build keeps the real ceiling", blocked.Ceiling == "52371960014100150", blocked.Ceiling);
		Check("assess: blocked result has a source link", blocked.ClaimUrl.StartsWith("https://", StringComparison.Ordinal));
		Check("assess: blocked result has a source date", blocked.ClaimDate.Length == 10, blocked.ClaimDate);

		CompatResult older = CompatDb.Assess(data, "hollywood", "52371960011800150", now);
		Check("assess: older build inside the confirmed range is SUPPORTED", older.Supported, older.Status);

		CompatResult quest3 = CompatDb.Assess(data, "eureka", "52433670036000520", now);
		Check("assess: a baseline build stays SUPPORTED with one current publisher", quest3.Supported && quest3.Confirmations == 1 && quest3.ConfirmNote.Contains("current independent publisher"), quest3.Confirmations + " " + quest3.Status + " " + quest3.ConfirmNote);
		CompatData freshGuideData = CompatDb.Parse(json, kugel, Guide("52242990024200150", "13 Dec 2026"), now, out string freshGuideError);
		CompatResult quest3Fresh = CompatDb.Assess(freshGuideData, "eureka", "52433670036000520", now);
		Check("assess: a fresh guide confirms a second publisher", quest3Fresh.Supported && quest3Fresh.Confirmations == 2, quest3Fresh.Confirmations + " " + quest3Fresh.Status + " " + freshGuideError);

		CompatResult shortBuild = CompatDb.Assess(data, "hollywood", "5237196001410015", now);
		Check("assess: shortened build is UNKNOWN", shortBuild.Status == "UNKNOWN" && !shortBuild.Supported, shortBuild.Status);

		CompatResult junkBuild = CompatDb.Assess(data, "hollywood", "5237196002310015X", now);
		Check("assess: non numeric build is UNKNOWN", junkBuild.Status == "UNKNOWN" && !junkBuild.Supported, junkBuild.Status);

		CompatResult noBuild = CompatDb.Assess(data, "hollywood", string.Empty, now);
		Check("assess: missing build is UNKNOWN", noBuild.Status == "UNKNOWN" && !noBuild.Supported, noBuild.Status);

		CompatResult otherModel = CompatDb.Assess(data, "cambria", "52371960014100150", now);
		Check("assess: other model is UNKNOWN", otherModel.Status == "UNKNOWN" && !otherModel.Supported, otherModel.Status);

		DateTime verified = data.Verified;
		data.Verified = now.AddDays(-30);
		CompatResult stale = CompatDb.Assess(data, "hollywood", "52371960014100150", now);
		data.Verified = verified;
		Check("assess: a 30 day old list needs verification", stale.Status == "VERIFICATION REQUIRED" && !stale.Supported, stale.Status);
		Check("assess: stale result is marked stale", stale.Stale);

		// One publisher raises the Quest 2 ceiling. Two pages from Lumince are still
		// one publisher, so the higher build must not pass.
		string raisedBody = "## Highest supported builds\n**Quest 2: 52371960023100150** (Kugel)\n";
		string raisedJson = Releases("v1.0.13", raisedBody, pre: false, "2026-12-13T10:00:00Z", "https://github.com/Lumince/singularity/releases/tag/v1.0.13");
		CompatData onePublisher = CompatDb.Parse(raisedJson, string.Empty, string.Empty, now, out string onePublisherError);
		CompatResult raised = CompatDb.Assess(onePublisher, "hollywood", "52371960023100150", now);
		Check("assess: one page cannot raise support", raised.Status == "VERIFICATION REQUIRED" && !raised.Supported, raised.Status + " " + onePublisherError);

		string raisedKugel = Releases("v1.1", raisedBody, pre: false, "2026-12-13T11:00:00Z", "https://github.com/Lumince/kugel/releases/tag/v1.1");
		CompatData samePublisher = CompatDb.Parse(raisedJson, raisedKugel, string.Empty, now, out string samePublisherError);
		CompatResult raisedSame = CompatDb.Assess(samePublisher, "hollywood", "52371960023100150", now);
		Check("assess: two pages from one publisher cannot raise support", raisedSame.Status == "VERIFICATION REQUIRED" && !raisedSame.Supported, raisedSame.Status + " " + samePublisherError);
		Check("assess: one publisher is named", raisedSame.Confirmations == 1 && raisedSame.ConfirmNote.Contains("1 current independent publisher"), raisedSame.ConfirmNote);

		string raisedGuide = Guide("52371960023100150", "13 Dec 2026");
		CompatData independent = CompatDb.Parse(raisedJson, string.Empty, raisedGuide, now, out string independentError);
		CompatResult confirmed = CompatDb.Assess(independent, "hollywood", "52371960023100150", now);
		Check("assess: an independent publisher can confirm a raised build", confirmed.Supported && confirmed.Status == "SUPPORTED" && confirmed.Confirmations == 2, confirmed.Status + " " + confirmed.ConfirmNote + " " + independentError);
		CompatData oldGuideRaise = CompatDb.Parse(raisedJson, string.Empty, Guide("52371960023100150", "24 Sep 2026"), now, out string oldGuideError);
		CompatResult oldGuideResult = CompatDb.Assess(oldGuideRaise, "hollywood", "52371960023100150", now);
		Check("assess: an outdated guide cannot confirm a raised build", oldGuideResult.Status == "VERIFICATION REQUIRED" && !oldGuideResult.Supported && oldGuideResult.Confirmations == 1, oldGuideResult.Status + " " + oldGuideResult.ConfirmNote + " " + oldGuideError);

		// The guide alone covers only its older builds. Missing release data must not
		// turn a raised build into a pass.
		CompatData guideOnly = CompatDb.Parse(string.Empty, string.Empty, raisedGuide, now, out string guideOnlyError);
		CompatResult guideOnlyResult = CompatDb.Assess(guideOnly, "hollywood", "52371960023100150", now);
		Check("network failure: a guide alone cannot fill a missing release", guideOnlyResult.Status == "VERIFICATION REQUIRED" && !guideOnlyResult.Supported, guideOnlyResult.Status + " " + guideOnlyError);

		string expBody = "## Highest supported builds\n**Quest 2: 52371960023100150** (Kugel)\n";
		string expJson = Releases("v1.1-test", expBody, pre: true, "2026-12-13T09:00:00Z", "https://github.com/Lumince/singularity/releases/tag/v1.1-test");
		CompatData expData = CompatDb.Parse(expJson, string.Empty, string.Empty, now, out string expError);
		Check("parse: a prerelease claim is marked experimental", expData.Claims.Count == 1 && expData.Claims[0].Experimental, expData.Claims.Count.ToString());
		Check("parse: a failed page is reported", expError.Length > 0, expError);
		CompatResult experimental = CompatDb.Assess(expData, "hollywood", "52371960023100150", now);
		Check("assess: a test release gives EXPERIMENTAL", experimental.Status == "EXPERIMENTAL" && !experimental.Supported, experimental.Status);
		CompatResult aboveTest = CompatDb.Assess(expData, "hollywood", "52371960023200150", now);
		Check("assess: above a test release is UNSUPPORTED", aboveTest.Status == "UNSUPPORTED" && !aboveTest.Supported, aboveTest.Status);

		CompatData empty = CompatDb.Parse(string.Empty, string.Empty, string.Empty, now, out string emptyError);
		Check("network failure: no claims are invented", !empty.HasClaims);
		Check("network failure: the problem is named", emptyError.Length > 0, emptyError);
		CompatResult noData = CompatDb.Assess(empty, "hollywood", "52371960014100150", now);
		Check("network failure: support stays UNKNOWN", noData.Status == "UNKNOWN" && !noData.Supported, noData.Status);

		// A broken GitHub page next to a good guide keeps only the guide claims.
		CompatData half = CompatDb.Parse("<html>rate limited</html>", string.Empty, guide, now, out string halfError);
		Check("network failure: the good page is kept", half.Claims.Count == 4 && half.Claims.TrueForAll((CompatClaim c) => c.Source == "Root guide"), half.Claims.Count.ToString());
		Check("network failure: the bad page is named", halfError.Length > 0, halfError);
		Check("network failure: a failed source is marked FAILED", half.SourceList.Exists((CompatSource s) => s.Name == "Singularity releases" && !s.Ok), string.Join(" ", half.SourceList.Select((CompatSource s) => s.Name + "=" + s.Ok).ToArray()));

		// A failed fetch keeps the last saved claims and does not fake a change.
		CompatData failedFetch = CompatDb.Parse(string.Empty, string.Empty, guide, now, out string failedFetchError);
		CompatData merged = CompatDb.MergeFailed(failedFetch, data);
		Check("failure: saved claims keep the ceiling", merged.Ceilings["hollywood"] == "52371960014100150", merged.Ceilings.ContainsKey("hollywood") ? merged.Ceilings["hollywood"] : "missing");
		Check("failure: the old verification date is kept", merged.Verified == data.Verified, merged.Verified.ToString("u"));
		Check("failure: no ceiling change is reported", merged.Changes.Count == 0, string.Join("; ", merged.Changes.ToArray()));
		Check("failure: the failed source says saved claims are used", merged.SourceList.Any((CompatSource s) => !s.Ok && s.Cached), failedFetchError);
		Check("failure: the origin is marked as a fallback", merged.Origin.Contains("saved fallback"), merged.Origin);

		// A newest release without a build table must not fall back to an older one.
		string noList = TwoReleases("v1.0.13", "## Notes\nNo build table in this release.", "v1.0.12", body);
		CompatData noListData = CompatDb.Parse(noList, string.Empty, guide, now, out string noListError);
		CompatSource newest = noListData.SourceList.First((CompatSource s) => s.Name == "Singularity releases");
		Check("sources: the newest release without a list adds no old claims", !noListData.Claims.Exists((CompatClaim c) => c.Source == "Singularity releases") && newest.Ok && newest.Claims == 0, newest.Claims + " " + noListError);
		Check("sources: the missing list is named", noListError.Contains("does not list supported builds"), noListError);

		// Status matrix. Every label must be reachable and only SUPPORTED may pass.
		Dictionary<string, CompatResult> matrix = new Dictionary<string, CompatResult>
		{
			{ "SUPPORTED", supported },
			{ "UNSUPPORTED", blocked },
			{ "EXPERIMENTAL", experimental },
			{ "UNKNOWN", shortBuild },
			{ "VERIFICATION REQUIRED", stale }
		};
		Check("status: all five labels are reachable", matrix.Keys.All((string key) => matrix[key].Status == key), string.Join(" ", matrix.Select((KeyValuePair<string, CompatResult> p) => p.Key + "=" + p.Value.Status).ToArray()));
		Check("status: only SUPPORTED can enter root", matrix.Values.All((CompatResult r) => r.Supported == (r.Status == "SUPPORTED")));

		// Change detection for the Quest 2 ceiling.
		Dictionary<string, string> before = new Dictionary<string, string> { { "hollywood", "52371960014100150" } };
		Dictionary<string, string> after = new Dictionary<string, string> { { "hollywood", "52371960023100150" } };
		List<string> raisedChanges = CompatDb.DetectChanges(after, before);
		Check("change: a raised Quest 2 ceiling is detected", raisedChanges.Count == 1 && raisedChanges[0].Contains("Quest 2") && raisedChanges[0].Contains("raised"), string.Join("; ", raisedChanges.ToArray()));
		List<string> loweredChanges = CompatDb.DetectChanges(before, after);
		Check("change: a lowered ceiling is detected", loweredChanges.Count == 1 && loweredChanges[0].Contains("lowered"), string.Join("; ", loweredChanges.ToArray()));
		Check("change: an equal ceiling is not a change", CompatDb.DetectChanges(before, before).Count == 0);
		Check("change: a new model is detected", CompatDb.DetectChanges(after, new Dictionary<string, string>()).Count == 1);
		Check("change: a removed model is detected", CompatDb.DetectChanges(new Dictionary<string, string>(), before).Count == 1);

		// Cache integrity.
		string cacheJson = CompatDb.ToJson(data);
		CompatData cacheBack = CompatDb.FromJson(cacheJson);
		Check("cache: round trip keeps every claim", cacheBack != null && cacheBack.Claims.Count == data.Claims.Count, (cacheBack == null) ? "null" : cacheBack.Claims.Count.ToString());
		Check("cache: round trip keeps the sources", cacheBack != null && cacheBack.SourceList.Count == 3);
		Check("cache: round trip keeps the ceilings", cacheBack != null && cacheBack.Ceilings["hollywood"] == "52371960014100150");
		Check("cache: round trip keeps the verification date", cacheBack != null && cacheBack.Verified.ToUniversalTime() == data.Verified.ToUniversalTime());
		Check("cache: broken text is rejected", CompatDb.FromJson("{not json") == null);
		Check("cache: an empty list is rejected", CompatDb.FromJson("{\"Version\":2,\"Claims\":[]}") == null);
		Check("cache: version 1 is rejected", CompatDb.FromJson(cacheJson.Replace("\"Version\":2", "\"Version\":1")) == null);
		CompatData future = CompatDb.Parse(json, kugel, guide, now, out string futureError);
		future.Verified = now.AddDays(30.0);
		future.Attempt = now.AddDays(30.0);
		CompatData futureBack = CompatDb.FromJson(CompatDb.ToJson(future));
		Check("cache: a future verification date is rejected", futureBack != null && (DateTime.UtcNow - futureBack.Verified).TotalDays > (double)CompatDb.MaxAgeDays, futureError);
		Check("cache: a future attempt date is reset", futureBack != null && futureBack.Attempt == DateTime.MinValue);
		Check("cache: a malformed claim is rejected", CompatDb.FromJson("{\"Version\":2,\"Claims\":[{\"Model\":\"hollywood\",\"Build\":\"x\",\"Source\":\"fake\",\"Publisher\":\"fake\"}],\"SourceList\":[],\"Verified\":\"2026-12-13T00:00:00Z\"}") == null);
		string fakeCache = "{\"Version\":2,\"Origin\":\"test\",\"Claims\":[{\"Model\":\"hollywood\",\"Build\":\"52371960014100150\",\"Source\":\"Fake notes\",\"Publisher\":\"Fake\",\"Url\":\"https://example.com\",\"Published\":\"2026-12-13T00:00:00Z\"}],\"SourceList\":[],\"Verified\":\"2026-12-13T00:00:00Z\"}";
		Check("cache: an unknown publisher is rejected", CompatDb.FromJson(fakeCache) == null);
		string fakeUrlCache = fakeCache.Replace("Fake notes", "Singularity releases").Replace("\"Publisher\":\"Fake\"", "\"Publisher\":\"Lumince\"");
		Check("cache: an unknown source URL is rejected", CompatDb.FromJson(fakeUrlCache) == null);
		CompatData noSources = new CompatData { Claims = data.Claims, Verified = now, Origin = "test" };
		CompatData rebuilt = CompatDb.FromJson(CompatDb.ToJson(noSources));
		Check("cache: an empty source list is rebuilt", rebuilt != null && rebuilt.SourceList.Count == 3);
		Check("cache: rebuilt sources cannot confirm a new ceiling", rebuilt != null && rebuilt.SourceList.All((CompatSource s) => !s.Ok && s.Cached));

		// SideQuest file links. Only one https APK file is installed by the app;
		// every other kind of entry stays a page link.
		string apkDetail = "{\"packagename\":\"com.test.app\",\"versionname\":\"1.2\",\"urls\":[{\"provider\":\"APK\",\"link_url\":\"{\\\"1\\\":\\\"https://cdn.sidequestvr.com/file/1/test.apk\\\"}\"}]}";
		Check("store: a single APK file link is found", Store.ApkFromDetail(apkDetail) == "https://cdn.sidequestvr.com/file/1/test.apk", Store.ApkFromDetail(apkDetail));
		Check("store: the package and version are read", Store.PackageFromDetail(apkDetail) == "com.test.app" && Store.VersionFromDetail(apkDetail) == "1.2", Store.PackageFromDetail(apkDetail) + " " + Store.VersionFromDetail(apkDetail));
		string plainDetail = "{\"urls\":[{\"provider\":\"APK\",\"link_url\":\"https://cdn.sidequestvr.com/file/2/direct.apk\"}]}";
		Check("store: a plain APK link is found", Store.ApkFromDetail(plainDetail) == "https://cdn.sidequestvr.com/file/2/direct.apk", Store.ApkFromDetail(plainDetail));
		string twoParts = "{\"urls\":[{\"provider\":\"APK\",\"link_url\":\"{\\\"1\\\":\\\"https://cdn.sidequestvr.com/a.apk\\\",\\\"2\\\":\\\"https://cdn.sidequestvr.com/b.apk\\\"}\"}]}";
		Check("store: a two-part APK is not installed", Store.ApkFromDetail(twoParts).Length == 0, Store.ApkFromDetail(twoParts));
		string github = "{\"urls\":[{\"provider\":\"Github Release\",\"link_url\":\"https://github.com/example/app/releases\"}]}";
		Check("store: a release page is not an APK file", Store.ApkFromDetail(github).Length == 0, Store.ApkFromDetail(github));
		string githubApk = "{\"urls\":[{\"provider\":\"Github Release\",\"extn\":\"apk\",\"link_url\":\"https://github.com/example/app/releases/download/v1/app.apk\"}]}";
		Check("store: a GitHub-hosted APK is found", Store.ApkFromDetail(githubApk) == "https://github.com/example/app/releases/download/v1/app.apk", Store.ApkFromDetail(githubApk));
		string apkObb = "{\"urls\":[{\"provider\":\"APK\",\"link_url\":\"https://cdn.sidequestvr.com/file/4/app.apk\"},{\"provider\":\"OBB\",\"link_url\":\"https://cdn.sidequestvr.com/file/4/app.obb\"}]}";
		Check("store: an APK with an OBB stays a page", Store.ApkFromDetail(apkObb).Length == 0, Store.ApkFromDetail(apkObb));
		string releaseUnderApk = "{\"urls\":[{\"provider\":\"APK\",\"link_url\":\"https://github.com/example/app/releases/\"}]}";
		Check("store: a release page under APK is not installed", Store.ApkFromDetail(releaseUnderApk).Length == 0, Store.ApkFromDetail(releaseUnderApk));
		string multiFlag = "{\"urls\":[{\"provider\":\"APK\",\"is_multi_url\":true,\"link_url\":\"https://cdn.sidequestvr.com/file/5/app.apk\"}]}";
		Check("store: a multi file flag stays a page", Store.ApkFromDetail(multiFlag).Length == 0, Store.ApkFromDetail(multiFlag));
		string insecure = "{\"urls\":[{\"provider\":\"APK\",\"link_url\":\"http://example.com/a.apk\"}]}";
		Check("store: an insecure link is not installed", Store.ApkFromDetail(insecure).Length == 0, Store.ApkFromDetail(insecure));
		Check("store: a page-only app has no file", Store.ApkFromDetail("{\"urls\":[]}").Length == 0 && Store.ApkFromDetail(string.Empty).Length == 0 && Store.ApkFromDetail("{not json").Length == 0);
		string dropbox = "{\"urls\":[{\"provider\":\"APK\",\"link_url\":\"https://www.dropbox.com/s/x/test.apk?dl=0\"}]}";
		Check("store: a Dropbox preview link asks for the file", Store.ApkFromDetail(dropbox).Contains("dl=1"), Store.ApkFromDetail(dropbox));

		// The SideQuest button installs the SideQuest VR app from its own catalog
		// entry. The live link changes, so the package name is checked first.
		Store.App sideQuestApp = Store.SideQuest();
		Check("sidequest: the button has its own app", sideQuestApp.Id == Store.SideQuestId && sideQuestApp.Name == "SideQuest" && sideQuestApp.License == "FREE" && sideQuestApp.Url == "https://sidequestvr.com/app/9473", sideQuestApp.Id + " " + sideQuestApp.Name);
		string sideQuestDetail = "{\"packagename\":\"quest.side.vr\",\"versionname\":\"2.3.2\",\"urls\":[{\"provider\":\"APK\",\"extn\":\"apk\",\"link_url\":\"https://cdn.sidequestvr.com/file/4756484/app-release.apk\"}]}";
		Check("sidequest: one APK file is accepted", Store.IsSideQuestDetail(sideQuestDetail), Store.ApkFromDetail(sideQuestDetail));
		Check("sidequest: the version is read", Store.VersionFromDetail(sideQuestDetail) == "2.3.2", Store.VersionFromDetail(sideQuestDetail));
		Check("sidequest: another package is rejected", !Store.IsSideQuestDetail(apkDetail), Store.PackageFromDetail(apkDetail));

		// The row routes INSTALL to the install action and a page-only app to the
		// page. The callbacks are collectors, so no headset and no browser are needed.
		List<string> storeKeys = new List<string>();
		Store.App rowApp = new Store.App
		{
			Id = 1,
			Name = "Test App",
			Author = "Tester",
			Summary = "A test app",
			License = "FREE",
			Url = "https://sidequestvr.com/app/1"
		};
		AppRow rowWith = new AppRow(rowApp, 688, delegate(Store.App a)
		{
			storeKeys.Add("install");
		}, delegate(Store.App a)
		{
			storeKeys.Add("page");
		}, delegate(Store.App a)
		{
			storeKeys.Add("retry");
		});
		rowWith.SetDetail("https://cdn.sidequestvr.com/file/1/test.apk");
		rowWith.Controls.OfType<FlatButton>().First().Press();
		Check("store: INSTALL starts the install action", storeKeys.Contains("install") && !storeKeys.Contains("page"), string.Join(",", storeKeys.ToArray()));
		Store.App pageApp = new Store.App
		{
			Id = 2,
			Name = "Page App",
			Url = "https://sidequestvr.com/app/2"
		};
		AppRow rowPage = new AppRow(pageApp, 688, delegate(Store.App a)
		{
			storeKeys.Add("install");
		}, delegate(Store.App a)
		{
			storeKeys.Add("page");
		}, delegate(Store.App a)
		{
			storeKeys.Add("retry");
		});
		rowPage.SetDetail(string.Empty);
		rowPage.Controls.OfType<FlatButton>().First().Press();
		Check("store: a page-only app falls back to its page", storeKeys.Count((string k) => k == "page") == 1 && storeKeys.Count((string k) => k == "install") == 1, string.Join(",", storeKeys.ToArray()));
		Store.App paidApp = new Store.App
		{
			Id = 3,
			Name = "Paid App",
			License = "PAID",
			Url = "https://sidequestvr.com/app/3"
		};
		AppRow rowPaid = new AppRow(paidApp, 688, delegate(Store.App a)
		{
			storeKeys.Add("install");
		}, delegate(Store.App a)
		{
			storeKeys.Add("page");
		}, delegate(Store.App a)
		{
			storeKeys.Add("retry");
		});
		rowPaid.SetDetail("https://cdn.sidequestvr.com/file/3/paid.apk");
		rowPaid.Controls.OfType<FlatButton>().First().Press();
		Check("store: a paid app has no direct install", paidApp.ApkUrl.Length == 0 && rowPaid.Controls.OfType<FlatButton>().First().Text == "NO FILE" && storeKeys.Count((string k) => k == "page") == 2, string.Join(",", storeKeys.ToArray()));
		// The guided picker: one ready headset is a single click, and the
		// install button always says how many will be used.
		Store.App pickApp = new Store.App
		{
			Id = 5,
			Name = "Picker App",
			License = "FREE",
			Version = "1.0",
			Downloads = 1200
		};
		Headset pickA = new Headset
		{
			Name = "Quest 2",
			Serial = "PICKA",
			State = State.Ready
		};
		Headset pickB = new Headset
		{
			Name = "Quest 3",
			Serial = "PICKB",
			State = State.Ready
		};
		InstallPicker picker = new InstallPicker(pickApp, delegate
		{
			return new List<Headset> { pickA, pickB };
		}, new string[1] { "PICKB" });
		Check("picker: the chosen headset is kept", picker.SelectedSerials.Count == 1 && picker.SelectedSerials[0] == "PICKB", string.Join(",", picker.SelectedSerials.ToArray()));
		Check("picker: install is ready with a headset", picker.CanInstall);
		FlatButton pickAll = picker.Controls.OfType<FlatButton>().First((FlatButton b) => b.Text == "SELECT ALL");
		pickAll.Press();
		Check("picker: select all picks every headset", picker.SelectedSerials.Count == 2, string.Join(",", picker.SelectedSerials.ToArray()));
		Check("picker: the install button names the count", picker.Controls.OfType<FlatButton>().Any((FlatButton b) => b.Text == "INSTALL ON 2 HEADSETS"), picker.Controls.OfType<FlatButton>().First((FlatButton b) => b.Text.StartsWith("INSTALL")).Text);
		picker.Dispose();
		InstallPicker pickerOne = new InstallPicker(pickApp, delegate
		{
			return new List<Headset> { pickA };
		}, new string[0]);
		Check("picker: one headset is picked for you", pickerOne.SelectedSerials.Count == 1 && pickerOne.SelectedSerials[0] == "PICKA" && pickerOne.CanInstall, string.Join(",", pickerOne.SelectedSerials.ToArray()));
		pickerOne.Dispose();
		InstallPicker pickerNone = new InstallPicker(pickApp, delegate
		{
			return new List<Headset>();
		}, new string[0]);
		Check("picker: no headset says what to do", !pickerNone.CanInstall && pickerNone.Controls.OfType<FlowLayoutPanel>().First().Controls.Count == 1);
		pickerNone.Dispose();
		float pickerScale = Theme.S;
		Rectangle pickerArea = Screen.PrimaryScreen.WorkingArea;
		float pickerMax = Math.Min(1.5f, Math.Min(((float)pickerArea.Height - 16f) / 500f, ((float)pickerArea.Width - 16f) / 560f));
		Theme.S = Math.Max(0.75f, pickerMax);
		InstallPicker pickerBig = new InstallPicker(pickApp, delegate
		{
			return new List<Headset> { pickA, pickB };
		}, new string[0]);
		Check("layout: the headset picker fits the screen", pickerBig.Width <= pickerArea.Width && pickerBig.Height <= pickerArea.Height, pickerBig.Size + " vs " + pickerArea.Size);
		pickerBig.Dispose();
		Theme.S = pickerScale;

		// The terminal downloads first, then shows its own copy percent.
		string script = Terminal.Script(new List<Headset> { pickA }, "Test App", "https://example.com/app.apk");
		Check("terminal: the download and copy progress are shown", script.Contains("INSTALLING: Test App") && script.Contains("curl -L --fail") && script.Contains("--max-time 900") && script.Contains("%CURL%") && script.Contains(AppInfo.UserAgent) && script.Contains("download.failed") && script.Contains("push -p") && script.Contains("FINISHED") && script.Contains("10 seconds"));
		// System updates. The button sends one exact pm command, and the headset's
		// disabled list is the only thing that says what the state is.
		Check("updates: the stop command is exact", Tools.StopUpdatesCommand == "pm disable-user --user 0 com.oculus.updater", Tools.StopUpdatesCommand);
		Check("updates: the allow command is exact", Tools.AllowUpdatesCommand == "pm enable --user 0 com.oculus.updater", Tools.AllowUpdatesCommand);
		Check("updates: the state read targets user 0", Tools.DisabledListCommand == "pm list packages -d --user 0", Tools.DisabledListCommand);
		Check("updates: a stopped updater is found", Tools.UpdatesStoppedIn("package:com.oculus.updater\npackage:com.other.app"));
		Check("updates: a similar package is not the updater", !Tools.UpdatesStoppedIn("package:com.oculus.updater2\npackage:com.oculus.updater.helper"));
		Check("version: the app reports 4.0.26", typeof(AppInfo).Assembly.GetName().Version.ToString() == AppInfo.Version + ".0" && AppInfo.UserAgent == "QuestApkInstaller/4.0.26", AppInfo.UserAgent);
		Check("terminal: the app checks the file before the headsets", script.Contains("download.done") && script.Contains("go.txt") && script.Contains("stop.txt") && script.Contains(":notapk"));
		Check("terminal: the download banner has no shell operator", script.Contains("LIVE DOWNLOAD AND INSTALL") && !script.Contains("LIVE DOWNLOAD & INSTALL"), "banner escaped");

		// The finish screen used to freeze the code because the ring stopped. The
		// rain timer must stay on after Run(false) and stop only when the panel
		// closes. The head must move down, never up.
		Ring testRing = new Ring();
		testRing.Start();
		bool rainStarted = testRing.Flowing;
		testRing.Spin(on: false);
		bool rainFinish = testRing.Flowing;
		testRing.Stop();
		bool rainStopped = !testRing.Flowing;
		Check("ring: finishing a run keeps the rain timer on", rainStarted && rainFinish && rainStopped, rainStarted + " " + rainFinish + " " + rainStopped);
		testRing.Dispose();
		bool down = true;
		bool everyColumn = true;
		for (int column = 0; column < 6; column++)
		{
			bool columnMoves = false;
			for (int tick = 0; tick < 20; tick++)
			{
				int a = Ring.RainOffset(tick, column);
				int b = Ring.RainOffset(tick + 1, column);
				down = down && b >= a;
				columnMoves = columnMoves || b > a;
			}
			everyColumn = everyColumn && columnMoves;
		}
		Check("ring: the rain head moves down", down && everyColumn, down + " " + everyColumn);
		string manual = Terminal.Script(new List<Headset> { pickA }, "Test App", null);
		Check("terminal: a manual APK has no download step", !manual.Contains("download.failed") && !manual.Contains("%CURL%") && !manual.Contains("download.done") && !manual.Contains("go.txt"), manual.Contains("download.failed") ? "download step present" : "clean");
		string batch = Terminal.Command(@"C:\a b\install.bat");
		Check("terminal: the batch starts by full path", batch == "/d /s /c \"\"C:\\a b\\install.bat\"\"", batch);

		int pagesBefore = storeKeys.Count((string k) => k == "page");
		System.Reflection.MethodInfo click = typeof(AppRow).GetMethod("OnMouseClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
		click.Invoke(rowWith, new object[] { new MouseEventArgs(MouseButtons.Left, 1, 5, 10, 0) });
		Check("store: a row click installs when a file is ready", storeKeys.Count((string k) => k == "install") == 2, string.Join(",", storeKeys.ToArray()));
		click.Invoke(rowPage, new object[] { new MouseEventArgs(MouseButtons.Left, 1, 5, 10, 0) });
		Check("store: a row click opens the page when there is no file", storeKeys.Count((string k) => k == "page") == pagesBefore + 1, string.Join(",", storeKeys.ToArray()));
		List<string> failKeys = new List<string>();
		Store.App failApp = new Store.App
		{
			Id = 4,
			Name = "Failed App",
			Url = "https://sidequestvr.com/app/4"
		};
		AppRow rowFail = new AppRow(failApp, 688, delegate(Store.App a)
		{
		}, delegate(Store.App a)
		{
		}, delegate(Store.App a)
		{
			failKeys.Add("retry");
		});
		rowFail.SetFailure();
		Check("store: a failed check says so", rowFail.Controls.OfType<FlatButton>().First().Text == "CHECK FAILED", rowFail.Controls.OfType<FlatButton>().First().Text);
		rowFail.Controls.OfType<FlatButton>().First().Press();
		Check("store: a failed check can retry", failKeys.Contains("retry"), string.Join(",", failKeys.ToArray()));
		TargetChip chipShot = new TargetChip(new Headset
		{
			Name = "Quest 2",
			Serial = "1WMHHB633D2206",
			State = State.Ready
		}, on: true, delegate
		{
		});
		SaveShot(chipShot, "qai21-store-target.png");
		SaveShot(rowWith, "qai21-store-install.png");
		SaveShot(rowPage, "qai21-store-page.png");
		chipShot.Dispose();
		rowWith.Dispose();
		rowPage.Dispose();
		rowPaid.Dispose();
		rowFail.Dispose();

		RootInfo info = new RootInfo();
		string props = "noise\n@M\nhollywood\n@N\nQuest 2\n@A\n14\n@B\n52371960023100150\n@D\nSQ3A.260915.012\n@V\ngreen\n@L\n1\n@T\nlocked\n@Y\nenforcing\n@Z\n1.0\n@C\nreleases-oculus-14.0-v210\n@R\n@S\n";
		Root.ParseIdentity(props, info);
		Check("firmware: model code is read", info.Model == "hollywood", info.Model);
		Check("firmware: model name is read", info.ModelName == "Quest 2", info.ModelName);
		Check("firmware: full build is read", info.Build == "52371960023100150", info.Build);
		Check("firmware: display id is read", info.Firmware == "SQ3A.260915.012", info.Firmware);
		Check("firmware: locked bootloader is read", info.Boot == "locked", info.Boot);
		Check("firmware: verified boot state is read", info.Verified == "green", info.Verified);
		Check("firmware: vbmeta state is read", info.Vbmeta == "locked", info.Vbmeta);
		Check("firmware: verity mode is read", info.Verity == "enforcing", info.Verity);
		Check("firmware: AVB version is read", info.Avb == "1.0", info.Avb);
		Check("firmware: release branch is read", info.Branch == "releases-oculus-14.0-v210", info.Branch);
		Check("firmware: an empty rollback index is not measured", info.RollbackIndex == "not reported", info.RollbackIndex);
		Check("firmware: model name maps to a code", Root.CodeFromName("Quest 2") == "hollywood" && Root.CodeFromName("Quest 3S") == "panther" && Root.CodeFromName("Quest Pro") == "seacliff");
		Check("firmware: a different name maps to a different code", Root.CodeFromName("Quest 3") == "eureka" && Root.CodeFromName("Quest 2") != "eureka");
		Check("firmware: a name and code mismatch is caught", Root.NameMismatch("hollywood", "Quest 3") && !Root.NameMismatch("hollywood", "Quest 2") && !Root.NameMismatch("hollywood", ""));

		data.Changes = new List<string> { "Quest 2: 52371960014100150 -> 52371960023100150 (raised)" };
		data.LastChange = "2026-12-13 12:00 - Quest 2 change";
		RootInfo demo = new RootInfo
		{
			Model = "hollywood",
			ModelName = "Quest 2",
			Android = "14",
			Build = "52371960023100150",
			Newest = blocked.Ceiling,
			Status = blocked.Status,
			Method = blocked.Method,
			Data = data,
			Compat = blocked,
			DataOrigin = data.Origin,
			CheckedOn = data.Verified.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
			Verified = "green",
			Boot = "locked",
			Battery = "94%",
			Storage = "102.8 GB free",
			FreeMb = 105000L,
			Cable = true,
			Pc = "ADB: version 1.0.41",
			Ptc = Firmware.PtcOff,
			Branch = "releases-oculus-14.0-v210",
			Avb = "1.0",
			Vbmeta = "locked",
			Verity = "enforcing",
			RollbackIndex = "not reported",
			Prep = new List<string> { "[PASS] USB cable: in." }
		};
		string dashboard = Root.DashboardText(demo);
		Check("dashboard: shows the model", dashboard.Contains("Quest 2 (hollywood)"), dashboard);
		Check("dashboard: shows the detected firmware", dashboard.Contains("52371960023100150"), dashboard);
		Check("dashboard: shows the confirmed ceiling", dashboard.Contains("52371960014100150"), dashboard);
		Check("dashboard: shows the status", dashboard.Contains("UNSUPPORTED"), dashboard);
		Check("dashboard: shows the method", dashboard.Contains("Kugel"), dashboard);
		Check("dashboard: shows a source link", dashboard.Contains("https://github.com/Lumince/singularity/releases"), dashboard);
		Check("dashboard: shows the verification date", dashboard.Contains("2026-12-13"), dashboard);
		Check("dashboard: shows the guide as an independent source", dashboard.Contains("Root guide") && dashboard.Contains("guides.mxr.lol") && dashboard.Contains("OUTDATED"), dashboard);
		Check("dashboard: shows the guide date in UTC", dashboard.Contains("published 2026-09-24"), dashboard);
		Check("dashboard: shows the confirmation count", dashboard.Contains("CONFIRMATION") && dashboard.Contains("1 current independent publisher lists the ceiling build"), dashboard);
		Check("dashboard: shows a build change", dashboard.Contains("CHANGE") && dashboard.Contains("raised"), dashboard);
		Check("dashboard: shows a next step", dashboard.Contains("NEXT STEP"), dashboard);
		Check("dashboard: shows the rollback status", dashboard.Contains("ROLLBACK") && dashboard.Contains("PUBLIC RELEASE TOO NEW"), dashboard);
		Check("dashboard: shows the user-reported PTC", dashboard.Contains("PTC: OFF"), dashboard);

		Check("safety: no non-supported result can root", !supported.Supported || (supported.Status == "SUPPORTED" && blocked.Supported == false && experimental.Supported == false && stale.Supported == false && shortBuild.Supported == false && otherModel.Supported == false));

		string safe = Root.SafeReport(demo, new Headset
		{
			Serial = "1WMHHB633D2206",
			Name = "Quest 2"
		});
		Check("report: names the read-only rule", safe.Contains("Read-only"), safe);
		Check("report: has recovery limits", safe.Contains("No downgrade") && safe.Contains("factory reset"), safe);
		Check("report: has the preparation section", safe.Contains("PREPARATION CHECK"), safe);
		Check("report: has the change row", safe.Contains("CHANGE") && safe.Contains("raised"), safe);
		Check("report: has the firmware rollback limit", safe.Contains("FIRMWARE ROLLBACK") && safe.Contains("No firmware is downloaded"), safe);
		Check("report: has the AVB fields", safe.Contains("AVB: 1.0") && safe.Contains("Rollback index: not reported"), safe);

		// Every dashboard button. The callback is a collector, so no browser or
		// clipboard is touched.
		List<string> keys = new List<string>();
		CompatCard card = new CompatCard(demo, 688, delegate(string k)
		{
			keys.Add(k);
		});
		PressAll(card);
		Check("buttons: the dashboard has three buttons", card.Controls.OfType<FlatButton>().Count() == 3, card.Controls.OfType<FlatButton>().Count().ToString());
		Check("buttons: Refresh data sends compat-refresh", keys.Contains("compat-refresh"), string.Join(", ", keys.ToArray()));
		Check("buttons: Copy dashboard sends compat-copy", keys.Contains("compat-copy"));
		Check("buttons: Project page sends project", keys.Contains("project"));

		// Recovery Center content, links and buttons.
		List<ToolCard> recoveryCards = Recovery.Cards(688, delegate(string k)
		{
			keys.Add("recovery:" + k);
		});
		Check("recovery: eight cards are present", recoveryCards.Count == 8, recoveryCards.Count.ToString());
		foreach (ToolCard recoveryCard in recoveryCards)
		{
			PressAll(recoveryCard);
		}
		string recoveryKeys = string.Join(",", keys.Where((string k) => k.StartsWith("recovery:", StringComparison.Ordinal)).ToArray());
		Check("recovery: every official link button works", recoveryKeys.Contains("recovery:help") && recoveryKeys.Contains("recovery:factory") && recoveryKeys.Contains("recovery:update-tool") && recoveryKeys.Contains("recovery:adb") && recoveryKeys.Contains("recovery:device") && recoveryKeys.Contains("recovery:drivers") && recoveryKeys.Contains("recovery:android") && recoveryKeys.Contains("recovery:ptc") && recoveryKeys.Contains("recovery:rollback-doc"), recoveryKeys);
		Check("recovery: copy button works", recoveryKeys.Contains("recovery:copy"));
		Check("recovery: every link is https", new[] { "help", "factory", "update-tool", "update-info", "ptc", "rollback-doc", "adb", "device", "drivers", "android" }.All((string k) => Recovery.Url(k).StartsWith("https://", StringComparison.Ordinal)));
		string recoveryText = Recovery.Report();
		Check("recovery: the report has the data loss warning", recoveryText.Contains("erases all data"), recoveryText);
		Check("recovery: the report has the boot steps", recoveryText.Contains("BOOT SCREEN") && recoveryText.Contains("power and volume"), recoveryText);
		Check("recovery: the report has ADB and USB help", recoveryText.Contains("ADB TROUBLESHOOTING") && recoveryText.Contains("USB TROUBLESHOOTING"), recoveryText);
		Check("recovery: the report has soft brick and hardware", recoveryText.Contains("SOFT BRICK") && recoveryText.Contains("HARDWARE FAILURE"), recoveryText);
		Check("recovery: the report has the official links", new[] { Recovery.HelpUrl, Recovery.FactoryUrl, Recovery.UpdateToolUrl, Recovery.PtcUrl, Recovery.RollbackDocsUrl, Recovery.AdbUrl, Recovery.DeviceUrl, Recovery.DriversUrl, Recovery.AndroidUrl }.All((string u) => recoveryText.Contains(u)), recoveryText);
		Check("recovery: uses the official findings, not a PTC rollback", recoveryText.Contains("OFFICIAL UPDATE AND RESTORATION") && recoveryText.Contains("Public Test Channel") && recoveryText.Contains("current public release") && recoveryText.Contains("not a build picker") && !recoveryText.Contains("only official rollback") && !recoveryText.Contains("only exception"), recoveryText);
		Check("recovery: no recovery is promised", recoveryText.Contains("not guaranteed") && recoveryText.Contains("cannot be undone"), recoveryText);
		Check("recovery: no destructive action is offered", !recoveryText.Contains("Flash") && !recoveryText.Contains("Unlock the bootloader") && !recoveryText.Contains("Erase now"), recoveryText);

		// Firmware and rollback section. The headset state is a demo; the policy
		// and the official links are the same strings the app shows.
		Headset fh = new Headset
		{
			Serial = "1WMHHB633D2206",
			Name = "Quest 2"
		};
		RootInfo supportedInfo = new RootInfo
		{
			Model = "hollywood",
			ModelName = "Quest 2",
			Build = "52371960014100150",
			Firmware = "SQ3A.260915.012",
			Android = "14",
			Boot = "locked",
			Verified = "green",
			Root = "no",
			Status = "SUPPORTED",
			Supported = true,
			Method = supported.Method,
			Newest = "52371960014100150",
			Data = data,
			Compat = supported,
			DataOrigin = data.Origin,
			CheckedOn = data.Verified.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
			Battery = "94%",
			Storage = "102.8 GB free",
			FreeMb = 105000L,
			Cable = true,
			Pc = "ADB: version 1.0.41",
			Ptc = Firmware.PtcOff
		};
		RootInfo shortInfo = new RootInfo
		{
			Model = "hollywood",
			ModelName = "Quest 2",
			Build = "5237196001410015",
			Boot = "locked",
			Verified = "green",
			Status = shortBuild.Status,
			Data = data,
			Compat = shortBuild,
			Battery = "94%",
			FreeMb = 105000L,
			Ptc = Firmware.PtcOn
		};
		RootInfo staleInfo = new RootInfo
		{
			Model = "hollywood",
			ModelName = "Quest 2",
			Build = "52371960014100150",
			Boot = "locked",
			Verified = "green",
			Status = stale.Status,
			Data = data,
			Compat = stale,
			Battery = "94%",
			FreeMb = 105000L,
			Ptc = Firmware.PtcOn
		};
		string target = "52371960014100150";
		FirmwareDecision unknownDecision = Firmware.Decide(demo, Firmware.PtcUnknown);
		FirmwareDecision onDecision = Firmware.Decide(demo, Firmware.PtcOn);
		FirmwareDecision offDecision = Firmware.Decide(demo, Firmware.PtcOff);
		FirmwareDecision supportedDecision = Firmware.Decide(supportedInfo, Firmware.PtcOff);
		Check("decision: unknown PTC asks for verification", unknownDecision.Status == FirmwareDecision.StatusVerify && unknownDecision.Detail.Contains("ADB does not expose PTC"), unknownDecision.Detail);
		Check("decision: PTC ON is not a downgrade route", onDecision.Status == FirmwareDecision.StatusNoOfficial && onDecision.Headline.Contains("not a downgrade route") && onDecision.Detail.Contains("not a build picker"), onDecision.Detail);
		Check("decision: PTC OFF is the public line and too new", offDecision.Status == FirmwareDecision.StatusPublicTooNew && offDecision.Detail.Contains("PTC is OFF") && offDecision.Detail.Contains("older build"), offDecision.Detail);
		Check("decision: the target is exact", offDecision.Target == target, offDecision.Target);
		Check("decision: no route selects an older build", !offDecision.CanDowngrade && Firmware.Policy.Contains("not a build picker"), Firmware.Policy);
		Check("decision: a supported build needs no rollback", supportedDecision.Status == FirmwareDecision.StatusNoOfficial && supportedDecision.Headline.Contains("No rollback is needed"), supportedDecision.Status);
		Check("decision: a stale list needs verification", Firmware.Decide(staleInfo, Firmware.PtcOn).Status == FirmwareDecision.StatusVerify);
		Check("decision: a short build needs verification", Firmware.Decide(shortInfo, Firmware.PtcOff).Status == FirmwareDecision.StatusVerify);
		HashSet<string> allStatuses = new HashSet<string>
		{
			unknownDecision.Status,
			onDecision.Status,
			offDecision.Status,
			supportedDecision.Status
		};
		Check("decision: only the three supported labels are returned", allStatuses.Count == 3 && allStatuses.Contains(FirmwareDecision.StatusPublicTooNew) && allStatuses.Contains(FirmwareDecision.StatusNoOfficial) && allStatuses.Contains(FirmwareDecision.StatusVerify), string.Join(" | ", allStatuses.ToArray()));
		Check("decision: the policy rejects PTC as a route", Firmware.Policy.Contains("PTC opt-out") && Firmware.Policy.Contains("not a build picker") && Firmware.Policy.Contains("No Meta page documents"), Firmware.Policy);
		Check("decision: no text offers a downgrade", !Firmware.Policy.Contains("downgrade is possible"), Firmware.Policy);
		Check("PTC: on, off and unknown are normalized", Firmware.NormalizePtc(" ON ") == Firmware.PtcOn && Firmware.NormalizePtc("Off") == Firmware.PtcOff && Firmware.NormalizePtc("maybe") == Firmware.PtcUnknown && Firmware.NormalizePtc(null) == Firmware.PtcUnknown);
		Check("PTC: the labels are plain", Firmware.PtcLabel("on") == "ON" && Firmware.PtcLabel("off") == "OFF" && Firmware.PtcLabel("") == "UNKNOWN");
		Check("PTC: the note says ADB cannot read it", Firmware.PtcNote.Contains("ADB does not expose it") && Firmware.PtcNote.Contains("Meta Horizon"), Firmware.PtcNote);
		Check("PTC: the note rejects opt-out as a route", Firmware.PtcNote.Contains("not a downgrade route") && Firmware.PtcNote.Contains("current public release"), Firmware.PtcNote);

		MetaReleaseInfo meta = MetaRelease.Parse("<meta name=\"description\" content=\"Week of November 9, 2026 Meta Quest build v2.10 release notes\">");
		Check("meta: the official version is parsed", meta.Ok && meta.Version == "v2.10" && meta.Date == "November 9, 2026", meta.Version + " / " + meta.Date);
		Check("meta: an empty page is an error", !MetaRelease.Parse(string.Empty).Ok && MetaRelease.Parse(string.Empty).Error.Length > 0);
		Check("meta: a page without a release is not guessed", !MetaRelease.Parse("<html>no release here</html>").Ok);
		Check("meta: the exact public build is never claimed", MetaRelease.Text().Contains("NOT PUBLISHED") && MetaRelease.Text().Contains("will not guess"), MetaRelease.Text());
		string evidence = Firmware.BuildEvidenceText(demo);
		Check("build evidence: has both exact builds", evidence.Contains("52371960023100150") && evidence.Contains(target), evidence);
		Check("build evidence: both are v2.10 and the current is newer", evidence.Contains("v2.10.0") && evidence.Contains("2026-11-16") && evidence.Contains("2026-12-07") && evidence.Contains("current build the newer"), evidence);
		Check("build evidence: the archive is not called official", evidence.Contains("not Meta") && evidence.Contains("not used for installation") && evidence.Contains("Exact official public build list: not published"), evidence);
		string ota = Firmware.OtaText(Firmware.PtcOff);
		Check("OTA: the update tool is described honestly", ota.Contains("checks that the software is up to date") && ota.Contains("does not document a version selector"), ota);
		Check("OTA: factory reset is not called a downgrade", ota.Contains("Factory reset") && ota.Contains("does not document it as a firmware downgrade"), ota);
		Check("OTA: PTC is OFF and not a route", ota.Contains("PTC (Public Test Channel) is OFF") && ota.Contains("cannot choose 52371960014100150") && ota.Contains("not a route"), ota);
		Check("OTA: PTC ON is not a route either", Firmware.OtaText(Firmware.PtcOn).Contains("PTC (Public Test Channel) is ON") && Firmware.OtaText(Firmware.PtcOn).Contains("cannot choose 52371960014100150") && Firmware.OtaText(Firmware.PtcOn).Contains("not a build picker"), Firmware.OtaText(Firmware.PtcOn));
		Check("OTA: no official route is claimed", ota.Contains("no documented official route can install 52371960014100150"), ota);

		string backupDir = Path.Combine(Path.GetTempPath(), "qai-backup-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(Path.Combine(backupDir, "com.test.app"));
		File.WriteAllText(Path.Combine(backupDir, "com.test.app", "base.apk"), "test apk");
		BackupCheck backup = Firmware.CheckBackup(backupDir);
		Check("backup: a folder with files is verified", backup.Verified && backup.Apps == 1 && backup.Files == 1 && backup.Bytes > 0 && backup.Text.Contains("[PASS]"), backup.Text);
		string zeroDir = Path.Combine(backupDir, "com.zero.app");
		Directory.CreateDirectory(zeroDir);
		File.WriteAllText(Path.Combine(zeroDir, "base.apk"), string.Empty);
		BackupCheck zeroBackup = Firmware.CheckBackup(zeroDir);
		Check("backup: a zero-byte APK is not verified", !zeroBackup.Verified && zeroBackup.Text.Contains("[WARN]"), zeroBackup.Text);
		BackupCheck missingBackup = Firmware.CheckBackup(backupDir + "-missing");
		Check("backup: a missing folder is not verified", !missingBackup.Verified && missingBackup.Text.Contains("[WARN]"));
		Check("backup: no serial means no claim", Firmware.BackupText(null).Contains("cannot verify"));
		try
		{
			Directory.Delete(backupDir, recursive: true);
		}
		catch (Exception)
		{
		}

		string supportedText = Firmware.SupportedText();
		Check("firmware: the supported text has the exact target", supportedText.Contains(target), supportedText);
		Check("firmware: the supported text offers no download", supportedText.Contains("no rollback decision"), supportedText);
		string diag = Firmware.Diagnostics(demo, fh);
		Check("diagnostics: has ADB, USB, boot and battery", diag.Contains("ADB:") && diag.Contains("USB:") && diag.Contains("Bootloader: locked") && diag.Contains("Verified boot: green") && diag.Contains("Battery: 94%"), diag);
		Check("diagnostics: has the AVB fields", diag.Contains("AVB version: 1.0") && diag.Contains("vbmeta device state: locked") && diag.Contains("verity mode: enforcing"), diag);
		Check("diagnostics: does not claim the rollback index", diag.Contains("Rollback index: not reported") && diag.Contains("not measured"), diag);
		Check("diagnostics: shows the user PTC answer", diag.Contains("PTC: OFF") && diag.Contains("user-confirmed") && diag.Contains("ADB does not expose it"), diag);
		Check("diagnostics: has the backup check", diag.Contains("Backup:"), diag);
		Check("diagnostics: is read-only", diag.Contains("READ-ONLY"), diag);
		Check("diagnostics: flags a short build", Firmware.Diagnostics(shortInfo, fh).Contains("same 16 or 17 digit length"), Firmware.Diagnostics(shortInfo, fh));
		string firmwareReport = Firmware.Report(demo, fh);
		Check("firmware: the report has the decision", firmwareReport.Contains("DECISION: " + offDecision.Status) && firmwareReport.Contains("Can select an older build: NO"), firmwareReport);
		Check("firmware: the report has the official links", firmwareReport.Contains(Firmware.Url("ptc")) && firmwareReport.Contains(Firmware.Url("avb")) && firmwareReport.Contains(Firmware.Url("release-notes")) && firmwareReport.Contains(Firmware.Url("factory-reset")), firmwareReport);
		Check("firmware: the report has the confirmed PTC status", firmwareReport.Contains("PTC status (user-confirmed): OFF") && firmwareReport.Contains("PTC is OFF"), firmwareReport);
		Check("firmware: the report has the OTA findings", firmwareReport.Contains("OFFICIAL OTA AND RESTORATION") && firmwareReport.Contains("no documented official route"), firmwareReport);
		Check("firmware: the report has the build evidence", firmwareReport.Contains("BUILD EVIDENCE") && firmwareReport.Contains("52371960014100150") && firmwareReport.Contains("v2.10.0"), firmwareReport);
		Check("firmware: the report offers no downgrade", firmwareReport.Contains("No factory reset") && !firmwareReport.Contains("will downgrade"), firmwareReport);
		Check("firmware: every link is https", new[] { "ptc", "ptc-official", "update-tool", "update-help", "update-tool-about", "support", "factory-reset", "recovery", "release-notes", "avb", "guide" }.All((string k) => Firmware.Url(k).StartsWith("https://", StringComparison.Ordinal)));
		Check("firmware: the no-headset page still shows the policy", Firmware.Cards(null, null, Firmware.PtcUnknown, 688, delegate
		{
		}).Count == 9 && Firmware.Report(null, null).Contains("not read"), "no headset");
		Check("diagnostics: no headset is named", Firmware.Diagnostics(null, null).Contains("No headset reading"), Firmware.Diagnostics(null, null));
		List<string> fkeys = new List<string>();
		List<ToolCard> fcards = Firmware.Cards(demo, fh, Firmware.PtcOff, 688, delegate(string k)
		{
			fkeys.Add(k);
		});
		Check("firmware: nine cards are present", fcards.Count == 9, fcards.Count.ToString());
		foreach (ToolCard fcard in fcards)
		{
			PressAll(fcard);
		}
		string fk = string.Join(",", fkeys.ToArray());
		Check("firmware: every new button works", fk.Contains("ptc") && fk.Contains("ptc-on") && fk.Contains("ptc-off") && fk.Contains("ptc-unknown") && fk.Contains("meta-refresh") && fk.Contains("release-notes") && fk.Contains("backup-check") && fk.Contains("firmware-refresh") && fk.Contains("copy-diag") && fk.Contains("copy-firmware") && fk.Contains("compat-refresh") && fk.Contains("copy-compat") && fk.Contains("recovery") && fk.Contains("doctor") && fk.Contains("guide") && fk.Contains("avb") && fk.Contains("factory-reset") && fk.Contains("ptc-official"), fk);

		// Layout at several scales. The app is a fixed window that scales to the
		// screen; these checks cover the cards at 75% to 150%.
		float startScale = Theme.S;
		foreach (float scale in new[] { 0.75f, 1f, 1.25f, 1.5f })
		{
			Theme.S = scale;
			int width = (int)Math.Round(688f * scale);
			CompatCard scaledCard = new CompatCard(demo, width, delegate
			{
			});
			bool fits = scaledCard.Width > 0 && scaledCard.Height > 0;
			foreach (Control control in scaledCard.Controls)
			{
				fits = fits && control.Right <= scaledCard.Width && control.Bottom <= scaledCard.Height && control.Width > 40;
			}
			Check("layout: dashboard fits at " + (int)(scale * 100f) + "%", fits, scaledCard.Width + "x" + scaledCard.Height);
			foreach (ToolCard recoveryCard2 in Recovery.Cards(width, delegate
			{
			}))
			{
				bool fits2 = recoveryCard2.Width > 0 && recoveryCard2.Height > 0;
				foreach (Control control2 in recoveryCard2.Controls)
				{
					fits2 = fits2 && control2.Right <= recoveryCard2.Width && control2.Bottom <= recoveryCard2.Height && control2.Width > 20;
				}
				Check("layout: recovery card fits at " + (int)(scale * 100f) + "%", fits2, recoveryCard2.Width + "x" + recoveryCard2.Height);
			}
			foreach (ToolCard firmwareCard in Firmware.Cards(demo, fh, Firmware.PtcOff, width, delegate
			{
			}))
			{
				bool fits3 = firmwareCard.Width > 0 && firmwareCard.Height > 0;
				foreach (Control control3 in firmwareCard.Controls)
				{
					fits3 = fits3 && control3.Right <= firmwareCard.Width && control3.Bottom <= firmwareCard.Height && control3.Width > 20;
				}
				Check("layout: firmware card fits at " + (int)(scale * 100f) + "%", fits3, firmwareCard.Width + "x" + firmwareCard.Height);
			}
		}
		Theme.S = startScale;

		int measuredHeight;
		using (var font = Theme.F(8.5f, bold: false))
		{
			measuredHeight = TextRenderer.MeasureText(safe, font, new Size(688 - Theme.P(32f), 20000), TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak).Height;
		}
		ToolCard reportCard = new ToolCard("SAFE ROOT REPORT", safe, string.Empty, new string[0][], delegate
		{
		}, 688);
		Check("layout: report card height covers the full text", reportCard.Height >= measuredHeight + Theme.P(60f), reportCard.Height + " vs " + measuredHeight);

		// The full window must fit the screen at the current Windows scale.
		float keepScale = Theme.S;
		using (MainForm form = new MainForm())
		{
			Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
			Check("layout: the main window fits this screen", form.ClientSize.Width > 0 && form.ClientSize.Height > 0 && form.ClientSize.Width <= workingArea.Width && form.ClientSize.Height <= workingArea.Height, form.ClientSize + " vs " + workingArea.Size);
		}
		Theme.S = keepScale;

		SaveShot(card, "qai-dashboard.png");
		SaveShot(reportCard, "qai-report.png");
		SaveShot(recoveryCards[0], "qai-recovery-read.png");
		SaveShot(recoveryCards[1], "qai-recovery-rollback.png");
		SaveShot(recoveryCards[6], "qai-recovery-brick.png");
		SaveShot(fcards[0], "qai19-firmware-decision.png");
		SaveShot(fcards[1], "qai19-firmware-ptc.png");
		SaveShot(fcards[3], "qai19-firmware-public.png");
		SaveShot(fcards[5], "qai19-firmware-diagnostics.png");
		SaveShot(fcards[6], "qai19-firmware-recovery.png");
		SaveShot(fcards[7], "qai19-firmware-blocked.png");
	}

	private static void PressAll(Control parent)
	{
		foreach (FlatButton button in parent.Controls.OfType<FlatButton>().ToList())
		{
			button.Press();
		}
	}

	private static string Guide(string quest2, string date)
	{
		return "# Root Your Meta Quest with Singularity\nProject and official documentation were checked on **" + date + "**.\n\n### Project's confirmed latest builds on " + date + "\n| Headset | Project name | Incremental build |\n| --- | --- | --- |\n| Quest Pro | Seacliff | `51503870024400340` |\n| Quest 3 | Eureka | `52433670036000520` |\n| Quest 3S | Panther | `3814840024700610` |\n| Quest 2 | Hollywood | `" + quest2 + "` |\n";
	}

	private static void SaveShot(Control control, string name)
	{
		try
		{
			using (Bitmap bitmap = new Bitmap(control.Width, control.Height))
			{
				control.DrawToBitmap(bitmap, new Rectangle(0, 0, control.Width, control.Height));
				bitmap.Save(Path.Combine(Path.GetTempPath(), name), System.Drawing.Imaging.ImageFormat.Png);
			}
		}
		catch (Exception)
		{
		}
	}

	private static void Check(string name, bool ok, string detail = "")
	{
		if (ok)
		{
			passed++;
			lines.Add("PASS  " + name);
		}
		else
		{
			failed++;
			lines.Add("FAIL  " + name + ((detail.Length > 0) ? ("  [" + detail.Replace("\n", " ") + "]") : string.Empty));
		}
	}

	private static string TwoReleases(string newTag, string newBody, string oldTag, string oldBody)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>
		{
			{ "tag_name", newTag },
			{ "html_url", "https://github.com/Lumince/singularity/releases/tag/" + newTag },
			{ "body", newBody },
			{ "published_at", "2026-12-13T10:00:00Z" },
			{ "prerelease", false },
			{ "draft", false }
		};
		Dictionary<string, object> dictionary2 = new Dictionary<string, object>
		{
			{ "tag_name", oldTag },
			{ "html_url", "https://github.com/Lumince/singularity/releases/tag/" + oldTag },
			{ "body", oldBody },
			{ "published_at", "2026-12-12T22:55:43Z" },
			{ "prerelease", false },
			{ "draft", false }
		};
		JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
		return javaScriptSerializer.Serialize(new object[] { dictionary, dictionary2 });
	}

	private static string Releases(string tag, string body, bool pre, string published, string url)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>
		{
			{ "tag_name", tag },
			{ "html_url", url },
			{ "body", body },
			{ "published_at", published },
			{ "prerelease", pre },
			{ "draft", false }
		};
		JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
		return javaScriptSerializer.Serialize(new object[] { dictionary });
	}
}
