using System.Collections;
using UnityEngine;
using TMPro;

// Final stand: stay near the radio while a storm tries to stop you.
public class TransmissionChallenge : InteractionChallenge
{
    [Header("Transmission")]
    [SerializeField] private PlayerHealth player;
    [SerializeField] private float duration = 60f;
    [SerializeField] private float radius = 12f;
    [SerializeField] private float graceTime = 5f;

    [Header("Lightning")]
    [SerializeField] private float strikeInterval = 3.5f;
    [SerializeField] private float warningTime = 1.4f;
    [SerializeField] private float strikeRadius = 2.2f;
    [SerializeField] private float strikeDamage = 30f;
    [SerializeField] private Material warningMaterial;
    [SerializeField] private Light lightningLight;
    [SerializeField] private LayerMask groundMask = ~0;

    [Header("UI And Audio")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private AudioSource stormAudio;
    [SerializeField] private AudioClip thunderSound;
    [SerializeField] private GameObject rescueObject;

    private bool running;
    private GameObject marker;

    public override bool CanUse => !running;

    private void Awake()
    {
        if (statusText != null) statusText.text = "";
        if (lightningLight != null) lightningLight.enabled = false;
        if (rescueObject != null) rescueObject.SetActive(false);
    }

    public override bool OnUse(MissionInteractable source)
    {
        if (!running)
            StartCoroutine(Run(source));

        return false; // Progress is granted only if the player survives.
    }

    private IEnumerator Run(MissionInteractable source)
    {
        running = true;
        if (stormAudio != null) stormAudio.Play();

        float elapsed = 0f;
        float outside = 0f;
        float nextStrike = 2f;

        while (elapsed < duration)
        {
            yield return null;

            if (player.IsDead)
            {
                Fail("SIGNAL LOST");
                yield break;
            }

            elapsed += Time.deltaTime;
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;

            if (offset.magnitude > radius)
            {
                outside += Time.deltaTime;
                SetStatus($"RETURN TO THE RADIO! {Mathf.CeilToInt(graceTime - outside)}");

                if (outside >= graceTime)
                {
                    Fail("SIGNAL LOST. Try again.");
                    yield break;
                }
            }
            else
            {
                outside = 0f;
                SetStatus($"TRANSMITTING {Mathf.FloorToInt(elapsed / duration * 100f)}%");
            }

            nextStrike -= Time.deltaTime;

            if (nextStrike <= 0f)
            {
                nextStrike = strikeInterval;
                StartCoroutine(Strike(player.transform.position));
            }
        }

        StopStorm();
        SetStatus("SIGNAL RECEIVED. Rescue is coming!");
        if (rescueObject != null) rescueObject.SetActive(true);

        // Give the player a moment to see the rescue.
        yield return new WaitForSeconds(5f);
        SetStatus("");
        source.CompleteFromChallenge();
    }

    private IEnumerator Strike(Vector3 target)
    {
        if (Physics.Raycast(target + Vector3.up * 2f, Vector3.down, out RaycastHit hit,
                30f, groundMask, QueryTriggerInteraction.Ignore))
        {
            // The ray can hit the player first, so fall back to foot height.
            target.y = hit.collider.GetComponentInParent<PlayerHealth>() != null
                ? target.y - 1f
                : hit.point.y;
        }

        marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        GameObject current = marker;
        Destroy(current.GetComponent<Collider>());
        current.transform.position = target + Vector3.up * 0.05f;
        current.transform.localScale = new Vector3(strikeRadius * 2f, 0.02f, strikeRadius * 2f);

        if (warningMaterial != null)
            current.GetComponent<Renderer>().sharedMaterial = warningMaterial;

        yield return new WaitForSeconds(warningTime);

        Vector3 offset = player.transform.position - target;
        offset.y = 0f;

        if (offset.magnitude <= strikeRadius)
            player.TakeDamage(strikeDamage);

        if (thunderSound != null && GameManager.Instance != null)
            GameManager.Instance.PlayPickupSound(thunderSound);

        if (lightningLight != null) lightningLight.enabled = true;
        yield return new WaitForSeconds(0.12f);
        if (lightningLight != null) lightningLight.enabled = false;

        if (current != null) Destroy(current);
    }

    private void Fail(string message)
    {
        StopAllCoroutines();
        StopStorm();
        SetStatus(message);
        running = false;
    }

    private void StopStorm()
    {
        if (stormAudio != null) stormAudio.Stop();
        if (lightningLight != null) lightningLight.enabled = false;

        // Removes any warning circles that are still on the ground.
        if (marker != null) Destroy(marker);
    }

    private void SetStatus(string message)
    {
        if (statusText != null) statusText.text = message;
    }
}
