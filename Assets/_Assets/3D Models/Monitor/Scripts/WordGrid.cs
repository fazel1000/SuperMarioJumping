using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class WordGrid : MonoBehaviour
{
    [Header("تنظیمات جدول")]
    public GameObject letterPrefab;   // Prefab حرف (TMP)
    public int rows = 10;
    public int cols = 10;

    [Header("لیست کلمات معروف")]
    public string[] commonWords = { "CAT", "DOG", "BIRD", "TREE", "BOOK", "GAME", "FISH", "LOVE", "HOME", "KING" };

    private List<string> chosenWords = new List<string>();

    void Start()
    {
        // انتخاب ۵ کلمه‌ی تصادفی
        chosenWords.Clear();
        List<int> usedIndexes = new List<int>();
        while (chosenWords.Count < 5)
        {
            int idx = Random.Range(0, commonWords.Length);
            if (!usedIndexes.Contains(idx))
            {
                usedIndexes.Add(idx);
                chosenWords.Add(commonWords[idx]);
            }
        }

        // ثبت کلمات در WordSelector
        WordSelector.Instance.validWords = chosenWords.ToArray();

        // نمایش در UI پایین صفحه
        WordListUI.Instance.ShowWords(chosenWords);

        // پر کردن جدول با حروف تصادفی
        for (int i = 0; i < rows * cols; i++)
        {
            char randomLetter = (char)Random.Range(65, 91); // A-Z
            var go = Instantiate(letterPrefab, transform);
            go.GetComponentInChildren<TextMeshProUGUI>().text = randomLetter.ToString();
        }

        // جایگذاری کلمات انتخاب‌شده
        PlaceWords();
    }

    void PlaceWords()
    {
        int startRow = 0;

        foreach (var word in chosenWords)
        {
            if (startRow >= rows) break;

            for (int i = 0; i < word.Length && i < cols; i++)
            {
                int index = startRow * cols + i;
                Transform cell = transform.GetChild(index);
                cell.GetComponentInChildren<TextMeshProUGUI>().text = word[i].ToString();
            }
            startRow++;
        }
    }
}
