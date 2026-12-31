using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using EngineCard = SabberStoneCore.Model.Card;

// Adaptive tech swaps for NPC decks (issue #881 Workstream C).
// Two strict modes:
//   - Fair pocket meta (ApplyPocketMeta): reads only *finished* matches, requires a TechNeed in >= 2 of the last 6, swaps at most 1 flex card.
//   - Extreme instant counter tech (ApplyInstantCounterTech): opt-in Unfair Extreme only; inspects the opponent's list and swaps up to 2 flex cards.
// Both modes preserve deck restrictions (Highlander, Odd, Even, Renathal, Pure Paladin), deck size, class/format legality, and copy limits,
// and never mutate the source NpcDeckEntry.
[Flags]
public enum TechNeed
{
    None = 0,
    Weapon = 1,
    Secret = 2,
    Combo = 4,
    Graveyard = 8,
    AggroBoard = 16,
    BigThreat = 32
}

public sealed class PlayerMatchSignal
{
    public TechNeed Needs { get; }
    public string ArchetypeId { get; }
    public bool PlayerWon { get; }

    public PlayerMatchSignal(TechNeed needs, string archetypeId, bool playerWon)
    {
        Needs = needs;
        ArchetypeId = archetypeId;
        PlayerWon = playerWon;
    }
}

public sealed class TechSwapEntry
{
    public string RemovedCardId { get; }
    public string AddedCardId { get; }
    public string Reason { get; }

    public TechSwapEntry(string removedCardId, string addedCardId, string reason)
    {
        RemovedCardId = removedCardId;
        AddedCardId = addedCardId;
        Reason = reason;
    }
}

public sealed class TechSwapResult
{
    public NpcDeckEntry Deck { get; }
    public IReadOnlyList<TechSwapEntry> Swaps { get; }
    public TechNeed DetectedNeeds { get; }

    public TechSwapResult(NpcDeckEntry deck, IEnumerable<TechSwapEntry> swaps, TechNeed detectedNeeds)
    {
        Deck = deck ?? throw new ArgumentNullException(nameof(deck));
        Swaps = Array.AsReadOnly((swaps ?? Enumerable.Empty<TechSwapEntry>()).ToArray());
        DetectedNeeds = detectedNeeds;
    }
}

public static class DeckRestrictions
{
    private const GameTag TitanTag = (GameTag)2772;
    private const GameTag QuestlineTag = (GameTag)1725;
    private const GameTag SideQuestTag = (GameTag)1192;
    private const GameTag StartOfGameTag = (GameTag)968;

    private static readonly HashSet<string> HighlanderPayoffs = new HashSet<string>(StringComparer.Ordinal)
    {
        "LOE_011", "CORE_LOE_011", "WW_0700", "ULD_003"
    };

    private static readonly HashSet<string> NoMinionPayoffs = new HashSet<string>(StringComparer.Ordinal)
    {
        "BT_002", "BT_003", "SW_114", "LOOT_103"
    };

    private static readonly HashSet<string> BigRecruitEnablers = new HashSet<string>(StringComparer.Ordinal)
    {
        "ICC_235", "KAR_114", "ICC_213", "LOOT_507", "DAL_724", "REV_923", "BOT_099", "GVG_029"
    };

    private static readonly HashSet<string> ProtectedCardIds = new HashSet<string>(StringComparer.Ordinal)
    {
        // Deck-restriction enablers & sideboards
        "GIL_826", "GIL_692", "REV_018", "LOE_011", "CORE_LOE_011", "WW_0700", "ULD_003", "ETC_080",
        // Core win conditions, quests, combo pieces, hero/titan anchors
        "LOOT_542", "SW_091", "UNG_028", "EX1_365", "MAW_016", "SCH_428", "GIL_820", "LOOT_358",
        "LOOT_161", "LOOT_420", "ICC_831", "TTN_960", "OG_133", "BT_255", "VAC_501", "SW_039", "SW_028"
    };

    public static bool IsHighlander(NpcDeckEntry deck) => deck != null && IsHighlander(deck.ExpandedCardIds());

    public static bool IsHighlander(IEnumerable<string> cardIds)
    {
        if (cardIds == null) return false;
        var list = cardIds.Where(id => !string.IsNullOrEmpty(id)).ToList();
        if (list.Count == 0) return false;
        if (list.Any(id => HighlanderPayoffs.Contains(id))) return true;
        if (list.Count >= 30 && list.Distinct(StringComparer.Ordinal).Count() == list.Count) return true;
        return false;
    }

    public static bool IsOdd(NpcDeckEntry deck) => deck != null && IsOdd(deck.ExpandedCardIds());
    public static bool IsOdd(IEnumerable<string> cardIds) => cardIds != null && cardIds.Contains("GIL_826", StringComparer.Ordinal);

    public static bool IsEven(NpcDeckEntry deck) => deck != null && IsEven(deck.ExpandedCardIds());
    public static bool IsEven(IEnumerable<string> cardIds) => cardIds != null && cardIds.Contains("GIL_692", StringComparer.Ordinal);

    public static bool IsRenathal(NpcDeckEntry deck) => deck != null && IsRenathal(deck.ExpandedCardIds());
    public static bool IsRenathal(IEnumerable<string> cardIds) => cardIds != null && cardIds.Contains("REV_018", StringComparer.Ordinal);

    public static bool IsPurePaladin(NpcDeckEntry deck) => deck != null && IsPurePaladin(deck.Class, deck.ExpandedCardIds());

    public static bool IsPurePaladin(string cardClass, IEnumerable<string> cardIds)
    {
        if (!string.Equals(cardClass, "PALADIN", StringComparison.OrdinalIgnoreCase) || cardIds == null) return false;
        int checkedCount = 0;
        foreach (string id in cardIds)
        {
            EngineCard card;
            if (!TryGetCard(id, out card)) continue;
            checkedCount++;
            if (card.Class != CardClass.PALADIN) return false;
        }
        return checkedCount > 0;
    }

    public static bool IsNoMinionDeck(NpcDeckEntry deck) => deck != null && IsNoMinionDeck(deck.ExpandedCardIds());

    public static bool IsNoMinionDeck(IEnumerable<string> cardIds)
    {
        if (cardIds == null) return false;
        int checkedCount = 0;
        int minionCount = 0;
        bool hasPayoff = false;
        foreach (string id in cardIds)
        {
            if (string.IsNullOrEmpty(id)) continue;
            if (NoMinionPayoffs.Contains(id)) hasPayoff = true;
            EngineCard card;
            if (!TryGetCard(id, out card)) continue;
            checkedCount++;
            if (card.Type == CardType.MINION) minionCount++;
        }
        return minionCount == 0 && (checkedCount > 0 || hasPayoff);
    }

    public static bool IsProtectedBigRecruitPool(NpcDeckEntry deck) => deck != null && IsProtectedBigRecruitPool(deck.ExpandedCardIds());

    public static bool IsProtectedBigRecruitPool(IEnumerable<string> cardIds)
    {
        if (cardIds == null) return false;
        bool hasEnabler = false;
        int minionCount = 0;
        int highCostMinions = 0;
        foreach (string id in cardIds)
        {
            if (string.IsNullOrEmpty(id)) continue;
            if (BigRecruitEnablers.Contains(id)) hasEnabler = true;
            EngineCard card;
            if (!TryGetCard(id, out card)) continue;
            if (card.Type == CardType.MINION)
            {
                minionCount++;
                if (card.Cost >= 6) highCostMinions++;
            }
        }
        return hasEnabler && minionCount > 0 && highCostMinions * 2 >= minionCount;
    }

    public static bool IsProtectedCard(string cardId)
    {
        if (string.IsNullOrEmpty(cardId)) return true;
        if (ProtectedCardIds.Contains(cardId)) return true;
        EngineCard card;
        if (!TryGetCard(cardId, out card)) return true;
        if (card.Rarity == Rarity.LEGENDARY) return true;
        if (card.Type == CardType.HERO) return true;
        if (card.IsQuest) return true;
        if (HasPositiveTag(card, TitanTag) || HasPositiveTag(card, QuestlineTag)
            || HasPositiveTag(card, SideQuestTag) || HasPositiveTag(card, StartOfGameTag))
            return true;
        return false;
    }

    public static bool IsValidSwap(NpcDeckEntry original, string removeId, string addId, bool isWild)
    {
        if (original == null || string.IsNullOrEmpty(removeId) || string.IsNullOrEmpty(addId)) return false;
        if (string.Equals(removeId, addId, StringComparison.Ordinal)) return false;
        if (IsProtectedCard(removeId)) return false;
        if (original.Sideboards.Any(sb => string.Equals(sb.Owner, removeId, StringComparison.Ordinal))) return false;
        if (NpcDeckLibrary.IsBlackEmpire(addId)) return false;
        // Never inject deck-size altering cards or restriction enablers via tech swaps.
        if (string.Equals(addId, "REV_018", StringComparison.Ordinal) || string.Equals(addId, "GIL_826", StringComparison.Ordinal)
            || string.Equals(addId, "GIL_692", StringComparison.Ordinal))
            return false;

        var cards = original.ExpandedCardIds().ToList();
        int removeIndex = cards.IndexOf(removeId);
        if (removeIndex < 0) return false;

        EngineCard addCard;
        if (!TryGetCard(addId, out addCard) || !addCard.Collectible || !addCard.Implemented) return false;

        CardClass deckClass;
        if (!Enum.TryParse(original.Class, true, out deckClass)) return false;
        if (IsPurePaladin(original))
        {
            if (addCard.Class != CardClass.PALADIN) return false;
        }
        else if (addCard.Class != deckClass && addCard.Class != CardClass.NEUTRAL)
        {
            return false;
        }

        if (isWild)
        {
            if (!LocalDecks.IsLegalWildCard(addId)) return false;
        }
        else
        {
            if (!LocalCardCatalog.IsStandardId(addId)) return false;
        }

        if (IsOdd(cards) && (addCard.Cost % 2) != 1) return false;
        if (IsEven(cards) && (addCard.Cost % 2) != 0) return false;

        if (addCard.Type == CardType.MINION)
        {
            if (IsNoMinionDeck(cards)) return false;
            if (IsProtectedBigRecruitPool(cards)) return false;
        }

        var after = new List<string>(cards);
        after[removeIndex] = addId;

        if (LocalDecks.DeckSize(after) != cards.Count) return false;

        string addGroup = LocalCardCatalog.DeckCopyGroup(addId);
        int groupCount = 0;
        foreach (string id in after)
        {
            if (string.Equals(LocalCardCatalog.DeckCopyGroup(id), addGroup, StringComparison.Ordinal))
                groupCount++;
        }

        bool highlander = IsHighlander(cards);
        int maxCopies = highlander || addCard.Rarity == Rarity.LEGENDARY ? 1 : 2;
        if (groupCount > maxCopies) return false;

        return true;
    }

    internal static bool TryGetCard(string cardId, out EngineCard card)
    {
        card = null;
        if (string.IsNullOrEmpty(cardId)) return false;
        try
        {
            card = Cards.FromId(cardId);
            return card != null;
        }
        catch (KeyNotFoundException)
        {
            return false;
        }
    }

    internal static bool HasPositiveTag(EngineCard card, GameTag tag)
    {
        if (card == null || card.Tags == null) return false;
        int value;
        return card.Tags.TryGetValue(tag, out value) && value > 0;
    }
}

public static class AdaptiveTechSwaps
{
    public const int PocketMetaWindow = 6;
    public const int PocketMetaThreshold = 2;
    public const int PocketMetaMaxSwaps = 1;
    public const int ExtremeMaxSwaps = 2;

    private static readonly TechNeed[] NeedPriority =
    {
        TechNeed.Secret,
        TechNeed.Weapon,
        TechNeed.Combo,
        TechNeed.Graveyard,
        TechNeed.AggroBoard,
        TechNeed.BigThreat
    };

    private static readonly HashSet<string> KnownComboEnablers = new HashSet<string>(StringComparer.Ordinal)
    {
        "LOOT_542", "SW_091", "UNG_028", "EX1_365", "MAW_016", "SCH_428", "GIL_820", "LOOT_358",
        "LOOT_161", "LOOT_420", "ICC_831", "BT_255", "SW_039", "SW_028"
    };

    // Curated, verified-implemented neutral tech candidates per need.
    // Standard/Core-legal IDs are listed first so Standard decks receive legal tech before Wild fallbacks.
    private static readonly Dictionary<TechNeed, string[]> CandidatesByNeed = new Dictionary<TechNeed, string[]>
    {
        [TechNeed.Weapon] = new[]
        {
            "CORE_SW_072", // Rustrot Viper (Core/Standard+Wild)
            "EX1_066",     // Acidic Swamp Ooze (Wild)
            "LOOT_122",    // Corrosive Sludge (Wild)
            "DRG_082"      // Kobold Stickyfinger (Wild)
        },
        [TechNeed.Secret] = new[]
        {
            "OG_254",      // Eater of Secrets (Wild)
            "GIL_648",     // Chief Inspector (Wild)
            "GVG_074",     // Kezan Mystic (Wild)
            "MAW_032"      // Tight-Lipped Witness (Wild)
        },
        [TechNeed.Combo] = new[]
        {
            "CORE_CFM_790", // Dirty Rat (Core/Standard+Wild)
            "CORE_SCH_713", // Cult Neophyte (Core/Standard+Wild)
            "CORE_REV_946", // Steamcleaner (Core/Standard+Wild)
            "FP1_030",      // Loatheb (Wild)
            "JAM_034",      // Speaker Stomper (Wild)
            "WC_030",       // Mutanus the Devourer (Wild)
            "REV_238",      // Theotar, the Mad Duke (Wild)
            "TSC_032",      // Blademaster Okani (Wild)
            "BAR_074",      // Far Watch Post (Wild)
            "YOD_033",      // Boompistol Bully (Wild)
            "CFM_790"       // Dirty Rat (Wild)
        },
        [TechNeed.Graveyard] = new[]
        {
            "CORE_SW_066", // Royal Librarian (Core/Standard+Wild)
            "EX1_048",     // Spellbreaker (Wild)
            "CS2_203",     // Ironbeak Owl (Wild)
            "TSC_926"      // Smothering Starfish (Wild)
        },
        [TechNeed.AggroBoard] = new[]
        {
            "CORE_NEW1_021", // Doomsayer (Core/Standard+Wild)
            "CORE_UNG_928",  // Tar Creeper (Core/Standard+Wild)
            "CORE_NEW1_020", // Wild Pyromancer (Core/Standard+Wild)
            "FP1_024",       // Unstable Ghoul (Wild)
            "EX1_093",       // Defender of Argus (Wild)
            "EX1_085"        // Mind Control Tech (Wild)
        },
        [TechNeed.BigThreat] = new[]
        {
            "CORE_EX1_005", // Big Game Hunter (Core/Standard+Wild)
            "CORE_EX1_002", // The Black Knight (Core/Standard+Wild)
            "CORE_SW_066",  // Royal Librarian (Core/Standard+Wild)
            "EX1_005",      // Big Game Hunter (Wild)
            "EX1_048",      // Spellbreaker (Wild)
            "CS2_203"       // Ironbeak Owl (Wild)
        }
    };

    private static readonly HashSet<string> AllTechIds = new HashSet<string>(
        CandidatesByNeed.Values.SelectMany(ids => ids), StringComparer.Ordinal);

    public static TechNeed DetectNeeds(IEnumerable<string> deckCardIds)
    {
        if (deckCardIds == null) return TechNeed.None;
        int weapons = 0, strongWeapons = 0, secrets = 0, spells = 0;
        int deathrattles = 0, graveyardSynergy = 0;
        int cheapMinions = 0, cheapCards = 0, totalCost = 0, cardCount = 0;
        int bigMinions = 0;
        bool hasComboEnabler = false;

        foreach (string id in deckCardIds)
        {
            if (string.IsNullOrEmpty(id)) continue;
            if (KnownComboEnablers.Contains(id)) hasComboEnabler = true;
            EngineCard card;
            if (!DeckRestrictions.TryGetCard(id, out card)) continue;

            cardCount++;
            totalCost += card.Cost;
            string text = card.Text ?? string.Empty;

            if (card.IsQuest) hasComboEnabler = true;

            if (card.Type == CardType.WEAPON)
            {
                weapons++;
                if (card.ATK >= 3) strongWeapons++;
            }
            else if (text.IndexOf("Equip ", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                weapons++;
            }

            if (card.IsSecret || DeckRestrictions.HasPositiveTag(card, GameTag.SECRET))
                secrets++;

            if (card.Type == CardType.SPELL)
                spells++;

            if (card.Type == CardType.MINION)
            {
                if (card.Deathrattle || DeckRestrictions.HasPositiveTag(card, GameTag.DEATHRATTLE))
                    deathrattles++;
                if (card.Cost <= 2)
                    cheapMinions++;
                if (card.Cost >= 7 || card.ATK >= 7)
                    bigMinions++;
            }

            if (text.IndexOf("resurrect", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("died this game", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("return a friendly", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                graveyardSynergy++;
            }

            if (card.Cost <= 2) cheapCards++;
        }

        TechNeed needs = TechNeed.None;
        if (weapons >= 3 || strongWeapons >= 2) needs |= TechNeed.Weapon;
        if (secrets >= 3) needs |= TechNeed.Secret;
        if (hasComboEnabler || spells >= 20) needs |= TechNeed.Combo;
        if (deathrattles >= 6 || graveyardSynergy >= 2) needs |= TechNeed.Graveyard;
        if (cheapMinions >= 12 || (cardCount > 0 && cheapCards >= 14 && (double)totalCost / cardCount <= 2.7))
            needs |= TechNeed.AggroBoard;
        if (bigMinions >= 6) needs |= TechNeed.BigThreat;
        return needs;
    }

    // Single-game observed-play classifier (used by live Hard pocket-meta reading ONLY finished match played cards).
    public static TechNeed DetectObservedNeeds(IEnumerable<string> playedCardIds)
    {
        if (playedCardIds == null) return TechNeed.None;
        int weapons = 0, strongWeapons = 0, secrets = 0, spells = 0;
        int deathrattles = 0, graveyardSynergy = 0;
        int cheapMinions = 0, bigMinions = 0;
        bool hasComboEnabler = false;

        foreach (string id in playedCardIds)
        {
            if (string.IsNullOrEmpty(id)) continue;
            if (KnownComboEnablers.Contains(id)) hasComboEnabler = true;
            EngineCard card;
            if (!DeckRestrictions.TryGetCard(id, out card)) continue;

            string text = card.Text ?? string.Empty;
            if (card.IsQuest) hasComboEnabler = true;
            if (card.Type == CardType.WEAPON)
            {
                weapons++;
                if (card.ATK >= 3) strongWeapons++;
            }
            else if (text.IndexOf("Equip ", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                weapons++;
            }
            if (card.IsSecret || DeckRestrictions.HasPositiveTag(card, GameTag.SECRET)) secrets++;
            if (card.Type == CardType.SPELL) spells++;
            if (card.Type == CardType.MINION)
            {
                if (card.Deathrattle || DeckRestrictions.HasPositiveTag(card, GameTag.DEATHRATTLE)) deathrattles++;
                if (card.Cost <= 2) cheapMinions++;
                if (card.Cost >= 7 || card.ATK >= 7) bigMinions++;
            }
            if (text.IndexOf("resurrect", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("died this game", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("return a friendly", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                graveyardSynergy++;
            }
        }

        TechNeed needs = TechNeed.None;
        if (weapons >= 2 || strongWeapons >= 1) needs |= TechNeed.Weapon;
        if (secrets >= 2) needs |= TechNeed.Secret;
        if (hasComboEnabler || spells >= 8) needs |= TechNeed.Combo;
        if (deathrattles >= 3 || graveyardSynergy >= 1) needs |= TechNeed.Graveyard;
        if (cheapMinions >= 5) needs |= TechNeed.AggroBoard;
        if (bigMinions >= 3) needs |= TechNeed.BigThreat;
        return needs;
    }

    // Fair pocket-meta adaptation: looks ONLY at the last 6 finished matches, requires a need in >= 2 of them,
    // and swaps at most 1 flex card deterministically.
    public static TechSwapResult ApplyPocketMeta(NpcDeckEntry deck, IReadOnlyList<PlayerMatchSignal> recentFinishedMatches,
        int seed, bool isWild)
    {
        if (deck == null) throw new ArgumentNullException(nameof(deck));
        if (recentFinishedMatches == null || recentFinishedMatches.Count == 0)
            return new TechSwapResult(deck, Array.Empty<TechSwapEntry>(), TechNeed.None);

        int start = Math.Max(0, recentFinishedMatches.Count - PocketMetaWindow);
        var counts = new Dictionary<TechNeed, int>();
        foreach (TechNeed need in NeedPriority) counts[need] = 0;

        for (int i = start; i < recentFinishedMatches.Count; i++)
        {
            var signal = recentFinishedMatches[i];
            if (signal == null || signal.Needs == TechNeed.None) continue;
            foreach (TechNeed need in NeedPriority)
            {
                if ((signal.Needs & need) != 0)
                    counts[need]++;
            }
        }

        var qualifying = NeedPriority
            .Where(n => counts[n] >= PocketMetaThreshold)
            .OrderByDescending(n => counts[n])
            .ThenBy(n => (int)n)
            .ToList();

        TechNeed detected = TechNeed.None;
        foreach (TechNeed need in qualifying) detected |= need;
        if (detected == TechNeed.None)
            return new TechSwapResult(deck, Array.Empty<TechSwapEntry>(), TechNeed.None);

        return ApplySwaps(deck, qualifying, detected, PocketMetaMaxSwaps, seed, isWild, "pocket-meta");
    }

    // Opt-in Unfair Extreme counter-tech: inspects the opponent's deck list directly and swaps up to 2 flex cards deterministically.
    public static TechSwapResult ApplyInstantCounterTech(NpcDeckEntry deck, IReadOnlyList<string> opponentDeckCardIds,
        int seed, bool isWild)
    {
        if (deck == null) throw new ArgumentNullException(nameof(deck));
        TechNeed detected = DetectNeeds(opponentDeckCardIds);
        if (detected == TechNeed.None)
            return new TechSwapResult(deck, Array.Empty<TechSwapEntry>(), TechNeed.None);

        var ordered = NeedPriority.Where(n => (detected & n) != 0).ToList();
        return ApplySwaps(deck, ordered, detected, ExtremeMaxSwaps, seed, isWild, "extreme-counter");
    }

    private static TechSwapResult ApplySwaps(NpcDeckEntry original, IReadOnlyList<TechNeed> orderedNeeds,
        TechNeed detected, int maxSwaps, int seed, bool isWild, string mode)
    {
        var currentCards = original.ExpandedCardIds().ToList();
        var swaps = new List<TechSwapEntry>();
        var currentDeck = original;
        var usedRemoved = new HashSet<string>(StringComparer.Ordinal);
        var usedAddedGroups = new HashSet<string>(StringComparer.Ordinal);

        for (int n = 0; n < orderedNeeds.Count && swaps.Count < maxSwaps; n++)
        {
            TechNeed need = orderedNeeds[n];
            string[] candidates;
            if (!CandidatesByNeed.TryGetValue(need, out candidates)) continue;

            // Skip adding another copy of a tech category we already hold in the deck.
            var existingGroups = new HashSet<string>(
                currentCards.Select(LocalCardCatalog.DeckCopyGroup), StringComparer.Ordinal);

            bool swappedThisNeed = false;
            foreach (string candidate in candidates)
            {
                string candGroup = LocalCardCatalog.DeckCopyGroup(candidate);
                if (usedAddedGroups.Contains(candGroup)) continue;
                if (existingGroups.Contains(candGroup) && DeckRestrictions.IsHighlander(currentCards)) continue;

                // Pick deterministic flex slots sorted by preference (duplicate non-tech non-protected cards first).
                var flexCandidates = FlexCandidates(currentDeck, currentCards, usedRemoved, seed ^ (int)need ^ (swaps.Count * 7919));
                foreach (string removeId in flexCandidates)
                {
                    if (!DeckRestrictions.IsValidSwap(currentDeck, removeId, candidate, isWild)) continue;

                    int idx = currentCards.IndexOf(removeId);
                    if (idx < 0) continue;
                    currentCards[idx] = candidate;
                    usedRemoved.Add(removeId);
                    usedAddedGroups.Add(candGroup);
                    swaps.Add(new TechSwapEntry(removeId, candidate, mode + ":" + need));
                    currentDeck = CloneWithCards(original, currentCards);
                    swappedThisNeed = true;
                    break;
                }
                if (swappedThisNeed) break;
            }
        }

        if (swaps.Count == 0)
            return new TechSwapResult(original, Array.Empty<TechSwapEntry>(), detected);

        return new TechSwapResult(currentDeck, swaps, detected);
    }

    private static List<string> FlexCandidates(NpcDeckEntry deck, List<string> currentCards,
        HashSet<string> usedRemoved, int seed)
    {
        var counts = currentCards.GroupBy(id => id, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);

        return counts.Keys
            .Where(id => !usedRemoved.Contains(id)
                && !AllTechIds.Contains(id)
                && !DeckRestrictions.IsProtectedCard(id)
                && !deck.Sideboards.Any(sb => string.Equals(sb.Owner, id, StringComparison.Ordinal)))
            .OrderByDescending(id => counts[id] >= 2 ? 1 : 0)
            .ThenBy(id =>
            {
                EngineCard card;
                if (!DeckRestrictions.TryGetCard(id, out card)) return 99;
                // Prefer swapping out neutrals over class identity cards.
                return card.Class == CardClass.NEUTRAL ? 0 : 1;
            })
            .ThenBy(id => StableHash(id, seed))
            .ThenBy(id => id, StringComparer.Ordinal)
            .ToList();
    }

    private static NpcDeckEntry CloneWithCards(NpcDeckEntry original, IEnumerable<string> cardIds)
    {
        var grouped = cardIds
            .GroupBy(id => id, StringComparer.Ordinal)
            .Select(g => new NpcDeckCard(g.Key, g.Count()))
            .ToList();
        return new NpcDeckEntry(original.Id, original.Version, original.Name, original.Class, original.Hero,
            original.Origin, original.Admission, original.PlanId, original.Tags, original.Source, grouped, original.Sideboards);
    }

    private static int StableHash(string text, int seed)
    {
        unchecked
        {
            uint h = 2166136261u ^ (uint)seed;
            for (int i = 0; i < text.Length; i++)
                h = (h ^ text[i]) * 16777619u;
            return (int)(h & 0x7fffffff);
        }
    }
}
