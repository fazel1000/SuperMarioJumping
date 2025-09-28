using UnityEngine;
using UnityEngine.UIElements;
using System.Collections;

public class MainMenuEffects : MonoBehaviour
{
    [SerializeField] private UIDocument uiDocument;
    private VisualElement optionsPanel;
    private Button playButton, optionsButton, exitButton;
    [SerializeField] private float fadeDuration = 0.3f;

    void Start()
    {
        var root = uiDocument.rootVisualElement;
        optionsPanel = root.Q<VisualElement>("optionsPanel");

        playButton = root.Q<Button>("playButton");
        optionsButton = root.Q<Button>("optionsButton");
        exitButton = root.Q<Button>("exitButton");

        ApplyResponsiveLayout();
        ApplyButtonEffect(playButton);
        ApplyButtonEffect(optionsButton);
        ApplyButtonEffect(exitButton);

        optionsPanel.style.opacity = 0f;
        optionsPanel.visible = false;
    }

    void ApplyResponsiveLayout()
    {
        float screenWidth = Screen.width;
        float screenHeight = Screen.height;

        // اندازه نسبی دکمه‌ها
        float buttonWidth = screenWidth * 0.2f; // 20% از عرض صفحه
        float buttonHeight = screenHeight * 0.06f; // 6% از ارتفاع صفحه
        float buttonSpacing = screenHeight * 0.015f; // فاصله عمودی بین دکمه‌ها

        SetButtonSize(playButton, buttonWidth, buttonHeight, buttonSpacing);
        SetButtonSize(optionsButton, buttonWidth, buttonHeight, buttonSpacing);
        SetButtonSize(exitButton, buttonWidth, buttonHeight, buttonSpacing);

        // اندازه TextFieldها
        float textFieldWidth = screenWidth * 0.25f;
        float textFieldHeight = screenHeight * 0.05f;
        float textFieldSpacing = screenHeight * 0.012f;

        SetTextFieldSize(uiDocument.rootVisualElement.Q<TextField>("playerNameField"), textFieldWidth, textFieldHeight, textFieldSpacing);
        SetTextFieldSize(uiDocument.rootVisualElement.Q<TextField>("countryField"), textFieldWidth, textFieldHeight, textFieldSpacing);
    }

    void SetButtonSize(Button button, float width, float height, float spacing)
    {
        if (button == null) return;
        button.style.width = width;
        button.style.height = height;
        button.style.marginTop = spacing;
        button.style.marginBottom = spacing;
    }

    void SetTextFieldSize(TextField field, float width, float height, float spacing)
    {
        if (field == null) return;
        field.style.width = width;
        field.style.height = height;
        field.style.marginTop = spacing;
        field.style.marginBottom = spacing;
    }

    private void ApplyButtonEffect(Button button)
    {
        if (button == null) return;

        Color baseColor = new Color(1f, 1f, 1f, 0.07f);
        Color hoverColor = new Color(1f, 1f, 1f, 0.15f);
        Color clickColor = new Color(1f, 1f, 1f, 0.12f);

        button.style.backgroundColor = new StyleColor(baseColor);

        button.RegisterCallback<MouseEnterEvent>(evt => button.style.backgroundColor = new StyleColor(hoverColor));
        button.RegisterCallback<MouseLeaveEvent>(evt => button.style.backgroundColor = new StyleColor(baseColor));
        button.clicked += () =>
        {
            button.style.backgroundColor = new StyleColor(clickColor);
            button.schedule.Execute(() => button.style.backgroundColor = new StyleColor(baseColor)).StartingIn(100);
        };
    }

    public void FadeInPanel()
    {
        optionsPanel.visible = true;
        StartCoroutine(FadePanel(0f, 1f));
    }

    public void FadeOutPanel()
    {
        StartCoroutine(FadePanel(1f, 0f, hideAfter: true));
    }

    private IEnumerator FadePanel(float start, float end, bool hideAfter = false)
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            optionsPanel.style.opacity = Mathf.Lerp(start, end, elapsed / fadeDuration);
            yield return null;
        }
        optionsPanel.style.opacity = end;
        if (hideAfter && end == 0f)
            optionsPanel.visible = false;
    }
}
