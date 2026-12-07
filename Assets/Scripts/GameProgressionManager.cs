using System;
using UnityEngine;

/// <summary>
/// Pusat pengelola progres game dan seluruh Logic Flags sesuai spesifikasi GDD:
/// - currentTime: Tracking jam (11:00 - 00:00)
/// - hasReadNPC1Note: Membaca koran/pesan dari NPC 1
/// - hasScissor: Memiliki item Gunting dari Gerbong 1
/// - hasFlashlight: Memiliki item Senter dari NPC 3 di Gerbong 2
/// - isSuitcaseUnattended: Koper tanpa pengawasan (11:20 - 11:28)
/// - isSuitcaseUnlocked: Gembok koper berhasil dibuka
/// - hasEngineKey: Memiliki Kunci Masinis dari koper
/// - isPowerCut: Listrik padam (Mini-game 1 selesai)
/// - isConductorLured: Kondektur terpancing ke ruang mekanik
/// - isEngineDoorUnlocked: Pintu masinis terbuka (Mini-game 2 selesai -> Ending)
/// </summary>
public class GameProgressionManager : MonoBehaviour
{
    public static GameProgressionManager Instance { get; private set; }

    [Header("--- GDD Logic Flags (Status Progres) ---")]
    [Tooltip("Waktu in-game saat ini (1100 = 11:00, 1128 = 11:28, 0000 = 00:00)")]
    public float currentTime = 1100f;

    [Tooltip("Pemain telah menjelajahi seluruh gerbong kereta untuk orientasi awal")]
    public bool hasExploredCarriages = false;

    [Tooltip("Pemain telah membaca kertas/koran pesan rahasia dari NPC 1")]
    public bool hasReadNPC1Note = false;

    [Tooltip("Pemain telah mengambil item Gunting di dapur Gerbong 1")]
    public bool hasScissor = false;

    [Tooltip("Pemain telah menerima item Senter dari NPC 3 di Gerbong 2")]
    public bool hasFlashlight = false;

    [Tooltip("Koper sedang ditinggalkan ke toilet oleh NPC 2 (11:20 - 11:28)")]
    public bool isSuitcaseUnattended = false;

    [Tooltip("Gembok 3-digit koper telah berhasil dibuka (kode 852)")]
    public bool isSuitcaseUnlocked = false;

    [Tooltip("Pemain telah mengantongi Kunci Masinis (EngineKey) dari dalam koper")]
    public bool hasEngineKey = false;

    [Tooltip("Kabel listrik telah dipotong (Mini-game 1) sehingga seluruh gerbong blackout")]
    public bool isPowerCut = false;

    [Tooltip("AI Kondektur telah terpancing dan bergerak meninggalkan Gerbong 3")]
    public bool isConductorLured = false;

    [Tooltip("Pintu Masinis di Gerbong 3 telah dibuka (Mini-game 2) -> Trigger Ending")]
    public bool isEngineDoorUnlocked = false;

    [Header("--- Statistik Playthrough & Loop ---")]
    public int loopCount = 1;
    public int wrongWireCutsInRun = 0;
    public int wrongLockAttemptsInRun = 0;
    public float totalPlaySeconds = 0f;

    /// <summary>
    /// Gunting hanya bisa diambil jika pemain sudah sampai ke task mengecoh kondektur
    /// (yaitu sudah memiliki Senter & Kunci Masinis, atau sudah dalam misi pemadaman listrik).
    /// </summary>
    public bool CanCollectScissors => (hasFlashlight && hasEngineKey) || isPowerCut || hasScissor;

    // Events untuk mendengarkan perubahan status secara reaktif & modular
    public event Action<float> OnTimeUpdated;
    public event Action<bool> OnCarriagesExploredChanged;
    public event Action<bool> OnNPC1NoteReadChanged;
    public event Action<bool> OnScissorStateChanged;
    public event Action<bool> OnFlashlightStateChanged;
    public event Action<bool> OnEngineKeyStateChanged;
    public event Action<bool> OnPowerCutStateChanged;
    public event Action<bool> OnConductorLuredChanged;
    public event Action<bool> OnEngineDoorUnlockedChanged;
    public event Action OnProgressionReset;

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
    }

    private void Start()
    {
        // Pastikan latar belakang pemandangan bergerak aktif di scene
        if (MovingTrainBackground.Instance == null)
        {
            MovingTrainBackground.EnsureMovingBackgroundInScene();
        }

        // Hubungkan event dari NPC2Manager jika ada
        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.OnTimeUpdated += HandleTimeUpdated;
            NPC2Manager.Instance.OnSuitcaseBecameUnattended += () => isSuitcaseUnattended = true;
            NPC2Manager.Instance.OnSuitcaseOwnerReturned += () => isSuitcaseUnattended = false;
            NPC2Manager.Instance.OnSuitcaseUnlockedEvent += () => isSuitcaseUnlocked = true;
            NPC2Manager.Instance.OnClue1Collected += () => SetEngineKeyCollected(true);
            NPC2Manager.Instance.OnLoopResetTriggered += HandleLoopReset;
        }
    }

    private void OnDestroy()
    {
        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.OnTimeUpdated -= HandleTimeUpdated;
            NPC2Manager.Instance.OnLoopResetTriggered -= HandleLoopReset;
        }
    }

    private void Update()
    {
        if (TimerUI.Instance != null && !OpeningCutsceneUI.IsPlaying && !GameEndingUI.IsOpen)
        {
            totalPlaySeconds += Time.unscaledDeltaTime;
        }
    }

    private void HandleTimeUpdated(float newTime)
    {
        currentTime = newTime;
        OnTimeUpdated?.Invoke(currentTime);
    }

    #region Public Mutator Methods
    public void SetCarriagesExplored(bool explored)
    {
        if (hasExploredCarriages == explored) return;
        hasExploredCarriages = explored;
        Debug.Log($"[GameProgression] hasExploredCarriages = {hasExploredCarriages}");
        OnCarriagesExploredChanged?.Invoke(hasExploredCarriages);
    }

    public void SetNPC1NoteRead(bool read)
    {
        hasReadNPC1Note = read;
        // Membaca koran otomatis menganggap pemain sudah menjelajahi gerbong awal
        if (read && !hasExploredCarriages)
        {
            hasExploredCarriages = true;
            OnCarriagesExploredChanged?.Invoke(true);
        }

        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.hasNewspaperClue = read;
        }
        Debug.Log($"[GameProgression] hasReadNPC1Note = {hasReadNPC1Note}");
        OnNPC1NoteReadChanged?.Invoke(hasReadNPC1Note);
    }

    public void SetScissorCollected(bool collected)
    {
        hasScissor = collected;
        Debug.Log($"[GameProgression] hasScissor = {hasScissor}");
        OnScissorStateChanged?.Invoke(hasScissor);
    }

    public void SetFlashlightCollected(bool collected)
    {
        hasFlashlight = collected;
        Debug.Log($"[GameProgression] hasFlashlight = {hasFlashlight}");
        OnFlashlightStateChanged?.Invoke(hasFlashlight);
    }

    public void SetEngineKeyCollected(bool collected)
    {
        hasEngineKey = collected;
        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.hasClue1 = collected;
        }
        Debug.Log($"[GameProgression] hasEngineKey = {hasEngineKey}");
        OnEngineKeyStateChanged?.Invoke(hasEngineKey);
    }

    public void SetPowerCut(bool cut)
    {
        isPowerCut = cut;
        Debug.Log($"[GameProgression] isPowerCut = {isPowerCut}");
        OnPowerCutStateChanged?.Invoke(isPowerCut);
    }

    public void SetConductorLured(bool lured)
    {
        isConductorLured = lured;
        Debug.Log($"[GameProgression] isConductorLured = {isConductorLured}");
        OnConductorLuredChanged?.Invoke(isConductorLured);
    }

    public void SetEngineDoorUnlocked(bool unlocked)
    {
        isEngineDoorUnlocked = unlocked;
        Debug.Log($"[GameProgression] isEngineDoorUnlocked = {isEngineDoorUnlocked}");
        OnEngineDoorUnlockedChanged?.Invoke(isEngineDoorUnlocked);
    }

    public void RegisterWrongWireCut() => wrongWireCutsInRun++;
    public void RegisterWrongLockAttempt() => wrongLockAttemptsInRun++;

    public void ResetRunStatsForNewGame()
    {
        loopCount = 1;
        wrongWireCutsInRun = 0;
        wrongLockAttemptsInRun = 0;
        totalPlaySeconds = 0f;
    }

    /// <summary>
    /// Mengatur ulang seluruh progres game saat siklus waktu mengulang ke jam 11:00
    /// </summary>
    public void HandleLoopReset(string reason)
    {
        loopCount++;
        currentTime = 1100f;
        hasExploredCarriages = false;
        hasReadNPC1Note = false;
        hasScissor = false;
        hasFlashlight = false;
        isSuitcaseUnattended = false;
        isSuitcaseUnlocked = false;
        hasEngineKey = false;
        isPowerCut = false;
        isConductorLured = false;
        isEngineDoorUnlocked = false;

        Debug.Log($"[GameProgression] Seluruh logic flags di-reset ke status awal 11:00. Alasan: {reason}");
        OnProgressionReset?.Invoke();
    }
    #endregion
}
