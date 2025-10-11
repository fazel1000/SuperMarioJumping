using UnityEngine;
using UnityEngine.UIElements;

public class MainMenuController : MonoBehaviour
{
    private UIDocument uiDocument;
    private VisualElement root;
    private TextField playerNameField, countryField;
    private Button playButton, optionsButton, exitButton;
    private VisualElement optionsPanel;

    public static string playerName;
    public static string playerCountry;

    private bool isGameStarted = false;

    private void Start()
    {
        uiDocument = GetComponent<UIDocument>();
        if (uiDocument == null)
        {
            Debug.LogError("UIDocument not found on MainMenuController GameObject");
            return;
        }

        root = uiDocument.rootVisualElement;

        playerNameField = root.Q<TextField>("playerNameField");
        countryField = root.Q<TextField>("countryField");
        playButton = root.Q<Button>("playButton");
        optionsButton = root.Q<Button>("optionsButton");
        exitButton = root.Q<Button>("exitButton");
        optionsPanel = root.Q<VisualElement>("optionsPanel");

        if (playButton != null) playButton.clicked += OnPlayClicked;
        if (optionsButton != null) optionsButton.clicked += OnOptionsClicked;
        if (exitButton != null) exitButton.clicked += OnExitClicked;

        // توقف بازی و آزاد کردن کرسر - از نام کامل UnityEngine.Cursor استفاده شد
        Time.timeScale = 0f;
        UnityEngine.Cursor.visible = true;
        UnityEngine.Cursor.lockState = UnityEngine.CursorLockMode.None;

        playerName = "";
        playerCountry = "";

        if (playerNameField != null && !string.IsNullOrEmpty(playerNameField.value))
            playerName = playerNameField.value;
        if (countryField != null && !string.IsNullOrEmpty(countryField.value))
            playerCountry = countryField.value;

        if (playerNameField != null)
            playerNameField.RegisterValueChangedCallback(evt => playerName = evt.newValue);
        if (countryField != null)
            countryField.RegisterValueChangedCallback(evt => playerCountry = evt.newValue);
    }

    private void Update()
    {
        if (isGameStarted && Input.GetKeyDown(KeyCode.Escape))
        {
            ShowMenu();
        }
    }

    private void OnPlayClicked()
    {
        ResumeGame();
    }

    private void OnOptionsClicked()
    {
        if (optionsPanel != null)
        {
            optionsPanel.style.display = optionsPanel.style.display == DisplayStyle.None ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    private void OnExitClicked()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void ResumeGame()
    {
        playerName = string.IsNullOrEmpty(playerNameField?.value) ? "Player" : playerNameField.value;
        playerCountry = string.IsNullOrEmpty(countryField?.value) ? "Unknown" : countryField.value;

        root.style.display = DisplayStyle.None;
        Time.timeScale = 1f;
        UnityEngine.Cursor.visible = false;
        UnityEngine.Cursor.lockState = UnityEngine.CursorLockMode.Locked;

        isGameStarted = true;
        if (playButton != null) playButton.text = "Resume";
    }

    private void ShowMenu()
    {
        root.style.display = DisplayStyle.Flex;
        Time.timeScale = 0f;
        UnityEngine.Cursor.visible = true;
        UnityEngine.Cursor.lockState = UnityEngine.CursorLockMode.None;
    }
}
