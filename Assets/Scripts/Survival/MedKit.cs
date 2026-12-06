using UnityEngine;

[RequireComponent(typeof(Collider))]
public class MedKit : MonoBehaviour
{
    [SerializeField] private float healAmount = 35f;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private float rotationSpeed = 60f;
    [SerializeField] private AudioClip pickupSound;

    private bool used;

    private void Update()
    {
        if (visualRoot != null)
            visualRoot.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other) => TryPickUp(other);

    private void OnTriggerStay(Collider other) => TryPickUp(other);

    private void TryPickUp(Collider other)
    {
        // Ignore the player's large interaction sphere.
        if (used || other.isTrigger)
            return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();

        // Heal() returns false at full health, so the kit stays for later.
        if (health == null || !health.Heal(healAmount))
            return;

        used = true;

        if (pickupSound != null && GameManager.Instance != null)
            GameManager.Instance.PlayPickupSound(pickupSound);

        Destroy(gameObject);
    }
}
