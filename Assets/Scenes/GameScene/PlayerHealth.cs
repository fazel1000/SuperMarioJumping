using UnityEngine;
using UnityEngine.UI;
using GameCreator.Runtime.Characters;

public class PlayerHealth : MonoBehaviour
{
    public float maxHealth = 100f;
    public Slider healthSlider;

    private float currentHealth;

    private void Start()
    {
        currentHealth = maxHealth;
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);

        if (healthSlider != null)
            healthSlider.value = currentHealth;

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        Debug.Log("Player Died!");
        // می‌تونی ریستارت، انیمیشن مردن یا Load Level بذاری
    }
}
