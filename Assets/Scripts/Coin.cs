
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Coin : MonoBehaviour
{
    [Header("Coin Settings")]
    [SerializeField] private int coinValue = 1;

    [Header("Animation Settings")]
    [SerializeField] private float rotationSpeed = 120f;
    [SerializeField] private float bobHeight = 0.08f;
    [SerializeField] private float bobSpeed = 2f;

    private Vector3 startPosition;
    private bool collected = false;

    private void Start()
    {
        startPosition = transform.position;
    }

    private void Update()
    {
        // Rotate the coin.
        transform.Rotate(
            Vector3.up,
            rotationSpeed * Time.deltaTime,
            Space.World
        );

        // Float up and down.
        float newY =
            Mathf.Sin(Time.time * bobSpeed) * bobHeight;

        transform.position =
            startPosition + Vector3.up * newY;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Detect PlayerController on this object or its parents.
        PlayerController player =
            other.GetComponentInParent<PlayerController>();

        // Also support the original Player tag.
        bool isPlayer =
            player != null || other.CompareTag("Player");

        if (!isPlayer || collected)
            return;

        if (GameManager.Instance == null)
        {
            Debug.LogError("GameManager was not found!");
            return;
        }

        collected = true;

        GameManager.Instance.CollectCoin(coinValue);

        Debug.Log("Coin collected by: " + other.name);

        Destroy(gameObject);
    }
}
