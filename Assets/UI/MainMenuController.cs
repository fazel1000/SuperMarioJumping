using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements;
using GameCreator.Runtime.Variables;

using CanvasButton = UnityEngine.UI.Button;
using CanvasSlider = UnityEngine.UI.Slider;
using ToolkitButton = UnityEngine.UIElements.Button;

public class MainMenuController : MonoBehaviour
{
    [Header("Canvas Options Menu")]
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private CanvasSlider sensitivitySlider;
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private CanvasButton backButton;

    [Header("Game Creator Variables")]
    [SerializeField] private GlobalNameVariables gameSettingsVariables;

    [Header("Mouse Sensitivity")]
    [Range(0.03f, 0.50f)]
    [SerializeField] private float defaultSensitivity = 0.15f;

    public static float MouseSensitivity { get; private set; } = 0.15f;

    public static event Action<float> MouseSensitivityChanged;

    public static string playerName;
    public static string playerCountry;

    private const string SensitivityKey = "MouseSensitivity";
    private const string QualityKey = "GraphicsQuality";
    private const string SensitivityVariableName = "MouseSensitivity";

    private UIDocument uiDocument;
    private VisualElement root;

    private TextField playerNameField;
    private TextField countryField;

    private ToolkitButton playButton;
    private ToolkitButton optionsButton;
    private ToolkitButton exitButton;

    private bool isGameStarted;

    private readonly List<string> qualityOptions =
        new List<string>
        {
            "High",
            "Medium",
            "Low"
        };

    private void Start()
    {
        uiDocument = GetComponent<UIDocument>();

        if (uiDocument == null)
        {
            Debug.LogError(
                "MainMenuController: UIDocument was not found."
            );

            return;
        }

        root = uiDocument.rootVisualElement;

        if (root == null)
        {
            Debug.LogError(
                "MainMenuController: Root VisualElement was not found."
            );

            return;
        }

        FindToolkitElements();
        RegisterToolkitButtons();
        SetupOptionsPanel();
        LoadPlayerFields();

        Time.timeScale = 0f;

        UnityEngine.Cursor.visible = true;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
    }

    private void FindToolkitElements()
    {
        playerNameField =
            root.Q<TextField>("playerNameField");

        countryField =
            root.Q<TextField>("countryField");

        playButton =
            root.Q<ToolkitButton>("playButton");

        optionsButton =
            root.Q<ToolkitButton>("optionsButton");

        exitButton =
            root.Q<ToolkitButton>("exitButton");
    }

    private void RegisterToolkitButtons()
    {
        if (playButton != null)
        {
            playButton.clicked += OnPlayClicked;
        }

        if (optionsButton != null)
        {
            optionsButton.clicked += OpenOptions;
        }

        if (exitButton != null)
        {
            exitButton.clicked += OnExitClicked;
        }
    }

    private void SetupOptionsPanel()
    {
        SetupSensitivitySlider();
        SetupQualityDropdown();

        if (backButton != null)
        {
            backButton.onClick.AddListener(CloseOptions);
        }

        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }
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

        ApplySensitivityToGameCreator(MouseSensitivity);

        if (sensitivitySlider == null)
        {
            Debug.LogWarning(
                "MainMenuController: Sensitivity Slider is not assigned."
            );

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

        Debug.Log(
            "Mouse Sensitivity changed to: " +
            MouseSensitivity.ToString("0.00")
        );
    }

    private void ApplySensitivityToGameCreator(float value)
    {
        if (gameSettingsVariables == null)
        {
            Debug.LogWarning(
                "MainMenuController: GameSettings Variables is not assigned."
            );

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
            Debug.LogWarning(
                "MainMenuController: Quality Dropdown is not assigned."
            );

            return;
        }

        qualityDropdown.ClearOptions();
        qualityDropdown.AddOptions(qualityOptions);

        string savedQuality = PlayerPrefs.GetString(
            QualityKey,
            "High"
        );

        int dropdownIndex =
            qualityOptions.FindIndex(
                option =>
                    option.Equals(
                        savedQuality,
                        StringComparison.OrdinalIgnoreCase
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
        if (
            dropdownIndex < 0 ||
            dropdownIndex >= qualityOptions.Count
        )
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
        bool save
    )
    {
        int qualityIndex =
            FindQualityIndex(requestedQuality);

        if (qualityIndex < 0)
        {
            Debug.LogWarning(
                "MainMenuController: No Unity quality level was found."
            );

            return;
        }

        QualitySettings.SetQualityLevel(
            qualityIndex,
            true
        );

        Debug.Log(
            "Graphics Quality changed to: " +
            QualitySettings.names[qualityIndex]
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
        string requestedQuality
    )
    {
        string[] availableQualities =
            QualitySettings.names;

        if (
            availableQualities == null ||
            availableQualities.Length == 0
        )
        {
            return -1;
        }

        for (
            int index = 0;
            index < availableQualities.Length;
            index++
        )
        {
            if (
                availableQualities[index].Equals(
                    requestedQuality,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                return index;
            }
        }

        switch (requestedQuality.ToLowerInvariant())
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
                return availableQualities.Length - 1;

            default:
                return availableQualities.Length - 1;
        }
    }

    private void LoadPlayerFields()
    {
        playerName = "";
        playerCountry = "";

        if (playerNameField != null)
        {
            playerName = playerNameField.value;

            playerNameField.RegisterValueChangedCallback(
                evt => playerName = evt.newValue
            );
        }

        if (countryField != null)
        {
            playerCountry = countryField.value;

            countryField.RegisterValueChangedCallback(
                evt => playerCountry = evt.newValue
            );
        }
    }

    private void Update()
    {
        if (
            isGameStarted &&
            Input.GetKeyDown(KeyCode.Escape)
        )
        {
            if (
                optionsPanel != null &&
                optionsPanel.activeSelf
            )
            {
                CloseOptions();
            }
            else
            {
                ShowMenu();
            }
        }
    }

    private void OnPlayClicked()
    {
        ResumeGame();
    }

    private void OpenOptions()
    {
        if (optionsPanel == null)
        {
            Debug.LogError(
                "MainMenuController: Options Panel is not assigned."
            );

            return;
        }

        root.style.display = DisplayStyle.None;
        optionsPanel.SetActive(true);

        if (sensitivitySlider != null)
        {
            sensitivitySlider.SetValueWithoutNotify(
                MouseSensitivity
            );
        }

        Time.timeScale = 0f;

        UnityEngine.Cursor.visible = true;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
    }

    public void CloseOptions()
    {
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }

        if (root != null)
        {
            root.style.display = DisplayStyle.Flex;
        }

        PlayerPrefs.Save();

        UnityEngine.Cursor.visible = true;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
    }

    private void ResumeGame()
    {
        playerName =
            string.IsNullOrWhiteSpace(
                playerNameField?.value
            )
                ? "Player"
                : playerNameField.value.Trim();

        playerCountry =
            string.IsNullOrWhiteSpace(
                countryField?.value
            )
                ? "Unknown"
                : countryField.value.Trim();

        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }

        root.style.display = DisplayStyle.None;

        Time.timeScale = 1f;

        UnityEngine.Cursor.visible = false;
        UnityEngine.Cursor.lockState = CursorLockMode.Locked;

        isGameStarted = true;

        if (playButton != null)
        {
            playButton.text = "Resume";
        }

        PlayerPrefs.Save();
    }

    private void ShowMenu()
    {
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }

        root.style.display = DisplayStyle.Flex;

        Time.timeScale = 0f;

        UnityEngine.Cursor.visible = true;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
    }

    private void OnExitClicked()
    {
        PlayerPrefs.Save();
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void OnDestroy()
    {
        if (playButton != null)
        {
            playButton.clicked -= OnPlayClicked;
        }

        if (optionsButton != null)
        {
            optionsButton.clicked -= OpenOptions;
        }

        if (exitButton != null)
        {
            exitButton.clicked -= OnExitClicked;
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.onValueChanged.RemoveListener(
                SetMouseSensitivity
            );
        }

        if (qualityDropdown != null)
        {
            qualityDropdown.onValueChanged.RemoveListener(
                SetQuality
            );
        }

        if (backButton != null)
        {
            backButton.onClick.RemoveListener(
                CloseOptions
            );
        }
    }
}