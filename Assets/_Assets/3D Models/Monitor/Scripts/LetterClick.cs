using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;

public class LetterClick : MonoBehaviour,
    IPointerDownHandler, IPointerEnterHandler, IPointerUpHandler
{
    private TextMeshProUGUI letterText;
    private bool isSelected = false;

    void Start()
    {
        letterText = GetComponentInChildren<TextMeshProUGUI>();
        if (letterText == null)
            Debug.LogError($"[LetterClick] ❌ TextMeshProUGUI not found on {gameObject.name}");
        else
            Debug.Log($"[LetterClick] ✅ Found TMP on {gameObject.name}");
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        Debug.Log($"[LetterClick] OnPointerDown on {gameObject.name}");
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            WordSelector.Instance.StartSelection();
            AddToSelection();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (WordSelector.Instance.IsSelecting)
        {
            Debug.Log($"[LetterClick] OnPointerEnter on {gameObject.name}");
            AddToSelection();
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Debug.Log($"[LetterClick] OnPointerUp on {gameObject.name}");
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            WordSelector.Instance.EndSelection();
        }
    }

    private void AddToSelection()
    {
        if (!isSelected)
        {
            isSelected = true;
            Debug.Log($"[LetterClick] Adding {letterText.text} from {gameObject.name}");
            WordSelector.Instance.AddLetter(letterText, this);
        }
        else
        {
            Debug.Log($"[LetterClick] {letterText.text} already selected");
        }
    }

    public void ResetSelection()
    {
        isSelected = false;
        if (letterText != null)
        {
            letterText.color = Color.white;
            Debug.Log($"[LetterClick] Reset color on {letterText.text}");
        }
    }

    public void Highlight()
    {
        if (letterText != null)
        {
            letterText.color = Color.yellow;
            Debug.Log($"[LetterClick] Highlight {letterText.text}");
        }
    }
}
