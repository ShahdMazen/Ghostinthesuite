using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ghost
{
    public class QuitConfirmController : MonoBehaviour
    {
        [Header("Panel & Controls")]
        public CanvasGroup PanelGroup;
        public TMP_Text MessageText;
        public Button ConfirmQuitButton;
        public Button CancelButton;

        public bool IsOpen { get; private set; }
        public event Action Canceled;

        bool wired;
        Coroutine animRoutine;

        void Awake()
        {
            WireOnce();
            HideImmediate();
        }

        void OnEnable()
        {
            WireOnce();
        }

        void OnDestroy()
        {
            if (ConfirmQuitButton != null)
                ConfirmQuitButton.onClick.RemoveListener(ConfirmQuit);
            if (CancelButton != null)
                CancelButton.onClick.RemoveListener(OnCancelClicked);
        }

        void WireOnce()
        {
            if (wired) return;
            wired = true;

            if (ConfirmQuitButton != null)
                ConfirmQuitButton.onClick.AddListener(ConfirmQuit);

            if (CancelButton != null)
                CancelButton.onClick.AddListener(OnCancelClicked);
        }

        void OnCancelClicked()
        {
            Close();
            Canceled?.Invoke();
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

        public void Open(string message = "Exit Ghost in the Suite and return to desktop?")
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (PanelGroup != null && !PanelGroup.gameObject.activeSelf)
                PanelGroup.gameObject.SetActive(true);

            WireOnce();
            IsOpen = true;
            if (MessageText != null) MessageText.text = message;

            if (PanelGroup == null) return;
            PanelGroup.transform.SetAsLastSibling();

            if (!isActiveAndEnabled)
            {
                Debug.LogWarning("[QuitConfirmController] A parent object is inactive; showing without animation.", this);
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

        public static void ConfirmQuit()
        {
            Time.timeScale = 1f;

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}