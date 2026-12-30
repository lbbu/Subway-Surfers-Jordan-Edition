using System;
using UnityEngine;

public class JumpModified : MonoBehaviour
{
    [Min(0.1f)] public float jumpHeight = 2f;
    [SerializeField, Min(0.1f)] private float ascentGravity = 19.6f;
    [SerializeField, Min(1f)] private float fallMultiplier = 2f;

    private float velocityY;
    private Rigidbody rb;
    private bool jumpRequested; // متغير لالتقاط الإدخال
    private bool jumping = false;
    private bool leftGround = false;
    [SerializeField] private Animator playerAnimator;

    [Header("Ground Check")]
    [SerializeField] Transform groundCheckPos;
    [SerializeField, Min(0f)] private float groundTolerance = 0.13f;
    [SerializeField] LayerMask whatIsGround;
    bool isGrounded;

    public bool IsGrounded => isGrounded;
    public bool IsAscendingJump => jumping && velocityY > 0.05f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (!playerAnimator)
            playerAnimator = GetComponent<Animator>();
        rb.useGravity = false; // إيقاف جاذبية يونيتي لمنع التعارض
    }

    private void Start()
    {
        ChunkManager.instance.jumpHieght = jumpHeight;
        ChunkManager.instance.gravity = ascentGravity;
        Swipe.Instance.OnSwipeUp += HandleSwipeUp;
    }

    private void OnDestroy()
    {
        if (Swipe.Instance) Swipe.Instance.OnSwipeUp -= HandleSwipeUp;
    }

    private void HandleSwipeUp(object sender, EventArgs e)
    {
        if (PlayerMovementModified.isAllowToMove && !PlayerMovementModified.isSlideFalling)
            jumpRequested = true;
    }

    private void FixedUpdate()
    {

        if (!PlayerMovementModified.isAllowToMove) { return; }

        // Start ray slightly above feet so rising ramps never put the ray origin inside the ramp collider
        Vector3 rayOrigin = groundCheckPos.position + Vector3.up * 0.25f;
        float dt = Time.fixedDeltaTime;
        float gravity = velocityY > 0f ? ascentGravity : ascentGravity * fallMultiplier;
        float nextVelocity = velocityY - gravity * dt;
        float contactDistance = groundTolerance + 0.25f;
        // The feet can travel farther than the contact tolerance in one step off a bus.
        float probeDistance = Mathf.Max(contactDistance, rayOrigin.y - rb.position.y - nextVelocity * dt);
        bool hitSurface = Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit,
            probeDistance, whatIsGround, QueryTriggerInteraction.Ignore);
        isGrounded = velocityY <= 0f && hitSurface && hit.distance <= contactDistance;

        if (hitSurface && nextVelocity < 0f)
        {
            float gap = Mathf.Max(0f, rb.position.y - hit.point.y);
            nextVelocity = Mathf.Max(nextVelocity, -gap / dt);
        }

        ApplyGravity(nextVelocity);
        // تنفيذ القفز
        if (isGrounded && jumpRequested && !PlayerMovementModified.isSlideFalling)
        {
            HandleJumpInput();
        }
        jumpRequested = false;

        if (jumping)
        {
            if (!isGrounded)
            {
                leftGround = true;
            }
            else if (leftGround && velocityY <= 0)
            {
                jumping = false;
                leftGround = false;
                isGrounded = true;
                GoBackToRunning();
            }
        }
    }

    private float LaunchSpeed()
    {
        // Compensate for applying the launch speed for one full physics step.
        return Mathf.Sqrt(2f * ascentGravity * jumpHeight)
            - 0.5f * ascentGravity * Time.fixedDeltaTime;
    }

    private void HandleJumpInput()
    {
        playerAnimator.ResetTrigger("Run");
        playerAnimator.ResetTrigger("Slide");
        playerAnimator.SetTrigger("Jump");
        velocityY = LaunchSpeed();
        isGrounded = false;
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, velocityY, rb.linearVelocity.z);
        jumping = true;
    }

    private void ApplyGravity(float nextVelocity)
    {
        if (PlayerMovementModified.isSlideFalling)
        {
            velocityY = 0f;
            return;
        }

        if (isGrounded)
        {
            velocityY = 0f;
            // Keep positive velocity from the ramp follower.
            if (rb.linearVelocity.y < 0f)
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            return;
        }

        velocityY = nextVelocity;
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, velocityY, rb.linearVelocity.z);
    }

    public void ClearDownwardVelocity()
    {
        if (velocityY < 0f) velocityY = 0f;
        if (rb != null && rb.linearVelocity.y < 0f)
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
    }

    public void ResetVerticalVelocity()
    {
        velocityY = 0f;
        isGrounded = false;
        jumpRequested = false;
        jumping = false;
        leftGround = false;
        if (rb != null)
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
    }

    public void GoBackToRunning()
    {
        playerAnimator.SetTrigger("Run");
        playerAnimator.ResetTrigger("Slide");
        playerAnimator.ResetTrigger("Jump");

    }
}
