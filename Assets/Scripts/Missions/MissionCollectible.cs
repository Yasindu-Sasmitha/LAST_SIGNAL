
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class MissionCollectible : MonoBehaviour
{
    [Header("Mission Configuration")]
    [SerializeField] private string objectiveId =
        "collect_radio_components";

    [SerializeField] private string itemId;

    [SerializeField] private string displayName;

    [Header("Visual Animation")]
    [SerializeField] private Transform visualRoot;

    [SerializeField] private float rotationSpeed = 55f;

    [SerializeField] private float bobHeight = 0.05f;

    [SerializeField] private float bobSpeed = 1.5f;

    [Header("Audio")]
    [SerializeField] private AudioClip pickupSound;

    // Read by the minimap.
    public string ObjectiveId => objectiveId;

    private Vector3 initialLocalPosition;
    private bool collected;

    private void Awake()
    {
        if (visualRoot == null)
        {
            visualRoot = transform;
        }

        Collider itemCollider = GetComponent<Collider>();

        if (!itemCollider.isTrigger)
        {
            Debug.LogWarning(
                name + ": Enable Is Trigger on its Collider."
            );
        }

        if (string.IsNullOrWhiteSpace(itemId))
        {
            Debug.LogError(
                name + ": Item ID has not been configured."
            );
        }
    }

    private void Start()
    {
        initialLocalPosition = visualRoot.localPosition;
    }

    private void Update()
    {
        if (collected)
            return;

        // Rotate the visible model.
        visualRoot.Rotate(
            Vector3.up,
            rotationSpeed * Time.deltaTime,
            Space.Self
        );

        // Gently float up and down.
        float bobOffset =
            Mathf.Sin(Time.time * bobSpeed) * bobHeight;

        visualRoot.localPosition =
            initialLocalPosition +
            Vector3.up * bobOffset;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected)
            return;

        // Identify the player, including child colliders.
        bool isPlayer =
            other.GetComponentInParent<PlayerController>() != null ||
            other.CompareTag("Player") ||
            HasPlayerTagInParents(other.transform);

        if (!isPlayer)
            return;

        if (MissionManager.Instance == null)
        {
            Debug.LogError("MissionManager was not found!");
            return;
        }

        bool success =
            MissionManager.Instance.TryCollectItem(
                objectiveId,
                itemId,
                displayName
            );

        // Do not remove objects belonging to locked objectives.
        if (!success)
            return;

        collected = true;

        // Reuse the existing GameManager audio system.
        if (pickupSound != null && GameManager.Instance != null)
        {
            GameManager.Instance.PlayPickupSound(pickupSound);
        }

        Debug.Log("Component collected: " + displayName);

        Destroy(gameObject);
    }

    private bool HasPlayerTagInParents(Transform current)
    {
        while (current != null)
        {
            if (current.CompareTag("Player"))
                return true;

            current = current.parent;
        }

        return false;
    }
}
