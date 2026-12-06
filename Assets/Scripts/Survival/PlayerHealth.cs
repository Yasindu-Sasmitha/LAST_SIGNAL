using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Rigidbody), typeof(PlayerController))]
public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;

    [Header("Fall Damage")]
    [SerializeField] private float safeFallHeight = 4f;
    [SerializeField] private float damagePerExtraMetre = 12f;

    [Header("Drowning / Out Of World")]
    [Tooltip("World Y below which the player is in deep water.")]
    [SerializeField] private float drownHeight = -2f;
    [SerializeField] private float drownDamagePerSecond = 20f;
    [SerializeField] private float killHeight = -25f;

    [Header("UI")]
    [SerializeField] private Slider healthBar;
    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private CanvasGroup damageFlash;

    [Header("Audio")]
    [SerializeField] private AudioClip hurtSound;

    public bool IsDead { get; private set; }
    public bool IsFull => CurrentHealth >= maxHealth;
    public float CurrentHealth { get; private set; }
    public event Action Died;

    private Rigidbody rb;
    private PlayerController controller;
    private Vector3 checkpoint;
    private float highestY;
    private bool wasGrounded = true;
    private float nextHurtSoundTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        controller = GetComponent<PlayerController>();
        CurrentHealth = maxHealth;
        checkpoint = transform.position;
        highestY = transform.position.y;
    }

    private void Start()
    {
        if (MissionManager.Instance != null)
            MissionManager.Instance.ObjectiveCompleted += SaveCheckpoint;

        RefreshUI();
    }

    private void OnDestroy()
    {
        if (MissionManager.Instance != null)
            MissionManager.Instance.ObjectiveCompleted -= SaveCheckpoint;
    }

    private void Update()
    {
        if (damageFlash != null)
            damageFlash.alpha = Mathf.MoveTowards(
                damageFlash.alpha, 0f, Time.deltaTime * 2f);

        if (IsDead || Time.timeScale <= 0f)
            return;

        if (transform.position.y < killHeight)
            TakeDamage(maxHealth);
        else if (transform.position.y < drownHeight)
            TakeDamage(drownDamagePerSecond * Time.deltaTime);
    }

    private void FixedUpdate()
    {
        if (IsDead)
            return;

        bool grounded = controller.IsGrounded();

        if (!grounded)
        {
            highestY = Mathf.Max(highestY, transform.position.y);
        }
        else
        {
            if (!wasGrounded)
            {
                float fall = highestY - transform.position.y;

                if (fall > safeFallHeight)
                    TakeDamage((fall - safeFallHeight) * damagePerExtraMetre);
            }

            highestY = transform.position.y;
        }

        wasGrounded = grounded;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);

        if (damageFlash != null)
            damageFlash.alpha = 0.6f;

        if (hurtSound != null && Time.time >= nextHurtSoundTime &&
            GameManager.Instance != null)
        {
            GameManager.Instance.PlayPickupSound(hurtSound);
            nextHurtSoundTime = Time.time + 0.8f;
        }

        RefreshUI();

        if (CurrentHealth <= 0f)
        {
            IsDead = true;
            Died?.Invoke();

            if (GameManager.Instance != null)
                GameManager.Instance.GameOver();
        }
    }

    public bool Heal(float amount)
    {
        if (IsDead || IsFull || amount <= 0f)
            return false;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        RefreshUI();
        return true;
    }

    // Respawns without reloading the scene, so mission progress is kept.
    public void Respawn()
    {
        rb.linearVelocity = Vector3.zero;
        rb.position = checkpoint;
        transform.position = checkpoint;

        highestY = checkpoint.y;
        wasGrounded = true;
        IsDead = false;
        CurrentHealth = maxHealth;

        if (damageFlash != null)
            damageFlash.alpha = 0f;

        RefreshUI();
    }

    private void SaveCheckpoint(string objectiveId)
    {
        if (!IsDead && controller.IsGrounded())
            checkpoint = transform.position + Vector3.up * 0.2f;
    }

    private void RefreshUI()
    {
        float ratio = CurrentHealth / maxHealth;

        if (healthBar != null)
        {
            healthBar.minValue = 0f;
            healthBar.maxValue = 1f;
            healthBar.SetValueWithoutNotify(ratio);
        }

        if (healthFill != null)
            healthFill.color = Color.Lerp(Color.red, Color.green, ratio);

        if (healthText != null)
            healthText.text = $"HP {Mathf.CeilToInt(CurrentHealth)}";
    }
}
