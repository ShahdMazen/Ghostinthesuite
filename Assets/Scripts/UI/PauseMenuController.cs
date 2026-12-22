using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ghost
{
    public class PauseMenuController : MonoBehaviour
    {
        [Header("Panels")]
        public CanvasGroup PauseRootGroup;
        public GameObject PauseButtonsCard;
        public SettingsPanelController SettingsPanel;
        public ObjectivesScreenController ObjectivesScreen;
        public QuitConfirmController QuitConfirm;

        [Header("Buttons")]
        public Button ResumeButton;
        public Button ObjectivesButton;
        public Button SettingsButton;
        public Button RestartButton;
        public Button MainMenuButton;
        public Button QuitButton;

        [Header("Scene Navigation")]
        public string MainMenuSceneName = "Main Menu";
        public bool StandaloneSceneMode;

        CursorLockMode savedLockMode;
        bool savedCursorVisible;
        Coroutine animRoutine;
        bool showingSettings;

        void Awake()
        {
            if (ResumeButton != null) ResumeButton.onClick.AddListener(Resume);
            if (ObjectivesButton != null) ObjectivesButton.onClick.AddListener(OpenObjectives);
            if (SettingsButton != null) SettingsButton.onClick.AddListener(OpenSettings);
            if (RestartButton != null) RestartButton.onClick.AddListener(RestartMission);
            if (MainMenuButton != null) MainMenuButton.onClick.AddListener(ReturnToMainMenu);
            if (QuitButton != null) QuitButton.onClick.AddListener(RequestQuit);

            if (SettingsPanel != null)
                SettingsPanel.BackRequested += ShowPauseButtons;

            if (ObjectivesScreen != null)
                ObjectivesScreen.Closed += OnObjectivesClosed;

            if (QuitConfirm != null)
                QuitConfirm.Canceled += ShowPauseButtons;

            if (!StandaloneSceneMode)
                HideRootImmediate();
        }

        void Start()
        {
            if (StandaloneSceneMode)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
                ShowPauseButtons();
                if (PauseRootGroup != null)
                {
                    PauseRootGroup.gameObject.SetActive(true);
                    PauseRootGroup.alpha = 1f;
                    PauseRootGroup.interactable = true;
                    PauseRootGroup.blocksRaycasts = true;
                }
            }
        }

        bool EnsureActive()
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (PauseRootGroup != null && !PauseRootGroup.gameObject.activeSelf)
                PauseRootGroup.gameObject.SetActive(true);
            return isActiveAndEnabled;
        }

        void HideRootImmediate()
        {
            if (animRoutine != null)
            {
                StopCoroutine(animRoutine);
                animRoutine = null;
            }

            if (PauseRootGroup == null) return;

            PauseRootGroup.alpha = 0f;
            PauseRootGroup.interactable = false;
            PauseRootGroup.blocksRaycasts = false;

            if (PauseRootGroup.gameObject != gameObject)
                PauseRootGroup.gameObject.SetActive(false);
        }

        public void HandleEscape()
        {
            if (MissionSession.Ended) return;

            if (QuitConfirm != null && QuitConfirm.IsOpen)
            {
                AudioDirector.Instance?.PlayUi(UiSound.Back);
                QuitConfirm.Close();
                return;
            }

            if (showingSettings)
            {
                AudioDirector.Instance?.PlayUi(UiSound.Back);
                ShowPauseButtons();
                return;
            }

            if (ObjectivesScreen != null && ObjectivesScreen.IsOpen)
            {
                AudioDirector.Instance?.PlayUi(UiSound.Back);
                ObjectivesScreen.SetOpen(false);
                if (MissionSession.IsPaused) ShowPauseButtons();
                return;
            }

            if (MissionSession.IsPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            if (MissionSession.Ended || MissionSession.IsPaused) return;

            // Show the panel before starting its animation so Awake can wire the buttons.
            bool canAnimate = EnsureActive();

            savedLockMode = Cursor.lockState;
            savedCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            MissionSession.SetPaused(true);
            AudioDirector.Instance?.PlayUi(UiSound.Click);
            ShowPauseButtons();

            if (PauseRootGroup == null) return;

            if (!canAnimate)
            {
                Debug.LogWarning("[PauseMenuController] A parent object is inactive; showing without animation.", this);
                PauseRootGroup.alpha = 1f;
                PauseRootGroup.interactable = true;
                PauseRootGroup.blocksRaycasts = true;
                return;
            }

            if (animRoutine != null) StopCoroutine(animRoutine);
            animRoutine = StartCoroutine(UIAnimator.FadeAndSlide(
                PauseRootGroup,
                PauseRootGroup.GetComponent<RectTransform>(),
                true,
                0.18f,
                new Vector2(0f, -14f)));
        }

        public void Resume()
        {
            if (StandaloneSceneMode)
            {
                ReturnToMainMenu();
                return;
            }

            MissionSession.SetPaused(false);
            showingSettings = false;
            if (ObjectivesScreen != null && ObjectivesScreen.IsOpen)
                ObjectivesScreen.SetOpen(false);

            Cursor.lockState = savedLockMode;
            Cursor.visible = savedCursorVisible;

            if (PauseRootGroup == null) return;

            if (!isActiveAndEnabled)
            {
                HideRootImmediate();
                return;
            }

            if (animRoutine != null) StopCoroutine(animRoutine);
            animRoutine = StartCoroutine(UIAnimator.FadeAndSlide(
                PauseRootGroup,
                PauseRootGroup.GetComponent<RectTransform>(),
                false,
                0.15f));
        }

        void ShowPauseButtons()
        {
            showingSettings = false;
            if (PauseButtonsCard != null) PauseButtonsCard.SetActive(true);
            if (SettingsPanel != null) SettingsPanel.gameObject.SetActive(false);
        }

        void OpenSettings()
        {
            showingSettings = true;
            if (PauseButtonsCard != null) PauseButtonsCard.SetActive(false);
            if (SettingsPanel != null) SettingsPanel.gameObject.SetActive(true);
        }

        void OpenObjectives()
        {
            if (PauseButtonsCard != null) PauseButtonsCard.SetActive(false);
            if (ObjectivesScreen != null)
            {
                if (ObjectivesScreen.PanelGroup != null)
                    ObjectivesScreen.PanelGroup.transform.SetAsLastSibling();
                ObjectivesScreen.SetOpen(true);
            }
        }

        public void RequestQuit()
        {
            if (QuitConfirm != null)
                QuitConfirm.Open("Quit Ghost in the Suite? Current mission progress will be lost.");
            else
                QuitConfirmController.ConfirmQuit();
        }

        void OnObjectivesClosed()
        {
            if (MissionSession.IsPaused || StandaloneSceneMode)
                ShowPauseButtons();
        }

        public void RestartMission()
        {
            Loadout loadout = MissionSession.Loadout ?? BundleGenerator.PreviewMedium();
            MissionSession.Begin(loadout);
            string activeScene = SceneManager.GetActiveScene().name;
            if (StandaloneSceneMode) activeScene = "Mission";

            if (SceneTransitioner.Instance != null)
                SceneTransitioner.Instance.LoadScene(activeScene, "RESTARTING MISSION...");
            else
                SceneManager.LoadScene(activeScene);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            if (SceneTransitioner.Instance != null)
                SceneTransitioner.Instance.LoadScene(MainMenuSceneName, "RETURNING TO HQ...");
            else
                SceneManager.LoadScene(MainMenuSceneName);
        }
    }
}