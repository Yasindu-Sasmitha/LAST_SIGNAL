using UnityEngine;

// Put on the PlayerCharacter root. Feeds the Animator on the child model.
[RequireComponent(typeof(Rigidbody), typeof(PlayerController))]
public class PlayerAnimation : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private Rigidbody rb;
    private PlayerController controller;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        controller = GetComponent<PlayerController>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;
    }

    private void Update()
    {
        if (animator == null) return;

        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;

        animator.SetFloat("Speed", velocity.magnitude, 0.1f, Time.deltaTime);
        animator.SetBool("Grounded", controller.IsGrounded());
    }
}
