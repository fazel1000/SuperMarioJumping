using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class WordListUI : MonoBehaviour
{
    public static WordListUI Instance;

    public TextMeshProUGUI wordListText;

    void Awake()
    {
        Instance = this;
    }

    public void ShowWords(List<string> words)
    {
        wordListText.text = "Find these words:\n";
        foreach (var w in words)
        {
            wordListText.text += w + "   ";
        }
    }
}
