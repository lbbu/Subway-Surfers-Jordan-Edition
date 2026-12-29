using DG.Tweening;
using System;
using System.Collections;
using UnityEngine;


public class PlayerMovementModified : MonoBehaviour
{
    // قوة الدفع للأمام (متروكة لك إذا كنت تستخدمها لتحريك اللاعب المستمر)
    [SerializeField] float forceValue = 10;

    [Header("Ground Check")]
    // نقطة وهمية نضعها عند قدم اللاعب لإطلاق شعاع يكتشف الأرض
    [SerializeField] Transform groundCheckPos;
    // طول اللاعب (يستخدم لضمان عدم اكتشاف أسطح بعيدة جداً)
    [SerializeField] float playerHight;
    // تحديد ما هي الطبقة (Layer) التي نعتبرها أرضاً (مثل الشارع أو سقف الباص)
    [SerializeField] LayerMask whatIsGround;

    [Header("Slide Settings")]
    // متحكم الأنيميشن الخاص باللاعب
    [SerializeField] private Animator playerAnimator;
    // سرعة الهبوط للأرض إذا قام اللاعب بالتزحلق وهو في الهواء
    [SerializeField] private float fallDuration = 0.15f;
    // مدة التزحلق الكلية قبل أن يعود اللاعب لوضع الركض
    [SerializeField] private float slideDuration = 0.8f;

    [Header("Collider Settings")]
    // المصادم الكبسولي الخاص باللاعب
    [SerializeField] private CapsuleCollider playerCollider;
    // الارتفاع الجديد للمصادم أثناء التزحلق (لكي لا يصطدم بالعقبات العالية)
    [SerializeField] private float slideColliderHeight = 1f;
    // المركز الجديد للمصادم أثناء التزحلق (للحفاظ على أسفل الكبسولة ملامساً للأرض)
    [SerializeField] private Vector3 slideColliderCenter = new Vector3(0, 0.5f, 0);

    // مرجع للمحرك الفيزيائي
    Rigidbody rb;

    // متغير عام للتحكم بحركة اللاعب (يمكن استخدامه لإيقاف اللعبة عند الخسارة)
    public  static bool isAllowToMove;

    // متغير عام لمعرفة ما إذا كان اللاعب يتزحلق (لتجنب تداخل الحركات)
    // تم جعله public static لكي تتمكن من قراءته في سكريبت القفز إذا احتجت لذلك
    public static bool isSliding = false;

    [Header("Idle")]
    [SerializeField] private bool startInIdle = true;

    // متغيرات لحفظ أبعاد المصادم الأصلية لاسترجاعها بعد التزحلق
    private float originalColliderHeight;
    private Vector3 originalColliderCenter;


    Rigidbody[] boneBodies;
    Collider[] boneColliders;
    Transform[] rigTransforms;
    Vector3[] rigInitialLocalPositions;
    Quaternion[] rigInitialLocalRotations;
    Vector3[] rigInitialLocalScales;

    private void Awake()
    {
        // جلب المكونات المرتبطة باللاعب تلقائياً إذا لم يتم سحبها في الـ Inspector
        rb = GetComponent<Rigidbody>();

        if (!playerAnimator)
            playerAnimator = GetComponent<Animator>();

        if (!playerCollider)
            playerCollider = GetComponent<CapsuleCollider>();

        // حفظ الأبعاد الأصلية للمصادم قبل بدء اللعب
        if (playerCollider != null)
        {
            originalColliderHeight = playerCollider.height;
            originalColliderCenter = playerCollider.center;
        }

        boneBodies = System.Array.FindAll(GetComponentsInChildren<Rigidbody>(), r => r != rb);
        boneColliders = System.Array.FindAll(GetComponentsInChildren<Collider>(), c => c != playerCollider);

        // Cache pristine bind/rest pose of every rig bone so Revive() fully undoes ragdoll displacement
        Transform rigRoot = playerAnimator != null ? playerAnimator.transform : transform;
        rigTransforms = rigRoot.GetComponentsInChildren<Transform>(true);
        rigInitialLocalPositions = new Vector3[rigTransforms.Length];
        rigInitialLocalRotations = new Quaternion[rigTransforms.Length];
        rigInitialLocalScales = new Vector3[rigTransforms.Length];
        for (int i = 0; i < rigTransforms.Length; i++)
        {
            rigInitialLocalPositions[i] = rigTransforms[i].localPosition;
            rigInitialLocalRotations[i] = rigTransforms[i].localRotation;
            rigInitialLocalScales[i] = rigTransforms[i].localScale;
        }

        idleBlendHash = Animator.StringToHash(idleBlendParameter);
        idleStateHash = Animator.StringToHash(idleStateName);
        SetRagdoll(false);
    }

    void Start()
    {
        particle.SetActive(false);
        isAllowToMove = !startInIdle;
        isSliding = false;
        // الاشتراك في أحداث السحب (Swipes) من سكريبت إدارة اللمس
        if (Swipe.Instance != null)
        {
            Swipe.Instance.OnSwipeDown += HandleSwipeDown;
            Swipe.Instance.OnSwipeLeft += HandleSwipeLeft;
            Swipe.Instance.OnSwipeRight += HandleSwipeRight;
        }
    }


   

    private void OnDestroy()
    {
        // إلغاء الاشتراك من الأحداث عند تدمير اللاعب أو إعادة تشغيل المرحلة لمنع أخطاء الذاكرة
        if (Swipe.Instance != null)
        {
            Swipe.Instance.OnSwipeDown -= HandleSwipeDown;
            Swipe.Instance.OnSwipeLeft -= HandleSwipeLeft;
            Swipe.Instance.OnSwipeRight -= HandleSwipeRight;
        }
    }


    #region Updated Move L,R (AHMED)
    [SerializeField] float forwardOffset = 0.5f;
    [SerializeField] float radius = 0.5f;
    [SerializeField] float height = 2f;

    [SerializeField] float stepHeight = 0.3f;
    [SerializeField] LayerMask obstacleMask;

    [SerializeField] float stumbleWindow = 2.5f;
    float stumbleTimer;
    bool IsStumbling => stumbleTimer > 0f;

    [Header("Anti-Clipping Settings (NEW)")]
    [SerializeField] private float minLaneChangeDuration = 0.16f;
    [SerializeField] private float sideCastSkin = 0.05f;
    [SerializeField] private float slideFastDropSpeed = 28f;
    [SerializeField] private float maxRampStepUp = 0.95f;
    [SerializeField] private float rampProbeUpOffset = 1.25f;
    [SerializeField] private float rampLookAheadMargin = 0.25f;
    [SerializeField] private float minWalkableNormalY = 0.45f;

    public static bool isSlideFalling = false;

    private JumpModified cachedJumpModified;
    private bool isChangingLane = false;
    private bool isBouncingBack = false;
    private int previousLane = 1;
    private float laneMoveStartX;
    private float laneMoveTargetX;
    private float laneMoveElapsed;
    private float laneMoveDuration;
    private bool bounceFatal = false;
    private Tween slideFallTween;

    void FixedUpdate()
    {
        // --- TOGGLE: Comment NEW and uncomment ORIGINAL to revert ---
        FixedUpdate_New();
        // FixedUpdate_Original();
    }

    // [NEW] Mobile-friendly ramp follow + anti-sink slide drop + continuous side-check + sweep FrontHit
    void FixedUpdate_New()
    {
        if (!isAllowToMove) return;

        if (stumbleTimer > 0f) stumbleTimer -= Time.fixedDeltaTime;

        UpdateSlideDrop_New();
        UpdateLaneMove_New();
        UpdateRampFollow_New();

        if (FrontHit_New()) Die();
    }

    // [NEW] Lightweight downward Raycast ramp follower so kinematic stairs/bus-roof transitions never clip the player
    private void UpdateRampFollow_New()
    {
        if (isSlideFalling) return;

        if (PowerUpsSystem.PowerUpEffectsManager.Instance != null &&
            PowerUpsSystem.PowerUpEffectsManager.Instance.IsCarpetActive)
            return;

        if (cachedJumpModified == null)
            cachedJumpModified = GetComponent<JumpModified>();

        if (cachedJumpModified != null && cachedJumpModified.IsAscendingJump)
            return;

        Vector3 pos = rb != null ? rb.position : transform.position;
        float stepDist = (ChunkManager.instance != null ? ChunkManager.instance.chunksSpeed : 0f) * Time.fixedDeltaTime;
        float probeDist = rampProbeUpOffset + 0.35f;

        float bestY = pos.y;
        bool foundHigherWalkable = false;

        // Probe directly under feet and one physics step ahead to smoothly ride incoming kinematic ramps & bus-roof lips
        for (int i = 0; i < 2; i++)
        {
            float zOffset = i == 0 ? 0f : (stepDist + rampLookAheadMargin);
            Vector3 origin = new Vector3(pos.x, pos.y + rampProbeUpOffset, pos.z + zOffset);

            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, probeDist, whatIsGround, QueryTriggerInteraction.Ignore))
            {
                if (hit.normal.y >= minWalkableNormalY)
                {
                    float deltaY = hit.point.y - pos.y;
                    if (deltaY > 0.005f && deltaY <= maxRampStepUp && hit.point.y > bestY)
                    {
                        bestY = hit.point.y;
                        foundHigherWalkable = true;
                    }
                }
            }
        }

        if (foundHigherWalkable)
        {
            Vector3 liftedPos = new Vector3(pos.x, bestY, pos.z);
            if (rb != null)
            {
                rb.position = liftedPos;
                if (rb.linearVelocity.y < 0f)
                    rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            }
            else
            {
                transform.position = liftedPos;
            }

            if (cachedJumpModified != null)
                cachedJumpModified.ClearDownwardVelocity();
        }
    }

    // [ORIGINAL]
    void FixedUpdate_Original()
    {
        if (!isAllowToMove) return;

        if (stumbleTimer > 0f) stumbleTimer -= Time.fixedDeltaTime;

        if (FrontHit_Original()) Die();
    }

    // [NEW] Swept CapsuleCast covering the chunk distance moved in one physics step (prevents high-speed tunneling)
    bool FrontHit_New()
    {
        float stepDist = (ChunkManager.instance != null ? ChunkManager.instance.chunksSpeed : 0f) * Time.fixedDeltaTime;
        float castDist = Mathf.Max(0.05f, forwardOffset + stepDist);

        Vector3 basePos = rb != null ? rb.position : transform.position;
        float h = playerCollider.height;
        // Clamp front-hit radius close to actual collider radius so narrow lane margins & ramp climbs don't false-hit
        float effectiveRadius = playerCollider != null ? Mathf.Min(radius, Mathf.Max(playerCollider.radius + 0.08f, 0.25f)) : radius;
        float effectiveStepHeight = Mathf.Max(stepHeight, 0.4f);
        Vector3 bottom = basePos + Vector3.up * (effectiveStepHeight + effectiveRadius);
        Vector3 top = basePos + Vector3.up * Mathf.Max(h - effectiveRadius, effectiveStepHeight + effectiveRadius);

        if (Physics.CheckCapsule(bottom, top, effectiveRadius * 0.95f, obstacleMask, QueryTriggerInteraction.Ignore))
            return true;

        return Physics.CapsuleCast(bottom, top, effectiveRadius, Vector3.forward, out _, castDist, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    // [ORIGINAL]
    bool FrontHit_Original()
    {
        Vector3 basePos = transform.position + transform.forward * forwardOffset;

        float h = playerCollider.height;
        Vector3 bottom = basePos + Vector3.up * (stepHeight + radius);
        Vector3 top = basePos + Vector3.up * Mathf.Max(h - radius, stepHeight + radius);

        return Physics.CheckCapsule(bottom, top, radius, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    [SerializeField] float sideStepHeight = 0.3f;
    [SerializeField] float sideRadius = 0.4f;

    bool SideCast(Vector3 dir, float dist, out RaycastHit hit)
    {
        return SideCast(dir, dist, whatIsGround, out hit);
    }

    bool SideCast(Vector3 dir, float dist, LayerMask mask, out RaycastHit hit)
    {
        Vector3 basePos = rb.position;
        float h = playerCollider.height;

        Vector3 bottom = basePos + Vector3.up * (sideStepHeight + sideRadius);
        Vector3 top = basePos + Vector3.up * Mathf.Max(h - sideRadius, sideStepHeight + sideRadius);

        return Physics.CapsuleCast(bottom, top, sideRadius, dir, out hit, dist,
                                   mask, QueryTriggerInteraction.Ignore);
    }
    bool OnSideHit()
    {
        if (IsStumbling) { return true; }
        stumbleTimer = stumbleWindow;
        playerAnimator.SetTrigger("Stumble");
        return false;

    }
    public GameObject particle;
    void Die()
    {
        isAllowToMove = false;
        laneTween?.Kill();
        slideFallTween?.Kill();
        isChangingLane = false;
        isBouncingBack = false;
        isSlideFalling = false;
        stubmle = false;

        playerAnimator.enabled = false;
        playerCollider.enabled = false;
        rb.isKinematic = true;

        CameraShakeManager.instance.PlayBump();
        CameraShakeManager.instance.DeathCamera();
        SetRagdoll(true);

        foreach (var b in boneBodies)
            b.linearVelocity = Vector3.forward * ChunkManager.instance.chunksSpeed;

        ChunkManager.instance.chunksSpeed = 0f;
        ChunkManager.instance.accelarate = 0f;
        ChunkManager.instance.startGame = false;
        particle.SetActive(true);

        GameManager.instance.ShowDeathMenu();

    }

    public void Revive()
    {
        ChunkManager.instance.chunksSpeed = 0f;
        ChunkManager.instance.accelarate = 0f;

        // 1. Disable ragdoll physics and clear all bone velocities
        SetRagdoll(false);

        // 2. Restore every bone's exact initial localPosition/localRotation/localScale so arms/hands never stay deformed
        RestoreRigPose();

        // 3. Reset player root physics cleanly
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = transform.position;
        }

        if (cachedJumpModified == null)
            cachedJumpModified = GetComponent<JumpModified>();
        if (cachedJumpModified != null)
            cachedJumpModified.ResetVerticalVelocity();

        if (playerCollider != null)
            playerCollider.enabled = true;

        CancelSlide();
        isSliding = false;
        isSlideFalling = false;
        isAllowToMove = false;
        isChangingLane = false;
        isBouncingBack = false;
        stubmle = false;
        stumbleTimer = 0f;
        currentLane = 1;
        previousLane = 1;

        // 4. Re-enable and Rebind Animator after pose restoration so it starts clean without twisted joints
        if (playerAnimator != null)
        {
            playerAnimator.enabled = true;
            playerAnimator.Rebind();
            playerAnimator.ResetTrigger("Slide");
            playerAnimator.ResetTrigger("Jump");
            playerAnimator.ResetTrigger("Run");
            playerAnimator.ResetTrigger("Stumble");
            playerAnimator.Update(0f);
        }

        wasInIdle = false;
        UpdateIdleRandomizer();
        if (playerAnimator != null)
            playerAnimator.SetTrigger("Idle");

        CameraShakeManager.instance.ReviveCamera();
        particle.SetActive(false);
    }

    private void RestoreRigPose()
    {
        if (rigTransforms == null) return;

        for (int i = 0; i < rigTransforms.Length; i++)
        {
            Transform t = rigTransforms[i];
            if (t == null) continue;
            t.localPosition = rigInitialLocalPositions[i];
            t.localRotation = rigInitialLocalRotations[i];
            t.localScale = rigInitialLocalScales[i];
        }

        // Sync kinematic bone Rigidbodies to the restored bone transforms immediately
        if (boneBodies != null)
        {
            foreach (var b in boneBodies)
            {
                if (b == null) continue;
                b.position = b.transform.position;
                b.rotation = b.transform.rotation;
            }
        }
    }

    public void NewRun()
    {
        if (isAllowToMove) return;
        Debug.Log("[Idle] NewRun called, idle randomizer stopped");
        isSliding = false;
        isAllowToMove = true;
        SetRagdoll(false);
        playerAnimator.ResetTrigger("Slide");
        playerAnimator.ResetTrigger("Jump");
        playerAnimator.ResetTrigger("Idle");
        playerAnimator.SetTrigger("Run");
        ChunkManager.instance.MoveChunks();


        ScoreManagerModified.instance.currentScore.gameObject.SetActive(true);
        GameManager.instance.HideMainMenu();
    }
    void SetRagdoll(bool on)
    {
        foreach (var b in boneBodies)
        {
            if (b == null) continue;
            if (!on && !b.isKinematic)
            {
                b.linearVelocity = Vector3.zero;
                b.angularVelocity = Vector3.zero;
            }
            b.isKinematic = !on;
            b.detectCollisions = on;
        }
        foreach (var c in boneColliders)
        {
            if (c != null) c.enabled = on;
        }
    }


    // سبب الاستخدام للحرص على وضع قيمة معينة لضمان
    // وجوداللاعب في تلك النقطة دون اي اخطاء
    // و يمكن تغيرها عند تغير حجم الخريطة الاصلي

    [SerializeField] private float[] laneX = { -4.5f, 0.5f, 4.5f }; // يمين ,منتصف ,يسار
    [SerializeField] private float laneChangeDuration = 0.5f; // المدة التي يحتاجها ليصل لالخط او الطريق الثاني
    [SerializeField] private Transform checkPos;
    private int currentLane = 1; // ابدء بالنصف

    private void HandleSwipeRight(object sender, EventArgs e)
    {
        ChangeLane(1);
    }

    private void HandleSwipeLeft(object sender, EventArgs e)
    {
        ChangeLane(-1);
    }
    //خزن التويين لازالته عند تفعيل العملية بسرعة
    //لتفادي تفعيل اثنتين سوياا و لتفادي الاخطاء
    private Tween laneTween;
    private bool hitObsticle = false;
    private bool stubmle = false;
    private void ChangeLane(int direction)
    {
        // --- TOGGLE: Comment NEW and uncomment ORIGINAL to revert ---
        ChangeLane_New(direction);
        // ChangeLane_Original(direction);
    }

    // [NEW] Snappy, physics-stepped lane change with continuous side collision checks (prevents clipping into buses)
    private void ChangeLane_New(int direction)
    {
        if (!isAllowToMove) return;
        if (stubmle || isBouncingBack) return;

        int targetLane = Mathf.Clamp(currentLane + direction, 0, laneX.Length - 1);
        if (targetLane == currentLane) return;

        laneTween?.Kill();

        float startX = rb.position.x;
        float targetX = laneX[targetLane];
        float travelDist = Mathf.Abs(targetX - startX);
        if (travelDist < 0.01f) return;

        Vector3 rayDir = targetX > startX ? Vector3.right : Vector3.left;
        LayerMask sideMask = obstacleMask | whatIsGround;

        // Fast duration that tightens slightly at high speeds
        float speedFactor = ChunkManager.instance != null ? Mathf.Clamp01((ChunkManager.instance.chunksSpeed - 10f) / 25f) : 0f;
        float effectiveDuration = Mathf.Lerp(Mathf.Min(laneChangeDuration, 0.25f), minLaneChangeDuration, speedFactor);

        // Immediate side check before starting the move
        if (SideCast(rayDir, Mathf.Min(travelDist, sideRadius + sideCastSkin + 0.15f), sideMask, out RaycastHit immediateHit))
        {
            StartSideBounce_New(currentLane, immediateHit.distance, direction, effectiveDuration);
            return;
        }

        previousLane = currentLane;
        currentLane = targetLane;
        laneMoveStartX = startX;
        laneMoveTargetX = targetX;
        laneMoveElapsed = 0f;
        laneMoveDuration = Mathf.Max(0.05f, effectiveDuration);
        isChangingLane = true;
    }

    private void UpdateLaneMove_New()
    {
        if (!isChangingLane && !isBouncingBack) return;

        laneMoveElapsed += Time.fixedDeltaTime;
        float t = Mathf.Clamp01(laneMoveElapsed / laneMoveDuration);
        // OutQuad ease matching original feel
        float easedT = 1f - (1f - t) * (1f - t);
        float desiredX = Mathf.Lerp(laneMoveStartX, laneMoveTargetX, easedT);
        float deltaX = desiredX - rb.position.x;

        if (!isBouncingBack && Mathf.Abs(deltaX) > 0.0001f)
        {
            Vector3 moveDir = deltaX > 0f ? Vector3.right : Vector3.left;
            LayerMask sideMask = obstacleMask | whatIsGround;
            float checkDist = Mathf.Abs(deltaX) + sideCastSkin;

            if (SideCast(moveDir, checkDist, sideMask, out RaycastHit hit))
            {
                // Obstacle entered lane mid-switch -> stop before clipping and bounce back to previousLane
                float safeAdvance = Mathf.Max(0f, hit.distance - sideCastSkin);
                Vector3 contactPos = rb.position + moveDir * safeAdvance;
                rb.MovePosition(contactPos);

                StartSideBounce_New(previousLane, 0f, deltaX > 0f ? 1 : -1, laneMoveDuration);
                return;
            }
        }

        Vector3 nextPos = new Vector3(desiredX, rb.position.y, rb.position.z);
        rb.MovePosition(nextPos);

        if (t >= 1f)
        {
            rb.position = new Vector3(laneMoveTargetX, rb.position.y, rb.position.z);
            var v = rb.linearVelocity;
            rb.linearVelocity = new Vector3(0f, v.y, v.z);

            if (isBouncingBack)
            {
                isBouncingBack = false;
                stubmle = false;
                if (bounceFatal)
                {
                    bounceFatal = false;
                    Die();
                }
            }
            else
            {
                isChangingLane = false;
            }
        }
    }

    private void StartSideBounce_New(int returnLaneIndex, float hitDistance, int direction, float refDuration)
    {
        isChangingLane = false;
        isBouncingBack = true;
        stubmle = true;

        bounceFatal = OnSideHit();
        if (CameraShakeManager.instance != null)
            CameraShakeManager.instance.PlayBump();

        currentLane = returnLaneIndex;
        laneMoveStartX = rb.position.x;
        laneMoveTargetX = laneX[returnLaneIndex];
        laneMoveElapsed = 0f;
        float backDist = Mathf.Abs(laneMoveTargetX - laneMoveStartX);
        laneMoveDuration = Mathf.Clamp(backDist / 20f, 0.08f, refDuration);

        if (bounceFatal && backDist < 0.05f)
        {
            isBouncingBack = false;
            stubmle = false;
            bounceFatal = false;
            Die();
        }
    }

    // [ORIGINAL]
    private void ChangeLane_Original(int direction)
    {
        if (!isAllowToMove) return;
        if (stubmle) return;

        int targetLane = Mathf.Clamp(currentLane + direction, 0, laneX.Length - 1);
        if (targetLane == currentLane) return;

        float laneGap = Mathf.Abs(laneX[targetLane] - laneX[currentLane]);
        laneTween?.Kill();
        Vector3 rayDic = direction == 1 ? Vector3.right : Vector3.left;
        hitObsticle = Physics.Raycast(checkPos.position, rayDic, laneGap, whatIsGround);
        Vector3 end = new Vector3(rayDic.x * laneGap, rayDic.y, rayDic.z);
        Debug.DrawLine(checkPos.position, end, Color.red);
        if (hitObsticle)
        {

            if (SideCast(rayDic, laneGap, out RaycastHit hit))
            {
                bool fatal = OnSideHit();
                float distance = hit.distance;
                stubmle = true;
                Sequence seq = DOTween.Sequence();
                // الحساب الصحيح اولا احسب سرعة تغير الطريق ثم احسب المسافة و هكذا احصل على وقت اصح
                // (باستعمال معادلة: (السرعة = المسافة *الزمن
                float speed = laneGap / laneChangeDuration;

                float startX = rb.position.x;
                float targetX = laneX[currentLane] + distance * direction;
                float homeX = laneX[currentLane];

                float outTime = Mathf.Abs(targetX - startX) / speed;
                float backTime = Mathf.Abs(homeX - targetX) / speed;
                Debug.Log($"Hit {hit.collider.gameObject.name} laneGap = {laneGap} distance {hit.distance} outTime = {outTime} backTime {backTime}");
                seq.SetUpdate(UpdateType.Fixed);
                seq.Append(rb.DOMoveX(targetX, outTime)
                              .SetEase(Ease.OutQuad));
                seq.AppendCallback(() =>
                {
                    Debug.Log("Bumping");
                    CameraShakeManager.instance.PlayBump();
                });

                if (fatal)
                {

                    seq.OnComplete(Die);
                }
                else
                {
                    seq.Append(rb.DOMoveX(homeX, backTime)
                                 .SetEase(Ease.OutQuad))
                       .OnComplete(() => stubmle = false);

                }

            }
        }
        else
        {


            currentLane = targetLane;
            //قتل التويين الحيوان لابعاد البقز

            laneTween = rb.DOMoveX(laneX[currentLane], laneChangeDuration)
              .SetEase(Ease.OutQuad)
              .SetUpdate(UpdateType.Fixed)
              .OnComplete(() =>
              {
                  var p = rb.position;
                  rb.position = new Vector3(laneX[currentLane], p.y, p.z);
                  var v = rb.linearVelocity;
                  rb.linearVelocity = new Vector3(0f, v.y, v.z);
              });
        }

    }
    #endregion

    #region OLD Swipe L,R
    //private void HandleSwipeRight(object sender, EventArgs e)
    //{
    //    if (!isAllowToMove) return;

    //    // التحقق من موقع اللاعب الحالي ونقله للمسار الأيمن باستخدام rb.DOMoveX (لأداء فيزيائي أفضل)
    //    if (currentXPos < middleXPos)
    //    {
    //        rb.DOMoveX(middleXPos, 0.5f, false);
    //        currentXPos = middleXPos;
    //    }
    //    else if (currentXPos < rightXPos)
    //    {
    //        rb.DOMoveX(rightXPos, 0.5f, false);
    //        currentXPos = rightXPos;
    //    }
    //}

    //private void HandleSwipeLeft(object sender, EventArgs e)
    //{
    //    if (!isAllowToMove) return;

    //    // التحقق من موقع اللاعب الحالي ونقله للمسار الأيسر باستخدام rb.DOMoveX
    //    if (currentXPos > middleXPos)
    //    {
    //        rb.DOMoveX(middleXPos, 0.5f, false);
    //        currentXPos = middleXPos;
    //    }
    //    else if (currentXPos > leftXPos)
    //    {
    //        rb.DOMoveX(leftXPos, 0.5f, false);
    //        currentXPos = leftXPos;
    //    }
    //}

    #endregion
    Coroutine slideRoutine;
    private void HandleSwipeDown(object sender, EventArgs e)
    {
        // منع التزحلق إذا كان اللاعب يتزحلق مسبقاً أو غير مسموح له بالحركة
        if (!isAllowToMove || isSliding) return;

        // --- TOGGLE: Comment NEW and uncomment ORIGINAL to revert ---
        slideRoutine = StartCoroutine(SlideDown_New());
        // slideRoutine = StartCoroutine(SlideDown_Original());
    }
    void CancelSlide()
    {
        if (slideRoutine != null)
        {
            StopCoroutine(slideRoutine);
            slideRoutine = null;
        }

        // --- TOGGLE: Kill only slideFallTween so lane change isn't interrupted ---
        slideFallTween?.Kill();
        // rb.DOKill(); // [ORIGINAL] stop the DOMoveY fall tween from the slide
        isSliding = false;
        isSlideFalling = false;

        if (playerCollider != null)
        {
            playerCollider.height = originalColliderHeight;
            playerCollider.center = originalColliderCenter;
        }
    }
    void Update()
    {
        UpdateIdleRandomizer();

        if (!isAllowToMove) { return; }

        // --- TOGGLE: Tighter failsafe (y < 0) so player never sinks below the street ---
        if (transform.position.y < -0.05f)
        {
            transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
            if (rb != null && rb.linearVelocity.y < 0f)
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        }
        // [ORIGINAL]
        // if (transform.position.y < -5)
        // {
        //     transform.position = new Vector3(transform.position.x, 0, transform.position.z);
        // }
    }

    // [NEW] Physics-safe slide: preserves capsule bottom at feet, no DOMoveY/gravity conflict, clamps to ground/bus roof
    IEnumerator SlideDown_New()
    {
        isSliding = true;

        if (cachedJumpModified == null)
            cachedJumpModified = GetComponent<JumpModified>();

        if (playerAnimator != null)
        {
            playerAnimator.ResetTrigger("Run");
            playerAnimator.ResetTrigger("Jump");
            playerAnimator.SetTrigger("Slide");
        }

        // Keep bottom of capsule aligned with the original foot position so player never drops into floor
        if (playerCollider != null)
        {
            float originalBottom = originalColliderCenter.y - originalColliderHeight * 0.5f;
            playerCollider.height = slideColliderHeight;
            playerCollider.center = new Vector3(
                originalColliderCenter.x,
                originalBottom + slideColliderHeight * 0.5f,
                originalColliderCenter.z
            );
        }

        // If airborne, trigger controlled fast drop handled in FixedUpdate (no DOMoveY conflict)
        Vector3 rayOrigin = rb.position + Vector3.up * 0.6f;
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hitInfo, 15f, whatIsGround, QueryTriggerInteraction.Ignore))
        {
            if (rb.position.y > hitInfo.point.y + 0.08f)
            {
                isSlideFalling = true;
                if (cachedJumpModified != null)
                    cachedJumpModified.ResetVerticalVelocity();
                else if (rb != null)
                    rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            }
        }

        yield return new WaitForSeconds(slideDuration);

        isSlideFalling = false;

        if (playerCollider != null)
        {
            playerCollider.height = originalColliderHeight;
            playerCollider.center = originalColliderCenter;
        }
        GoBackToRunning();
        isSliding = false;
    }

    // [NEW] Runs inside FixedUpdate_New to drop fast when sliding in air and clamp safely above road/bus roofs
    private void UpdateSlideDrop_New()
    {
        if (!isSliding && !isSlideFalling) return;

        Vector3 pos = rb.position;
        Vector3 rayOrigin = pos + Vector3.up * 0.6f;

        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hitInfo, 15f, whatIsGround, QueryTriggerInteraction.Ignore))
        {
            float surfaceY = hitInfo.point.y;

            if (isSlideFalling)
            {
                float nextY = Mathf.MoveTowards(pos.y, surfaceY, slideFastDropSpeed * Time.fixedDeltaTime);
                rb.position = new Vector3(pos.x, nextY, pos.z);
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

                if (nextY <= surfaceY + 0.01f)
                {
                    rb.position = new Vector3(pos.x, surfaceY, pos.z);
                    isSlideFalling = false;
                    if (cachedJumpModified != null)
                        cachedJumpModified.ResetVerticalVelocity();
                }
            }
            else if (pos.y < surfaceY)
            {
                // Prevent sinking below road or bus roof while sliding
                rb.position = new Vector3(pos.x, surfaceY, pos.z);
                if (rb.linearVelocity.y < 0f)
                    rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                if (cachedJumpModified != null)
                    cachedJumpModified.ResetVerticalVelocity();
            }
        }
        else if (isSlideFalling)
        {
            float nextY = Mathf.Max(0f, pos.y - slideFastDropSpeed * Time.fixedDeltaTime);
            rb.position = new Vector3(pos.x, nextY, pos.z);
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            if (nextY <= 0.01f)
            {
                isSlideFalling = false;
                if (cachedJumpModified != null)
                    cachedJumpModified.ResetVerticalVelocity();
            }
        }
    }

    // [ORIGINAL]
    IEnumerator SlideDown_Original()
    {
        isSliding = true;

        // 1. إعادة ضبط كل الحركات وتشغيل حركة التزحلق
        if (playerAnimator != null)
        {
            playerAnimator.ResetTrigger("Run");
            playerAnimator.ResetTrigger("Jump");
            playerAnimator.SetTrigger("Slide");
        }

        // 2. تصغير المصادم لتفادي العقبات العالية
        if (playerCollider != null)
        {
            playerCollider.height = slideColliderHeight;
            playerCollider.center = slideColliderCenter;
        }

        // 3. إطلاق شعاع لاكتشاف الأرضية تحته (سواء كانت الأرض العادية أو سقف باص)
        if (Physics.Raycast(groundCheckPos.position, Vector3.down, out RaycastHit hitInfo, 10f, whatIsGround))
        {
            // النقطة المستهدفة هي مكان الاصطدام + 0.05 لرفع المجسم شعرة عن الأرض ومنع ارتداد الفيزياء
            float targetYPosition = hitInfo.point.y + 0.05f;

            // إذا كان اللاعب أعلى من الأرض بمسافة معينة (في وضع قفز مثلاً)
            if (transform.position.y > targetYPosition + 0.1f)
            {
                // تصفير السرعة العمودية لمنع تعارض الجاذبية مع حركة DOTween
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);

                // استخدام rb.DOMoveY بدلاً من transform.DOMoveY لمنع الاختراق الفيزيائي (Tunneling)
                slideFallTween?.Kill();
                slideFallTween = rb.DOMoveY(targetYPosition, fallDuration).SetEase(Ease.Linear).SetUpdate(UpdateType.Fixed);
            }
        }

        // 4. الانتظار حتى تنتهي مدة التزحلق (نفس مدة الأنيميشن تقريباً)
        yield return new WaitForSeconds(slideDuration);

        // 5. استرجاع الحجم الطبيعي للمصادم
        if (playerCollider != null)
        {
            playerCollider.height = originalColliderHeight;
            playerCollider.center = originalColliderCenter;
        }
        GoBackToRunning();
        isSliding = false;
    }

    // دالة لاسترجاع حالة الركض بشكل قسري (تُستدعى عادة من أنيميشن إيفنت أو عند الاصطدام)
    public void GoBackToRunning()
    {
        playerAnimator.SetTrigger("Run");
        playerAnimator.ResetTrigger("Slide");
        playerAnimator.ResetTrigger("Jump");

        // استرجاع الحجم الطبيعي للمصادم للحماية
        if (playerCollider != null)
        {
            playerCollider.height = originalColliderHeight;
            playerCollider.center = originalColliderCenter;
        }
    }
    #region Idle Randomization
    [Header("Idle Randomization")]
    public bool idleActive = true;
    [SerializeField] private string idleStateName = "Idle";
    [SerializeField] private string idleBlendParameter = "IdleBlend";
    [SerializeField] private int idleVariantCount = 3;
    [SerializeField] private int minIdleLoops = 1;
    [SerializeField] private int maxIdleLoops = 3;
    [SerializeField] private bool avoidRepeatIdle = true;

    private int idleBlendHash;
    private int currentIdleIndex = -1;
    private int idleLoopsLeft;
    private int lastIdleLoop;
    private bool wasInIdle;
    private int idleStateHash;

    void UpdateIdleRandomizer()
    {
        if (!idleActive || playerAnimator == null || !playerAnimator.enabled) return;

        AnimatorStateInfo info = playerAnimator.GetCurrentAnimatorStateInfo(0);

        if (!info.IsName(idleStateName))
        {
            wasInIdle = false;
            return;
        }

        if (playerAnimator.IsInTransition(0)) return;

        if (!wasInIdle)
        {
            wasInIdle = true;
            PickNewIdle();
            return;
        }

        if (info.normalizedTime < 1f) return;

        idleLoopsLeft--;

        if (idleLoopsLeft <= 0)
            PickNewIdle();     
        else
            RestartIdle();      
    }

    void RestartIdle()
    {
        playerAnimator.Play(idleStateHash, 0, 0f);
        playerAnimator.Update(0f);   
    }

    void PickNewIdle()
    {
        int next = UnityEngine.Random.Range(0, idleVariantCount);

        if (avoidRepeatIdle && idleVariantCount > 1 && currentIdleIndex >= 0)
        {
            next = UnityEngine.Random.Range(0, idleVariantCount - 1);
            if (next >= currentIdleIndex) next++;
        }

        currentIdleIndex = next;
        idleLoopsLeft = UnityEngine.Random.Range(minIdleLoops, maxIdleLoops + 1);

        float blendValue = idleVariantCount > 1 ? currentIdleIndex / (float)(idleVariantCount - 1) : 0f;
        playerAnimator.SetFloat(idleBlendHash, blendValue);
        RestartIdle();

        Debug.Log($"[Idle] Variant {currentIdleIndex}, {idleLoopsLeft} pass(es)");
    }
    #endregion

    // Claude Debug for side colliders
    void GetSideCapsule(Vector3 basePos, out Vector3 bottom, out Vector3 top)
    {
        float h = playerCollider != null ? playerCollider.height : height;
        bottom = basePos + Vector3.up * (sideStepHeight + sideRadius);
        top = basePos + Vector3.up * Mathf.Max(h - sideRadius, sideStepHeight + sideRadius);
    }
    void DrawCapsuleGizmo(Vector3 bottom, Vector3 top, float r)
    {
        Gizmos.DrawWireSphere(bottom, r);
        Gizmos.DrawWireSphere(top, r);
        // four lines connecting the two spheres so it reads as a capsule
        Gizmos.DrawLine(bottom + Vector3.right * r, top + Vector3.right * r);
        Gizmos.DrawLine(bottom + Vector3.left * r, top + Vector3.left * r);
        Gizmos.DrawLine(bottom + Vector3.forward * r, top + Vector3.forward * r);
        Gizmos.DrawLine(bottom + Vector3.back * r, top + Vector3.back * r);
    }
    //void OnDrawGizmosSelected()
    //{
    //    Vector3 basePos = rb != null ? rb.position : transform.position;

    //    // current position
    //    GetSideCapsule(basePos, out Vector3 b0, out Vector3 t0);
    //    Gizmos.color = Color.white;
    //    DrawCapsuleGizmo(b0, t0, sideRadius);

    //    // preview both directions
    //    for (int d = -1; d <= 1; d += 2)
    //    {
    //        int targetLane = Mathf.Clamp(currentLane + d, 0, laneX.Length - 1);
    //        if (targetLane == currentLane) continue;   // no lane that way

    //        float laneGap = Mathf.Abs(laneX[targetLane] - laneX[currentLane]);
    //        Vector3 dir = d == 1 ? Vector3.right : Vector3.left;

    //        bool didHit = Physics.CapsuleCast(b0, t0, sideRadius, dir, out RaycastHit hit,
    //                                          laneGap, obstacleMask, QueryTriggerInteraction.Ignore);

    //        float travel = didHit ? hit.distance : laneGap;
    //        Vector3 landPos = basePos + dir * travel;

    //        GetSideCapsule(landPos, out Vector3 b1, out Vector3 t1);

    //        Gizmos.color = didHit ? Color.red : Color.green;
    //        DrawCapsuleGizmo(b1, t1, sideRadius);
    //        Gizmos.DrawLine(b0, b1);   // path of the bottom sphere
    //        Gizmos.DrawLine(t0, t1);   // path of the top sphere

    //        if (didHit)
    //        {
    //            Gizmos.color = Color.yellow;
    //            Gizmos.DrawSphere(hit.point, 0.08f);
    //        }
    //    }
    //}


}
