using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mengelola sistem pencahayaan seluruh kereta dan efek blackout (mati lampu).
/// Mendukung Light2D (Universal Render Pipeline) serta Full-Screen Darkness Canvas Overlay
/// sehingga kompatibel di semua render pipeline Unity.
/// Saat kabel listrik dipotong (Mini-game 1), lampu seluruh kereta padam total (isPowerCut = true).
/// </summary>
public class TrainLightingManager : MonoBehaviour
{
    public static TrainLightingManager Instance { get; private set; }

    [Header("Pengaturan Blackout Overlay (Layar Gelap)")]
    [Tooltip("Panel UI Canvas hitam yang menutupi layar saat mati lampu")]
    [SerializeField] private CanvasGroup blackoutCanvasGroup;
    [SerializeField] private Image blackoutImage;

    [Tooltip("Tingkat kegelapan saat mati lampu (0.0 = terang normal, 0.95 = gelap pekat)")]
    [Range(0f, 1f)]
    [SerializeField] private float blackoutMaxAlpha = 0.92f;

    [Tooltip("Warna atmosfer gelap (biru malam gelap pekat)")]
    [SerializeField] private Color blackoutColor = new Color(0.04f, 0.06f, 0.12f, 1f);

    [Tooltip("Durasi transisi kedip padam listrik (detik)")]
    [SerializeField] private float blackoutFlickerDuration = 1.2f;

    [Header("Senter Portabel Saat Blackout [F]")]
    [Tooltip("Tombol untuk menyalakan/mematikan senter saat lampu padam & pemain sudah memiliki Senter")]
    [SerializeField] private KeyCode flashlightToggleKey = KeyCode.F;
    [Range(0f, 1f)]
    [SerializeField] private float flashlightActiveBlackoutAlpha = 0.56f;

    [Header("Status Pencahayaan")]
    [SerializeField] private bool isDark = false;
    [SerializeField] private bool isFlashlightOn = false;

    private Coroutine lightingRoutine;

    public bool IsDark => isDark;
    public bool IsFlashlightOn => isFlashlightOn;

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

        EnsureBlackoutOverlay();
    }

    private void Start()
    {
        // Dengarkan event loop reset
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset += RestoreNormalLighting;
            GameProgressionManager.Instance.OnPowerCutStateChanged += HandlePowerCutStateChanged;
        }
        else if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.OnLoopResetTriggered += (r) => RestoreNormalLighting();
        }

        // Pastikan lampu menyala di awal permainan
        RestoreNormalLighting();
    }

    private void Update()
    {
        if (!isDark) return;
        if (MainMenuUI.IsOpen || OpeningCutsceneUI.IsPlaying || GameEndingUI.IsOpen) return;
        if (NPCDialogueUI.IsOpen || ItemPopupUI.IsOpen || SuitcaseLockUI.IsOpen || WireCutMinigameUI.IsOpen || EngineLockMinigameUI.IsOpen || DetectiveNotebookUI.IsOpen) return;

        bool hasFlashlight = GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasFlashlight;
        if (hasFlashlight && Input.GetKeyDown(flashlightToggleKey))
        {
            TogglePortableFlashlight();
        }
    }

    public void TogglePortableFlashlight()
    {
        if (!isDark) return;
        isFlashlightOn = !isFlashlightOn;
        AudioManager.Instance?.PlayLockClickSFX();

        if (blackoutCanvasGroup != null)
        {
            blackoutCanvasGroup.alpha = isFlashlightOn ? flashlightActiveBlackoutAlpha : blackoutMaxAlpha;
        }

        ScreenFader fader = ScreenFader.Instance ?? FindObjectOfType<ScreenFader>();
        if (fader != null)
        {
            fader.ShowBanner(isFlashlightOn ? "SENTER DINYALAKAN [F] — Area Gerbong Terlihat Lebih Jelas" : "SENTER DIMATIKAN [F]");
        }
    }

    public void ForceFlashlightOff()
    {
        if (!isFlashlightOn) return;
        isFlashlightOn = false;
        if (isDark && blackoutCanvasGroup != null)
        {
            blackoutCanvasGroup.alpha = blackoutMaxAlpha;
        }
    }

    private void OnDestroy()
    {
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset -= RestoreNormalLighting;
            GameProgressionManager.Instance.OnPowerCutStateChanged -= HandlePowerCutStateChanged;
        }
    }

    private void HandlePowerCutStateChanged(bool cut)
    {
        if (cut)
        {
            TriggerPowerCut();
        }
        else
        {
            RestoreNormalLighting();
        }
    }

    /// <summary>
    /// Memicu pemadaman listrik kereta dengan efek kedip dramatis (Flicker & Blackout)
    /// </summary>
    public void TriggerPowerCut()
    {
        // Jangan aktifkan blackout jika ending sedang berjalan
        if (GameEndingUI.IsOpen) return;

        isDark = true;
        if (lightingRoutine != null) StopCoroutine(lightingRoutine);
        lightingRoutine = StartCoroutine(PowerCutFlickerRoutine());
    }

    /// <summary>
    /// Mengembalikan pencahayaan kereta ke kondisi normal (Lampu Menyala)
    /// </summary>
    public void RestoreNormalLighting()
    {
        isDark = false;
        isFlashlightOn = false;
        if (lightingRoutine != null) StopCoroutine(lightingRoutine);

        EnsureBlackoutOverlay();
        if (blackoutCanvasGroup != null)
        {
            blackoutCanvasGroup.alpha = 0f;
            blackoutCanvasGroup.gameObject.SetActive(false);
        }

        // Defensif: pastikan seluruh objek Blackout_Darkness_Overlay di Scene dinonaktifkan
        CanvasGroup[] allCG = FindObjectsOfType<CanvasGroup>(true);
        for (int i = 0; i < allCG.Length; i++)
        {
            if (allCG[i] != null && allCG[i].gameObject.name.Contains("Blackout_Darkness_Overlay"))
            {
                allCG[i].alpha = 0f;
                allCG[i].gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Mengatur visibilitas blackout overlay secara langsung
    /// </summary>
    public void SetBlackoutOverlayVisible(bool visible)
    {
        if (visible)
        {
            TriggerPowerCut();
        }
        else
        {
            RestoreNormalLighting();
        }
    }

    /// <summary>
    /// Efek kedip listrik padam dramatis: Terang -> Redup -> Mati total
    /// </summary>
    private IEnumerator PowerCutFlickerRoutine()
    {
        EnsureBlackoutOverlay();
        if (blackoutCanvasGroup == null) yield break;

        blackoutCanvasGroup.gameObject.SetActive(true);

        // Kedip 1: Kilatan mati sekilas
        blackoutCanvasGroup.alpha = 0.8f;
        yield return new WaitForSeconds(0.08f);

        // Kedip 2: Sempat menyala lagi redup
        blackoutCanvasGroup.alpha = 0.3f;
        yield return new WaitForSeconds(0.12f);

        // Kedip 3: Padam keras
        blackoutCanvasGroup.alpha = 0.9f;
        yield return new WaitForSeconds(0.06f);

        // Kedip 4: Nyala terakhir sekarat
        blackoutCanvasGroup.alpha = 0.5f;
        yield return new WaitForSeconds(0.15f);

        // Padam total stabil
        float t = 0f;
        float startA = blackoutCanvasGroup.alpha;
        float targetAlpha = isFlashlightOn ? flashlightActiveBlackoutAlpha : blackoutMaxAlpha;
        while (t < 0.4f)
        {
            t += Time.deltaTime;
            blackoutCanvasGroup.alpha = Mathf.Lerp(startA, targetAlpha, t / 0.4f);
            yield return null;
        }

        blackoutCanvasGroup.alpha = targetAlpha;
        Debug.Log("[TrainLightingManager] Pemadaman listrik berhasil! Seluruh gerbong kini gelap gulita.");
    }

    /// <summary>
    /// Memastikan objek Canvas Overlay Gelap sudah terpasang pada Canvas khusus (sortingOrder -50)
    /// agar hanya menggelapkan dunia game 2D tanpa ikut menggelapkan UI/HUD.
    /// </summary>
    private void EnsureBlackoutOverlay()
    {
        if (blackoutCanvasGroup != null &&
            blackoutCanvasGroup.transform.parent != null &&
            blackoutCanvasGroup.transform.parent.name == "Canvas_Blackout_Overlay")
        {
            return;
        }

        // Siapkan Canvas tersendiri di bawah semua UI Canvas (sortingOrder = -50)
        Canvas blackoutCanvas = null;
        GameObject existingCanvasObj = GameObject.Find("Canvas_Blackout_Overlay");
        if (existingCanvasObj != null)
        {
            blackoutCanvas = existingCanvasObj.GetComponent<Canvas>();
        }

        if (blackoutCanvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas_Blackout_Overlay", typeof(Canvas), typeof(CanvasScaler));
            canvasObj.transform.SetParent(transform, false);
            blackoutCanvas = canvasObj.GetComponent<Canvas>();
            blackoutCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            blackoutCanvas.sortingOrder = -50;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }
        else
        {
            blackoutCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            blackoutCanvas.sortingOrder = -50;
        }

        GameObject overlayObj = blackoutCanvasGroup != null ? blackoutCanvasGroup.gameObject : null;
        if (overlayObj == null)
        {
            Transform existing = blackoutCanvas.transform.Find("Blackout_Darkness_Overlay");
            if (existing != null) overlayObj = existing.gameObject;
        }

        if (overlayObj == null)
        {
            overlayObj = new GameObject("Blackout_Darkness_Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        }

        if (overlayObj.transform.parent != blackoutCanvas.transform)
        {
            overlayObj.transform.SetParent(blackoutCanvas.transform, false);
        }

        RectTransform rt = overlayObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;

        blackoutImage = overlayObj.GetComponent<Image>() ?? overlayObj.AddComponent<Image>();
        blackoutImage.color = blackoutColor;
        blackoutImage.raycastTarget = false; // Jangan blokir klik tombol UI lain

        blackoutCanvasGroup = overlayObj.GetComponent<CanvasGroup>() ?? overlayObj.AddComponent<CanvasGroup>();
        blackoutCanvasGroup.blocksRaycasts = false;
        blackoutCanvasGroup.interactable = false;
        blackoutCanvasGroup.alpha = isDark ? (isFlashlightOn ? flashlightActiveBlackoutAlpha : blackoutMaxAlpha) : 0f;
        overlayObj.SetActive(isDark);
    }
}
