using System;
using System.IO;
using UnityEngine;

internal enum FirstRunTutorialStatus { NotOffered, Active, Finished }

[Serializable]
internal sealed class CoreProgressSave
{
    internal const int CurrentVersion = 1;

    public int version;
    public int highestStage;
    public bool hasCheckpoint;
    public RunCheckpoint checkpoint;
    public RunSummary lastRun;
    public FirstRunTutorialStatus tutorialStatus;
}

[Serializable]
internal sealed class RunSummary
{
    public int stage;
    public bool cleared;
    public int blackjackWins;
    public int charlieWins;
    public int finalGold;
    public string[] relicNames;

    public int ClearedStages => cleared ? stage : stage - 1;
}

[Serializable]
internal sealed class RunCheckpoint
{
    public int roundNumber;
    public int chips;
    public int gold;
    public bool stageWon;
    public int blackjackWins;
    public int charlieWins;
    public string[] cardIds;
    public int[] activeCardIndices;
    public int relicStockCycle;
    public string[] relicStockIds;
    public string[] soldRepeatableRelicIds;
    public int relicRerolls;
    public int cardRemovals;
    public int cardChanges;
    public RelicAcquisition[] relics;
    public int[] aceCardIndices;
    public UnitEntry[] units;
    public FormationEntry[] formation;

    [Serializable]
    internal sealed class RelicAcquisition
    {
        public string relicId;
        public int[] cardIndices;
        public int questWins;
    }

    [Serializable]
    internal sealed class UnitEntry
    {
        public string id;
        public UnitSummonCard.CardSuit suit;
        public UnitSummonCard.CardRank rank;
        public bool lowAce;
        public int blackjackPercent;
        public StatEntry strength;
        public StatEntry agility;
        public StatEntry intelligence;
        public StatEntry luck;
    }

    [Serializable]
    internal struct StatEntry
    {
        public int absorption;
        public int relic;
        public int blackjack;

        public StatEntry(UnitStatBreakdown stat)
        {
            absorption = stat.AbsorptionBonus;
            relic = stat.RelicBonus;
            blackjack = stat.BlackjackAdjustment;
        }

        public UnitStatBreakdown Restore(int baseValue) => new UnitStatBreakdown(baseValue, absorption, relic, blackjack);
    }

    [Serializable]
    internal struct FormationEntry
    {
        public string unitId;
        public GridLine line;
        public int lane;
    }
}

internal sealed class RunCheckpointStore
{
    private readonly string path;

    public RunCheckpointStore(string path)
    {
        this.path = path;
    }

    public bool TryLoad(out CoreProgressSave save)
    {
        save = null;
        try
        {
            if (File.Exists(path))
            {
                save = JsonUtility.FromJson<CoreProgressSave>(File.ReadAllText(path));
                return save != null;
            }
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Debug.LogWarning($"Could not read the run checkpoint. {exception.Message}");
            return false;
        }
    }

    public bool TrySave(CoreProgressSave save)
    {
        string temporaryPath = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(temporaryPath, JsonUtility.ToJson(save));
            if (File.Exists(path)) File.Replace(temporaryPath, path, null);
            else File.Move(temporaryPath, path);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning($"Could not write the run checkpoint. {exception.Message}");
            return false;
        }
    }
}
