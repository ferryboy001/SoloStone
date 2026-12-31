using System;
using System.Collections.Generic;
using System.Linq;

// Verifies fair pocket-meta history projection (LocalRematch.BuildPocketMetaSignals):
// reads only the last PocketMetaWindow settled same-format matches, ignores pending/debug/other-format records,
// and maps CardStats.Played through AdaptiveTechSwaps.DetectObservedNeeds.
internal static class PocketMetaTests
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("PocketMetaTests: " + message);
    }

    private static LocalMatchRecord Record(string id, string mode, string result, bool debug = false, params string[] played)
    {
        return new LocalMatchRecord
        {
            Id = id,
            Mode = mode,
            Result = result,
            DebugScenario = debug,
            Deck = "deck-" + id,
            CardStats = played != null && played.Length > 0
                ? new LocalMatchCardStats { Played = played.ToList() }
                : null
        };
    }

    internal static void Run()
    {
        // Empty / null history => empty signal list.
        Check(LocalRematch.BuildPocketMetaSignals(null, isWild: true).Count == 0, "null history");
        Check(LocalRematch.BuildPocketMetaSignals(Array.Empty<LocalMatchRecord>(), isWild: false).Count == 0, "empty history");

        // Mixed history: stale Weapon match, Classic/Arena/Standard/Debug/Pending noise, plus 6 recent Wild matches.
        var history = new List<LocalMatchRecord>
        {
            // Older than window (should be evicted once 6 newer Wild matches follow).
            Record("old-weapon", CasualRules.WildRanked, "Won", played: new[] { "LOOT_542", "CS2_074" }),
            // Recent Wild #1: Secret (DetectObservedNeeds requires >= 2 Secrets).
            Record("w1", CasualRules.WildRanked, "Won", played: new[] { "EX1_295", "EX1_289" }),
            // Ignored records: Pending (Result == null), DebugScenario, Standard, Classic, Arena.
            Record("pending-weapon", CasualRules.WildRanked, null, played: new[] { "LOOT_542" }),
            Record("debug-weapon", CasualRules.WildRanked, "Won", debug: true, played: new[] { "LOOT_542" }),
            Record("std-weapon", null, "Won", played: new[] { "CS2_106" }),
            Record("std-casual-weapon", CasualRules.Mode, "Won", played: new[] { "CS2_106" }),
            Record("classic-weapon", CasualRules.ClassicRanked, "Won", played: new[] { "LOOT_542" }),
            Record("arena-weapon", ArenaRules.Mode, "Won", played: new[] { "LOOT_542" }),
            // Recent Wild #2..#6 (total 6 Wild matches, chronological order preserved).
            Record("w2", CasualRules.WildMode, "Lost"),
            Record("w3", CasualRules.WildRanked, "Won", played: new[] { "EX1_295", "EX1_289" }),
            Record("w4", CasualRules.WildRanked, "Lost"),
            Record("w5", CasualRules.WildMode, "Won"),
            Record("w6", CasualRules.WildRanked, "Won", played: new[] { "CS2_182" }),
        };

        var wildSignals = LocalRematch.BuildPocketMetaSignals(history, isWild: true);
        Check(wildSignals.Count == AdaptiveTechSwaps.PocketMetaWindow,
            "Wild window should contain exactly " + AdaptiveTechSwaps.PocketMetaWindow + " matches, got " + wildSignals.Count);
        Check(wildSignals.Select(s => s.ArchetypeId).SequenceEqual(new[] { "deck-w1", "deck-w2", "deck-w3", "deck-w4", "deck-w5", "deck-w6" }),
            "Wild signals kept wrong records or lost chronological order");
        Check(wildSignals.Count(s => (s.Needs & TechNeed.Secret) != 0) == 2,
            "Expected 2 Secret hits (w1, w3) inside Wild window");
        Check(wildSignals.Count(s => (s.Needs & TechNeed.Weapon) != 0) == 0,
            "Stale/pending/debug/wrong-format Weapon matches must not leak into Wild window");
        Check(wildSignals[0].PlayerWon && !wildSignals[1].PlayerWon, "PlayerWon mapping mismatch");

        // Standard window sees ONLY null and CasualRules.Mode settled non-debug matches.
        var stdSignals = LocalRematch.BuildPocketMetaSignals(history, isWild: false);
        Check(stdSignals.Count == 2
            && stdSignals.Select(s => s.ArchetypeId).SequenceEqual(new[] { "deck-std-weapon", "deck-std-casual-weapon" }),
            "Standard window should isolate only Standard Ranked + Casual matches");
        Check(stdSignals.All(s => (s.Needs & TechNeed.Weapon) != 0),
            "Standard signals should reflect Weapon need from CardStats.Played");

        // Verify LocalProfile.RecentPocketMetaSignals reads bounded tail without deep-copying full history.
        string tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "solostone-pm-" + Guid.NewGuid().ToString("N") + ".xml");
        try
        {
            using (var profile = new LocalProfile(tmp))
            {
                var m1 = profile.Begin("player-deck", "npc-1", 1, "npc.1", "npc-1", 1500, CasualRules.WildRanked);
                profile.Settle(m1.Id, "Won", 6, false, cardStats: new LocalMatchCardStats { Played = new List<string> { "EX1_295", "EX1_289" } });
                profile.AcknowledgeRewardPresentation(m1.Id);
                var m2 = profile.Begin("player-deck", "npc-2", 2, "npc.2", "npc-2", 1500, CasualRules.WildRanked);
                profile.Settle(m2.Id, "Lost", 6, false, cardStats: new LocalMatchCardStats { Played = new List<string> { "EX1_295", "EX1_289" } });
                profile.AcknowledgeRewardPresentation(m2.Id);
                // Pending match (unsettled) must be ignored.
                profile.Begin("player-deck", "npc-3", 3, "npc.3", "npc-3", 1500, CasualRules.WildRanked);

                var profileWild = profile.RecentPocketMetaSignals(isWild: true);
                Check(profileWild.Count == 2 && profileWild.Count(s => (s.Needs & TechNeed.Secret) != 0) == 2,
                    "LocalProfile.RecentPocketMetaSignals should return 2 settled Secret signals and ignore pending");
                Check(profile.RecentPocketMetaSignals(isWild: false).Count == 0,
                    "LocalProfile.RecentPocketMetaSignals should keep Standard isolated from Wild");
            }
        }
        finally
        {
            if (System.IO.File.Exists(tmp)) System.IO.File.Delete(tmp);
        }

        Console.WriteLine("PASS pocket-meta history projection: window cap, pending/debug/format isolation, DetectObservedNeeds, LocalProfile bounded scan");
    }
}
