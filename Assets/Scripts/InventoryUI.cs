using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Data representasi satu barang di dalam inventaris pemain.
/// </summary>
[System.Serializable]
public class InventoryItem
{
    public string title;
    [TextArea(2, 6)]
    public string description;
    public Sprite icon;

    public InventoryItem(string title, string description, Sprite icon = null)
    {
        this.title = title;
        this.description = description;
        this.icon = icon;
    }
}

/// <summary>
/// Mengelola UI Inventaris di pojok kiri bawah layar.
/// Menyimpan barang yang sudah diambil pemain dan menampilkan tombol untuk
/// membuka kembali pop-up informasi detail barang tersebut kapan saja.
/// Mendukung preview langsung di Scene View saat Edit Mode.
/// </summary>
public class InventoryUI : MonoBehaviour
{
    public static InventoryUI Instance { get; private set; }

    [Header("Referensi UI")]
    [Tooltip("Panel root inventaris di pojok kiri bawah")]
    [SerializeField] private GameObject inventoryRoot;

    [Tooltip("Tombol utama untuk membuka/tutup daftar barang tas di kiri bawah")]
    [SerializeField] private Button toggleBagButton;

    [Tooltip("Teks pada tombol tas (misal: '🎒 TAS (1)')")]
    [SerializeField] private TextMeshProUGUI bagButtonText;

    [Tooltip("Container nampan tempat tombol-tombol slot barang dimunculkan")]
    [SerializeField] private Transform itemsContainer;

    [Header("Pengaturan Tampilan")]
    [Tooltip("Tombol shortcut keyboard untuk toggle inventaris")]
    [SerializeField] private KeyCode toggleKey = KeyCode.I;

    [Tooltip("Apakah daftar barang langsung terbuka saat barang baru diambil")]
    [SerializeField] private bool autoOpenOnNewItem = true;

    // Daftar barang yang saat ini dimiliki pemain
    [SerializeField] private List<InventoryItem> itemsList = new List<InventoryItem>();

    // Status apakah nampan daftar barang sedang terbuka
    private bool isTrayOpen = true;

    // Properti Publik
    public GameObject InventoryRoot => inventoryRoot;
    public Button ToggleBagButton => toggleBagButton;
    public Transform ItemsContainer => itemsContainer;
    public bool IsTrayOpen => isTrayOpen;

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

        // Bersihkan slot preview jika ada yang tersisa dari Edit Mode
        ClearPreviewSlots();

        // Jika UI belum dirakit di Inspector, bangun otomatis sekarang!
        if (inventoryRoot == null || itemsContainer == null || toggleBagButton == null)
        {
            BuildInventoryUIAutomatically();
        }

        // Hubungkan klik tombol tas
        if (toggleBagButton != null)
        {
            toggleBagButton.onClick.RemoveAllListeners();
            toggleBagButton.onClick.AddListener(ToggleBagTray);
        }

        UpdateBagButtonBadge();
    }

    private void Start()
    {
        ClearPreviewSlots();
        RefreshItemsUI();
    }

    private void Update()
    {
        // Cegah input jika pop-up informasi atau dialog sedang terbuka
        if (ItemPopupUI.IsOpen || NPCDialogueUI.IsOpen) return;

        // Shortcut keyboard 'I' untuk buka/tutup tas inventaris
        if (Input.GetKeyDown(toggleKey))
        {
            ToggleBagTray();
        }
    }

    /// <summary>
    /// Menambahkan barang yang baru diambil pemain ke inventaris.
    /// Otomatis membuat tombol barang di kiri bawah agar bisa diklik ulang!
    /// </summary>
    public void AddItem(string title, string description, Sprite icon = null)
    {
        // Cegah duplikasi jika barang dengan judul yang sama sudah ada di tas
        InventoryItem existing = itemsList.Find(i => i.title == title);
        if (existing == null)
        {
            InventoryItem newItem = new InventoryItem(title, description, icon);
            itemsList.Add(newItem);
            Debug.Log($"[Inventory] Barang '{title}' berhasil disimpan ke inventaris!");
        }
        else
        {
            // Perbarui deskripsi jika ada perubahan
            existing.description = description;
            if (icon != null) existing.icon = icon;
        }

        UpdateBagButtonBadge();

        if (autoOpenOnNewItem)
        {
            SetTrayOpen(true);
        }

        RefreshItemsUI();
    }

    /// <summary>
    /// Membuka kembali pop-up detail informasi barang saat tombol barang diklik pemain.
    /// </summary>
    public void InspectItem(InventoryItem item)
    {
        if (item == null) return;
        ItemPopupUI.Show(item.title, item.description, item.icon);
    }

    /// <summary>
    /// Buka / tutup nampan daftar barang di atas tombol tas
    /// </summary>
    public void ToggleBagTray()
    {
        SetTrayOpen(!isTrayOpen);
    }

    public void SetTrayOpen(bool open)
    {
        isTrayOpen = open;
        if (itemsContainer != null)
        {
            itemsContainer.gameObject.SetActive(isTrayOpen);
        }
    }

    /// <summary>
    /// Memperbarui label jumlah barang di tombol tas (misal: "🎒 TAS (1) [I]")
    /// </summary>
    private void UpdateBagButtonBadge()
    {
        if (bagButtonText != null)
        {
            bagButtonText.text = $"🎒 TAS ({itemsList.Count}) [I]";
        }
    }

    /// <summary>
    /// Memperbarui dan merender ulang semua tombol slot barang di nampan inventaris
    /// </summary>
    public void RefreshItemsUI()
    {
        if (itemsContainer == null) return;

        // Bersihkan tombol-tombol lama
        for (int i = itemsContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(itemsContainer.GetChild(i).gameObject);
        }

        // Jika tas masih kosong, jangan buat tombol apa-apa
        if (itemsList.Count == 0)
        {
            return;
        }

        // Buat tombol untuk setiap barang yang dimiliki
        foreach (InventoryItem item in itemsList)
        {
            CreateItemSlotButton(item, false);
        }
    }

    /// <summary>
    /// Membuat satu tombol barang di dalam container pojok kiri bawah
    /// </summary>
    private GameObject CreateItemSlotButton(InventoryItem item, bool isPreview)
    {
        string slotName = isPreview ? $"[PREVIEW] ItemSlot_{item.title}" : $"ItemSlot_{item.title}";
        GameObject slotObj = new GameObject(slotName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        slotObj.transform.SetParent(itemsContainer, false);

        RectTransform slotRT = slotObj.GetComponent<RectTransform>();
        slotRT.sizeDelta = new Vector2(230f, 52f);

        Image slotImg = slotObj.GetComponent<Image>();
        slotImg.color = new Color(0.12f, 0.15f, 0.20f, 0.95f); // Dark Charcoal Blue

        Outline outline = slotObj.AddComponent<Outline>();
        outline.effectColor = new Color(0.9f, 0.75f, 0.25f, 0.8f); // Gold Border
        outline.effectDistance = new Vector2(2f, -2f);

        Button slotBtn = slotObj.GetComponent<Button>();
        ColorBlock colors = slotBtn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.2f, 1.15f, 0.8f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        slotBtn.colors = colors;

        // 1. Gambar Ikon Barang (Kiri)
        GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconObj.transform.SetParent(slotObj.transform, false);
        RectTransform iconRT = iconObj.GetComponent<RectTransform>();
        iconRT.anchorMin = new Vector2(0f, 0.5f);
        iconRT.anchorMax = new Vector2(0f, 0.5f);
        iconRT.pivot = new Vector2(0f, 0.5f);
        iconRT.anchoredPosition = new Vector2(8f, 0f);
        iconRT.sizeDelta = new Vector2(36f, 36f);

        Image iconImg = iconObj.GetComponent<Image>();
        iconImg.preserveAspect = true;
        if (item.icon != null)
        {
            iconImg.sprite = item.icon;
            iconImg.color = Color.white;
        }
        else
        {
            iconImg.color = new Color(1f, 0.82f, 0.25f, 1f);
        }

        // Simbol teks cadangan jika ikon belum ada sprite
        if (item.icon == null)
        {
            GameObject symObj = new GameObject("SymbolText", typeof(RectTransform));
            symObj.transform.SetParent(iconObj.transform, false);
            RectTransform symRT = symObj.GetComponent<RectTransform>();
            symRT.anchorMin = Vector2.zero;
            symRT.anchorMax = Vector2.one;
            symRT.sizeDelta = Vector2.zero;

            TextMeshProUGUI symTMP = symObj.AddComponent<TextMeshProUGUI>();
            symTMP.text = "✉";
            symTMP.fontSize = 20;
            symTMP.alignment = TextAlignmentOptions.Center;
            symTMP.color = new Color(0.15f, 0.15f, 0.15f, 1f);
        }

        // 2. Teks Judul Barang
        GameObject titleObj = new GameObject("TitleText", typeof(RectTransform));
        titleObj.transform.SetParent(slotObj.transform, false);
        RectTransform titleRT = titleObj.GetComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0f, 0.5f);
        titleRT.anchorMax = new Vector2(0f, 0.5f);
        titleRT.pivot = new Vector2(0f, 0.5f);
        titleRT.anchoredPosition = new Vector2(52f, 10f);
        titleRT.sizeDelta = new Vector2(170f, 22f);

        TextMeshProUGUI titleTMP = titleObj.AddComponent<TextMeshProUGUI>();
        titleTMP.text = item.title;
        titleTMP.fontSize = 15;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.alignment = TextAlignmentOptions.Left;
        titleTMP.color = new Color(1f, 0.88f, 0.45f, 1f); // Emas cerah
        titleTMP.overflowMode = TextOverflowModes.Ellipsis;

        // 3. Teks Petunjuk 'Klik untuk baca'
        GameObject hintObj = new GameObject("HintText", typeof(RectTransform));
        hintObj.transform.SetParent(slotObj.transform, false);
        RectTransform hintRT = hintObj.GetComponent<RectTransform>();
        hintRT.anchorMin = new Vector2(0f, 0.5f);
        hintRT.anchorMax = new Vector2(0f, 0.5f);
        hintRT.pivot = new Vector2(0f, 0.5f);
        hintRT.anchoredPosition = new Vector2(52f, -11f);
        hintRT.sizeDelta = new Vector2(170f, 18f);

        TextMeshProUGUI hintTMP = hintObj.AddComponent<TextMeshProUGUI>();
        hintTMP.text = "🔍 Klik untuk baca";
        hintTMP.fontSize = 11;
        hintTMP.alignment = TextAlignmentOptions.Left;
        hintTMP.color = new Color(0.75f, 0.82f, 0.90f, 0.85f); // Cyan-gray lembut

        // Hubungkan aksi klik untuk membuka kembali pop-up informasi barang
        slotBtn.onClick.AddListener(() => InspectItem(item));

        return slotObj;
    }

    #region Edit Mode Scene Layout Helpers

    /// <summary>
    /// Memunculkan nampan Items_Tray dan mengisi contoh slot barang di Scene View
    /// agar pengembang bisa menata posisi, ukuran, dan gambar latar belakangnya secara visual!
    /// </summary>
    [ContextMenu("👁️ Tampilkan Items Tray di Scene (Edit Mode)")]
    public void ShowTrayInScene()
    {
        if (inventoryRoot == null || itemsContainer == null || toggleBagButton == null)
        {
            BuildInventoryUIAutomatically();
        }

        if (inventoryRoot != null) inventoryRoot.SetActive(true);
        if (itemsContainer != null) itemsContainer.gameObject.SetActive(true);

        EnsureTrayVisual();

        // Buat slot contoh (preview) jika container masih kosong
        if (itemsContainer != null && itemsContainer.childCount == 0)
        {
#if UNITY_EDITOR
            Sprite s1 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Petunjuk 1.png");
            Sprite s2 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Rute.png");
#else
            Sprite s1 = null;
            Sprite s2 = null;
#endif
            InventoryItem preview1 = new InventoryItem("Petunjuk 1: Koran Misterius", "Koran harian Daily Newes...", s1);
            InventoryItem preview2 = new InventoryItem("Poster Rute Kereta", "Peta rute kereta lintas stasiun...", s2);

            CreateItemSlotButton(preview1, true);
            CreateItemSlotButton(preview2, true);
        }

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            GameObject targetFocus = itemsContainer != null ? itemsContainer.gameObject : inventoryRoot;
            UnityEditor.Selection.activeGameObject = targetFocus;
            UnityEditor.SceneView.lastActiveSceneView?.FrameSelected();
            UnityEditor.EditorUtility.SetDirty(this);
            if (inventoryRoot != null) UnityEditor.EditorUtility.SetDirty(inventoryRoot);
        }
#endif
    }

    /// <summary>
    /// Membersihkan slot preview dari Items_Tray
    /// </summary>
    [ContextMenu("🙈 Bersihkan / Sembunyikan Preview dari Scene")]
    public void HidePreviewInScene()
    {
        ClearPreviewSlots();

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.EditorUtility.SetDirty(this);
            if (itemsContainer != null) UnityEditor.EditorUtility.SetDirty(itemsContainer.gameObject);
        }
#endif
    }

    /// <summary>
    /// Menghapus semua slot yang berawalan [PREVIEW]
    /// </summary>
    public void ClearPreviewSlots()
    {
        if (itemsContainer == null) return;

        for (int i = itemsContainer.childCount - 1; i >= 0; i--)
        {
            Transform child = itemsContainer.GetChild(i);
            if (child.name.StartsWith("[PREVIEW]"))
            {
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }
    }

    /// <summary>
    /// Memastikan Items_Tray memiliki Image background opsional yang bisa diatur gambarnya oleh user
    /// </summary>
    public void EnsureTrayVisual()
    {
        if (itemsContainer == null) return;

        Image trayImg = itemsContainer.GetComponent<Image>();
        if (trayImg == null)
        {
            trayImg = itemsContainer.gameObject.AddComponent<Image>();
            trayImg.color = new Color(0.08f, 0.10f, 0.14f, 0.70f); // Panel semi-transparan elegan
            trayImg.raycastTarget = false;
        }
    }

    #endregion

    #region Automatic Builder

    /// <summary>
    /// Merakit UI Inventaris secara otomatis di Canvas di pojok kiri bawah
    /// </summary>
    public void BuildInventoryUIAutomatically()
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

        // Cek jika sudah ada objek Inventory_Root sebelumnya
        Transform existingRoot = targetParent.Find("Inventory_Root") ?? canvas.transform.Find("Inventory_Root");
        if (existingRoot != null)
        {
            this.inventoryRoot = existingRoot.gameObject;
            this.toggleBagButton = existingRoot.Find("Button_Toggle_Bag")?.GetComponent<Button>();
            this.bagButtonText = this.toggleBagButton != null ? this.toggleBagButton.GetComponentInChildren<TextMeshProUGUI>() : null;
            this.itemsContainer = existingRoot.Find("Items_Tray");
            EnsureTrayVisual();
            return;
        }

        // 1. Root Container di Pojok Kiri Bawah (Bottom-Left)
        GameObject rootObj = new GameObject("Inventory_Root", typeof(RectTransform));
        rootObj.transform.SetParent(targetParent, false);
        RectTransform rootRT = rootObj.GetComponent<RectTransform>();
        rootRT.anchorMin = new Vector2(0f, 0f);
        rootRT.anchorMax = new Vector2(0f, 0f);
        rootRT.pivot = new Vector2(0f, 0f);
        rootRT.anchoredPosition = new Vector2(35f, 35f);
        rootRT.sizeDelta = new Vector2(240f, 320f);

        // 2. Tombol Tas Utama (Bottom-Left Button)
        GameObject btnObj = new GameObject("Button_Toggle_Bag", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(rootObj.transform, false);
        RectTransform btnRT = btnObj.GetComponent<RectTransform>();
        btnRT.anchorMin = new Vector2(0f, 0f);
        btnRT.anchorMax = new Vector2(0f, 0f);
        btnRT.pivot = new Vector2(0f, 0f);
        btnRT.anchoredPosition = new Vector2(0f, 0f);
        btnRT.sizeDelta = new Vector2(230f, 48f);

        Image btnImg = btnObj.GetComponent<Image>();
        btnImg.color = new Color(0.10f, 0.12f, 0.16f, 0.95f); // Dark luxury

        Outline btnOutline = btnObj.AddComponent<Outline>();
        btnOutline.effectColor = new Color(0.9f, 0.75f, 0.25f, 0.9f);
        btnOutline.effectDistance = new Vector2(2.5f, -2.5f);

        Button btn = btnObj.GetComponent<Button>();
        ColorBlock btnColors = btn.colors;
        btnColors.highlightedColor = new Color(0.25f, 0.30f, 0.40f);
        btnColors.pressedColor = new Color(0.08f, 0.10f, 0.12f);
        btn.colors = btnColors;

        // Teks Tombol Tas
        GameObject btnTextObj = new GameObject("Text_Bag", typeof(RectTransform));
        btnTextObj.transform.SetParent(btnObj.transform, false);
        RectTransform btnTextRT = btnTextObj.GetComponent<RectTransform>();
        btnTextRT.anchorMin = Vector2.zero;
        btnTextRT.anchorMax = Vector2.one;
        btnTextRT.sizeDelta = Vector2.zero;

        TextMeshProUGUI bTMP = btnTextObj.AddComponent<TextMeshProUGUI>();
        bTMP.text = "🎒 TAS (0) [I]";
        bTMP.fontSize = 18;
        bTMP.fontStyle = FontStyles.Bold;
        bTMP.alignment = TextAlignmentOptions.Center;
        bTMP.color = new Color(1f, 0.85f, 0.35f, 1f); // Emas

        // 3. Container Slot Barang (Items_Tray)
        GameObject containerObj = new GameObject("Items_Tray", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        containerObj.transform.SetParent(rootObj.transform, false);
        RectTransform containerRT = containerObj.GetComponent<RectTransform>();
        containerRT.anchorMin = new Vector2(0f, 0f);
        containerRT.anchorMax = new Vector2(0f, 0f);
        containerRT.pivot = new Vector2(0f, 0f);
        containerRT.anchoredPosition = new Vector2(0f, 56f);
        containerRT.sizeDelta = new Vector2(230f, 250f);

        Image trayImg = containerObj.GetComponent<Image>();
        trayImg.color = new Color(0.08f, 0.10f, 0.14f, 0.70f);
        trayImg.raycastTarget = false;

        VerticalLayoutGroup vlg = containerObj.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.childAlignment = TextAnchor.LowerLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter csf = containerObj.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Hubungkan referensi
        this.inventoryRoot = rootObj;
        this.toggleBagButton = btn;
        this.bagButtonText = bTMP;
        this.itemsContainer = containerObj.transform;

        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(ToggleBagTray);

        Debug.Log("[InventoryUI] UI Inventaris di pojok kiri bawah berhasil dirakit otomatis di Canvas!");
    }

    #endregion
}
