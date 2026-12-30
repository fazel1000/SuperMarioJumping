using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;
using GameCreator.Runtime.Characters;
using GameCreator.Runtime.Variables;
using GameCreator.Runtime.VisualScripting;

// VERSION: Separate sounds for Play, Settings, Exit and Back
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
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private Button backButton;

    [Header("BUTTON SOUNDS - PLAY / SETTINGS / EXIT / BACK")]
    [Tooltip("Audio Source مخصوص صداهای رابط کاربری؛ در صورت خالی‌بودن خودکار ساخته می‌شود")]
    [SerializeField] private AudioSource uiAudioSource;

    [Tooltip("صدای مخصوص دکمه Play")]
    [SerializeField] private AudioClip playButtonSound;

    [Tooltip("صدای مخصوص دکمه Settings")]
    [SerializeField] private AudioClip settingsButtonSound;

    [Tooltip("صدای مخصوص دکمه Exit")]
    [SerializeField] private AudioClip exitButtonSound;

    [Tooltip("صدای مخصوص دکمه Back")]
    [SerializeField] private AudioClip backButtonSound;

    [Range(0f, 1f)]
    [SerializeField] private float buttonClickVolume = 1f;

    [Tooltip("صدای کوتاه تایپ برای Player Name و Country")]
    [SerializeField] private AudioClip typingSound;

    [Range(0f, 1f)]
    [SerializeField] private float typingSoundVolume = 0.65f;

    [Range(0.75f, 1f)]
    [Tooltip("اندازه دکمه هنگام فشرده‌شدن")]
    [SerializeField] private float buttonPressedScale = 0.90f;

    [Min(0.01f)]
    [Tooltip("مدت کوچک‌شدن نرم دکمه")]
    [SerializeField] private float buttonShrinkDuration = 0.07f;

    [Min(0.01f)]
    [Tooltip("مدت بازگشت نرم دکمه به اندازه اصلی")]
    [SerializeField] private float buttonRestoreDuration = 0.09f;

    [Header("UI Cursor")]
    [Tooltip("آبجکت UI Image با نام Cursor را اینجا قرار بده")]
    [SerializeField] private GameObject cursorUiObject;

    [Header("Intro Cinematic")]
    [Tooltip("Playable Director مربوط به IntroCinematic")]
    [SerializeField] private PlayableDirector introDirector;

    [Tooltip("Character اصلی پلیر در Game Creator 2")]
    [SerializeField] private Character playerCharacter;

    [Tooltip("Trigger تغییر دوربین به Intro Camera Shot")]
    [SerializeField] private Trigger introCameraStartTrigger;

    [Tooltip("Trigger بازگرداندن دوربین به First Person Camera Shot")]
    [SerializeField] private Trigger introCameraEndTrigger;

    [Tooltip("اجازه رد کردن سینماتیک با Escape")]
    [SerializeField] private bool allowEscapeToSkipIntro = true;

    [Header("Intro Footstep Sound")]
    [Tooltip("Audio Source مخصوص صدای قدم‌زدن")]
    [SerializeField] private AudioSource introFootstepAudioSource;

    [Tooltip("صدای قدم‌زدن که هنگام سینماتیک به‌صورت Loop پخش می‌شود")]
    [SerializeField] private AudioClip introFootstepSound;

    [Range(0f, 1f)]
    [SerializeField] private float introFootstepVolume = 1f;

    [Header("Intro Entrance Door")]
    [Tooltip("Transform در یا ورودی که باید در پایان سینماتیک بسته شود")]
    [SerializeField] private Transform entranceDoor;

    [Tooltip("چرخش Y در حالت باز")]
    [SerializeField] private float doorOpenRotationY = -180f;

    [Tooltip("چرخش Y در حالت بسته")]
    [SerializeField] private float doorClosedRotationY = -90f;

    [Min(0.05f)]
    [Tooltip("مدت بسته‌شدن نرم در")]
    [SerializeField] private float doorCloseDuration = 1.25f;

    [Min(0.05f)]
    [Tooltip("چند ثانیه مانده به پایان سینماتیک، بسته‌شدن در آغاز شود")]
    [SerializeField] private float doorCloseLeadTime = 1.5f;

    [Header("Door Locked Sound")]
    [Tooltip("Audio Source مخصوص صدای قفل‌شدن در")]
    [SerializeField] private AudioSource doorAudioSource;

    [Tooltip("صدایی که بعد از بسته‌شدن کامل در پخش می‌شود")]
    [SerializeField] private AudioClip doorLockedSound;

    [Range(0f, 1f)]
    [SerializeField] private float doorLockedSoundVolume = 1f;

    [Header("Locked Door Handle Interaction")]
    [Tooltip("مبدأ Raycast؛ آبجکتی که GazeInteraction روی آن قرار دارد را درگ کن")]
    [SerializeField] private Transform doorInteractionRayOrigin;

    [Tooltip("گیم‌آبجکت دارای Box Collider روی دستگیره در ورودی")]
    [SerializeField] private GameObject entranceDoorHandle;

    [Tooltip("گیم‌آبجکت دارای Box Collider روی دستگیره در خروجی")]
    [SerializeField] private GameObject exitDoorHandle;

    [Min(0.1f)]
    [Tooltip("حداکثر فاصله زدن E روی دستگیره‌ها")]
    [SerializeField] private float lockedDoorInteractionDistance = 2f;

    [Tooltip("Audio Source مخصوص صدای تلاش برای بازکردن در قفل‌شده")]
    [SerializeField] private AudioSource lockedDoorInteractionAudioSource;

    [Tooltip("صدایی که با زدن E روی دستگیره ورودی یا خروجی پخش می‌شود")]
    [SerializeField] private AudioClip lockedDoorInteractionSound;

    [Range(0f, 1f)]
    [SerializeField] private float lockedDoorInteractionVolume = 1f;

    [Header("Pause Settings")]
    [SerializeField] private bool pauseAllAudio = true;

    [Header("Game Creator Variables")]
    [SerializeField] private GlobalNameVariables gameSettingsVariables;

    [Header("Mouse Sensitivity")]
    [Range(0.03f, 0.50f)]
    [SerializeField] private float defaultSensitivity = 0.15f;

    public static float MouseSensitivity { get; private set; } = 0.15f;
    public static event Action<float> MouseSensitivityChanged;

    [Header("Master Volume")]
    [Range(0f, 1f)]
    [SerializeField] private float defaultVolume = 1f;

    public static float MasterVolume { get; private set; } = 1f;
    public static event Action<float> MasterVolumeChanged;

    public static string playerName;
    public static string playerCountry;

    private const string SensitivityKey = "MouseSensitivity";
    private const string VolumeKey = "MasterVolume";
    private const string QualityKey = "GraphicsQuality";
    private const string SensitivityVariableName = "MouseSensitivity";

    private readonly List<string> qualityOptions = new List<string>
    {
        "High",
        "Medium",
        "Low"
    };

    private bool isGameStarted;
    private bool introHasStartedThisSession;
    private bool isIntroPlaying;
    private bool introCompletionStarted;
    private bool showMenuAfterIntroStops;

    private bool previousPlayerControllableState = true;
    private bool playerControlWasChanged;

    private bool doorLockedSoundPlayed;
    private Coroutine introDoorRoutine;

    private int introSequenceVersion;

    private readonly Dictionary<Button, Vector3> buttonOriginalScales =
        new Dictionary<Button, Vector3>();

    private bool isUiButtonAnimating;
    private string previousPlayerNameText = string.Empty;
    private string previousCountryText = string.Empty;

    private void OnEnable()
    {
        if (introDirector != null)
        {
            introDirector.stopped += HandleIntroDirectorStopped;
        }
    }

    private void Awake()
    {
        if (gameObject.scene.name == "Shrek Play Room") Keyboard.BeginRoom();
    }

    private void Start()
    {
        SetupUiFeedback();
        RegisterButtons();
        SetupOptionsPanel();
        SetupPlayerFields();

        if (introDirector != null)
        {
            introDirector.playOnAwake = false;
            introDirector.extrapolationMode = DirectorWrapMode.None;
        }

        if (Keyboard.Restoring != null && gameObject.scene.name == "Shrek Play Room")
        {
            var checkpoint = Keyboard.Restoring;
            if (playerNameInput) playerNameInput.SetTextWithoutNotify(checkpoint.playerName);
            if (countryInput) countryInput.SetTextWithoutNotify(checkpoint.country);
            introHasStartedThisSession = true;
            ResumeGame();
            playerCharacter.Driver.ResetVerticalVelocity();
            playerCharacter.Driver.SetPosition(checkpoint.feet);
            playerCharacter.Driver.SetRotation(checkpoint.facing);
            playerCharacter.Player.IsControllable = true;
            if (Camera.main) Camera.main.transform.rotation = checkpoint.facing;
            CompleteIntroCinematic(false);
            return;
        }

        SetPanelActive(mainMenuPanel, true);
        SetPanelActive(optionsPanel, false);
        SetCursorUiVisible(false);

        PauseGame();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void Update()
    {
        if(CardboardEscapeController.EndingInProgress)return;
        HandleLockedDoorInteraction();

        if (!isGameStarted || !Input.GetKeyDown(KeyCode.Escape))
        {
            return;
        }

        if (isIntroPlaying)
        {
            if (allowEscapeToSkipIntro)
            {
                StopIntroCinematic(true);
            }

            return;
        }

        if (optionsPanel != null && optionsPanel.activeSelf)
        {
            CloseOptions();
            return;
        }

        if (mainMenuPanel != null && mainMenuPanel.activeSelf)
        {
            ResumeGame();
        }
        else
        {
            ShowMenu();
        }
    }

    private void RegisterButtons()
    {
        if (playButton != null)
        {
            playButton.onClick.AddListener(OnPlayButtonPressed);
        }

        if (optionsButton != null)
        {
            optionsButton.onClick.AddListener(OnOptionsButtonPressed);
        }

        if (exitButton != null)
        {
            exitButton.onClick.AddListener(OnExitButtonPressed);
        }

        if (backButton != null)
        {
            backButton.onClick.AddListener(OnBackButtonPressed);
        }
    }

    private void SetupUiFeedback()
    {
        if (uiAudioSource == null)
        {
            GameObject audioObject = new GameObject("UI Audio Source");
            audioObject.transform.SetParent(transform, false);
            uiAudioSource = audioObject.AddComponent<AudioSource>();
        }

        uiAudioSource.playOnAwake = false;
        uiAudioSource.loop = false;
        uiAudioSource.spatialBlend = 0f;
        uiAudioSource.ignoreListenerPause = true;

        CacheButtonScale(playButton);
        CacheButtonScale(optionsButton);
        CacheButtonScale(exitButton);
        CacheButtonScale(backButton);
    }

    private void CacheButtonScale(Button button)
    {
        if (button == null || buttonOriginalScales.ContainsKey(button))
        {
            return;
        }

        buttonOriginalScales.Add(
            button,
            button.transform.localScale
        );
    }

    private void OnPlayButtonPressed()
    {
        StartButtonFeedback(
            playButton,
            playButtonSound,
            OnPlayClicked
        );
    }

    private void OnOptionsButtonPressed()
    {
        StartButtonFeedback(
            optionsButton,
            settingsButtonSound,
            OpenOptions
        );
    }

    private void OnExitButtonPressed()
    {
        StartButtonFeedback(
            exitButton,
            exitButtonSound,
            OnExitClicked
        );
    }

    private void OnBackButtonPressed()
    {
        StartButtonFeedback(
            backButton,
            backButtonSound,
            CloseOptions
        );
    }

    private void StartButtonFeedback(
        Button button,
        AudioClip clickSound,
        Action actionAfterAnimation)
    {
        if (isUiButtonAnimating)
        {
            return;
        }

        if (button == null)
        {
            actionAfterAnimation?.Invoke();
            return;
        }

        StartCoroutine(
            AnimateButtonClick(
                button,
                clickSound,
                actionAfterAnimation
            )
        );
    }

    private IEnumerator AnimateButtonClick(
        Button button,
        AudioClip clickSound,
        Action actionAfterAnimation)
    {
        isUiButtonAnimating = true;
        PlayButtonClickSound(clickSound);

        CacheButtonScale(button);

        Transform buttonTransform = button.transform;
        Vector3 originalScale = buttonOriginalScales[button];
        Vector3 pressedScale = originalScale * buttonPressedScale;

        yield return ScaleButton(
            buttonTransform,
            buttonTransform.localScale,
            pressedScale,
            buttonShrinkDuration
        );

        yield return ScaleButton(
            buttonTransform,
            buttonTransform.localScale,
            originalScale,
            buttonRestoreDuration
        );

        buttonTransform.localScale = originalScale;
        isUiButtonAnimating = false;

        actionAfterAnimation?.Invoke();
    }

    private IEnumerator ScaleButton(
        Transform target,
        Vector3 startScale,
        Vector3 endScale,
        float duration)
    {
        float safeDuration = Mathf.Max(0.01f, duration);
        float elapsed = 0f;

        while (elapsed < safeDuration)
        {
            if (target == null)
            {
                yield break;
            }

            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsed / safeDuration
            );

            float smoothProgress =
                progress * progress * (3f - 2f * progress);

            target.localScale = Vector3.LerpUnclamped(
                startScale,
                endScale,
                smoothProgress
            );

            yield return null;
        }

        if (target != null)
        {
            target.localScale = endScale;
        }
    }

    private void PlayButtonClickSound(AudioClip clickSound)
    {
        if (uiAudioSource == null || clickSound == null)
        {
            return;
        }

        uiAudioSource.PlayOneShot(
            clickSound,
            buttonClickVolume
        );
    }

    private void PlayTypingSound()
    {
        if (uiAudioSource == null || typingSound == null)
        {
            return;
        }

        uiAudioSource.PlayOneShot(
            typingSound,
            typingSoundVolume
        );
    }

    private void SetupPlayerFields()
    {
        playerName = string.Empty;
        playerCountry = string.Empty;
        previousPlayerNameText = string.Empty;
        previousCountryText = string.Empty;

        if (playerNameInput != null)
        {
            playerNameInput.text = string.Empty;
            playerNameInput.onValueChanged.AddListener(
                HandlePlayerNameChanged
            );
        }

        if (countryInput != null)
        {
            countryInput.text = string.Empty;
            countryInput.onValueChanged.AddListener(
                HandleCountryChanged
            );
        }
    }

    private void HandlePlayerNameChanged(string value)
    {
        playerName = value;

        if (ShouldPlayTypingSound(value, previousPlayerNameText))
        {
            PlayTypingSound();
        }

        previousPlayerNameText = value;
    }

    private void HandleCountryChanged(string value)
    {
        playerCountry = value;

        if (ShouldPlayTypingSound(value, previousCountryText))
        {
            PlayTypingSound();
        }

        previousCountryText = value;
    }

    private bool ShouldPlayTypingSound(
        string currentText,
        string previousText)
    {
        currentText ??= string.Empty;
        previousText ??= string.Empty;

        return
            currentText != previousText &&
            currentText.Length >= previousText.Length &&
            currentText.Length > 0;
    }

    private void SetupOptionsPanel()
    {
        SetupSensitivitySlider();
        SetupVolumeSlider();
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

        ApplySensitivityToGameCreator(MouseSensitivity);

        if (sensitivitySlider == null)
        {
            return;
        }

        sensitivitySlider.minValue = 0.03f;
        sensitivitySlider.maxValue = 0.50f;
        sensitivitySlider.wholeNumbers = false;
        sensitivitySlider.SetValueWithoutNotify(MouseSensitivity);
        sensitivitySlider.onValueChanged.AddListener(SetMouseSensitivity);
    }

    private void SetMouseSensitivity(float value)
    {
        MouseSensitivity = Mathf.Clamp(value, 0.03f, 0.50f);

        ApplySensitivityToGameCreator(MouseSensitivity);

        PlayerPrefs.SetFloat(SensitivityKey, MouseSensitivity);
        PlayerPrefs.Save();

        MouseSensitivityChanged?.Invoke(MouseSensitivity);
    }

    private void ApplySensitivityToGameCreator(float value)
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

    private void SetupVolumeSlider()
    {
        MasterVolume = PlayerPrefs.GetFloat(
            VolumeKey,
            defaultVolume
        );

        MasterVolume = Mathf.Clamp01(MasterVolume);
        AudioListener.volume = MasterVolume;

        if (volumeSlider == null)
        {
            return;
        }

        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 1f;
        volumeSlider.wholeNumbers = false;
        volumeSlider.SetValueWithoutNotify(MasterVolume);
        volumeSlider.onValueChanged.AddListener(SetMasterVolume);
    }

    private void SetMasterVolume(float value)
    {
        MasterVolume = Mathf.Clamp01(value);
        AudioListener.volume = MasterVolume;

        PlayerPrefs.SetFloat(VolumeKey, MasterVolume);
        PlayerPrefs.Save();

        MasterVolumeChanged?.Invoke(MasterVolume);
    }

    private void SetupQualityDropdown()
    {
        if (qualityDropdown == null)
        {
            return;
        }

        qualityDropdown.ClearOptions();
        qualityDropdown.AddOptions(qualityOptions);

        string savedQuality = PlayerPrefs.GetString(
            QualityKey,
            "High"
        );

        int dropdownIndex = qualityOptions.FindIndex(
            option => option.Equals(
                savedQuality,
                StringComparison.OrdinalIgnoreCase
            )
        );

        if (dropdownIndex < 0)
        {
            dropdownIndex = 0;
        }

        qualityDropdown.SetValueWithoutNotify(dropdownIndex);
        qualityDropdown.RefreshShownValue();
        qualityDropdown.onValueChanged.AddListener(SetQuality);

        ApplyQuality(qualityOptions[dropdownIndex], false);
    }

    private void SetQuality(int dropdownIndex)
    {
        if (dropdownIndex < 0 || dropdownIndex >= qualityOptions.Count)
        {
            return;
        }

        ApplyQuality(qualityOptions[dropdownIndex], true);
    }

    private void ApplyQuality(string requestedQuality, bool save)
    {
        int qualityIndex = FindQualityIndex(requestedQuality);

        if (qualityIndex < 0)
        {
            return;
        }

        QualitySettings.SetQualityLevel(qualityIndex, true);

        if (!save)
        {
            return;
        }

        PlayerPrefs.SetString(QualityKey, requestedQuality);
        PlayerPrefs.Save();
    }

    private int FindQualityIndex(string requestedQuality)
    {
        string[] availableQualities = QualitySettings.names;

        if (availableQualities == null || availableQualities.Length == 0)
        {
            return -1;
        }

        for (int index = 0; index < availableQualities.Length; index++)
        {
            if (availableQualities[index].Equals(
                requestedQuality,
                StringComparison.OrdinalIgnoreCase
            ))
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
            default:
                return availableQualities.Length - 1;
        }
    }

    private void OnPlayClicked()
    {
        ResumeGame();

        if (introHasStartedThisSession)
        {
            SetCursorUiVisible(true);
            return;
        }

        introHasStartedThisSession = true;
        StartIntroCinematic();
    }

    private void ResumeGame()
    {
        SavePlayerInformation();

        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(optionsPanel, false);

        UnpauseGame();

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        if (!isIntroPlaying)
        {
            SetCursorUiVisible(true);
        }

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
            string.IsNullOrWhiteSpace(playerNameInput.text)
                ? "Player"
                : playerNameInput.text.Trim();

        playerCountry =
            countryInput == null ||
            string.IsNullOrWhiteSpace(countryInput.text)
                ? "Unknown"
                : countryInput.text.Trim();
    }

    private async void StartIntroCinematic()
    {
        SetCursorUiVisible(false);

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        if (introDirector == null)
        {
            Debug.LogWarning(
                "MainMenuController: Intro Director is not assigned."
            );

            SetCursorUiVisible(true);
            return;
        }

        isIntroPlaying = true;
        introCompletionStarted = false;
        showMenuAfterIntroStops = false;

        int currentVersion = ++introSequenceVersion;

        PrepareEntranceDoorForIntro();
        StartIntroFootsteps();
        LockPlayerControl();

        try
        {
            if (introCameraStartTrigger != null)
            {
                await introCameraStartTrigger.Execute(gameObject);
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }

        if (!isIntroPlaying || currentVersion != introSequenceVersion)
        {
            return;
        }

        introDirector.extrapolationMode = DirectorWrapMode.None;
        introDirector.time = 0d;
        introDirector.Evaluate();
        introDirector.Play();

        StartIntroDoorRoutine(currentVersion);
    }

    private void HandleIntroDirectorStopped(
        PlayableDirector stoppedDirector)
    {
        if (stoppedDirector != introDirector || !isIntroPlaying)
        {
            return;
        }

        CompleteIntroCinematic();
    }

    private async void CompleteIntroCinematic(bool playLockSound = true)
    {
        if (introCompletionStarted)
        {
            return;
        }

        introCompletionStarted = true;
        isIntroPlaying = false;

        ++introSequenceVersion;

        StopIntroDoorRoutine();
        StopIntroFootsteps();
        CloseEntranceDoorImmediately(playLockSound);

        try
        {
            if (introCameraEndTrigger != null)
            {
                await introCameraEndTrigger.Execute(gameObject);
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            RestorePlayerControl();

            if (showMenuAfterIntroStops)
            {
                ShowMenu();
            }
            else
            {
                SetCursorUiVisible(true);

                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;
            }

            showMenuAfterIntroStops = false;
        }
    }

    private void StopIntroCinematic(bool openMenuAfterStop)
    {
        if (!isIntroPlaying)
        {
            return;
        }

        showMenuAfterIntroStops = openMenuAfterStop;
        ++introSequenceVersion;

        StopIntroDoorRoutine();
        StopIntroFootsteps();
        CloseEntranceDoorImmediately(true);

        if (introDirector != null)
        {
            introDirector.Stop();
        }

        CompleteIntroCinematic();
    }

    private void StartIntroFootsteps()
    {
        if (introFootstepAudioSource == null ||
            introFootstepSound == null)
        {
            return;
        }

        introFootstepAudioSource.Stop();
        introFootstepAudioSource.clip = introFootstepSound;
        introFootstepAudioSource.loop = true;
        introFootstepAudioSource.volume = introFootstepVolume;
        introFootstepAudioSource.Play();
    }

    private void StopIntroFootsteps()
    {
        if (introFootstepAudioSource == null)
        {
            return;
        }

        introFootstepAudioSource.Stop();
        introFootstepAudioSource.loop = false;
    }

    private void PrepareEntranceDoorForIntro()
    {
        doorLockedSoundPlayed = false;
        StopIntroDoorRoutine();

        if (entranceDoor == null)
        {
            return;
        }

        Vector3 euler = entranceDoor.localEulerAngles;
        euler.y = doorOpenRotationY;
        entranceDoor.localEulerAngles = euler;
    }

    private void StartIntroDoorRoutine(int sequenceVersion)
    {
        StopIntroDoorRoutine();

        if (entranceDoor == null)
        {
            return;
        }

        introDoorRoutine = StartCoroutine(
            CloseEntranceDoorNearIntroEnd(sequenceVersion)
        );
    }

    private IEnumerator CloseEntranceDoorNearIntroEnd(
        int sequenceVersion)
    {
        float introDuration = GetIntroDurationSeconds();

        float requiredLeadTime = Mathf.Max(
            doorCloseLeadTime,
            doorCloseDuration
        );

        float waitTime = Mathf.Max(
            0f,
            introDuration - requiredLeadTime
        );

        if (waitTime > 0f)
        {
            yield return new WaitForSeconds(waitTime);
        }

        if (!isIntroPlaying ||
            sequenceVersion != introSequenceVersion)
        {
            introDoorRoutine = null;
            yield break;
        }

        Quaternion startRotation = entranceDoor.localRotation;

        Vector3 targetEuler = entranceDoor.localEulerAngles;
        targetEuler.y = doorClosedRotationY;

        Quaternion targetRotation = Quaternion.Euler(targetEuler);

        float duration = Mathf.Max(0.05f, doorCloseDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (!isIntroPlaying ||
                sequenceVersion != introSequenceVersion)
            {
                introDoorRoutine = null;
                yield break;
            }

            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsed / duration
            );

            float smoothProgress =
                progress * progress * (3f - 2f * progress);

            entranceDoor.localRotation = Quaternion.Slerp(
                startRotation,
                targetRotation,
                smoothProgress
            );

            yield return null;
        }

        entranceDoor.localRotation = targetRotation;
        PlayDoorLockedSound();

        introDoorRoutine = null;
    }

    private float GetIntroDurationSeconds()
    {
        if (introDirector == null)
        {
            return doorCloseLeadTime;
        }

        double duration = introDirector.duration;

        if (double.IsNaN(duration) ||
            double.IsInfinity(duration) ||
            duration <= 0d)
        {
            return doorCloseLeadTime;
        }

        return (float)duration;
    }

    private void CloseEntranceDoorImmediately(
        bool playLockedSound)
    {
        if (entranceDoor == null)
        {
            return;
        }

        Vector3 euler = entranceDoor.localEulerAngles;
        euler.y = doorClosedRotationY;
        entranceDoor.localEulerAngles = euler;

        if (playLockedSound)
        {
            PlayDoorLockedSound();
        }
    }

    private void PlayDoorLockedSound()
    {
        if (doorLockedSoundPlayed)
        {
            return;
        }

        doorLockedSoundPlayed = true;

        if (doorAudioSource == null ||
            doorLockedSound == null)
        {
            return;
        }

        doorAudioSource.PlayOneShot(
            doorLockedSound,
            doorLockedSoundVolume
        );
    }

    private void StopIntroDoorRoutine()
    {
        if (introDoorRoutine == null)
        {
            return;
        }

        StopCoroutine(introDoorRoutine);
        introDoorRoutine = null;
    }

    private void HandleLockedDoorInteraction()
    {
        if (!CanUseLockedDoorInteraction())
        {
            return;
        }

        if (CardboardEscapeController.InteractConsumed || !Input.GetKeyDown(KeyCode.E))
        {
            return;
        }

        Ray ray = new Ray(
            doorInteractionRayOrigin.position,
            doorInteractionRayOrigin.forward
        );

        RaycastHit[] hits = Physics.RaycastAll(
            ray,
            lockedDoorInteractionDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide
        );

        foreach (RaycastHit hit in hits)
        {
            if (!IsLockedDoorHandle(hit.collider.gameObject))
            {
                continue;
            }

            PlayLockedDoorInteractionSound();
            return;
        }
    }

    private bool CanUseLockedDoorInteraction()
    {
        if (!isGameStarted || isIntroPlaying)
        {
            return false;
        }

        if (doorInteractionRayOrigin == null)
        {
            return false;
        }

        if (mainMenuPanel != null && mainMenuPanel.activeSelf)
        {
            return false;
        }

        if (optionsPanel != null && optionsPanel.activeSelf)
        {
            return false;
        }

        return
            entranceDoorHandle != null ||
            exitDoorHandle != null;
    }

    private bool IsLockedDoorHandle(GameObject hitObject)
    {
        return
            IsObjectOrChildOf(hitObject, entranceDoorHandle) ||
            IsObjectOrChildOf(hitObject, exitDoorHandle);
    }

    private bool IsObjectOrChildOf(
        GameObject hitObject,
        GameObject assignedObject)
    {
        if (hitObject == null || assignedObject == null)
        {
            return false;
        }

        return
            hitObject == assignedObject ||
            hitObject.transform.IsChildOf(
                assignedObject.transform
            );
    }

    internal void PlayLockedDoorInteractionSound()
    {
        if (lockedDoorInteractionAudioSource == null ||
            lockedDoorInteractionSound == null)
        {
            return;
        }

        lockedDoorInteractionAudioSource.PlayOneShot(
            lockedDoorInteractionSound,
            lockedDoorInteractionVolume
        );
    }

    private void LockPlayerControl()
    {
        if (playerCharacter == null)
        {
            Debug.LogWarning(
                "MainMenuController: Player Character is not assigned."
            );

            return;
        }

        previousPlayerControllableState =
            playerCharacter.Player.IsControllable;

        playerCharacter.Player.IsControllable = false;
        playerControlWasChanged = true;
    }

    private void RestorePlayerControl()
    {
        if (playerCharacter == null || !playerControlWasChanged)
        {
            return;
        }

        playerCharacter.Player.IsControllable =
            previousPlayerControllableState;

        playerControlWasChanged = false;
    }

    private void OpenOptions()
    {
        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(optionsPanel, true);
        SetCursorUiVisible(false);

        if (sensitivitySlider != null)
        {
            sensitivitySlider.SetValueWithoutNotify(MouseSensitivity);
        }

        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(MasterVolume);
        }

        PauseGame();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void CloseOptions()
    {
        SetPanelActive(optionsPanel, false);
        SetPanelActive(mainMenuPanel, true);
        SetCursorUiVisible(false);

        PauseGame();

        PlayerPrefs.Save();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void ShowMenu()
    {
        SetPanelActive(optionsPanel, false);
        SetPanelActive(mainMenuPanel, true);
        SetCursorUiVisible(false);

        PauseGame();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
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

    private void SetCursorUiVisible(bool visible)
    {
        if (cursorUiObject != null)
        {
            cursorUiObject.SetActive(visible);
        }
    }

    private void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null)
        {
            panel.SetActive(active);
        }
    }

    private void OnExitClicked()
    {
        PlayerPrefs.Save();
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void RestoreButtonScales()
    {
        foreach (KeyValuePair<Button, Vector3> entry in buttonOriginalScales)
        {
            if (entry.Key != null)
            {
                entry.Key.transform.localScale = entry.Value;
            }
        }

        isUiButtonAnimating = false;
    }

    private void OnDisable()
    {
        RestoreButtonScales();

        if (introDirector != null)
        {
            introDirector.stopped -= HandleIntroDirectorStopped;
        }

        StopIntroDoorRoutine();
        StopIntroFootsteps();

        if (isIntroPlaying)
        {
            isIntroPlaying = false;
            introCompletionStarted = true;
            ++introSequenceVersion;

            CloseEntranceDoorImmediately(false);
            RestorePlayerControl();
        }
    }

    private void OnDestroy()
    {
        if (playButton != null)
        {
            playButton.onClick.RemoveListener(OnPlayButtonPressed);
        }

        if (optionsButton != null)
        {
            optionsButton.onClick.RemoveListener(OnOptionsButtonPressed);
        }

        if (exitButton != null)
        {
            exitButton.onClick.RemoveListener(OnExitButtonPressed);
        }

        if (backButton != null)
        {
            backButton.onClick.RemoveListener(OnBackButtonPressed);
        }

        if (playerNameInput != null)
        {
            playerNameInput.onValueChanged.RemoveListener(
                HandlePlayerNameChanged
            );
        }

        if (countryInput != null)
        {
            countryInput.onValueChanged.RemoveListener(
                HandleCountryChanged
            );
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.onValueChanged.RemoveListener(
                SetMouseSensitivity
            );
        }

        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.RemoveListener(SetMasterVolume);
        }

        if (qualityDropdown != null)
        {
            qualityDropdown.onValueChanged.RemoveListener(SetQuality);
        }

        StopIntroDoorRoutine();
        StopIntroFootsteps();
        RestorePlayerControl();

        AudioListener.pause = false;
    }
}