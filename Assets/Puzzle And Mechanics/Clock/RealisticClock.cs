using UnityEngine;
using System;

public class RealisticClock : MonoBehaviour
{
    [Header("Assign Clock Hands")]
    public Transform hourHand;
    public Transform minuteHand;
    public Transform secondHand;

    void Update()
    {
        DateTime now = DateTime.Now;

        float hours = now.Hour % 12;
        float minutes = now.Minute;
        float seconds = now.Second;
        float milliseconds = now.Millisecond;

        // زاویه‌ها برای چرخش ساعتگرد
        float secondAngle = (seconds + milliseconds / 1000f) * 6f;          // 360/60 = 6
        float minuteAngle = (minutes + seconds / 60f + milliseconds / 60000f) * 6f;
        float hourAngle = (hours + minutes / 60f + seconds / 3600f) * 30f;  // 360/12 = 30

        // اعمال چرخش ساعتگرد حول محور Z
        if(hourHand != null)
            hourHand.localRotation = Quaternion.Euler(0f, 0f, hourAngle);

        if(minuteHand != null)
            minuteHand.localRotation = Quaternion.Euler(0f, 0f, minuteAngle);

        if(secondHand != null)
            secondHand.localRotation = Quaternion.Euler(0f, 0f, secondAngle);
    }
}
