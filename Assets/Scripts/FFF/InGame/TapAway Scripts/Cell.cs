using UnityEngine;

public class Cell : MonoBehaviour
{
    public Vector3 exitDirection;  // جهت خروج سلول

    void Start()
    {
        // فقط برای تست
        Debug.Log($"Cell at {transform.position} has exit direction {exitDirection}");
    }
}
