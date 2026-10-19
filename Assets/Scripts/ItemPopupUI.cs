using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Sistem UI Pop-Up Modular Universal untuk Seluruh Interaksi Barang & Petunjuk:
/// - Hanya butuh 1 panel UI terpusat di Canvas untuk semua barang di dalam game.
/// - Menampilkan judul, deskripsi/petunjuk, dan ilustrasi/gambar item (preserveAspect = true).
/// - Mendukung preview tata letak manual di Scene View saat Edit Mode.
/// - Dapat dipanggil dari script mana pun dengan 1 baris kode:
///   ItemPopupUI.Show("Nama Barang", "Deskripsi...", spriteIcon);
/// </summary>
public class ItemPopupUI : MonoBehaviour
{
    public static ItemPopupUI Instance { get; private set; }

    [Header("Panel Pop-Up & Overlay")]
    [Tooltip("Panel pop-up UI utama yang berisi judul, gambar, dan teks petunjuk")]
    [SerializeField] private GameObject popupPanel;

    [Tooltip("Panel overlay hitam transparan yang menutupi seluruh layar belakang (dimming)")]
    [SerializeField] private GameObject darkOverlay;

    [Tooltip("Warna dan transparansi overlay hitam di belakang pop-up")]
    [SerializeField] private Color overlayColor = new Color(0f, 0f, 0f, 0.72f);

    [Header("Komponen Teks")]
    [SerializeField] private TextMeshProUGUI titleTMP;
    [SerializeField] private Text titleLegacy;

    [SerializeField] private TextMeshProUGUI descTMP;
    [SerializeField] private Text descLegacy;

    [Header("Komponen Gambar / Ilustrasi Barang")]
    [SerializeField] private Image itemIconImage;

    [Header("Tombol Tutup")]
    [SerializeField] private Button closeButton;

    [Header("Pengaturan Tambahan")]
    [Tooltip("Kunci pergerakan pemain saat pop-up terbuka")]
    [SerializeField] private bool lockPlayerMovement = true;

    [Tooltip("Hentikan waktu (pause) saat pop-up terbuka")]
    [SerializeField] private bool pauseGameWhileOpen = false;

    // Properti Publik
    public GameObject PopupPanel => popupPanel;
    public GameObject DarkOverlay => darkOverlay;
    public Image ItemIconImage => itemIconImage;
    public TextMeshProUGUI TitleTMP => titleTMP;
    public TextMeshProUGUI DescTMP => descTMP;
    public static bool IsOpen { get; private set; } = false;

    // State Internal
    private bool isThisPopupOpen = false;
    private int openedFrame = -1;
    private Action onClosedCallback;

    #region Unity Lifecycle & Input

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this && (name == "Popup_Item_Panel" || name == "ItemPopup_Root"))
        {
            // Jadikan panel bernama Popup_Item_Panel sebagai primary instance
            Instance = this;
        }

        IsOpen = false;
        isThisPopupOpen = false;

        if (popupPanel == null)
        {
            popupPanel = gameObject;
        }

        AutoFindComponents();
        EnsureDarkOverlay();

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(ClosePopup);
        }

        // Selalu sembunyikan pop-up saat game baru dimulai
        if (popupPanel != null) popupPanel.SetActive(false);
        if (darkOverlay != null) darkOverlay.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        IsOpen = false;
        isThisPopupOpen = false;
    }

    private void Update()
    {
        if (!isThisPopupOpen) return;

        // Cegah penutupan instan pada frame yang sama saat tombol [E] ditekan untuk interaksi
        if (Time.frameCount == openedFrame) return;

        // Tutup pop-up jika pemain menekan tombol E, Spasi, atau Escape
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape))
        {
            ClosePopup();
        }
    }

    #endregion

    #region Static Modular API

    /// <summary>
    /// Panggil pop-up informasi singkat hanya dengan pesan:
    /// ItemPopupUI.Show("Pesan informasi...");
    /// </summary>
    public static void Show(string message)
    {
        Show("Informasi", message);
    }

    /// <summary>
    /// Panggil pop-up barang dari script mana pun secara modular hanya dengan 1 baris kode:
    /// ItemPopupUI.Show("Nama Barang", "Deskripsi...", iconSprite);
    /// </summary>
    public static void Show(string title, string description, Sprite icon = null, Action onClose = null)
    {
        ItemPopupUI ui = Instance;

        if (ui == null)
        {
            // Cari objek panel utama jika belum terdaftar
            GameObject candidate = GameObject.Find("Popup_Item_Panel")
                                ?? GameObject.Find("ItemPopup_Root")
                                ?? GameObject.Find("Popup_Petunjuk1_Koran")
                                ?? GameObject.Find("Popup_Poster_Rute");

            if (candidate != null) ui = candidate.GetComponent<ItemPopupUI>();
        }

        if (ui == null)
        {
            ui = FindObjectOfType<ItemPopupUI>(true);
        }

        // Jika benar-benar belum ada di scene, rakit otomatis placeholder-nya di Canvas
        if (ui == null)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            GameObject newObj = new GameObject("Popup_Item_Panel");
            if (canvas != null) newObj.transform.SetParent(canvas.transform, false);
            ui = newObj.AddComponent<ItemPopupUI>();
            ui.BuildUIPanelAutomatically();
        }

        ui.ShowPopup(title, description, icon, onClose);
    }

    #endregion

    #region Show & Close Logic

    /// <summary>
    /// Membuka pop-up dengan judul, deskripsi, gambar barang, serta callback opsional saat ditutup
    /// </summary>
    public void ShowPopup(string title, string description, Sprite icon = null, Action onClose = null)
    {
        onClosedCallback = onClose;

        if (popupPanel == null)
        {
            popupPanel = gameObject;
        }

        AutoFindComponents();
        EnsureDarkOverlay();

        // 1. Tampilkan Judul
        if (titleTMP != null) titleTMP.text = title;
        else if (titleLegacy != null) titleLegacy.text = title;

        // 2. Tampilkan Deskripsi / Petunjuk
        if (descTMP != null) descTMP.text = description;
        else if (descLegacy != null) descLegacy.text = description;

        // 3. Tampilkan Gambar / Ilustrasi Barang (jika ada)
        if (itemIconImage != null)
        {
            if (icon != null)
            {
                itemIconImage.sprite = icon;
                itemIconImage.color = Color.white;
                itemIconImage.enabled = true;
                itemIconImage.preserveAspect = true;
                itemIconImage.gameObject.SetActive(true);
            }
            else
            {
                itemIconImage.sprite = null;
                itemIconImage.gameObject.SetActive(false);
            }
        }

        // 4. Pastikan hierarki parent aktif & angkat ke layer terdepan
        EnsureParentsActive(transform);

        if (darkOverlay != null)
        {
            darkOverlay.SetActive(true);
            // Posisikan overlay tepat di belakang popupPanel
            if (popupPanel != null && darkOverlay.transform.parent == popupPanel.transform.parent)
            {
                int panelIdx = popupPanel.transform.GetSiblingIndex();
                darkOverlay.transform.SetSiblingIndex(Mathf.Max(0, panelIdx));
            }
        }

        if (popupPanel != null)
        {
            popupPanel.SetActive(true);
            popupPanel.transform.SetAsLastSibling();
        }

        // 5. Kunci gerakan pemain
        if (lockPlayerMovement)
        {
            PlayerController2D player = FindObjectOfType<PlayerController2D>();
            if (player != null) player.SetMovementLocked(true);
        }

        if (pauseGameWhileOpen)
        {
            Time.timeScale = 0f;
        }

        isThisPopupOpen = true;
        IsOpen = true;
        openedFrame = Time.frameCount;

        Debug.Log($"[ItemPopupUI] Pop-up '{title}' terbuka di layar!");
    }

    /// <summary>
    /// Overload kompatibilitas legacy untuk script lama yang memanggil 3 parameter
    /// </summary>
    public void ShowPopup(string title, string description, Sprite icon)
    {
        ShowPopup(title, description, icon, null);
    }

    /// <summary>
    /// Menutup pop-up UI dan memulihkan pergerakan pemain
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
        isThisPopupOpen = false;

        if (pauseGameWhileOpen)
        {
            Time.timeScale = 1f;
        }

        if (lockPlayerMovement)
        {
            PlayerController2D player = FindObjectOfType<PlayerController2D>();
            if (player != null) player.SetMovementLocked(false);
        }

        // Panggil callback aksi (misal masukkan barang ke inventaris atau trigger event lanjutan)
        Action cb = onClosedCallback;
        onClosedCallback = null;
        cb?.Invoke();
    }

    #endregion

    #region Edit Mode Scene Layout Helpers

    [ContextMenu("👁️ Tampilkan UI di Scene (Edit Mode)")]
    public void ShowInScene()
    {
        if (popupPanel == null)
        {
            BuildUIPanelAutomatically();
        }

        AutoFindComponents();
        EnsureDarkOverlay();

        // Berikan teks & gambar placeholder jika kosong agar terlihat di Scene View
        if (titleTMP != null && string.IsNullOrEmpty(titleTMP.text))
        {
            titleTMP.text = "Judul Barang (Placeholder)";
        }
        if (descTMP != null && string.IsNullOrEmpty(descTMP.text))
        {
            descTMP.text = "Teks deskripsi petunjuk barang... Anda bisa menggeser posisi teks ini, mengatur ukuran font, dan mengatur layout sesuai keinginan dengan Rect Tool (T).";
        }
        if (itemIconImage != null)
        {
            itemIconImage.gameObject.SetActive(true);
            if (itemIconImage.sprite == null)
            {
#if UNITY_EDITOR
                Sprite sample = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Petunjuk 1.png")
                             ?? UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Rute.png");
                if (sample != null) itemIconImage.sprite = sample;
#endif
            }
        }

        if (darkOverlay != null) darkOverlay.SetActive(true);
        if (popupPanel != null)
        {
            popupPanel.SetActive(true);
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.Selection.activeGameObject = popupPanel;
                UnityEditor.SceneView.lastActiveSceneView?.FrameSelected();
                UnityEditor.EditorUtility.SetDirty(this);
                UnityEditor.EditorUtility.SetDirty(popupPanel);
            }
#endif
        }
    }

    [ContextMenu("🙈 Sembunyikan UI dari Scene")]
    public void HideInScene()
    {
        if (popupPanel != null) popupPanel.SetActive(false);
        if (darkOverlay != null) darkOverlay.SetActive(false);

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.EditorUtility.SetDirty(this);
            if (popupPanel != null) UnityEditor.EditorUtility.SetDirty(popupPanel);
            if (darkOverlay != null) UnityEditor.EditorUtility.SetDirty(darkOverlay);
        }
#endif
    }

    #endregion

    #region Hierarchy Helpers & Automatic Wiring

    /// <summary>
    /// Mencari referensi komponen anak secara otomatis tanpa mengubah tata letak posisi buatan pengguna
    /// </summary>
    public void AutoFindComponents()
    {
        if (popupPanel == null) popupPanel = gameObject;

        if (titleTMP == null && titleLegacy == null && popupPanel != null)
        {
            titleTMP = popupPanel.transform.Find("Title_Text")?.GetComponent<TextMeshProUGUI>()
                    ?? popupPanel.transform.Find("Title")?.GetComponent<TextMeshProUGUI>()
                    ?? popupPanel.GetComponentInChildren<TextMeshProUGUI>();
        }

        if (descTMP == null && descLegacy == null && popupPanel != null)
        {
            descTMP = popupPanel.transform.Find("Desc_Text")?.GetComponent<TextMeshProUGUI>()
                   ?? popupPanel.transform.Find("Desc")?.GetComponent<TextMeshProUGUI>()
                   ?? popupPanel.transform.Find("Description")?.GetComponent<TextMeshProUGUI>();
        }

        EnsureIconImage();

        if (closeButton == null && popupPanel != null)
        {
            closeButton = popupPanel.transform.Find("Button_Tutup")?.GetComponent<Button>()
                       ?? popupPanel.transform.Find("CloseButton")?.GetComponent<Button>()
                       ?? popupPanel.GetComponentInChildren<Button>(true);
        }
    }

    /// <summary>
    /// Memastikan objek child Item_Icon ada dan terpisah dari background panel
    /// </summary>
    public void EnsureIconImage()
    {
        if (popupPanel == null) popupPanel = gameObject;

        // 1. Jika itemIconImage menunjuk ke background panel itu sendiri, lepaskan referensinya!
        if (itemIconImage != null && itemIconImage.gameObject == popupPanel)
        {
            itemIconImage = null;
        }

        // 2. Cari child khusus bernama Item_Icon / Icon / Item_Illustration
        if (itemIconImage == null)
        {
            Transform iconT = popupPanel.transform.Find("Item_Icon") 
                           ?? popupPanel.transform.Find("Icon")
                           ?? popupPanel.transform.Find("Item_Illustration");

            if (iconT != null && iconT.gameObject != popupPanel)
            {
                itemIconImage = iconT.GetComponent<Image>();
            }
        }

        // 3. Jika benar-benar belum ada child Item_Icon di dalam panel, BUATKAN OTOMATIS!
        if (itemIconImage == null && popupPanel != null)
        {
            GameObject iconObj = new GameObject("Item_Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObj.transform.SetParent(popupPanel.transform, false);

            RectTransform iconRT = iconObj.GetComponent<RectTransform>();
            iconRT.anchorMin = new Vector2(0.5f, 0.5f);
            iconRT.anchorMax = new Vector2(0.5f, 0.5f);
            iconRT.pivot = new Vector2(0.5f, 0.5f);
            iconRT.anchoredPosition = new Vector2(0f, 35f);
            iconRT.sizeDelta = new Vector2(260f, 200f);

            itemIconImage = iconObj.GetComponent<Image>();
            itemIconImage.preserveAspect = true;

            // Posisikan di bawah Separator_Line jika ada
            Transform sep = popupPanel.transform.Find("Separator_Line");
            if (sep != null)
            {
                iconObj.transform.SetSiblingIndex(sep.GetSiblingIndex() + 1);
            }

            Debug.Log("[ItemPopupUI] Child 'Item_Icon' berhasil dibuat otomatis di dalam Popup_Item_Panel!");
        }

        if (itemIconImage != null)
        {
            itemIconImage.preserveAspect = true;
        }
    }

    /// <summary>
    /// Memastikan objek dark overlay hitam tersedia di canvas
    /// </summary>
    public void EnsureDarkOverlay()
    {
        if (darkOverlay != null) return;

        Canvas canvas = GetComponentInParent<Canvas>() ?? FindObjectOfType<Canvas>();
        if (canvas == null) return;

        Transform existingOverlay = canvas.transform.Find("Popup_Overlay") 
                                 ?? canvas.transform.Find("[HUD & SYSTEM]/Popup_Overlay");
        if (existingOverlay != null)
        {
            darkOverlay = existingOverlay.gameObject;
        }
        else
        {
            GameObject overlayObj = new GameObject("Popup_Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            overlayObj.transform.SetParent(canvas.transform, false);

            RectTransform rt = overlayObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = overlayObj.GetComponent<Image>();
            img.color = overlayColor;
            img.raycastTarget = true;

            Button btn = overlayObj.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(ClosePopup);

            overlayObj.SetActive(false);
            darkOverlay = overlayObj;
        }

        if (darkOverlay != null)
        {
            Button btn = darkOverlay.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveListener(ClosePopup);
                btn.onClick.AddListener(ClosePopup);
            }
        }
    }

    private void EnsureParentsActive(Transform t)
    {
        Transform p = t;
        while (p != null)
        {
            if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);
            p = p.parent;
        }
    }

    /// <summary>
    /// Merakit panel placeholder awal jika Canvas masih kosong melompong.
    /// Tidak akan menimpa posisi jika panel sudah ada di Scene!
    /// </summary>
    public void BuildUIPanelAutomatically()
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

        Transform targetParent = canvas.transform.Find("[HUD & SYSTEM]") ?? canvas.transform;

        // Cek jika sudah ada objek Popup_Item_Panel
        Transform existingPanel = targetParent.Find("Popup_Item_Panel") ?? canvas.transform.Find("Popup_Item_Panel");
        if (existingPanel != null)
        {
            this.popupPanel = existingPanel.gameObject;
            AutoFindComponents();
            EnsureDarkOverlay();
            return;
        }

        EnsureDarkOverlay();

        // 1. Container Panel Utama (Card Tengah)
        GameObject panelObj = new GameObject("Popup_Item_Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panelObj.transform.SetParent(targetParent, false);
        RectTransform panelRT = panelObj.GetComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.5f, 0.5f);
        panelRT.anchorMax = new Vector2(0.5f, 0.5f);
        panelRT.pivot = new Vector2(0.5f, 0.5f);
        panelRT.anchoredPosition = Vector2.zero;
        panelRT.sizeDelta = new Vector2(640f, 420f);

        Image panelImg = panelObj.GetComponent<Image>();
        panelImg.color = new Color(0.12f, 0.14f, 0.18f, 0.96f); // Gelap elegan

        Outline outline = panelObj.AddComponent<Outline>();
        outline.effectColor = new Color(0.9f, 0.75f, 0.25f, 0.9f); // Gold border
        outline.effectDistance = new Vector2(3f, -3f);

        // 2. Judul
        GameObject titleObj = new GameObject("Title_Text", typeof(RectTransform));
        titleObj.transform.SetParent(panelObj.transform, false);
        RectTransform titleRT = titleObj.GetComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0.5f, 1f);
        titleRT.anchorMax = new Vector2(0.5f, 1f);
        titleRT.pivot = new Vector2(0.5f, 1f);
        titleRT.anchoredPosition = new Vector2(0f, -20f);
        titleRT.sizeDelta = new Vector2(580f, 45f);

        TextMeshProUGUI tTMP = titleObj.AddComponent<TextMeshProUGUI>();
        tTMP.text = "Petunjuk Ditemukan!";
        tTMP.fontSize = 26;
        tTMP.fontStyle = FontStyles.Bold;
        tTMP.alignment = TextAlignmentOptions.Center;
        tTMP.color = new Color(1f, 0.85f, 0.35f, 1f);

        // 3. Garis Pembatas
        GameObject lineObj = new GameObject("Separator_Line", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        lineObj.transform.SetParent(panelObj.transform, false);
        RectTransform lineRT = lineObj.GetComponent<RectTransform>();
        lineRT.anchorMin = new Vector2(0.5f, 1f);
        lineRT.anchorMax = new Vector2(0.5f, 1f);
        lineRT.anchoredPosition = new Vector2(0f, -68f);
        lineRT.sizeDelta = new Vector2(540f, 2f);
        Image lineImg = lineObj.GetComponent<Image>();
        lineImg.color = new Color(0.9f, 0.75f, 0.25f, 0.45f);

        // 4. Gambar / Ilustrasi Barang (Item_Icon)
        GameObject iconObj = new GameObject("Item_Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconObj.transform.SetParent(panelObj.transform, false);
        RectTransform iconRT = iconObj.GetComponent<RectTransform>();
        iconRT.anchorMin = new Vector2(0.5f, 0.5f);
        iconRT.anchorMax = new Vector2(0.5f, 0.5f);
        iconRT.pivot = new Vector2(0.5f, 0.5f);
        iconRT.anchoredPosition = new Vector2(0f, 30f);
        iconRT.sizeDelta = new Vector2(240f, 180f);

        Image iconImg = iconObj.GetComponent<Image>();
        iconImg.preserveAspect = true;

        // 5. Teks Deskripsi
        GameObject descObj = new GameObject("Desc_Text", typeof(RectTransform));
        descObj.transform.SetParent(panelObj.transform, false);
        RectTransform descRT = descObj.GetComponent<RectTransform>();
        descRT.anchorMin = new Vector2(0.5f, 0f);
        descRT.anchorMax = new Vector2(0.5f, 0f);
        descRT.pivot = new Vector2(0.5f, 0f);
        descRT.anchoredPosition = new Vector2(0f, 75f);
        descRT.sizeDelta = new Vector2(540f, 90f);

        TextMeshProUGUI dTMP = descObj.AddComponent<TextMeshProUGUI>();
        dTMP.text = "Deskripsi petunjuk atau barang...";
        dTMP.fontSize = 18;
        dTMP.alignment = TextAlignmentOptions.Center;
        dTMP.color = new Color(0.92f, 0.92f, 0.92f, 1f);
        dTMP.enableWordWrapping = true;

        // 6. Tombol Tutup
        GameObject btnObj = new GameObject("Button_Tutup", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(panelObj.transform, false);
        RectTransform btnRT = btnObj.GetComponent<RectTransform>();
        btnRT.anchorMin = new Vector2(0.5f, 0f);
        btnRT.anchorMax = new Vector2(0.5f, 0f);
        btnRT.pivot = new Vector2(0.5f, 0f);
        btnRT.anchoredPosition = new Vector2(0f, 18f);
        btnRT.sizeDelta = new Vector2(180f, 44f);

        Image btnImg = btnObj.GetComponent<Image>();
        btnImg.color = new Color(0.85f, 0.35f, 0.25f, 1f);

        Button btn = btnObj.GetComponent<Button>();
        btn.onClick.AddListener(ClosePopup);

        GameObject btnTextObj = new GameObject("Text_Button", typeof(RectTransform));
        btnTextObj.transform.SetParent(btnObj.transform, false);
        RectTransform btnTextRT = btnTextObj.GetComponent<RectTransform>();
        btnTextRT.anchorMin = Vector2.zero;
        btnTextRT.anchorMax = Vector2.one;
        btnTextRT.sizeDelta = Vector2.zero;

        TextMeshProUGUI btnTMP = btnTextObj.AddComponent<TextMeshProUGUI>();
        btnTMP.text = "TUTUP [E]";
        btnTMP.fontSize = 18;
        btnTMP.fontStyle = FontStyles.Bold;
        btnTMP.alignment = TextAlignmentOptions.Center;
        btnTMP.color = Color.white;

        // Sambungkan referensi
        this.popupPanel = panelObj;
        this.titleTMP = tTMP;
        this.descTMP = dTMP;
        this.itemIconImage = iconImg;
        this.closeButton = btn;

        panelObj.SetActive(false);
    }

    #endregion
}
