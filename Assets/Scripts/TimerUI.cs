using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Script UI untuk menampilkan waktu berjalan dalam format jam (misal 11:00 ke 12:00)
/// yang berjalan selama durasi waktu nyata tertentu (misal 5 menit).
/// </summary>
public class TimerUI : MonoBehaviour
{
    public enum TimerMode
    {
        ClockProgression, // Jam in-game berjalan (misal 11:00 -> 12:00)
        Stopwatch,        // Hitung maju standar (00:00 -> ...)
        Countdown         // Hitung mundur standar
    }

    [Header("Referensi UI Text")]
    [Tooltip("Komponen TextMeshPro - Text (UI) jika menggunakan TMP")]
    [SerializeField] private TextMeshProUGUI tmpText;
    [Tooltip("Komponen UI Text biasa jika menggunakan Text bawaan")]
    [SerializeField] private Text legacyText;

    [Header("Mode Timer")]
    [SerializeField] private TimerMode mode = TimerMode.ClockProgression;

    [Header("Pengaturan Jam (Clock Progression: 11:00 -> 12:00)")]
    [Tooltip("Jam awal in-game (misal 11 untuk pukul 11)")]
    [Range(0, 23)]
    [SerializeField] private int startHour = 11;
    [Tooltip("Menit awal in-game (misal 0 untuk :00)")]
    [Range(0, 59)]
    [SerializeField] private int startMinute = 0;

    [Tooltip("Jam akhir in-game (misal 12 untuk pukul 12)")]
    [Range(0, 23)]
    [SerializeField] private int endHour = 12;
    [Tooltip("Menit akhir in-game (misal 0 untuk :00)")]
    [Range(0, 59)]
    [SerializeField] private int endMinute = 0;

    [Header("Pengaturan Rasio Kecepatan Waktu")]
    [Tooltip("Berapa DETIK di dunia nyata untuk 1 MENIT in-game.\nContoh:\n- 8 = 1 menit game berjalan selama 8 detik nyata (Default Seimbang: 1 jam in-game = 8 menit nyata)\n- 10 = 1 menit game berjalan selama 10 detik nyata (1 jam in-game = 10 menit nyata)\n- 60 = 1 menit game berjalan selama 60 detik / 1 menit nyata (1:1 realtime)")]
    [SerializeField] private float realSecondsPerGameMinute = 8f;

    [Tooltip("Berapa menit waktu nyata yang dibutuhkan dari jam awal ke jam akhir (otomatis sinkron dengan realSecondsPerGameMinute di atas)")]
    [SerializeField] private float realDurationMinutes = 8f;

    [Header("Format Tampilan")]
    [Tooltip("Teks awalan sebelum jam (kosongkan jika hanya ingin angka jam saja)")]
    [SerializeField] private string prefixText = "";
    [Tooltip("Tampilkan detik (Uncheck agar detik menghitung di belakang layar saja)")]
    [SerializeField] private bool showSeconds = false;
    [Tooltip("Mulai waktu otomatis saat game dijalankan")]
    [SerializeField] private bool autoStart = true;

    [Header("Percepat Waktu [T]")]
    [SerializeField] private bool allowFastForward = true;
    [SerializeField] private KeyCode fastForwardKey = KeyCode.T;
    [SerializeField] private float[] speedLevels = new float[] { 1f, 4f, 8f };
    [SerializeField] private bool autoResetOnSuitcaseWindow = true;
    [SerializeField] private bool showFastForwardButton = true;

    // Singleton agar mudah diakses oleh script lain seperti NPC
    public static TimerUI Instance { get; private set; }

    // Properti jam yang dapat dibaca oleh NPC atau quest
    public int CurrentHour { get; private set; } = 11;
    public int CurrentMinute { get; private set; } = 0;
    public int CurrentSecond { get; private set; } = 0;
    public float RealSecondsPerGameMinute => realSecondsPerGameMinute;

    // State Variables
    private float elapsedRealTime = 0f;
    private float totalRealSeconds = 300f; // 5 menit = 300 detik
    private float startInGameSeconds;
    private float endInGameSeconds;
    private float totalInGameSeconds;
    private bool isRunning = false;
    private int currentSpeedIndex = 0;
    private Color defaultTextColor = Color.white;
    private bool hasCachedTextColor = false;
    private GameObject fastForwardBtnObj;
    private TextMeshProUGUI fastForwardBtnTMP;
    private Image fastForwardBtnImg;

    public float CurrentSpeedMultiplier =>
        (allowFastForward && speedLevels != null && speedLevels.Length > 0)
            ? speedLevels[Mathf.Clamp(currentSpeedIndex, 0, speedLevels.Length - 1)]
            : 1f;

    // Event ketika waktu mencapai target (misal saat pukul 12:00 tepat)
    public delegate void TimerFinishedHandler();
    public event TimerFinishedHandler OnTimerFinished;

    private void OnValidate()
    {
        if (tmpText == null) tmpText = GetComponent<TextMeshProUGUI>();
        if (legacyText == null) legacyText = GetComponent<Text>();

        // Sinkronisasi durasi total berdasarkan realSecondsPerGameMinute
        float inGameSec = ((endHour * 3600f) + (endMinute * 60f)) - ((startHour * 3600f) + (startMinute * 60f));
        if (inGameSec <= 0f) inGameSec += 24f * 3600f;
        float totalInGameMins = inGameSec / 60f;

        if (realSecondsPerGameMinute > 0f)
        {
            realDurationMinutes = (totalInGameMins * realSecondsPerGameMinute) / 60f;
        }

        if (mode == TimerMode.ClockProgression && !Application.isPlaying)
        {
            string preview = showSeconds 
                ? string.Format("{0}{1:00}:{2:00}:00", prefixText, startHour, startMinute)
                : string.Format("{0}{1:00}:{2:00}", prefixText, startHour, startMinute);
            ApplyText(preview);
        }
    }

    private void Awake()
    {
        Instance = this;

        if (tmpText == null) tmpText = GetComponent<TextMeshProUGUI>();
        if (legacyText == null) legacyText = GetComponent<Text>();

        if (tmpText != null && !hasCachedTextColor)
        {
            defaultTextColor = tmpText.color;
            hasCachedTextColor = true;
        }
        else if (legacyText != null && !hasCachedTextColor)
        {
            defaultTextColor = legacyText.color;
            hasCachedTextColor = true;
        }
    }

    private void Start()
    {
        InitializeTimer();
        EnsureFastForwardHUDButton();

        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.OnSuitcaseBecameUnattended += HandleSuitcaseWindowStarted;
            NPC2Manager.Instance.OnLoopResetTriggered += HandleLoopResetEvent;
        }
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset += ResetSpeedToNormal;
            GameProgressionManager.Instance.OnPowerCutStateChanged += HandlePowerCutChanged;
        }

        if (autoStart && !MainMenuUI.IsMainMenuShowing && !OpeningCutsceneUI.IsPlaying)
        {
            isRunning = true;
        }

        UpdateFastForwardVisuals();
    }

    private void OnDestroy()
    {
        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.OnSuitcaseBecameUnattended -= HandleSuitcaseWindowStarted;
            NPC2Manager.Instance.OnLoopResetTriggered -= HandleLoopResetEvent;
        }
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset -= ResetSpeedToNormal;
            GameProgressionManager.Instance.OnPowerCutStateChanged -= HandlePowerCutChanged;
        }
    }

    private void InitializeTimer()
    {
        elapsedRealTime = 0f;

        startInGameSeconds = (startHour * 3600f) + (startMinute * 60f);
        endInGameSeconds = (endHour * 3600f) + (endMinute * 60f);

        // Jika jam akhir lebih kecil dari jam awal (melewati tengah malam)
        if (endInGameSeconds <= startInGameSeconds)
        {
            endInGameSeconds += 24f * 3600f;
        }

        totalInGameSeconds = endInGameSeconds - startInGameSeconds;
        float totalInGameMins = totalInGameSeconds / 60f;

        if (realSecondsPerGameMinute > 0f)
        {
            totalRealSeconds = totalInGameMins * realSecondsPerGameMinute;
            realDurationMinutes = totalRealSeconds / 60f;
        }
        else
        {
            totalRealSeconds = Mathf.Max(1f, realDurationMinutes * 60f);
        }

        UpdateDisplay();
    }

    private bool hasTriggeredTimeOut = false;

    private void Update()
    {
        UpdateFastForwardButtonVisibility();

        if (allowFastForward && isRunning && !IsAnyBlockingUIOpen() && Input.GetKeyDown(fastForwardKey))
        {
            CycleFastForwardSpeed();
        }

        if (!isRunning) return;

        elapsedRealTime += Time.deltaTime * CurrentSpeedMultiplier;

        if (elapsedRealTime >= totalRealSeconds)
        {
            elapsedRealTime = totalRealSeconds;
            isRunning = false;
            ResetSpeedToNormal();
            UpdateDisplay();
            OnTimerFinished?.Invoke();
            TriggerTimeOutReset();
            return;
        }

        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        if (mode == TimerMode.ClockProgression)
        {
            // Hitung progres (0.0 sampai 1.0) selama 5 menit
            float progress = Mathf.Clamp01(elapsedRealTime / totalRealSeconds);
            float currentSecondsOfDay = startInGameSeconds + (progress * totalInGameSeconds);

            // Normalisasi jika lewat dari 24 jam (86400 detik)
            currentSecondsOfDay %= (24f * 3600f);

            int hours = Mathf.FloorToInt(currentSecondsOfDay / 3600f);
            int minutes = Mathf.FloorToInt((currentSecondsOfDay % 3600f) / 60f);
            int seconds = Mathf.FloorToInt(currentSecondsOfDay % 60f);

            CurrentHour = hours;
            CurrentMinute = minutes;
            CurrentSecond = seconds;

            string timeString;
            if (showSeconds)
            {
                timeString = string.Format("{0}{1:00}:{2:00}:{3:00}", prefixText, hours, minutes, seconds);
            }
            else
            {
                timeString = string.Format("{0}{1:00}:{2:00}", prefixText, hours, minutes);
            }

            ApplyText(timeString);
        }
        else // Stopwatch / Countdown mode
        {
            int m = Mathf.FloorToInt(elapsedRealTime / 60f);
            int s = Mathf.FloorToInt(elapsedRealTime % 60f);
            ApplyText(string.Format("{0}{1:00}:{2:00}", prefixText, m, s));
        }
    }

    private void ApplyText(string text)
    {
        if (tmpText != null) tmpText.text = text;
        else if (legacyText != null) legacyText.text = text;
    }

    #region Public Controls
    public void StartTimer() => isRunning = true;
    public void PauseTimer() => isRunning = false;
    public void ResumeTimer() => isRunning = true;

    public void ResetTimer()
    {
        elapsedRealTime = 0f;
        isRunning = false;
        hasTriggeredTimeOut = false;
        ResetSpeedToNormal();
        UpdateDisplay();
    }

    public void CycleFastForwardSpeed()
    {
        if (!allowFastForward || speedLevels == null || speedLevels.Length == 0) return;

        currentSpeedIndex = (currentSpeedIndex + 1) % speedLevels.Length;
        AudioManager.Instance?.PlayUIClickSFX();
        UpdateFastForwardVisuals();

        float spd = CurrentSpeedMultiplier;
        ScreenFader fader = ScreenFader.Instance ?? FindObjectOfType<ScreenFader>();
        if (fader != null)
        {
            fader.ShowBanner(spd > 1.01f
                ? $"PERCEPAT WAKTU: {spd:0.#}x AKTIF (Tekan [T] untuk ubah)"
                : "KECEPATAN WAKTU: 1x NORMAL", 1.5f);
        }
    }

    public void ResetSpeedToNormal()
    {
        if (currentSpeedIndex == 0)
        {
            UpdateFastForwardVisuals();
            return;
        }
        currentSpeedIndex = 0;
        UpdateFastForwardVisuals();
    }

    private void HandleSuitcaseWindowStarted()
    {
        if (autoResetOnSuitcaseWindow && currentSpeedIndex > 0)
        {
            ResetSpeedToNormal();
            ScreenFader fader = ScreenFader.Instance ?? FindObjectOfType<ScreenFader>();
            fader?.ShowBanner("NPC 2 MENINGGALKAN KOPER — WAKTU KEMBALI NORMAL (1x)", 2.2f);
        }
    }

    private void HandlePowerCutChanged(bool isCut)
    {
        if (isCut && currentSpeedIndex > 0)
        {
            ResetSpeedToNormal();
        }
    }

    private void HandleLoopResetEvent(string _) => ResetSpeedToNormal();

    private bool IsAnyBlockingUIOpen()
    {
        if (MainMenuUI.IsOpen || OpeningCutsceneUI.IsPlaying || GameEndingUI.IsOpen) return true;
        if (NPCDialogueUI.IsOpen || ItemPopupUI.IsOpen || SuitcaseLockUI.IsOpen) return true;
        if (WireCutMinigameUI.IsOpen || EngineLockMinigameUI.IsOpen || DetectiveNotebookUI.IsOpen) return true;
        if (NPC2Manager.Instance != null && NPC2Manager.Instance.IsResettingLoop) return true;
        return false;
    }

    private void EnsureFastForwardHUDButton()
    {
        if (!showFastForwardButton || fastForwardBtnObj != null) return;

        Transform parentTr = transform.parent;
        if (parentTr == null)
        {
            Canvas c = FindObjectOfType<Canvas>();
            if (c != null) parentTr = c.transform;
        }
        if (parentTr == null) return;

        fastForwardBtnObj = new GameObject("FastForward_Time_Btn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        fastForwardBtnObj.transform.SetParent(parentTr, false);

        RectTransform clockRT = GetComponent<RectTransform>();
        RectTransform rt = fastForwardBtnObj.GetComponent<RectTransform>();
        if (clockRT != null)
        {
            rt.anchorMin = clockRT.anchorMin;
            rt.anchorMax = clockRT.anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = clockRT.anchoredPosition + new Vector2(0f, -44f);
        }
        else
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(120f, -110f);
        }
        rt.sizeDelta = new Vector2(138f, 30f);

        fastForwardBtnImg = fastForwardBtnObj.GetComponent<Image>();
        fastForwardBtnImg.color = new Color(0.08f, 0.10f, 0.15f, 0.88f);

        Outline outline = fastForwardBtnObj.AddComponent<Outline>();
        outline.effectColor = new Color(0.92f, 0.75f, 0.28f, 0.7f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        Button btn = fastForwardBtnObj.GetComponent<Button>();
        btn.onClick.AddListener(() =>
        {
            if (allowFastForward && isRunning && !IsAnyBlockingUIOpen())
            {
                CycleFastForwardSpeed();
            }
        });

        GameObject txtObj = new GameObject("Text_Speed", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(fastForwardBtnObj.transform, false);
        RectTransform tRT = txtObj.GetComponent<RectTransform>();
        tRT.anchorMin = Vector2.zero;
        tRT.anchorMax = Vector2.one;
        tRT.sizeDelta = new Vector2(-8f, -4f);

        fastForwardBtnTMP = txtObj.GetComponent<TextMeshProUGUI>();
        if (tmpText != null && tmpText.font != null) fastForwardBtnTMP.font = tmpText.font;
        fastForwardBtnTMP.fontSize = 14f;
        fastForwardBtnTMP.fontStyle = FontStyles.Bold;
        fastForwardBtnTMP.alignment = TextAlignmentOptions.Center;
        fastForwardBtnTMP.color = new Color(0.95f, 0.90f, 0.72f, 1f);
        fastForwardBtnTMP.raycastTarget = false;

        UpdateFastForwardVisuals();
    }

    private void UpdateFastForwardButtonVisibility()
    {
        if (fastForwardBtnObj == null) return;
        bool shouldShow = allowFastForward && showFastForwardButton &&
                          !MainMenuUI.IsOpen && !OpeningCutsceneUI.IsPlaying && !GameEndingUI.IsOpen;
        if (fastForwardBtnObj.activeSelf != shouldShow)
        {
            fastForwardBtnObj.SetActive(shouldShow);
        }
    }

    private void UpdateFastForwardVisuals()
    {
        float spd = CurrentSpeedMultiplier;
        bool isFast = spd > 1.01f;

        if (hasCachedTextColor)
        {
            Color targetClockColor = isFast ? new Color(0.04f, 0.04f, 0.04f, 1f) : defaultTextColor;
            if (tmpText != null) tmpText.color = targetClockColor;
            else if (legacyText != null) legacyText.color = targetClockColor;
        }

        if (fastForwardBtnTMP != null)
        {
            fastForwardBtnTMP.text = isFast ? $"[T] {spd:0.#}x >>" : "[T] 1x >";
            fastForwardBtnTMP.color = isFast ? new Color(0.04f, 0.04f, 0.04f, 1f) : new Color(0.95f, 0.90f, 0.75f, 1f);
        }
        if (fastForwardBtnImg != null)
        {
            fastForwardBtnImg.color = isFast ? new Color(0.94f, 0.74f, 0.24f, 0.96f) : new Color(0.08f, 0.10f, 0.15f, 0.88f);
        }
    }

    /// <summary>
    /// Dipanggil otomatis saat jam mencapai 12:00 (waktu habis) untuk me-reset total loop waktu.
    /// </summary>
    public void TriggerTimeOutReset()
    {
        if (hasTriggeredTimeOut) return;
        hasTriggeredTimeOut = true;

        Debug.LogWarning("[TimerUI] PUKUL 12:00 TIBA! Waktu habis, memicu reset loop total ke 11:00.");

        string timeoutReason = "WAKTU HABIS! PUKUL 12:00 TIBA — LOOP WAKTU TER-RESET KE 11:00";

        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.TriggerFail(timeoutReason, true);
        }
        else
        {
            AudioManager.Instance?.PlaySirenSFX();
            if (GameProgressionManager.Instance != null)
            {
                GameProgressionManager.Instance.HandleLoopReset(timeoutReason);
            }
        }
    }

    [ContextMenu("⏱️ Fast-Forward ke Jam 11:59:50")]
    public void FastForwardNear12()
    {
        elapsedRealTime = Mathf.Max(0f, totalRealSeconds - 5f);
        UpdateDisplay();
        Debug.Log("[TimerUI] Fast forward ke 5 detik sebelum pukul 12:00.");
    }

    [ContextMenu("🚨 Trigger Waktu Habis (Pukul 12:00) Sekarang")]
    public void ForceTriggerTimeOutNow()
    {
        elapsedRealTime = totalRealSeconds;
        isRunning = false;
        UpdateDisplay();
        OnTimerFinished?.Invoke();
        TriggerTimeOutReset();
    }

    /// <summary>
    /// Mengatur waktu jam manual (misal loncat ke 11:30)
    /// </summary>
    /// <param name="progress01">Nilai progres dari 0.0 (11:00) sampai 1.0 (12:00)</param>
    public void SetProgress(float progress01)
    {
        elapsedRealTime = Mathf.Clamp01(progress01) * totalRealSeconds;
        UpdateDisplay();
    }

    /// <summary>
    /// Memajukan waktu in-game sebesar sejumlah menit (misalnya penalti kesalahan puzzle).
    /// </summary>
    public void AdvanceInGameMinutes(float gameMinutes)
    {
        if (totalInGameSeconds <= 0f || totalRealSeconds <= 0f) return;

        float addInGameSeconds = gameMinutes * 60f;
        float addRealSeconds = (addInGameSeconds / totalInGameSeconds) * totalRealSeconds;
        elapsedRealTime = Mathf.Clamp(elapsedRealTime + addRealSeconds, 0f, totalRealSeconds);

        if (elapsedRealTime >= totalRealSeconds)
        {
            isRunning = false;
            UpdateDisplay();
            OnTimerFinished?.Invoke();
            TriggerTimeOutReset();
        }
        else
        {
            UpdateDisplay();
        }
    }

    public bool IsFinished() => elapsedRealTime >= totalRealSeconds;

    /// <summary>
    /// Mengecek apakah jam game saat ini sudah mencapai atau melewati target waktu tertentu
    /// </summary>
    public bool HasReachedTime(int targetHour, int targetMinute)
    {
        if (CurrentHour > targetHour) return true;
        if (CurrentHour == targetHour && CurrentMinute >= targetMinute) return true;
        return false;
    }
    #endregion
}
