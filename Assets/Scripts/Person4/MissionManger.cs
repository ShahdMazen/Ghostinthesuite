using TMPro;
using UnityEngine;
using UnityEngine.Events;


public class MissionManager : MonoBehaviour
{
    [Header("Starting Values")]
    [SerializeField] private float missionTimeSeconds = 480f;
    [SerializeField] private int startingChances = 3;
    [SerializeField] private float wrongCodePenaltySeconds = 15f;

    [Header("HUD")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text chancesText;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private TMP_Text resultText;

    [Header("Team Connections")]
    [SerializeField] private UnityEvent onChanceLost = new UnityEvent();
    [SerializeField] private UnityEvent onMissionWon = new UnityEvent();
    [SerializeField] private UnityEvent onMissionLost = new UnityEvent();

    private float timeRemaining;
    private int chancesRemaining;
    private bool objectiveComplete;
    private bool missionEnded;

    public float TimeRemaining => timeRemaining;
    public int ChancesRemaining => chancesRemaining;
    public bool ObjectiveComplete => objectiveComplete;

    private void Start()
    {
        timeRemaining = missionTimeSeconds;
        chancesRemaining = startingChances;

        if (resultText != null)
            resultText.text = "";

        UpdateHUD();
    }

    private void Update()
    {
        if (missionEnded)
            return;

        timeRemaining -= Time.deltaTime;

        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            EndMission(false, "Time ran out.");
            return;
        }

        UpdateHUD();
    }

    public void ApplyWrongCodePenalty()
    {
        ApplyTimePenalty(wrongCodePenaltySeconds);
    }

    public void ApplyTimePenalty(float seconds)
    {
        if (missionEnded || seconds <= 0f)
            return;

        timeRemaining = Mathf.Max(0f, timeRemaining - seconds);

        if (timeRemaining <= 0f)
            EndMission(false, "Time ran out.");

        UpdateHUD();
    }

    public void LoseChance()
    {
        if (missionEnded)
            return;

        chancesRemaining = Mathf.Max(0, chancesRemaining - 1);
        onChanceLost.Invoke();
        UpdateHUD();

        if (chancesRemaining == 0)
            EndMission(false, "No Chances remaining.");
    }

    public void CompleteObjective()
    {
        if (missionEnded)
            return;

        objectiveComplete = true;

        if (objectiveText != null)
            objectiveText.text = "Company data secured. Reach the exit.";
    }

    public void TryEscape()
    {
        if (missionEnded)
            return;

        if (!objectiveComplete)
        {
            if (resultText != null)
                resultText.text = "The company data is still missing.";

            return;
        }

        EndMission(true, "Mission complete. You escaped with the data.");
    }

    private void EndMission(bool won, string message)
    {
        if (missionEnded)
            return;

        missionEnded = true;

        if (resultText != null)
            resultText.text = message;

        if (won)
            onMissionWon.Invoke();
        else
            onMissionLost.Invoke();

        UpdateHUD();
    }

    private void UpdateHUD()
    {
        if (timerText != null)
        {
            int totalSeconds = Mathf.CeilToInt(timeRemaining);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            timerText.text = $"{minutes:00}:{seconds:00}";
        }

        if (chancesText != null)
            chancesText.text = $"Chances: {chancesRemaining}";

        if (objectiveText != null && !objectiveComplete)
            objectiveText.text = "Objective: Secure the company data.";
    }

    [ContextMenu("Test: Lose One Chance")]
    private void TestLoseChance()
    {
        LoseChance();
    }
}