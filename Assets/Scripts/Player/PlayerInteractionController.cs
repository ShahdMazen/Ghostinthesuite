using System;
using UnityEngine;
using UnityEngine.InputSystem;


[DisallowMultipleComponent]
public sealed class PlayerInteractionController : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField, Min(0.5f)] private float interactionDistance = 3f;
    [SerializeField, Min(0.25f)] private float dropDistance = 1.2f;
    [SerializeField] private Vector3 holdOffset = new Vector3(0.35f, -0.3f, 0.85f);

    private Transform holdPoint;
    private PickupObject heldObject;
    private DoorInteractable targetedDoor;
    private PickupObject targetedPickup;
    private string promptAction;

    private Texture2D keyTexture;
    private Texture2D promptTexture;
    private GUIStyle promptStyle;
    private GUIStyle keyStyle;
    private GUIStyle actionStyle;

    private void Awake()
    {
        if (playerCamera == null && Camera.main != null)
        {
            playerCamera = Camera.main;
        }

        if (playerCamera != null)
        {
            var anchor = new GameObject("Held Object Anchor");
            holdPoint = anchor.transform;
            holdPoint.SetParent(playerCamera.transform, false);
            holdPoint.localPosition = holdOffset;
        }
    }

    private void Update()
    {
        targetedDoor = null;
        targetedPickup = null;
        promptAction = null;

        if (heldObject != null)
        {
            promptAction = "DROP OBJECT";
            if (WasInteractPressed())
            {
                Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                heldObject.Drop(transform.position + Vector3.up * 0.45f + forward * dropDistance);
                heldObject = null;
            }

            return;
        }

        UpdateTargetAndPrompt();
        if (!WasInteractPressed())
        {
            return;
        }

        if (targetedDoor != null)
        {
            targetedDoor.Toggle(transform);
        }
        else if (targetedPickup != null && holdPoint != null)
        {
            targetedPickup.PickUp(holdPoint);
            heldObject = targetedPickup;
        }
    }

    private void UpdateTargetAndPrompt()
    {
        if (playerCamera == null)
        {
            return;
        }

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        // that offset while keeping the usable interaction distance player relative
        float rayDistance = interactionDistance + Vector3.Distance(transform.position, ray.origin);
        RaycastHit[] hits = Physics.RaycastAll(ray, rayDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
            {
                continue;
            }

            DoorInteractable door = hit.collider.GetComponentInParent<DoorInteractable>();
            if (door != null)
            {
                if (Vector3.Distance(transform.position, hit.point) <= interactionDistance)
                {
                    targetedDoor = door;
                    promptAction = door.IsOpen ? "CLOSE DOOR" : "OPEN DOOR";
                }
                return;
            }

            PickupObject pickup = hit.collider.GetComponentInParent<PickupObject>();
            if (pickup != null)
            {
                if (Vector3.Distance(transform.position, hit.point) <= interactionDistance)
                {
                    targetedPickup = pickup;
                    promptAction = "PICK UP";
                }
                return;
            }

            if (!hit.collider.isTrigger)
            {
                return;
            }
        }
    }

    private void OnGUI()
    {
        if (string.IsNullOrEmpty(promptAction))
        {
            return;
        }

        EnsurePromptStyles();

        const float width = 174f;
        const float height = 27f;
        Rect prompt = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.57f, width, height);
        GUI.Box(prompt, GUIContent.none, promptStyle);
        GUI.Box(new Rect(prompt.x + 3f, prompt.y + 3f, 23f, 21f), "F", keyStyle);
        GUI.Label(new Rect(prompt.x + 32f, prompt.y, width - 36f, height), promptAction, actionStyle);
    }

    private void EnsurePromptStyles()
    {
        if (promptStyle != null)
        {
            return;
        }

        promptTexture = CreateSolidTexture(new Color(0.12f, 0.13f, 0.14f, 0.58f));
        keyTexture = CreateSolidTexture(new Color(0.5f, 0.52f, 0.54f, 0.48f));

        promptStyle = new GUIStyle(GUI.skin.box);
        promptStyle.normal.background = promptTexture;
        promptStyle.hover.background = promptTexture;
        promptStyle.active.background = promptTexture;

        keyStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 12,
            fontStyle = FontStyle.Bold
        };
        keyStyle.normal.background = keyTexture;
        keyStyle.normal.textColor = Color.white;

        actionStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 11,
            fontStyle = FontStyle.Bold
        };
        actionStyle.normal.textColor = Color.white;
    }

    private static Texture2D CreateSolidTexture(Color color)
    {
        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private void OnDestroy()
    {
        if (promptTexture != null)
        {
            Destroy(promptTexture);
        }
        if (keyTexture != null)
        {
            Destroy(keyTexture);
        }
    }

    private static bool WasInteractPressed()
    {
        bool keyboardPressed = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
        bool gamepadPressed = Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame;
        return keyboardPressed || gamepadPressed;
    }
}
