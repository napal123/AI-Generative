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
/// Mendukung kustomisasi gambar slot barang (Inventory item.png) dan template visual.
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

    [Header("Desain & Visual Tombol Slot Barang (Kustomisasi)")]
    [Tooltip("Gambar/Sprite background untuk setiap tombol slot barang di nampan (misal: Inventory item.png)")]
    [SerializeField] private Sprite slotBackgroundSprite;

    [Tooltip("Warna background tombol slot barang (gunakan putih jika gambar sudah berwarna)")]
    [SerializeField] private Color slotBackgroundColor = Color.white;

    [Tooltip("Ukuran tiap tombol slot barang (Lebar x Tinggi)")]
    [SerializeField] private Vector2 slotSize = new Vector2(230f, 90f);

    [Tooltip("Template GameObject slot barang (opsional). Jika diisi, semua gaya visual, posisi teks & ikon akan di-clone persis saat game dimainkan")]
    [SerializeField] private GameObject slotTemplate;

    [Header("Visual Tombol Tas (Sheets / Tampilan Terbuka & Tertutup)")]
    [Tooltip("Gambar/Sprite tombol saat tas belum dibuka / tertutup (default: Inventory.png)")]
    [SerializeField] private Sprite bagClosedSprite;

    [Tooltip("Gambar/Sprite tombol saat tas dibuka / aktif (default: Inventory Active.png)")]
    [SerializeField] private Sprite bagOpenSprite;

    [Header("Pengaturan Tampilan")]
    [Tooltip("Tombol shortcut keyboard untuk toggle inventaris")]
    [SerializeField] private KeyCode toggleKey = KeyCode.I;

    [Tooltip("Apakah daftar barang langsung terbuka saat barang baru diambil")]
    [SerializeField] private bool autoOpenOnNewItem = true;

    [Header("Pengaturan Loop Reset")]
    [Tooltip("Centang agar inventaris dikosongkan kembali saat pemain tertangkap / waktu loop di-reset ke 11:00")]
    [SerializeField] private bool resetOnLoopFail = true;

    // Daftar barang yang saat ini dimiliki pemain
    [SerializeField] private List<InventoryItem> itemsList = new List<InventoryItem>();

    // Status apakah nampan daftar barang sedang terbuka
    private bool isTrayOpen = false;

    // Properti Publik
    public GameObject InventoryRoot => inventoryRoot;
    public Button ToggleBagButton => toggleBagButton;
    public Transform ItemsContainer => itemsContainer;
    public Sprite SlotBackgroundSprite { get => slotBackgroundSprite; set => slotBackgroundSprite = value; }
    public Color SlotBackgroundColor { get => slotBackgroundColor; set => slotBackgroundColor = value; }
    public Vector2 SlotSize { get => slotSize; set => slotSize = value; }
    public GameObject SlotTemplate { get => slotTemplate; set => slotTemplate = value; }
    public Sprite BagClosedSprite { get => bagClosedSprite; set => bagClosedSprite = value; }
    public Sprite BagOpenSprite { get => bagOpenSprite; set => bagOpenSprite = value; }
    public bool IsTrayOpen => isTrayOpen;
    public List<InventoryItem> ItemsList => itemsList;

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

        EnsureBagSprites();

        // 1. Ambil blueprint desain slot (sprite gambar & ukuran) yang telah diedit pengguna di Scene View
        CaptureSlotTemplateFromScene();

        // 2. Bersihkan slot preview agar tas mulai dalam keadaan kosong saat Play
        ClearPreviewSlots();

        // 3. Bangun UI jika belum ada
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

        // Awal mula tas dalam keadaan tertutup
        isTrayOpen = false;
        if (itemsContainer != null)
        {
            itemsContainer.gameObject.SetActive(false);
        }

        UpdateBagButtonVisual();
        UpdateInventoryVisibility();
    }

    private void Start()
    {
        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.OnLoopResetTriggered += HandleLoopReset;
        }

        UpdateInventoryVisibility();
        RefreshItemsUI();
    }

    private void OnDestroy()
    {
        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.OnLoopResetTriggered -= HandleLoopReset;
        }
    }

    /// <summary>
    /// Mengosongkan seluruh isi tas dan menyembunyikan inventaris saat loop waktu ter-reset ke 11:00.
    /// </summary>
    public void ResetInventory()
    {
        if (itemsList != null)
        {
            itemsList.Clear();
        }
        SetTrayOpen(false);
        UpdateInventoryVisibility();
        RefreshItemsUI();
    }

    private void HandleLoopReset(string reason)
    {
        if (resetOnLoopFail)
        {
            ResetInventory();
        }
    }

    private void Update()
    {
        // Cegah input jika pop-up informasi atau dialog sedang terbuka
        if (ItemPopupUI.IsOpen || NPCDialogueUI.IsOpen || SuitcaseLockUI.IsOpen) return;

        // Jika belum ada barang yang ditemukan, shortcut 'I' tidak aktif
        if (itemsList == null || itemsList.Count == 0) return;

        // Shortcut keyboard 'I' untuk buka/tutup tas inventaris
        if (Input.GetKeyDown(toggleKey))
        {
            ToggleBagTray();
        }
    }

    /// <summary>
    /// Memperbarui visibilitas inventaris:
    /// Jika belum ada barang yang ditemukan (itemsList kosong), sembunyikan tas dari layar!
    /// Begitu ada barang yang ditemukan, tas baru dimunculkan.
    /// </summary>
    public void UpdateInventoryVisibility()
    {
        bool hasItems = itemsList != null && itemsList.Count > 0;

        if (inventoryRoot != null)
        {
            inventoryRoot.SetActive(hasItems);
        }
        else if (toggleBagButton != null)
        {
            toggleBagButton.gameObject.SetActive(hasItems);
        }

        if (!hasItems)
        {
            isTrayOpen = false;
            if (itemsContainer != null)
            {
                itemsContainer.gameObject.SetActive(false);
            }
        }
        else
        {
            UpdateBagButtonVisual();
        }
    }

    /// <summary>
    /// Memastikan sprite tas (Inventory.png & Inventory Active.png) terhubung otomatis
    /// </summary>
    private void EnsureBagSprites()
    {
#if UNITY_EDITOR
        if (bagClosedSprite == null)
        {
            bagClosedSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Inventory.png");
        }
        if (bagOpenSprite == null)
        {
            bagOpenSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Inventory Active.png");
        }
#endif
    }

    /// <summary>
    /// Mengubah sprite tombol tas sesuai state:
    /// - Tertutup / Belum dibuka: memakai Inventory.png (bagClosedSprite)
    /// - Terbuka: memakai Inventory Active.png (bagOpenSprite)
    /// </summary>
    public void UpdateBagButtonVisual()
    {
        EnsureBagSprites();
        if (toggleBagButton == null) return;

        Image btnImg = toggleBagButton.GetComponent<Image>();
        if (btnImg != null)
        {
            Sprite targetSprite = isTrayOpen ? bagOpenSprite : bagClosedSprite;
            if (targetSprite != null)
            {
                btnImg.sprite = targetSprite;
                btnImg.color = Color.white;
                btnImg.preserveAspect = true;
            }
        }

        // Matikan outline bawaan agar icon sprite tas terlihat bersih dan sesuai bentuknya
        Outline outline = toggleBagButton.GetComponent<Outline>();
        if (outline != null && (bagClosedSprite != null || bagOpenSprite != null))
        {
            outline.enabled = false;
        }

        UpdateBagButtonBadge();
    }

    /// <summary>
    /// Menambahkan barang yang baru diambil pemain ke inventaris.
    /// Otomatis membuat tombol barang di kiri bawah dengan desain kustom kamu!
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

        // Munculkan inventaris karena sekarang sudah ada barang yang ditemukan!
        UpdateInventoryVisibility();

        if (autoOpenOnNewItem)
        {
            SetTrayOpen(true);
        }
        else
        {
            UpdateBagButtonVisual();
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
        // Jika belum ada barang yang ditemukan, jangan bisa dibuka
        if (open && (itemsList == null || itemsList.Count == 0))
        {
            isTrayOpen = false;
            if (itemsContainer != null) itemsContainer.gameObject.SetActive(false);
            UpdateBagButtonVisual();
            return;
        }

        isTrayOpen = open;
        if (itemsContainer != null)
        {
            itemsContainer.gameObject.SetActive(isTrayOpen);
        }

        UpdateBagButtonVisual();
    }

    /// <summary>
    /// Memperbarui label jumlah barang di tombol tas (misal: "🎒 TAS (1) [I]")
    /// </summary>
    private void UpdateBagButtonBadge()
    {
        if (bagButtonText != null)
        {
            if (bagClosedSprite != null || bagOpenSprite != null)
            {
                bagButtonText.text = itemsList.Count > 0 ? itemsList.Count.ToString() : "";
            }
            else
            {
                bagButtonText.text = $"TAS ({itemsList.Count}) [I]";
            }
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
            Transform child = itemsContainer.GetChild(i);
            // Jangan hapus Slot_Template blueprint
            if (slotTemplate != null && child.gameObject == slotTemplate) continue;
            if (child.name == "Slot_Template") continue;

            if (Application.isPlaying) Destroy(child.gameObject);
            else DestroyImmediate(child.gameObject);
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
    /// Mengadopsi slot preview atau slot yang telah dimodifikasi pengguna di Scene View
    /// agar desain gambar dan ukurannya otomatis tersimpan dan digunakan saat Play Mode!
    /// </summary>
    public void CaptureSlotTemplateFromScene()
    {
        if (itemsContainer == null) return;

        // 1. Cek jika sudah ada Slot_Template khusus
        Transform existingTpl = itemsContainer.Find("Slot_Template");
        if (existingTpl != null)
        {
            slotTemplate = existingTpl.gameObject;
            slotTemplate.SetActive(false);

            Image img = slotTemplate.GetComponent<Image>();
            if (img != null && img.sprite != null)
            {
                slotBackgroundSprite = img.sprite;
                slotBackgroundColor = img.color;
            }
            RectTransform rt = slotTemplate.GetComponent<RectTransform>();
            if (rt != null && rt.sizeDelta.y > 0)
            {
                slotSize = rt.sizeDelta;
            }
            return;
        }

        // 2. Jika belum ada Slot_Template, cari slot preview yang diedit pengguna di Scene
        for (int i = 0; i < itemsContainer.childCount; i++)
        {
            Transform child = itemsContainer.GetChild(i);
            if (child.name.StartsWith("[PREVIEW]"))
            {
                // Duplikat menjadi template blueprint permanen yang tersembunyi
                GameObject tplObj = Instantiate(child.gameObject, itemsContainer);
                tplObj.name = "Slot_Template";
                tplObj.SetActive(false);
                slotTemplate = tplObj;

                Image img = tplObj.GetComponent<Image>();
                if (img != null && img.sprite != null)
                {
                    slotBackgroundSprite = img.sprite;
                    slotBackgroundColor = img.color;
                }
                RectTransform rt = tplObj.GetComponent<RectTransform>();
                if (rt != null && rt.sizeDelta.y > 0)
                {
                    slotSize = rt.sizeDelta;
                }
                break;
            }
        }

        // 3. Fallback jika slotBackgroundSprite masih kosong, cari otomatis "Inventory item.png" di project
        if (slotBackgroundSprite == null)
        {
#if UNITY_EDITOR
            slotBackgroundSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Inventory item.png");
            if (slotBackgroundSprite != null)
            {
                slotBackgroundColor = Color.white;
            }
#endif
        }
    }

    /// <summary>
    /// Membuat satu tombol barang menggunakan template visual atau sprite kustom
    /// </summary>
    public GameObject CreateItemSlotButton(InventoryItem item, bool isPreview)
    {
        GameObject slotObj = null;

        // OPSI A: Clone dari Slot_Template jika ada (semua visual kamu akan ter-copy 100%)
        if (slotTemplate != null)
        {
            slotObj = Instantiate(slotTemplate, itemsContainer);
            slotObj.name = isPreview ? $"[PREVIEW] ItemSlot_{item.title}" : $"ItemSlot_{item.title}";
            slotObj.SetActive(true);

            // 1. Gambar Ikon Barang
            Transform iconT = slotObj.transform.Find("Icon");
            if (iconT != null)
            {
                Image iconImg = iconT.GetComponent<Image>();
                if (iconImg != null)
                {
                    iconImg.preserveAspect = true;
                    if (item.icon != null)
                    {
                        iconImg.sprite = item.icon;
                        iconImg.color = Color.white;
                        iconImg.enabled = true;
                    }
                    else
                    {
                        iconImg.color = new Color(1f, 0.82f, 0.25f, 1f);
                    }
                }
            }

            // 2. Teks Judul Barang
            Transform titleT = slotObj.transform.Find("TitleText") ?? slotObj.transform.Find("Title");
            if (titleT != null)
            {
                TextMeshProUGUI tTMP = titleT.GetComponent<TextMeshProUGUI>();
                if (tTMP != null) tTMP.text = item.title;
            }

            // 3. Teks Petunjuk
            Transform hintT = slotObj.transform.Find("HintText") ?? slotObj.transform.Find("Hint");
            if (hintT != null)
            {
                TextMeshProUGUI hTMP = hintT.GetComponent<TextMeshProUGUI>();
                if (hTMP != null) hTMP.text = "Klik untuk baca";
            }

            // 4. Tombol Klik
            Button slotBtn = slotObj.GetComponent<Button>();
            if (slotBtn != null)
            {
                slotBtn.onClick.RemoveAllListeners();
                slotBtn.onClick.AddListener(() => InspectItem(item));
            }

            return slotObj;
        }

        // OPSI B: Buat baru secara dinamis menggunakan slotBackgroundSprite kustom
        string sName = isPreview ? $"[PREVIEW] ItemSlot_{item.title}" : $"ItemSlot_{item.title}";
        slotObj = new GameObject(sName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        slotObj.transform.SetParent(itemsContainer, false);

        RectTransform slotRT = slotObj.GetComponent<RectTransform>();
        slotRT.sizeDelta = slotSize;

        Image slotImg = slotObj.GetComponent<Image>();
        Sprite bgSprite = slotBackgroundSprite;
#if UNITY_EDITOR
        if (bgSprite == null)
        {
            bgSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Inventory item.png");
        }
#endif
        if (bgSprite != null)
        {
            slotImg.sprite = bgSprite;
            slotImg.color = slotBackgroundColor;
        }
        else
        {
            slotImg.color = new Color(0.12f, 0.15f, 0.20f, 0.95f);
            Outline outline = slotObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.9f, 0.75f, 0.25f, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);
        }

        Button btn = slotObj.GetComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.2f, 1.15f, 0.8f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        btn.colors = colors;

        // 1. Gambar Ikon Barang (Kiri)
        GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconObj.transform.SetParent(slotObj.transform, false);
        RectTransform iconRT = iconObj.GetComponent<RectTransform>();
        iconRT.anchorMin = new Vector2(0f, 0.5f);
        iconRT.anchorMax = new Vector2(0f, 0.5f);
        iconRT.pivot = new Vector2(0f, 0.5f);
        iconRT.anchoredPosition = new Vector2(10f, 0f);
        iconRT.sizeDelta = new Vector2(40f, 40f);

        Image iImg = iconObj.GetComponent<Image>();
        iImg.preserveAspect = true;
        if (item.icon != null)
        {
            iImg.sprite = item.icon;
            iImg.color = Color.white;
        }
        else
        {
            iImg.color = new Color(1f, 0.82f, 0.25f, 1f);
        }

        // 2. Teks Judul Barang
        GameObject titleObj = new GameObject("TitleText", typeof(RectTransform));
        titleObj.transform.SetParent(slotObj.transform, false);
        RectTransform titleRT = titleObj.GetComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0f, 0.5f);
        titleRT.anchorMax = new Vector2(0f, 0.5f);
        titleRT.pivot = new Vector2(0f, 0.5f);
        titleRT.anchoredPosition = new Vector2(58f, 12f);
        titleRT.sizeDelta = new Vector2(165f, 24f);

        TextMeshProUGUI titleTMP = titleObj.AddComponent<TextMeshProUGUI>();
        titleTMP.text = item.title;
        titleTMP.fontSize = 15;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.alignment = TextAlignmentOptions.Left;
        titleTMP.color = new Color(1f, 0.88f, 0.45f, 1f);
        titleTMP.overflowMode = TextOverflowModes.Ellipsis;

        // 3. Teks Petunjuk
        GameObject hintObj = new GameObject("HintText", typeof(RectTransform));
        hintObj.transform.SetParent(slotObj.transform, false);
        RectTransform hintRT = hintObj.GetComponent<RectTransform>();
        hintRT.anchorMin = new Vector2(0f, 0.5f);
        hintRT.anchorMax = new Vector2(0f, 0.5f);
        hintRT.pivot = new Vector2(0f, 0.5f);
        hintRT.anchoredPosition = new Vector2(58f, -12f);
        hintRT.sizeDelta = new Vector2(165f, 20f);

        TextMeshProUGUI hintTMP = hintObj.AddComponent<TextMeshProUGUI>();
        hintTMP.text = "Klik untuk baca";
        hintTMP.fontSize = 11;
        hintTMP.alignment = TextAlignmentOptions.Left;
        hintTMP.color = new Color(0.75f, 0.82f, 0.90f, 0.85f);

        btn.onClick.AddListener(() => InspectItem(item));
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
        CaptureSlotTemplateFromScene();

        // Buat slot contoh (preview) jika container masih kosong
        int existingPreviews = 0;
        if (itemsContainer != null)
        {
            for (int i = 0; i < itemsContainer.childCount; i++)
            {
                if (itemsContainer.GetChild(i).name.StartsWith("[PREVIEW]")) existingPreviews++;
            }
        }

        if (itemsContainer != null && existingPreviews == 0)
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
        // Tangkap desain sebelum dibersihkan
        CaptureSlotTemplateFromScene();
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
    /// Memastikan Items_Tray memiliki Image background opsional
    /// </summary>
    public void EnsureTrayVisual()
    {
        if (itemsContainer == null) return;

        Image trayImg = itemsContainer.GetComponent<Image>();
        if (trayImg == null)
        {
            trayImg = itemsContainer.gameObject.AddComponent<Image>();
            trayImg.color = new Color(0.08f, 0.10f, 0.14f, 0.70f);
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
            CaptureSlotTemplateFromScene();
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
        btnImg.color = new Color(0.10f, 0.12f, 0.16f, 0.95f);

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
        bTMP.text = "TAS (0) [I]";
        bTMP.fontSize = 18;
        bTMP.fontStyle = FontStyles.Bold;
        bTMP.alignment = TextAlignmentOptions.Center;
        bTMP.color = new Color(1f, 0.85f, 0.35f, 1f);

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

        CaptureSlotTemplateFromScene();

        Debug.Log("[InventoryUI] UI Inventaris di pojok kiri bawah berhasil dirakit otomatis di Canvas!");
    }

    #endregion
}
