using System.Collections.Generic;
using UnityEngine;

// One of these on the generator station.
public class BreakerPuzzle : MonoBehaviour
{
    [Tooltip("Drag the breakers here in the CORRECT order.")]
    [SerializeField] private List<BreakerChallenge> correctOrder = new List<BreakerChallenge>();
    [SerializeField] private float shockDamage = 25f;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private AudioClip switchSound;
    [SerializeField] private AudioClip shockSound;

    private int step;

    public bool Press(BreakerChallenge breaker)
    {
        if (step < correctOrder.Count && correctOrder[step] == breaker)
        {
            step++;
            Play(switchSound);
            breaker.SetOn(true);
            return true;
        }

        // Wrong order: everything trips and the player gets shocked.
        step = 0;

        foreach (BreakerChallenge b in correctOrder)
        {
            b.SetOn(false);
            b.GetComponent<MissionInteractable>().ResetUse();
        }

        MissionManager.Instance.ResetCurrentObjective(
            "OVERLOAD! Wrong order. Find the generator notes.");
        Play(shockSound);

        if (playerHealth != null)
            playerHealth.TakeDamage(shockDamage);

        return false;
    }

    private void Play(AudioClip clip)
    {
        if (clip != null && GameManager.Instance != null)
            GameManager.Instance.PlayPickupSound(clip);
    }
}
