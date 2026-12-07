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
        if (minigameUI != null && minigameUI.IsWireCut(wireIndex)) return;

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
        if (minigameUI != null && minigameUI.IsWireCut(wireIndex)) return;

        if (targetImage != null && hasOriginal)
        {
            targetImage.color = originalColor;
        }
    }
}

/// <summary>
/// UI Pop-up Mini-Game 1: Puzzle Deduksi Panel Listrik (Gerbong Mekanik).
/// - Setiap kabel menampilkan nomor [1]-[4] dan nilai beban voltasenya (misal 30V, 45V, 70V, 80V).
/// - Tanpa label "PILIH INI": pemain harus memutus TEPAT 2 kabel yang jumlah voltasenya
///   menurunkan beban panel tepat ke 0V (sesuai target voltmeter panel).
/// - Salah memotong kabel memicu korsleting (+1 menit penalti) dan memicu fail pada 2x kesalahan.
/// </summary>
public class WireCutMinigameUI : MonoBehaviour
{
    public static WireCutMinigameUI Instance { get; private set; }

    [System.Serializable]
    public class WireData
    {
        public string wireName;
        public Color wireColor;
        [Tooltip("True jika kabel ini merupakan bagian dari pasangan target pengurang voltase")]
        public bool isDashedCutTarget;
        public int voltageValue;
        public Button wireButton;
        public Image wireImageTop;
        public Image wireImageBottom;
        public TextMeshProUGUI numberTMP;
        public GameObject dashedIndicator;
        public TextMeshProUGUI dashedTMP;
        public TextMeshProUGUI badgeTMP;
        public GameObject cutGapObj;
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
    [SerializeField] private bool randomizePerLoop = true;
    [SerializeField] private int requiredCuts = 2;
    [SerializeField] private int targetVoltageSum = 110;

    private int wrongCutAttempts = 0;
    private const int MaxWrongCuts = 2;
    private int cutVoltageSoFar = 0;
    private int cutsMadeCount = 0;
    private bool hasRandomizedThisLoop = false;
    private bool isResolvingCutSequence = false;

    private Action onMinigameSuccess;
    private Action onMinigameClosed;

    private static readonly int[][] VoltagePresets = new int[][]
    {
        new int[] { 110, 30, 45, 70, 80 }, // 30 + 80 = 110
        new int[] { 100, 25, 40, 60, 85 }, // 40 + 60 = 100
        new int[] { 120, 35, 50, 70, 95 }, // 50 + 70 = 120
        new int[] { 90,  20, 35, 55, 80 }, // 35 + 55 = 90
        new int[] { 130, 40, 55, 75, 95 }, // 55 + 75 = 130
        new int[] { 140, 30, 60, 80, 95 }  // 60 + 80 = 140
    };

    public static bool IsOpen => Instance != null && Instance.panelRoot != null && Instance.panelRoot.activeSelf;

    public bool IsWireCut(int wireIndex)
    {
        return wireIndex >= 0 && wireIndex < wires.Count && wires[wireIndex] != null && wires[wireIndex].isCut;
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
            cutsMadeCount = requiredCuts;
            cutVoltageSoFar = targetVoltageSum;
            foreach (var w in wires)
            {
                if (w != null && w.isDashedCutTarget) w.isCut = true;
            }
        }
        else
        {
            isCompleted = false;
            if (!hasRandomizedThisLoop)
            {
                RandomizeWireLayout();
                hasRandomizedThisLoop = true;
            }
        }

        EnsurePanelTextSettings();
        EnsureWireVisualBadges();
        RebindWireButtons();

        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        if (player != null) player.SetMovementLocked(true);

        panelRoot.SetActive(true);
        UpdateStatusVisual();
        Debug.Log($"[WireCutMinigame] UI Panel Listrik dibuka (Target: {targetVoltageSum}V dengan {requiredCuts} kabel).");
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

        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        if (player != null && !NPCDialogueUI.IsOpen && !ItemPopupUI.IsOpen && !SuitcaseLockUI.IsOpen && !EngineLockMinigameUI.IsOpen)
        {
            player.SetMovementLocked(false);
        }

        onMinigameClosed?.Invoke();
    }

    /// <summary>
    /// Dipanggil saat pemain mengklik salah satu kabel atau menekan shortcut keyboard
    /// </summary>
    public void OnWireClicked(int wireIndex)
    {
        if (isCompleted || isResolvingCutSequence) return;
        if (wireIndex < 0 || wireIndex >= wires.Count) return;

        WireData wire = wires[wireIndex];
        if (wire == null || wire.isCut) return;

        // KASUS 1: KABEL MERUPAKAN BAGIAN DARI PASANGAN TARGET PENURUN VOLTASE
        if (wire.isDashedCutTarget)
        {
            wire.isCut = true;
            cutsMadeCount++;
            cutVoltageSoFar += wire.voltageValue;
            ApplyWireCutVisual(wire, wireIndex, true);

            if (cutsMadeCount < requiredCuts)
            {
                AudioManager.Instance?.PlayLockClickSFX();
                UpdateStatusVisual();
            }
            else
            {
                isCompleted = true;
                StartCoroutine(CutCorrectWireRoutine(wire));
            }
        }
        // KASUS 2: KABEL YANG SALAH (MEMICU KORSLETING)
        else
        {
            StartCoroutine(WrongWireWarningRoutine(wire));
        }
    }

    /// <summary>
    /// Eksekusi pemotongan akhir saat seluruh beban target berhasil diturunkan ke 0V
    /// </summary>
    private IEnumerator CutCorrectWireRoutine(WireData wire)
    {
        isResolvingCutSequence = true;
        isCompleted = true;

        if (voltmeterTMP != null)
        {
            voltmeterTMP.text = "BEBAN PANEL: 0V (MATI TOTAL!)";
            voltmeterTMP.color = new Color(1f, 0.3f, 0.3f, 1f);
        }
        if (voltmeterLight != null) voltmeterLight.color = new Color(0.9f, 0.2f, 0.2f, 1f);
        if (statusTMP != null)
        {
            statusTMP.text = $"[ BZZZT!! BEBAN {targetVoltageSum}V -> 0V TERCAPAI! ]\nLISTRIK SELURUH GERBONG PADAM TOTAL!";
            statusTMP.color = new Color(0.45f, 1f, 0.55f, 1f);
        }

        Debug.Log($"[WireCutMinigame] Kombinasi kabel {targetVoltageSum}V berhasil dipotong! Mematikan lampu kereta...");
        AudioManager.Instance?.PlayPowerDownSFX();

        if (TrainLightingManager.Instance != null)
        {
            TrainLightingManager.Instance.TriggerPowerCut();
        }

        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.SetPowerCut(true);
            GameProgressionManager.Instance.SetConductorLured(true);
        }

        ConductorAI conductor = FindObjectOfType<ConductorAI>();
        if (conductor != null)
        {
            conductor.LureToMechanic();
        }

        yield return new WaitForSeconds(1.4f);

        ScreenFader fader = ScreenFader.Instance ?? FindObjectOfType<ScreenFader>();
        if (fader != null)
        {
            fader.ShowBanner("LAMPU MATI TOTAL! KONDEKTUR BERGEGAS MENUJU RUANG MEKANIK!");
        }

        isResolvingCutSequence = false;
        onMinigameSuccess?.Invoke();
        CloseMinigameUI();
    }

    /// <summary>
    /// Peringatan & penalti saat pemain memotong kabel yang salah
    /// </summary>
    private IEnumerator WrongWireWarningRoutine(WireData wire)
    {
        isResolvingCutSequence = true;
        wrongCutAttempts++;
        GameProgressionManager.Instance?.RegisterWrongWireCut();
        AudioManager.Instance?.PlayErrorBuzzSFX();

        // Penalti waktu +1 menit in-game akibat percikan korsleting
        TimerUI.Instance?.AdvanceInGameMinutes(1f);

        if (wrongCutAttempts >= MaxWrongCuts)
        {
            if (statusTMP != null)
            {
                statusTMP.text = $"[!] KORSLETING FATAL ({wrongCutAttempts}/{MaxWrongCuts})! ALARM BERBUNYI!\nKondektur mendengar suara ledakan panel listrik!";
                statusTMP.color = new Color(1f, 0.25f, 0.25f, 1f);
            }

            yield return new WaitForSeconds(1.25f);
            isResolvingCutSequence = false;
            CloseMinigameUI();
            NPC2Manager.Instance?.TriggerFail("KORSLETING BESAR! Alarm panel listrik memanggil Kondektur!");
            yield break;
        }

        if (statusTMP != null)
        {
            statusTMP.text = $"[!] KORSLETING! {wire.wireName.ToUpper()} ({wire.voltageValue}V) bukan pasangan tepat untuk {targetVoltageSum}V!\n(+1 Menit Terbuang | Kesalahan {wrongCutAttempts}/{MaxWrongCuts})";
            statusTMP.color = new Color(1f, 0.72f, 0.2f, 1f);

            yield return new WaitForSeconds(1.75f);
            isResolvingCutSequence = false;

            if (!isCompleted)
            {
                UpdateStatusVisual();
            }
        }
        else
        {
            isResolvingCutSequence = false;
        }
    }

    private void UpdateStatusVisual()
    {
        int remainingVoltage = Mathf.Max(0, targetVoltageSum - cutVoltageSoFar);
        int remainingCuts = Mathf.Max(0, requiredCuts - cutsMadeCount);

        if (voltmeterTMP != null)
        {
            voltmeterTMP.text = isCompleted
                ? "BEBAN PANEL: 0V (PADAM)"
                : $"TARGET PUTUS: {targetVoltageSum}V  |  SISA: {remainingVoltage}V ({remainingCuts} KABEL)  |  SALAH: {wrongCutAttempts}/{MaxWrongCuts}";
            voltmeterTMP.color = isCompleted
                ? new Color(1f, 0.35f, 0.35f, 1f)
                : (cutsMadeCount > 0 ? new Color(1f, 0.85f, 0.3f, 1f) : new Color(0.4f, 0.95f, 0.55f, 1f));
        }

        if (voltmeterLight != null)
        {
            voltmeterLight.color = isCompleted ? new Color(0.9f, 0.2f, 0.2f, 1f) : new Color(0.2f, 0.9f, 0.3f, 1f);
        }

        if (statusTMP != null)
        {
            if (isCompleted)
            {
                statusTMP.text = "[ KABEL TERPUTUS - SISTEM LISTRIK OFFLINE ]";
                statusTMP.color = new Color(1f, 0.35f, 0.35f, 1f);
            }
            else if (cutsMadeCount > 0)
            {
                statusTMP.text = $"Bagus! 1 kabel terputus ({cutVoltageSoFar}V). Potong 1 kabel lagi bernilai {remainingVoltage}V!";
                statusTMP.color = new Color(0.95f, 0.88f, 0.45f, 1f);
            }
            else
            {
                statusTMP.text = $"ATURAN PANEL: Hitung & potong TEPAT 2 KABEL yang jumlah voltasenya = {targetVoltageSum}V untuk menjatuhkan daya ke 0V!";
                statusTMP.color = new Color(0.9f, 0.86f, 0.72f, 1f);
            }
        }

        for (int i = 0; i < wires.Count; i++)
        {
            WireData w = wires[i];
            if (w == null) continue;
            ApplyWireCutVisual(w, i, w.isCut);
        }
    }

    public void RandomizeWireLayout()
    {
        if (wires == null || wires.Count < 4) return;

        int presetIdx = randomizePerLoop ? UnityEngine.Random.Range(0, VoltagePresets.Length) : 0;
        int[] preset = VoltagePresets[presetIdx];
        targetVoltageSum = preset[0];

        int[] voltages = new int[] { preset[1], preset[2], preset[3], preset[4] };
        if (randomizePerLoop)
        {
            for (int i = voltages.Length - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                int tmp = voltages[i];
                voltages[i] = voltages[j];
                voltages[j] = tmp;
            }
        }

        Color[] palette = new Color[]
        {
            new Color(0.92f, 0.22f, 0.22f, 1f),
            new Color(0.25f, 0.55f, 0.95f, 1f),
            new Color(0.22f, 0.85f, 0.40f, 1f),
            new Color(0.95f, 0.85f, 0.20f, 1f)
        };
        string[] baseColorNames = new string[] { "Kabel Merah", "Kabel Biru", "Kabel Hijau", "Kabel Kuning" };

        int[] colorOrder = new int[] { 0, 1, 2, 3 };
        bool hasAutoSplitImages = wires[0].wireImageTop != null;
        if (randomizePerLoop && hasAutoSplitImages)
        {
            for (int i = colorOrder.Length - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                int tmp = colorOrder[i];
                colorOrder[i] = colorOrder[j];
                colorOrder[j] = tmp;
            }
        }

        for (int i = 0; i < wires.Count; i++)
        {
            int pIdx = colorOrder[i % colorOrder.Length];
            WireData w = wires[i];
            w.wireColor = palette[pIdx];
            w.wireName = $"{baseColorNames[pIdx]} [{i + 1}]";
            w.voltageValue = voltages[i % voltages.Length];
            w.isDashedCutTarget = false;
            w.isCut = false;

            if (w.wireImageTop != null) w.wireImageTop.color = w.wireColor;
            if (w.wireImageBottom != null) w.wireImageBottom.color = w.wireColor;
            if (w.numberTMP == null && w.wireButton != null)
            {
                Transform numTr = w.wireButton.transform.Find("Wire_Num");
                if (numTr != null) w.numberTMP = numTr.GetComponent<TextMeshProUGUI>();
            }
            if (w.numberTMP != null)
            {
                w.numberTMP.text = $"[{i + 1}]";
                w.numberTMP.color = w.wireColor;
            }
        }

        // Tandai pasangan unik 2 kabel yang jumlah voltasenya tepat = targetVoltageSum
        for (int a = 0; a < wires.Count; a++)
        {
            for (int b = a + 1; b < wires.Count; b++)
            {
                if (wires[a].voltageValue + wires[b].voltageValue == targetVoltageSum)
                {
                    wires[a].isDashedCutTarget = true;
                    wires[b].isDashedCutTarget = true;
                    break;
                }
            }
        }

        EnsureWireVisualBadges();
    }

    private void EnsurePanelTextSettings()
    {
        if (voltmeterTMP != null)
        {
            voltmeterTMP.enableWordWrapping = true;
            voltmeterTMP.fontSize = Mathf.Min(voltmeterTMP.fontSize, 16f);
            RectTransform vRT = voltmeterTMP.rectTransform;
            if (vRT != null && vRT.sizeDelta.x < 560f)
            {
                vRT.sizeDelta = new Vector2(580f, Mathf.Max(vRT.sizeDelta.y, 44f));
            }
        }

        if (statusTMP != null)
        {
            statusTMP.enableWordWrapping = true;
            statusTMP.fontSize = Mathf.Min(statusTMP.fontSize, 15f);
            RectTransform sRT = statusTMP.rectTransform;
            if (sRT != null && sRT.sizeDelta.x < 560f)
            {
                sRT.sizeDelta = new Vector2(580f, Mathf.Max(sRT.sizeDelta.y, 60f));
            }
        }
    }

    private void EnsureWireVisualBadges()
    {
        for (int i = 0; i < wires.Count; i++)
        {
            WireData w = wires[i];
            if (w == null) continue;

            // Sembunyikan petunjuk putus-putus lama agar tidak membocorkan jawaban
            if (w.dashedIndicator != null) w.dashedIndicator.SetActive(false);

            if (w.wireButton == null) continue;

            Transform oldDash = w.wireButton.transform.Find("Dashed_Indicator");
            if (oldDash != null) oldDash.gameObject.SetActive(false);

            // Buat badge angka & nilai Volt pada setiap kabel
            if (w.badgeTMP == null)
            {
                Transform badgeTr = w.wireButton.transform.Find("Wire_Voltage_Badge");
                GameObject badgeObj = badgeTr != null
                    ? badgeTr.gameObject
                    : new GameObject("Wire_Voltage_Badge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                badgeObj.transform.SetParent(w.wireButton.transform, false);

                RectTransform bRT = badgeObj.GetComponent<RectTransform>();
                bRT.anchorMin = new Vector2(0.5f, 0.5f);
                bRT.anchorMax = new Vector2(0.5f, 0.5f);
                bRT.anchoredPosition = new Vector2(0f, 52f);
                bRT.sizeDelta = new Vector2(96f, 52f);

                Image bImg = badgeObj.GetComponent<Image>();
                bImg.color = new Color(0.06f, 0.08f, 0.12f, 0.93f);
                bImg.raycastTarget = false;

                Outline bOut = badgeObj.GetComponent<Outline>() ?? badgeObj.AddComponent<Outline>();
                bOut.effectColor = new Color(0.88f, 0.72f, 0.30f, 0.9f);
                bOut.effectDistance = new Vector2(1.8f, -1.8f);

                Transform txtTr = badgeObj.transform.Find("Text_Voltage");
                GameObject txtObj = txtTr != null ? txtTr.gameObject : new GameObject("Text_Voltage", typeof(RectTransform));
                txtObj.transform.SetParent(badgeObj.transform, false);
                RectTransform tRT = txtObj.GetComponent<RectTransform>();
                tRT.anchorMin = Vector2.zero;
                tRT.anchorMax = Vector2.one;
                tRT.sizeDelta = new Vector2(-6f, -4f);

                TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>() ?? txtObj.AddComponent<TextMeshProUGUI>();
                tmp.fontSize = 15f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Color.white;
                tmp.raycastTarget = false;
                w.badgeTMP = tmp;
            }

            // Buat overlay efek kabel terputus
            if (w.cutGapObj == null)
            {
                Transform gapTr = w.wireButton.transform.Find("Wire_Cut_Gap");
                GameObject gapObj = gapTr != null
                    ? gapTr.gameObject
                    : new GameObject("Wire_Cut_Gap", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                gapObj.transform.SetParent(w.wireButton.transform, false);

                RectTransform gRT = gapObj.GetComponent<RectTransform>();
                gRT.anchorMin = new Vector2(0.5f, 0.5f);
                gRT.anchorMax = new Vector2(0.5f, 0.5f);
                gRT.anchoredPosition = new Vector2(0f, -12f);
                gRT.sizeDelta = new Vector2(114f, 38f);

                Image gImg = gapObj.GetComponent<Image>();
                gImg.color = new Color(0.09f, 0.10f, 0.14f, 0.98f);
                gImg.raycastTarget = false;

                Outline gOut = gapObj.GetComponent<Outline>() ?? gapObj.AddComponent<Outline>();
                gOut.effectColor = new Color(1f, 0.42f, 0.18f, 0.95f);
                gOut.effectDistance = new Vector2(2f, -2f);

                Transform gtTr = gapObj.transform.Find("Text_Cut");
                GameObject gtObj = gtTr != null ? gtTr.gameObject : new GameObject("Text_Cut", typeof(RectTransform));
                gtObj.transform.SetParent(gapObj.transform, false);
                RectTransform gtRT = gtObj.GetComponent<RectTransform>();
                gtRT.anchorMin = Vector2.zero;
                gtRT.anchorMax = Vector2.one;
                gtRT.sizeDelta = Vector2.zero;

                TextMeshProUGUI gTMP = gtObj.GetComponent<TextMeshProUGUI>() ?? gtObj.AddComponent<TextMeshProUGUI>();
                gTMP.text = "[ BZZZT! PUTUS ]";
                gTMP.fontSize = 12f;
                gTMP.fontStyle = FontStyles.Bold;
                gTMP.alignment = TextAlignmentOptions.Center;
                gTMP.color = new Color(1f, 0.55f, 0.22f, 1f);
                gTMP.raycastTarget = false;

                w.cutGapObj = gapObj;
            }

            ApplyWireCutVisual(w, i, w.isCut);
        }
    }

    private void ApplyWireCutVisual(WireData w, int index, bool cut)
    {
        if (w == null) return;

        if (w.dashedIndicator != null) w.dashedIndicator.SetActive(false);

        if (w.wireImageTop != null)
            w.wireImageTop.rectTransform.sizeDelta = new Vector2(18f, cut ? 65f : 105f);
        if (w.wireImageBottom != null)
            w.wireImageBottom.rectTransform.sizeDelta = new Vector2(18f, cut ? 65f : 105f);

        if (w.wireImageTop == null && w.wireButton != null)
        {
            Image wireArt = w.wireButton.GetComponent<Image>();
            if (wireArt != null)
            {
                wireArt.color = cut ? new Color(0.42f, 0.42f, 0.42f, 0.85f) : Color.white;
            }
        }

        if (w.cutGapObj != null) w.cutGapObj.SetActive(cut);

        if (w.badgeTMP != null)
        {
            w.badgeTMP.text = cut
                ? $"[{index + 1}] PUTUS\n(-{w.voltageValue}V)"
                : $"[{index + 1}]\n{w.voltageValue}V";
            w.badgeTMP.color = cut ? new Color(1f, 0.55f, 0.25f, 1f) : new Color(0.95f, 0.96f, 0.98f, 1f);
        }
    }

    /// <summary>
    /// Mengembalikan kondisi kabel dan voltase saat loop reset ke 11:00
    /// </summary>
    public void ResetMinigame()
    {
        isCompleted = false;
        isResolvingCutSequence = false;
        wrongCutAttempts = 0;
        cutVoltageSoFar = 0;
        cutsMadeCount = 0;
        hasRandomizedThisLoop = false;

        foreach (var w in wires)
        {
            if (w == null) continue;
            w.isCut = false;
        }

        RandomizeWireLayout();
        hasRandomizedThisLoop = true;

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

            // Indikator Garis Putus-Putus (dibuat pada semua kabel agar acak posisi per loop tetap berjalan mulus)
            Transform dEx = wBtnObj.transform.Find("Dashed_Indicator");
            GameObject dashObj = dEx != null ? dEx.gameObject : new GameObject("Dashed_Indicator", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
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

            TextMeshProUGUI dTMP = dtObj.GetComponent<TextMeshProUGUI>() ?? dtObj.AddComponent<TextMeshProUGUI>();
            dTMP.text = "";
            dTMP.fontSize = 12;
            dTMP.fontStyle = FontStyles.Bold;
            dTMP.alignment = TextAlignmentOptions.Center;
            dTMP.color = Color.white;
            dTMP.raycastTarget = false;

            dashObj.SetActive(false);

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
                numberTMP = numTMP,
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
        sTMP.text = "Hitung & potong 2 KABEL yang jumlah voltasenya menurunkan daya panel tepat ke 0V!";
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
