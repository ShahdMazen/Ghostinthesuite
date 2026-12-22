using System;
using UnityEngine;

namespace Ghost
{

    public static class MissionSession
    {
        public static Loadout Loadout { get; private set; }

        public static float Detection { get; private set; }
        public static int Chances { get; private set; }
        public static float Countdown { get; private set; }
        public static float ExtractionRemaining { get; private set; }
        public static float TimeLeft => HasFile ? Mathf.Min(Countdown, ExtractionRemaining) : Countdown;
        public static int Distractions { get; private set; }
        public static bool AbilityAvailable { get; private set; }

        public static bool AlarmActive { get; private set; }
        public static float AlarmRemaining { get; private set; }

        public static bool HasKeycard { get; private set; }
        public static bool HasFragmentA { get; private set; }
        public static bool HasFragmentB { get; private set; }
        public static bool HasFileLocation { get; private set; }
        public static bool SafeOpen { get; private set; }
        public static bool CamerasDisabled { get; private set; }
        public static bool HasFile { get; private set; }

        public static bool[] Done { get; private set; } = new bool[ObjectiveCatalog.Count];

        public static bool IsPaused { get; private set; }
        public static bool Ended { get; private set; }
        public static MissionEndReason? EndReason { get; private set; }
        public static MissionScore? LastScore { get; private set; }

        public static bool AuthorityClaimed { get; set; }
        public static bool AbilityInputClaimed { get; set; }
        public static string ObjectiveOverride { get; set; }
        public static string PanelStatusText { get; set; } = "Security panel ready";
        public static string InteractPromptText { get; set; } = "[ E ] Hold to interact";
        public static bool InteractPromptVisible { get; set; }
        public static string SafeCode { get; private set; }
        public static float SafeLockRemaining { get; private set; }
        public static bool ExitDenied { get; private set; }
        public static bool CaughtPulse { get; set; }

        public static event Action Changed;
        public static event Action SafePanelRequested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Changed = null;
            SafePanelRequested = null;
            Loadout = null;
            Detection = 0f;
            Chances = RuleNumbers.StartingChances;
            Countdown = RuleNumbers.CountdownStart;
            ExtractionRemaining = 90f;
            Distractions = RuleNumbers.StartingDistractions;
            AbilityAvailable = true;
            AlarmActive = false;
            AlarmRemaining = 0f;
            HasKeycard = false;
            HasFragmentA = false;
            HasFragmentB = false;
            HasFileLocation = false;
            SafeOpen = false;
            CamerasDisabled = false;
            HasFile = false;
            Done = new bool[ObjectiveCatalog.Count];
            IsPaused = false;
            Ended = false;
            EndReason = null;
            LastScore = null;
            AuthorityClaimed = false;
            AbilityInputClaimed = false;
            ObjectiveOverride = null;
            ExitDenied = false;
            CaughtPulse = false;
            Time.timeScale = 1f;
        }

        public static void BeginFromMenu(Loadout loadout)
        {
            AuthorityClaimed = false;
            AbilityInputClaimed = false;
            Begin(loadout);
        }

        public static void Begin(Loadout loadout)
        {
            Loadout = loadout;
            Detection = 0f;
            Chances = RuleNumbers.StartingChances;
            Countdown = RuleNumbers.CountdownStart;
            ExtractionRemaining = 90f;
            Distractions = RuleNumbers.StartingDistractions;
            AbilityAvailable = true;
            AlarmActive = false;
            AlarmRemaining = 0f;
            HasKeycard = false;
            HasFragmentA = false;
            HasFragmentB = false;
            HasFileLocation = false;
            SafeOpen = false;
            CamerasDisabled = false;
            HasFile = false;
            Done = new bool[ObjectiveCatalog.Count];
            IsPaused = false;
            Ended = false;
            EndReason = null;
            LastScore = null;
            ObjectiveOverride = null;
            PanelStatusText = "Security panel ready";
            InteractPromptText = "[ E ] Hold to interact";
            InteractPromptVisible = false;
            SafeCode = UnityEngine.Random.Range(0, 10000).ToString("D4");
            SafeLockRemaining = 0f;
            ExitDenied = false;
            CaughtPulse = false;
            Time.timeScale = 1f;
            Changed?.Invoke();
        }

        public static void RequestSafePanel()
        {
            SafePanelRequested?.Invoke();
        }

        public static void SetPaused(bool paused)
        {
            if (Ended) return;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            Changed?.Invoke();
        }

        public static void Tick(float dt)
        {
            if (Ended || IsPaused || dt <= 0f) return;

            Countdown = Mathf.Max(0f, Countdown - dt);
            if (HasFile) ExtractionRemaining = Mathf.Max(0f, ExtractionRemaining - dt);
            if (AlarmActive)
            {
                AlarmRemaining -= dt;
                if (AlarmRemaining <= 0f)
                {
                    AlarmRemaining = 0f;
                    AlarmActive = false;
                }
            }

            if (SafeLockRemaining > 0f)
                SafeLockRemaining = Mathf.Max(0f, SafeLockRemaining - dt);

            if (!AuthorityClaimed && Detection > 0f)
                Detection = Mathf.Max(0f, Detection - RuleNumbers.PreviewDetectionDecay * dt);

            if (TimeLeft <= 0f)
            {
                EndMission(MissionEndReason.Lockdown);
            }
        }

        public static void SetDetection(float value)
        {
            if (Ended) return;
            float clampedDetection = Mathf.Clamp(value, 0f, 100f);
            if (clampedDetection >= 100f)
            {
                NotifyCaught();
                return;
            }

            Detection = clampedDetection;
            Changed?.Invoke();
        }

        public static void NotifyCaught()
        {
            if (Ended) return;

            Chances = Mathf.Max(0, Chances - 1);
            Detection = 0f;
            AlarmActive = true;
            AlarmRemaining = RuleNumbers.AlarmSeconds;
            CaughtPulse = true;
            IsPaused = false;
            Time.timeScale = 1f;

            if (Chances <= 0)
                EndMission(MissionEndReason.ChancesDepleted);
            else
                Changed?.Invoke();
        }

        public static bool TryUseAbility()
        {
            if (Ended || IsPaused || !AbilityAvailable) return false;
            AbilityAvailable = false;
            Detection = 0f;
            AlarmActive = false;
            AlarmRemaining = 0f;
            Changed?.Invoke();
            return true;
        }

        public static bool SpendDistraction()
        {
            if (Ended || Distractions <= 0) return false;
            Distractions -= 1;
            Changed?.Invoke();
            return true;
        }

        public static void SetDistractions(int count)
        {
            Distractions = Mathf.Max(0, count);
            Changed?.Invoke();
        }

        public static void CompleteObjective(int index)
        {
            if (Ended || index < 0 || index >= ObjectiveCatalog.Count) return;
            if (Done[index]) return;
            Done[index] = true;
            if (index == ObjectiveCatalog.KeycardIndex) HasKeycard = true;
            if (index == ObjectiveCatalog.ClueIndex)
            {
                HasFragmentA = true;
                HasFragmentB = true;
                HasFileLocation = true;
            }
            if (index == ObjectiveCatalog.SafeIndex) SafeOpen = true;
            if (index == ObjectiveCatalog.CameraIndex) CamerasDisabled = true;
            if (index == ObjectiveCatalog.FileIndex) HasFile = true;
            Changed?.Invoke();
        }

        public static void SetKeycard(bool value)
        {
            HasKeycard = value;
            if (value) Done[ObjectiveCatalog.KeycardIndex] = true;
            Changed?.Invoke();
        }

        public static void SetClues(bool fragmentA, bool fragmentB, bool fileLocation)
        {
            HasFragmentA = fragmentA;
            HasFragmentB = fragmentB;
            HasFileLocation = fileLocation;
            if (fragmentA && fragmentB && fileLocation)
                Done[ObjectiveCatalog.ClueIndex] = true;
            Changed?.Invoke();
        }

        public static void SetSafeOpen(bool value)
        {
            SafeOpen = value;
            if (value) Done[ObjectiveCatalog.SafeIndex] = true;
            Changed?.Invoke();
        }

        public static bool TrySubmitSafeCode(string entered, out string status)
        {
            if (SafeOpen)
            {
                status = "Safe already opened.";
                return true;
            }
            if (SafeLockRemaining > 0f)
            {
                status = $"Safe locked. Wait {Mathf.CeilToInt(SafeLockRemaining)}s.";
                return false;
            }

            if (!HasKeycard || !HasFragmentA || !HasFragmentB)
            {
                status = "Find the keycard and both code fragments first.";
                return false;
            }

            if (!string.IsNullOrEmpty(entered) && entered.Trim() == SafeCode)
            {
                SetSafeOpen(true);
                status = "Safe opened.";
                return true;
            }

            SafeLockRemaining = 5f;
            SetDetection(Detection + 10f);
            status = "Wrong code. Detection +10 and safe locked for 5s.";
            return false;
        }

        public static void SetCamerasDisabled(bool value)
        {
            CamerasDisabled = value;
            if (value) Done[ObjectiveCatalog.CameraIndex] = true;
            Changed?.Invoke();
        }

        public static bool CanTakeFile => HasKeycard && HasFragmentA && HasFragmentB &&
            HasFileLocation && SafeOpen && CamerasDisabled;

        public static void SetFile(bool value)
        {
            if (value && !CanTakeFile) return;
            HasFile = value;
            if (value)
            {
                Done[ObjectiveCatalog.FileIndex] = true;
            }
            Changed?.Invoke();
        }

        public static void ReachExit()
        {
            if (Ended) return;
            if (!HasFile)
            {
                ExitDenied = true;
                Changed?.Invoke();
                return;
            }

            Done[8] = true;
            Done[9] = true;
            EndMission(MissionEndReason.Escaped);
        }

        public static void AcknowledgeExitDenied()
        {
            ExitDenied = false;
        }

        public static void EndMission(MissionEndReason reason)
        {
            if (Ended) return;
            Ended = true;
            IsPaused = false;
            Time.timeScale = 1f;
            EndReason = reason;
            LastScore = reason == MissionEndReason.Escaped
                ? ScoreRules.Evaluate(Countdown, Chances, Distractions)
                : (MissionScore?)null;
            Changed?.Invoke();
        }

        public static string CurrentObjective()
        {
            if (!string.IsNullOrEmpty(ObjectiveOverride)) return ObjectiveOverride;
            for (int i = 0; i < Done.Length; i++)
            {
                if (!Done[i]) return ObjectiveCatalog.Titles[i];
            }
            return "Get to safety";
        }

        public static string DetectionBand()
        {
            if (Detection >= 70f) return "ALERT";
            if (Detection >= 40f) return "SUSPICIOUS";
            return "CALM";
        }

        public static int ClueCount()
        {
            int count = 0;
            if (HasFragmentA) count++;
            if (HasFragmentB) count++;
            if (HasFileLocation) count++;
            return count;
        }

        public static int FirstOpenObjective()
        {
            for (int i = 0; i < Done.Length; i++)
            {
                if (!Done[i]) return i;
            }
            return -1;
        }
    }
}
