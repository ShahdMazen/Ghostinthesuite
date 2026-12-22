using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ghost
{
    
    public class SettingsPanelController : MonoBehaviour
    {
        [Header("Controls")]
        public Slider MasterSlider;
        public TMP_Text MasterValueText;
        public Slider MusicSlider;
        public TMP_Text MusicValueText;
        public Slider SfxSlider;
        public TMP_Text SfxValueText;
        public Toggle FullscreenToggle;
        public Button BackButton;

        public event Action BackRequested;

        bool wired;

        void OnEnable()
        {
            GameSettings.Load();
            RefreshControls();
            WireOnce();
        }

        void WireOnce()
        {
            if (wired) return;
            wired = true;

            if (MasterSlider != null)
            {
                MasterSlider.onValueChanged.AddListener(v =>
                {
                    GameSettings.SetMaster(v);
                    UpdateValueLabels();
                });
            }

            if (MusicSlider != null)
            {
                MusicSlider.onValueChanged.AddListener(v =>
                {
                    GameSettings.SetMusic(v);
                    UpdateValueLabels();
                });
            }

            if (SfxSlider != null)
            {
                SfxSlider.onValueChanged.AddListener(v =>
                {
                    GameSettings.SetSfx(v);
                    UpdateValueLabels();
                });
            }

            if (FullscreenToggle != null)
            {
                FullscreenToggle.onValueChanged.AddListener(v =>
                {
                    GameSettings.SetFullscreen(v);
                    AudioDirector.Instance?.PlayUi(UiSound.Click);
                });
            }

            if (BackButton != null)
            {
                BackButton.onClick.AddListener(() => BackRequested?.Invoke());
            }
        }

        public void RefreshControls()
        {
            if (MasterSlider != null) MasterSlider.SetValueWithoutNotify(GameSettings.Master);
            if (MusicSlider != null) MusicSlider.SetValueWithoutNotify(GameSettings.Music);
            if (SfxSlider != null) SfxSlider.SetValueWithoutNotify(GameSettings.Sfx);
            if (FullscreenToggle != null) FullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
            UpdateValueLabels();
        }

        void UpdateValueLabels()
        {
            if (MasterValueText != null) MasterValueText.text = Mathf.RoundToInt(GameSettings.Master * 100f) + "%";
            if (MusicValueText != null) MusicValueText.text = Mathf.RoundToInt(GameSettings.Music * 100f) + "%";
            if (SfxValueText != null) SfxValueText.text = Mathf.RoundToInt(GameSettings.Sfx * 100f) + "%";
        }
    }
}
