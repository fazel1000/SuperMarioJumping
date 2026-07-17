using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public class MainMenuEffects : MonoBehaviour
{
    [Header("UI Document")]
    [SerializeField] private UIDocument uiDocument;

    // =========================================================
    // Button Size
    // =========================================================

    [Header("Button Size - Percent of Screen")]

    [Range(0.05f, 1f)]
    [SerializeField] private float buttonWidthPercent = 0.35f;

    [Range(0.02f, 0.30f)]
    [SerializeField] private float buttonHeightPercent = 0.09f;

    [Range(0f, 0.10f)]
    [SerializeField] private float buttonSpacingPercent = 0.015f;

    // =========================================================
    // Text Field Size
    // =========================================================

    [Header("Text Field Size - Percent of Screen")]

    [Range(0.05f, 1f)]
    [SerializeField] private float textFieldWidthPercent = 0.45f;

    [Range(0.02f, 0.30f)]
    [SerializeField] private float textFieldHeightPercent = 0.06f;

    [Range(0f, 0.10f)]
    [SerializeField] private float textFieldSpacingPercent = 0.012f;

    // =========================================================
    // Button Background
    // =========================================================

    [Header("Button Background Colors")]

    [SerializeField] private Color buttonBaseColor = Color.white;

    [SerializeField] private Color buttonHoverColor = Color.white;

    [SerializeField] private Color buttonClickColor = Color.white;

    [Header("Button Background Opacity")]

    [Range(0f, 1f)]
    [SerializeField] private float buttonBaseOpacity = 0.03f;

    [Range(0f, 1f)]
    [SerializeField] private float buttonHoverOpacity = 0.10f;

    [Range(0f, 1f)]
    [SerializeField] private float buttonClickOpacity = 0.16f;

    // =========================================================
    // Text Field Input Background
    // =========================================================

    [Header("Text Field Input Background")]

    [SerializeField] private Color textFieldBackgroundColor =
        new Color(0.78f, 0.93f, 0.97f, 1f);

    // مقدار 1 یعنی کاملاً مات و پشت آن دیده نمی‌شود.
    [Range(0f, 1f)]
    [SerializeField] private float textFieldBackgroundOpacity = 1f;

    // =========================================================
    // Text Field Label Background
    // =========================================================

    [Header("Text Field Label Background")]

    [SerializeField] private Color textFieldLabelBackgroundColor =
        new Color(0.18f, 0.18f, 0.16f, 1f);

    // مقدار 1 یعنی بخش Player Name و CountryName کاملاً مات است.
    [Range(0f, 1f)]
    [SerializeField] private float textFieldLabelBackgroundOpacity = 1f;

    // =========================================================
    // Text Colors
    // =========================================================

    [Header("Text Colors")]

    [SerializeField] private Color buttonTextColor =
        new Color(0.20f, 0.05f, 0.05f, 1f);

    [SerializeField] private Color textFieldTextColor =
        new Color(0.10f, 0.05f, 0.05f, 1f);

    [SerializeField] private Color textFieldLabelColor =
        new Color(0.45f, 0.08f, 0.12f, 1f);

    [Header("Text Opacity")]

    [Range(0f, 1f)]
    [SerializeField] private float buttonTextOpacity = 1f;

    [Range(0f, 1f)]
    [SerializeField] private float textFieldTextOpacity = 1f;

    [Range(0f, 1f)]
    [SerializeField] private float textFieldLabelOpacity = 1f;

    // =========================================================
    // Panel Fade
    // =========================================================

    [Header("Panel Fade")]

    [Min(0.01f)]
    [SerializeField] private float fadeDuration = 0.3f;

    private VisualElement root;
    private VisualElement optionsPanel;

    private Button playButton;
    private Button optionsButton;
    private Button exitButton;

    private TextField playerNameField;
    private TextField countryField;

    private Coroutine fadeCoroutine;

    private void Start()
    {
        if (uiDocument == null)
        {
            uiDocument = GetComponent<UIDocument>();
        }

        if (uiDocument == null)
        {
            Debug.LogError(
                "MainMenuEffects: UIDocument is not assigned."
            );

            return;
        }

        root = uiDocument.rootVisualElement;

        if (root == null)
        {
            Debug.LogError(
                "MainMenuEffects: Root VisualElement was not found."
            );

            return;
        }

        FindUIElements();
        ApplyResponsiveLayout();
        ApplyAllColors();
        RegisterAllButtonEffects();

        if (optionsPanel != null)
        {
            optionsPanel.style.opacity = 0f;
            optionsPanel.visible = false;
        }
    }

    private void OnValidate()
    {
        if (!Application.isPlaying || root == null)
        {
            return;
        }

        ApplyResponsiveLayout();
        ApplyAllColors();
    }

    private void FindUIElements()
    {
        optionsPanel =
            root.Q<VisualElement>("optionsPanel");

        playButton =
            root.Q<Button>("playButton");

        optionsButton =
            root.Q<Button>("optionsButton");

        exitButton =
            root.Q<Button>("exitButton");

        playerNameField =
            root.Q<TextField>("playerNameField");

        countryField =
            root.Q<TextField>("countryField");
    }

    // =========================================================
    // Responsive Layout
    // =========================================================

    private void ApplyResponsiveLayout()
    {
        float screenWidth = Screen.width;
        float screenHeight = Screen.height;

        float buttonWidth =
            screenWidth * buttonWidthPercent;

        float buttonHeight =
            screenHeight * buttonHeightPercent;

        float buttonSpacing =
            screenHeight * buttonSpacingPercent;

        SetButtonSize(
            playButton,
            buttonWidth,
            buttonHeight,
            buttonSpacing
        );

        SetButtonSize(
            optionsButton,
            buttonWidth,
            buttonHeight,
            buttonSpacing
        );

        SetButtonSize(
            exitButton,
            buttonWidth,
            buttonHeight,
            buttonSpacing
        );

        float textFieldWidth =
            screenWidth * textFieldWidthPercent;

        float textFieldHeight =
            screenHeight * textFieldHeightPercent;

        float textFieldSpacing =
            screenHeight * textFieldSpacingPercent;

        SetTextFieldSize(
            playerNameField,
            textFieldWidth,
            textFieldHeight,
            textFieldSpacing
        );

        SetTextFieldSize(
            countryField,
            textFieldWidth,
            textFieldHeight,
            textFieldSpacing
        );
    }

    private void SetButtonSize(
        Button button,
        float width,
        float height,
        float spacing
    )
    {
        if (button == null)
        {
            return;
        }

        button.style.width = width;
        button.style.height = height;

        button.style.marginTop = spacing;
        button.style.marginBottom = spacing;
    }

    private void SetTextFieldSize(
        TextField field,
        float width,
        float height,
        float spacing
    )
    {
        if (field == null)
        {
            return;
        }

        field.style.width = width;
        field.style.height = height;

        field.style.marginTop = spacing;
        field.style.marginBottom = spacing;
    }

    // =========================================================
    // Colors
    // =========================================================

    private void ApplyAllColors()
    {
        ApplyButtonAppearance(playButton);
        ApplyButtonAppearance(optionsButton);
        ApplyButtonAppearance(exitButton);

        ApplyTextFieldAppearance(playerNameField);
        ApplyTextFieldAppearance(countryField);
    }

    private void ApplyButtonAppearance(Button button)
    {
        if (button == null)
        {
            return;
        }

        button.style.backgroundColor =
            new StyleColor(
                SetOpacity(
                    buttonBaseColor,
                    buttonBaseOpacity
                )
            );

        button.style.color =
            new StyleColor(
                SetOpacity(
                    buttonTextColor,
                    buttonTextOpacity
                )
            );
    }

    private void ApplyTextFieldAppearance(TextField field)
    {
        if (field == null)
        {
            return;
        }

        Color inputBackground =
            SetOpacity(
                textFieldBackgroundColor,
                textFieldBackgroundOpacity
            );

        Color labelBackground =
            SetOpacity(
                textFieldLabelBackgroundColor,
                textFieldLabelBackgroundOpacity
            );

        Color inputText =
            SetOpacity(
                textFieldTextColor,
                textFieldTextOpacity
            );

        Color labelText =
            SetOpacity(
                textFieldLabelColor,
                textFieldLabelOpacity
            );

        // جلوگیری از باقی‌ماندن رنگ اضافی روی ریشهٔ TextField
        field.style.backgroundColor =
            new StyleColor(Color.clear);

        field.style.color =
            new StyleColor(inputText);

        VisualElement inputElement =
            GetTextFieldInputElement(field);

        if (inputElement != null)
        {
            inputElement.style.backgroundColor =
                new StyleColor(inputBackground);

            inputElement.style.color =
                new StyleColor(inputText);
        }

        if (field.labelElement != null)
        {
            field.labelElement.style.backgroundColor =
                new StyleColor(labelBackground);

            field.labelElement.style.color =
                new StyleColor(labelText);
        }
    }

    private VisualElement GetTextFieldInputElement(
        TextField field
    )
    {
        VisualElement inputElement =
            field.Q<VisualElement>(
                className: "unity-base-text-field__input"
            );

        if (inputElement == null)
        {
            inputElement =
                field.Q<VisualElement>(
                    className: "unity-text-input"
                );
        }

        return inputElement;
    }

    private Color SetOpacity(
        Color originalColor,
        float opacity
    )
    {
        originalColor.a = Mathf.Clamp01(opacity);
        return originalColor;
    }

    // =========================================================
    // Button Effects
    // =========================================================

    private void RegisterAllButtonEffects()
    {
        RegisterButtonEffect(playButton);
        RegisterButtonEffect(optionsButton);
        RegisterButtonEffect(exitButton);
    }

    private void RegisterButtonEffect(Button button)
    {
        if (button == null)
        {
            return;
        }

        button.RegisterCallback<MouseEnterEvent>(_ =>
        {
            SetButtonBackground(
                button,
                buttonHoverColor,
                buttonHoverOpacity
            );
        });

        button.RegisterCallback<MouseLeaveEvent>(_ =>
        {
            SetButtonBackground(
                button,
                buttonBaseColor,
                buttonBaseOpacity
            );
        });

        button.RegisterCallback<PointerDownEvent>(_ =>
        {
            SetButtonBackground(
                button,
                buttonClickColor,
                buttonClickOpacity
            );
        });

        button.RegisterCallback<PointerUpEvent>(_ =>
        {
            SetButtonBackground(
                button,
                buttonHoverColor,
                buttonHoverOpacity
            );
        });
    }

    private void SetButtonBackground(
        Button button,
        Color color,
        float opacity
    )
    {
        if (button == null)
        {
            return;
        }

        button.style.backgroundColor =
            new StyleColor(
                SetOpacity(color, opacity)
            );
    }

    // =========================================================
    // Panel Fade
    // =========================================================

    public void FadeInPanel()
    {
        if (optionsPanel == null)
        {
            return;
        }

        optionsPanel.visible = true;

        StartPanelFade(
            0f,
            1f,
            false
        );
    }

    public void FadeOutPanel()
    {
        if (optionsPanel == null)
        {
            return;
        }

        StartPanelFade(
            1f,
            0f,
            true
        );
    }

    private void StartPanelFade(
        float startOpacity,
        float endOpacity,
        bool hideAfter
    )
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }

        fadeCoroutine = StartCoroutine(
            FadePanel(
                startOpacity,
                endOpacity,
                hideAfter
            )
        );
    }

    private IEnumerator FadePanel(
        float startOpacity,
        float endOpacity,
        bool hideAfter
    )
    {
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress =
                Mathf.Clamp01(
                    elapsed / fadeDuration
                );

            optionsPanel.style.opacity =
                Mathf.Lerp(
                    startOpacity,
                    endOpacity,
                    progress
                );

            yield return null;
        }

        optionsPanel.style.opacity = endOpacity;

        if (
            hideAfter &&
            Mathf.Approximately(endOpacity, 0f)
        )
        {
            optionsPanel.visible = false;
        }

        fadeCoroutine = null;
    }
}