using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class CardGameManager : MonoBehaviour
{
    [Header("Audio")]
    public AudioClip MatchAudioClip;
    public AudioClip NotMatchAudioClip;
    public AudioSource AudioMusic;

    [Header("Cards Settings")]
    [SerializeField] private float flipDuration = 0.3f;
    [SerializeField] private float waitBeforeFlipBack = 1f;
    [SerializeField] private string[] validTags =
        { "1","2","3","4","5","6","7","8","9","10","11","12","13","14","15","16" };

    [Header("End Game Cube")]
    public GameObject rewardCube;
    [SerializeField] private float rewardRotationDuration = 1f;

    [Header("Timer UI")]
    public TMP_Text timerText;
    private float timer = 0f;
    private bool timerRunning = false;

    [Header("Leaderboard Reference")]
    public LeaderboardManager leaderboardManager;

    private GameObject firstCard = null;
    private GameObject secondCard = null;
    private bool canClick = true;
    private bool gameOver = false;

    private List<GameObject> allCards = new List<GameObject>();
    private List<Vector3> originalPositions = new List<Vector3>();

    void Start()
    {
        GameObject[] cards = GameObject.FindObjectsOfType<GameObject>();
        foreach (GameObject c in cards)
        {
            if (IsValidTag(c.tag) && c.GetComponent<CardBehaviour>())
            {
                allCards.Add(c);
                originalPositions.Add(c.transform.position);
            }
        }

        ShuffleCardPositions();

        if (timerText != null)
            timerText.gameObject.SetActive(false);

        // بررسی اینکه آیا onion از قبل قرار گرفته است یا نه
        if (PickupAndPlaceWithEffect.OnionPlaced)
        {
            canClick = true;
        }
        else
        {
            // تا زمانی که onion قرار نگرفته، کلیک غیرفعال باشد
            canClick = false;
            // مشترک شدن در رویداد برای فعال شدن بازی وقتی onion قرار گرفت
            PickupAndPlaceWithEffect.OnOnionPlaced += OnOnionPlacedHandler;
            Debug.Log("Waiting for onion to be placed before allowing card clicks.");
        }
    }

    void OnDestroy()
    {
        // لغو اشتراک از رویداد در صورت نابود شدن این شیء
        PickupAndPlaceWithEffect.OnOnionPlaced -= OnOnionPlacedHandler;
    }

    private void OnOnionPlacedHandler()
    {
        canClick = true;
        Debug.Log("CardGameManager: Onion placed - enabling clicks.");
    }

    void Update()
    {
        if (!canClick || gameOver) return;

        if (timerRunning)
        {
            timer += Time.deltaTime;
            UpdateTimerUI();
        }

        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                GameObject clickedCard = hit.collider.gameObject;

                if (!IsValidTag(clickedCard.tag)) return;
                if (clickedCard == firstCard || clickedCard == secondCard) return;

                CardBehaviour card = clickedCard.GetComponent<CardBehaviour>();
                if (card == null || card.isFlipped) return;

                if (!timerRunning)
                {
                    timerRunning = true;
                    if (timerText != null)
                        timerText.gameObject.SetActive(true);
                }

                StartCoroutine(card.Flip(true));

                if (firstCard == null)
                    firstCard = clickedCard;
                else if (secondCard == null)
                {
                    secondCard = clickedCard;
                    canClick = false;
                    StartCoroutine(CheckMatch());
                }
            }
        }
    }

    private IEnumerator CheckMatch()
    {
        yield return new WaitForSeconds(flipDuration);

        CardBehaviour card1 = firstCard.GetComponent<CardBehaviour>();
        CardBehaviour card2 = secondCard.GetComponent<CardBehaviour>();

        if (firstCard.tag == secondCard.tag)
        {
            AudioMusic.PlayOneShot(MatchAudioClip);
            card1.Lock();
            card2.Lock();
        }
        else
        {
            yield return new WaitForSeconds(waitBeforeFlipBack);
            AudioMusic.PlayOneShot(NotMatchAudioClip);
            StartCoroutine(card1.Flip(false));
            StartCoroutine(card2.Flip(false));
        }

        firstCard = null;
        secondCard = null;
        canClick = true;

        if (CheckAllMatched())
        {
            timerRunning = false;
            yield return new WaitForSeconds(1f);
            StartCoroutine(SpinRewardCube());
            gameOver = true;

            if (timerText != null)
                timerText.gameObject.SetActive(false);

            if (leaderboardManager != null &&
                !string.IsNullOrEmpty(MainMenuController.playerName) &&
                !string.IsNullOrEmpty(MainMenuController.playerCountry))
            {
                leaderboardManager.SubmitScore(MainMenuController.playerName, MainMenuController.playerCountry, timer);
            }
        }
    }

    private bool CheckAllMatched()
    {
        foreach (GameObject card in allCards)
        {
            if (!card.GetComponent<CardBehaviour>().isFlipped)
                return false;
        }
        return true;
    }

    private bool IsValidTag(string tag)
    {
        foreach (string t in validTags)
            if (tag == t) return true;
        return false;
    }

    private IEnumerator SpinRewardCube()
    {
        if (rewardCube == null) yield break;

        Quaternion startRot = rewardCube.transform.rotation;
        Quaternion endRot = startRot * Quaternion.Euler(0, 180f, 0);

        float t = 0f;
        while (t < rewardRotationDuration)
        {
            rewardCube.transform.rotation = Quaternion.Slerp(startRot, endRot, t / rewardRotationDuration);
            t += Time.deltaTime;
            yield return null;
        }
        rewardCube.transform.rotation = endRot;
    }

    private void ShuffleCardPositions()
    {
        List<Vector3> positions = new List<Vector3>(originalPositions);
        foreach (GameObject card in allCards)
        {
            int rand = Random.Range(0, positions.Count);
            card.transform.position = positions[rand];
            positions.RemoveAt(rand);
        }
    }

    private void UpdateTimerUI()
    {
        if (timerText != null)
        {
            int minutes = Mathf.FloorToInt(timer / 60f);
            int seconds = Mathf.FloorToInt(timer % 60f);
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }
}