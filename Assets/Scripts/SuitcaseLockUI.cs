using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Mengelola UI Pop-Up Gembok 3-Digit Dial untuk Koper NPC 2.
/// Menggunakan sistem berlapis (Layered UI):
/// - Front Frame: Bingkai kayu & kuningan dengan 3 jendela tembus pandang (Gembok_Frame.png).
/// - Tumbler Drum: Plat logam bergerak (Tumbler_Plate.png) bersama angka font emas.
/// - 3D Shadow Overlay: Gradien bayangan kelengkungan silinder (Tumbler_Shadow.png).
/// - Tombol Panah Emas (▲ / ▼): Ditempatkan jelas dan mudah diklik di atas & bawah silinder
///   (mendukung custom sprite kuningan image 36 & image 32).
/// </summary>
public class SuitcaseLockUI : MonoBehaviour
{
    public static SuitcaseLockUI Instance { get; private set; }

    [Header("Panel & Overlay Pop-Up")]
    [Tooltip("Panel utama pop-up gembok")]
    [SerializeField] private GameObject lockPanel;
    [Tooltip("Overlay hitam latar belakang (dimming)")]
    [SerializeField] private GameObject darkOverlay;

    [Header("Aset Visual Berlapis (Layered Sprites)")]
    [Tooltip("Sprite bingkai depan dengan 3 jendela tembus pandang")]
    [SerializeField] private Sprite lockFrameSprite;
    [Tooltip("Sprite plat logam silinder yang bergerak saat diputar")]
    [SerializeField] private Sprite tumblerPlateSprite;
    [Tooltip("Sprite overlay bayangan 3D silinder")]
    [SerializeField] private Sprite tumblerShadowSprite;
    [Tooltip("Sprite custom tombol panah atas (image 36)")]
    [SerializeField] private Sprite btnUpSprite;
    [Tooltip("Sprite custom tombol panah bawah (image 32)")]
    [SerializeField] private Sprite btnDownSprite;

    [Header("3 Roda Silinder Tumbler (Dial Tumblers)")]
    [SerializeField] private DialTumbler tumbler1;
    [SerializeField] private DialTumbler tumbler2;
    [SerializeField] private DialTumbler tumbler3;

    [Header("Tombol Putar Digit (Up / Down)")]
    [SerializeField] private Button btnUp1;
    [SerializeField] private Button btnDown1;
    [SerializeField] private Button btnUp2;
    [SerializeField] private Button btnDown2;
    [SerializeField] private Button btnUp3;
    [SerializeField] private Button btnDown3;

    [Header("Tombol Aksi & Status")]
    [SerializeField] private Button btnUnlock;
    [SerializeField] private Button btnClose;
    [SerializeField] private TextMeshProUGUI statusText;

    [Header("Kombinasi Kode Rahasia")]
    [Tooltip("Kode 3-digit yang benar untuk membuka koper (default: 852)")]
    [SerializeField] private string targetCode = "852";

    [Header("Opsi Otomatis")]
    [Tooltip("Jika true, gembok otomatis terbuka saat 3 digit cocok tanpa harus menekan tombol BUKA")]
    [SerializeField] private bool autoUnlockOnMatch = false;

    // Callback saat berhasil dibuka
    private Action onUnlockSuccessCallback;
    public static bool IsOpen { get; private set; } = false;
    private int openedFrame = -1;
    private int wrongAttemptsInVisit = 0;

    public DialTumbler Tumbler1 => tumbler1;
    public DialTumbler Tumbler2 => tumbler2;
    public DialTumbler Tumbler3 => tumbler3;

    public Sprite LockFrameSprite => lockFrameSprite;
    public Sprite TumblerPlateSprite => tumblerPlateSprite;
    public Sprite TumblerShadowSprite => tumblerShadowSprite;

    public void SetSprites(Sprite frame, Sprite plate, Sprite shadow)
    {
        this.lockFrameSprite = frame;
        this.tumblerPlateSprite = plate;
        this.tumblerShadowSprite = shadow;
    }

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

        // Jika UI belum dirakit atau tombol panah belum ada di scene, rakit otomatis sekarang
        if (lockPanel == null || tumbler1 == null || tumbler2 == null || tumbler3 == null || btnUp1 == null || btnDown1 == null)
        {
            BuildUIAutomatically();
        }

        SetupListeners();

        if (lockPanel != null) lockPanel.SetActive(false);
        if (darkOverlay != null) darkOverlay.SetActive(false);
    }

    private void Start()
    {
        // Ambil kode rahasia dari NPC2Manager jika ada
        if (NPC2Manager.Instance != null && !string.IsNullOrEmpty(NPC2Manager.Instance.SecretCode))
        {
            targetCode = NPC2Manager.Instance.SecretCode;
        }
    }

    private void Update()
    {
        if (!IsOpen) return;

        // Tutup jika pemain menekan ESC atau E (cegah frame yang sama saat tombol E ditekan untuk membuka)
        if (Time.frameCount != openedFrame && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E)))
        {
            CloseLockUI();
        }
    }

    private void SetupListeners()
    {
        if (tumbler1 != null) tumbler1.OnValueChanged += (_) => OnDialRotated();
        if (tumbler2 != null) tumbler2.OnValueChanged += (_) => OnDialRotated();
        if (tumbler3 != null) tumbler3.OnValueChanged += (_) => OnDialRotated();

        if (btnUnlock != null)
        {
            btnUnlock.onClick.RemoveAllListeners();
            btnUnlock.onClick.AddListener(CheckCombination);
        }

        if (btnClose != null)
        {
            btnClose.onClick.RemoveAllListeners();
            btnClose.onClick.AddListener(CloseLockUI);
        }
    }

    private void OnDialRotated()
    {
        if (IsOpen)
        {
            AudioManager.Instance?.PlayLockClickSFX();
        }

        if (statusText != null)
        {
            statusText.text = "Putar 3 roda angka untuk memasukkan kode rahasia";
            statusText.color = new Color(0.9f, 0.9f, 0.9f, 1f);
        }

        if (autoUnlockOnMatch)
        {
            string currentCode = GetCurrentCode();
            if (currentCode == targetCode && !tumbler1.IsRolling && !tumbler2.IsRolling && !tumbler3.IsRolling)
            {
                CheckCombination();
            }
        }
    }

    public string GetCurrentCode()
    {
        int v1 = tumbler1 != null ? tumbler1.CurrentValue : 0;
        int v2 = tumbler2 != null ? tumbler2.CurrentValue : 0;
        int v3 = tumbler3 != null ? tumbler3.CurrentValue : 0;
        return $"{v1}{v2}{v3}";
    }

    /// <summary>
    /// Membuka UI Pop-Up Gembok 3-Digit
    /// </summary>
    public void OpenLockUI(Action onUnlockSuccess = null)
    {
        onUnlockSuccessCallback = onUnlockSuccess;

        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (darkOverlay != null) darkOverlay.SetActive(true);
        if (lockPanel != null) lockPanel.SetActive(true);

        if (NPC2Manager.Instance != null && !string.IsNullOrEmpty(NPC2Manager.Instance.SecretCode))
        {
            targetCode = NPC2Manager.Instance.SecretCode;
        }

        if (statusText != null)
        {
            statusText.text = "Putar 3 roda angka. Coba cari petunjuk angka di sekitar gerbong penumpang!";
            statusText.color = new Color(0.95f, 0.92f, 0.85f, 1f);
        }

        // Pastikan tombol Buka selalu bisa diklik saat UI gembok dibuka
        if (btnUnlock != null)
        {
            btnUnlock.interactable = true;
        }

        IsOpen = true;
        openedFrame = Time.frameCount;
        wrongAttemptsInVisit = 0;

        // Kunci gerakan pemain saat membuka puzzle gembok
        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        if (player != null) player.IsMovementLocked = true;
    }

    /// <summary>
    /// Menutup UI Pop-Up Gembok
    /// </summary>
    public void CloseLockUI()
    {
        if (lockPanel != null) lockPanel.SetActive(false);
        if (darkOverlay != null) darkOverlay.SetActive(false);

        IsOpen = false;

        // Buka kembali kunci gerakan pemain jika tidak ada pop-up lain
        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        if (player != null && !ItemPopupUI.IsOpen)
        {
            player.IsMovementLocked = false;
        }
    }

    /// <summary>
    /// Mengembalikan UI Gembok ke kondisi awal saat loop waktu di-reset
    /// </summary>
    public void ResetLockState()
    {
        CloseLockUI();

        if (btnUnlock != null)
        {
            btnUnlock.interactable = true;
        }

        if (tumbler1 != null) tumbler1.SetValue(0);
        if (tumbler2 != null) tumbler2.SetValue(0);
        if (tumbler3 != null) tumbler3.SetValue(0);

        if (statusText != null)
        {
            statusText.text = "Putar 3 roda silinder untuk memasukkan kode rahasia (Klik Panah Emas / Scroll Mouse)";
            statusText.color = new Color(0.95f, 0.92f, 0.85f, 1f);
        }
    }

    /// <summary>
    /// Memeriksa apakah kombinasi dial saat ini cocok dengan kode rahasia (852)
    /// </summary>
    public void CheckCombination()
    {
        string currentCode = GetCurrentCode();
        Debug.Log($"[SuitcaseLockUI] Memeriksa kombinasi: {currentCode} (Target: {targetCode})");

        if (currentCode == targetCode)
        {
            // SUCCESS!
            AudioManager.Instance?.PlaySuccessSFX();
            if (statusText != null)
            {
                statusText.text = "KLIK! KODE BENAR! GEMBOK KOPER TERBUKA!";
                statusText.color = new Color(0.3f, 1f, 0.45f, 1f); // Hijau cerah
            }

            if (btnUnlock != null)
            {
                btnUnlock.interactable = false;
            }

            // Panggil callback & manager
            if (NPC2Manager.Instance != null)
            {
                NPC2Manager.Instance.UnlockSuitcase();
            }

            onUnlockSuccessCallback?.Invoke();

            // Beri jeda kepuasan visual 0.75 detik sebelum menutup jendela gembok
            Invoke(nameof(CloseLockUI), 0.75f);
        }
        else
        {
            // WRONG CODE
            wrongAttemptsInVisit++;
            GameProgressionManager.Instance?.RegisterWrongLockAttempt();
            AudioManager.Instance?.PlayErrorBuzzSFX();

            if (wrongAttemptsInVisit >= 3)
            {
                TimerUI.Instance?.AdvanceInGameMinutes(0.5f);
                if (statusText != null)
                {
                    statusText.text = "Suara gembok berisik membuang waktu (+30 detik)! Periksa Poster Rute di dinding Gerbong 2.";
                    statusText.color = new Color(1f, 0.4f, 0.25f, 1f);
                }
            }
            else if (statusText != null)
            {
                statusText.text = "Kombinasi Salah! Coba cari petunjuk angka di sekitar gerbong penumpang.";
                statusText.color = new Color(1f, 0.35f, 0.35f, 1f); // Merah peringatan
            }
        }
    }

    /// <summary>
    /// Merakit panel UI Gembok 3-Digit secara otomatis dan estetik di Canvas
    /// Menggunakan sistem berlapis (Backplate -> Moving Tumbler Drum Plates -> Shadow Overlay -> Front Frame -> Tombol Panah Emas)
    /// </summary>
    public void BuildUIAutomatically()
    {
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

        // Pastikan EventSystem ada
        if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // Hapus panel lama jika ada
        Transform oldPanel = canvas.transform.Find("Lock_Panel");
        if (oldPanel != null) DestroyImmediate(oldPanel.gameObject);
        Transform oldOverlay = canvas.transform.Find("Lock_Dark_Overlay");
        if (oldOverlay != null) DestroyImmediate(oldOverlay.gameObject);

        // 1. Overlay Hitam Dimming
        GameObject overlay = new GameObject("Lock_Dark_Overlay", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(canvas.transform, false);
        RectTransform oRT = overlay.GetComponent<RectTransform>();
        oRT.anchorMin = Vector2.zero;
        oRT.anchorMax = Vector2.one;
        oRT.offsetMin = Vector2.zero;
        oRT.offsetMax = Vector2.zero;
        Image oImg = overlay.GetComponent<Image>();
        oImg.color = new Color(0f, 0f, 0f, 0.82f);
        darkOverlay = overlay;

        // Muat aset sliced jika belum dihubungkan di Inspector
#if UNITY_EDITOR
        if (lockFrameSprite == null)
        {
            lockFrameSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Gembok_Frame.png")
                           ?? UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Gembok.png");
        }
        if (tumblerPlateSprite == null)
        {
            tumblerPlateSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Tumbler_Plate.png");
        }
        if (tumblerShadowSprite == null)
        {
            tumblerShadowSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Tumbler_Shadow.png");
        }
        if (btnUpSprite == null)
        {
            btnUpSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/image 36.png");
        }
        if (btnDownSprite == null)
        {
            btnDownSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/image 32.png");
        }
#endif

        // 2. Root Container Pop-up
        GameObject panel = new GameObject("Lock_Panel", typeof(RectTransform));
        panel.transform.SetParent(canvas.transform, false);
        RectTransform pRT = panel.GetComponent<RectTransform>();
        pRT.anchorMin = new Vector2(0.5f, 0.5f);
        pRT.anchorMax = new Vector2(0.5f, 0.5f);
        pRT.pivot = new Vector2(0.5f, 0.5f);
        pRT.sizeDelta = new Vector2(860f, 580f);
        lockPanel = panel;

        // 3. Judul Pop-up di atas kotak gembok
        GameObject titleObj = new GameObject("Title_Text");
        titleObj.transform.SetParent(panel.transform, false);
        RectTransform tRT = titleObj.AddComponent<RectTransform>();
        tRT.anchorMin = new Vector2(0.5f, 1f);
        tRT.anchorMax = new Vector2(0.5f, 1f);
        tRT.anchoredPosition = new Vector2(0f, -15f);
        tRT.sizeDelta = new Vector2(600f, 38f);
        TextMeshProUGUI tTMP = titleObj.AddComponent<TextMeshProUGUI>();
        tTMP.text = "GEMBOK KOMBINASI KOPER";
        tTMP.fontSize = 28;
        tTMP.fontStyle = FontStyles.Bold;
        tTMP.alignment = TextAlignmentOptions.Center;
        tTMP.color = new Color(1f, 0.85f, 0.35f, 1f);

        // 4. LAYER DASAR: Backplate Interior Gelap (di belakang jendela silinder)
        GameObject backplateObj = new GameObject("Lock_Backplate", typeof(RectTransform), typeof(Image));
        backplateObj.transform.SetParent(panel.transform, false);
        RectTransform bpRT = backplateObj.GetComponent<RectTransform>();
        bpRT.anchorMin = new Vector2(0.5f, 0.5f);
        bpRT.anchorMax = new Vector2(0.5f, 0.5f);
        bpRT.pivot = new Vector2(0.5f, 0.5f);
        bpRT.anchoredPosition = new Vector2(0f, 25f);
        bpRT.sizeDelta = new Vector2(840f, 472.5f);
        Image bpImg = backplateObj.GetComponent<Image>();
        bpImg.color = new Color(0.12f, 0.09f, 0.06f, 1f); // Bayangan rongga mekanik dalam koper

        // 5. LAYER KEDUA: 3 Roda Silinder Tumbler Berputar (Moving Tumbler Drum)
        float scale = 840f / 1024f; // ~0.8203f
        float[] xOffsets = new float[] { -303f * scale, 0f, 303f * scale }; // -248.55f, 0, +248.55f
        float windowWidth = 148f;
        float windowHeight = 290f;
        float slotSpacing = 98f;

        DialTumbler[] builtTumblers = new DialTumbler[3];

        for (int i = 0; i < 3; i++)
        {
            int index = i + 1;
            float xPos = xOffsets[i];

            // Jendela Tumbler (dengan RectMask2D agar plat dan angka terpotong rapi di dalam jendela)
            GameObject windowObj = new GameObject($"Tumbler_Window_{index}", typeof(RectTransform), typeof(RectMask2D), typeof(DialTumbler));
            windowObj.transform.SetParent(panel.transform, false);
            RectTransform wRT = windowObj.GetComponent<RectTransform>();
            wRT.anchorMin = new Vector2(0.5f, 0.5f);
            wRT.anchorMax = new Vector2(0.5f, 0.5f);
            wRT.pivot = new Vector2(0.5f, 0.5f);
            wRT.anchoredPosition = new Vector2(xPos, 25f);
            wRT.sizeDelta = new Vector2(windowWidth, windowHeight);

            DialTumbler tumbler = windowObj.GetComponent<DialTumbler>();
            builtTumblers[i] = tumbler;

            // Container Angka & Plat Logam (yang bergerak naik-turun bersamaan saat animasi roll)
            GameObject containerObj = new GameObject("Numbers_Container", typeof(RectTransform));
            containerObj.transform.SetParent(windowObj.transform, false);
            RectTransform cRT = containerObj.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0.5f, 0.5f);
            cRT.anchorMax = new Vector2(0.5f, 0.5f);
            cRT.pivot = new Vector2(0.5f, 0.5f);
            cRT.anchoredPosition = Vector2.zero;
            cRT.sizeDelta = new Vector2(windowWidth, windowHeight * 2f);

            // Buat 5 Facet Slot (FarTop, Top, Center, Bottom, FarBottom)
            var farTopSlot = CreateFacetSlot(containerObj, "FarTop_Slot", +2f * slotSpacing, new Vector2(142f, 82f), new Vector3(0.88f, 0.68f, 1f), 32, new Color(0.60f, 0.55f, 0.48f, 0.5f), new Color(0.55f, 0.52f, 0.46f, 1f), tumblerPlateSprite);
            var topSlot = CreateFacetSlot(containerObj, "Top_Slot", +1f * slotSpacing, new Vector2(146f, 90f), new Vector3(0.94f, 0.82f, 1f), 42, new Color(0.82f, 0.77f, 0.66f, 0.8f), new Color(0.80f, 0.76f, 0.70f, 1f), tumblerPlateSprite);
            var centerSlot = CreateFacetSlot(containerObj, "Center_Slot", 0f, new Vector2(150f, 96f), Vector3.one, 56, new Color(1f, 0.98f, 0.88f, 1f), Color.white, tumblerPlateSprite, true);
            var bottomSlot = CreateFacetSlot(containerObj, "Bottom_Slot", -1f * slotSpacing, new Vector2(146f, 90f), new Vector3(0.94f, 0.82f, 1f), 42, new Color(0.82f, 0.77f, 0.66f, 0.8f), new Color(0.80f, 0.76f, 0.70f, 1f), tumblerPlateSprite);
            var farBottomSlot = CreateFacetSlot(containerObj, "FarBottom_Slot", -2f * slotSpacing, new Vector2(142f, 82f), new Vector3(0.88f, 0.68f, 1f), 32, new Color(0.60f, 0.55f, 0.48f, 0.5f), new Color(0.55f, 0.52f, 0.46f, 1f), tumblerPlateSprite);

            // Pemain juga bisa mengklik langsung plat atas (turun -1) atau plat bawah (naik +1)
            AddClickTrigger(topSlot.slotObject, () => tumbler.Roll(-1));
            AddClickTrigger(bottomSlot.slotObject, () => tumbler.Roll(1));

            // Overlay Bayangan Kelengkungan 3D Silinder
            if (tumblerShadowSprite != null)
            {
                GameObject shadowObj = new GameObject("Tumbler_Shadow_Overlay", typeof(RectTransform), typeof(Image));
                shadowObj.transform.SetParent(windowObj.transform, false);
                RectTransform sRT = shadowObj.GetComponent<RectTransform>();
                sRT.anchorMin = Vector2.zero;
                sRT.anchorMax = Vector2.one;
                sRT.sizeDelta = Vector2.zero;
                Image sImg = shadowObj.GetComponent<Image>();
                sImg.sprite = tumblerShadowSprite;
                sImg.color = Color.white;
                sImg.raycastTarget = false;
            }

            tumbler.SetupReferences(
                farTopSlot.text, topSlot.text, centerSlot.text, bottomSlot.text, farBottomSlot.text,
                farTopSlot.plate, topSlot.plate, centerSlot.plate, bottomSlot.plate, farBottomSlot.plate,
                cRT, null, null, slotSpacing);
        }

        tumbler1 = builtTumblers[0];
        tumbler2 = builtTumblers[1];
        tumbler3 = builtTumblers[2];

        // 6. LAYER KETIGA: Bingkai Depan Gembok (Lock Front Frame dengan Jendela Transparan)
        GameObject frontFrameObj = new GameObject("Lock_Front_Frame", typeof(RectTransform), typeof(Image));
        frontFrameObj.transform.SetParent(panel.transform, false);
        RectTransform ffRT = frontFrameObj.GetComponent<RectTransform>();
        ffRT.anchorMin = new Vector2(0.5f, 0.5f);
        ffRT.anchorMax = new Vector2(0.5f, 0.5f);
        ffRT.pivot = new Vector2(0.5f, 0.5f);
        ffRT.anchoredPosition = new Vector2(0f, 25f);
        ffRT.sizeDelta = new Vector2(840f, 472.5f);

        Image ffImg = frontFrameObj.GetComponent<Image>();
        if (lockFrameSprite != null)
        {
            ffImg.sprite = lockFrameSprite;
            ffImg.color = Color.white;
        }
        else
        {
            ffImg.color = new Color(0.25f, 0.18f, 0.12f, 0.4f);
        }
        ffImg.raycastTarget = false;

        // 7. LAYER KEEMPAT: Tombol Panah Emas (▲ / ▼) yang Sangat Jelas & Elegan
        Button[] upBtns = new Button[3];
        Button[] downBtns = new Button[3];

        for (int i = 0; i < 3; i++)
        {
            int index = i + 1;
            float xPos = xOffsets[i];

            // Posisi tombol: Y = 194 (di atas jendela) dan Y = -144 (di bawah jendela)
            float upBtnY = 25f + (windowHeight * 0.5f) + 24f;
            float downBtnY = 25f - (windowHeight * 0.5f) - 24f;

            Button btnUp = CreateTumblerButton(panel, $"Btn_Up_{index}", new Vector2(xPos, upBtnY), "▲", btnUpSprite);
            Button btnDown = CreateTumblerButton(panel, $"Btn_Down_{index}", new Vector2(xPos, downBtnY), "▼", btnDownSprite);

            upBtns[i] = btnUp;
            downBtns[i] = btnDown;

            // Hubungkan tombol ke DialTumbler komponen
            builtTumblers[i].SetupButtons(btnUp, btnDown);
        }

        btnUp1 = upBtns[0]; btnDown1 = downBtns[0];
        btnUp2 = upBtns[1]; btnDown2 = downBtns[1];
        btnUp3 = upBtns[2]; btnDown3 = downBtns[2];

        // 8. Teks Status / Instruksi di bawah kotak gembok
        GameObject stObj = new GameObject("Status_Text");
        stObj.transform.SetParent(panel.transform, false);
        RectTransform stRT = stObj.AddComponent<RectTransform>();
        stRT.anchorMin = new Vector2(0.5f, 0f);
        stRT.anchorMax = new Vector2(0.5f, 0f);
        stRT.anchoredPosition = new Vector2(0f, 75f);
        stRT.sizeDelta = new Vector2(750f, 32f);
        statusText = stObj.AddComponent<TextMeshProUGUI>();
        statusText.text = "Putar 3 roda silinder untuk memasukkan kode rahasia (Klik Panah Emas / Scroll Mouse)";
        statusText.fontSize = 17;
        statusText.alignment = TextAlignmentOptions.Center;
        statusText.color = new Color(0.95f, 0.92f, 0.85f, 1f);

        // 9. Tombol Buka / Unlock (Emas Mewah)
        GameObject unlockBtnObj = new GameObject("Button_Unlock", typeof(RectTransform), typeof(Image), typeof(Button));
        unlockBtnObj.transform.SetParent(panel.transform, false);
        RectTransform unRT = unlockBtnObj.GetComponent<RectTransform>();
        unRT.anchorMin = new Vector2(0.5f, 0f);
        unRT.anchorMax = new Vector2(0.5f, 0.5f);
        unRT.anchoredPosition = new Vector2(-110f, 25f);
        unRT.sizeDelta = new Vector2(190f, 48f);
        unlockBtnObj.GetComponent<Image>().color = new Color(0.88f, 0.72f, 0.22f, 1f);
        btnUnlock = unlockBtnObj.GetComponent<Button>();

        GameObject unTextObj = new GameObject("Text");
        unTextObj.transform.SetParent(unlockBtnObj.transform, false);
        RectTransform unTextRT = unTextObj.AddComponent<RectTransform>();
        unTextRT.anchorMin = Vector2.zero;
        unTextRT.anchorMax = Vector2.one;
        unTextRT.sizeDelta = Vector2.zero;
        TextMeshProUGUI unTMP = unTextObj.AddComponent<TextMeshProUGUI>();
        unTMP.text = "🔓 BUKA";
        unTMP.fontSize = 22;
        unTMP.fontStyle = FontStyles.Bold;
        unTMP.alignment = TextAlignmentOptions.Center;
        unTMP.color = new Color(0.12f, 0.08f, 0.04f, 1f);

        // 10. Tombol Batal / Tutup [ESC]
        GameObject closeBtnObj = new GameObject("Button_Close", typeof(RectTransform), typeof(Image), typeof(Button));
        closeBtnObj.transform.SetParent(panel.transform, false);
        RectTransform clRT = closeBtnObj.GetComponent<RectTransform>();
        clRT.anchorMin = new Vector2(0.5f, 0f);
        clRT.anchorMax = new Vector2(0.5f, 0f);
        clRT.anchoredPosition = new Vector2(110f, 25f);
        clRT.sizeDelta = new Vector2(190f, 48f);
        closeBtnObj.GetComponent<Image>().color = new Color(0.65f, 0.25f, 0.20f, 1f);
        btnClose = closeBtnObj.GetComponent<Button>();

        GameObject clTextObj = new GameObject("Text");
        clTextObj.transform.SetParent(closeBtnObj.transform, false);
        RectTransform clTextRT = clTextObj.AddComponent<RectTransform>();
        clTextRT.anchorMin = Vector2.zero;
        clTextRT.anchorMax = Vector2.one;
        clTextRT.sizeDelta = Vector2.zero;
        TextMeshProUGUI clTMP = clTextObj.AddComponent<TextMeshProUGUI>();
        clTMP.text = "BATAL [ESC]";
        clTMP.fontSize = 19;
        clTMP.fontStyle = FontStyles.Bold;
        clTMP.alignment = TextAlignmentOptions.Center;
        clTMP.color = Color.white;

        SetupListeners();
        Debug.Log("[SuitcaseLockUI] Panel UI Gembok Sliced berhasil dirakit dengan 6 Tombol Panah Emas!");
    }

    private struct FacetSlotData
    {
        public GameObject slotObject;
        public Image plate;
        public TextMeshProUGUI text;
    }

    private FacetSlotData CreateFacetSlot(
        GameObject parent, string name, float posY, Vector2 size, Vector3 scale,
        float fontSize, Color textColor, Color plateTint, Sprite plateSprite, bool isBold = false)
    {
        // 1. Slot Root
        GameObject slotObj = new GameObject(name, typeof(RectTransform));
        slotObj.transform.SetParent(parent.transform, false);
        RectTransform rt = slotObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, posY);
        rt.sizeDelta = size;
        rt.localScale = scale;

        // 2. Background Plat Logam (Tumbler Plate)
        GameObject plateObj = new GameObject("Plate_Image", typeof(RectTransform), typeof(Image));
        plateObj.transform.SetParent(slotObj.transform, false);
        RectTransform pltRT = plateObj.GetComponent<RectTransform>();
        pltRT.anchorMin = Vector2.zero;
        pltRT.anchorMax = Vector2.one;
        pltRT.sizeDelta = Vector2.zero;

        Image pltImg = plateObj.GetComponent<Image>();
        if (plateSprite != null)
        {
            pltImg.sprite = plateSprite;
            pltImg.color = plateTint;
        }
        else
        {
            pltImg.color = new Color(0.45f, 0.42f, 0.38f, 1f); // Fallback warna logam
        }
        pltImg.raycastTarget = false;

        // 3. Teks Angka
        GameObject textObj = new GameObject("Text", typeof(RectTransform));
        textObj.transform.SetParent(slotObj.transform, false);
        RectTransform txtRT = textObj.GetComponent<RectTransform>();
        txtRT.anchorMin = Vector2.zero;
        txtRT.anchorMax = Vector2.one;
        txtRT.sizeDelta = Vector2.zero;

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = "0";
        tmp.fontSize = fontSize;
        tmp.fontStyle = isBold ? FontStyles.Bold : FontStyles.Normal;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = textColor;
        tmp.raycastTarget = false;

        return new FacetSlotData { slotObject = slotObj, plate = pltImg, text = tmp };
    }

    private void AddClickTrigger(GameObject targetObj, Action onClick)
    {
        Button btn = targetObj.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() => onClick?.Invoke());

        Image img = targetObj.GetComponent<Image>();
        if (img == null)
        {
            img = targetObj.AddComponent<Image>();
            img.color = Color.clear;
        }
        img.raycastTarget = true;
    }

    private Button CreateTumblerButton(GameObject parent, string name, Vector2 pos, string symbol, Sprite customSprite = null)
    {
        GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parent.transform, false);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;

        Image img = btnObj.GetComponent<Image>();
        img.raycastTarget = true;

        if (customSprite != null)
        {
            rt.sizeDelta = new Vector2(48f, 48f); // Ukuran kotak kuningan pas
            img.sprite = customSprite;
            img.color = Color.white;
        }
        else
        {
            rt.sizeDelta = new Vector2(96f, 38f);
            img.color = new Color(0.20f, 0.15f, 0.10f, 0.95f);
            Outline outline = btnObj.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.85f, 0.35f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);
        }

        Button btn = btnObj.GetComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.25f, 1.15f, 0.7f, 1f); // Efek menyala saat kursor mendekat
        cb.pressedColor = new Color(0.6f, 0.45f, 0.2f, 1f);
        cb.colorMultiplier = 1f;
        btn.colors = cb;

        // Hanya tambahkan teks panah jika tidak ada custom sprite bergambar panah
        if (customSprite == null)
        {
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(btnObj.transform, false);
            RectTransform tRT = textObj.AddComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero;
            tRT.anchorMax = Vector2.one;
            tRT.sizeDelta = Vector2.zero;

            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = symbol;
            tmp.fontSize = 26;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.92f, 0.45f, 1f);
            tmp.raycastTarget = false;
        }

        return btn;
    }
}
