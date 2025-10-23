// DroneLaser.cs
using UnityEngine;

public class DroneLaser : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public LineRenderer laserLine;
    public Transform firePoint;

    [Header("Settings")]
    public float fireInterval = 1f;
    public float laserDuration = 0.1f;
    public bool invertForward = false;
    public float damage = 10f;

    [Header("Health (hits)")]
    public int maxHits = 10;                  // تعداد گلوله لازم برای دیستروی
    private int currentHits = 0;

    [Header("Effects & Audio")]
    public GameObject hitEffectPrefab;
    public AudioSource laserAudio;

    [Header("Destroy Effect (assign smoke prefab)")]
    public GameObject destroyEffectPrefab;   // این را تو اساین می‌کنی (اسموک)

    private float fireTimer;
    private float fixedY;

    void Start()
    {
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player")?.transform;

        if (laserLine != null)
            laserLine.enabled = false;

        if (player != null)
            fixedY = transform.position.y;

        currentHits = 0;
    }

    void Update()
    {
        if (player == null) return;

        Vector3 targetPos = new Vector3(player.position.x, fixedY, player.position.z);
        Vector3 direction = targetPos - transform.position;
        if (invertForward) direction = -direction;

        Quaternion targetRot = Quaternion.LookRotation(direction, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 5f);

        fireTimer += Time.deltaTime;
        if (fireTimer >= fireInterval)
        {
            fireTimer = 0f;
            ShootLaser();
        }
    }

    void ShootLaser()
    {
        if (laserLine == null || firePoint == null || player == null) return;

        if (laserAudio != null)
            laserAudio.Play();

        laserLine.enabled = true;
        laserLine.SetPosition(0, firePoint.position);
        laserLine.SetPosition(1, player.position);

        if (Physics.Raycast(firePoint.position, (player.position - firePoint.position).normalized, out RaycastHit hit))
        {
            laserLine.SetPosition(1, hit.point);

            PlayerHealth playerHealth = hit.collider.GetComponent<PlayerHealth>();
            if (playerHealth != null)
                playerHealth.TakeDamage(damage);

            if (hitEffectPrefab != null)
                Instantiate(hitEffectPrefab, hit.point, Quaternion.identity);
        }

        Invoke(nameof(DisableLaser), laserDuration);
    }

    void DisableLaser()
    {
        if (laserLine != null)
            laserLine.enabled = false;
    }

    // تابعی برای دریافت آسیب (از اسلحه)
    public void TakeDamage(int amount)
    {
        currentHits += amount;
        if (currentHits >= maxHits)
        {
            Die();
        }
    }

    void Die()
    {
        if (destroyEffectPrefab != null)
            Instantiate(destroyEffectPrefab, transform.position, Quaternion.identity);

        Destroy(gameObject);
    }
}
