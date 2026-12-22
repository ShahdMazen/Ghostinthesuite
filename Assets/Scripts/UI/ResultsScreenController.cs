using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ghost
{
    public class ResultsScreenController : MonoBehaviour
    {
        [Header("Root & Header")]
        public CanvasGroup RootGroup;
        public Image AccentStrip;
        public TMP_Text OutcomeTagText;
        public TMP_Text TitleText;
        public TMP_Text SubtitleText;

        [Header("Win Score Section")]
        public GameObject ScorePanel;
        public TMP_Text TimePointsText;
        public TMP_Text ChancePointsText;
        public TMP_Text DistractionPointsText;
        public TMP_Text BonusPointsText;
        public TMP_Text TotalScoreText;
        public TMP_Text RankLetterText;
        public TMP_Text RankCommentText;

        [Header("Lose Section")]
        public GameObject LoseNotePanel;
        public TMP_Text LoseNoteText;

        [Header("Buttons")]
        public Button RetryButton;
        public Button MainMenuButton;
        public Button QuitButton;
        public QuitConfirmController QuitConfirm;

        [Header("Mode")]
        public bool StandaloneSceneMode;
        public string MainMenuSceneName = "Main Menu";

        bool shown;
        Coroutine animRoutine;

        void Awake()
        {
            MissionSession.Changed += CheckEnded;

            if (RetryButton != null) RetryButton.onClick.AddListener(Retry);
            if (MainMenuButton != null) MainMenuButton.onClick.AddListener(GoMainMenu);
            if (QuitButton != null) QuitButton.onClick.AddListener(RequestQuit);

            if (!StandaloneSceneMode && RootGroup != null)
            {
                RootGroup.alpha = 0f;
                RootGroup.interactable = false;
                RootGroup.blocksRaycasts = false;
                if (RootGroup.gameObject != gameObject)
                    RootGroup.gameObject.SetActive(false);
                else
                    gameObject.SetActive(false);
            }
        }

        void OnEnable()
        {
            if (StandaloneSceneMode)
            {
                shown = false;
                if (!MissionSession.Ended)
                {
                    MissionSession.Begin(BundleGenerator.PreviewMedium());
                    MissionSession.EndMission(MissionEndReason.Escaped);
                }
                ShowResults();
            }
            else if (MissionSession.Ended && !shown)
            {
                ShowResults();
            }
        }

        void OnDestroy()
        {
            MissionSession.Changed -= CheckEnded;
        }

        void CheckEnded()
        {
            if (MissionSession.Ended && !shown)
                ShowResults();
        }

        public void ShowResults()
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (RootGroup != null && !RootGroup.gameObject.activeSelf)
                RootGroup.gameObject.SetActive(true);

            shown = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            bool won = MissionSession.EndReason == MissionEndReason.Escaped;

            if (AccentStrip != null)
                AccentStrip.color = won ? UITheme.AccentEmerald : UITheme.AccentRed;

            if (won)
            {
                MissionScore score = MissionSession.LastScore ?? ScoreRules.Evaluate(MissionSession.Countdown, MissionSession.Chances, MissionSession.Distractions);
                if (OutcomeTagText != null)
                {
                    OutcomeTagText.text = "EXTRACTION COMPLETE";
                    OutcomeTagText.color = UITheme.AccentEmerald;
                }
                if (TitleText != null) TitleText.text = "INTEL SECURED";
                if (SubtitleText != null) SubtitleText.text = "You escaped the Restricted Office with the confidential file.";

                if (ScorePanel != null) ScorePanel.SetActive(true);
                if (LoseNotePanel != null) LoseNotePanel.SetActive(false);

                if (TimePointsText != null) TimePointsText.text = $"{score.Seconds}s × 1  =  {score.TimePoints}";
                if (ChancePointsText != null) ChancePointsText.text = $"{score.Chances} × 200  =  {score.ChancePoints}";
                if (DistractionPointsText != null) DistractionPointsText.text = $"{score.Tools} × 50  =  {score.ToolPoints}";
                if (BonusPointsText != null) BonusPointsText.text = $"+{score.Bonus}";
                if (TotalScoreText != null) TotalScoreText.text = score.Total.ToString();
                if (RankLetterText != null)
                {
                    RankLetterText.text = score.Rank;
                    RankLetterText.color = RankColor(score.Rank);
                }
                if (RankCommentText != null) RankCommentText.text = RuleNumbers.RankLine(score.Rank);
            }
            else
            {
                bool lockdown = MissionSession.EndReason == MissionEndReason.Lockdown;
                if (OutcomeTagText != null)
                {
                    OutcomeTagText.text = lockdown ? "LOCKDOWN COMPLETE" : "ALL CHANCES LOST";
                    OutcomeTagText.color = UITheme.AccentRed;
                }
                if (TitleText != null) TitleText.text = "MISSION FAILED";
                if (SubtitleText != null)
                    SubtitleText.text = lockdown
                        ? "The 600-second lockdown sealed the building before you escaped."
                        : "Security compromised your cover three times.";

                if (ScorePanel != null) ScorePanel.SetActive(false);
                if (LoseNotePanel != null) LoseNotePanel.SetActive(true);
                if (LoseNoteText != null) LoseNoteText.text = "NO SCORE OR RANK AWARDED ON FAILURE.\nRETRY WITH YOUR ABILITY RESTORED.";
            }

            if (RootGroup != null)
            {
                if (animRoutine != null) StopCoroutine(animRoutine);
                animRoutine = StartCoroutine(UIAnimator.FadeAndSlide(
                    RootGroup,
                    RootGroup.GetComponent<RectTransform>(),
                    true,
                    0.26f,
                    new Vector2(0f, -24f)));
            }
        }

        static Color RankColor(string rank)
        {
            switch (rank)
            {
                case "S": return UITheme.AccentCyan;
                case "A": return UITheme.AccentEmerald;
                case "B": return UITheme.AccentAmber;
                default: return UITheme.TextSecondary;
            }
        }

        public void Retry()
        {
            Loadout loadout = MissionSession.Loadout ?? BundleGenerator.PreviewMedium();
            MissionSession.Begin(loadout);
            string target = StandaloneSceneMode ? "Mission" : SceneManager.GetActiveScene().name;
            if (SceneTransitioner.Instance != null)
                SceneTransitioner.Instance.LoadScene(target, "REDEPLOYING...");
            else
                SceneManager.LoadScene(target);
        }

        public void GoMainMenu()
        {
            Time.timeScale = 1f;
            if (SceneTransitioner.Instance != null)
                SceneTransitioner.Instance.LoadScene(MainMenuSceneName, "RETURNING TO HQ...");
            else
                SceneManager.LoadScene(MainMenuSceneName);
        }

        public void RequestQuit()
        {
            if (QuitConfirm != null)
                QuitConfirm.Open("Exit Ghost in the Suite and return to desktop?");
            else
                QuitConfirmController.ConfirmQuit();
        }
    }
}
