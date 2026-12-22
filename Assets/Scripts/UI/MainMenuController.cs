using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ghost
{
    
    public class MainMenuController : MonoBehaviour
    {
        [Header("Panels (CanvasGroups)")]
        public CanvasGroup TitlePanel;
        public CanvasGroup BriefingPanel;
        public CanvasGroup BundlePanel;
        public CanvasGroup SettingsPanel;

        [Header("Title Buttons")]
        public Button StartMissionButton;
        public Button SettingsButton;
        public Button QuitButton;

        [Header("Briefing Controls")]
        public Button BriefingContinueButton;
        public Button BriefingBackButton;

        [Header("Sub-Controllers")]
        public BundleSelectController BundleSelect;
        public SettingsPanelController SettingsController;
        public QuitConfirmController QuitConfirm;

        [Header("Atmospheric Backdrop")]
        public RectTransform BackdropTransform;
        public string MissionSceneName = "MainLevel";

        CanvasGroup activePanel;
        Coroutine transitionRoutine;
        Vector2 backdropBasePos;

        void Start()
        {
            GameSettings.Load();
            Time.timeScale = 1f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            if (BackdropTransform != null)
                backdropBasePos = BackdropTransform.anchoredPosition;

            if (AudioDirector.Instance != null)
                AudioDirector.Instance.PlayMenuMusic();

            activePanel = null;
            HideImmediate(TitlePanel);
            HideImmediate(BriefingPanel);
            HideImmediate(BundlePanel);
            HideImmediate(SettingsPanel);
            if (QuitConfirm != null) QuitConfirm.HideImmediate();

            if (StartMissionButton != null)
                StartMissionButton.onClick.AddListener(() => ShowPanel(BriefingPanel, new Vector2(36f, 0f)));
            if (SettingsButton != null)
                SettingsButton.onClick.AddListener(() => ShowPanel(SettingsPanel, new Vector2(0f, -24f)));
            if (QuitButton != null)
                QuitButton.onClick.AddListener(RequestQuit);

            if (BriefingContinueButton != null)
                BriefingContinueButton.onClick.AddListener(() => ShowPanel(BundlePanel, new Vector2(36f, 0f)));
            if (BriefingBackButton != null)
                BriefingBackButton.onClick.AddListener(() => ShowPanel(TitlePanel, new Vector2(-36f, 0f)));

            if (SettingsController != null)
                SettingsController.BackRequested += () => ShowPanel(TitlePanel, new Vector2(0f, 24f));

            if (BundleSelect != null)
            {
                BundleSelect.BackRequested += () => ShowPanel(BriefingPanel, new Vector2(-36f, 0f));
                BundleSelect.DeployRequested += OnDeploy;
            }

            ShowPanel(TitlePanel, new Vector2(0f, -18f));
        }

        void Update()
        {
            if (BackdropTransform != null)
            {
                float parallaxTime = Time.unscaledTime * 0.25f;
                Vector2 offset = new Vector2(Mathf.Sin(parallaxTime) * 10f, Mathf.Cos(parallaxTime * 0.7f) * 6f);
                BackdropTransform.anchoredPosition = backdropBasePos + offset;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (QuitConfirm != null && QuitConfirm.IsOpen)
                {
                    AudioDirector.Instance?.PlayUi(UiSound.Back);
                    QuitConfirm.Close();
                    return;
                }
                if (activePanel != TitlePanel)
                {
                    AudioDirector.Instance?.PlayUi(UiSound.Back);
                    if (activePanel == BundlePanel) ShowPanel(BriefingPanel, new Vector2(-36f, 0f));
                    else ShowPanel(TitlePanel, new Vector2(-24f, 0f));
                }
            }
        }

        void OnGUI()
        {
            if (activePanel == BriefingPanel) FacilityPlan.Draw();
        }

        void HideImmediate(CanvasGroup group)
        {
            if (group == null) return;
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            group.gameObject.SetActive(false);
        }

        void ShowPanel(CanvasGroup next, Vector2 slideOffset)
        {
            if (next == null || next == activePanel) return;
            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(SwapPanelsRoutine(activePanel, next, slideOffset));
            activePanel = next;
        }

        IEnumerator SwapPanelsRoutine(CanvasGroup current, CanvasGroup next, Vector2 slideOffset)
        {
            if (current != null)
                yield return UIAnimator.FadeAndSlide(current, current.GetComponent<RectTransform>(), false, 0.16f, -slideOffset * 0.5f);

            yield return UIAnimator.FadeAndSlide(next, next.GetComponent<RectTransform>(), true, 0.24f, slideOffset);
            transitionRoutine = null;
        }

        void OnDeploy(Loadout loadout)
        {
            MissionSession.BeginFromMenu(loadout);
            if (SceneTransitioner.Instance != null)
                SceneTransitioner.Instance.LoadScene(MissionSceneName, "INFILTRATING LEVEL 1 · THE RESTRICTED OFFICE");
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene(MissionSceneName);
        }

        public void RequestQuit()
        {
            if (QuitConfirm != null)
                QuitConfirm.Open("Exit Ghost in the Suite and return to desktop?");
            else
                QuitGame();
        }

        public void QuitGame()
        {
            QuitConfirmController.ConfirmQuit();
        }
    }
}
