using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Mengelola efek layar hitam (Fade In / Fade Out) yang halus saat berpindah gerbong
/// serta menampilkan banner nama gerbong (misal: 'GERBONG 2 - KERETA MAKAN').
/// </summary>
public class ScreenFader : MonoBehaviour
{
    public static ScreenFader Instance { get; private set; }

    [Header("Referensi UI Fader")]
    [Tooltip("CanvasGroup yang mengontrol transparansi overlay hitam")]
    [SerializeField] private CanvasGroup faderCanvasGroup;
    [SerializeField] private Image faderImage;

    [Header("Banner Nama Gerbong (Opsional)")]
    [Tooltip("Panel / teks untuk menampilkan nama gerbong saat tiba")]
    [SerializeField] private CanvasGroup bannerCanvasGroup;
    [SerializeField] private TextMeshProUGUI bannerText;

    private Coroutine activeFadeRoutine;
    private Coroutine activeBannerRoutine;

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

        // Jika komponen belum dirakit di Inspector, rakit otomatis sekarang!
        if (faderCanvasGroup == null)
        {
            BuildFaderUIAutomatically();
        }

        // Pastikan di awal layar bersih (transparan) dan tidak menghalangi klik
        if (faderCanvasGroup != null)
        {
            faderCanvasGroup.alpha = 0f;
            faderCanvasGroup.blocksRaycasts = false;
        }

        if (bannerCanvasGroup != null)
        {
            bannerCanvasGroup.alpha = 0f;
            ConfigureBannerLayout();
        }
    }

    /// <summary>
    /// Transisi menggelapkan layar menjadi hitam penuh (Fade Out)
    /// </summary>
    public IEnumerator FadeToBlack(float duration = 0.35f)
    {
        EnsureFaderReady();
        if (faderCanvasGroup == null) yield break;

        faderCanvasGroup.blocksRaycasts = true; // Kunci interaksi saat layar hitam
        float startAlpha = faderCanvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            faderCanvasGroup.alpha = Mathf.Lerp(startAlpha, 1f, elapsed / duration);
            yield return null;
        }

        faderCanvasGroup.alpha = 1f;
    }

    /// <summary>
    /// Transisi mencerahkan layar dari hitam kembali ke normal (Fade In)
    /// </summary>
    public IEnumerator FadeToClear(float duration = 0.35f)
    {
        EnsureFaderReady();
        if (faderCanvasGroup == null) yield break;

        float startAlpha = faderCanvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            faderCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, elapsed / duration);
            yield return null;
        }

        faderCanvasGroup.alpha = 0f;
        faderCanvasGroup.blocksRaycasts = false; // Buka kunci klik kembali
    }

    /// <summary>
    /// Menampilkan banner nama gerbong yang memudar elegan di bagian atas layar
    /// </summary>
    public void ShowBanner(string text, float displayDuration = 2.5f)
    {
        if (string.IsNullOrEmpty(text)) return;
        EnsureFaderReady();
        if (bannerText == null || bannerCanvasGroup == null) return;

        if (activeBannerRoutine != null) StopCoroutine(activeBannerRoutine);
        activeBannerRoutine = StartCoroutine(BannerRoutine(text, displayDuration));
    }

    private IEnumerator BannerRoutine(string text, float displayDuration)
    {
        ConfigureBannerLayout();
        bannerText.text = text;
        FitBannerToContent(text);
        bannerCanvasGroup.alpha = 0f;

        // Fade In banner
        float elapsed = 0f;
        while (elapsed < 0.4f)
        {
            elapsed += Time.deltaTime;
            bannerCanvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / 0.4f);
            yield return null;
        }
        bannerCanvasGroup.alpha = 1f;

        // Tunggu beberapa detik
        yield return new WaitForSeconds(displayDuration);

        // Fade Out banner
        elapsed = 0f;
        while (elapsed < 0.5f)
        {
            elapsed += Time.deltaTime;
            bannerCanvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / 0.5f);
            yield return null;
        }
        bannerCanvasGroup.alpha = 0f;
    }

    private void EnsureFaderReady()
    {
        if (faderCanvasGroup == null)
        {
            BuildFaderUIAutomatically();
        }
    }

    /// <summary>
    /// Merakit GameObjects Screen Fader secara otomatis di Canvas
    /// </summary>
    public void BuildFaderUIAutomatically()
    {
        Canvas canvas = GetComponentInParent<Canvas>() ?? FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        // 1. Root Fader (Layar Hitam Penuh)
        GameObject faderObj = new GameObject("Screen_Fader_Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        faderObj.transform.SetParent(canvas.transform, false);
        faderObj.transform.SetAsLastSibling(); // Selalu berada di lapisan terdepan

        RectTransform faderRT = faderObj.GetComponent<RectTransform>();
        faderRT.anchorMin = Vector2.zero;
        faderRT.anchorMax = Vector2.one;
        faderRT.offsetMin = Vector2.zero;
        faderRT.offsetMax = Vector2.zero;

        Image img = faderObj.GetComponent<Image>();
        img.color = Color.black;
        img.raycastTarget = true;

        CanvasGroup cg = faderObj.GetComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.blocksRaycasts = false;

        this.faderCanvasGroup = cg;
        this.faderImage = img;

        // 2. Banner Notifikasi Nama Gerbong (Atas Layar)
        GameObject bannerObj = new GameObject("Carriage_Name_Banner", typeof(RectTransform), typeof(CanvasGroup));
        bannerObj.transform.SetParent(canvas.transform, false);
        bannerObj.transform.SetAsLastSibling();

        RectTransform bannerRT = bannerObj.GetComponent<RectTransform>();
        bannerRT.anchorMin = new Vector2(0.5f, 1f);
        bannerRT.anchorMax = new Vector2(0.5f, 1f);
        bannerRT.pivot = new Vector2(0.5f, 1f);
        bannerRT.anchoredPosition = new Vector2(0f, -40f);
        bannerRT.sizeDelta = new Vector2(600f, 60f);

        CanvasGroup bannerCG = bannerObj.GetComponent<CanvasGroup>();
        bannerCG.alpha = 0f;
        bannerCG.blocksRaycasts = false;

        // Background Banner Transparan Gelap
        GameObject bgObj = new GameObject("Banner_BG", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgObj.transform.SetParent(bannerObj.transform, false);
        RectTransform bgRT = bgObj.GetComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.sizeDelta = Vector2.zero;
        Image bgImg = bgObj.GetComponent<Image>();
        bgImg.color = new Color(0.08f, 0.10f, 0.14f, 0.85f);

        Outline bannerOutline = bgObj.AddComponent<Outline>();
        bannerOutline.effectColor = new Color(0.9f, 0.75f, 0.25f, 0.6f);
        bannerOutline.effectDistance = new Vector2(2f, -2f);

        // Teks Nama Gerbong & Peringatan
        GameObject textObj = new GameObject("Banner_Text", typeof(RectTransform));
        textObj.transform.SetParent(bannerObj.transform, false);
        RectTransform textRT = textObj.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.sizeDelta = new Vector2(-36f, -14f);

        TextMeshProUGUI bTMP = textObj.AddComponent<TextMeshProUGUI>();
        bTMP.text = "GERBONG 1";
        bTMP.fontSize = 23;
        bTMP.fontSizeMin = 15;
        bTMP.fontSizeMax = 24;
        bTMP.enableAutoSizing = true;
        bTMP.enableWordWrapping = true;
        bTMP.fontStyle = FontStyles.Bold;
        bTMP.alignment = TextAlignmentOptions.Center;
        bTMP.color = new Color(1f, 0.88f, 0.45f, 1f); // Emas
        bTMP.raycastTarget = false;

        this.bannerCanvasGroup = bannerCG;
        this.bannerText = bTMP;

        Debug.Log("[ScreenFader] Screen Fader Overlay & Banner berhasil dirakit otomatis!");
    }

    private void ConfigureBannerLayout()
    {
        if (bannerText == null) return;

        bannerText.enableWordWrapping = true;
        bannerText.enableAutoSizing = true;
        bannerText.fontSizeMin = 14f;
        bannerText.fontSizeMax = 23f;
        bannerText.alignment = TextAlignmentOptions.Center;
        bannerText.raycastTarget = false;

        RectTransform textRT = bannerText.rectTransform;
        if (textRT != null)
        {
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.anchoredPosition = Vector2.zero;
            textRT.sizeDelta = new Vector2(-40f, -16f);
        }
    }

    private void FitBannerToContent(string text)
    {
        if (bannerCanvasGroup == null || bannerText == null) return;

        RectTransform bannerRT = bannerCanvasGroup.GetComponent<RectTransform>();
        if (bannerRT == null) return;

        // Tentukan lebar kotak proporsional (lebih lebar untuk pesan peringatan panjang, tetap rapi di atas tengah)
        bool hasNewline = text.Contains("\n");
        float targetWidth = (text.Length > 42 || hasNewline) ? 820f : 620f;
        float textAreaWidth = targetWidth - 44f;

        Vector2 pref = bannerText.GetPreferredValues(text, textAreaWidth, 0f);
        float targetHeight = Mathf.Clamp(pref.y + 24f, 62f, 128f);

        // Turunkan sedikit posisi banner jika HUD stealth kondektur di atas tengah sedang tampil agar tidak bertumpuk
        bool stealthHudVisible = false;
        GameObject stealthHud = GameObject.Find("Stealth_Conductor_HUD");
        if (stealthHud != null && stealthHud.activeInHierarchy) stealthHudVisible = true;

        bannerRT.anchoredPosition = new Vector2(0f, stealthHudVisible ? -102f : -36f);
        bannerRT.sizeDelta = new Vector2(targetWidth, targetHeight);
        bannerText.ForceMeshUpdate();
    }
}
