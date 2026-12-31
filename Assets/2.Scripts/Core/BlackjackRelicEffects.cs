using System;
using System.Collections.Generic;
using System.Reflection;
using BlackjackRoguelike.Relics;

internal static class BlackjackRelicEffects
{
    // PR #36 can land separately from Core. Bind its additional APIs when present.
    private delegate bool RecordResultWithWinType(QuestRelicRun quests, Guid roundId, bool? won,
        IList<RelicDataSO> ownedRelics, Action<string> onDestroyed, BlackjackWinType? winType);
    private delegate UnitSummonCard TransformSummon(UnitSummonCard card, IReadOnlyList<RelicDataSO> ownedRelics,
        bool charlieWin);

    private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly RecordResultWithWinType recordWithWinType = (RecordResultWithWinType)
        typeof(QuestRelicRun).GetMethod(nameof(QuestRelicRun.RecordBlackjackResult), new[]
        {
            typeof(Guid), typeof(bool?), typeof(IList<RelicDataSO>), typeof(Action<string>), typeof(BlackjackWinType?)
        })?.CreateDelegate(typeof(RecordResultWithWinType));
    private static readonly TransformSummon transformSummon = (TransformSummon)
        typeof(SummonStatRelics).GetMethod("GetEffectiveSummonCard")?.CreateDelegate(typeof(TransformSummon));
    private static readonly Type rewardEffectType = typeof(RelicEffectSO).Assembly
        .GetType("BlackjackRoguelike.Relics.BlackjackWinRewardEffectSO");
    private static readonly PropertyInfo validRewards = rewardEffectType?.GetProperty("HasValidRewards", InstanceMembers);
    private static readonly MethodInfo rollReward = rewardEffectType?.GetMethod("RollReward", InstanceMembers);

    internal static bool RecordResult(QuestRelicRun quests, Guid roundId, bool? won, IList<RelicDataSO> ownedRelics,
        Action<string> onDestroyed, BlackjackWinType? winType)
    {
        if (recordWithWinType != null)
            return recordWithWinType(quests, roundId, won, ownedRelics, onDestroyed, winType);

        quests.RecordBlackjackResult(roundId, won, ownedRelics, onDestroyed);
        return false;
    }

    internal static UnitSummonCard GetEffectiveSummonCard(UnitSummonCard card, IReadOnlyList<RelicDataSO> ownedRelics,
        bool charlieWin) => charlieWin && transformSummon != null ? transformSummon(card, ownedRelics, true) : card;

    internal static bool HasWinReward(RelicEffectSO effect) =>
        effect != null && effect.GetType() == rewardEffectType && rollReward != null
        && validRewards?.GetValue(effect) is true;

    internal static RelicDataSO RollWinReward(RelicEffectSO effect) =>
        HasWinReward(effect) ? (RelicDataSO)rollReward.Invoke(effect, null) : null;
}
