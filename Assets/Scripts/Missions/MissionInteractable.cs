
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class MissionInteractable : MonoBehaviour
{
    [Header("Mission Configuration")]
    [SerializeField] private string objectiveId;

    [Header("Interaction")]
    [SerializeField] private string interactionPrompt = "Interact";

    [SerializeField] private int progressAmount = 1;

    [SerializeField] private bool disableAfterUse = false;

    private bool alreadyUsed;

    public string InteractionPrompt
    {
        get { return interactionPrompt; }
    }

    public bool CanInteract
    {
        get
        {
            return !alreadyUsed &&
                   MissionManager.Instance != null &&
                   MissionManager.Instance.CanAddProgress(
                       objectiveId
                   );
        }
    }

    public bool TryInteract()
    {
        if (!CanInteract)
            return false;

        bool success =
            MissionManager.Instance.AddProgress(
                objectiveId,
                progressAmount
            );

        if (success)
        {
            alreadyUsed = true;

            if (disableAfterUse)
            {
                gameObject.SetActive(false);
            }
        }

        return success;
    }
}
