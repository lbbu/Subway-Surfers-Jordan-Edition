using System;
using UnityEngine;

public class JumpModified : MonoBehaviour
{
    public float jumpHeight = 2f;
    public float jumpForce = 10f;
    public float timeToJumpApex = 0.4f;

    private float gravity;
    private float jumpVelocity;
    private float velocityY;
    private Rigidbody rb;
    private bool jumpRequested; // متغير لالتقاط الإدخال
    private bool jumping = false;
    private bool leftGround = false;
    [SerializeField] private Animator playerAnimator;


    [Header("Ground Check")]
    [SerializeField] Transform groundCheckPos;
    [SerializeField] float playerHeight;
    [SerializeField] LayerMask whatIsGround;
    bool isGrounded;

    public bool IsGrounded => isGrounded;
    public bool IsAscendingJump => jumping && velocityY > 0.05f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        CalculateGravityAndJumpVelocity();
        ChunkManager.instance.jumpHieght = jumpHeight;
        ChunkManager.instance.gravity = Mathf.Abs(gravity);
        if (!playerAnimator)
            playerAnimator = GetComponent<Animator>();
        rb.useGravity = false; // إيقاف جاذبية يونيتي لمنع التعارض
    }

    private void Start()
    {
        

        Swipe.Instance.OnSwipeUp += HandleSwipeUp;


    }

    private void HandleSwipeUp(object sender, EventArgs e)
    {
        //Debug.Log($"[HandleSwipeUp] Event Swipe UP Recived!");
        jumpRequested = true;
    }

    private void FixedUpdate()
    {
        
        if (!PlayerMovementModified.isAllowToMove) { return; }

        // Start ray slightly above feet so rising ramps never put the ray origin inside the ramp collider
        Vector3 rayOrigin = groundCheckPos.position + Vector3.up * 0.25f;
        float rayLength = playerHeight * 0.5f + 0.26f;
        isGrounded = Physics.Raycast(rayOrigin, Vector3.down, rayLength, whatIsGround, QueryTriggerInteraction.Ignore);

        Debug.DrawRay(rayOrigin, Vector3.down * rayLength, isGrounded ? Color.green : Color.red);
        // تصفير السرعة العمودية عند ملامسة الأرض
        if (isGrounded && velocityY < 0)
        {
            velocityY = 0;
        }
        
        ApplyGravity();
        //Debug.Log($"Method stops here{isGrounded}");
        // تنفيذ القفز
        if (isGrounded && jumpRequested)
        {
            HandleJumpInput();
            jumpRequested = false; // إلغاء الطلب إذا مر الوقت وهو على الأرض
        }

        if (jumping)
        {
            if (!isGrounded)
            {
                leftGround = true;
            }
            else if (leftGround && velocityY <= 0)
            {
                //Debug.Log($"[jump] landed");
                jumping = false;
                leftGround = false;
                isGrounded = true;
                GoBackToRunning();
            }
        }
    }

    private void CalculateGravityAndJumpVelocity()
    {
        gravity = -9.8f;
        jumpVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
    }

    private void HandleJumpInput()
    {
        //Debug.Log($"[HandleJumpInput] JUMP!");
        playerAnimator.ResetTrigger("Run");
        playerAnimator.ResetTrigger("Slide");
        playerAnimator.SetTrigger("Jump");
        velocityY = jumpVelocity;
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, velocityY, rb.linearVelocity.z);
        jumping = true;
    }

    private void ApplyGravity()
    {
        // --- TOGGLE: Comment NEW and uncomment ORIGINAL to revert ---
        ApplyGravity_New();
        // ApplyGravity_Original();
    }

    // [NEW] Uses Time.fixedDeltaTime inside FixedUpdate and pauses gravity during controlled slide fast-drop
    private void ApplyGravity_New()
    {
        if (PlayerMovementModified.isSlideFalling)
        {
            velocityY = 0f;
            return;
        }

        if (isGrounded)
        {
            // Only clamp downward velocity; preserve any positive upward ramp-climbing velocity
            if (rb.linearVelocity.y < 0f)
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            return;
        }

        velocityY += gravity * Time.fixedDeltaTime;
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
        jumping = false;
        leftGround = false;
        if (rb != null)
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
    }

    // [ORIGINAL]
    private void ApplyGravity_Original()
    {
        if (isGrounded) { return; } // الاعتماد على Raycast بدلاً من الارتفاع الثابت
        velocityY += gravity * Time.deltaTime;
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, velocityY, rb.linearVelocity.z);
    }

    public void GoBackToRunning()
    {
        playerAnimator.SetTrigger("Run");
        playerAnimator.ResetTrigger("Slide");
        playerAnimator.ResetTrigger("Jump");

    }
}
