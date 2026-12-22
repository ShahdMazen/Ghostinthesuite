using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class AITestGameOverPrototype : MonoBehaviour
{
    [SerializeField] private PlayerState player;
    [SerializeField] private SecurityDetectionMeter detectionMeter;
    [SerializeField] private GameOverPrototypeUI gameOverUI;
    [SerializeField, Min(1)] private int startingChances = 3;
    [SerializeField, Min(1f)] private float startingCountdownSeconds = 600f;
    [SerializeField, Min(0f)] private float respawnDelay = 1f;

    private int remainingChances;
    private float remainingSeconds;
    private Vector3 zoneStartPosition;
    private Quaternion zoneStartRotation;
    private bool initialized;
    private bool isGameOver;
    private bool respawnPending;

    public int RemainingChances => remainingChances;
    public float RemainingSeconds => remainingSeconds;

    public void Configure(PlayerState target, SecurityDetectionMeter meter, GameOverPrototypeUI ui)
    {
        player = target;
        detectionMeter = meter;
        gameOverUI = ui;
    }

    private void Start()
    {
        if (player == null)
        {
            player = FindAnyObjectByType<PlayerState>();
        }
        detectionMeter = SecurityDetectionMeter.GetOrCreate(player);
        if (gameOverUI == null)
        {
            gameOverUI = FindAnyObjectByType<GameOverPrototypeUI>();
        }

        remainingChances = startingChances;
        remainingSeconds = startingCountdownSeconds;
        if (player != null)
        {
            zoneStartPosition = player.transform.position;
            zoneStartRotation = player.transform.rotation;
        }

        initialized = true;
        SubscribeToCaughtEvents();
    }

    private void OnEnable()
    {
        if (initialized)
        {
            SubscribeToCaughtEvents();
        }
    }

    private void OnDisable()
    {
        if (detectionMeter != null)
        {
            detectionMeter.Caught -= HandleCaught;
        }
    }

    private void Update()
    {
        if (!initialized || isGameOver)
        {
            return;
        }

        if (Keyboard.current != null && Keyboard.current.f10Key.wasPressedThisFrame)
        {
            EndGame("Preview: mission failed.");
            return;
        }

        remainingSeconds = Mathf.Max(0f, remainingSeconds - Time.deltaTime);
        if (remainingSeconds <= 0f)
        {
            EndGame("The lockdown countdown reached zero.");
        }
    }

    private void OnGUI()
    {
        if (!initialized || isGameOver)
        {
            return;
        }

        Rect status = new Rect(18f, 18f, 258f, 48f);
        GUI.Box(status, GUIContent.none);
        string timer = string.Format(
            "{0:00}:{1:00}",
            Mathf.FloorToInt(remainingSeconds / 60f),
            Mathf.FloorToInt(remainingSeconds % 60f));
        GUI.Label(new Rect(status.x + 12f, status.y + 7f, status.width - 24f, 34f),
            $"CHANCES  {remainingChances}     LOCKDOWN  {timer}");
    }

    private void SubscribeToCaughtEvents()
    {
        if (detectionMeter != null)
        {
            detectionMeter.Caught -= HandleCaught;
            detectionMeter.Caught += HandleCaught;
        }
    }

    private void HandleCaught(PlayerState caughtPlayer)
    {
        if (isGameOver || caughtPlayer != player)
        {
            return;
        }

        remainingChances = Mathf.Max(0, remainingChances - 1);
        if (remainingChances == 0)
        {
            EndGame("No chances remain.");
            return;
        }

        if (!respawnPending)
        {
            StartCoroutine(RespawnAfterCatch());
        }
    }

    private IEnumerator RespawnAfterCatch()
    {
        respawnPending = true;
        yield return new WaitForSeconds(respawnDelay);
        respawnPending = false;

        if (!isGameOver && detectionMeter != null)
        {
            detectionMeter.CompleteCaughtRespawn(zoneStartPosition, zoneStartRotation);
        }
    }

    private void EndGame(string reason)
    {
        if (isGameOver)
        {
            return;
        }

        isGameOver = true;
        if (gameOverUI != null)
        {
            gameOverUI.ShowGameOver(reason);
        }
    }
}
