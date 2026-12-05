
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

    [Header("Optional Component Installation")]
    [SerializeField] private string requiredItemId;
    [SerializeField] private string itemDisplayName;

    [Header("Installation Visuals")]
    [SerializeField] private GameObject missingVisual;
    [SerializeField] private GameObject installedVisual;

    private bool alreadyUsed;
    private InteractionChallenge challenge;

    public string InteractionPrompt
    {
        get { return interactionPrompt; }
    }

    private void Awake()
    {
        challenge = GetComponent<InteractionChallenge>();

        if (missingVisual != null)
            missingVisual.SetActive(true);

        if (installedVisual != null)
            installedVisual.SetActive(false);
    }

    public bool CanInteract
    {
        get
        {
            if (alreadyUsed ||
                MissionManager.Instance == null ||
                (challenge != null && !challenge.CanUse))
            {
                return false;
            }

            // Item installation interaction.
            if (!string.IsNullOrWhiteSpace(requiredItemId))
            {
                return MissionManager.Instance.CanCollectItem(
                    objectiveId,
                    requiredItemId
                );
            }

            // Ordinary mission interaction.
            return MissionManager.Instance.CanAddProgress(
                objectiveId
            );
        }
    }

    public bool TryInteract()
    {
        if (!CanInteract)
            return false;

        // A challenge can refuse or delay the progress.
        if (challenge != null && !challenge.OnUse(this))
            return false;

        return ApplyProgress();
    }

    public bool CompleteFromChallenge()
    {
        return !alreadyUsed && ApplyProgress();
    }

    public void ResetUse()
    {
        alreadyUsed = false;
    }

    private bool ApplyProgress()
    {
        bool isInstallation =
            !string.IsNullOrWhiteSpace(requiredItemId);

        bool success;

        if (isInstallation)
        {
            string displayName =
                string.IsNullOrWhiteSpace(itemDisplayName)
                ? requiredItemId
                : itemDisplayName;

            success = MissionManager.Instance.TryCollectItem(
                objectiveId,
                requiredItemId,
                displayName,
                "Installed"
            );
        }
        else
        {
            success = MissionManager.Instance.AddProgress(
                objectiveId,
                progressAmount
            );
        }

        if (success)
        {
            alreadyUsed = true;

            if (missingVisual != null)
                missingVisual.SetActive(false);

            if (installedVisual != null)
                installedVisual.SetActive(true);

            if (disableAfterUse)
                gameObject.SetActive(false);
        }

        return success;
    }
}
