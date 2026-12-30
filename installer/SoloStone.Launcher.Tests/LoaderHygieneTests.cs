using System;
using System.IO;
using System.Linq;
using SoloStone;

static partial class Program
{
    static void LoaderHygieneTests(string temp)
    {
        string root = Path.Combine(temp, "loader-hygiene");
        Directory.CreateDirectory(root);

        // 1. Cache cleanup preserves SoloStoneBoardArt and removes stale loader cache entries (files + dirs).
        string client = Path.Combine(root, "cache-client");
        string cacheDir = Path.Combine(client, "BepInEx", "cache");
        string boardArtDir = Path.Combine(cacheDir, "SoloStoneBoardArt");
        string harmonyDir = Path.Combine(cacheDir, "harmony_cache");
        Directory.CreateDirectory(boardArtDir);
        Directory.CreateDirectory(harmonyDir);
        File.WriteAllText(Path.Combine(boardArtDir, "board_1.png"), "plate");
        File.WriteAllText(Path.Combine(harmonyDir, "patch.bin"), "stale");
        File.WriteAllText(Path.Combine(cacheDir, "chainloader_typeloader.dat"), "stale-types");
        File.SetAttributes(Path.Combine(cacheDir, "chainloader_typeloader.dat"), FileAttributes.ReadOnly);
        string logRoot = Path.Combine(root, "cache-log-root");
        int removed = LoaderHygiene.ClearLoaderCache(client, logRoot);
        Check(removed == 2, "cache cleanup removes stale file and directory");
        Check(Directory.Exists(boardArtDir) && File.ReadAllText(Path.Combine(boardArtDir, "board_1.png")) == "plate",
            "cache cleanup preserves SoloStoneBoardArt app data");
        Check(!Directory.Exists(harmonyDir) && !File.Exists(Path.Combine(cacheDir, "chainloader_typeloader.dat")),
            "cache cleanup deletes stale loader cache dir and read-only file");
        Check(File.Exists(InstallerLog.PathOf(logRoot)) && File.ReadAllText(InstallerLog.PathOf(logRoot)).Contains("Cleared 2 stale loader cache entries"),
            "cache cleanup records summary to installer.log");
        Check(LoaderHygiene.ClearLoaderCache(Path.Combine(root, "missing-client")) == 0,
            "cache cleanup handles missing client/cache gracefully");

        // Symlink inside BepInEx/cache is skipped without deleting target or throwing.
        string victimFile = Path.Combine(root, "victim.txt");
        File.WriteAllText(victimFile, "keep");
        string cacheLink = Path.Combine(cacheDir, "linked-cache.dat");
        if (LinkFile(cacheLink, victimFile, "cache cleanup skips symlinked entry"))
        {
            LoaderHygiene.ClearLoaderCache(client, logRoot);
            Check(File.Exists(victimFile) && File.ReadAllText(victimFile) == "keep",
                "cache cleanup never deletes through symlinked cache entry");
            File.Delete(cacheLink);
        }

        // 2. Stray loader detection.
        string strayClient = Path.Combine(root, "stray-client");
        foreach (string rel in CorePayload) WriteRel(strayClient, rel, "expected");
        WriteRel(strayClient, ".doorstop_version", "4.5.0");
        var expectedWithVersion = CorePayload.Concat(new[] { ".doorstop_version" }).ToArray();
        Check(LoaderHygiene.FindStrayFiles(strayClient, expectedWithVersion).Length == 0,
            "clean client with expected .doorstop_version has no stray files");

        // Custom plugins are allowed and ignored.
        WriteRel(strayClient, "BepInEx/plugins/Custom/MyMod.dll", "user mod");
        Check(LoaderHygiene.FindStrayFiles(strayClient, expectedWithVersion).Length == 0,
            "plugins under BepInEx/plugins/Custom are not flagged as stray");

        // Unexpected files in core, unstripped_corlib, plugins (outside Custom), patchers, and root proxy DLLs are flagged.
        WriteRel(strayClient, "BepInEx/core/OldHarmony.dll", "stray");
        WriteRel(strayClient, "BepInEx/unstripped_corlib/ExtraLib.dll", "stray");
        WriteRel(strayClient, "BepInEx/plugins/OldPlugin.dll", "stray");
        WriteRel(strayClient, "BepInEx/patchers/OldPatcher.dll", "stray");
        WriteRel(strayClient, "version.dll", "proxy");
        WriteRel(strayClient, "winmm.dll", "proxy");
        WriteRel(strayClient, "dwmapi.dll", "proxy");
        string[] stray = LoaderHygiene.FindStrayFiles(strayClient, CorePayload);
        Check(stray.Contains("BepInEx/core/OldHarmony.dll"), "flags stray file in BepInEx/core");
        Check(stray.Contains("BepInEx/unstripped_corlib/ExtraLib.dll"), "flags stray file in BepInEx/unstripped_corlib");
        Check(stray.Contains("BepInEx/plugins/OldPlugin.dll"), "flags stray file in BepInEx/plugins outside Custom");
        Check(stray.Contains("BepInEx/patchers/OldPatcher.dll"), "flags stray file in BepInEx/patchers");
        Check(stray.Contains("version.dll") && stray.Contains("winmm.dll") && stray.Contains("dwmapi.dll"),
            "flags stray root proxy DLLs");
        Check(stray.Contains(".doorstop_version"),
            "flags .doorstop_version when not in expected payload");
        Check(!stray.Any(s => s.Contains("Custom")), "never flags files inside Custom plugins");

        string strayLogRoot = Path.Combine(root, "stray-log-root");
        string warned = null;
        LoaderHygiene.WarnStrayFiles(strayClient, CorePayload, strayLogRoot, m => warned = m);
        Check(warned != null && warned.Contains("Unexpected loader files found") && File.ReadAllText(InstallerLog.PathOf(strayLogRoot)).Contains("OldHarmony.dll"),
            "WarnStrayFiles logs to installer.log and invokes progress warning");

        // 3. NoConfirm diagnostic formatting.
        DateTime launched = new DateTime(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);
        string diagClient = Path.Combine(root, "diag-client");
        WriteRel(diagClient, "winhttp.dll", "doorstop");
        WriteRel(diagClient, "BepInEx/plugins/SoloStone.Plugin.dll", "plugin");
        WriteRel(diagClient, "BepInEx/core/BepInEx.dll", "core");
        WriteRel(diagClient, "BepInEx/patchers/Extra.dll", "patcher");
        WriteRel(diagClient, "BepInEx/cache/chainloader.dat", "cache");
        WriteRel(diagClient, "winmm.dll", "stray-proxy");
        string diagLog = Path.Combine(diagClient, "BepInEx", "LogOutput.log");
        File.WriteAllText(diagLog, "Info: boot\nError: loader boom\nInfo: exiting\n");
        File.SetLastWriteTimeUtc(diagLog, launched.AddSeconds(-30));
        string diag = LoaderHygiene.FormatNoConfirmDiagnostics(diagClient, launched, CorePayload);
        Check(diag.Contains("winhttp.dll=present"), "NoConfirm diagnostics reports winhttp.dll present");
        Check(diag.Contains("doorstop_config.ini=missing"), "NoConfirm diagnostics reports missing doorstop_config.ini");
        Check(diag.Contains("LogOutput.log=stale"), "NoConfirm diagnostics marks stale LogOutput.log");
        Check(diag.Contains("loader boom") && diag.Contains("exiting"), "NoConfirm diagnostics includes error and tail lines");
        Check(diag.Contains("plugins=[SoloStone.Plugin.dll]") && diag.Contains("core=[BepInEx.dll]")
            && diag.Contains("patchers=[Extra.dll]") && diag.Contains("cache=[chainloader.dat]"),
            "NoConfirm diagnostics lists loader directories");
        Check(diag.Contains("strayRootProxies=[winmm.dll]"), "NoConfirm diagnostics lists stray root proxy DLLs");
        Check(diag.Contains("strayLoader=[") && diag.Contains("Extra.dll"), "NoConfirm diagnostics reports stray loader files");

        // Fresh LogOutput.log & capped output for huge logs/dirs.
        File.WriteAllText(diagLog, string.Join("\n", Enumerable.Range(0, 100).Select(i => "line-" + i + " " + new string('x', 80))));
        File.SetLastWriteTimeUtc(diagLog, launched.AddSeconds(5));
        for (int i = 0; i < 30; i++) WriteRel(diagClient, "BepInEx/cache/item_" + i.ToString("D2") + ".dat", "c");
        string diagFresh = LoaderHygiene.FormatNoConfirmDiagnostics(diagClient, launched, CorePayload);
        Check(diagFresh.Contains("LogOutput.log=fresh"), "NoConfirm diagnostics marks fresh LogOutput.log");
        Check(diagFresh.Length < 4096, "NoConfirm diagnostics caps log snippet and listings safely");
        Check(diagFresh.Contains("more)"), "NoConfirm diagnostics truncates large directory listings");

        // 4. Integration with UpdateEngine FinishForward and Undo: clears stale loader cache, preserves board art, warns on stray.
        var f = NewFixture(temp);
        string staleCacheFile = Path.Combine(f.Client, "BepInEx", "cache", "chainloader.dat");
        string boardArtFile = Path.Combine(f.Client, "BepInEx", "cache", "SoloStoneBoardArt", "board_7.png");
        WriteRel(f.Client, "BepInEx/cache/chainloader.dat", "stale");
        WriteRel(f.Client, "BepInEx/cache/SoloStoneBoardArt/board_7.png", "keep-plate");
        WriteRel(f.Client, "BepInEx/plugins/StrayMod.dll", "stray");
        var v2 = BuildRelease(f, "2.0.0");
        var eng = f.Engine();
        string staged = eng.Stage(ZipOf(f, "2.0.0"), v2);
        Check(Directory.Exists(staged), "staged 2.0.0 for hygiene test");
        var swap = eng.Apply(v2, false);
        Check(swap.Outcome == UpdateOutcome.Swapped, "upgrade to 2.0.0 swapped");
        Check(!File.Exists(staleCacheFile), "FinishForward cleared stale BepInEx/cache loader file");
        Check(File.ReadAllText(boardArtFile) == "keep-plate", "FinishForward preserved SoloStoneBoardArt");
        Check(File.ReadAllText(InstallerLog.PathOf(f.Root)).Contains("StrayMod.dll"), "FinishForward warned about stray loader file");

        // 5. Unconfirmed post-upgrade exit 0 handling (no false auto-rollback, actionable guidance when loader never started).
        Check(Health.Classify(false, false, 0) == HealthOutcome.NoEvidence, "exit 0 remains NoEvidence without auto-rollback");
        string reports = Path.Combine(f.Root, "reports");
        Directory.CreateDirectory(reports);
        DateTime startUtc = DateTime.UtcNow;
        string runId = "run-hygiene-1";
        string clientLog = Path.Combine(f.Client, "BepInEx", "LogOutput.log");
        WriteRel(f.Client, "BepInEx/LogOutput.log", "old run");
        File.SetLastWriteTimeUtc(clientLog, startUtc.AddMinutes(-5));
        string guidance = eng.UnconfirmedUpgradeMessage(reports, runId, f.Client, startUtc);
        Check(guidance != null && guidance.Contains("Roll back to 1.0.0") && guidance.Contains("2.0.0") && guidance.Contains("installer.log"),
            "unconfirmed post-upgrade exit 0 with stale log and missing stage surfaces rollback guidance");
        // Fresh LogOutput.log suppresses the loader-never-started rollback nudge.
        File.SetLastWriteTimeUtc(clientLog, startUtc.AddSeconds(1));
        Check(eng.UnconfirmedUpgradeMessage(reports, runId, f.Client, startUtc) == null,
            "fresh LogOutput.log suppresses unconfirmed-upgrade loader nudge");
        // Stale log but valid startup-stage.txt for this run suppresses the nudge.
        File.SetLastWriteTimeUtc(clientLog, startUtc.AddMinutes(-5));
        File.WriteAllLines(Path.Combine(reports, StartupStage.FileName), new[] { runId, StartupStage.Cards });
        Check(eng.UnconfirmedUpgradeMessage(reports, runId, f.Client, startUtc) == null,
            "matching startup-stage.txt suppresses unconfirmed-upgrade loader nudge");
        // Mismatched runId in startup-stage.txt does NOT suppress the nudge.
        File.WriteAllLines(Path.Combine(reports, StartupStage.FileName), new[] { "other-run", StartupStage.Cards });
        Check(eng.UnconfirmedUpgradeMessage(reports, runId, f.Client, startUtc) != null,
            "stale startup-stage.txt from another run does not suppress rollback guidance");

        // Undo also clears stale loader cache and preserves SoloStoneBoardArt.
        WriteRel(f.Client, "BepInEx/cache/undo_stale.dat", "stale-after-swap");
        var hr = eng.ReportHealth(HealthOutcome.Failed, "boom");
        Check(hr.Restored, "Undo restored 1.0.0 after failed health");
        Check(!File.Exists(Path.Combine(f.Client, "BepInEx", "cache", "undo_stale.dat")), "Undo cleared stale BepInEx/cache loader file");
        Check(File.ReadAllText(boardArtFile) == "keep-plate", "Undo preserved SoloStoneBoardArt");
        // After confirmation/undo (no Swapped journal), unconfirmed-upgrade message is null.
        Check(eng.UnconfirmedUpgradeMessage(reports, runId, f.Client, startUtc) == null,
            "no unconfirmed-upgrade guidance when no Swapped journal is active");

        // 6. StageFromDirectory flushes and CopyFresh strips read-only attributes.
        var f2 = NewFixture(temp);
        string srcApp = Path.Combine(f2.Base, "dir-stage-2.0.0");
        WriteAppTree(srcApp, "2.0.0", 15, "plugin 2.0.0", new[] { "NewOnly.dll" }, null);
        File.SetAttributes(Path.Combine(srcApp, "SoloStone.exe"), FileAttributes.ReadOnly);
        var relDir = new LatestRelease { Version = "2.0.0", SaveSchema = 15 };
        var eng2 = f2.Engine();
        string stagedDir = eng2.StageFromDirectory(srcApp, relDir);
        Check(Directory.Exists(stagedDir), "StageFromDirectory staged app cleanly");
        File.SetAttributes(Path.Combine(stagedDir, "payload", "BepInEx", "plugins", "SoloStone.Plugin.dll"), FileAttributes.ReadOnly);
        var swap2 = eng2.Apply(relDir, false);
        Check(swap2.Outcome == UpdateOutcome.Swapped, "upgrade from StageFromDirectory succeeded");
        string installedPlugin = Path.Combine(f2.Client, "BepInEx", "plugins", "SoloStone.Plugin.dll");
        Check((File.GetAttributes(installedPlugin) & FileAttributes.ReadOnly) == 0,
            "CopyFresh stream-copy strips read-only attribute from installed payload");
        Check((File.GetAttributes(Path.Combine(f2.App, "SoloStone.exe")) & FileAttributes.ReadOnly) == 0,
            "CopyFresh stream-copy strips read-only attribute from installed launcher");
        // Reset read-only attributes in temp so fixture cleanup always succeeds.
        File.SetAttributes(Path.Combine(srcApp, "SoloStone.exe"), FileAttributes.Normal);

        // 7. OfflineProbe.Awake wraps StartupTiming.Begin inside try so any failure routes to Fatal().
        string probePath = Path.Combine(AppContext.BaseDirectory, "plugin-source", "OfflineProbe.cs");
        string probe = File.ReadAllText(probePath);
        int awakeAt = probe.IndexOf("private void Awake()", StringComparison.Ordinal);
        string awakeBody = probe.Substring(awakeAt, probe.IndexOf("private void Fatal", awakeAt, StringComparison.Ordinal) - awakeAt);
        Check(awakeBody.IndexOf("try", StringComparison.Ordinal) < awakeBody.IndexOf("StartupTiming.Begin", StringComparison.Ordinal),
            "OfflineProbe.Awake calls StartupTiming.Begin inside try block");
        Check(awakeBody.Contains("catch (Exception error) { Fatal(error); }"),
            "OfflineProbe.Awake routes exceptions to Fatal()");
    }
}
