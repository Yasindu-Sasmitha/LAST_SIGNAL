
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class FinishZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        // Only the player can activate the finish.
        if (!other.CompareTag("Player"))
            return;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.TryCompleteLevel();
        }
        else
        {
            Debug.LogError("GameManager was not found!");
        }
    }
}
