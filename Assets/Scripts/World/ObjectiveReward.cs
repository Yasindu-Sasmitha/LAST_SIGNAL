using System.Collections;
using UnityEngine;

// Switches things on when an objective completes (e.g. lights after restore_power).
public class ObjectiveReward : MonoBehaviour
{
    [SerializeField] private string objectiveId = "restore_power";
    [SerializeField] private GameObject[] enableObjects;
    [SerializeField] private float delayBetween = 0.4f;
    [SerializeField] private AudioSource startSound;

    private void Start()
    {
        foreach (GameObject item in enableObjects)
            if (item != null) item.SetActive(false);

        if (MissionManager.Instance != null)
            MissionManager.Instance.ObjectiveCompleted += OnCompleted;
    }

    private void OnDestroy()
    {
        if (MissionManager.Instance != null)
            MissionManager.Instance.ObjectiveCompleted -= OnCompleted;
    }

    private void OnCompleted(string id)
    {
        if (id == objectiveId)
            StartCoroutine(Reveal());
    }

    private IEnumerator Reveal()
    {
        if (startSound != null) startSound.Play();

        foreach (GameObject item in enableObjects)
        {
            yield return new WaitForSeconds(delayBetween);
            if (item != null) item.SetActive(true);
        }
    }
}
