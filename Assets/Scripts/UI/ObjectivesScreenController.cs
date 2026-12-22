using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ghost
{
   
    public class ObjectivesScreenController : MonoBehaviour
    {
        [Header("Panel & Controls")]
        public CanvasGroup PanelGroup;
        public Button CloseButton;
        public TMP_Text HeaderSummaryText;
        public TMP_Text ClueSummaryText;

        [Header("10 Objective Rows")]
        public TMP_Text[] RowStatusTexts = new TMP_Text[ObjectiveCatalog.Count];
        public TMP_Text[] RowTitleTexts = new TMP_Text[ObjectiveCatalog.Count];
        public TMP_Text[] RowDetailTexts = new TMP_Text[ObjectiveCatalog.Count];
        public Image[] RowBackgrounds = new Image[ObjectiveCatalog.Count];

        public bool IsOpen { get; private set; }
        public event System.Action Closed;

        bool wired;
        Coroutine animRoutine;

        void Awake()
        {
            HideImmediate();
        }

        void OnEnable()
        {
            MissionSession.Changed += Refresh;
            WireOnce();
        }

        void OnDisable()
        {
            MissionSession.Changed -= Refresh;
        }

        void WireOnce()
        {
            if (wired) return;
            wired = true;
            if (CloseButton != null)
                CloseButton.onClick.AddListener(() =>
                {
                    SetOpen(false);
                    Closed?.Invoke();
                });
        }

        bool EnsureActive()
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (PanelGroup != null && !PanelGroup.gameObject.activeSelf)
                PanelGroup.gameObject.SetActive(true);
            return isActiveAndEnabled;
        }

        void HideImmediate()
        {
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
            SetOpen(!IsOpen);
        }

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;

            bool canAnimate = true;
            if (open)
            {
                canAnimate = EnsureActive();
            }
            else
            {
                canAnimate = isActiveAndEnabled;
            }

            IsOpen = open;
            if (open) Refresh();

            if (PanelGroup == null) return;

            if (!canAnimate)
            {
                if (open)
                {
                    Debug.LogWarning("[ObjectivesScreenController] A parent object is inactive; showing without animation.", this);
                    PanelGroup.alpha = 1f;
                    PanelGroup.interactable = true;
                    PanelGroup.blocksRaycasts = true;
                }
                else
                {
                    HideImmediate();
                }
                return;
            }

            if (animRoutine != null) StopCoroutine(animRoutine);
            animRoutine = StartCoroutine(UIAnimator.FadeAndSlide(
                PanelGroup,
                PanelGroup.GetComponent<RectTransform>(),
                open,
                0.18f,
                new Vector2(0f, 18f)));
        }

        public void Refresh()
        {
            int doneCount = 0;
            for (int i = 0; i < ObjectiveCatalog.Count; i++)
                if (MissionSession.Done[i]) doneCount++;

            if (HeaderSummaryText != null)
                HeaderSummaryText.text = $"MISSION OBJECTIVES  ·  {doneCount}/{ObjectiveCatalog.Count} COMPLETED";

            if (ClueSummaryText != null)
            {
                ClueSummaryText.text =
                    $"KEYCARD: {(MissionSession.HasKeycard ? "YES" : "NO")}   ·   " +
                    $"FRAG A: {(MissionSession.HasFragmentA ? "YES" : "NO")}   ·   " +
                    $"FRAG B: {(MissionSession.HasFragmentB ? "YES" : "NO")}   ·   " +
                    $"FILE LOC: {(MissionSession.HasFileLocation ? "YES" : "NO")}   ·   " +
                    $"SAFE: {(MissionSession.SafeOpen ? "OPEN" : "LOCKED")}   ·   " +
                    $"FILE: {(MissionSession.HasFile ? "HELD" : "NO")}";
            }

            int activeIdx = MissionSession.FirstOpenObjective();
            for (int i = 0; i < ObjectiveCatalog.Count; i++)
            {
                bool done = MissionSession.Done[i];
                bool current = !done && i == activeIdx;

                if (RowTitleTexts[i] != null)
                {
                    RowTitleTexts[i].text = $"{i + 1}. {ObjectiveCatalog.Titles[i]}";
                    RowTitleTexts[i].color = done ? UITheme.AccentEmerald : (current ? UITheme.TextPrimary : UITheme.TextSecondary);
                }
                if (RowDetailTexts[i] != null)
                {
                    RowDetailTexts[i].text = ObjectiveCatalog.Details[i];
                    RowDetailTexts[i].color = done ? UITheme.TextMuted : UITheme.TextSecondary;
                }
                if (RowStatusTexts[i] != null)
                {
                    RowStatusTexts[i].text = done ? "DONE" : (current ? "ACTIVE" : "PENDING");
                    RowStatusTexts[i].color = done ? UITheme.AccentEmerald : (current ? UITheme.AccentCyan : UITheme.TextMuted);
                }
                if (RowBackgrounds[i] != null)
                {
                    RowBackgrounds[i].color = current
                        ? new Color(0.11f, 0.21f, 0.31f, 0.95f)
                        : (done ? new Color(0.05f, 0.12f, 0.13f, 0.78f) : UITheme.BgCard);
                }
            }
        }
    }
}