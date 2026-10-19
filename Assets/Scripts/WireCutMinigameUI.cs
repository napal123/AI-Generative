using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Helper komponen untuk menangkap klik mouse langsung pada kabel (UGUI Raycast).
/// Menjamin klik tetap terdeteksi meskipun mengenai bagian anak (child text / child image).
/// </summary>
public class WireClickReceiver : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public int wireIndex;
    public WireCutMinigameUI minigameUI;
    public Image targetImage;
    private Color originalColor;
    private bool hasOriginal = false;

    private void Awake()
    {
        if (targetImage == null) targetImage = GetComponent<Image>();
        if (targetImage != null)
        {
            originalColor = targetImage.color;
            hasOriginal = true;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            Debug.Log($"[WireClickReceiver] Kabel index {wireIndex} diklik!");
            if (minigameUI != null)
            {
                minigameUI.OnWireClicked(wireIndex);
            }
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (targetImage != null && hasOriginal)
        {
            // Efek highlight saat mouse melintas di atas kabel
            targetImage.color = new Color(
                Mathf.Min(1f, originalColor.r * 1.3f),
                Mathf.Min(1f, originalColor.g * 1.3f),
                Mathf.Min(1f, originalColor.b * 1.3f),
                Mathf.Max(0.2f, originalColor.a)
            );
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (targetImage != null && hasOriginal)
        {
            targetImage.color = originalColor;
        }
    }
}

/// <summary>
/// UI Pop-up Mini-Game 1: Potong Kabel (Gerbong Mekanik).
/// Sesuai spesifikasi GDD:
/// - Tampilan close-up panel listrik berisi beberapa jalur kabel berwarna.
/// - Hanya kabel dengan pola garis putus-putus (Dashed Lines) yang dapat dipotong.
/// - Dilengkapi klik langsung (mouse) dan shortcut keyboard (angka 1, 2, 3, 4).
/// - Saat kabel putus-putus dipotong: kabel terputus, voltase anjlok 0V,
///   lampu seluruh gerbong mati total (isPowerCut = true), dan Kondektur terpancing (isConductorLured = true).
/// </summary>
public class WireCutMinigameUI : MonoBehaviour
{
    public static WireCutMinigameUI Instance { get; private set; }

    [System.Serializable]
    public class WireData
    {
        public string wireName;
        public Color wireColor;
        public bool isDashedCutTarget;
        public Button wireButton;
        public Image wireImageTop;
        public Image wireImageBottom;
        public GameObject dashedIndicator;
        public TextMeshProUGUI dashedTMP;
        public bool isCut = false;
    }

    [Header("Referensi UI")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Button closeButton;
    [SerializeField] private TextMeshProUGUI statusTMP;
    [SerializeField] private TextMeshProUGUI voltmeterTMP;
    [SerializeField] private Image voltmeterLight;
    [SerializeField] private Transform wiresContainer;

    [Header("Data Kabel")]
    [SerializeField] private List<WireData> wires = new List<WireData>();

    [Header("Status Mini-Game")]
    [SerializeField] private bool isCompleted = false;

    private Action onMinigameSuccess;
    private Action onMinigameClosed;

    public static bool IsOpen => Instance != null && Instance.panelRoot != null && Instance.panelRoot.activeSelf;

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

        // Pastikan Canvas memiliki GraphicRaycaster
        Canvas canvas = GetComponentInParent<Canvas>() ?? FindObjectOfType<Canvas>();
        if (canvas != null && canvas.GetComponent<GraphicRaycaster>() == null)
        {
            canvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        // Bangun UI jika belum dirakit
        if (panelRoot == null || wires.Count == 0)
        {
            BuildMinigameUIAutomatically();
        }

        // Re-bind listeners setiap Awake agar di Play mode selalu aktif
        RebindWireButtons();

        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseMinigameUI);
        }
    }

    private void Start()
    {
        // Re-bind sekali lagi di Start untuk keamanan berlapis
        RebindWireButtons();

        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset += ResetMinigame;
        }
        else if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.OnLoopResetTriggered += (r) => ResetMinigame();
        }
    }

    private void OnDestroy()
    {
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset -= ResetMinigame;
        }
    }

    private void Update()
    {
        if (!IsOpen) return;

        // Tombol Escape untuk menutup panel
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CloseMinigameUI();
            return;
        }

        // Dukungan Aksesibilitas Keyboard: Tekan angka 1, 2, 3, 4 untuk memotong kabel!
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) OnWireClicked(0);
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) OnWireClicked(1);
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) OnWireClicked(2); // Kabel Target Dashed
        else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) OnWireClicked(3);
    }

    /// <summary>
    /// Membuka UI Pop-up Potong Kabel
    /// </summary>
    public void OpenMinigameUI(Action onSuccess = null, Action onClosed = null)
    {
        this.onMinigameSuccess = onSuccess;
        this.onMinigameClosed = onClosed;

        // Pastikan EventSystem aktif
        if (EventSystem.current == null)
        {
            EventSystem es = FindObjectOfType<EventSystem>();
            if (es == null)
            {
                GameObject esObj = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                Debug.LogWarning("[WireCutMinigameUI] EventSystem tidak ditemukan di Scene, otomatis dibuat.");
            }
        }

        if (panelRoot == null || wires.Count == 0)
        {
            BuildMinigameUIAutomatically();
        }

        // Sinkronkan status dengan GameProgressionManager
        bool isPowerAlreadyCut = GameProgressionManager.Instance != null && GameProgressionManager.Instance.isPowerCut;
        if (isPowerAlreadyCut)
        {
            isCompleted = true;
            if (wires.Count > 2) wires[2].isCut = true;
        }
        else
        {
            isCompleted = false;
            foreach (var w in wires) w.isCut = false;
        }

        RebindWireButtons();

        panelRoot.SetActive(true);
        UpdateStatusVisual();
        Debug.Log("[WireCutMinigame] UI Potong Kabel Panel Listrik dibuka.");
    }

    /// <summary>
    /// Menghubungkan ulang semua tombol dan click receiver agar selalu aktif saat dimainkan
    /// </summary>
    public void RebindWireButtons()
    {
        for (int i = 0; i < wires.Count; i++)
        {
            int idx = i;
            WireData w = wires[i];
            if (w == null) continue;

            if (w.wireButton != null)
            {
                w.wireButton.interactable = true;
                w.wireButton.onClick.RemoveAllListeners();
                w.wireButton.onClick.AddListener(() => OnWireClicked(idx));

                // Tambahkan atau konfigurasi WireClickReceiver pada root tombol
                WireClickReceiver recv = w.wireButton.GetComponent<WireClickReceiver>();
                if (recv == null) recv = w.wireButton.gameObject.AddComponent<WireClickReceiver>();
                recv.wireIndex = idx;
                recv.minigameUI = this;

                // Konfigurasi juga pada child kabel atas
                if (w.wireImageTop != null)
                {
                    w.wireImageTop.raycastTarget = true;
                    WireClickReceiver topRecv = w.wireImageTop.GetComponent<WireClickReceiver>();
                    if (topRecv == null) topRecv = w.wireImageTop.gameObject.AddComponent<WireClickReceiver>();
                    topRecv.wireIndex = idx;
                    topRecv.minigameUI = this;
                }

                // Konfigurasi pada child kabel bawah
                if (w.wireImageBottom != null)
                {
                    w.wireImageBottom.raycastTarget = true;
                    WireClickReceiver botRecv = w.wireImageBottom.GetComponent<WireClickReceiver>();
                    if (botRecv == null) botRecv = w.wireImageBottom.gameObject.AddComponent<WireClickReceiver>();
                    botRecv.wireIndex = idx;
                    botRecv.minigameUI = this;
                }

                // Konfigurasi pada indikator garis putus-putus
                if (w.dashedIndicator != null)
                {
                    WireClickReceiver dashRecv = w.dashedIndicator.GetComponent<WireClickReceiver>();
                    if (dashRecv == null) dashRecv = w.dashedIndicator.AddComponent<WireClickReceiver>();
                    dashRecv.wireIndex = idx;
                    dashRecv.minigameUI = this;
                }
            }
        }
    }

    /// <summary>
    /// Menutup UI Pop-up
    /// </summary>
    public void CloseMinigameUI()
    {
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }

        onMinigameClosed?.Invoke();
    }

    /// <summary>
    /// Dipanggil saat pemain mengklik salah satu kabel atau menekan shortcut keyboard
    /// </summary>
    public void OnWireClicked(int wireIndex)
    {
        Debug.Log($"[WireCutMinigame] OnWireClicked dipanggil untuk kabel indeks: {wireIndex}");

        if (isCompleted)
        {
            Debug.Log("[WireCutMinigame] Listrik sudah padam, kabel utama telah terpotong.");
            return;
        }

        if (wireIndex < 0 || wireIndex >= wires.Count) return;

        WireData wire = wires[wireIndex];
        if (wire.isCut) return;

        // KASUS 1: KABEL YANG BENAR (Bertanda Garis Putus-Putus / Dashed Lines)
        if (wire.isDashedCutTarget)
        {
            StartCoroutine(CutCorrectWireRoutine(wire));
        }
        // KASUS 2: KABEL YANG SALAH (Solid)
        else
        {
            StartCoroutine(WrongWireWarningRoutine(wire));
        }
    }

    /// <summary>
    /// Eksekusi pemotongan kabel target yang benar
    /// </summary>
    private IEnumerator CutCorrectWireRoutine(WireData wire)
    {
        wire.isCut = true;
        isCompleted = true;

        // Efek visual kabel terputus (memendek sehingga terbentuk celah renggang di tengah)
        if (wire.wireImageTop != null) wire.wireImageTop.rectTransform.sizeDelta = new Vector2(18f, 65f);
        if (wire.wireImageBottom != null) wire.wireImageBottom.rectTransform.sizeDelta = new Vector2(18f, 65f);
        
        // Ubah teks indikator putus-putus menjadi BZZZT / TERPUTUS
        if (wire.dashedTMP != null)
        {
            wire.dashedTMP.text = "[ BZZZT!! ]\nTERPUTUS";
            wire.dashedTMP.color = new Color(1f, 0.4f, 0.2f, 1f);
        }
        else if (wire.dashedIndicator != null)
        {
            wire.dashedIndicator.SetActive(false);
        }

        // Update indikator status voltase mati
        if (voltmeterTMP != null)
        {
            voltmeterTMP.text = "VOLTASE: 0 VOLT (PADAM)";
            voltmeterTMP.color = new Color(1f, 0.3f, 0.3f, 1f);
        }
        if (voltmeterLight != null) voltmeterLight.color = new Color(0.9f, 0.2f, 0.2f, 1f);
        if (statusTMP != null)
        {
            statusTMP.text = "[ BZZZT!! KABEL GENERATOR TERPUTUS! ]\nLISTRIK SELURUH GERBONG PADAM TOTAL!";
            statusTMP.color = new Color(1f, 0.3f, 0.3f, 1f);
        }

        Debug.Log("[WireCutMinigame] KABEL HIJAU PUTUS-PUTUS BERHASIL DIPOTONG! Mematikan lampu kereta...");

        // 1. Matikan lampu kereta secara global via TrainLightingManager
        if (TrainLightingManager.Instance != null)
        {
            TrainLightingManager.Instance.TriggerPowerCut();
        }

        // 2. Update logic flags terpusat GDD
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.SetPowerCut(true);
            GameProgressionManager.Instance.SetConductorLured(true);
        }

        // 3. Pancing AI Kondektur menuju Ruang Mekanik
        ConductorAI conductor = FindObjectOfType<ConductorAI>();
        if (conductor != null)
        {
            conductor.LureToMechanic();
        }

        yield return new WaitForSeconds(1.5f);

        // Tampilkan Banner Informasi
        ScreenFader fader = ScreenFader.Instance ?? FindObjectOfType<ScreenFader>();
        if (fader != null)
        {
            fader.ShowBanner("LAMPU MATI TOTAL! KONDEKTUR BERGEGAS MENUJU RUANG MEKANIK!");
        }

        onMinigameSuccess?.Invoke();
        CloseMinigameUI();
    }

    /// <summary>
    /// Peringatan saat pemain mengklik kabel yang salah
    /// </summary>
    private IEnumerator WrongWireWarningRoutine(WireData wire)
    {
        if (statusTMP != null)
        {
            string oldText = statusTMP.text;
            Color oldColor = statusTMP.color;

            statusTMP.text = $"[!] {wire.wireName.ToUpper()} BUKAN KABEL GENERATOR!\nHanya potong kabel HIJAU bertanda garis putus-putus (Dashed Line)!";
            statusTMP.color = new Color(1f, 0.75f, 0.2f, 1f);

            yield return new WaitForSeconds(1.6f);

            if (!isCompleted)
            {
                statusTMP.text = oldText;
                statusTMP.color = oldColor;
            }
        }
    }

    private void UpdateStatusVisual()
    {
        if (voltmeterTMP != null)
        {
            voltmeterTMP.text = isCompleted ? "VOLTASE: 0 VOLT (PADAM)" : "VOLTASE: 220 VOLT (AKTIF)";
            voltmeterTMP.color = isCompleted ? new Color(1f, 0.3f, 0.3f, 1f) : new Color(0.4f, 0.95f, 0.5f, 1f);
        }
        if (voltmeterLight != null)
        {
            voltmeterLight.color = isCompleted ? new Color(0.9f, 0.2f, 0.2f, 1f) : new Color(0.2f, 0.9f, 0.3f, 1f);
        }
        if (statusTMP != null)
        {
            statusTMP.text = isCompleted 
                ? "[ KABEL TERPUTUS - SISTEM LISTRIK OFFLINE ]"
                : "Klik KABEL HIJAU bertanda PUTUS-PUTUS (atau tekan tombol [3]) untuk memotong!";
            statusTMP.color = isCompleted ? new Color(1f, 0.3f, 0.3f, 1f) : new Color(0.9f, 0.85f, 0.7f, 1f);
        }

        // Terapkan visual kabel terputus jika sudah completed
        if (wires.Count > 2)
        {
            WireData target = wires[2];
            if (isCompleted && target != null)
            {
                if (target.wireImageTop != null) target.wireImageTop.rectTransform.sizeDelta = new Vector2(18f, 65f);
                if (target.wireImageBottom != null) target.wireImageBottom.rectTransform.sizeDelta = new Vector2(18f, 65f);
                if (target.dashedTMP != null)
                {
                    target.dashedTMP.text = "[ BZZZT!! ]\nTERPUTUS";
                    target.dashedTMP.color = new Color(1f, 0.4f, 0.2f, 1f);
                }
            }
        }
    }

    /// <summary>
    /// Mengembalikan kondisi kabel dan voltase saat loop reset ke 11:00
    /// </summary>
    public void ResetMinigame()
    {
        isCompleted = false;

        foreach (var w in wires)
        {
            w.isCut = false;
            if (w.wireImageTop != null) w.wireImageTop.rectTransform.sizeDelta = new Vector2(18f, 105f);
            if (w.wireImageBottom != null) w.wireImageBottom.rectTransform.sizeDelta = new Vector2(18f, 105f);
            if (w.dashedIndicator != null) w.dashedIndicator.SetActive(w.isDashedCutTarget);
            if (w.dashedTMP != null)
            {
                w.dashedTMP.text = "- - [POTONG] - -\nPILIH INI";
                w.dashedTMP.color = new Color(1f, 1f, 1f, 0.95f);
            }
        }

        UpdateStatusVisual();
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    #region Auto-Builder UI Modular
    /// <summary>
    /// Merakit UI Panel Listrik secara otomatis dan mandiri di Canvas jika belum dirakit manual
    /// </summary>
    public void BuildMinigameUIAutomatically()
    {
        Canvas canvas = GetComponentInParent<Canvas>() ?? FindObjectOfType<Canvas>();
        if (canvas == null) return;

        // 1. Root Panel
        Transform existing = canvas.transform.Find("WireCut_Minigame_Root");
        GameObject rootObj;

        if (existing != null)
        {
            rootObj = existing.gameObject;
        }
        else
        {
            rootObj = new GameObject("WireCut_Minigame_Root", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rootObj.transform.SetParent(canvas.transform, false);

            RectTransform rt = rootObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            Image bgDim = rootObj.GetComponent<Image>();
            bgDim.color = new Color(0f, 0f, 0f, 0.85f);
            bgDim.raycastTarget = true;
        }

        // 2. Frame Box Panel Besi & Kuningan
        Transform boxEx = rootObj.transform.Find("Box_Panel");
        GameObject boxObj;
        if (boxEx != null) boxObj = boxEx.gameObject;
        else
        {
            boxObj = new GameObject("Box_Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            boxObj.transform.SetParent(rootObj.transform, false);

            RectTransform bRT = boxObj.GetComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0.5f, 0.5f);
            bRT.anchorMax = new Vector2(0.5f, 0.5f);
            bRT.sizeDelta = new Vector2(660f, 540f);

            Image boxImg = boxObj.GetComponent<Image>();
            boxImg.color = new Color(0.12f, 0.14f, 0.18f, 0.98f);
            boxImg.raycastTarget = true;

            Outline boxOutline = boxObj.AddComponent<Outline>();
            boxOutline.effectColor = new Color(0.85f, 0.68f, 0.28f, 0.95f);
            boxOutline.effectDistance = new Vector2(3.5f, -3.5f);
        }

        // 3. Header Teks
        Transform hEx = boxObj.transform.Find("Text_Header");
        GameObject hObj = hEx != null ? hEx.gameObject : new GameObject("Text_Header", typeof(RectTransform));
        hObj.transform.SetParent(boxObj.transform, false);
        RectTransform hRT = hObj.GetComponent<RectTransform>();
        hRT.anchorMin = new Vector2(0f, 1f);
        hRT.anchorMax = new Vector2(1f, 1f);
        hRT.pivot = new Vector2(0.5f, 1f);
        hRT.anchoredPosition = new Vector2(0f, -20f);
        hRT.sizeDelta = new Vector2(-40f, 50f);

        TextMeshProUGUI hTMP = hObj.GetComponent<TextMeshProUGUI>() ?? hObj.AddComponent<TextMeshProUGUI>();
        hTMP.text = "[ PANEL KONTROL LISTRIK GERBONG ]";
        hTMP.fontSize = 24;
        hTMP.fontStyle = FontStyles.Bold;
        hTMP.alignment = TextAlignmentOptions.Center;
        hTMP.color = new Color(1f, 0.85f, 0.35f, 1f);
        hTMP.raycastTarget = false;

        // 4. Voltmeter & Status
        Transform vEx = boxObj.transform.Find("Text_Voltmeter");
        GameObject vObj = vEx != null ? vEx.gameObject : new GameObject("Text_Voltmeter", typeof(RectTransform));
        vObj.transform.SetParent(boxObj.transform, false);
        RectTransform vRT = vObj.GetComponent<RectTransform>();
        vRT.anchorMin = new Vector2(0.5f, 1f);
        vRT.anchorMax = new Vector2(0.5f, 1f);
        vRT.anchoredPosition = new Vector2(0f, -65f);
        vRT.sizeDelta = new Vector2(400f, 32f);

        TextMeshProUGUI vTMP = vObj.GetComponent<TextMeshProUGUI>() ?? vObj.AddComponent<TextMeshProUGUI>();
        vTMP.text = "VOLTASE: 220 VOLT (AKTIF)";
        vTMP.fontSize = 17;
        vTMP.fontStyle = FontStyles.Bold;
        vTMP.alignment = TextAlignmentOptions.Center;
        vTMP.color = new Color(0.4f, 0.95f, 0.5f, 1f);
        vTMP.raycastTarget = false;

        // 5. Container Kabel (Wires_Container)
        Transform cEx = boxObj.transform.Find("Wires_Container");
        GameObject cObj = cEx != null ? cEx.gameObject : new GameObject("Wires_Container", typeof(RectTransform));
        cObj.transform.SetParent(boxObj.transform, false);
        RectTransform cRT = cObj.GetComponent<RectTransform>();
        cRT.anchorMin = new Vector2(0.5f, 0.5f);
        cRT.anchorMax = new Vector2(0.5f, 0.5f);
        cRT.anchoredPosition = new Vector2(0f, 8f);
        cRT.sizeDelta = new Vector2(520f, 260f);

        // 6. Buat 4 Kabel: Merah (Solid), Biru (Solid), Hijau (Putus-putus TARGET), Kuning (Solid)
        wires.Clear();
        Color[] wireColors = new Color[]
        {
            new Color(0.92f, 0.22f, 0.22f, 1f), // Kabel 1: Merah
            new Color(0.25f, 0.55f, 0.95f, 1f), // Kabel 2: Biru
            new Color(0.22f, 0.85f, 0.40f, 1f), // Kabel 3: Hijau (Target Dashed Lines)
            new Color(0.95f, 0.85f, 0.20f, 1f)  // Kabel 4: Kuning
        };

        string[] wireNames = new string[] { "Kabel Merah [1]", "Kabel Biru [2]", "Kabel Generator Hijau [3]", "Kabel Kuning [4]" };
        float[] xPositions = new float[] { -180f, -60f, 60f, 180f };

        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            bool isDashed = (i == 2); // Kabel ke-3 adalah target garis putus-putus

            Transform wEx = cObj.transform.Find($"Wire_{i}");
            GameObject wBtnObj = wEx != null ? wEx.gameObject : new GameObject($"Wire_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            wBtnObj.transform.SetParent(cObj.transform, false);

            RectTransform wRT = wBtnObj.GetComponent<RectTransform>();
            wRT.anchoredPosition = new Vector2(xPositions[i], 0f);
            wRT.sizeDelta = new Vector2(75f, 250f); // Area klik yang luas dan nyaman

            Image btnImg = wBtnObj.GetComponent<Image>();
            btnImg.color = new Color(1f, 1f, 1f, 0.05f); // Warna klik semi-transparan yang responsif
            btnImg.raycastTarget = true;

            Button btn = wBtnObj.GetComponent<Button>();
            btn.interactable = true;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => OnWireClicked(idx));

            // Kabel Atas
            Transform wtEx = wBtnObj.transform.Find("Wire_Top");
            GameObject wtObj = wtEx != null ? wtEx.gameObject : new GameObject("Wire_Top", typeof(RectTransform), typeof(Image));
            wtObj.transform.SetParent(wBtnObj.transform, false);
            RectTransform wtRT = wtObj.GetComponent<RectTransform>();
            wtRT.anchorMin = new Vector2(0.5f, 1f);
            wtRT.anchorMax = new Vector2(0.5f, 1f);
            wtRT.pivot = new Vector2(0.5f, 1f);
            wtRT.anchoredPosition = Vector2.zero;
            wtRT.sizeDelta = new Vector2(18f, 105f);
            Image wtImg = wtObj.GetComponent<Image>();
            wtImg.color = wireColors[i];
            wtImg.raycastTarget = true;

            // Kabel Bawah
            Transform wbEx = wBtnObj.transform.Find("Wire_Bottom");
            GameObject wbObj = wbEx != null ? wbEx.gameObject : new GameObject("Wire_Bottom", typeof(RectTransform), typeof(Image));
            wbObj.transform.SetParent(wBtnObj.transform, false);
            RectTransform wbRT = wbObj.GetComponent<RectTransform>();
            wbRT.anchorMin = new Vector2(0.5f, 0f);
            wbRT.anchorMax = new Vector2(0.5f, 0f);
            wbRT.pivot = new Vector2(0.5f, 0f);
            wbRT.anchoredPosition = Vector2.zero;
            wbRT.sizeDelta = new Vector2(18f, 105f);
            Image wbImg = wbObj.GetComponent<Image>();
            wbImg.color = wireColors[i];
            wbImg.raycastTarget = true;

            // Label Nomor Kabel di Atas
            Transform numEx = wBtnObj.transform.Find("Wire_Num");
            GameObject numObj = numEx != null ? numEx.gameObject : new GameObject("Wire_Num", typeof(RectTransform));
            numObj.transform.SetParent(wBtnObj.transform, false);
            RectTransform numRT = numObj.GetComponent<RectTransform>();
            numRT.anchorMin = new Vector2(0.5f, 1f);
            numRT.anchorMax = new Vector2(0.5f, 1f);
            numRT.anchoredPosition = new Vector2(0f, 18f);
            numRT.sizeDelta = new Vector2(60f, 25f);
            TextMeshProUGUI numTMP = numObj.GetComponent<TextMeshProUGUI>() ?? numObj.AddComponent<TextMeshProUGUI>();
            numTMP.text = $"[{i + 1}]";
            numTMP.fontSize = 14;
            numTMP.fontStyle = FontStyles.Bold;
            numTMP.alignment = TextAlignmentOptions.Center;
            numTMP.color = wireColors[i];
            numTMP.raycastTarget = false;

            // Indikator Garis Putus-Putus (Hanya untuk Kabel Target)
            GameObject dashObj = null;
            TextMeshProUGUI dTMP = null;
            if (isDashed)
            {
                Transform dEx = wBtnObj.transform.Find("Dashed_Indicator");
                dashObj = dEx != null ? dEx.gameObject : new GameObject("Dashed_Indicator", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                dashObj.transform.SetParent(wBtnObj.transform, false);
                RectTransform dRT = dashObj.GetComponent<RectTransform>();
                dRT.anchoredPosition = new Vector2(0f, 0f);
                dRT.sizeDelta = new Vector2(100f, 48f);

                Image dImg = dashObj.GetComponent<Image>();
                dImg.color = new Color(0.08f, 0.25f, 0.12f, 0.95f);
                dImg.raycastTarget = true;

                Outline dOutline = dashObj.GetComponent<Outline>() ?? dashObj.AddComponent<Outline>();
                dOutline.effectColor = new Color(0.2f, 0.9f, 0.4f, 0.95f);
                dOutline.effectDistance = new Vector2(2f, -2f);

                Transform dtEx = dashObj.transform.Find("Text_Dash");
                GameObject dtObj = dtEx != null ? dtEx.gameObject : new GameObject("Text_Dash", typeof(RectTransform));
                dtObj.transform.SetParent(dashObj.transform, false);
                RectTransform dtRT = dtObj.GetComponent<RectTransform>();
                dtRT.anchorMin = Vector2.zero;
                dtRT.anchorMax = Vector2.one;
                dtRT.sizeDelta = Vector2.zero;

                dTMP = dtObj.GetComponent<TextMeshProUGUI>() ?? dtObj.AddComponent<TextMeshProUGUI>();
                dTMP.text = "- - [POTONG] - -\nPILIH INI";
                dTMP.fontSize = 12;
                dTMP.fontStyle = FontStyles.Bold;
                dTMP.alignment = TextAlignmentOptions.Center;
                dTMP.color = Color.white;
                dTMP.raycastTarget = false;
            }

            // Pasang WireClickReceiver
            WireClickReceiver rootRecv = wBtnObj.GetComponent<WireClickReceiver>() ?? wBtnObj.AddComponent<WireClickReceiver>();
            rootRecv.wireIndex = idx;
            rootRecv.minigameUI = this;

            WireClickReceiver topRecv = wtObj.GetComponent<WireClickReceiver>() ?? wtObj.AddComponent<WireClickReceiver>();
            topRecv.wireIndex = idx;
            topRecv.minigameUI = this;

            WireClickReceiver botRecv = wbObj.GetComponent<WireClickReceiver>() ?? wbObj.AddComponent<WireClickReceiver>();
            botRecv.wireIndex = idx;
            botRecv.minigameUI = this;

            if (dashObj != null)
            {
                WireClickReceiver dashRecv = dashObj.GetComponent<WireClickReceiver>() ?? dashObj.AddComponent<WireClickReceiver>();
                dashRecv.wireIndex = idx;
                dashRecv.minigameUI = this;
            }

            WireData wd = new WireData
            {
                wireName = wireNames[i],
                wireColor = wireColors[i],
                isDashedCutTarget = isDashed,
                wireButton = btn,
                wireImageTop = wtImg,
                wireImageBottom = wbImg,
                dashedIndicator = dashObj,
                dashedTMP = dTMP,
                isCut = false
            };
            wires.Add(wd);
        }

        // 7. Status & Instruksi di Bawah
        Transform sEx = boxObj.transform.Find("Text_Instruction");
        GameObject sObj = sEx != null ? sEx.gameObject : new GameObject("Text_Instruction", typeof(RectTransform));
        sObj.transform.SetParent(boxObj.transform, false);
        RectTransform sRT = sObj.GetComponent<RectTransform>();
        sRT.anchorMin = new Vector2(0f, 0f);
        sRT.anchorMax = new Vector2(1f, 0f);
        sRT.pivot = new Vector2(0.5f, 0f);
        sRT.anchoredPosition = new Vector2(0f, 25f);
        sRT.sizeDelta = new Vector2(-40f, 50f);

        TextMeshProUGUI sTMP = sObj.GetComponent<TextMeshProUGUI>() ?? sObj.AddComponent<TextMeshProUGUI>();
        sTMP.text = "Klik KABEL HIJAU bertanda PUTUS-PUTUS (atau tekan tombol [3]) untuk memotong!";
        sTMP.fontSize = 15;
        sTMP.alignment = TextAlignmentOptions.Center;
        sTMP.color = new Color(0.9f, 0.85f, 0.7f, 1f);
        sTMP.raycastTarget = false;

        // 8. Tombol Tutup [X]
        Transform xEx = boxObj.transform.Find("Btn_Close");
        GameObject xObj = xEx != null ? xEx.gameObject : new GameObject("Btn_Close", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        xObj.transform.SetParent(boxObj.transform, false);
        RectTransform xRT = xObj.GetComponent<RectTransform>();
        xRT.anchorMin = new Vector2(1f, 1f);
        xRT.anchorMax = new Vector2(1f, 1f);
        xRT.anchoredPosition = new Vector2(-22f, -22f);
        xRT.sizeDelta = new Vector2(36f, 36f);

        Image xImg = xObj.GetComponent<Image>();
        xImg.color = new Color(0.85f, 0.25f, 0.25f, 1f);
        xImg.raycastTarget = true;

        Button xBtn = xObj.GetComponent<Button>();
        xBtn.onClick.RemoveAllListeners();
        xBtn.onClick.AddListener(CloseMinigameUI);

        // Referensikan ke field script
        this.panelRoot = rootObj;
        this.closeButton = xBtn;
        this.statusTMP = sTMP;
        this.voltmeterTMP = vTMP;
        this.wiresContainer = cObj.transform;

        Debug.Log("[WireCutMinigameUI] UI Mini-game Potong Kabel berhasil dirakit otomatis di Canvas!");
    }
    #endregion
}
