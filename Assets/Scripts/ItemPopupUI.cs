using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Mengelola pop-up UI yang muncul saat pemain mengambil barang.
/// Jika belum ada UI yang dibuat, script ini secara OTOMATIS akan merakit
/// UI dialog pop-up yang indah di Canvas saat dijalankan!
/// </summary>
public class ItemPopupUI : MonoBehaviour
{
    public static ItemPopupUI Instance { get; private set; }

    [Header("Panel Pop-Up")]
    [Tooltip("Panel pop-up UI (akan di-aktif/nonaktifkan)")]
    [SerializeField] private GameObject popupPanel;

    [Header("Overlay Background Hitam")]
    [Tooltip("Panel overlay hitam transparan yang menutupi seluruh layar belakang (dimming background)")]
    [SerializeField] private GameObject darkOverlay;
    [Tooltip("Warna dan transparansi overlay hitam")]
    [SerializeField] private Color overlayColor = new Color(0f, 0f, 0f, 0.72f);

    [Header("Komponen Teks (TextMeshPro atau Legacy Text)")]
    [SerializeField] private TextMeshProUGUI titleTMP;
    [SerializeField] private Text titleLegacy;

    [SerializeField] private TextMeshProUGUI descTMP;
    [SerializeField] private Text descLegacy;

    [Header("Ikon Barang (Opsional)")]
    [SerializeField] private Image itemIconImage;

    [Header("Tombol Tutup")]
    [SerializeField] private Button closeButton;

    [Header("Pengaturan Tambahan")]
    [Tooltip("Kunci pergerakan pemain atau waktu saat pop-up terbuka")]
    [SerializeField] private bool pauseGameWhileOpen = false;

    // Status apakah pop-up sedang terbuka
    public static bool IsOpen { get; private set; } = false;
    private int openedFrame = -1;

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

        // Jika UI belum dirakit di Inspector, rakit otomatis sekarang juga!
        if (popupPanel == null)
        {
            BuildUIPanelAutomatically();
        }
        else
        {
            EnsureDarkOverlay();
        }

        // Hubungkan tombol close
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(ClosePopup);
        }

        // Pastikan pop-up dan overlay tertutup di awal game
        if (popupPanel != null) popupPanel.SetActive(false);
        if (darkOverlay != null) darkOverlay.SetActive(false);
    }

    private void Update()
    {
        // Tutup pop-up jika pemain menekan tombol E, Spasi, atau Escape
        if (IsOpen)
        {
            // Cegah penutupan instan pada frame yang sama saat tombol E ditekan untuk mengambil barang
            if (Time.frameCount == openedFrame) return;

            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape))
            {
                ClosePopup();
            }
        }
    }

    /// <summary>
    /// Membuka pop-up dengan judul dan deskripsi barang serta menggelapkan layar belakang
    /// </summary>
    public void ShowPopup(string title, string description, Sprite icon = null)
    {
        // Pastikan objek ini sendiri aktif jika terpasang pada panel yang sempat non-aktif
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        if (popupPanel == null)
        {
            BuildUIPanelAutomatically();
        }
        else
        {
            EnsureDarkOverlay();
        }

        // 1. Pasang Judul
        if (titleTMP != null) titleTMP.text = title;
        else if (titleLegacy != null) titleLegacy.text = title;

        // 2. Pasang Deskripsi
        if (descTMP != null) descTMP.text = description;
        else if (descLegacy != null) descLegacy.text = description;

        // 3. Pasang Ikon jika ada
        if (itemIconImage != null)
        {
            if (icon != null)
            {
                itemIconImage.sprite = icon;
                itemIconImage.gameObject.SetActive(true);
            }
            else
            {
                itemIconImage.gameObject.SetActive(false);
            }
        }

        // 4. Munculkan overlay hitam layar penuh
        if (darkOverlay != null)
        {
            darkOverlay.SetActive(true);
        }

        // 5. Munculkan panel pop-up
        if (popupPanel != null)
        {
            popupPanel.SetActive(true);
        }

        IsOpen = true;
        openedFrame = Time.frameCount;

        if (pauseGameWhileOpen)
        {
            Time.timeScale = 0f;
        }
    }

    /// <summary>
    /// Menutup pop-up UI dan menghilangkan overlay hitam
    /// </summary>
    public void ClosePopup()
    {
        if (popupPanel != null)
        {
            popupPanel.SetActive(false);
        }

        if (darkOverlay != null)
        {
            darkOverlay.SetActive(false);
        }

        IsOpen = false;

        if (pauseGameWhileOpen)
        {
            Time.timeScale = 1f;
        }
    }

    /// <summary>
    /// Memastikan overlay hitam tersedia di Canvas di belakang panel popup
    /// </summary>
    public void EnsureDarkOverlay()
    {
        if (darkOverlay == null)
        {
            Canvas canvas = GetComponentInParent<Canvas>() ?? FindObjectOfType<Canvas>();
            if (canvas == null) return;

            // Cek jika sudah ada objek Popup_Overlay di canvas
            Transform existingOverlay = canvas.transform.Find("Popup_Overlay");
            if (existingOverlay != null)
            {
                darkOverlay = existingOverlay.gameObject;
            }
            else
            {
                // Buat objek overlay hitam menutupi layar penuh
                GameObject overlayObj = new GameObject("Popup_Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                overlayObj.transform.SetParent(canvas.transform, false);

                RectTransform rt = overlayObj.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                Image img = overlayObj.GetComponent<Image>();
                img.color = overlayColor; // Hitam semi-transparan
                img.raycastTarget = true;

                // Klik pada overlay hitam juga bisa menutup pop-up
                Button btn = overlayObj.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(ClosePopup);

                overlayObj.SetActive(false);
                darkOverlay = overlayObj;
            }
        }

        // Pastikan listener klik pada overlay terpasang
        if (darkOverlay != null)
        {
            Button overlayBtn = darkOverlay.GetComponent<Button>();
            if (overlayBtn != null)
            {
                overlayBtn.onClick.RemoveListener(ClosePopup);
                overlayBtn.onClick.AddListener(ClosePopup);
            }

            // Posisikan overlay tepat di belakang panel kartu pop-up
            if (popupPanel != null && darkOverlay.transform.parent == popupPanel.transform.parent)
            {
                int panelIdx = popupPanel.transform.GetSiblingIndex();
                int overlayIdx = darkOverlay.transform.GetSiblingIndex();
                if (overlayIdx >= panelIdx)
                {
                    darkOverlay.transform.SetSiblingIndex(Mathf.Max(0, panelIdx));
                }
            }
        }
    }

    /// <summary>
    /// Merakit UI pop-up secara instan dan estetik melalui script jika belum ada di Canvas!
    /// </summary>
    public void BuildUIPanelAutomatically()
    {
        // 1. Cari atau buat Canvas
        Canvas canvas = FindObjectOfType<Canvas>();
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

        // 2. Cek EventSystem
        if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // 3. Buat Overlay Hitam Background Layar Penuh (Dimming Background Game)
        GameObject overlayObj = new GameObject("Popup_Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        overlayObj.transform.SetParent(canvas.transform, false);
        RectTransform overlayRT = overlayObj.GetComponent<RectTransform>();
        overlayRT.anchorMin = Vector2.zero;
        overlayRT.anchorMax = Vector2.one;
        overlayRT.offsetMin = Vector2.zero;
        overlayRT.offsetMax = Vector2.zero;

        Image overlayImg = overlayObj.GetComponent<Image>();
        overlayImg.color = overlayColor; // Warna hitam semi-transparan
        overlayImg.raycastTarget = true;

        Button overlayBtn = overlayObj.AddComponent<Button>();
        overlayBtn.transition = Selectable.Transition.None;
        overlayBtn.onClick.AddListener(ClosePopup);

        overlayObj.SetActive(false);
        this.darkOverlay = overlayObj;

        // 4. Buat Panel Pop-Up (Background Gelap Elegan dengan Border Emas)
        GameObject panelObj = new GameObject("Popup_Item_Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panelObj.transform.SetParent(canvas.transform, false);
        RectTransform panelRT = panelObj.GetComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.5f, 0.5f);
        panelRT.anchorMax = new Vector2(0.5f, 0.5f);
        panelRT.pivot = new Vector2(0.5f, 0.5f);
        panelRT.sizeDelta = new Vector2(620f, 360f);

        Image panelImg = panelObj.AddComponent<Image>();
        panelImg.color = new Color(0.12f, 0.14f, 0.18f, 0.95f); // Warna tema gelap mewah

        // 4. Buat Border / Outline Emas
        Outline outline = panelObj.AddComponent<Outline>();
        outline.effectColor = new Color(0.9f, 0.75f, 0.25f, 0.9f);
        outline.effectDistance = new Vector2(3f, -3f);

        // 5. Teks Judul
        GameObject titleObj = new GameObject("Title_Text");
        titleObj.transform.SetParent(panelObj.transform, false);
        RectTransform titleRT = titleObj.AddComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0.5f, 1f);
        titleRT.anchorMax = new Vector2(0.5f, 1f);
        titleRT.pivot = new Vector2(0.5f, 1f);
        titleRT.anchoredPosition = new Vector2(0f, -25f);
        titleRT.sizeDelta = new Vector2(550f, 50f);

        TextMeshProUGUI tTMP = titleObj.AddComponent<TextMeshProUGUI>();
        tTMP.text = "Barang Ditemukan!";
        tTMP.fontSize = 28;
        tTMP.fontStyle = FontStyles.Bold;
        tTMP.alignment = TextAlignmentOptions.Center;
        tTMP.color = new Color(1f, 0.85f, 0.35f, 1f); // Warna emas

        // 6. Garis Pembatas (Separator Line)
        GameObject lineObj = new GameObject("Separator_Line");
        lineObj.transform.SetParent(panelObj.transform, false);
        RectTransform lineRT = lineObj.AddComponent<RectTransform>();
        lineRT.anchorMin = new Vector2(0.5f, 1f);
        lineRT.anchorMax = new Vector2(0.5f, 1f);
        lineRT.anchoredPosition = new Vector2(0f, -80f);
        lineRT.sizeDelta = new Vector2(520f, 2f);
        Image lineImg = lineObj.AddComponent<Image>();
        lineImg.color = new Color(0.9f, 0.75f, 0.25f, 0.5f);

        // 7. Teks Deskripsi
        GameObject descObj = new GameObject("Desc_Text");
        descObj.transform.SetParent(panelObj.transform, false);
        RectTransform descRT = descObj.AddComponent<RectTransform>();
        descRT.anchorMin = new Vector2(0.5f, 0.5f);
        descRT.anchorMax = new Vector2(0.5f, 0.5f);
        descRT.pivot = new Vector2(0.5f, 0.5f);
        descRT.anchoredPosition = new Vector2(0f, 10f);
        descRT.sizeDelta = new Vector2(520f, 140f);

        TextMeshProUGUI dTMP = descObj.AddComponent<TextMeshProUGUI>();
        dTMP.text = "Deskripsi barang...";
        dTMP.fontSize = 20;
        dTMP.alignment = TextAlignmentOptions.Center;
        dTMP.color = new Color(0.92f, 0.92f, 0.92f, 1f);
        dTMP.enableWordWrapping = true;

        // 8. Tombol Tutup
        GameObject btnObj = new GameObject("Button_Tutup");
        btnObj.transform.SetParent(panelObj.transform, false);
        RectTransform btnRT = btnObj.AddComponent<RectTransform>();
        btnRT.anchorMin = new Vector2(0.5f, 0f);
        btnRT.anchorMax = new Vector2(0.5f, 0f);
        btnRT.pivot = new Vector2(0.5f, 0f);
        btnRT.anchoredPosition = new Vector2(0f, 25f);
        btnRT.sizeDelta = new Vector2(200f, 50f);

        Image btnImg = btnObj.AddComponent<Image>();
        btnImg.color = new Color(0.85f, 0.35f, 0.25f, 1f); // Warna merah aksen

        Button btn = btnObj.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.highlightedColor = new Color(1f, 0.45f, 0.35f);
        colors.pressedColor = new Color(0.7f, 0.25f, 0.15f);
        btn.colors = colors;

        // Teks di dalam tombol
        GameObject btnTextObj = new GameObject("Text_Button");
        btnTextObj.transform.SetParent(btnObj.transform, false);
        RectTransform btnTextRT = btnTextObj.AddComponent<RectTransform>();
        btnTextRT.anchorMin = Vector2.zero;
        btnTextRT.anchorMax = Vector2.one;
        btnTextRT.sizeDelta = Vector2.zero;

        TextMeshProUGUI btnTMP = btnTextObj.AddComponent<TextMeshProUGUI>();
        btnTMP.text = "TUTUP [E]";
        btnTMP.fontSize = 20;
        btnTMP.fontStyle = FontStyles.Bold;
        btnTMP.alignment = TextAlignmentOptions.Center;
        btnTMP.color = Color.white;

        // Sambungkan komponen ke field script
        this.popupPanel = panelObj;
        this.titleTMP = tTMP;
        this.descTMP = dTMP;
        this.closeButton = btn;

        btn.onClick.AddListener(ClosePopup);

        Debug.Log("[ItemPopupUI] Panel Pop-up UI berhasil dirakit otomatis di Canvas!");
    }
}
