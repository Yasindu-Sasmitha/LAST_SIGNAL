using UnityEngine;

// Fire, electric wires, poison plants, sharp wreckage.
[RequireComponent(typeof(Collider))]
public class DamageZone : MonoBehaviour
{
    [SerializeField] private float damagePerSecond = 15f;

    [Tooltip("Optional: the zone turns off after this objective, e.g. restore_power.")]
    [SerializeField] private string disableAfterObjective;

    private void Start()
    {
        if (MissionManager.Instance != null)
            MissionManager.Instance.ObjectiveCompleted += OnObjectiveCompleted;
    }

    private void OnDestroy()
    {
        if (MissionManager.Instance != null)
            MissionManager.Instance.ObjectiveCompleted -= OnObjectiveCompleted;
    }

    private void OnObjectiveCompleted(string id)
    {
        if (!string.IsNullOrWhiteSpace(disableAfterObjective) && id == disableAfterObjective)
            gameObject.SetActive(false);
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.isTrigger)
            return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();

        if (health != null)
            health.TakeDamage(damagePerSecond * Time.fixedDeltaTime);
    }
}
