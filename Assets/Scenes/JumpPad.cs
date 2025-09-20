using UnityEngine;

public class JumpPad : MonoBehaviour
{
    public float jumpForce = 10f; // نیروی پرتاب به بالا

    private void OnCollisionEnter(Collision collision)
    {
        // بررسی کنیم آیا به پلیر خورده؟
        if (collision.gameObject.CompareTag("Player"))
        {
            Rigidbody rb = collision.gameObject.GetComponent<Rigidbody>();
            if (rb != null)
            {
                // سرعت عمودی رو صفر کنیم که پرش ثابت باشه
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                // پرتاب به بالا
                rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            }
        }
    }
}
