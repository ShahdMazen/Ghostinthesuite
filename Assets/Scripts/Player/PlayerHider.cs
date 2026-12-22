using UnityEngine;
using UnityEngine.InputSystem;


[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerState))]
[RequireComponent(typeof(CharacterController))]
public sealed class PlayerHider : MonoBehaviour
{
    private PlayerState playerState;
    private CharacterController characterController;
    private HidingSpot currentSpot;
    private Renderer[] playerRenderers;
    private bool[] originalRendererStates;

    private void Awake()
    {
        playerState = GetComponent<PlayerState>();
        characterController = GetComponent<CharacterController>();
    }

    private void Update()
    {
        if (!WasInteractPressed())
        {
            return;
        }

        if (playerState.isHidden)
        {
            ExitCurrentSpot();
            return;
        }

        HidingSpot nearestSpot = HidingSpot.FindNearest(transform.position);
        if (nearestSpot != null)
        {
            EnterSpot(nearestSpot);
        }
    }

    private static bool WasInteractPressed()
    {
        bool keyboardPressed = Keyboard.current != null &&
                               Keyboard.current.eKey.wasPressedThisFrame;
        bool gamepadPressed = Gamepad.current != null &&
                              Gamepad.current.buttonNorth.wasPressedThisFrame;
        return keyboardPressed || gamepadPressed;
    }

    private void EnterSpot(HidingSpot spot)
    {
        if (spot == null)
        {
            return;
        }

        currentSpot = spot;
        playerState.isHidden = true;
        playerState.noiseRadius = 0f;

        MoveCharacter(spot.HidePosition, spot.HideRotation);
        CacheAndHideRenderers();
    }

    private void ExitCurrentSpot()
    {
        if (currentSpot != null)
        {
            MoveCharacter(currentSpot.ExitPosition, currentSpot.ExitRotation);
        }

        RestoreRenderers();
        currentSpot = null;
        playerState.isHidden = false;
    }

    private void MoveCharacter(Vector3 position, Quaternion rotation)
    {
        bool wasEnabled = characterController.enabled;
        characterController.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        characterController.enabled = wasEnabled;
    }

    private void CacheAndHideRenderers()
    {
        playerRenderers = GetComponentsInChildren<Renderer>(true);
        originalRendererStates = new bool[playerRenderers.Length];

        for (int i = 0; i < playerRenderers.Length; i++)
        {
            originalRendererStates[i] = playerRenderers[i].enabled;
            playerRenderers[i].enabled = false;
        }
    }

    private void RestoreRenderers()
    {
        if (playerRenderers == null || originalRendererStates == null)
        {
            return;
        }

        int rendererCount = Mathf.Min(playerRenderers.Length, originalRendererStates.Length);
        for (int i = 0; i < rendererCount; i++)
        {
            if (playerRenderers[i] != null)
            {
                playerRenderers[i].enabled = originalRendererStates[i];
            }
        }

        playerRenderers = null;
        originalRendererStates = null;
    }
}

