using TMPro;
using UnityEngine;
using Assets._Scripts.FFF.InGame.TapAwayPuzzle.Managers; // ✅ مسیر درست

public class UI_ForcedRemoveCounter : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI counterText;

    private void OnEnable()
    {
        Manager_TapAway.OnForcedRemoveCountChanged += UpdateCounter;
    }

    private void OnDisable()
    {
        Manager_TapAway.OnForcedRemoveCountChanged -= UpdateCounter;
    }

    private void Start()
    {
        UpdateCounter(Manager_TapAway.ForcedRemovesLeft);
    }

    private void UpdateCounter(int left)
    {
        if (counterText != null)
            counterText.text = $"Free Removes: {left}";
    }
}
