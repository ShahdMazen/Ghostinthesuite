using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ghost
{
   
    public class SafePanelUIController : MonoBehaviour
    {
        [Header("Panel & UI")]
        public CanvasGroup PanelGroup;
        public TMP_Text SafeClueText;
        public TMP_InputField SafeCodeInput;
        public Button ReadClueButton;
        public Button SubmitCodeButton;
        public Button CloseButton;
        public TMP_Text SafeStatusText;

        public bool IsOpen { get; private set; }

        bool wired;
        Coroutine animRoutine;
        CursorLockMode savedLockMode;
        bool savedCursorVisible;

        void Awake()
        {
            MissionSession.SafePanelRequested += Open;
            WireOnce();
            HideImmediate();
        }

        void OnEnable()
        {
            MissionSession.Changed += RefreshClue;
            WireOnce();
        }

        void OnDisable()
        {
            MissionSession.Changed -= RefreshClue;
        }

        void OnDestroy()
        {
            MissionSession.SafePanelRequested -= Open;
        }

        void WireOnce()
        {
            if (wired) return;
            wired = true;

            if (ReadClueButton != null)
                ReadClueButton.onClick.AddListener(RefreshClue);

            if (SubmitCodeButton != null)
                SubmitCodeButton.onClick.AddListener(SubmitCode);

            if (CloseButton != null)
                CloseButton.onClick.AddListener(Close);
        }

        bool EnsureActive()
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (PanelGroup != null && !PanelGroup.gameObject.activeSelf)
                PanelGroup.gameObject.SetActive(true);
            return isActiveAndEnabled;
        }

        public void HideImmediate()
        {
            IsOpen = false;
            if (animRoutine != null)
            {
                StopCoroutine(animRoutine);
                animRoutine = null;
            }

            if (PanelGroup == null) return;

            PanelGroup.alpha = 0f;
            PanelGroup.interactable = false;
            PanelGroup.blocksRaycasts = false;

            if (PanelGroup.gameObject != gameObject)
                PanelGroup.gameObject.SetActive(false);
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (MissionSession.Ended || MissionSession.IsPaused) return;

            bool canAnimate = EnsureActive();
            IsOpen = true;

            savedLockMode = Cursor.lockState;
            savedCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            RefreshClue();
            if (SafeCodeInput != null) SafeCodeInput.text = "";
            if (SafeStatusText != null)
            {
                SafeStatusText.text = MissionSession.SafeOpen ? "Safe opened." : "Enter the 4-digit safe code.";
                SafeStatusText.color = MissionSession.SafeOpen ? UITheme.AccentEmerald : UITheme.TextSecondary;
            }

            if (PanelGroup == null) return;
            PanelGroup.transform.SetAsLastSibling();

            if (!canAnimate)
            {
                Debug.LogWarning("[SafePanelUIController] A parent object is inactive; showing without animation.", this);
                PanelGroup.alpha = 1f;
                PanelGroup.interactable = true;
                PanelGroup.blocksRaycasts = true;
                return;
            }

            if (animRoutine != null) StopCoroutine(animRoutine);
            animRoutine = StartCoroutine(UIAnimator.FadeAndSlide(
                PanelGroup,
                PanelGroup.GetComponent<RectTransform>(),
                true,
                0.18f,
                new Vector2(0f, -14f)));
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;

            if (!MissionSession.IsPaused && !MissionSession.Ended)
            {
                Cursor.lockState = savedLockMode;
                Cursor.visible = savedCursorVisible;
            }

            if (PanelGroup == null) return;

            if (!isActiveAndEnabled)
            {
                HideImmediate();
                return;
            }

            if (animRoutine != null) StopCoroutine(animRoutine);
            animRoutine = StartCoroutine(UIAnimator.FadeAndSlide(
                PanelGroup,
                PanelGroup.GetComponent<RectTransform>(),
                false,
                0.14f));
        }

        public void RefreshClue()
        {
            if (SafeClueText == null) return;

            if (MissionSession.HasFragmentA && MissionSession.HasFragmentB)
            {
                SafeClueText.text = $"Clues complete. Safe code: {MissionSession.SafeCode}";
                SafeClueText.color = UITheme.AccentAmber;
            }
            else if (MissionSession.HasFragmentA)
            {
                SafeClueText.text = $"Fragment A: {MissionSession.SafeCode.Substring(0, 2)} _ _   (Find Fragment B)";
                SafeClueText.color = UITheme.AccentAmber;
            }
            else if (MissionSession.HasFragmentB)
            {
                SafeClueText.text = $"Fragment B: _ _ {MissionSession.SafeCode.Substring(2, 2)}   (Find Fragment A)";
                SafeClueText.color = UITheme.AccentAmber;
            }
            else
            {
                SafeClueText.text = "Find Fragment A and Fragment B in the offices and corridors.";
                SafeClueText.color = UITheme.TextSecondary;
            }
        }

        public void SubmitCode()
        {
            string enteredCode = SafeCodeInput != null ? SafeCodeInput.text : "";
            bool accepted = MissionSession.TrySubmitSafeCode(enteredCode, out string status);

            if (SafeStatusText != null)
            {
                SafeStatusText.text = status;
                SafeStatusText.color = accepted ? UITheme.AccentEmerald : UITheme.AccentRed;
            }

            AudioDirector.Instance?.PlayUi(accepted ? UiSound.Confirm : UiSound.Back);
        }
    }
}