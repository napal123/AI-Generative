using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// State Manager & Logic Flags untuk NPC 2 (Ibu-ibu Penumpang & Koper Gembok 3-Digit).
/// Mengatur jadwal waktu (11:00 - 11:28), status koper, inventaris petunjuk,
/// kondisi menang (spawn NPC 3), serta kondisi gagal (Reset Loop).
/// </summary>
public class NPC2Manager : MonoBehaviour
{
    public static NPC2Manager Instance { get; private set; }

    [Header("Referensi Timer Game")]
    [Tooltip("Referensi ke script TimerUI (otomatis dicari jika kosong)")]
    [SerializeField] private TimerUI timerUI;

    [Header("Logic Flags (Sesuai Spesifikasi MD)")]
    [Tooltip("Waktu game saat ini dalam format desimal jam (1100 = 11:00, 1120 = 11:20, 1128 = 11:28)")]
    public float currentTime = 1100f;

    [Tooltip("True saat NPC 2 meninggalkan koper ke toilet (pukul 11:20 - 11:28)")]
    public bool isSuitcaseUnattended = false;

    [Tooltip("True saat kombinasi gembok 3-digit koper berhasil dibuka (kode: 852)")]
    public bool isSuitcaseUnlocked = false;

    [Tooltip("True jika koper dalam keadaan tertutup rapi saat jam 11:28")]
    public bool isSuitcaseClosed = true;

    [Tooltip("True jika pemain sudah mengambil Petunjuk 2 dari dalam koper")]
    public bool hasClue1 = false;

    [Tooltip("True jika pemain sudah mengambil Koran dari Pelayan Kereta (Syarat membuka koper)")]
    public bool hasNewspaperClue = false;

    [Tooltip("True jika puzzle NPC 2 berhasil diselesaikan tanpa memicu fail state -> Trigger spawn NPC 3 di Gerbong 1")]
    public bool isNPC2Solved = false;

    [Header("Jadwal Waktu Rutinitas Toilet (Bisa Diatur Langsung di Inspector)")]
    [Tooltip("Jam NPC 2 mulai pergi ke toilet (Contoh: 11)")]
    [Range(0, 23)]
    [SerializeField] private int toiletLeaveHour = 11;
    [Tooltip("Menit NPC 2 mulai pergi ke toilet (Contoh: 15 -> pukul 11:15)")]
    [Range(0, 59)]
    [SerializeField] private int toiletLeaveMinute = 15;

    [Tooltip("Jam NPC 2 kembali dari toilet dan memeriksa koper (Contoh: 11)")]
    [Range(0, 23)]
    [SerializeField] private int toiletReturnHour = 11;
    [Tooltip("Menit NPC 2 kembali dari toilet dan memeriksa koper (Contoh: 27 -> pukul 11:27)")]
    [Range(0, 59)]
    [SerializeField] private int toiletReturnMinute = 27;

    [Tooltip("Waktu numerik desimal NPC 2 pergi ke toilet (otomatis sinkron dengan jam & menit di atas)")]
    [SerializeField] private float unattendedStartTime = 1115f;

    [Tooltip("Waktu numerik desimal NPC 2 kembali dari toilet (otomatis sinkron dengan jam & menit di atas)")]
    [SerializeField] private float unattendedEndTime = 1127f;

    public float UnattendedStartTime => unattendedStartTime;
    public float UnattendedEndTime => unattendedEndTime;
    public int ToiletLeaveHour => toiletLeaveHour;
    public int ToiletLeaveMinute => toiletLeaveMinute;
    public int ToiletReturnHour => toiletReturnHour;
    public int ToiletReturnMinute => toiletReturnMinute;

    private void OnValidate()
    {
        unattendedStartTime = (toiletLeaveHour * 100f) + toiletLeaveMinute;
        unattendedEndTime = (toiletReturnHour * 100f) + toiletReturnMinute;
    }

    [Header("Kombinasi Kode Gembok")]
    [Tooltip("Kode 3-digit untuk membuka koper (ditemukan dari Poster Rute)")]
    [SerializeField] private string secretCode = "852";

    [Header("Referensi Objek")]
    [Tooltip("Prefab atau GameObject NPC 3 di Gerbong 1 yang akan di-spawn/diaktifkan saat puzzle selesai")]
    [SerializeField] private GameObject npc3Object;

    // Events untuk mendengarkan perubahan status puzzle secara modular
    public event Action<float> OnTimeUpdated;
    public event Action OnSuitcaseBecameUnattended;
    public event Action OnSuitcaseOwnerReturned;
    public event Action OnSuitcaseUnlockedEvent;
    public event Action OnClue1Collected;
    public event Action OnNPC2PuzzleSolved;
    public event Action<string> OnLoopResetTriggered;

    // Internal state tracking
    private bool prevUnattendedState = false;
    private bool hasEvaluatedAtReturn = false;
    private bool isResettingLoop = false;
    private bool npc3InitiallyActive = true;

    public string SecretCode => secretCode;
    public bool IsResettingLoop => isResettingLoop;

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

        // Sinkronkan selalu waktu desimal dengan jam & menit yang diatur di Inspector
        unattendedStartTime = (toiletLeaveHour * 100f) + toiletLeaveMinute;
        unattendedEndTime = (toiletReturnHour * 100f) + toiletReturnMinute;

        if (timerUI == null)
        {
            timerUI = TimerUI.Instance ?? FindObjectOfType<TimerUI>();
        }

        if (npc3Object == null)
        {
            NPC3Passenger foundNpc3 = FindObjectOfType<NPC3Passenger>(true);
            if (foundNpc3 != null) npc3Object = foundNpc3.gameObject;
        }
        if (npc3Object != null)
        {
            npc3InitiallyActive = npc3Object.activeSelf;
        }
    }

    private void Start()
    {
        if (timerUI == null)
        {
            timerUI = TimerUI.Instance ?? FindObjectOfType<TimerUI>();
        }

        // Pastikan kondisi awal koper tertutup
        isSuitcaseClosed = true;
    }

    private void Update()
    {
        UpdateTimeTracking();
        UpdateRoutineSchedule();
    }

    /// <summary>
    /// Membaca waktu dari TimerUI dan mengonversinya ke format numerik (misal 11:20 -> 1120f)
    /// </summary>
    private void UpdateTimeTracking()
    {
        if (timerUI == null)
        {
            timerUI = TimerUI.Instance ?? FindObjectOfType<TimerUI>();
            if (timerUI == null) return;
        }

        float calculatedTime = (timerUI.CurrentHour * 100f) + timerUI.CurrentMinute;
        
        if (Mathf.Abs(currentTime - calculatedTime) > 0.01f)
        {
            currentTime = calculatedTime;
            OnTimeUpdated?.Invoke(currentTime);
        }
    }

    /// <summary>
    /// Memperbarui status tanpa pengawasan (isSuitcaseUnattended) dan jadwal NPC 2
    /// </summary>
    private void UpdateRoutineSchedule()
    {
        if (isNPC2Solved || isResettingLoop) return;

        // Periode 11:20 sampai 11:28 -> Koper Ditinggalkan
        bool currentUnattended = (currentTime >= unattendedStartTime && currentTime < unattendedEndTime);

        if (currentUnattended != prevUnattendedState)
        {
            isSuitcaseUnattended = currentUnattended;
            prevUnattendedState = currentUnattended;

            if (isSuitcaseUnattended)
            {
                Debug.Log($"[NPC2Manager] Jam {currentTime:0000}: NPC 2 pergi ke toilet! Koper kini TANPA PENGAWASAN.");
                OnSuitcaseBecameUnattended?.Invoke();
            }
            else if (currentTime >= unattendedEndTime)
            {
                Debug.Log($"[NPC2Manager] Jam {currentTime:0000}: NPC 2 kembali dari toilet dan memeriksa koper.");
                OnSuitcaseOwnerReturned?.Invoke();
                EvaluateConditionAtReturn();
            }
        }

        // Pengecekan tepat saat jam kembali dari toilet
        if (currentTime >= unattendedEndTime && !hasEvaluatedAtReturn)
        {
            hasEvaluatedAtReturn = true;
            EvaluateConditionAtReturn();
        }
        else if (currentTime < unattendedEndTime)
        {
            hasEvaluatedAtReturn = false;
        }
    }

    /// <summary>
    /// Evaluasi kondisi Win / Fail saat NPC 2 kembali dari toilet
    /// </summary>
    public void EvaluateConditionAtReturn()
    {
        if (isNPC2Solved || isResettingLoop) return;

        // PENTING: Jika ada komponen NPC2Character di scene, serahkan sepenuhnya kepada NPC 2
        // untuk berjalan kembali dari toilet ke mejanya dan melakukan evaluasi secara visual di hadapan koper.
        NPC2Character npc2 = FindObjectOfType<NPC2Character>();
        if (npc2 != null)
        {
            return;
        }

        Debug.Log($"[NPC2Manager] Evaluasi Pukul {toiletReturnHour:00}:{toiletReturnMinute:00} (Fallback tanpa NPC2Character) - hasClue1={hasClue1}, isSuitcaseClosed={isSuitcaseClosed}, isSuitcaseUnlocked={isSuitcaseUnlocked}");

        // SUCCESS CONDITION:
        // Pemain telah berhasil mengambil Petunjuk 1, dan koper dalam kondisi tertutup rapi (tidak mencurigakan)
        if (hasClue1 && isSuitcaseClosed)
        {
            TriggerSuccess();
        }
        // FAIL CONDITION:
        // Jam kembali tiba tapi koper dalam keadaan terbuka atau belum sempat ditutup
        else if (isSuitcaseUnlocked && !isSuitcaseClosed)
        {
            TriggerFail("Koper dibiarkan terbuka! Ibu-ibu menyadari kopernya telah diotak-atik!");
        }
        // Jika pemain belum sempat mengambil clue atau waktu habis:
        else if (!hasClue1)
        {
            // NPC 2 kembali duduk menjaga koper, pemain kehabisan jendela waktu untuk loop ini
            Debug.Log("[NPC2Manager] Waktu interaksi koper habis. NPC 2 kembali duduk menjaga koper.");
        }
    }

    public void EvaluateConditionAt1128() => EvaluateConditionAtReturn();

    /// <summary>
    /// Kondisi Menang: Puzzle selesai, buka pemicu NPC 3
    /// </summary>
    public void TriggerSuccess()
    {
        if (isNPC2Solved) return;

        isNPC2Solved = true;
        Debug.Log("[NPC2Manager] SUCCESS! Puzzle NPC 2 berhasil diselesaikan. NPC 3 di Gerbong 1 siap muncul!");

        // Aktifkan NPC 3 di Gerbong 1 jika sudah di-assign
        if (npc3Object != null)
        {
            npc3Object.SetActive(true);
        }

        OnNPC2PuzzleSolved?.Invoke();
    }

    /// <summary>
    /// Kondisi Gagal: Memanggil kondektur -> Bunyikan sirine sebelum fade out reset loop ke 11:00
    /// </summary>
    public void TriggerFail(string reason)
    {
        TriggerFail(reason, true);
    }

    public void TriggerFail(string reason, bool playSiren)
    {
        if (isResettingLoop) return;

        StartCoroutine(ResetLoopRoutine(reason, playSiren));
    }

    private IEnumerator ResetLoopRoutine(string reason, bool playSiren = true)
    {
        isResettingLoop = true;
        Debug.LogWarning($"[NPC2Manager] FAIL / RESET TRIGGERED: {reason}");

        // 1. Tampilkan banner peringatan panik / batas waktu + bunyikan SFX sirine sebelum fade out
        if (playSiren && AudioManager.Instance != null)
        {
            AudioManager.Instance.StopBGM(0.3f);
            AudioManager.Instance.PlaySirenSFX();
        }

        ScreenFader fader = ScreenFader.Instance ?? FindObjectOfType<ScreenFader>();
        if (fader != null)
        {
            fader.ShowBanner(!string.IsNullOrEmpty(reason) ? reason : "WAKTU HABIS! PUKUL 12:00 TIBA — LOOP WAKTU TER-RESET KE 11:00");
        }

        yield return new WaitForSeconds(2.0f);

        // 2. Fade to black
        if (fader != null)
        {
            yield return fader.FadeToBlack(1.0f);
        }

        // Pastikan Time.timeScale kembali normal
        Time.timeScale = 1f;

        // Tutup seluruh modal pop-up dan minigame yang mungkin sedang terbuka
        if (DetectiveNotebookUI.IsOpen)
        {
            DetectiveNotebookUI.Instance?.CloseNotebook();
        }
        ItemPopupUI.Instance?.ClosePopup();
        NPCDialogueUI.Instance?.CloseDialogue();
        SuitcaseLockUI.Instance?.ResetLockState();
        WireCutMinigameUI.Instance?.CloseMinigameUI();
        EngineLockMinigameUI.Instance?.CloseMinigameUI();

        // 3. Reset State & Waktu ke 11:00
        if (timerUI != null)
        {
            timerUI.ResetTimer();
            timerUI.StartTimer();
        }

        // Pastikan BGM gameplay berputar halus saat siklus mengulang
        AudioManager.Instance?.PlayGameplayBGM(1.0f);

        currentTime = 1100f;
        isSuitcaseUnattended = false;
        prevUnattendedState = false;
        hasEvaluatedAtReturn = false;

        // Reset status koper & petunjuk
        isSuitcaseUnlocked = false;
        isSuitcaseClosed = true;
        hasClue1 = false;
        hasNewspaperClue = false;
        isNPC2Solved = false;

        // Kembalikan NPC 3 sesuai status awalnya (di scene aktif sejak awal agar pemain bisa bicara & dapat senter)
        if (npc3Object != null)
        {
            npc3Object.SetActive(npc3InitiallyActive);
        }
        foreach (var npc3 in FindObjectsOfType<NPC3Passenger>(true))
        {
            if (npc3 != null)
            {
                npc3.ResetForNewLoop(npc3InitiallyActive);
            }
        }

        // Reset NPC 1 (Pelayan) ke Kursi A & sembunyikan koran
        TrainNPC npc1 = FindObjectOfType<TrainNPC>();
        if (npc1 != null)
        {
            npc1.ResetToSeatA();
        }

        // Reset NPC 2 (Ibu-ibu) ke Kursi & reset kesabaran
        NPC2Character npc2 = FindObjectOfType<NPC2Character>();
        if (npc2 != null)
        {
            npc2.ResetToSittingPosition();
        }

        // Reset Koper & UI Gembok
        SuitcaseObject suitcase = FindObjectOfType<SuitcaseObject>();
        if (suitcase != null)
        {
            suitcase.ResetSuitcaseState();
        }

        SuitcaseLockUI lockUI = SuitcaseLockUI.Instance ?? FindObjectOfType<SuitcaseLockUI>(true);
        if (lockUI != null)
        {
            lockUI.ResetLockState();
        }

        // Reset Inventaris Tas
        InventoryUI inv = InventoryUI.Instance ?? FindObjectOfType<InventoryUI>(true);
        if (inv != null)
        {
            inv.ResetInventory();
        }

        // Reset seluruh logic flags di GameProgressionManager
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.HandleLoopReset(reason);
        }

        // Reset Total Detective Notebook & seluruh Task-nya
        if (DetectiveNotebookUI.Instance != null)
        {
            DetectiveNotebookUI.Instance.ResetAllTasksAndNotebook();
        }

        // Panggil event broadcast ke script lainnya
        OnLoopResetTriggered?.Invoke(reason);

        // 4. Kembalikan pemain ke titik awal Gerbong 1
        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        TrainCarriage gerbong1 = null;
        foreach (var c in FindObjectsOfType<TrainCarriage>())
        {
            if (c.CarriageName.Contains("1") || c.name.Contains("1"))
            {
                gerbong1 = c;
                break;
            }
        }

        if (player != null)
        {
            if (gerbong1 != null)
            {
                player.SetCarriage(gerbong1);
            }
            player.Teleport(new Vector3(-0.1f, -1.87f, -1.38f));
            player.SetMovementLocked(false);
        }

        CameraFollow2D camFollow = Camera.main != null ? Camera.main.GetComponent<CameraFollow2D>() : FindObjectOfType<CameraFollow2D>();
        if (camFollow != null)
        {
            if (gerbong1 != null) camFollow.SetCarriage(gerbong1);
            camFollow.SnapToTarget();
        }

        yield return new WaitForSeconds(0.5f);

        // 5. Fade to clear kembali terang
        if (fader != null)
        {
            yield return fader.FadeToClear(1.0f);
            fader.ShowBanner(!string.IsNullOrEmpty(reason) ? reason : "WAKTU TER-RESET KE 11:00");
        }

        isResettingLoop = false;
    }

    public void ResetStateForNewRun(string reason = "Permainan diulang")
    {
        currentTime = 1100f;
        isSuitcaseUnattended = false;
        prevUnattendedState = false;
        hasEvaluatedAtReturn = false;

        isSuitcaseUnlocked = false;
        isSuitcaseClosed = true;
        hasClue1 = false;
        hasNewspaperClue = false;
        isNPC2Solved = false;

        if (npc3Object != null) npc3Object.SetActive(npc3InitiallyActive);
        foreach (var npc3 in FindObjectsOfType<NPC3Passenger>(true))
        {
            if (npc3 != null) npc3.ResetForNewLoop(npc3InitiallyActive);
        }

        FindObjectOfType<TrainNPC>()?.ResetToSeatA();
        FindObjectOfType<NPC2Character>()?.ResetToSittingPosition();
        FindObjectOfType<SuitcaseObject>()?.ResetSuitcaseState();
        (SuitcaseLockUI.Instance ?? FindObjectOfType<SuitcaseLockUI>(true))?.ResetLockState();
        (InventoryUI.Instance ?? FindObjectOfType<InventoryUI>(true))?.ResetInventory();
        WireCutMinigameUI.Instance?.ResetMinigame();
        FindObjectOfType<ConductorAI>()?.ResetToGuardPost();
        TrainLightingManager.Instance?.RestoreNormalLighting();
        DetectiveNotebookUI.Instance?.ResetAllTasksAndNotebook();
        GameProgressionManager.Instance?.HandleLoopReset(reason);
        OnLoopResetTriggered?.Invoke(reason);
    }

    #region Public Action Callbacks
    /// <summary>
    /// Dipanggil saat pemain berhasil memasukkan kombinasi angka yang benar (852)
    /// </summary>
    public void UnlockSuitcase()
    {
        isSuitcaseUnlocked = true;
        isSuitcaseClosed = false; // Terbuka saat gembok dibuka
        Debug.Log("[NPC2Manager] Koper berhasil terbuka dengan kode benar (852)!");
        OnSuitcaseUnlockedEvent?.Invoke();
    }

    /// <summary>
    /// Dipanggil saat pemain menutup kembali koper
    /// </summary>
    public void SetSuitcaseClosed(bool closed)
    {
        isSuitcaseClosed = closed;
        Debug.Log($"[NPC2Manager] Status koper ditutup: {isSuitcaseClosed}");
    }

    /// <summary>
    /// Dipanggil saat pemain mengambil Koran dari Pelayan Kereta di Gerbong 1
    /// </summary>
    public void CollectNewspaperClue()
    {
        hasNewspaperClue = true;
        Debug.Log("[NPC2Manager] Pemain telah mengambil Koran (Petunjuk 1). Koper kini diizinkan untuk dibuka!");
    }

    /// <summary>
    /// Dipanggil saat pemain mengambil Petunjuk 2 dari dalam koper
    /// </summary>
    public void CollectClue1()
    {
        hasClue1 = true;
        Debug.Log("[NPC2Manager] Pemain telah mengambil Petunjuk 2 dari dalam koper.");
        OnClue1Collected?.Invoke();
    }

    /// <summary>
    /// Pengecekan apakah saat ini koper boleh diakses / diotak-atik oleh pemain
    /// </summary>
    public bool CanInteractWithSuitcase()
    {
        // Hanya bisa diakses saat tidak diawasi (11:20 - 11:28) dan belum selesai
        return isSuitcaseUnattended && !isNPC2Solved;
    }
    #endregion
}
