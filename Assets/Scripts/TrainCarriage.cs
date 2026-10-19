using UnityEngine;

/// <summary>
/// Mewakili satu gerbong kereta di dalam scene.
/// Menyimpan informasi latar belakang (SpriteRenderer), batas gerak pemain,
/// dan titik spawn saat pemain masuk dari pintu kiri atau kanan.
/// </summary>
public class TrainCarriage : MonoBehaviour
{
    [Header("Identitas Gerbong")]
    [Tooltip("Nama gerbong yang akan tampil di banner layar saat pemain tiba")]
    [SerializeField] private string carriageName = "Gerbong 1 - Penumpang";

    [Header("Visual Background")]
    [Tooltip("SpriteRenderer background utama untuk gerbong ini")]
    [SerializeField] private SpriteRenderer backgroundSprite;

    [Header("Batas Gerak Pemain di Gerbong Ini")]
    [Tooltip("Gunakan batas pemain manual (manualMinX & manualMaxX) di bawah agar angka yang Anda atur langsung berfungsi")]
    [SerializeField] private bool useCustomPlayerLimits = true;

    [Tooltip("Batas manual X paling kiri relatif terhadap tengah gerbong. Contoh: -8.0")]
    [SerializeField] private float manualMinX = -8f;

    [Tooltip("Batas manual X paling kanan relatif terhadap tengah gerbong. Contoh: 8.0")]
    [SerializeField] private float manualMaxX = 8f;

    [Tooltip("Otomatis hitung batas kiri & kanan pemain berdasarkan gambar background (hanya jika useCustomPlayerLimits dimatikan)")]
    [SerializeField] private bool autoCalculateLimitsFromBackground = false;

    [Tooltip("Margin jarak dari ujung gambar background agar pemain tidak menembus dinding luar")]
    [SerializeField] private float edgeMargin = 1.0f;

    [Header("Batas Gerak Kamera di Gerbong Ini")]
    [Tooltip("Gunakan batas kamera khusus (cameraMinX & cameraMaxX) untuk gerbong ini")]
    [SerializeField] private bool useCustomCameraLimits = true;
    [Tooltip("Batas paling kiri kamera (koordinat X) relatif terhadap pusat gerbong. Contoh: -2.0")]
    [SerializeField] private float cameraMinX = -2.0f;
    [Tooltip("Batas paling kanan kamera (koordinat X) relatif terhadap pusat gerbong. Contoh: 2.0")]
    [SerializeField] private float cameraMaxX = 2.0f;

    [Header("Titik Masuk Pintu (Spawn Points)")]
    [Tooltip("Posisi mendarat pemain saat masuk dari pintu kiri")]
    [SerializeField] private Transform leftDoorSpawn;
    [Tooltip("Posisi mendarat pemain saat masuk dari pintu kanan")]
    [SerializeField] private Transform rightDoorSpawn;

    public string CarriageName => carriageName;
    public SpriteRenderer BackgroundSprite
    {
        get
        {
            if (backgroundSprite == null)
            {
                backgroundSprite = GetComponentInChildren<SpriteRenderer>();
            }
            return backgroundSprite;
        }
    }
    public Transform LeftDoorSpawn => leftDoorSpawn;
    public Transform RightDoorSpawn => rightDoorSpawn;
    public bool UseCustomPlayerLimits { get => useCustomPlayerLimits; set => useCustomPlayerLimits = value; }
    public float ManualMinX { get => manualMinX; set => manualMinX = value; }
    public float ManualMaxX { get => manualMaxX; set => manualMaxX = value; }
    public bool UseCustomCameraLimits => useCustomCameraLimits;
    public float CameraMinX => cameraMinX;
    public float CameraMaxX => cameraMaxX;

    private void Awake()
    {
        if (backgroundSprite == null)
        {
            backgroundSprite = GetComponentInChildren<SpriteRenderer>();
        }
    }

    /// <summary>
    /// Mendapatkan batas kiri dan kanan pemain di dalam gerbong ini
    /// </summary>
    public void GetPlayerLimits(out float minX, out float maxX)
    {
        SpriteRenderer bg = BackgroundSprite;
        float centerX = (bg != null) ? bg.bounds.center.x : transform.position.x;

        if (useCustomPlayerLimits || !autoCalculateLimitsFromBackground)
        {
            minX = centerX + manualMinX;
            maxX = centerX + manualMaxX;
        }
        else if (bg != null)
        {
            Bounds b = bg.bounds;
            minX = b.min.x + edgeMargin;
            maxX = b.max.x - edgeMargin;
        }
        else
        {
            minX = centerX + manualMinX;
            maxX = centerX + manualMaxX;
        }

        if (minX > maxX)
        {
            float temp = minX;
            minX = maxX;
            maxX = temp;
        }
    }

    /// <summary>
    /// Mendapatkan batas kiri dan kanan posisi kamera di dalam gerbong ini dalam koordinat world
    /// </summary>
    public void GetCameraLimits(Camera cam, out float minCamX, out float maxCamX)
    {
        SpriteRenderer bg = BackgroundSprite;
        float centerX = (bg != null) ? bg.bounds.center.x : transform.position.x;

        if (useCustomCameraLimits)
        {
            minCamX = centerX + cameraMinX;
            maxCamX = centerX + cameraMaxX;
            if (minCamX > maxCamX)
            {
                float temp = minCamX;
                minCamX = maxCamX;
                maxCamX = temp;
            }
            return;
        }

        // Jika auto:
        if (bg != null)
        {
            Bounds b = bg.bounds;
            float camHalfWidth = (cam != null && cam.orthographic) ? cam.orthographicSize * cam.aspect : 9.6f;

            float allowedMin = b.min.x + camHalfWidth;
            float allowedMax = b.max.x - camHalfWidth;

            if (allowedMin <= allowedMax)
            {
                minCamX = allowedMin;
                maxCamX = allowedMax;
            }
            else
            {
                // Jika background lebih kecil atau pas dengan layar, batasi gerak kamera secukupnya di sekitar pusat
                float span = Mathf.Max(0.5f, b.size.x * 0.2f);
                minCamX = b.center.x - span;
                maxCamX = b.center.x + span;
            }
        }
        else
        {
            minCamX = transform.position.x + cameraMinX;
            maxCamX = transform.position.x + cameraMaxX;
        }
    }

    private void OnDrawGizmosSelected()
    {
        // 1. Batas Pemain (Garis Hijau)
        float minX, maxX;
        GetPlayerLimits(out minX, out maxX);

        Gizmos.color = Color.green;
        float y = transform.position.y;
        Gizmos.DrawLine(new Vector3(minX, y - 4f, 0), new Vector3(minX, y + 4f, 0));
        Gizmos.DrawLine(new Vector3(maxX, y - 4f, 0), new Vector3(maxX, y + 4f, 0));
        Gizmos.DrawLine(new Vector3(minX, y, 0), new Vector3(maxX, y, 0));

        // 2. Batas Kamera (Garis Kuning)
        float minCamX, maxCamX;
        GetCameraLimits(Camera.main, out minCamX, out maxCamX);

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(new Vector3(minCamX, y - 5f, 0), new Vector3(minCamX, y + 5f, 0));
        Gizmos.DrawLine(new Vector3(maxCamX, y - 5f, 0), new Vector3(maxCamX, y + 5f, 0));
        Gizmos.DrawLine(new Vector3(minCamX, y + 1f, 0), new Vector3(maxCamX, y + 1f, 0));
    }
}
