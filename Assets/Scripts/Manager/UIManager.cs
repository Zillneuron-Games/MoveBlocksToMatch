using System;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    private int steps;
    private int coins;

    private int bestSteps;
    private int minimalSteps;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
        }
        else
        {
            Instance = this;
        }
    }

    public bool ChangeGameplayState(EGameplayState gameMode, Action nextAction)
    {
        Debug.LogError($"Change Mode : {gameMode}");

        return true;
    }

    public void UpdateGameInfo(int stepsCount, int bestSteps, int coins)
    {
        this.steps = stepsCount;
        this.bestSteps = bestSteps;
        this.coins = coins;
    }

    public void CreateGame(int minimalSteps, int bestSteps)
    {
        this.minimalSteps = minimalSteps;
        this.steps = 0;
        this.coins = 0;
        this.bestSteps = bestSteps;
    }

    public void Disable()
    {
        Debug.LogError("Disable!");
    }
}
