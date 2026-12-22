using TMPro;
using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private MissionInventory inventory;
    [SerializeField] private MissionManager missionManager;

    [Header("Score Values")]
    [SerializeField] private int pointsPerRemainingSecond = 1;
    [SerializeField] private int pointsPerRemainingChance = 250;
    [SerializeField] private int objectiveBonus = 500;

    [Header("Rank Thresholds")]
    [SerializeField] private int sRankMinimum = 2200;
    [SerializeField] private int aRankMinimum = 1700;
    [SerializeField] private int bRankMinimum = 1100;

    [Header("Results UI")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text rankText;

    private bool scoreCalculated;

    public void CalculateFinalScore()
    {
        if (scoreCalculated)
            return;

        if (inventory == null || missionManager == null)
        {
            Debug.LogError("Assign the inventory and mission manager to ScoreManager.", this);
            return;
        }

        int itemPoints = 0;

        foreach (InventoryStack stack in inventory.Items)
        {
            if (stack.item != null)
                itemPoints += stack.item.ScoreValue * stack.quantity;
        }

        int timePoints =
            Mathf.FloorToInt(missionManager.TimeRemaining) * pointsPerRemainingSecond;

        int chancePoints =
            missionManager.ChancesRemaining * pointsPerRemainingChance;

        int objectivePoints =
            missionManager.ObjectiveComplete ? objectiveBonus : 0;

        int totalScore = itemPoints + timePoints + chancePoints + objectivePoints;
        string rank = GetRank(totalScore);

        if (scoreText != null)
            scoreText.text = $"Score: {totalScore}";

        if (rankText != null)
            rankText.text = $"Rank: {rank}";

        if (scoreText != null)
            scoreText.gameObject.SetActive(true);

        if (rankText != null)
            rankText.gameObject.SetActive(true);

        scoreCalculated = true;
        Debug.Log($"Final score: {totalScore}. Rank: {rank}.");
    }

    private string GetRank(int score)
    {
        if (score >= sRankMinimum) return "S";
        if (score >= aRankMinimum) return "A";
        if (score >= bRankMinimum) return "B";
        return "C";
    }
}