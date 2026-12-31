using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using EngineCard = SabberStoneCore.Model.Card;

// Tests AdaptiveTechSwaps and DeckRestrictions (issue #881 Workstream C):
//   - Fair gradual pocket meta (last 6 finished matches, >= 2 hits, <= 1 swap, deterministic, non-mutating).
//   - Opt-in Extreme instant counter tech (weapon/secret/combo/graveyard detection, <= 2 swaps, deterministic, non-mutating).
//   - Strict DeckRestrictions and full legality preservation across all admitted Wild decks in wild-decks-v1.json.
internal static class AdaptiveTechSwapsSuite
{
    private static readonly string[] HighlanderPayoffs = { "LOE_011", "CORE_LOE_011", "WW_0700", "ULD_003" };

    private static readonly string[] CoreProtectedIds =
    {
        "LOOT_542", "SW_091", "UNG_028", "EX1_365", "MAW_016", "SCH_428", "GIL_820", "LOOT_358",
        "LOOT_161", "LOOT_420", "ICC_831", "TTN_960", "OG_133", "ETC_080"
    };

    private static readonly HashSet<string> WeaponTech = new HashSet<string>(StringComparer.Ordinal)
    {
        "CORE_SW_072", "EX1_066", "LOOT_122", "DRG_082"
    };

    private static readonly HashSet<string> SecretTech = new HashSet<string>(StringComparer.Ordinal)
    {
        "OG_254", "GIL_648", "GVG_074", "MAW_032"
    };

    private static readonly HashSet<string> ComboTech = new HashSet<string>(StringComparer.Ordinal)
    {
        "CORE_CFM_790", "CORE_SCH_713", "CORE_REV_946", "FP1_030", "JAM_034", "WC_030",
        "REV_238", "TSC_032", "BAR_074", "YOD_033", "CFM_790"
    };

    private static readonly HashSet<string> GraveyardTech = new HashSet<string>(StringComparer.Ordinal)
    {
        "CORE_SW_066", "EX1_048", "CS2_203", "TSC_926"
    };

    private static readonly TechNeed[] AllNeeds =
    {
        TechNeed.Weapon, TechNeed.Secret, TechNeed.Combo, TechNeed.Graveyard, TechNeed.AggroBoard, TechNeed.BigThreat
    };

    internal static void Run()
    {
        var wildLibrary = NpcDeckLibrary.Parse(Program.Data("wild-decks-v1.json"));
        var admittedWild = wildLibrary.Admitted.ToList();
        Program.Require(admittedWild.Count > 0, "wild-decks-v1 has admitted decks");

        // A flexible Wild deck without pre-existing tech conflicts for focused mode tests.
        var baseDeck = RequireDeck(wildLibrary, "npc-wild-cube-warlock");
        var weaponOpp = RequireDeck(wildLibrary, "npc-wild-kingsbane-rogue");
        var secretOpp = RequireDeck(wildLibrary, "npc-wild-secret-mage");
        var comboOpp = RequireDeck(wildLibrary, "npc-wild-infinite-shudderwock-shaman");
        var graveyardOpp = RequireDeck(wildLibrary, "npc-wild-cube-warlock");
        var bigPriestOpp = RequireDeck(wildLibrary, "npc-wild-big-priest");

        // 1. Fair gradual pocket meta tests
        TestPocketMeta(baseDeck, admittedWild);

        // 2. Opt-in Extreme instant counter tech tests
        var deathrattleDhOpp = RequireDeck(wildLibrary, "npc-wild-deathrattle-demon-hunter");
        var uldumPriestOpp = RequireDeck(wildLibrary, "npc-wild-uldum-priest");
        TestInstantCounterTech(baseDeck, weaponOpp, secretOpp, comboOpp, graveyardOpp, deathrattleDhOpp, uldumPriestOpp, bigPriestOpp);

        // 3. Targeted DeckRestrictions & core-card protection tests
        TestProtectedCards(wildLibrary);
        TestHighlander(wildLibrary, weaponOpp, secretOpp, comboOpp, graveyardOpp);
        TestRenathal(wildLibrary, weaponOpp, secretOpp, comboOpp, graveyardOpp);
        TestOddAndEven(wildLibrary, weaponOpp, secretOpp, comboOpp, graveyardOpp);
        TestPurePaladin(wildLibrary, weaponOpp, secretOpp, comboOpp, graveyardOpp);
        TestNoMinionAndBigRecruitPools(wildLibrary, weaponOpp, secretOpp, comboOpp, graveyardOpp);
        TestWeaponTechFallback(wildLibrary);
        TestRuntimeSwappedPlanOverride(wildLibrary, baseDeck, weaponOpp);
        TestRuntimeHardPocketMetaZeroLeakage(wildLibrary, baseDeck, weaponOpp, secretOpp);

        // 4. Full legality & AutoDeckPlan.Derive matrix across ALL admitted Wild decks
        int checkedSwaps = TestAllAdmittedWildDecks(wildLibrary, admittedWild, weaponOpp, secretOpp, comboOpp, graveyardOpp);

        Console.WriteLine($"PASS adaptive-tech: {admittedWild.Count} admitted Wild decks, {checkedSwaps} swapped variants verified");
    }

    private static void TestPocketMeta(NpcDeckEntry baseDeck, List<NpcDeckEntry> admittedWild)
    {
        Program.Require(AdaptiveTechSwaps.PocketMetaWindow == 6, "PocketMetaWindow is 6");
        Program.Require(AdaptiveTechSwaps.PocketMetaThreshold == 2, "PocketMetaThreshold is 2");
        Program.Require(AdaptiveTechSwaps.PocketMetaMaxSwaps == 1, "PocketMetaMaxSwaps is 1");

        // Empty / null history => no swaps
        var emptySnap = Snapshot(baseDeck);
        var nullRes = AdaptiveTechSwaps.ApplyPocketMeta(baseDeck, null, 42, isWild: true);
        Program.Require(nullRes.Swaps.Count == 0 && nullRes.DetectedNeeds == TechNeed.None && ReferenceEquals(nullRes.Deck, baseDeck),
            "ApplyPocketMeta null history returns original untouched");
        var emptyRes = AdaptiveTechSwaps.ApplyPocketMeta(baseDeck, Array.Empty<PlayerMatchSignal>(), 42, isWild: true);
        Program.Require(emptyRes.Swaps.Count == 0 && emptyRes.DetectedNeeds == TechNeed.None && ReferenceEquals(emptyRes.Deck, baseDeck),
            "ApplyPocketMeta empty history returns original untouched");
        AssertUnchanged(baseDeck, emptySnap, "pocket-meta empty");

        // API only takes recentFinishedMatches (no opponent deck parameter).
        var method = typeof(AdaptiveTechSwaps).GetMethod("ApplyPocketMeta");
        Program.Require(method != null, "ApplyPocketMeta method exists");
        var paramTypes = method.GetParameters().Select(p => p.ParameterType).ToArray();
        Program.Require(paramTypes.Length == 4
            && paramTypes[0] == typeof(NpcDeckEntry)
            && paramTypes[1] == typeof(IReadOnlyList<PlayerMatchSignal>)
            && paramTypes[2] == typeof(int)
            && paramTypes[3] == typeof(bool),
            "ApplyPocketMeta signature takes only (NpcDeckEntry, recentFinishedMatches, seed, isWild)");

        // 1 hit in window => 0 swaps
        var oneHit = new List<PlayerMatchSignal>
        {
            new PlayerMatchSignal(TechNeed.Weapon, "a", true),
            new PlayerMatchSignal(TechNeed.None, "b", false),
            new PlayerMatchSignal(TechNeed.Secret, "c", true)
        };
        var oneRes = AdaptiveTechSwaps.ApplyPocketMeta(baseDeck, oneHit, 101, isWild: true);
        Program.Require(oneRes.Swaps.Count == 0 && oneRes.DetectedNeeds == TechNeed.None,
            "ApplyPocketMeta with 1 hit per need does 0 swaps");

        // 2 hits outside last-6 window => ignored (0 swaps)
        var staleHits = new List<PlayerMatchSignal>
        {
            new PlayerMatchSignal(TechNeed.Weapon, "old-1", true),
            new PlayerMatchSignal(TechNeed.Weapon, "old-2", true),
            new PlayerMatchSignal(TechNeed.None, "m1", false),
            new PlayerMatchSignal(TechNeed.None, "m2", false),
            new PlayerMatchSignal(TechNeed.None, "m3", false),
            new PlayerMatchSignal(TechNeed.None, "m4", false),
            new PlayerMatchSignal(TechNeed.None, "m5", false),
            new PlayerMatchSignal(TechNeed.None, "m6", false)
        };
        var staleRes = AdaptiveTechSwaps.ApplyPocketMeta(baseDeck, staleHits, 101, isWild: true);
        Program.Require(staleRes.Swaps.Count == 0 && staleRes.DetectedNeeds == TechNeed.None,
            "ApplyPocketMeta ignores matches beyond last 6");

        // 1 hit outside window + 1 hit inside last 6 => still only 1 hit in window => 0 swaps
        var straddlingHits = new List<PlayerMatchSignal>
        {
            new PlayerMatchSignal(TechNeed.Weapon, "old-0", true),
            new PlayerMatchSignal(TechNeed.None, "m1", false),
            new PlayerMatchSignal(TechNeed.None, "m2", false),
            new PlayerMatchSignal(TechNeed.None, "m3", false),
            new PlayerMatchSignal(TechNeed.None, "m4", false),
            new PlayerMatchSignal(TechNeed.None, "m5", false),
            new PlayerMatchSignal(TechNeed.Weapon, "m6", true)
        };
        var straddleRes = AdaptiveTechSwaps.ApplyPocketMeta(baseDeck, straddlingHits, 101, isWild: true);
        Program.Require(straddleRes.Swaps.Count == 0 && straddleRes.DetectedNeeds == TechNeed.None,
            "ApplyPocketMeta counts only hits inside last 6 (1 old + 1 recent => 0 swaps)");

        // 2 hits inside the last 6 (one right at index Count-6, one at Count-1) => applies 1 swap
        var twoInWindow = new List<PlayerMatchSignal>
        {
            new PlayerMatchSignal(TechNeed.Secret, "too-old", true),
            new PlayerMatchSignal(TechNeed.Secret, "too-old-2", true),
            new PlayerMatchSignal(TechNeed.Weapon, "w1", true),
            new PlayerMatchSignal(TechNeed.None, "m2", false),
            new PlayerMatchSignal(TechNeed.None, "m3", false),
            new PlayerMatchSignal(TechNeed.None, "m4", false),
            new PlayerMatchSignal(TechNeed.None, "m5", false),
            new PlayerMatchSignal(TechNeed.Weapon, "w2", false)
        };
        var snap = Snapshot(baseDeck);
        var hitRes = AdaptiveTechSwaps.ApplyPocketMeta(baseDeck, twoInWindow, 777, isWild: true);
        Program.Require(hitRes.DetectedNeeds == TechNeed.Weapon,
            "ApplyPocketMeta detects only qualifying need inside window, got " + hitRes.DetectedNeeds);
        Program.Require(hitRes.Swaps.Count == 1,
            "ApplyPocketMeta applies 1 swap for 2 hits inside window, got " + hitRes.Swaps.Count);
        Program.Require(WeaponTech.Contains(hitRes.Swaps[0].AddedCardId),
            "ApplyPocketMeta adds Weapon tech, got " + hitRes.Swaps[0].AddedCardId);
        Program.Require(!ReferenceEquals(hitRes.Deck, baseDeck), "ApplyPocketMeta returns new NpcDeckEntry");
        AssertUnchanged(baseDeck, snap, "pocket-meta 2 hits");

        // Capped at <= 1 swap even when every need qualifies in all 6 matches
        var allNeeds = TechNeed.Weapon | TechNeed.Secret | TechNeed.Combo | TechNeed.Graveyard | TechNeed.AggroBoard | TechNeed.BigThreat;
        var saturated = Enumerable.Range(0, 6)
            .Select(i => new PlayerMatchSignal(allNeeds, "sat-" + i, true))
            .ToList();
        var satRes = AdaptiveTechSwaps.ApplyPocketMeta(baseDeck, saturated, 999, isWild: true);
        Program.Require(satRes.Swaps.Count <= AdaptiveTechSwaps.PocketMetaMaxSwaps && satRes.Swaps.Count == 1,
            "ApplyPocketMeta caps swaps at 1 even when all needs qualify, got " + satRes.Swaps.Count);
        AssertUnchanged(baseDeck, snap, "pocket-meta saturated");

        // Determinism for same seed across multiple calls and decks
        var hitResAgain = AdaptiveTechSwaps.ApplyPocketMeta(baseDeck, twoInWindow, 777, isWild: true);
        AssertSameResult(hitRes, hitResAgain, "ApplyPocketMeta determinism on baseDeck");

        var satResAgain = AdaptiveTechSwaps.ApplyPocketMeta(baseDeck, saturated, 999, isWild: true);
        AssertSameResult(satRes, satResAgain, "ApplyPocketMeta determinism on saturated");

        // Verify no swap cap violation across several admitted decks
        foreach (var deck in admittedWild.Take(20))
        {
            var dSnap = Snapshot(deck);
            var r1 = AdaptiveTechSwaps.ApplyPocketMeta(deck, saturated, 12345, isWild: true);
            var r2 = AdaptiveTechSwaps.ApplyPocketMeta(deck, saturated, 12345, isWild: true);
            Program.Require(r1.Swaps.Count <= AdaptiveTechSwaps.PocketMetaMaxSwaps,
                "pocket meta cap <= 1 on " + deck.Id);
            AssertSameResult(r1, r2, "pocket meta determinism on " + deck.Id);
            AssertUnchanged(deck, dSnap, "pocket meta immutability on " + deck.Id);
        }
    }

    private static void TestInstantCounterTech(
        NpcDeckEntry baseDeck,
        NpcDeckEntry weaponOpp,
        NpcDeckEntry secretOpp,
        NpcDeckEntry comboOpp,
        NpcDeckEntry graveyardOpp,
        NpcDeckEntry deathrattleDhOpp,
        NpcDeckEntry uldumPriestOpp,
        NpcDeckEntry bigPriestOpp)
    {
        Program.Require(AdaptiveTechSwaps.ExtremeMaxSwaps == 2, "ExtremeMaxSwaps is 2");

        // Weapon deck (Kingsbane Rogue)
        var weaponSnap = Snapshot(baseDeck);
        var weaponRes = AdaptiveTechSwaps.ApplyInstantCounterTech(baseDeck, weaponOpp.ExpandedCardIds().ToList(), 314, isWild: true);
        Program.Require((weaponRes.DetectedNeeds & TechNeed.Weapon) != 0,
            "InstantCounterTech detects Weapon on " + weaponOpp.Id + " (got " + weaponRes.DetectedNeeds + ")");
        Program.Require(weaponRes.Swaps.Count >= 1 && weaponRes.Swaps.Count <= AdaptiveTechSwaps.ExtremeMaxSwaps,
            "InstantCounterTech swaps 1..2 vs Weapon, got " + weaponRes.Swaps.Count);
        Program.Require(weaponRes.Swaps.Any(s => WeaponTech.Contains(s.AddedCardId)),
            "InstantCounterTech adds Weapon tech vs " + weaponOpp.Id + ": " + string.Join(", ", weaponRes.Swaps.Select(s => s.AddedCardId)));
        AssertUnchanged(baseDeck, weaponSnap, "extreme vs weapon");
        AssertSameResult(weaponRes,
            AdaptiveTechSwaps.ApplyInstantCounterTech(baseDeck, weaponOpp.ExpandedCardIds().ToList(), 314, isWild: true),
            "extreme determinism vs weapon");

        // Secret deck (Secret Mage)
        var secretSnap = Snapshot(baseDeck);
        var secretRes = AdaptiveTechSwaps.ApplyInstantCounterTech(baseDeck, secretOpp.ExpandedCardIds().ToList(), 315, isWild: true);
        Program.Require((secretRes.DetectedNeeds & TechNeed.Secret) != 0,
            "InstantCounterTech detects Secret on " + secretOpp.Id + " (got " + secretRes.DetectedNeeds + ")");
        Program.Require(secretRes.Swaps.Count >= 1 && secretRes.Swaps.Count <= AdaptiveTechSwaps.ExtremeMaxSwaps,
            "InstantCounterTech swaps 1..2 vs Secret, got " + secretRes.Swaps.Count);
        Program.Require(secretRes.Swaps.Any(s => SecretTech.Contains(s.AddedCardId)),
            "InstantCounterTech adds Secret tech vs " + secretOpp.Id + ": " + string.Join(", ", secretRes.Swaps.Select(s => s.AddedCardId)));
        AssertUnchanged(baseDeck, secretSnap, "extreme vs secret");

        // Secret deck with EX1_295 (Ice Block)
        var iceBlockList = new List<string> { "EX1_295", "EX1_295", "EX1_287" };
        var iceRes = AdaptiveTechSwaps.ApplyInstantCounterTech(baseDeck, iceBlockList, 316, isWild: true);
        Program.Require((iceRes.DetectedNeeds & TechNeed.Secret) != 0,
            "InstantCounterTech detects Secret on EX1_295 list (got " + iceRes.DetectedNeeds + ")");
        Program.Require(iceRes.Swaps.Count == 1 && SecretTech.Contains(iceRes.Swaps[0].AddedCardId),
            "InstantCounterTech adds Secret tech vs EX1_295 list");

        // Combo deck (Infinite Shudderwock Shaman)
        var comboSnap = Snapshot(baseDeck);
        var comboRes = AdaptiveTechSwaps.ApplyInstantCounterTech(baseDeck, comboOpp.ExpandedCardIds().ToList(), 317, isWild: true);
        Program.Require((comboRes.DetectedNeeds & TechNeed.Combo) != 0,
            "InstantCounterTech detects Combo on " + comboOpp.Id + " (got " + comboRes.DetectedNeeds + ")");
        Program.Require(comboRes.Swaps.Count >= 1 && comboRes.Swaps.Count <= AdaptiveTechSwaps.ExtremeMaxSwaps,
            "InstantCounterTech swaps 1..2 vs Combo, got " + comboRes.Swaps.Count);
        Program.Require(comboRes.Swaps.Any(s => ComboTech.Contains(s.AddedCardId)),
            "InstantCounterTech adds Combo tech vs " + comboOpp.Id + ": " + string.Join(", ", comboRes.Swaps.Select(s => s.AddedCardId)));
        AssertUnchanged(baseDeck, comboSnap, "extreme vs combo");

        // Graveyard / Deathrattle decks (Cube Warlock, Deathrattle DH, and Uldum Resurrect Priest).
        // Note: npc-wild-big-priest in wild-decks-v1.json is a spell-heavy Barnes/Shadow Essence list with 0 resurrect spells
        // and only 1 Deathrattle minion, so it legitimately detects as Combo rather than Graveyard.
        foreach (var gyOpp in new[] { graveyardOpp, deathrattleDhOpp, uldumPriestOpp })
        {
            var gySnap = Snapshot(baseDeck);
            var gyRes = AdaptiveTechSwaps.ApplyInstantCounterTech(baseDeck, gyOpp.ExpandedCardIds().ToList(), 318, isWild: true);
            Program.Require((gyRes.DetectedNeeds & TechNeed.Graveyard) != 0,
                "InstantCounterTech detects Graveyard on " + gyOpp.Id + " (got " + gyRes.DetectedNeeds + ")");
            Program.Require(gyRes.Swaps.Count >= 1 && gyRes.Swaps.Count <= AdaptiveTechSwaps.ExtremeMaxSwaps,
                "InstantCounterTech swaps 1..2 vs " + gyOpp.Id + ", got " + gyRes.Swaps.Count);
            AssertUnchanged(baseDeck, gySnap, "extreme vs " + gyOpp.Id);
            AssertSameResult(gyRes,
                AdaptiveTechSwaps.ApplyInstantCounterTech(baseDeck, gyOpp.ExpandedCardIds().ToList(), 318, isWild: true),
                "extreme determinism vs " + gyOpp.Id);
        }
        var bigPriestNeeds = AdaptiveTechSwaps.DetectNeeds(bigPriestOpp.ExpandedCardIds());
        Program.Require((bigPriestNeeds & TechNeed.Combo) != 0,
            "DetectNeeds detects Combo on spell-heavy " + bigPriestOpp.Id + " (got " + bigPriestNeeds + ")");

        // Pure Graveyard signal (6 Deathrattle minions, no Weapon/Secret/Combo) adds Graveyard tech
        var pureGy = new List<string> { "FP1_007", "FP1_007", "EX1_096", "EX1_096", "EX1_012", "FP1_004" };
        var pureGyRes = AdaptiveTechSwaps.ApplyInstantCounterTech(baseDeck, pureGy, 319, isWild: true);
        Program.Require(pureGyRes.DetectedNeeds == TechNeed.Graveyard,
            "DetectNeeds sees Graveyard only on 6-deathrattle list, got " + pureGyRes.DetectedNeeds);
        Program.Require(pureGyRes.Swaps.Count == 1 && GraveyardTech.Contains(pureGyRes.Swaps[0].AddedCardId),
            "InstantCounterTech adds Graveyard tech on pure graveyard list");

        // Empty opponent list => 0 swaps
        var emptyOppRes = AdaptiveTechSwaps.ApplyInstantCounterTech(baseDeck, Array.Empty<string>(), 320, isWild: true);
        Program.Require(emptyOppRes.Swaps.Count == 0 && emptyOppRes.DetectedNeeds == TechNeed.None && ReferenceEquals(emptyOppRes.Deck, baseDeck),
            "InstantCounterTech empty opponent returns original untouched");

        // Non-trivial multi-need caps strictly at 2 swaps
        var megaOpp = weaponOpp.ExpandedCardIds().Concat(secretOpp.ExpandedCardIds()).Concat(comboOpp.ExpandedCardIds())
            .Concat(graveyardOpp.ExpandedCardIds()).ToList();
        var megaRes = AdaptiveTechSwaps.ApplyInstantCounterTech(baseDeck, megaOpp, 321, isWild: true);
        Program.Require(megaRes.Swaps.Count == AdaptiveTechSwaps.ExtremeMaxSwaps,
            "InstantCounterTech caps strictly at 2 swaps on multi-need opponent, got " + megaRes.Swaps.Count);
        AssertSameResult(megaRes,
            AdaptiveTechSwaps.ApplyInstantCounterTech(baseDeck, megaOpp, 321, isWild: true),
            "extreme determinism on multi-need");
    }

    private static void TestProtectedCards(NpcDeckLibrary wildLibrary)
    {
        foreach (string id in CoreProtectedIds)
        {
            Program.Require(DeckRestrictions.IsProtectedCard(id),
                "Core/win-condition card must be protected: " + id);
        }

        // Also check restriction enablers
        foreach (string id in new[] { "GIL_826", "GIL_692", "REV_018", "LOE_011", "CORE_LOE_011", "WW_0700", "ULD_003" })
        {
            Program.Require(DeckRestrictions.IsProtectedCard(id),
                "Restriction enabler must be protected: " + id);
        }

        // Check every card in admitted Wild decks that is a Quest, Hero, or Titan is protected
        const GameTag TitanTag = (GameTag)2772;
        const GameTag QuestlineTag = (GameTag)1725;
        const GameTag SideQuestTag = (GameTag)1192;
        foreach (var deck in wildLibrary.Admitted)
        {
            var expanded = deck.ExpandedCardIds().ToList();
            var mustKeep = expanded.Where(id =>
            {
                if (CoreProtectedIds.Contains(id)) return true;
                EngineCard c = SafeCard(id);
                if (c == null) return true;
                return c.Type == CardType.HERO || c.IsQuest || HasTag(c, TitanTag)
                    || HasTag(c, QuestlineTag) || HasTag(c, SideQuestTag);
            }).Distinct(StringComparer.Ordinal).ToList();

            var allNeedSignals = Enumerable.Range(0, 6)
                .Select(i => new PlayerMatchSignal(
                    TechNeed.Weapon | TechNeed.Secret | TechNeed.Combo | TechNeed.Graveyard | TechNeed.AggroBoard | TechNeed.BigThreat,
                    "all-" + i, true))
                .ToList();

            var res = AdaptiveTechSwaps.ApplyPocketMeta(deck, allNeedSignals, 555, isWild: true);
            var after = new HashSet<string>(res.Deck.ExpandedCardIds(), StringComparer.Ordinal);
            foreach (string id in mustKeep)
            {
                Program.Require(after.Contains(id),
                    $"Protected card {id} removed from {deck.Id} by pocket-meta");
            }
            foreach (var swap in res.Swaps)
            {
                Program.Require(!DeckRestrictions.IsProtectedCard(swap.RemovedCardId),
                    $"Protected card {swap.RemovedCardId} swapped out of {deck.Id}");
            }
        }
    }

    private static void TestHighlander(NpcDeckLibrary wildLibrary, params NpcDeckEntry[] opponents)
    {
        // npc-wild-xl-blood-dk is a 40-card Renathal list with duplicates (not Highlander).
        var bloodDk = RequireDeck(wildLibrary, "npc-wild-xl-blood-dk");
        Program.Require(!DeckRestrictions.IsHighlander(bloodDk) && DeckRestrictions.IsRenathal(bloodDk),
            "npc-wild-xl-blood-dk is Renathal (non-Highlander)");

        // Test every admitted Highlander deck (including the Reno Shudderwock & Reno Tamsin lists).
        var ids = wildLibrary.Admitted
            .Where(d => DeckRestrictions.IsHighlander(d))
            .Select(d => d.Id)
            .ToArray();
        Program.Require(ids.Contains("npc-wild-xl-reno-shudderwock-shaman") && ids.Contains("npc-wild-xl-reno-tamsin-warlock"),
            "Expected admitted Highlander decks present");
        foreach (string id in ids)
        {
            var deck = RequireDeck(wildLibrary, id);
            var origCards = deck.ExpandedCardIds().ToList();
            Program.Require(DeckRestrictions.IsHighlander(deck), id + " is detected as Highlander");
            var origPayoffs = origCards.Where(c => HighlanderPayoffs.Contains(c) || c == "REV_018").Distinct(StringComparer.Ordinal).ToList();

            // Run both modes across all opponent archetypes
            foreach (var opp in opponents)
            {
                var snap = Snapshot(deck);
                var extreme = AdaptiveTechSwaps.ApplyInstantCounterTech(deck, opp.ExpandedCardIds().ToList(), 42, isWild: true);
                AssertHighlanderInvariants(deck, origPayoffs, extreme, "extreme vs " + opp.Id);
                AssertUnchanged(deck, snap, "highlander extreme " + id);

                var signals = BuildWindowSignals(AdaptiveTechSwaps.DetectNeeds(opp.ExpandedCardIds()), 3);
                var pocket = AdaptiveTechSwaps.ApplyPocketMeta(deck, signals, 42, isWild: true);
                AssertHighlanderInvariants(deck, origPayoffs, pocket, "pocket vs " + opp.Id);
                AssertUnchanged(deck, snap, "highlander pocket " + id);
            }
        }
    }

    private static void AssertHighlanderInvariants(NpcDeckEntry original, List<string> origPayoffs, TechSwapResult res, string ctx)
    {
        var after = res.Deck.ExpandedCardIds().ToList();
        var dupIds = after.GroupBy(c => c, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        Program.Require(dupIds.Count == 0,
            $"{original.Id} ({ctx}): duplicate card IDs after swap: {string.Join(", ", dupIds)}");

        var dupGroups = after.GroupBy(LocalCardCatalog.DeckCopyGroup, StringComparer.Ordinal)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key + "[" + string.Join(",", g) + "]")
            .ToList();
        Program.Require(dupGroups.Count == 0,
            $"{original.Id} ({ctx}): duplicate copy groups after swap: {string.Join(", ", dupGroups)}");

        foreach (string p in origPayoffs)
        {
            Program.Require(after.Contains(p), $"{original.Id} ({ctx}): lost payoff/enabler {p}");
        }
    }

    private static void TestRenathal(NpcDeckLibrary wildLibrary, params NpcDeckEntry[] opponents)
    {
        var renathalDecks = wildLibrary.Admitted
            .Where(d => d.ExpandedCardIds().Contains("REV_018", StringComparer.Ordinal))
            .ToList();
        Program.Require(renathalDecks.Count > 0, "wild-decks-v1 has admitted Renathal decks");

        foreach (var deck in renathalDecks)
        {
            Program.Require(DeckRestrictions.IsRenathal(deck), deck.Id + " detected as Renathal");
            Program.Require(deck.ExpandedCardIds().Count() == 40, deck.Id + " starts at 40 cards");
            foreach (var opp in opponents)
            {
                var extreme = AdaptiveTechSwaps.ApplyInstantCounterTech(deck, opp.ExpandedCardIds().ToList(), 88, isWild: true);
                var after = extreme.Deck.ExpandedCardIds().ToList();
                Program.Require(after.Count == 40,
                    $"{deck.Id} vs {opp.Id}: Renathal deck size drifted to {after.Count}");
                Program.Require(after.Contains("REV_018"),
                    $"{deck.Id} vs {opp.Id}: REV_018 removed");
            }
        }
    }

    private static void TestOddAndEven(NpcDeckLibrary wildLibrary, params NpcDeckEntry[] opponents)
    {
        var oddDecks = wildLibrary.Admitted
            .Where(d => d.ExpandedCardIds().Contains("GIL_826", StringComparer.Ordinal))
            .ToList();
        Program.Require(oddDecks.Count > 0, "wild-decks-v1 has admitted Odd (GIL_826) decks");

        foreach (var deck in oddDecks)
        {
            Program.Require(DeckRestrictions.IsOdd(deck), deck.Id + " detected as Odd");
            foreach (var opp in opponents)
            {
                var extreme = AdaptiveTechSwaps.ApplyInstantCounterTech(deck, opp.ExpandedCardIds().ToList(), 91, isWild: true);
                var after = extreme.Deck.ExpandedCardIds().ToList();
                Program.Require(after.Contains("GIL_826"), $"{deck.Id} vs {opp.Id}: GIL_826 removed");
                foreach (var swap in extreme.Swaps)
                {
                    var card = Cards.FromId(swap.AddedCardId);
                    Program.Require((card.Cost % 2) == 1,
                        $"{deck.Id} vs {opp.Id}: added even-cost card {swap.AddedCardId} (cost {card.Cost})");
                }
            }
            // Also test pocket meta for every single TechNeed
            foreach (var need in AllNeeds)
            {
                var pocket = AdaptiveTechSwaps.ApplyPocketMeta(deck, BuildWindowSignals(need, 2), 92, isWild: true);
                Program.Require(pocket.Deck.ExpandedCardIds().Contains("GIL_826"),
                    $"{deck.Id} pocket {need}: GIL_826 removed");
                foreach (var swap in pocket.Swaps)
                {
                    var card = Cards.FromId(swap.AddedCardId);
                    Program.Require((card.Cost % 2) == 1,
                        $"{deck.Id} pocket {need}: added even-cost card {swap.AddedCardId} (cost {card.Cost})");
                }
            }
        }

        var evenIds = new[] { "npc-wild-won-even-shaman", "npc-wild-shaman-even-totem-modern", "npc-wild-even-shaman", "npc-wild-even-unholy-dk" };
        foreach (string id in evenIds)
        {
            var deck = RequireDeck(wildLibrary, id);
            Program.Require(DeckRestrictions.IsEven(deck), deck.Id + " detected as Even");
            foreach (var opp in opponents)
            {
                var extreme = AdaptiveTechSwaps.ApplyInstantCounterTech(deck, opp.ExpandedCardIds().ToList(), 93, isWild: true);
                var after = extreme.Deck.ExpandedCardIds().ToList();
                Program.Require(after.Contains("GIL_692"), $"{deck.Id} vs {opp.Id}: GIL_692 removed");
                foreach (var swap in extreme.Swaps)
                {
                    var card = Cards.FromId(swap.AddedCardId);
                    Program.Require((card.Cost % 2) == 0,
                        $"{deck.Id} vs {opp.Id}: added odd-cost card {swap.AddedCardId} (cost {card.Cost})");
                }
            }
            foreach (var need in AllNeeds)
            {
                var pocket = AdaptiveTechSwaps.ApplyPocketMeta(deck, BuildWindowSignals(need, 2), 94, isWild: true);
                Program.Require(pocket.Deck.ExpandedCardIds().Contains("GIL_692"),
                    $"{deck.Id} pocket {need}: GIL_692 removed");
                foreach (var swap in pocket.Swaps)
                {
                    var card = Cards.FromId(swap.AddedCardId);
                    Program.Require((card.Cost % 2) == 0,
                        $"{deck.Id} pocket {need}: added odd-cost card {swap.AddedCardId} (cost {card.Cost})");
                }
            }
        }
    }

    private static void TestPurePaladin(NpcDeckLibrary wildLibrary, params NpcDeckEntry[] opponents)
    {
        var pure = RequireDeck(wildLibrary, "npc-wild-paladin-pure");
        Program.Require(DeckRestrictions.IsPurePaladin(pure), "npc-wild-paladin-pure detected as Pure Paladin");

        foreach (var opp in opponents)
        {
            var extreme = AdaptiveTechSwaps.ApplyInstantCounterTech(pure, opp.ExpandedCardIds().ToList(), 77, isWild: true);
            foreach (string cid in extreme.Deck.ExpandedCardIds())
            {
                var card = Cards.FromId(cid);
                Program.Require(card.Class == CardClass.PALADIN,
                    $"Pure Paladin vs {opp.Id}: non-Paladin card {cid} ({card.Class}) present");
            }
        }

        foreach (var need in AllNeeds)
        {
            var pocket = AdaptiveTechSwaps.ApplyPocketMeta(pure, BuildWindowSignals(need, 3), 78, isWild: true);
            foreach (string cid in pocket.Deck.ExpandedCardIds())
            {
                var card = Cards.FromId(cid);
                Program.Require(card.Class == CardClass.PALADIN,
                    $"Pure Paladin pocket {need}: non-Paladin card {cid} ({card.Class}) present");
            }
        }
    }

    private static void TestNoMinionAndBigRecruitPools(NpcDeckLibrary wildLibrary, params NpcDeckEntry[] opponents)
    {
        // npc-wild-outland-spell-mage is a true 0-minion Spell Mage; npc-wild-dmf-wheel-spell-mage runs 1 minion (DMF_004).
        foreach (string id in new[] { "npc-wild-outland-spell-mage" })
        {
            var spellMage = RequireDeck(wildLibrary, id);
            Program.Require(DeckRestrictions.IsNoMinionDeck(spellMage), id + " detected as no-minion deck");
            foreach (var opp in opponents)
            {
                var extreme = AdaptiveTechSwaps.ApplyInstantCounterTech(spellMage, opp.ExpandedCardIds().ToList(), 61, isWild: true);
                Program.Require(extreme.Swaps.Count == 0,
                    $"{id} vs {opp.Id}: no-minion Spell Mage must not receive minion tech swaps");
            }
            foreach (var need in AllNeeds)
            {
                var pocket = AdaptiveTechSwaps.ApplyPocketMeta(spellMage, BuildWindowSignals(need, 3), 62, isWild: true);
                Program.Require(pocket.Swaps.Count == 0,
                    $"{id} pocket {need}: no-minion Spell Mage must not receive minion tech swaps");
            }
        }
        var dmfWheel = RequireDeck(wildLibrary, "npc-wild-dmf-wheel-spell-mage");
        Program.Require(!DeckRestrictions.IsNoMinionDeck(dmfWheel), "npc-wild-dmf-wheel-spell-mage runs DMF_004 minion");

        foreach (string id in new[] { "npc-wild-big-priest", "npc-wild-big-shaman" })
        {
            var bigDeck = RequireDeck(wildLibrary, id);
            Program.Require(DeckRestrictions.IsProtectedBigRecruitPool(bigDeck), id + " detected as protected big/recruit pool");
            foreach (var opp in opponents)
            {
                var extreme = AdaptiveTechSwaps.ApplyInstantCounterTech(bigDeck, opp.ExpandedCardIds().ToList(), 63, isWild: true);
                foreach (var swap in extreme.Swaps)
                {
                    var added = Cards.FromId(swap.AddedCardId);
                    Program.Require(added.Type != CardType.MINION || added.Cost > 5,
                        $"{id} vs {opp.Id}: added low-cost minion {swap.AddedCardId} (cost {added.Cost}) into recruit pool");
                }
            }
            foreach (var need in AllNeeds)
            {
                var pocket = AdaptiveTechSwaps.ApplyPocketMeta(bigDeck, BuildWindowSignals(need, 3), 64, isWild: true);
                foreach (var swap in pocket.Swaps)
                {
                    var added = Cards.FromId(swap.AddedCardId);
                    Program.Require(added.Type != CardType.MINION || added.Cost > 5,
                        $"{id} pocket {need}: added low-cost minion {swap.AddedCardId} (cost {added.Cost}) into recruit pool");
                }
            }
        }
    }

    private static void TestWeaponTechFallback(NpcDeckLibrary wildLibrary)
    {
        Program.Require(!WeaponTech.Contains("UNG_937"), "UNG_937 (Primalfin Lookout) removed from WeaponTech");
        foreach (string id in WeaponTech)
        {
            var card = Cards.FromId(id);
            Program.Require(card != null && card.Collectible && card.Implemented, "WeaponTech card playable: " + id);
            Program.Require((card.Text ?? string.Empty).IndexOf("weapon", StringComparison.OrdinalIgnoreCase) >= 0,
                "WeaponTech card text references weapon: " + id + " (" + card.Text + ")");
            Program.Require(card.PlayRequirements == null || !card.PlayRequirements.ContainsKey(PlayReq.REQ_TARGET_WITH_DEATHRATTLE),
                "WeaponTech card must not carry REQ_TARGET_WITH_DEATHRATTLE: " + id);
        }

        // Force fallback past CORE_SW_072 and EX1_066 by making a 40-card Highlander deck that already carries both.
        var renoDeck = RequireDeck(wildLibrary, "npc-wild-xl-reno-shudderwock-shaman");
        var expanded = renoDeck.ExpandedCardIds().ToList();
        int expectedSize = expanded.Count;
        var replaceIds = expanded.Where(id => !DeckRestrictions.IsProtectedCard(id) && !WeaponTech.Contains(id)).Take(2).ToList();
        Program.Require(replaceIds.Count == 2, "Found 2 flex slots for weapon fallback test");
        expanded[expanded.IndexOf(replaceIds[0])] = "CORE_SW_072";
        expanded[expanded.IndexOf(replaceIds[1])] = "EX1_066";
        Program.Require(expanded.Count == expectedSize, "Weapon fallback deck retains exact size");
        var grouped = expanded.GroupBy(x => x, StringComparer.Ordinal).Select(g => new NpcDeckCard(g.Key, g.Count())).ToList();
        var fallbackDeck = new NpcDeckEntry("test-weapon-fallback", 1, "Weapon Fallback", renoDeck.Class, renoDeck.Hero,
            renoDeck.Origin, renoDeck.Admission, null, renoDeck.Tags, renoDeck.Source, grouped, renoDeck.Sideboards);
        var res = AdaptiveTechSwaps.ApplyPocketMeta(fallbackDeck, BuildWindowSignals(TechNeed.Weapon, 3), 404, isWild: true);
        Program.Require(res.Swaps.Count == 1, "Weapon fallback produced 1 swap, got " + res.Swaps.Count);
        string picked = res.Swaps[0].AddedCardId;
        Program.Require(picked == "LOOT_122" || picked == "DRG_082",
            "Weapon fallback picked verified weapon tech (LOOT_122/DRG_082), got " + picked);
    }

    private static void TestRuntimeSwappedPlanOverride(NpcDeckLibrary wildLibrary, NpcDeckEntry baseDeck, NpcDeckEntry weaponOpp)
    {
        var skills = SkillCatalog.Parse(Program.Data("skills-v1.json"));
        var personalities = PersonalityCatalog.Parse(Program.Data("personalities-v1.json"));
        var npc = new NpcIdentity("npc.t.swap", 1, "Swap Tester", "", false, 1500,
            personalities.Archetypes[0].Id, DeckTaste.Netdecker, new[] { baseDeck.Class }, new[] { baseDeck.Id },
            null, null, 0, skills.Tiers[skills.Tiers.Count - 1].Id);
        var catalogs = new NpcWorldCatalogs(wildLibrary, skills, personalities, new NpcIdentity[0], null, null);
        var world = new NpcWorld(1, 999, catalogs, new[] { npc });
        var skill = skills.Find(npc.SkillId);
        var pers = personalities.Find(npc.PersonalityId);
        var profile = NpcEncounterProfiles.Build(npc, baseDeck, pers, skill);
        var enc = new NpcEncounter(npc, baseDeck, skill, pers, profile, 1500, 31415, "ranked", NpcDifficultyIds.Extreme);
        var oppDeck = NpcDeckLibrary.ToLocalDeck(baseDeck, npc.DisplayName);
        var playerDeck = NpcDeckLibrary.ToLocalDeck(weaponOpp, "Player");

        var expectedSwaps = AdaptiveTechSwaps.ApplyInstantCounterTech(baseDeck, playerDeck.CardIds, enc.MatchSeed, oppDeck.IsWild);
        Program.Require(expectedSwaps.Swaps.Count > 0, "Expected extreme counter tech swaps for runtime override test");

        NpcWorldRuntime.Install(world, new LadderMatchmaker(world));
        try
        {
            var cachedPlan = NpcWorldRuntime.PlanForId(baseDeck.EffectivePlanId);
            Program.Require(cachedPlan != null, "Cached unswapped plan resolved");

            NpcWorldRuntime.Begin(enc);
            var swappedLocal = NpcWorldRuntime.ApplyExtremeCounterTech(oppDeck, playerDeck);
            Program.Require(!ReferenceEquals(swappedLocal, oppDeck), "ApplyExtremeCounterTech returned swapped LocalDeck");

            var activePlan = NpcWorldRuntime.PlanForId(baseDeck.EffectivePlanId);
            Program.Require(activePlan != null && !ReferenceEquals(activePlan, cachedPlan),
                "PlanForId returned match-local swapped plan while active");

            foreach (var swap in expectedSwaps.Swaps)
            {
                Program.Require(activePlan.CardRoles.Any(r => string.Equals(r.CardId, swap.AddedCardId, StringComparison.Ordinal)),
                    "Swapped plan includes role for added tech card " + swap.AddedCardId);
                if (!expectedSwaps.Deck.ExpandedCardIds().Contains(swap.RemovedCardId, StringComparer.Ordinal))
                {
                    Program.Require(!activePlan.CardRoles.Any(r => string.Equals(r.CardId, swap.RemovedCardId, StringComparison.Ordinal)),
                        "Swapped plan omits fully removed card " + swap.RemovedCardId);
                }
            }

            NpcWorldRuntime.End();
            var restoredPlan = NpcWorldRuntime.PlanForId(baseDeck.EffectivePlanId);
            Program.Require(ReferenceEquals(restoredPlan, cachedPlan),
                "End() restored cached unswapped plan without mutating it");
        }
        finally
        {
            NpcWorldRuntime.Uninstall();
        }
    }

    private static void TestRuntimeHardPocketMetaZeroLeakage(
        NpcDeckLibrary wildLibrary,
        NpcDeckEntry baseDeck,
        NpcDeckEntry weaponOpp,
        NpcDeckEntry secretOpp)
    {
        var skills = SkillCatalog.Parse(Program.Data("skills-v1.json"));
        var personalities = PersonalityCatalog.Parse(Program.Data("personalities-v1.json"));
        var npc = new NpcIdentity("npc.t.hardpm", 1, "Hard Pocket Tester", "", false, 1500,
            personalities.Archetypes[0].Id, DeckTaste.Netdecker, new[] { baseDeck.Class }, new[] { baseDeck.Id },
            null, null, 0, skills.Tiers[skills.Tiers.Count - 1].Id);
        var catalogs = new NpcWorldCatalogs(wildLibrary, skills, personalities, new NpcIdentity[0], null, null);
        var world = new NpcWorld(1, 999, catalogs, new[] { npc });
        var skill = skills.Find(npc.SkillId);
        var pers = personalities.Find(npc.PersonalityId);
        var profile = NpcEncounterProfiles.Build(npc, baseDeck, pers, skill);
        var hardEnc = new NpcEncounter(npc, baseDeck, skill, pers, profile, 1500, 42424, "ranked", NpcDifficultyIds.Hard);
        var easyEnc = new NpcEncounter(npc, baseDeck, skill, pers, profile, 1500, 42424, "ranked", NpcDifficultyIds.Easy);
        var playtestEnc = new NpcEncounter(npc, baseDeck, skill, pers, profile, 1500, 42424, "playtest", NpcDifficultyIds.Hard);
        var oppDeck = NpcDeckLibrary.ToLocalDeck(baseDeck, npc.DisplayName);
        var pWeapon = NpcDeckLibrary.ToLocalDeck(weaponOpp, "PlayerW");
        var pSecret = NpcDeckLibrary.ToLocalDeck(secretOpp, "PlayerS");

        // Verify DetectObservedNeeds picks up real card signals without inspecting opponent deck directly.
        Program.Require((AdaptiveTechSwaps.DetectObservedNeeds(new[] { "CS2_106" }) & TechNeed.Weapon) != 0,
            "DetectObservedNeeds flags Weapon from a 3+ attack weapon");
        Program.Require((AdaptiveTechSwaps.DetectObservedNeeds(new[] { "EX1_295", "EX1_289" }) & TechNeed.Secret) != 0,
            "DetectObservedNeeds flags Secret from 2 observed secrets");

        var oneHit = BuildWindowSignals(TechNeed.Weapon, 1);
        var twoHits = BuildWindowSignals(TechNeed.Weapon, 2);
        var expected = AdaptiveTechSwaps.ApplyPocketMeta(baseDeck, twoHits, hardEnc.MatchSeed, oppDeck.IsWild);
        Program.Require(expected.Swaps.Count == 1, "Expected exactly 1 pocket-meta swap for 2 Weapon hits");

        NpcWorldRuntime.Install(world, new LadderMatchmaker(world));
        try
        {
            var cachedPlan = NpcWorldRuntime.PlanForId(baseDeck.EffectivePlanId);

            // < 2 hits => 0 swaps
            NpcWorldRuntime.Begin(hardEnc);
            NpcWorldRuntime.SetRecentFinishedSignals(oneHit);
            var noSwap = NpcWorldRuntime.ApplyMatchTech(oppDeck, pWeapon);
            Program.Require(ReferenceEquals(noSwap, oppDeck), "Hard ApplyMatchTech does 0 swaps on < 2 hits");
            NpcWorldRuntime.End();

            // >= 2 hits => <= 1 swap + PlanForId override + ZERO dependence on current playerDeck!
            NpcWorldRuntime.Begin(hardEnc);
            NpcWorldRuntime.SetRecentFinishedSignals(twoHits);
            var swappedA = NpcWorldRuntime.ApplyMatchTech(oppDeck, pWeapon);
            var swappedB = NpcWorldRuntime.ApplyMatchTech(oppDeck, pSecret);
            Program.Require(!ReferenceEquals(swappedA, oppDeck), "Hard ApplyMatchTech swaps on >= 2 hits");
            Program.Require(swappedA.CardIds.SequenceEqual(swappedB.CardIds),
                "Hard ApplyMatchTech leaked current playerDeck into deck swap decision");
            Program.Require(swappedA.CardIds.SequenceEqual(expected.Deck.ExpandedCardIds()),
                "Hard ApplyMatchTech matches ApplyPocketMeta output");
            var activePlan = NpcWorldRuntime.PlanForId(baseDeck.EffectivePlanId);
            Program.Require(activePlan != null && !ReferenceEquals(activePlan, cachedPlan),
                "Hard ApplyMatchTech installs swapped plan for active match");
            NpcWorldRuntime.End();
            Program.Require(ReferenceEquals(NpcWorldRuntime.PlanForId(baseDeck.EffectivePlanId), cachedPlan),
                "End() restores unswapped plan after Hard pocket-meta match");

            // Easy / playtest never swap even with 2 hits armed.
            NpcWorldRuntime.Begin(easyEnc);
            NpcWorldRuntime.SetRecentFinishedSignals(twoHits);
            Program.Require(ReferenceEquals(NpcWorldRuntime.ApplyMatchTech(oppDeck, pWeapon), oppDeck),
                "Easy ApplyMatchTech never swaps");
            NpcWorldRuntime.End();

            NpcWorldRuntime.Begin(playtestEnc);
            NpcWorldRuntime.SetRecentFinishedSignals(twoHits);
            Program.Require(ReferenceEquals(NpcWorldRuntime.ApplyMatchTech(oppDeck, pWeapon), oppDeck),
                "Playtest ApplyMatchTech never swaps");
            NpcWorldRuntime.End();
        }
        finally
        {
            NpcWorldRuntime.Uninstall();
        }
    }

    private static int TestAllAdmittedWildDecks(
        NpcDeckLibrary wildLibrary,
        List<NpcDeckEntry> admittedWild,
        params NpcDeckEntry[] opponents)
    {
        int verifiedVariants = 0;
        var allNeedsSignals = BuildWindowSignals(
            TechNeed.Weapon | TechNeed.Secret | TechNeed.Combo | TechNeed.Graveyard | TechNeed.AggroBoard | TechNeed.BigThreat,
            6);

        foreach (var deck in admittedWild)
        {
            var snap = Snapshot(deck);

            // Check pocket meta with saturated window
            var pocket = AdaptiveTechSwaps.ApplyPocketMeta(deck, allNeedsSignals, 2026, isWild: true);
            AssertUnchanged(deck, snap, "matrix pocket " + deck.Id);
            AssertValidVariant(wildLibrary, deck, pocket, "pocket-all");
            verifiedVariants++;

            // Check Extreme instant counter tech against each archetype opponent
            foreach (var opp in opponents)
            {
                var extreme = AdaptiveTechSwaps.ApplyInstantCounterTech(deck, opp.ExpandedCardIds().ToList(), 2026, isWild: true);
                AssertUnchanged(deck, snap, "matrix extreme " + deck.Id + " vs " + opp.Id);
                AssertValidVariant(wildLibrary, deck, extreme, "extreme-vs-" + opp.Id);
                verifiedVariants++;
            }
        }
        return verifiedVariants;
    }

    private static void AssertValidVariant(NpcDeckLibrary wildLibrary, NpcDeckEntry original, TechSwapResult res, string label)
    {
        var swapped = res.Deck;
        string ctx = original.Id + " [" + label + "]";

        // 1. NpcDeckLibrary.Validate() legality (size, count 1..2, duplicate rows, Black Empire, tags)
        var lib = new NpcDeckLibrary(wildLibrary.Schema, wildLibrary.LibraryVersion, wildLibrary.ActiveMeta, new[] { swapped });
        var problems = lib.Validate();
        Program.Require(problems.Count == 0, ctx + " NpcDeckLibrary.Validate failed: " + string.Join("; ", problems));

        // 2. Card-level legality: deck size, copy limit <= 2, legendary <= 1, no duplicate card rows, class legality, Wild legality
        var expanded = swapped.ExpandedCardIds().ToList();
        int expectedSize = LocalDecks.DeckSize(original.ExpandedCardIds());
        Program.Require(expanded.Count == expectedSize, $"{ctx}: size {expanded.Count} != expected {expectedSize}");
        Program.Require(swapped.Cards.GroupBy(c => c.Id, StringComparer.Ordinal).All(g => g.Count() == 1),
            ctx + ": duplicate card rows");

        CardClass deckClass;
        Program.Require(Enum.TryParse(swapped.Class, true, out deckClass), ctx + ": invalid class " + swapped.Class);

        var expandedCards = expanded.Select(Cards.FromId).ToList();
        var touristClass = LocalDecks.TouristClass(expandedCards, deckClass);

        var copyGroupCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        bool isHighlander = DeckRestrictions.IsHighlander(original);
        bool isPure = DeckRestrictions.IsPurePaladin(original);
        bool isOdd = DeckRestrictions.IsOdd(original);
        bool isEven = DeckRestrictions.IsEven(original);

        foreach (string id in expanded)
        {
            var card = Cards.FromId(id);
            Program.Require(card != null, $"{ctx}: unknown card {id}");
            Program.Require(LocalDecks.IsLegalWildCard(id), $"{ctx}: illegal Wild card {id}");
            if (isPure)
                Program.Require(card.Class == CardClass.PALADIN, $"{ctx}: Pure Paladin violated by {id} ({card.Class})");
            else
                Program.Require(LocalDecks.IsAllowedInDeck(card, deckClass, touristClass),
                    $"{ctx}: class legality violated by {id} ({card.Class} vs {deckClass}, tourist {touristClass})");

            string group = LocalCardCatalog.DeckCopyGroup(id);
            copyGroupCounts.TryGetValue(group, out int c);
            copyGroupCounts[group] = c + 1;
            int maxCopies = isHighlander || card.Rarity == Rarity.LEGENDARY ? 1 : 2;
            Program.Require(copyGroupCounts[group] <= maxCopies,
                $"{ctx}: copy group {group} exceeded limit ({copyGroupCounts[group]} > {maxCopies}) for {id}");
        }

        // 3. Odd / Even cost parity preservation on added cards and enabler retention
        if (isOdd)
        {
            Program.Require(expanded.Contains("GIL_826"), ctx + ": lost GIL_826");
            foreach (var swap in res.Swaps)
                Program.Require((Cards.FromId(swap.AddedCardId).Cost % 2) == 1,
                    $"{ctx}: Odd deck added even card {swap.AddedCardId}");
        }
        if (isEven)
        {
            Program.Require(expanded.Contains("GIL_692"), ctx + ": lost GIL_692");
            foreach (var swap in res.Swaps)
                Program.Require((Cards.FromId(swap.AddedCardId).Cost % 2) == 0,
                    $"{ctx}: Even deck added odd card {swap.AddedCardId}");
        }

        // 4. Protected cards never removed
        foreach (var swap in res.Swaps)
        {
            Program.Require(!DeckRestrictions.IsProtectedCard(swap.RemovedCardId),
                $"{ctx}: removed protected card {swap.RemovedCardId}");
            Program.Require(!original.Sideboards.Any(sb => string.Equals(sb.Owner, swap.RemovedCardId, StringComparison.Ordinal)),
                $"{ctx}: removed sideboard owner {swap.RemovedCardId}");
        }

        // 5. AutoDeckPlan.Derive succeeds and produces a non-empty valid plan
        var plan = AutoDeckPlan.Derive(swapped);
        Program.Require(plan != null && plan.DeckId == swapped.Id && plan.MulliganRules.Count > 0 && plan.CardRoles.Count > 0,
            ctx + ": AutoDeckPlan.Derive failed or returned empty plan");
    }

    private static List<PlayerMatchSignal> BuildWindowSignals(TechNeed need, int count)
    {
        var list = new List<PlayerMatchSignal>(count);
        for (int i = 0; i < count; i++)
            list.Add(new PlayerMatchSignal(need, "sig-" + i, (i % 2) == 0));
        return list;
    }

    private static NpcDeckEntry RequireDeck(NpcDeckLibrary library, string id)
    {
        var deck = library.Find(id);
        Program.Require(deck != null, "Missing required deck in wild-decks-v1.json: " + id);
        return deck;
    }

    private static List<string> Snapshot(NpcDeckEntry deck) => deck.ExpandedCardIds().ToList();

    private static void AssertUnchanged(NpcDeckEntry deck, List<string> before, string ctx)
    {
        var after = deck.ExpandedCardIds().ToList();
        Program.Require(before.SequenceEqual(after), "Source NpcDeckEntry mutated in " + ctx);
    }

    private static void AssertSameResult(TechSwapResult a, TechSwapResult b, string ctx)
    {
        Program.Require(a.DetectedNeeds == b.DetectedNeeds, ctx + ": DetectedNeeds mismatch");
        Program.Require(a.Swaps.Count == b.Swaps.Count, ctx + ": swap count mismatch");
        for (int i = 0; i < a.Swaps.Count; i++)
        {
            Program.Require(a.Swaps[i].RemovedCardId == b.Swaps[i].RemovedCardId
                && a.Swaps[i].AddedCardId == b.Swaps[i].AddedCardId
                && a.Swaps[i].Reason == b.Swaps[i].Reason,
                ctx + ": swap[" + i + "] mismatch");
        }
        Program.Require(a.Deck.ExpandedCardIds().SequenceEqual(b.Deck.ExpandedCardIds()),
            ctx + ": resulting card list mismatch");
    }

    private static EngineCard SafeCard(string id)
    {
        try { return Cards.FromId(id); }
        catch (KeyNotFoundException) { return null; }
    }

    private static bool HasTag(EngineCard card, GameTag tag)
    {
        return card != null && card.Tags != null && card.Tags.TryGetValue(tag, out int v) && v > 0;
    }
}
