
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float turnSpeed = 720f;

    [Header("Jump Settings")]
    [SerializeField] private float jumpImpulse = 6f;
    [SerializeField] private float groundCheckDistance = 1.15f;

    [Header("Camera Settings")]
    [SerializeField] private Transform cameraTransform;

    private Rigidbody rb;
    private Vector3 moveDirection;
    private bool jumpQueued;
    private bool controlsEnabled = true;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void Update()
    {
        if (!controlsEnabled)
            return;

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        if (cameraTransform != null)
        {
            Vector3 cameraForward = cameraTransform.forward;
            Vector3 cameraRight = cameraTransform.right;

            cameraForward.y = 0f;
            cameraRight.y = 0f;

            cameraForward.Normalize();
            cameraRight.Normalize();

            moveDirection =
                (cameraForward * vertical +
                 cameraRight * horizontal).normalized;
        }
        else
        {
            moveDirection =
                new Vector3(horizontal, 0f, vertical).normalized;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpQueued = true;
        }
    }

    private void FixedUpdate()
    {
        if (!controlsEnabled)
            return;

        // Preserve gravity while controlling horizontal movement.
        Vector3 currentVelocity = rb.linearVelocity;
        Vector3 targetVelocity = moveDirection * moveSpeed;

        rb.linearVelocity = new Vector3(
            targetVelocity.x,
            currentVelocity.y,
            targetVelocity.z
        );

        // Rotate the player towards the movement direction.
        if (moveDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(moveDirection, Vector3.up);

            Quaternion nextRotation = Quaternion.RotateTowards(
                rb.rotation,
                targetRotation,
                turnSpeed * Time.fixedDeltaTime
            );

            rb.MoveRotation(nextRotation);
        }

        // Handle jumping.
        if (jumpQueued)
        {
            if (IsGrounded())
            {
                Vector3 velocity = rb.linearVelocity;

                if (velocity.y < 0f)
                {
                    velocity.y = 0f;
                    rb.linearVelocity = velocity;
                }

                rb.AddForce(
                    Vector3.up * jumpImpulse,
                    ForceMode.Impulse
                );

                if (GameManager.Instance != null)
                {
                    GameManager.Instance.PlayJumpSound();
                }
            }

            jumpQueued = false;
        }
    }

    public bool IsGrounded()
    {
        Vector3 rayOrigin =
            transform.position + Vector3.up * 0.05f;

        return Physics.Raycast(
            rayOrigin,
            Vector3.down,
            groundCheckDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );
    }

    // GameManager uses this to enable or disable player movement.
    public void SetControlEnabled(bool enabled)
    {
        controlsEnabled = enabled;

        moveDirection = Vector3.zero;
        jumpQueued = false;

        if (!enabled && rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
}
