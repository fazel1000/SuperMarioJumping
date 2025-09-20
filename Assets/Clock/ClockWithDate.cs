using UnityEngine;
using TMPro; // اگر از TextMeshPro استفاده می‌کنید

public class ClockWithDate : MonoBehaviour
{
    [Header("Clock Hands")]
    public Transform hourHand;
    public Transform minuteHand;
    public Transform secondHand;

    [Header("Date Display")]
    public TMP_Text dateText; // TextMeshPro
    // public Text dateText;  // اگر از UI Text معمولی استفاده می‌کنید

    void Update()
    {
        System.DateTime now = System.DateTime.Now; // تاریخ و زمان دقیق سیستم

        // حرکت عقربه‌ها
        float hours = now.Hour % 12;
        float minutes = now.Minute;
        float seconds = now.Second;
        float milliseconds = now.Millisecond;

        float secondAngle = (seconds + milliseconds / 1000f) * 6f;
        float minuteAngle = (minutes + seconds / 60f + milliseconds / 60000f) * 6f;
        float hourAngle = (hours + minutes / 60f + seconds / 3600f) * 30f;

        if(hourHand != null)
            hourHand.localRotation = Quaternion.Euler(0f, 0f, hourAngle);

        if(minuteHand != null)
            minuteHand.localRotation = Quaternion.Euler(0f, 0f, minuteAngle);

        if(secondHand != null)
            secondHand.localRotation = Quaternion.Euler(0f, 0f, secondAngle);

        // نمایش تاریخ دقیق سیستم
        if(dateText != null)
        {
            dateText.text = now.ToString("yyyy/MM/dd"); // سال/ماه/روز دقیق سیستم
        }
    }
}

