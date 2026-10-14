using UnityEngine;

/// <summary>
/// Mengontrol kamera 2D agar mengikuti pemain secara mulus dengan batas deadzone,
/// serta memiliki BATAS KIRI dan KANAN (Camera Clamping).
/// Saat kamera mencapai batas kiri/kanan, kamera akan berhenti sehingga karakter
/// dapat berjalan hingga ke ujung pinggir layar kamera (tidak selalu terkunci di tengah).
/// </summary>
public class CameraFollow2D : MonoBehaviour
{
    public enum CameraClampMode
    {
        [Tooltip("Otomatis membaca batas kamera dari TrainCarriage aktif di scene")]
        AutoCarriage,
        [Tooltip("Gunakan batas manual Min Camera X dan Max Camera X")]
        Manual
    }

    [Header("Target Pemain")]
    [Tooltip("Transform karakter Player yang akan diikuti")]
    [SerializeField] private Transform target;

    [Header("Batas Pinggir Layar (Deadzone)")]
    [Tooltip("Jarak toleransi horizontal dari tengah kamera sebelum kamera mulai bergerak. Nilai lebih kecil (misal 0.8) membuat kamera lebih responsif")]
    [SerializeField] private float horizontalDeadzone = 0.8f;
    [Tooltip("Jarak toleransi vertikal dari tengah kamera (hanya berlaku jika Lock Y Axis dimatikan)")]
    [SerializeField] private float verticalDeadzone = 1.5f;

    [Header("Penguncian Sumbu Y (Kamera Tetap Datar)")]
    [Tooltip("Centang ini agar kamera HANYA bergerak ke kiri-kanan dan posisi Y TIDAK berubah turun-naik")]
    [SerializeField] private bool lockYAxis = true;
    [Tooltip("Ketinggian Y tetap. Centang 'Use Scene Camera Y' di bawah jika ingin otomatis memakai posisi Y kamera saat ini.")]
    [SerializeField] private float fixedYPosition = 0f;
    [Tooltip("Otomatis gunakan posisi Y kamera saat ini di Scene sebagai posisi tetap")]
    [SerializeField] private bool useSceneCameraY = true;

    [Header("Kehalusan Gerakan (Smooth Damp)")]
    [Tooltip("Waktu transisi kamera saat bergulir (nilai lebih kecil = lebih cepat/responsif)")]
    [SerializeField] private float smoothTime = 0.25f;
    [Tooltip("Offset posisi kamera (Z wajib bernilai minus, misal -10)")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

    [Header("Batas Gerak Kamera (Batas Kiri & Kanan)")]
    [Tooltip("Aktifkan batas kiri & kanan kamera agar kamera berhenti di batas tertentu dan karakter bisa mencapai ujung layar")]
    [SerializeField] private bool clampCamera = true;

    [Tooltip("Mode pembatasan kamera:\n" +
             "• AutoCarriage: Otomatis membaca batas dari gerbong aktif (TrainCarriage)\n" +
             "• Manual: Menggunakan nilai Min Camera X & Max Camera X di bawah")]
    [SerializeField] private CameraClampMode clampMode = CameraClampMode.AutoCarriage;

    [Tooltip("Batas paling kiri kamera (koordinat world X)")]
    [SerializeField] private float minCameraX = -2.5f;

    [Tooltip("Batas paling kanan kamera (koordinat world X)")]
    [SerializeField] private float maxCameraX = 1.5f;

    [Tooltip("Gerbong aktif tempat kamera berada saat ini")]
    [SerializeField] private TrainCarriage currentCarriage;

    [Tooltip("Background sprite untuk batas vertikal / fallback")]
    [SerializeField] private SpriteRenderer backgroundSprite;

    [Header("Resolusi & Rasio Layar (1920 x 1080)")]
    [Tooltip("Otomatis sesuaikan ukuran kamera agar pas dengan 1920x1080")]
    [SerializeField] private bool autoFit1080p = true;
    [Tooltip("Pixels Per Unit pada sprite gambar (default Unity: 100)")]
    [SerializeField] private float pixelsPerUnit = 100f;
    [Tooltip("Kunci rasio 16:9 (Letterbox/Pillarbox hitam jika layar berbeda)")]
    [SerializeField] private bool enforce16by9Ratio = true;

    private Camera cam;
    private Vector3 currentVelocity;
    private Vector3 desiredPosition;

    public float MinCameraX => minCameraX;
    public float MaxCameraX => maxCameraX;
    public bool ClampCamera { get => clampCamera; set => clampCamera = value; }

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam != null && cam.orthographic)
        {
            ApplyCameraResolution();
        }
    }

    public void ApplyCameraResolution()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (cam == null) return;

        // 1. Hitung Orthographic Size untuk resolusi tinggi 1080p
        if (autoFit1080p)
        {
            cam.orthographicSize = (1080f / Mathf.Max(1f, pixelsPerUnit)) / 2f;
        }

        // 2. Kunci aspek rasio ke 16:9 (1920 x 1080)
        if (enforce16by9Ratio)
        {
            float targetAspect = 1920f / 1080f; // 16:9
            float windowAspect = (float)Screen.width / (float)Screen.height;
            float scaleHeight = windowAspect / targetAspect;

            if (scaleHeight < 1.0f)
            {
                Rect rect = cam.rect;
                rect.width = 1.0f;
                rect.height = scaleHeight;
                rect.x = 0;
                rect.y = (1.0f - scaleHeight) / 2.0f;
                cam.rect = rect;
            }
            else
            {
                float scaleWidth = 1.0f / scaleHeight;
                Rect rect = cam.rect;
                rect.width = scaleWidth;
                rect.height = 1.0f;
                rect.x = (1.0f - scaleWidth) / 2.0f;
                rect.y = 0;
                cam.rect = rect;
            }
        }
    }

    private void OnValidate()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (cam != null && cam.orthographic && autoFit1080p)
        {
            cam.orthographicSize = (1080f / Mathf.Max(1f, pixelsPerUnit)) / 2f;
        }
    }

    private void Start()
    {
        // 1. Simpan posisi Y awal kamera dari Scene jika useSceneCameraY aktif
        if (useSceneCameraY)
        {
            fixedYPosition = transform.position.y;
        }

        // 2. Cari otomatis target Player jika belum di-assign di Inspector
        if (target == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj == null)
            {
                PlayerController2D controller = FindObjectOfType<PlayerController2D>();
                if (controller != null) playerObj = controller.gameObject;
            }

            if (playerObj != null) target = playerObj.transform;
        }

        // 3. Cari otomatis gerbong aktif dan update batas kamera
        if (clampMode == CameraClampMode.AutoCarriage)
        {
            if (currentCarriage == null)
            {
                currentCarriage = FindCarriageForTarget();
            }

            if (currentCarriage != null)
            {
                UpdateLimitsFromCarriage(currentCarriage);
            }
        }

        // 4. Inisialisasi posisi awal kamera
        float startY = lockYAxis ? fixedYPosition : (target != null ? target.position.y + offset.y : transform.position.y);
        float startX = (target != null) ? target.position.x + offset.x : transform.position.x;

        ClampCameraPosition(ref startX, ref startY);

        desiredPosition = new Vector3(startX, startY, offset.z);
        transform.position = desiredPosition;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 currentPos = transform.position;

        // 1. Hitung selisih posisi target dengan pusat kamera
        float deltaX = target.position.x - (currentPos.x - offset.x);
        float deltaY = target.position.y - (currentPos.y - offset.y);

        float targetX = currentPos.x;
        float targetY = lockYAxis ? fixedYPosition : currentPos.y;

        // 2. Jika pemain melewati batas pinggir horizontal (deadzone), kamera mulai bergulir
        if (Mathf.Abs(deltaX) > horizontalDeadzone)
        {
            targetX = target.position.x + offset.x - (Mathf.Sign(deltaX) * horizontalDeadzone);
        }

        // 3. Geser vertikal HANYA jika lockYAxis dinonaktifkan
        if (!lockYAxis && Mathf.Abs(deltaY) > verticalDeadzone)
        {
            targetY = target.position.y + offset.y - (Mathf.Sign(deltaY) * verticalDeadzone);
        }

        // 4. Batasi posisi kamera (Camera Clamping)
        // Saat targetX mencapai minCameraX atau maxCameraX, kamera BERHENTI bergerak.
        // Pemain akan terus bergerak mendekati tepi layar kamera.
        ClampCameraPosition(ref targetX, ref targetY);

        desiredPosition = new Vector3(targetX, targetY, offset.z);

        // 5. Pergerakan halus menggunakan SmoothDamp
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref currentVelocity, smoothTime);
    }

    /// <summary>
    /// Membatasi pergerakan posisi X dan Y kamera agar tidak melebihi batas yang ditentukan
    /// </summary>
    private void ClampCameraPosition(ref float targetX, ref float targetY)
    {
        if (!clampCamera) return;

        // Kunci posisi X pada rentang [minCameraX, maxCameraX]
        if (minCameraX <= maxCameraX)
        {
            targetX = Mathf.Clamp(targetX, minCameraX, maxCameraX);
        }
        else
        {
            targetX = (minCameraX + maxCameraX) * 0.5f;
        }

        // Kunci posisi Y jika lockYAxis dinonaktifkan dan ada backgroundSprite
        if (!lockYAxis && backgroundSprite != null)
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (cam != null)
            {
                float camHalfHeight = cam.orthographicSize;
                Bounds bgBounds = backgroundSprite.bounds;
                float minAllowedY = bgBounds.min.y + camHalfHeight;
                float maxAllowedY = bgBounds.max.y - camHalfHeight;

                if (minAllowedY >= maxAllowedY)
                {
                    targetY = bgBounds.center.y;
                }
                else
                {
                    targetY = Mathf.Clamp(targetY, minAllowedY, maxAllowedY);
                }
            }
        }
    }

    /// <summary>
    /// Mencari TrainCarriage terdekat atau yang sedang ditempati oleh target saat ini
    /// </summary>
    private TrainCarriage FindCarriageForTarget()
    {
        TrainCarriage[] carriages = FindObjectsOfType<TrainCarriage>();
        if (carriages == null || carriages.Length == 0) return null;

        Vector3 targetPos = (target != null) ? target.position : transform.position;

        TrainCarriage bestCarriage = null;
        float closestDist = float.MaxValue;

        foreach (var c in carriages)
        {
            if (c.BackgroundSprite != null)
            {
                Bounds b = c.BackgroundSprite.bounds;
                if (targetPos.x >= b.min.x - 2f && targetPos.x <= b.max.x + 2f)
                {
                    return c;
                }
            }

            float dist = Mathf.Abs(c.transform.position.x - targetPos.x);
            if (dist < closestDist)
            {
                closestDist = dist;
                bestCarriage = c;
            }
        }

        return bestCarriage;
    }

    /// <summary>
    /// Memperbarui batas gerak kamera dari komponen TrainCarriage
    /// </summary>
    public void UpdateLimitsFromCarriage(TrainCarriage carriage)
    {
        if (carriage == null) return;
        currentCarriage = carriage;

        if (carriage.BackgroundSprite != null)
        {
            backgroundSprite = carriage.BackgroundSprite;
        }

        if (cam == null) cam = GetComponent<Camera>();
        carriage.GetCameraLimits(cam, out minCameraX, out maxCameraX);

        Debug.Log($"[CameraFollow2D] Batas kamera diperbarui dari {carriage.CarriageName}: minX={minCameraX:F2}, maxX={maxCameraX:F2}");
    }

    /// <summary>
    /// Memperbarui gerbong aktif dan menyinkronkan batas kiri & kanan kamera
    /// </summary>
    public void SetCarriage(TrainCarriage newCarriage)
    {
        if (newCarriage == null) return;
        currentCarriage = newCarriage;

        if (clampMode == CameraClampMode.AutoCarriage)
        {
            UpdateLimitsFromCarriage(newCarriage);
        }
        else if (newCarriage.BackgroundSprite != null)
        {
            backgroundSprite = newCarriage.BackgroundSprite;
        }
    }

    /// <summary>
    /// Mengatur batas kamera secara manual
    /// </summary>
    public void SetCameraLimits(float minX, float maxX)
    {
        minCameraX = minX;
        maxCameraX = maxX;
        clampCamera = true;
    }

    /// <summary>
    /// Memperbarui background pembatas kamera ke gerbong yang baru dimasuki (kompatibilitas backward)
    /// </summary>
    public void SetBackground(SpriteRenderer newBg)
    {
        backgroundSprite = newBg;
        if (newBg != null)
        {
            TrainCarriage carriage = newBg.GetComponentInParent<TrainCarriage>();
            if (carriage != null)
            {
                SetCarriage(carriage);
            }
        }
    }

    /// <summary>
    /// Mengatur batas manual kamera jika gerbong tidak memiliki background sprite terpisah
    /// </summary>
    public void SetManualBounds(float minX, float maxX)
    {
        SetCameraLimits(minX, maxX);
        clampMode = CameraClampMode.Manual;
    }

    /// <summary>
    /// Menempatkan kamera secara instan ke posisi target tanpa animasi geser lambat (SmoothDamp)
    /// Sangat penting dipanggil saat layar hitam ketika pindah gerbong!
    /// </summary>
    public void SnapToTarget()
    {
        if (target == null) return;
        float startY = lockYAxis ? fixedYPosition : target.position.y + offset.y;
        float startX = target.position.x + offset.x;

        ClampCameraPosition(ref startX, ref startY);

        desiredPosition = new Vector3(startX, startY, offset.z);
        transform.position = desiredPosition;
        currentVelocity = Vector3.zero;

        // Beritahu ParallaxBackground agar tidak mengira teleportasi kamera sebagai gerakan gulir
        ParallaxBackground[] parallaxes = FindObjectsOfType<ParallaxBackground>();
        foreach (var p in parallaxes)
        {
            if (p != null) p.ResetCameraTracking(transform.position);
        }
    }

    // Menampilkan visual batas kamera dan deadzone di Scene View
    private void OnDrawGizmosSelected()
    {
        // 1. Kotak Deadzone (Biru muda / Cyan)
        Gizmos.color = new Color(0f, 1f, 1f, 0.4f);
        Vector3 center = transform.position - new Vector3(0, 0, transform.position.z);
        Gizmos.DrawWireCube(center, new Vector3(horizontalDeadzone * 2f, verticalDeadzone * 2f, 0.1f));

        // 2. Garis Batas Kamera Kiri & Kanan (Kuning / Oranye)
        if (clampCamera)
        {
            float currentY = transform.position.y;

            // Batas Kiri Kamera
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.9f);
            Gizmos.DrawLine(new Vector3(minCameraX, currentY - 6f, 0), new Vector3(minCameraX, currentY + 6f, 0));

            // Batas Kanan Kamera
            Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.9f);
            Gizmos.DrawLine(new Vector3(maxCameraX, currentY - 6f, 0), new Vector3(maxCameraX, currentY + 6f, 0));

            // Garis Penghubung Rentang Kamera
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(new Vector3(minCameraX, currentY, 0), new Vector3(maxCameraX, currentY, 0));

            // Tampilkan frame view kamera di posisi batas mentok kiri dan mentok kanan
            Camera c = (cam != null) ? cam : GetComponent<Camera>();
            if (c != null && c.orthographic)
            {
                float h = c.orthographicSize * 2f;
                float w = h * c.aspect;

                // Frame kamera saat mentok di kiri
                Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.25f);
                Gizmos.DrawWireCube(new Vector3(minCameraX, currentY, 0), new Vector3(w, h, 0.1f));

                // Frame kamera saat mentok di kanan
                Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.25f);
                Gizmos.DrawWireCube(new Vector3(maxCameraX, currentY, 0), new Vector3(w, h, 0.1f));
            }
        }
    }
}
