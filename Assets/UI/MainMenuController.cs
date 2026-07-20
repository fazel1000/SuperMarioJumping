using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;
using GameCreator.Runtime.Characters;
using GameCreator.Runtime.Variables;
using GameCreator.Runtime.VisualScripting;

public class MainMenuController : MonoBehaviour
{
    [Header("Canvas Main Menu")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private TMP_InputField countryInput;

    [SerializeField] private Button playButton;
    [SerializeField] private Button optionsButton;
    [SerializeField] private Button exitButton;

    [SerializeField] private TMP_Text playButtonText;

    [Header("Canvas Options Menu")]
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private Button backButton;

    [Header("Intro Cinematic")]
    [Tooltip("Playable Director مربوط به IntroCinematic")]
    [SerializeField] private PlayableDirector introDirector;

    [Tooltip("Character اصلی پلیر در Game Creator 2")]
    [SerializeField] private Character playerCharacter;

    [Tooltip("تریگری که دوربین را به Intro Camera Shot تغییر می‌دهد")]
    [SerializeField] private Trigger introCameraStartTrigger;

    [Tooltip("تریگری که دوربین را به Camera Shot اصلی بازی برمی‌گرداند")]
    [SerializeField] private Trigger introCameraEndTrigger;

    [Tooltip("با Escape سینماتیک متوقف شود")]
    [SerializeField] private bool allowEscapeToSkipIntro = true;

    [Header("Pause Settings")]
    [SerializeField] private bool pauseAllAudio = true;

    [Header("Game Creator Variables")]
    [SerializeField] private GlobalNameVariables gameSettingsVariables;

    [Header("Mouse Sensitivity")]
    [Range(0.03f, 0.50f)]
    [SerializeField] private float defaultSensitivity = 0.15f;

    public static float MouseSensitivity
    {
        get;
        private set;
    } = 0.15f;

    public static event Action<float>
        MouseSensitivityChanged;

    public static string playerName;
    public static string playerCountry;

    private const string SensitivityKey =
        "MouseSensitivity";

    private const string QualityKey =
        "GraphicsQuality";

    private const string SensitivityVariableName =
        "MouseSensitivity";

    private bool isGameStarted;

    private bool introHasStartedThisSession;
    private bool isIntroPlaying;
    private bool introCompletionStarted;

    private bool previousPlayerControllableState = true;
    private bool playerControlWasChanged;

    private int introSequenceVersion;

    private readonly List<string> qualityOptions =
        new List<string>
        {
            "High",
            "Medium",
            "Low"
        };

    private void OnEnable()
    {
        if (introDirector != null)
        {
            introDirector.stopped +=
                HandleIntroDirectorStopped;
        }
    }

    private void Start()
    {
        RegisterButtons();
        SetupOptionsPanel();
        SetupPlayerFields();

        if (introDirector != null)
        {
            introDirector.playOnAwake = false;

            introDirector.extrapolationMode =
                DirectorWrapMode.None;
        }

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(true);
        }

        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }

        PauseGame();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void RegisterButtons()
    {
        if (playButton != null)
        {
            playButton.onClick.AddListener(
                OnPlayClicked
            );
        }

        if (optionsButton != null)
        {
            optionsButton.onClick.AddListener(
                OpenOptions
            );
        }

        if (exitButton != null)
        {
            exitButton.onClick.AddListener(
                OnExitClicked
            );
        }

        if (backButton != null)
        {
            backButton.onClick.AddListener(
                CloseOptions
            );
        }
    }

    private void SetupPlayerFields()
    {
        playerName = "";
        playerCountry = "";

        if (playerNameInput != null)
        {
            playerNameInput.text = "";

            playerNameInput.onValueChanged.AddListener(
                value => playerName = value
            );
        }

        if (countryInput != null)
        {
            countryInput.text = "";

            countryInput.onValueChanged.AddListener(
                value => playerCountry = value
            );
        }
    }

    private void SetupOptionsPanel()
    {
        SetupSensitivitySlider();
        SetupQualityDropdown();
    }

    private void SetupSensitivitySlider()
    {
        MouseSensitivity = PlayerPrefs.GetFloat(
            SensitivityKey,
            defaultSensitivity
        );

        MouseSensitivity = Mathf.Clamp(
            MouseSensitivity,
            0.03f,
            0.50f
        );

        ApplySensitivityToGameCreator(
            MouseSensitivity
        );

        if (sensitivitySlider == null)
        {
            return;
        }

        sensitivitySlider.minValue = 0.03f;
        sensitivitySlider.maxValue = 0.50f;
        sensitivitySlider.wholeNumbers = false;

        sensitivitySlider.SetValueWithoutNotify(
            MouseSensitivity
        );

        sensitivitySlider.onValueChanged.AddListener(
            SetMouseSensitivity
        );
    }

    private void SetMouseSensitivity(float value)
    {
        MouseSensitivity = Mathf.Clamp(
            value,
            0.03f,
            0.50f
        );

        ApplySensitivityToGameCreator(
            MouseSensitivity
        );

        PlayerPrefs.SetFloat(
            SensitivityKey,
            MouseSensitivity
        );

        PlayerPrefs.Save();

        MouseSensitivityChanged?.Invoke(
            MouseSensitivity
        );
    }

    private void ApplySensitivityToGameCreator(
        float value)
    {
        if (gameSettingsVariables == null)
        {
            return;
        }

        GlobalNameVariablesManager.Instance.Set(
            gameSettingsVariables,
            SensitivityVariableName,
            (double)value
        );
    }

    private void SetupQualityDropdown()
    {
        if (qualityDropdown == null)
        {
            return;
        }

        qualityDropdown.ClearOptions();
        qualityDropdown.AddOptions(
            qualityOptions
        );

        string savedQuality =
            PlayerPrefs.GetString(
                QualityKey,
                "High"
            );

        int dropdownIndex =
            qualityOptions.FindIndex(
                option =>
                    option.Equals(
                        savedQuality,
                        StringComparison
                            .OrdinalIgnoreCase
                    )
            );

        if (dropdownIndex < 0)
        {
            dropdownIndex = 0;
        }

        qualityDropdown.SetValueWithoutNotify(
            dropdownIndex
        );

        qualityDropdown.RefreshShownValue();

        qualityDropdown.onValueChanged.AddListener(
            SetQuality
        );

        ApplyQuality(
            qualityOptions[dropdownIndex],
            false
        );
    }

    private void SetQuality(int dropdownIndex)
    {
        if (dropdownIndex < 0 ||
            dropdownIndex >=
            qualityOptions.Count)
        {
            return;
        }

        ApplyQuality(
            qualityOptions[dropdownIndex],
            true
        );
    }

    private void ApplyQuality(
        string requestedQuality,
        bool save)
    {
        int qualityIndex =
            FindQualityIndex(
                requestedQuality
            );

        if (qualityIndex < 0)
        {
            return;
        }

        QualitySettings.SetQualityLevel(
            qualityIndex,
            true
        );

        if (save)
        {
            PlayerPrefs.SetString(
                QualityKey,
                requestedQuality
            );

            PlayerPrefs.Save();
        }
    }

    private int FindQualityIndex(
        string requestedQuality)
    {
        string[] availableQualities =
            QualitySettings.names;

        if (availableQualities == null ||
            availableQualities.Length == 0)
        {
            return -1;
        }

        for (int index = 0;
             index < availableQualities.Length;
             index++)
        {
            if (availableQualities[index]
                .Equals(
                    requestedQuality,
                    StringComparison
                        .OrdinalIgnoreCase
                ))
            {
                return index;
            }
        }

        switch (
            requestedQuality.ToLowerInvariant())
        {
            case "low":
                return 0;

            case "medium":
                return Mathf.Clamp(
                    availableQualities.Length / 2,
                    0,
                    availableQualities.Length - 1
                );

            case "high":
                return
                    availableQualities.Length - 1;

            default:
                return
                    availableQualities.Length - 1;
        }
    }

    private void Update()
    {
        if (!isGameStarted)
        {
            return;
        }

        if (!Input.GetKeyDown(KeyCode.Escape))
        {
            return;
        }

        if (isIntroPlaying)
        {
            if (allowEscapeToSkipIntro)
            {
                StopIntroCinematic();
                ShowMenu();
            }

            return;
        }

        if (optionsPanel != null &&
            optionsPanel.activeSelf)
        {
            CloseOptions();
            return;
        }

        if (mainMenuPanel != null &&
            mainMenuPanel.activeSelf)
        {
            ResumeGame();
        }
        else
        {
            ShowMenu();
        }
    }

    private void OnPlayClicked()
    {
        ResumeGame();

        if (introHasStartedThisSession)
        {
            return;
        }

        introHasStartedThisSession = true;

        StartIntroCinematic();
    }

    private void ResumeGame()
    {
        SavePlayerInformation();

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(false);
        }

        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }

        UnpauseGame();

        Cursor.visible = false;
        Cursor.lockState =
            CursorLockMode.Locked;

        isGameStarted = true;

        if (playButtonText != null)
        {
            playButtonText.text = "Resume";
        }

        PlayerPrefs.Save();
    }

    private void SavePlayerInformation()
    {
        playerName =
            playerNameInput == null ||
            string.IsNullOrWhiteSpace(
                playerNameInput.text
            )
                ? "Player"
                : playerNameInput.text.Trim();

        playerCountry =
            countryInput == null ||
            string.IsNullOrWhiteSpace(
                countryInput.text
            )
                ? "Unknown"
                : countryInput.text.Trim();
    }

    private async void StartIntroCinematic()
    {
        if (introDirector == null)
        {
            Debug.LogWarning(
                "MainMenuController: " +
                "Intro Director is not assigned."
            );

            return;
        }

        isIntroPlaying = true;
        introCompletionStarted = false;

        int currentVersion =
            ++introSequenceVersion;

        LockPlayerControl();

        try
        {
            if (introCameraStartTrigger != null)
            {
                await introCameraStartTrigger.Execute(
                    gameObject
                );
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }

        if (!isIntroPlaying ||
            currentVersion !=
            introSequenceVersion)
        {
            return;
        }

        introDirector.extrapolationMode =
            DirectorWrapMode.None;

        introDirector.time = 0d;
        introDirector.Evaluate();
        introDirector.Play();
    }

    private void HandleIntroDirectorStopped(
        PlayableDirector stoppedDirector)
    {
        if (stoppedDirector != introDirector ||
            !isIntroPlaying)
        {
            return;
        }

        CompleteIntroCinematic();
    }

    private async void CompleteIntroCinematic()
    {
        if (introCompletionStarted)
        {
            return;
        }

        introCompletionStarted = true;
        isIntroPlaying = false;

        ++introSequenceVersion;

        try
        {
            if (introCameraEndTrigger != null)
            {
                await introCameraEndTrigger.Execute(
                    gameObject
                );
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            RestorePlayerControl();
        }
    }

    private void StopIntroCinematic()
    {
        if (!isIntroPlaying)
        {
            return;
        }

        ++introSequenceVersion;

        if (introDirector != null)
        {
            introDirector.Stop();
        }

        CompleteIntroCinematic();
    }

    private void LockPlayerControl()
    {
        if (playerCharacter == null)
        {
            Debug.LogWarning(
                "MainMenuController: " +
                "Player Character is not assigned."
            );

            return;
        }

        previousPlayerControllableState =
            playerCharacter.Player
                .IsControllable;

        playerCharacter.Player
            .IsControllable = false;

        playerControlWasChanged = true;
    }

    private void RestorePlayerControl()
    {
        if (playerCharacter == null ||
            !playerControlWasChanged)
        {
            return;
        }

        playerCharacter.Player
            .IsControllable =
                previousPlayerControllableState;

        playerControlWasChanged = false;
    }

    private void OpenOptions()
    {
        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(false);
        }

        if (optionsPanel != null)
        {
            optionsPanel.SetActive(true);
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider
                .SetValueWithoutNotify(
                    MouseSensitivity
                );
        }

        PauseGame();

        Cursor.visible = true;
        Cursor.lockState =
            CursorLockMode.None;
    }

    public void CloseOptions()
    {
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(true);
        }

        PauseGame();

        PlayerPrefs.Save();

        Cursor.visible = true;
        Cursor.lockState =
            CursorLockMode.None;
    }

    private void ShowMenu()
    {
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(true);
        }

        PauseGame();

        Cursor.visible = true;
        Cursor.lockState =
            CursorLockMode.None;
    }

    private void PauseGame()
    {
        Time.timeScale = 0f;

        if (pauseAllAudio)
        {
            AudioListener.pause = true;
        }
    }

    private void UnpauseGame()
    {
        Time.timeScale = 1f;

        if (pauseAllAudio)
        {
            AudioListener.pause = false;
        }
    }

    private void OnExitClicked()
    {
        PlayerPrefs.Save();
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication
            .isPlaying = false;
#endif
    }

    private void OnDisable()
    {
        if (introDirector != null)
        {
            introDirector.stopped -=
                HandleIntroDirectorStopped;
        }

        if (isIntroPlaying)
        {
            isIntroPlaying = false;
            introCompletionStarted = true;

            ++introSequenceVersion;

            RestorePlayerControl();
        }
    }

    private void OnDestroy()
    {
        if (playButton != null)
        {
            playButton.onClick.RemoveListener(
                OnPlayClicked
            );
        }

        if (optionsButton != null)
        {
            optionsButton.onClick.RemoveListener(
                OpenOptions
            );
        }

        if (exitButton != null)
        {
            exitButton.onClick.RemoveListener(
                OnExitClicked
            );
        }

        if (backButton != null)
        {
            backButton.onClick.RemoveListener(
                CloseOptions
            );
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider
                .onValueChanged.RemoveListener(
                    SetMouseSensitivity
                );
        }

        if (qualityDropdown != null)
        {
            qualityDropdown
                .onValueChanged.RemoveListener(
                    SetQuality
                );
        }

        RestorePlayerControl();

        AudioListener.pause = false;
    }
}