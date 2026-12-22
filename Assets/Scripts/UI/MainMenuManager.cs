
using UnityEngine;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour
{
    [Header("Menu Panels")]
    public GameObject mainPanel;
    public GameObject settingsPanel;
    public GameObject briefingPanel;

    [Header("Settings")]
    public Slider volumeSlider;
    public Toggle fullscreenToggle;

    void Start()
    {
        mainPanel.SetActive(true);
        settingsPanel.SetActive(false);
        briefingPanel.SetActive(false);

        float savedVolume =
            PlayerPrefs.GetFloat("MasterVolume", 1f);

        volumeSlider.value = savedVolume;
        AudioListener.volume = savedVolume;

        bool savedFullscreen =
            PlayerPrefs.GetInt("Fullscreen", 1) == 1;

        fullscreenToggle.isOn = savedFullscreen;
        Screen.fullScreen = savedFullscreen;

        // Connect settings events
        volumeSlider.onValueChanged.AddListener(SetVolume);
        fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
    }

    public void StartMission()
    {
        mainPanel.SetActive(false);
        settingsPanel.SetActive(false);
        briefingPanel.SetActive(true);
    }

    public void OpenSettings()
    {
        mainPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    public void BackToMenu()
    {
        settingsPanel.SetActive(false);
        briefingPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    public void SetVolume(float value)
    {
        AudioListener.volume = value;

        PlayerPrefs.SetFloat("MasterVolume", value);
    }

    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;

        PlayerPrefs.SetInt(
            "Fullscreen",
            isFullscreen ? 1 : 0
        );
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
