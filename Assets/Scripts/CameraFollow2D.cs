using UnityEngine;

/// <summary>
/// Mengontrol kamera 2D agar mengikuti pemain secara mulus dengan batas deadzone,
/// serta memiliki BATAS KIRI dan KANAN (Camera Clamping) untuk setiap gerbong.
/// Nilai Min Camera X dan Max Camera X yang Anda atur di Inspector TIDAK AKAN di-reset saat Play!
/// </summary>
public class CameraFollow2D : MonoBehaviour
{
    public enum CameraLimitMode
    {
        [Tooltip("Gunakan Min Camera X dan Max Camera X sebagai jarak/offset dari tengah gerbong aktif. Nilai Anda TIDAK AKAN di-reset saat Play dan otomatis berlaku untuk semua gerbong!")]
        CarriageOffset,

        [Tooltip("Batas kamera dibaca dari komponen TrainCarriage masing-masing gerbong (atur di objek Gerbong)")]
        FromTrainCarriage,

        [Tooltip("Batas manual absolut (koordinat World X tetap). Nilai tidak akan berubah.")]
        ManualWorldCoordinates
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

    [Tooltip("Cara penentuan batas kamera:\n" +
             "• CarriageOffset (Direkomendasikan): Min X & Max X di bawah dihitung dari tengah gerbong saat ini. Angka Anda tidak akan pernah di-reset!\n" +
             "• FromTrainCarriage: Membaca batas CameraMinX & CameraMaxX dari objek TrainCarriage gerbong.\n" +
             "• ManualWorldCoordinates: Menggunakan Min X & Max X sebagai koordinat world absolut.")]
    [SerializeField] private CameraLimitMode limitMode = CameraLimitMode.CarriageOffset;

    [Tooltip("Batas kiri kamera (jarak dari tengah gerbong jika mode CarriageOffset, atau koordinat world X jika Manual)")]
    [SerializeField] private float minCameraX = -4f;

    [Tooltip("Batas kanan kamera (jarak dari tengah gerbong jika mode CarriageOffset, atau koordinat world X jika Manual)")]
    [SerializeField] private float maxCameraX = 4f;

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

    public float MinCameraX { get => minCameraX; set => minCameraX = value; }
    public float MaxCameraX { get => maxCameraX; set => maxCameraX = value; }
    public bool ClampCamera { get => clampCamera; set => clampCamera = value; }
    public CameraLimitMode LimitMode { get => limitMode; set => limitMode = value; }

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

        // 3. Cari otomatis gerbong aktif
        Vector3 targetPos = (target != null) ? target.position : transform.position;
        TrainCarriage initialCarriage = FindCarriageForPosition(targetPos);
        if (initialCarriage != null)
        {
            SetCarriage(initialCarriage);
        }

        // 4. Inisialisasi posisi awal kamera seketika
        SnapToTarget();
    }

    private void LateUpdate()
    {
        if (target == null) return;

        // PENGAMAN OTOMATIS:
        // Cek apakah target pemain berada di gerbong lain (misal setelah teleportasi atau jatuh)
        if (currentCarriage != null)
        {
            float cX = (currentCarriage.BackgroundSprite != null) 
                ? currentCarriage.BackgroundSprite.bounds.center.x 
                : currentCarriage.transform.position.x;

            // Jika target berada lebih dari 12 unit dari pusat gerbong saat ini, sinkronkan ke gerbong target!
            if (Mathf.Abs(target.position.x - cX) > 12f)
            {
                TrainCarriage newCarriage = FindCarriageForPosition(target.position);
                if (newCarriage != null && newCarriage != currentCarriage)
                {
                    SetCarriage(newCarriage);
                }
            }
        }
        else
        {
            TrainCarriage newCarriage = FindCarriageForPosition(target.position);
            if (newCarriage != null)
            {
                SetCarriage(newCarriage);
            }
        }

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
        // Saat targetX mencapai batas kiri/kanan, kamera BERHENTI bergerak.
        // Pemain akan terus bergerak mendekati tepi layar kamera.
        ClampCameraPosition(ref targetX, ref targetY);

        desiredPosition = new Vector3(targetX, targetY, offset.z);

        // 5. Pergerakan halus menggunakan SmoothDamp
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref currentVelocity, smoothTime);
    }

    /// <summary>
    /// Menghitung batas koordinat world X kamera saat ini berdasarkan mode yang aktif
    /// </summary>
    public void GetCurrentClampingBounds(out float minX, out float maxX)
    {
        if (limitMode == CameraLimitMode.ManualWorldCoordinates)
        {
            minX = minCameraX;
            maxX = maxCameraX;
        }
        else if (limitMode == CameraLimitMode.CarriageOffset)
        {
            float centerX = 0f;
            if (currentCarriage != null)
            {
                centerX = (currentCarriage.BackgroundSprite != null) 
                    ? currentCarriage.BackgroundSprite.bounds.center.x 
                    : currentCarriage.transform.position.x;
            }
            minX = centerX + minCameraX;
            maxX = centerX + maxCameraX;
        }
        else // FromTrainCarriage
        {
            if (currentCarriage != null)
            {
                if (cam == null) cam = GetComponent<Camera>();
                currentCarriage.GetCameraLimits(cam, out minX, out maxX);
            }
            else
            {
                minX = minCameraX;
                maxX = maxCameraX;
            }
        }

        // Pastikan min <= max
        if (minX > maxX)
        {
            float temp = minX;
            minX = maxX;
            maxX = temp;
        }
    }

    /// <summary>
    /// Membatasi pergerakan posisi X dan Y kamera agar tidak melebihi batas yang ditentukan
    /// </summary>
    private void ClampCameraPosition(ref float targetX, ref float targetY)
    {
        if (!clampCamera) return;

        // Kunci posisi X pada rentang batas yang aktif
        GetCurrentClampingBounds(out float minX, out float maxX);
        targetX = Mathf.Clamp(targetX, minX, maxX);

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
    /// Mencari TrainCarriage yang mencakup atau paling dekat dengan posisi tertentu
    /// </summary>
    public TrainCarriage FindCarriageForPosition(Vector3 pos)
    {
        TrainCarriage[] carriages = FindObjectsOfType<TrainCarriage>();
        if (carriages == null || carriages.Length == 0) return null;

        // 1. Utamakan gerbong yang melingkupi posisi target (berdasarkan bounds sprite)
        foreach (var c in carriages)
        {
            if (c == null) continue;
            SpriteRenderer bg = c.BackgroundSprite;
            if (bg != null)
            {
                Bounds b = bg.bounds;
                // Toleransi 6 unit agar spawn point di dekat pintu tetap terdeteksi
                if (pos.x >= b.min.x - 6f && pos.x <= b.max.x + 6f)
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
            float dist = Mathf.Abs(cx - pos.x);
            if (dist < closestDist)
            {
                closestDist = dist;
                bestCarriage = c;
            }
        }

        return bestCarriage;
    }

    /// <summary>
    /// Memperbarui gerbong aktif dan menyinkronkan referensi background kamera
    /// </summary>
    public void UpdateLimitsFromCarriage(TrainCarriage carriage)
    {
        if (carriage == null) return;
        currentCarriage = carriage;

        if (carriage.BackgroundSprite != null)
        {
            backgroundSprite = carriage.BackgroundSprite;
        }

        // Jika mode FromTrainCarriage, tampilkan nilai dari gerbong
        if (limitMode == CameraLimitMode.FromTrainCarriage)
        {
            if (cam == null) cam = GetComponent<Camera>();
            carriage.GetCameraLimits(cam, out minCameraX, out maxCameraX);
        }

        GetCurrentClampingBounds(out float minX, out float maxX);
        Debug.Log($"[CameraFollow2D] Gerbong aktif: {carriage.CarriageName} -> Batas World: minX={minX:F2}, maxX={maxX:F2}");
    }

    /// <summary>
    /// Memperbarui gerbong aktif dan menyinkronkan batas kiri & kanan kamera seketika
    /// </summary>
    public void SetCarriage(TrainCarriage newCarriage)
    {
        if (newCarriage == null) return;
        UpdateLimitsFromCarriage(newCarriage);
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
    /// Menempatkan kamera secara instan ke posisi target tanpa animasi geser lambat (SmoothDamp)
    /// Sangat penting dipanggil saat layar hitam ketika pindah gerbong!
    /// </summary>
    public void SnapToTarget()
    {
        if (target == null) return;

        // 1. Pastikan gerbong kamera sudah sinkron dengan posisi target saat ini
        TrainCarriage carriageAtTarget = FindCarriageForPosition(target.position);
        if (carriageAtTarget != null)
        {
            SetCarriage(carriageAtTarget);
        }

        // 2. Hitung posisi kamera yang sudah dibatasi
        float startY = lockYAxis ? fixedYPosition : target.position.y + offset.y;
        float startX = target.position.x + offset.x;

        ClampCameraPosition(ref startX, ref startY);

        desiredPosition = new Vector3(startX, startY, offset.z);
        transform.position = desiredPosition;
        currentVelocity = Vector3.zero;

        // 3. Beritahu ParallaxBackground agar tidak mengira teleportasi kamera sebagai gerakan gulir
        ParallaxBackground[] parallaxes = FindObjectsOfType<ParallaxBackground>();
        foreach (var p in parallaxes)
        {
            if (p != null) p.ResetCameraTracking(transform.position);
        }

        GetCurrentClampingBounds(out float minX, out float maxX);
        Debug.Log($"[CameraFollow2D] SnapToTarget berhasil: X={startX:F2}, Rentang: [{minX:F2}, {maxX:F2}], Gerbong: {(currentCarriage != null ? currentCarriage.CarriageName : "None")}");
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
            GetCurrentClampingBounds(out float minX, out float maxX);

            // Batas Kiri Kamera
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.9f);
            Gizmos.DrawLine(new Vector3(minX, currentY - 6f, 0), new Vector3(minX, currentY + 6f, 0));

            // Batas Kanan Kamera
            Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.9f);
            Gizmos.DrawLine(new Vector3(maxX, currentY - 6f, 0), new Vector3(maxX, currentY + 6f, 0));

            // Garis Penghubung Rentang Kamera
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(new Vector3(minX, currentY, 0), new Vector3(maxX, currentY, 0));

            // Tampilkan frame view kamera di posisi batas mentok kiri dan mentok kanan
            Camera c = (cam != null) ? cam : GetComponent<Camera>();
            if (c != null && c.orthographic)
            {
                float h = c.orthographicSize * 2f;
                float w = h * c.aspect;

                // Frame kamera saat mentok di kiri
                Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.25f);
                Gizmos.DrawWireCube(new Vector3(minX, currentY, 0), new Vector3(w, h, 0.1f));

                // Frame kamera saat mentok di kanan
                Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.25f);
                Gizmos.DrawWireCube(new Vector3(maxX, currentY, 0), new Vector3(w, h, 0.1f));
            }
        }
    }
}
