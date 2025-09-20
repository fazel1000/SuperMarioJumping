using UnityEngine;

public class RespawnOnFall : MonoBehaviour
{
    public float fallThreshold = -10f; // ارتفاعی که اگر کمتر شد ری‌اسپاون کنه
    private Vector3 startPosition;

    private void Start()
    {
        // ذخیره کردن پوزیشن اولیه کاراکتر
        startPosition = transform.position;
    }

    private void Update()
    {
        if (transform.position.y < fallThreshold)
        {
            Respawn();
        }
    }

    void Respawn()
    {
        transform.position = startPosition;
        
        // اگر Rigidbody داشت، سرعت رو صفر کن
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
}
