// ControlShotgun.cs
using UnityEngine;

public class ControlShotgun : MonoBehaviour
{
    public Animator animator;
    public AudioSource audioSource;
    public AudioClip shootSound;
    public AudioClip reloadSound;
    public Transform firePoint;               // نوک لوله
    public float shootRange = 50f;
    public GameObject hitEffectPrefab;        // افکت برخورد (توسط تو اساین میشه)
    public int damagePerShot = 1;             // میزان آسیب هر تیر

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            animator.SetTrigger("IsShoot");
            Shoot();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            animator.SetTrigger("IsReload");
            if (audioSource && reloadSound)
                audioSource.PlayOneShot(reloadSound);
        }
    }

    void Shoot()
    {
        if (audioSource && shootSound)
            audioSource.PlayOneShot(shootSound);

        RaycastHit hit;
        if (Physics.Raycast(firePoint.position, firePoint.forward, out hit, shootRange))
        {
            if (hitEffectPrefab)
                Instantiate(hitEffectPrefab, hit.point, Quaternion.LookRotation(hit.normal));

            var playerHealth = hit.collider.GetComponent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damagePerShot);
            }

            // اگر به پهپاد برخورد شد، به آن آسیب بزن
            var drone = hit.collider.GetComponent<DroneLaser>();
            if (drone != null)
            {
                drone.TakeDamage(damagePerShot);
            }
        }
    }
}
