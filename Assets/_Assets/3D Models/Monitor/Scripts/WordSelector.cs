using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class WordSelector : MonoBehaviour
{
    public static WordSelector Instance;

    private List<TextMeshProUGUI> selectedLetters = new List<TextMeshProUGUI>();
    private List<LetterClick> selectedLetterClicks = new List<LetterClick>();

    public bool IsSelecting { get; private set; }
    public string[] validWords;

    void Awake()
    {
        Instance = this;
        Debug.Log("[WordSelector] Instance created");
    }

    public void StartSelection()
    {
        IsSelecting = true;
        selectedLetters.Clear();
        selectedLetterClicks.Clear();
        Debug.Log("[WordSelector] >>> Start Selection <<<");
    }

    public void AddLetter(TextMeshProUGUI letter, LetterClick letterClick)
    {
        selectedLetters.Add(letter);
        selectedLetterClicks.Add(letterClick);
        letterClick.Highlight();
        Debug.Log($"[WordSelector] Added letter: {letter.text}");
    }

    public void EndSelection()
    {
        IsSelecting = false;

        string formedWord = "";
        foreach (var l in selectedLetters)
            formedWord += l.text;

        Debug.Log($"[WordSelector] >>> End Selection. Word formed: {formedWord}");

        bool found = false;
        foreach (var word in validWords)
        {
            if (formedWord == word)
            {
                Debug.Log($"[WordSelector] ✅ Word Found: {word}");
                found = true;
            }
        }

        if (!found)
        {
            Debug.Log("[WordSelector] ❌ Word not found, resetting letters");
            foreach (var lc in selectedLetterClicks)
                lc.ResetSelection();
        }
    }
}
