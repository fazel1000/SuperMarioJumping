using TMPro;
using UnityEngine;
using Assets._Scripts.FFF.InGame.TapAwayPuzzle.Managers;

public class UI_ForcedRemoveCounter : MonoBehaviour
{
    [Header("Counter Text")]
    [SerializeField]
    private TextMeshProUGUI counterText;

    [Header("Mistake Fix Sound")]
    [SerializeField]
    private AudioSource audioSource;

    [SerializeField]
    private AudioClip mistakeUsedSound;

    [Range(0f, 1f)]
    [SerializeField]
    private float soundVolume = 1f;

    private int previousLeft = -1;

    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    private void OnEnable()
    {
        Manager_TapAway.OnForcedRemoveCountChanged +=
            UpdateCounter;
    }

    private void OnDisable()
    {
        Manager_TapAway.OnForcedRemoveCountChanged -=
            UpdateCounter;
    }

    private void Start()
    {
        previousLeft =
            Manager_TapAway.ForcedRemovesLeft;

        UpdateText(previousLeft);
    }

    private void UpdateCounter(int left)
    {
        bool mistakeWasUsed =
            previousLeft >= 0 &&
            left < previousLeft;

        if (mistakeWasUsed)
        {
            PlayMistakeSound();
        }

        previousLeft = left;

        UpdateText(left);
    }

    private void UpdateText(int left)
    {
        if (counterText == null)
        {
            return;
        }

        counterText.text =
            $"Mistake Fixes Left: {left}";
    }

    private void PlayMistakeSound()
    {
        if (
            audioSource == null ||
            mistakeUsedSound == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            mistakeUsedSound,
            soundVolume
        );
    }
}