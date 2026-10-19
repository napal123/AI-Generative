using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mengelola latar belakang pemandangan malam bergerak di luar jendela kereta (Moving Train Background / Parallax).
/// Menghadirkan suasana malam hari (11:00 PM menuju 00:00 Midnight) yang melaju mulus tanpa henti:
/// 1. Looping Seamless Otomatis (World-Grid Anchored): Pergerakan pemandangan independen dari kamera
///    sehingga saat pemain berjalan ke kanan (tombol D) atau ke kiri (tombol A), pemandangan tetap
///    mengalir dengan kecepatan konstan yang sangat halus tanpa jeda/nyendat (Zero Stutter).
/// 2. Tracking Kamera Multi-Gerbong: Otomatis menempatkan slice pemandangan di belakang kamera
///    di gerbong mana pun pemain berada (Gerbong Mekanik, Gerbong 1, Gerbong 2).
/// 3. Getaran Halus Rel Kereta (Rhythmic Track Sway): Efek getaran vertikal ritmis roda kereta di atas rel.
/// 4. Integrasi Blackout & Ending: Meredupkan warna saat mati lampu dan melambat hingga berhenti
///    saat tuas rem darurat ditarik (Game Ending).
/// </summary>
[DisallowMultipleComponent]
public class MovingTrainBackground : MonoBehaviour
{
    public static MovingTrainBackground Instance { get; private set; }

    [Header("Sprite Pemandangan Malam")]
    [Tooltip("Sprite pemandangan malam bergerak (Assets/Aset/Background_Kereta_Bergerak.png)")]
    [SerializeField] private Sprite scenerySprite;

    [Header("Pengaturan Pergerakan")]
    [Tooltip("Kecepatan laju pemandangan bergerak ke kiri (satuan unit per detik)")]
    [SerializeField] private float scrollSpeed = 6.5f;

    [Tooltip("Jumlah slice pemandangan yang disusun berdampingan")]
    [Range(3, 6)]
    [SerializeField] private int sliceCount = 4;

    [Tooltip("Pengali ukuran skala sprite pemandangan")]
    [SerializeField] private float scaleMultiplier = 1.35f;

    [Tooltip("Offset vertikal pemandangan relatif terhadap kamera agar pas di bingkai jendela")]
    [SerializeField] private float verticalOffset = 0.5f;

    [Tooltip("Kedalaman Z pemandangan (di belakang gerbong)")]
    [SerializeField] private float backgroundZ = 1.0f;

    [Header("Sorting Layer")]
    [Tooltip("Sorting Layer pemandangan (Default di belakang gerbong)")]
    [SerializeField] private string sortingLayerName = "Default";
    [Tooltip("Sorting Order di belakang background gerbong (misal -10, karena gerbong berurutan order 0)")]
    [SerializeField] private int sortingOrder = -10;

    [Header("Efek Getaran Roda Rel (Track Vibration / Sway)")]
    [Tooltip("Aktifkan getaran ritmis vertikal gerbong kereta")]
    [SerializeField] private bool enableTrackSway = true;
    [Tooltip("Frekuensi getaran ritmis")]
    [SerializeField] private float swayFrequency = 7.5f;
    [Tooltip("Amplitudo / kekuatan getaran vertikal")]
    [SerializeField] private float swayAmplitude = 0.025f;

    [Header("Nuansa Warna Malam")]
    [Tooltip("Warna pemandangan saat kondisi malam normal (Pukul 23:00)")]
    [SerializeField] private Color normalNightColor = new Color(1f, 1f, 1f, 1f);

    [Tooltip("Warna pemandangan saat pemadaman listrik di gerbong (Blackout)")]
    [SerializeField] private Color blackoutColor = new Color(0.70f, 0.75f, 0.90f, 1f);

    [Tooltip("Kecepatan transisi perubahan warna pencahayaan")]
    [SerializeField] private float colorTransitionSpeed = 2.0f;

    // Komponen internal
    private Camera mainCamera;
    private List<SpriteRenderer> sliceRenderers = new List<SpriteRenderer>();
    private float sliceWidth = 18.5f;
    private float worldScrollX = 0f;
    private float currentSpeedMultiplier = 1f;
    private Color currentColor;

    public float ScrollSpeed { get => scrollSpeed; set => scrollSpeed = value; }
    public bool EnableTrackSway { get => enableTrackSway; set => enableTrackSway = value; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        currentColor = normalNightColor;
        EnsureScenerySprite();
        SetupSlices();
    }

    private void Start()
    {
        mainCamera = Camera.main;

        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset += HandleLoopReset;
        }
    }

    private void OnDestroy()
    {
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset -= HandleLoopReset;
        }
    }

    /// <summary>
    /// Memuat aset sprite pemandangan jika belum diatur di Inspector
    /// </summary>
    public void EnsureScenerySprite()
    {
#if UNITY_EDITOR
        if (scenerySprite == null)
        {
            scenerySprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Background_Kereta_Bergerak.png");
        }
#endif
    }

    /// <summary>
    /// Menyiapkan child GameObjects untuk slice pemandangan looping
    /// </summary>
    public void SetupSlices()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.name.StartsWith("Slice_"))
            {
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }
        sliceRenderers.Clear();

        if (scenerySprite == null) return;

        float spriteNativeWidth = scenerySprite.rect.width / scenerySprite.pixelsPerUnit;
        sliceWidth = spriteNativeWidth * scaleMultiplier;

        for (int i = 0; i < sliceCount; i++)
        {
            GameObject sliceObj = new GameObject($"Slice_{i}");
            sliceObj.transform.SetParent(transform, false);
            sliceObj.transform.localScale = new Vector3(scaleMultiplier, scaleMultiplier, 1f);

            SpriteRenderer sr = sliceObj.AddComponent<SpriteRenderer>();
            sr.sprite = scenerySprite;
            sr.sortingLayerName = sortingLayerName;
            sr.sortingOrder = sortingOrder;
            sr.color = currentColor;

            sliceRenderers.Add(sr);
        }
    }

    private void LateUpdate()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null) return;
        }

        if (sliceRenderers == null || sliceRenderers.Count == 0 || sliceWidth <= 0.01f)
        {
            return;
        }

        // 1. Evaluasi perlambatan jika rem darurat ditarik
        bool isEnding = GameEndingUI.IsOpen;
        float targetSpeedMultiplier = isEnding ? 0f : 1f;
        currentSpeedMultiplier = Mathf.MoveTowards(currentSpeedMultiplier, targetSpeedMultiplier, Time.deltaTime * 0.8f);

        // 2. Akumulasi posisi scroll kontinu (pemandangan bergerak ke kiri: negatif X)
        // Dihitung murni berdasarkan waktu, 100% bebas dari deadzone kamera pemain sehingga TIDAK PERNAH nyendat!
        float effectiveSpeed = scrollSpeed * currentSpeedMultiplier;
        worldScrollX -= effectiveSpeed * Time.deltaTime;

        // Jaga agar worldScrollX tetap berada di dalam rentang [-sliceWidth, 0] agar presisi float selalu stabil
        if (worldScrollX <= -sliceWidth)
        {
            worldScrollX += sliceWidth;
        }
        else if (worldScrollX > 0f)
        {
            worldScrollX -= sliceWidth;
        }

        // 3. Efek getaran ritmis rel kereta
        float swayY = 0f;
        if (enableTrackSway && currentSpeedMultiplier > 0.05f)
        {
            swayY = Mathf.Sin(Time.time * swayFrequency) * swayAmplitude +
                    Mathf.Sin(Time.time * (swayFrequency * 0.45f)) * (swayAmplitude * 0.5f);
        }

        // 4. Hitung batas pandang horizontal kamera
        Vector3 camPos = mainCamera.transform.position;
        float camHalfWidth = mainCamera.orthographicSize * mainCamera.aspect;
        float leftEdge = camPos.x - camHalfWidth;
        float targetY = camPos.y + verticalOffset + swayY;

        // 5. Grid alignment: Cari titik slice paling kiri yang menutupi batas kiri kamera
        // Menggunakan Mathf.Floor membuat setiap slice terkunci pada grid dunia yang mulus,
        // dan pergeseran slice baru ke kanan hanya terjadi di luar layar (off-screen)
        float k = Mathf.Floor((leftEdge - worldScrollX) / sliceWidth);
        float startX = worldScrollX + (k * sliceWidth);

        // 6. Tempatkan setiap slice secara berurutan mulai dari startX
        for (int i = 0; i < sliceRenderers.Count; i++)
        {
            SpriteRenderer sr = sliceRenderers[i];
            if (sr == null) continue;

            float sliceX = startX + (i * sliceWidth);
            sr.transform.position = new Vector3(sliceX, targetY, backgroundZ);
        }

        // 7. Transisi warna pemandangan sesuai kondisi blackout
        UpdateLightingTint();
    }

    private void UpdateLightingTint()
    {
        bool isBlackout = (GameProgressionManager.Instance != null && GameProgressionManager.Instance.isPowerCut) ||
                          (TrainLightingManager.Instance != null && TrainLightingManager.Instance.IsDark);

        Color targetColor = isBlackout ? blackoutColor : normalNightColor;
        currentColor = Color.Lerp(currentColor, targetColor, Time.deltaTime * colorTransitionSpeed);

        for (int i = 0; i < sliceRenderers.Count; i++)
        {
            if (sliceRenderers[i] != null)
            {
                sliceRenderers[i].color = currentColor;
            }
        }
    }

    private void HandleLoopReset()
    {
        currentSpeedMultiplier = 1f;
        currentColor = normalNightColor;
    }

    /// <summary>
    /// Helper statis untuk memastikan sistem MovingTrainBackground selalu ada di Scene
    /// </summary>
    public static MovingTrainBackground EnsureMovingBackgroundInScene()
    {
        MovingTrainBackground bg = FindObjectOfType<MovingTrainBackground>();
        if (bg == null)
        {
            GameObject bgObj = new GameObject("MovingTrainBackground");
            bg = bgObj.AddComponent<MovingTrainBackground>();
            Debug.Log("[MovingTrainBackground] Objek latar belakang pemandangan bergerak otomatis dibuat di Scene.");
        }
        bg.EnsureScenerySprite();
        bg.SetupSlices();
        return bg;
    }
}
