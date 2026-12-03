using Zillneuron.Blockmates.Services.SignIn;

public class LevelStartData
{
    private int levelsCount;
    private int nextToLoadGameId;
    private LevelData[] gamesData;
    private LevelDataDynamic[] gamesDataDynamic;
   
    public int NextToLoadGame
    {
        get { return nextToLoadGameId; }
        set
        {
            if (value >= 1 && value <= levelsCount)
            {
                nextToLoadGameId = value;
            }
        }
    }
    /// <summary>True when a level follows the current one (false on the last level).</summary>
    public bool HasNextLevel
    {
        get { return nextToLoadGameId < levelsCount; }
    }

    public static LevelStartData CreateInstance(int nextGameId)
    {
        GlobalSettings settings = SettingsManager.Instance.Settings;
        int levelsCount = settings.LevelsCount;
        AccountService account = AccountService.Instance;
        LevelData[] gameData = account.Levels;
        LevelDataDynamic[] gameDataDynamic = account.LevelsDynamics;

        return new LevelStartData(levelsCount, nextGameId, gameData, gameDataDynamic);
    }

    public LevelStartData(int levelsCount, int nextGameId, LevelData[] gamesData, LevelDataDynamic[] gamesDataDynamic)
    {
        this.levelsCount = levelsCount;
        this.NextToLoadGame = nextGameId;
        this.gamesData = gamesData;
        this.gamesDataDynamic = gamesDataDynamic;
    }

    public void UpdateDynamicData(LevelDataDynamic gameDataDynamic)
    {
        gamesDataDynamic[gameDataDynamic.Id - 1] = gameDataDynamic;

        if (gameDataDynamic.Id < levelsCount)
        {
            LevelDataDynamic nextGameDataDynamic = gamesDataDynamic[gameDataDynamic.Id];

            if (nextGameDataDynamic.NumberOfGamesPlayed == 0)
            {
                // Not flushed here: RecordAttempt below saves PlayerPrefs, so a win costs one disk write instead of two.
                AccountService.Instance.SetNextGameId(nextGameDataDynamic.Id, flush: false);
            }
        }

        AccountService.Instance.RecordAttempt(gameDataDynamic.Id, gameDataDynamic.BestAttempt);
    }

    public LevelData GetGameData(int gameId)
    {
        return gamesData[gameId - 1];
    }

    public LevelDataDynamic GetGameDataDynamic(int gameId)
    {
        return gamesDataDynamic[gameId - 1];
    }
}
