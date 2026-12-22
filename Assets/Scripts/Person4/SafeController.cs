using TMPro;
using UnityEngine;
using UnityEngine.Events;
using System.Collections;
public class SafeController : MonoBehaviour
{
    [Header("Mission")]
    [SerializeField] private MissionInventory inventory;
    [SerializeField] private ItemDefinition safeCodeClue;
    [SerializeField] private ItemDefinition safeReward;

    [Header("UI")]
    [SerializeField] private TMP_InputField codeInput;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text clueText;

    [Header("Feedback")]
    [SerializeField] private Animator safeAnimator;
    [SerializeField] private string openTrigger = "Open";
    [SerializeField] private UnityEvent onWrongCode = new UnityEvent();
    [SerializeField] private MissionManager missionManager;

    [SerializeField] private Transform safeDoorPivot;
    [SerializeField] private Vector3 safeOpenRotation = new Vector3(0f, -100f, 0f);
    [SerializeField] private float safeOpenDuration = 1.25f;

    private string generatedCode;
    private bool isOpen;
    private int wrongAttempts;

    private void Start()
    {
        generatedCode = Random.Range(0, 1000).ToString("D3");
        RefreshClue();
        statusText.text = "Enter the safe code.";
    }

    public void SubmitCode()
    {
        if (isOpen)
            return;

        if (codeInput == null || inventory == null)
        {
            Debug.LogError("Assign the SafeController UI and MissionInventory.", this);
            return;
        }

        RefreshClue();

        if (codeInput.text.Trim() == generatedCode)
        {
            isOpen = true;
            statusText.text = "Safe opened.";

            if (safeReward != null)
                inventory.AddItem(safeReward);

            if (missionManager != null)
                missionManager.CompleteObjective();

            if (safeAnimator != null)
                safeAnimator.SetTrigger(openTrigger);

            if (safeDoorPivot != null)
                StartCoroutine(AnimateSafeDoor());

            Debug.Log("Correct code. Safe opened.", this);
            return;
        }

        wrongAttempts++;
        statusText.text = $"Wrong code. Attempts: {wrongAttempts}";
        Debug.LogWarning($"Wrong safe code. Attempt {wrongAttempts}.", this);
        onWrongCode.Invoke();
    }

    public void RefreshClue()
    {
        if (clueText == null)
            return;

        if (inventory != null && inventory.HasItem(safeCodeClue))
            clueText.text = $"Clue found. Safe code: {generatedCode}";
        else
            clueText.text = "Find the safe code clue.";
    }

    private IEnumerator AnimateSafeDoor()
    {
    Quaternion closedRotation = safeDoorPivot.localRotation;
    Quaternion openRotation = Quaternion.Euler(safeOpenRotation);
    float elapsed = 0f;

    while (elapsed < safeOpenDuration)
    {
        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / safeOpenDuration);
        safeDoorPivot.localRotation =
            Quaternion.Slerp(closedRotation, openRotation, progress);

        yield return null;
    }

    safeDoorPivot.localRotation = openRotation;
    }
}