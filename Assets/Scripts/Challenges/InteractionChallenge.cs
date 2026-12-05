using UnityEngine;

// Add a subclass next to a MissionInteractable to make that interaction failable.
public abstract class InteractionChallenge : MonoBehaviour
{
    public virtual bool CanUse => true;

    // Return true to count mission progress immediately.
    public abstract bool OnUse(MissionInteractable source);
}
