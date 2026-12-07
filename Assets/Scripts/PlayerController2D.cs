using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController2D : MonoBehaviour
{
    public enum PlayerLimitMode
    {
        [Tooltip("Gunakan Min X dan Max X di bawah sebagai jarak/offset dari tengah gerbong aktif (otomatis berlaku ke semua gerbong dan nilai Anda TIDAK AKAN di-reset saat Play!)")]
        CarriageOffset,

        [Tooltip("Batas manual absolut (koordinat World X tetap). Nilai tidak akan berubah.")]
        ManualWorldCoordinates,

        [Tooltip("Batas dibaca otomatis dari TrainCarriage di masing-masing gerbong.")]
        FromTrainCarriage
    }

    [Header("Movement")]
    [Tooltip("Kecepatan lari horizontal")]
    [SerializeField] private float moveSpeed = 8f;
    [Tooltip("Kelancaran akselerasi dan deselerasi (nilai lebih tinggi = lebih responsif)")]
    [SerializeField] private float acceleration = 50f;
    [SerializeField] private float deceleration = 60f;

    [Header("Batas Gerak Kiri & Kanan (Horizontal Limits)")]
    [Tooltip("Centang untuk mengaktifkan batas pergerakan agar pemain tidak bisa lewat")]
    [SerializeField] private bool useHorizontalLimits = true;

    [Tooltip("Cara penentuan batas gerak pemain:\n" +
             "• CarriageOffset (Direkomendasikan): Min X & Max X di bawah dihitung dari tengah gerbong saat ini. Angka Anda tidak akan pernah di-reset!\n" +
             "• ManualWorldCoordinates: Menggunakan Min X & Max X sebagai koordinat world absolut (tetap).\n" +
             "• FromTrainCarriage: Mengambil batas gerak dari komponen TrainCarriage di setiap gerbong.")]
    [SerializeField] private PlayerLimitMode limitMode = PlayerLimitMode.CarriageOffset;

    [Tooltip("Batas posisi paling kiri (jarak dari tengah gerbong jika mode CarriageOffset, atau koordinat world X jika Manual)")]
    [SerializeField] private float minX = -5.5f;

    [Tooltip("Batas posisi paling kanan (jarak dari tengah gerbong jika mode CarriageOffset, atau koordinat world X jika Manual)")]
    [SerializeField] private float maxX = 5.5f;

    [Tooltip("Gerbong aktif tempat pemain berada saat ini")]
    [SerializeField] private TrainCarriage currentCarriage;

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
    public void SetMovementLocked(bool locked) => IsMovementLocked = locked;

    public float MinX { get => minX; set => minX = value; }
    public float MaxX { get => maxX; set => maxX = value; }
    public bool UseHorizontalLimits { get => useHorizontalLimits; set => useHorizontalLimits = value; }
    public PlayerLimitMode LimitMode { get => limitMode; set => limitMode = value; }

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
    /// Menghitung batas koordinat world X pergerakan pemain saat ini
    /// </summary>
    public void GetCurrentLimits(out float activeMinX, out float activeMaxX)
    {
        TrainCarriage carriage = currentCarriage != null ? currentCarriage : FindCarriageForTarget();

        // 1. Setiap gerbong memiliki batas gerak masing-masing yang diatur di komponen TrainCarriage gerbong tersebut.
        // Jika pemain berada di dalam gerbong, selalu gunakan batas dari gerbong aktif!
        if (carriage != null)
        {
            carriage.GetPlayerLimits(out activeMinX, out activeMaxX);
            return;
        }

        // 2. Fallback jika pemain berada di luar gerbong apapun:
        if (limitMode == PlayerLimitMode.ManualWorldCoordinates)
        {
            activeMinX = minX;
            activeMaxX = maxX;
        }
        else
        {
            float cX = transform.position.x;
            activeMinX = cX + minX;
            activeMaxX = cX + maxX;
        }

        if (activeMinX > activeMaxX)
        {
            float temp = activeMinX;
            activeMinX = activeMaxX;
            activeMaxX = temp;
        }
    }

    /// <summary>
    /// Mengatur batas horizontal pemain secara otomatis berdasarkan gerbong awal
    /// </summary>
    public void InitializeCarriageLimits()
    {
        currentCarriage = FindCarriageForTarget();

        // Hanya perbarui nilai minX & maxX jika mode FromTrainCarriage aktif!
        // Jika mode CarriageOffset atau ManualWorldCoordinates, nilai yang diketik user di Inspector TETAP AMAN dan TIDAK DIUBAH!
        if (limitMode == PlayerLimitMode.FromTrainCarriage && currentCarriage != null)
        {
            currentCarriage.GetPlayerLimits(out minX, out maxX);
        }

        GetCurrentLimits(out float activeMinX, out float activeMaxX);
        Debug.Log($"[PlayerController2D] Batas gerak aktif: minX={activeMinX:F2}, maxX={activeMaxX:F2} (Mode: {limitMode})");
    }

    /// <summary>
    /// Mencari gerbong terdekat atau yang sedang ditempati pemain
    /// </summary>
    public TrainCarriage FindCarriageForTarget()
    {
        TrainCarriage[] carriages = FindObjectsOfType<TrainCarriage>();
        if (carriages == null || carriages.Length == 0) return null;

        // 1. Cek apakah posisi berada di dalam bounds background salah satu gerbong
        foreach (var c in carriages)
        {
            if (c == null) continue;
            SpriteRenderer bg = c.BackgroundSprite;
            if (bg != null)
            {
                Bounds b = bg.bounds;
                if (transform.position.x >= b.min.x - 4f && transform.position.x <= b.max.x + 4f)
                {
                    return c;
                }
            }
        }

        // 2. Fallback: Cari gerbong terdekat berdasarkan jarak horizontal
        TrainCarriage bestCarriage = null;
        float closestDist = float.MaxValue;
        foreach (var c in carriages)
        {
            if (c == null) continue;
            SpriteRenderer bg = c.BackgroundSprite;
            float cx = (bg != null) ? bg.bounds.center.x : c.transform.position.x;
            float dist = Mathf.Abs(cx - transform.position.x);
            if (dist < closestDist)
            {
                closestDist = dist;
                bestCarriage = c;
            }
        }

        return bestCarriage;
    }

    /// <summary>
    /// Memperbarui gerbong aktif pemain saat berpindah gerbong
    /// </summary>
    public void SetCarriage(TrainCarriage newCarriage)
    {
        if (newCarriage == null) return;

        TrainCarriage oldCarriage = (currentCarriage != null) ? currentCarriage : FindCarriageForTarget();
        currentCarriage = newCarriage;

        if (limitMode == PlayerLimitMode.FromTrainCarriage)
        {
            newCarriage.GetPlayerLimits(out minX, out maxX);
        }
        else if (limitMode == PlayerLimitMode.ManualWorldCoordinates)
        {
            // Jika memilih Manual World Coordinates, saat berpindah gerbong sesuaikan batas dunia dengan gerbong baru
            if (oldCarriage != null && oldCarriage != newCarriage)
            {
                float oldCenterX = (oldCarriage.BackgroundSprite != null) ? oldCarriage.BackgroundSprite.bounds.center.x : oldCarriage.transform.position.x;
                float newCenterX = (newCarriage.BackgroundSprite != null) ? newCarriage.BackgroundSprite.bounds.center.x : newCarriage.transform.position.x;
                float delta = newCenterX - oldCenterX;
                minX += delta;
                maxX += delta;
                Debug.Log($"[PlayerController2D] Batas World Manual disesuaikan ke gerbong baru: minX={minX:F2}, maxX={maxX:F2} (delta={delta:F2})");
            }
        }

        GetCurrentLimits(out float activeMinX, out float activeMaxX);
        Debug.Log($"[PlayerController2D] Pindah gerbong ke {newCarriage.CarriageName}: Batas aktif [{activeMinX:F2}, {activeMaxX:F2}]");

        if (oldCarriage != null && oldCarriage != newCarriage && GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.SetCarriagesExplored(true);
        }
    }

    private void Update()
    {
        // 0. Kunci input jika main menu, cutscene, stealth hide, atau pop-up sedang terbuka
        if (MainMenuUI.IsOpen || OpeningCutsceneUI.IsPlaying || StealthHideManager.IsHiding ||
            ItemPopupUI.IsOpen || NPCDialogueUI.IsOpen || DetectiveNotebookUI.IsOpen ||
            SuitcaseLockUI.IsOpen || WireCutMinigameUI.IsOpen || EngineLockMinigameUI.IsOpen ||
            GameEndingUI.IsOpen || IsMovementLocked)
        {
            horizontalInput = 0f;
            UpdateAnimations();
            return;
        }

        // 1. Baca input horizontal (-1 untuk kiri, 1 untuk kanan)
        horizontalInput = Input.GetAxisRaw("Horizontal");

        // 2. Pengecekan tanah
        CheckGrounded();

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
        // Pengaman otomatis jika posisi pemain pindah jauh (misal lewat teleportasi)
        if (currentCarriage != null)
        {
            float cX = (currentCarriage.BackgroundSprite != null) 
                ? currentCarriage.BackgroundSprite.bounds.center.x 
                : currentCarriage.transform.position.x;
            if (Mathf.Abs(transform.position.x - cX) > 18f)
            {
                TrainCarriage detected = FindCarriageForTarget();
                if (detected != null && detected != currentCarriage)
                {
                    SetCarriage(detected);
                }
            }
        }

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
            GetCurrentLimits(out float curMinX, out float curMaxX);
            if (transform.position.x <= curMinX && currentInput < 0) currentInput = 0;
            if (transform.position.x >= curMaxX && currentInput > 0) currentInput = 0;
        }

        float targetSpeed = currentInput * moveSpeed;
        float speedDiff = targetSpeed - rb.velocity.x;
        float accelRate = (Mathf.Abs(targetSpeed) > 0.01f) ? acceleration : deceleration;

        float movement = speedDiff * accelRate * Time.fixedDeltaTime;
        rb.velocity = new Vector2(rb.velocity.x + movement, rb.velocity.y);

        // Kunci posisi pemain agar tidak pernah menembus batas kiri dan kanan
        if (useHorizontalLimits)
        {
            GetCurrentLimits(out float curMinX, out float curMaxX);
            float clampedX = Mathf.Clamp(transform.position.x, curMinX, curMaxX);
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
        rb.velocity = new Vector2(rb.velocity.x, jumpForce);
        remainingJumps--;
        coyoteCounter = 0f;
    }

    private void CheckGrounded()
    {
        Vector2 checkPos = (groundCheckPoint != null) 
            ? (Vector2)groundCheckPoint.position 
            : (Vector2)transform.position + groundCheckOffset;

        // Jika groundLayer belum di-assign (0 / Nothing), fallback deteksi semua collider kecuali pemain sendiri
        if (groundLayer.value == 0)
        {
            Collider2D col = Physics2D.OverlapCircle(checkPos, groundCheckRadius);
            isGrounded = (col != null && col.gameObject != gameObject && !col.isTrigger);
        }
        else
        {
            isGrounded = Physics2D.OverlapCircle(checkPos, groundCheckRadius, groundLayer);
        }
    }

    private void HandleFlip()
    {
        if (horizontalInput > 0 && !isFacingRight)
        {
            Flip();
        }
        else if (horizontalInput < 0 && isFacingRight)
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
            Vector3 currentScale = transform.localScale;
            currentScale.x = Mathf.Abs(currentScale.x) * (isFacingRight ? 1 : -1);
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
            GetCurrentLimits(out float activeMinX, out float activeMaxX);

            // Garis batas kiri
            Gizmos.DrawLine(new Vector3(activeMinX, currentY - 5f, 0), new Vector3(activeMinX, currentY + 5f, 0));
            // Garis batas kanan
            Gizmos.DrawLine(new Vector3(activeMaxX, currentY - 5f, 0), new Vector3(activeMaxX, currentY + 5f, 0));
            // Garis penghubung
            Gizmos.DrawLine(new Vector3(activeMinX, currentY, 0), new Vector3(activeMaxX, currentY, 0));
        }
    }

    /// <summary>
    /// Mengatur batas pergerakan horizontal (minX dan maxX) untuk gerbong yang sedang dimasuki (kompatibilitas backward)
    /// </summary>
    public void SetHorizontalLimits(float newMinX, float newMaxX)
    {
        if (limitMode == PlayerLimitMode.FromTrainCarriage)
        {
            minX = newMinX;
            maxX = newMaxX;
        }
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
