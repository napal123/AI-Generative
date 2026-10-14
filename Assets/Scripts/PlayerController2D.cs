using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController2D : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("Kecepatan lari horizontal")]
    [SerializeField] private float moveSpeed = 8f;
    [Tooltip("Kelancaran akselerasi dan deselerasi (nilai lebih tinggi = lebih responsif)")]
    [SerializeField] private float acceleration = 50f;
    [SerializeField] private float deceleration = 60f;

    [Header("Batas Gerak Kiri & Kanan (Horizontal Limits)")]
    [Tooltip("Centang untuk mengaktifkan batas pergerakan agar pemain tidak bisa lewat")]
    [SerializeField] private bool useHorizontalLimits = true;
    [Tooltip("Batas posisi paling kiri (koordinat X)")]
    [SerializeField] private float minX = -8f;
    [Tooltip("Batas posisi paling kanan (koordinat X)")]
    [SerializeField] private float maxX = 8f;

    [Header("Jump Physics")]
    [Tooltip("Kekuatan lompatan")]
    [SerializeField] private float jumpForce = 14f;
    [Tooltip("Jumlah lompatan (1 = normal, 2 = double jump)")]
    [SerializeField] private int maxJumps = 1;
    [Tooltip("Pengali gravitasi saat karakter jatuh (memberikan rasa lompatan yang pas / tidak melayang)")]
    [SerializeField] private float fallMultiplier = 2.5f;
    [Tooltip("Pengali saat tombol lompat dilepas di tengah jalan (lompatan pendek jika tombol hanya ditekan sekilas)")]
    [SerializeField] private float lowJumpMultiplier = 2f;

    [Header("Platformer Game Feel (Juice)")]
    [Tooltip("Toleransi waktu untuk melompat setelah meninggalkan platform (Coyote Time)")]
    [SerializeField] private float coyoteTime = 0.15f;
    [Tooltip("Toleransi waktu tombol lompat ditekan sebelum menyentuh tanah (Jump Buffer)")]
    [SerializeField] private float jumpBufferTime = 0.15f;

    [Header("Ground Detection")]
    [Tooltip("Layer tanah/platform")]
    [SerializeField] private LayerMask groundLayer;
    [Tooltip("Objek kosong di kaki pemain untuk posisi cek tanah (opsional, jika kosong akan pakai offset otomatis)")]
    [SerializeField] private Transform groundCheckPoint;
    [Tooltip("Offset cek tanah jika groundCheckPoint tidak diisi")]
    [SerializeField] private Vector2 groundCheckOffset = new Vector2(0f, -0.9f);
    [Tooltip("Radius pengecekan tanah")]
    [SerializeField] private float groundCheckRadius = 0.25f;

    [Header("Animation & Visual (Opsional)")]
    [SerializeField] private Animator animator;
    [Tooltip("Beri centang jika ingin membalik sprite menggunakan SpriteRenderer.flipX (jika false, menggunakan transform.localScale)")]
    [SerializeField] private bool useSpriteFlipX = false;

    // Component References
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;

    // State Variables
    private float horizontalInput;
    private bool isGrounded;
    private int remainingJumps;
    private float coyoteCounter;
    private float jumpBufferCounter;
    private bool isFacingRight = true;

    // Animator Hashes untuk performa optimal
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");

    // Status apakah pergerakan pemain sedang dikunci (misal saat transisi gerbong)
    public bool IsMovementLocked { get; set; } = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        // Pastikan rotasi Z terkunci agar karakter tidak berguling
        rb.freezeRotation = true;
    }

    private void Start()
    {
        // Otomatis sinkronkan batas kiri & kanan pemain dengan gerbong tempat pemain berada
        InitializeCarriageLimits();
    }

    /// <summary>
    /// Mengatur batas horizontal pemain secara otomatis berdasarkan batas gerbong awal
    /// </summary>
    public void InitializeCarriageLimits()
    {
        // 1. Cari gerbong yang paling dekat atau melingkupi pemain saat ini
        TrainCarriage currentCarriage = null;
        TrainCarriage[] carriages = FindObjectsOfType<TrainCarriage>();

        float closestDist = float.MaxValue;
        foreach (var c in carriages)
        {
            if (c.BackgroundSprite != null)
            {
                Bounds b = c.BackgroundSprite.bounds;
                if (transform.position.x >= b.min.x - 2f && transform.position.x <= b.max.x + 2f)
                {
                    currentCarriage = c;
                    break;
                }
            }

            float dist = Mathf.Abs(c.transform.position.x - transform.position.x);
            if (dist < closestDist)
            {
                closestDist = dist;
                currentCarriage = c;
            }
        }

        if (currentCarriage != null)
        {
            currentCarriage.GetPlayerLimits(out float cMinX, out float cMaxX);
            SetHorizontalLimits(cMinX, cMaxX);
            Debug.Log($"[PlayerController2D] Batas gerak awal diatur dari {currentCarriage.CarriageName}: minX={cMinX:F2}, maxX={cMaxX:F2}");
            return;
        }

        // 2. Fallback: Cari SpriteRenderer background terdekat jika TrainCarriage belum ada
        SpriteRenderer[] srs = FindObjectsOfType<SpriteRenderer>();
        foreach (var sr in srs)
        {
            string sName = sr.gameObject.name.ToLower();
            if (sName.Contains("bg") || sName.Contains("background") || sName.Contains("kereta"))
            {
                Bounds b = sr.bounds;
                if (transform.position.x >= b.min.x - 2f && transform.position.x <= b.max.x + 2f)
                {
                    SetHorizontalLimits(b.min.x + 1f, b.max.x - 1f);
                    Debug.Log($"[PlayerController2D] Batas gerak awal diatur dari Sprite {sr.gameObject.name}: minX={minX:F2}, maxX={maxX:F2}");
                    return;
                }
            }
        }
    }

    private void Update()
    {
        // 0. Kunci input jika pop-up dialog/barang sedang terbuka atau saat transisi gerbong
        if (ItemPopupUI.IsOpen || IsMovementLocked)
        {
            horizontalInput = 0f;
            UpdateAnimations();
            return;
        }

        // 1. Baca input horizontal (-1 untuk kiri, 1 untuk kanan)
        horizontalInput = Input.GetAxisRaw("Horizontal");

        // 2. Cek apakah karakter menyentuh tanah
        CheckGround();

        // 3. Coyote Time logic
        if (isGrounded)
        {
            coyoteCounter = coyoteTime;
            remainingJumps = maxJumps;
        }
        else
        {
            coyoteCounter -= Time.deltaTime;
        }

        // 4. Jump Buffer logic
        if (Input.GetButtonDown("Jump"))
        {
            jumpBufferCounter = jumpBufferTime;
        }
        else
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        // 5. Eksekusi lompat
        if (jumpBufferCounter > 0f)
        {
            // Lompat dari tanah / masih dalam durasi coyote time
            if (coyoteCounter > 0f)
            {
                Jump();
                jumpBufferCounter = 0f;
            }
            // Double jump saat di udara
            else if (remainingJumps > 1)
            {
                Jump();
                jumpBufferCounter = 0f;
            }
        }

        // 6. Flip karakter sesuai arah hadap
        HandleFlip();

        // 7. Update animasi jika Animator terpasang
        UpdateAnimations();
    }

    private void FixedUpdate()
    {
        // Gerakan horizontal yang halus dan responsif
        ApplyMovement();

        // Pengaturan gravitasi lompatan (Better Jump Physics)
        ApplyJumpPhysics();
    }

    private void ApplyMovement()
    {
        if (IsMovementLocked)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            return;
        }

        float currentInput = horizontalInput;

        // Cegah akselerasi jika pemain sudah berada di tepi batas
        if (useHorizontalLimits)
        {
            if (transform.position.x <= minX && currentInput < 0) currentInput = 0;
            if (transform.position.x >= maxX && currentInput > 0) currentInput = 0;
        }

        float targetSpeed = currentInput * moveSpeed;
        float speedDiff = targetSpeed - rb.velocity.x;
        float accelRate = (Mathf.Abs(targetSpeed) > 0.01f) ? acceleration : deceleration;

        float movement = speedDiff * accelRate * Time.fixedDeltaTime;
        rb.velocity = new Vector2(rb.velocity.x + movement, rb.velocity.y);

        // Kunci posisi pemain agar tidak pernah menembus batas kiri dan kanan
        if (useHorizontalLimits)
        {
            float clampedX = Mathf.Clamp(transform.position.x, minX, maxX);
            if (Mathf.Abs(transform.position.x - clampedX) > 0.001f)
            {
                transform.position = new Vector3(clampedX, transform.position.y, transform.position.z);
                rb.velocity = new Vector2(0f, rb.velocity.y);
            }
        }
    }

    private void ApplyJumpPhysics()
    {
        // Jika karakter sedang jatuh, tingkatkan tarikan gravitasi agar responsif
        if (rb.velocity.y < 0)
        {
            rb.velocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1f) * Time.fixedDeltaTime;
        }
        // Jika tombol lompat dilepas saat sedang naik (low jump)
        else if (rb.velocity.y > 0 && !Input.GetButton("Jump"))
        {
            rb.velocity += Vector2.up * Physics2D.gravity.y * (lowJumpMultiplier - 1f) * Time.fixedDeltaTime;
        }
    }

    private void Jump()
    {
        // Reset kecepatan vertikal agar lompatan terasa konsisten
        rb.velocity = new Vector2(rb.velocity.x, jumpForce);
        coyoteCounter = 0f;
        remainingJumps--;
    }

    private void CheckGround()
    {
        Vector2 checkPos = GetGroundCheckPosition();
        isGrounded = Physics2D.OverlapCircle(checkPos, groundCheckRadius, groundLayer);
    }

    private Vector2 GetGroundCheckPosition()
    {
        if (groundCheckPoint != null)
        {
            return groundCheckPoint.position;
        }
        return (Vector2)transform.position + groundCheckOffset;
    }

    private void HandleFlip()
    {
        if (horizontalInput > 0.01f && !isFacingRight)
        {
            Flip();
        }
        else if (horizontalInput < -0.01f && isFacingRight)
        {
            Flip();
        }
    }

    private void Flip()
    {
        isFacingRight = !isFacingRight;

        if (useSpriteFlipX && spriteRenderer != null)
        {
            spriteRenderer.flipX = !isFacingRight;
        }
        else
        {
            // Membalik orientasi menggunakan scale X (ikut membalik child object)
            Vector3 currentScale = transform.localScale;
            currentScale.x *= -1f;
            transform.localScale = currentScale;
        }
    }

    private void UpdateAnimations()
    {
        if (animator == null) return;

        animator.SetFloat(SpeedHash, Mathf.Abs(horizontalInput));
        animator.SetBool(IsGroundedHash, isGrounded);
        animator.SetFloat(VerticalVelocityHash, rb.velocity.y);
    }

    // Menampilkan lingkaran deteksi tanah dan batas gerak di Scene View
    private void OnDrawGizmosSelected()
    {
        // 1. Lingkaran deteksi tanah
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Vector2 checkPos = (groundCheckPoint != null) 
            ? (Vector2)groundCheckPoint.position 
            : (Vector2)transform.position + groundCheckOffset;

        Gizmos.DrawWireSphere(checkPos, groundCheckRadius);

        // 2. Garis batas kiri dan kanan (warna kuning)
        if (useHorizontalLimits)
        {
            Gizmos.color = Color.yellow;
            float currentY = transform.position.y;
            // Garis batas kiri (minX)
            Gizmos.DrawLine(new Vector3(minX, currentY - 5f, 0), new Vector3(minX, currentY + 5f, 0));
            // Garis batas kanan (maxX)
            Gizmos.DrawLine(new Vector3(maxX, currentY - 5f, 0), new Vector3(maxX, currentY + 5f, 0));
        }
    }

    /// <summary>
    /// Mengatur batas pergerakan horizontal (minX dan maxX) untuk gerbong yang sedang dimasuki
    /// </summary>
    public void SetHorizontalLimits(float newMinX, float newMaxX)
    {
        minX = newMinX;
        maxX = newMaxX;
        useHorizontalLimits = true;
    }

    /// <summary>
    /// Memindahkan pemain secara instan ke koordinat target (misal saat melewati pintu gerbong)
    /// </summary>
    public void Teleport(Vector3 targetPos)
    {
        transform.position = targetPos;
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
        }
    }
}
