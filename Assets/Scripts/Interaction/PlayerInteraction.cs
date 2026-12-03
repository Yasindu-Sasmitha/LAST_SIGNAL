
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Interaction UI")]
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TMP_Text promptText;

    // Tracks interactable objects currently inside the player's trigger zone.
    // Counts support objects with multiple colliders.
    private readonly Dictionary<MissionInteractable, int> nearbyTargets =
        new Dictionary<MissionInteractable, int>();

    private MissionInteractable currentTarget;

    private void Awake()
    {
        ClearPrompt();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            ClearPrompt();
            return;
        }

        currentTarget = GetNearestInteractable();

        if (currentTarget == null)
        {
            ClearPrompt();
            return;
        }

        ShowPrompt();

        if (Input.GetKeyDown(KeyCode.E))
        {
            currentTarget.TryInteract();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        MissionInteractable target =
            other.GetComponentInParent<MissionInteractable>();

        if (target == null)
            return;

        if (nearbyTargets.ContainsKey(target))
        {
            nearbyTargets[target]++;
        }
        else
        {
            nearbyTargets.Add(target, 1);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        MissionInteractable target =
            other.GetComponentInParent<MissionInteractable>();

        if (target == null)
            return;

        if (!nearbyTargets.ContainsKey(target))
            return;

        nearbyTargets[target]--;

        if (nearbyTargets[target] <= 0)
        {
            nearbyTargets.Remove(target);
        }
    }

    private MissionInteractable GetNearestInteractable()
    {
        MissionInteractable nearest = null;
        float closestDistance = float.MaxValue;

        List<MissionInteractable> destroyedTargets = null;

        foreach (var entry in nearbyTargets)
        {
            MissionInteractable target = entry.Key;

            if (target == null)
            {
                if (destroyedTargets == null)
                    destroyedTargets = new List<MissionInteractable>();

                destroyedTargets.Add(target);
                continue;
            }

            if (!target.CanInteract)
                continue;

            float distance = Vector3.Distance(
                transform.position,
                target.transform.position
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                nearest = target;
            }
        }

        if (destroyedTargets != null)
        {
            foreach (MissionInteractable target in destroyedTargets)
            {
                nearbyTargets.Remove(target);
            }
        }

        return nearest;
    }

    private void ShowPrompt()
    {
        if (promptPanel != null)
            promptPanel.SetActive(true);

        if (promptText != null)
            promptText.text = "[E] " + currentTarget.InteractionPrompt;
    }

    private void ClearPrompt()
    {
        currentTarget = null;

        if (promptPanel != null)
            promptPanel.SetActive(false);
    }

    private void OnDisable()
    {
        ClearPrompt();
    }
}
