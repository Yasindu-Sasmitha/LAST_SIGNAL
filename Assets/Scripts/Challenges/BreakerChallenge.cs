using UnityEngine;

// One on each breaker, beside its MissionInteractable.
public class BreakerChallenge : InteractionChallenge
{
    [SerializeField] private BreakerPuzzle puzzle;
    [SerializeField] private GameObject offIndicator;
    [SerializeField] private GameObject onIndicator;

    private void Awake() => SetOn(false);

    public override bool OnUse(MissionInteractable source) => puzzle.Press(this);

    public void SetOn(bool on)
    {
        if (offIndicator != null) offIndicator.SetActive(!on);
        if (onIndicator != null) onIndicator.SetActive(on);
    }
}
