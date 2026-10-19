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
    }

    private void Start()
    {
        InitializeTimer();

        if (autoStart)
        {
            isRunning = true;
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
        if (!isRunning) return;

        elapsedRealTime += Time.deltaTime;

        if (elapsedRealTime >= totalRealSeconds)
        {
            elapsedRealTime = totalRealSeconds;
            isRunning = false;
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
        UpdateDisplay();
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
            NPC2Manager.Instance.TriggerFail(timeoutReason);
        }
        else if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.HandleLoopReset(timeoutReason);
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
