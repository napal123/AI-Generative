using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Sistem Buku Catatan Investigasi (Detective's Quest & Item Book).
/// Sesuai referensi visual Buku_Quest_Item.png:
/// - Halaman Kiri (Item): Menampilkan 9 slot (grid 3x3) barang & bukti yang telah ditemukan pemain,
///   lengkap dengan area deskripsi detail barang di bagian bawah.
/// - Halaman Kanan (Task): Menampilkan tepat 4 slot tugas aktif & tugas terkini.
///   Menggunakan sistem FIFO Sliding Window: task yang sudah lama selesai otomatis terbuang saat task baru masuk!
/// - Tombol tutup terintegrasi pada pita merah [X] di pojok kanan atas buku.
/// </summary>
[DisallowMultipleComponent]
public class DetectiveNotebookUI : MonoBehaviour
{
    public static DetectiveNotebookUI Instance { get; private set; }

    /// <summary>
    /// Menandakan apakah modal Buku Catatan sedang dibuka oleh pemain
    /// </summary>
    public static bool IsOpen => Instance != null && Instance.isNotebookOpen;

    [Header("Tombol Pintas (Hotkeys)")]
    [Tooltip("Tombol utama untuk membuka/menutup buku catatan")]
    [SerializeField] private KeyCode primaryToggleKey = KeyCode.Tab;
    [Tooltip("Tombol alternatif untuk membuka/menutup buku catatan")]
    [SerializeField] private KeyCode secondaryToggleKey = KeyCode.Q;

    [Header("Pengaturan Permainan")]
    [Tooltip("Jeda (pause) waktu permainan saat buku catatan sedang dibuka")]
    [SerializeField] private bool pauseGameWhileOpen = true;

    [Header("Aset Visual Buku & Ikon")]
    [Tooltip("Gambar latar belakang buku terbuka (Assets/Aset/Buku_Quest_Item.png)")]
    [SerializeField] private Sprite bookBackgroundSprite;
    [Tooltip("Ikon buku catatan di HUD (Assets/Aset/Icon_Notebook.png)")]
    [SerializeField] private Sprite notebookIcon;

    [Header("Ikon Barang Temuan")]
    [SerializeField] private Sprite newspaperIcon;
    [SerializeField] private Sprite routeCodeIcon;
    [SerializeField] private Sprite keyIcon;
    [SerializeField] private Sprite scissorIcon;
    [SerializeField] private Sprite flashlightIcon;

    [Header("Referensi UI (Otomatis Dibuat Prosedural Jika Kosong)")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private GameObject hudTargetRoot;
    [SerializeField] private TextMeshProUGUI hudTargetTitleText;
    [SerializeField] private TextMeshProUGUI hudTargetDescText;
    [SerializeField] private Image hudNotificationGlow;

    [SerializeField] private GameObject notebookModalRoot;
    [SerializeField] private RectTransform bookFrameRect;

    [Header("Status Investigasi (Cross-Loop Persistent Memory)")]
    [Tooltip("Catatan rahasia yang tetap diingat pemain meskipun waktu mengalami reset (Loop)")]
    [SerializeField] private bool knownExploredCarriages = false;
    [SerializeField] private bool knownNewspaperStory = false;
    [SerializeField] private bool knownToiletSchedule = false;
    [SerializeField] private bool knownSuitcaseCode = false;
    [SerializeField] private bool knownNeedsScissors = false;
    [SerializeField] private bool knownNeedsFlashlight = false;
    [SerializeField] private bool knownNeedsBlackout = false;

    // State Internal
    private bool isNotebookOpen = false;
    private int currentObjectiveIndex = 0;
    private Coroutine hudGlowCoroutine;
    private Coroutine bookOpenAnimCoroutine;

    // Komponen Halaman Kiri (9 Slot Item)
    private GameObject[] itemSlotObjects = new GameObject[9];
    private Image[] itemSlotIcons = new Image[9];
    private TextMeshProUGUI itemDetailTitleText;
    private TextMeshProUGUI itemDetailDescText;

    // Komponen Halaman Kanan (4 Slot Task)
    private GameObject[] taskRowObjects = new GameObject[4];
    private TextMeshProUGUI[] taskStatusIconTexts = new TextMeshProUGUI[4];
    private TextMeshProUGUI[] taskTitleTexts = new TextMeshProUGUI[4];
    private TextMeshProUGUI[] taskDescTexts = new TextMeshProUGUI[4];

    // Data Item yang ditemukan
    public struct DiscoveredItem
    {
        public string title;
        public string description;
        public Sprite icon;
    }

    // Definisi Langkah Misi Bertahap
    public struct MissionTask
    {
        public string Title;
        public string Hint;
        public string CompletedSummary;
        public string Carriage;
        public Func<bool> IsCompleted;
    }

    private MissionTask[] missionTasks;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        LoadAssetsIfNeeded();
        InitializeMissionDefinitions();
        EnsureUIBuilt();
    }

    private void Start()
    {
        // Hubungkan event dari GameProgressionManager
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnCarriagesExploredChanged += (e) => RefreshProgression();
            GameProgressionManager.Instance.OnNPC1NoteReadChanged += (r) => RefreshProgression();
            GameProgressionManager.Instance.OnScissorStateChanged += (c) => RefreshProgression();
            GameProgressionManager.Instance.OnFlashlightStateChanged += (f) => RefreshProgression();
            GameProgressionManager.Instance.OnEngineKeyStateChanged += (k) => RefreshProgression();
            GameProgressionManager.Instance.OnPowerCutStateChanged += (p) => RefreshProgression();
            GameProgressionManager.Instance.OnEngineDoorUnlockedChanged += (u) => RefreshProgression();
            GameProgressionManager.Instance.OnProgressionReset += HandleLoopReset;
            GameProgressionManager.Instance.OnTimeUpdated += HandleTimeTick;
        }

        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.OnLoopResetTriggered += (reason) => HandleLoopReset();
            NPC2Manager.Instance.OnSuitcaseUnlockedEvent += RefreshProgression;
            NPC2Manager.Instance.OnSuitcaseBecameUnattended += RefreshProgression;
            NPC2Manager.Instance.OnSuitcaseOwnerReturned += RefreshProgression;
        }

        RefreshProgression();
    }

    private void OnDestroy()
    {
        if (isNotebookOpen && pauseGameWhileOpen)
        {
            Time.timeScale = 1f;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        // Toggle Buku Catatan via keyboard
        if (Input.GetKeyDown(primaryToggleKey) || Input.GetKeyDown(secondaryToggleKey))
        {
            if (!isNotebookOpen && IsBlockingUIOpen()) return;
            ToggleNotebook();
        }
        else if (isNotebookOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseNotebook();
        }

        // Auto hide mini HUD saat cutscene atau popup terbuka
        if (hudTargetRoot != null)
        {
            bool shouldHideHUD = IsBlockingUIOpen() || isNotebookOpen;
            if (hudTargetRoot.activeSelf == shouldHideHUD)
            {
                hudTargetRoot.SetActive(!shouldHideHUD);
            }
        }
    }

    private bool IsBlockingUIOpen()
    {
        if (MainMenuUI.IsOpen) return true;
        if (OpeningCutsceneUI.IsPlaying) return true;
        if (NPCDialogueUI.IsOpen) return true;
        if (ItemPopupUI.IsOpen) return true;
        if (SuitcaseLockUI.IsOpen) return true;
        if (WireCutMinigameUI.IsOpen) return true;
        if (EngineLockMinigameUI.IsOpen) return true;
        if (GameEndingUI.IsOpen) return true;
        return false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureRuntimeInstance()
    {
        if (Instance == null)
        {
            DetectiveNotebookUI found = FindObjectOfType<DetectiveNotebookUI>();
            if (found == null)
            {
                GameObject go = new GameObject("[DetectiveNotebook_Manager]");
                found = go.AddComponent<DetectiveNotebookUI>();
            }
        }
    }

    private void LoadAssetsIfNeeded()
    {
#if UNITY_EDITOR
        if (notebookIcon == null)
            notebookIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Icon_Notebook.png");
        if (bookBackgroundSprite == null)
            bookBackgroundSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Buku_Quest_Item.png");
        if (newspaperIcon == null)
            newspaperIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Petunjuk 1.png");
        if (routeCodeIcon == null)
            routeCodeIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Nomor Rute.png");
        if (keyIcon == null)
            keyIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Key.png");
        if (scissorIcon == null)
            scissorIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Gunting.png");
        if (flashlightIcon == null)
            flashlightIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Senter.png");
#endif
    }

    /// <summary>
    /// Inisialisasi 9 target langkah investigasi bertahap
    /// </summary>
    private void InitializeMissionDefinitions()
    {
        missionTasks = new MissionTask[]
        {
            // Step 0: Eksplorasi Gerbong Kereta
            new MissionTask
            {
                Title = "Jelajahi dan Amati Seluruh Gerbong Kereta",
                Hint = "Amati denah gerbong dan siapa saja penumpang di dalam kereta.",
                CompletedSummary = "Menjelajahi gerbong dan memahami situasi kereta.",
                Carriage = "Seluruh Kereta",
                IsCompleted = () => (GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasExploredCarriages) || 
                                    (GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasReadNPC1Note) || 
                                    knownExploredCarriages
            },

            // Step 1: Koran Misterius
            new MissionTask
            {
                Title = "Cari Tahu Misteri Kereta Ini",
                Hint = "Cari koran harian di meja kantin atau ajak bicara kru kereta.",
                CompletedSummary = "Membaca koran 'Daily Newes' tentang kecelakaan misterius.",
                Carriage = "Gerbong 1 (Kantin)",
                IsCompleted = () => (GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasReadNPC1Note) || knownNewspaperStory
            },

            // Step 2: Selidiki Penumpang Gerbong 2
            new MissionTask
            {
                Title = "Selidiki Ibu-ibu Penjaga Koper",
                Hint = "Ajak bicara wanita yang menjaga koper di Gerbong 2.",
                CompletedSummary = "Pemilik koper gelisah mulas dan izin ke toilet.",
                Carriage = "Gerbong 2 (Penumpang)",
                IsCompleted = () => knownToiletSchedule || (NPC2Manager.Instance != null && NPC2Manager.Instance.isSuitcaseUnattended)
            },

            // Step 3: Buka Koper Kulit
            new MissionTask
            {
                Title = "Buka Koper Kulit Tanpa Ketahuan",
                Hint = "Koper digembok 3-angka. Cari petunjuk angka di poster rute saat pemilik ke toilet.",
                CompletedSummary = "Kombinasi gembok koper berhasil dibuka.",
                Carriage = "Gerbong 2 (Penumpang)",
                IsCompleted = () => (NPC2Manager.Instance != null && NPC2Manager.Instance.isSuitcaseUnlocked) ||
                                    (GameProgressionManager.Instance != null && GameProgressionManager.Instance.isSuitcaseUnlocked)
            },

            // Step 4: Ambil Kunci Masinis
            new MissionTask
            {
                Title = "Amankan Kunci Lokomotif dari Koper",
                Hint = "Ambil Kunci Masinis kuningan dari koper dan tutup kembali koper.",
                CompletedSummary = "Kunci Masinis 'CAB-3' berhasil diamankan.",
                Carriage = "Gerbong 2 (Penumpang)",
                IsCompleted = () => GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasEngineKey
            },

            // Step 5: Dapatkan Senter
            new MissionTask
            {
                Title = "Cari Sumber Penerangan (Senter)",
                Hint = "Tanyakan ke penumpang berkacamata di Gerbong 2.",
                CompletedSummary = "Meminjam Senter Logam dari penumpang kacamata.",
                Carriage = "Gerbong 2 (Penumpang)",
                IsCompleted = () => GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasFlashlight
            },

            // Step 6: Ambil Gunting Dapur
            new MissionTask
            {
                Title = "Ambil Perkakas Pemotong di Kantin",
                Hint = "Ambil gunting dapur tajam di meja kantin Gerbong 1.",
                CompletedSummary = "Mengamankan Gunting Dapur berbilah baja tajam.",
                Carriage = "Gerbong 1 (Kantin)",
                IsCompleted = () => GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasScissor
            },

            // Step 7: Padamkan Listrik
            new MissionTask
            {
                Title = "Padamkan Listrik di Gerbong Mekanik",
                Hint = "Gunakan gunting pada panel listrik untuk memancing kondektur pergi.",
                CompletedSummary = "Kabel panel diputus, kereta blackout, kondektur terpancing.",
                Carriage = "Gerbong Mekanik",
                IsCompleted = () => GameProgressionManager.Instance != null && GameProgressionManager.Instance.isPowerCut
            },

            // Step 8: Buka Pintu Masinis & Hentikan Kereta
            new MissionTask
            {
                Title = "Tembus Pintu Masinis & Tarik Rem Darurat",
                Hint = "Gunakan senter & kunci di pintu lokomotif, lalu tarik tuas rem darurat!",
                CompletedSummary = "Pintu lokomotif dibuka dan Rem Darurat ditarik!",
                Carriage = "Gerbong 3 (Lokomotif)",
                IsCompleted = () => GameProgressionManager.Instance != null && GameProgressionManager.Instance.isEngineDoorUnlocked
            }
        };
    }

    /// <summary>
    /// Memperbarui progres investigasi dan teks target aktif di HUD
    /// </summary>
    public void RefreshProgression()
    {
        if (missionTasks == null || missionTasks.Length == 0)
        {
            InitializeMissionDefinitions();
        }

        // Catat bukti cross-loop jika sudah pernah terjadi
        if (GameProgressionManager.Instance != null)
        {
            if (GameProgressionManager.Instance.hasExploredCarriages) knownExploredCarriages = true;
            if (GameProgressionManager.Instance.hasReadNPC1Note) knownNewspaperStory = true;
            if (GameProgressionManager.Instance.hasScissor) knownNeedsScissors = true;
            if (GameProgressionManager.Instance.hasFlashlight) knownNeedsFlashlight = true;
            if (GameProgressionManager.Instance.isSuitcaseUnlocked) knownSuitcaseCode = true;
            if (GameProgressionManager.Instance.isPowerCut) knownNeedsBlackout = true;
        }

        if (NPC2Manager.Instance != null)
        {
            if (NPC2Manager.Instance.isSuitcaseUnattended) knownToiletSchedule = true;
            if (NPC2Manager.Instance.isSuitcaseUnlocked)
            {
                knownToiletSchedule = true;
                knownSuitcaseCode = true;
            }
        }

        // Cari target aktif pertama yang belum selesai
        int oldIndex = currentObjectiveIndex;
        int activeIdx = missionTasks.Length - 1;
        for (int i = 0; i < missionTasks.Length; i++)
        {
            if (!missionTasks[i].IsCompleted())
            {
                activeIdx = i;
                break;
            }
        }

        currentObjectiveIndex = activeIdx;

        // Update Mini HUD di pojok kiri atas
        if (hudTargetTitleText != null)
        {
            hudTargetTitleText.text = "TARGET SEKARANG  [TAB]";
        }

        if (hudTargetDescText != null)
        {
            hudTargetDescText.text = GetContextualHint(currentObjectiveIndex);
        }

        if (activeIdx != oldIndex && gameObject.activeInHierarchy)
        {
            TriggerHUDGlow();
        }

        // Perbarui konten buku
        if (isNotebookOpen)
        {
            UpdateBookContent();
        }
    }

    private string GetContextualHint(int stepIndex)
    {
        if (stepIndex == 0)
            return "Jelajahi setiap gerbong kereta untuk memahami denah dan situasi penumpang.";

        if (stepIndex == 1)
            return "Ada yang ganjil... Periksa koran harian di atas meja kantin atau tanyakan ke kru kereta.";

        if (stepIndex == 2)
            return "Ajak bicara ibu penjaga koper di Gerbong 2 dan amati perilakunya.";

        if (stepIndex == 3)
        {
            bool isUnattended = NPC2Manager.Instance != null && NPC2Manager.Instance.isSuitcaseUnattended;
            if (!isUnattended)
            {
                if (knownToiletSchedule)
                {
                    int leaveH = NPC2Manager.Instance != null ? NPC2Manager.Instance.ToiletLeaveHour : 11;
                    int leaveM = NPC2Manager.Instance != null ? NPC2Manager.Instance.ToiletLeaveMinute : 15;
                    return $"Pemiliknya masih mengawasi koper. Tunggu saat dia pergi ke toilet (sekitar pukul {leaveH:00}:{leaveM:00})!";
                }
                return "Koper terkunci gembok 3-angka. Coba cari petunjuk angka di sekitar gerbong penumpang sambil menunggu pemiliknya lengah.";
            }
            else
            {
                if (knownSuitcaseCode)
                {
                    string activeCode = (NPC2Manager.Instance != null && !string.IsNullOrEmpty(NPC2Manager.Instance.SecretCode))
                        ? NPC2Manager.Instance.SecretCode
                        : "852";
                    return $"Pemiliknya sedang di toilet! Masukkan kode rahasia ({activeCode}) yang tercatat di bukumu sebelum dia kembali!";
                }
                return "Pemiliknya sedang ke toilet! Coba cari petunjuk angka di poster rute untuk membuka koper!";
            }
        }

        if (stepIndex == 4)
            return "Ambil Kunci Masinis dari koper yang sudah terbuka sebelum pemiliknya kembali!";

        if (stepIndex == 5)
            return "Tanyakan kepada para penumpang di Gerbong 2 untuk meminjam alat penerangan (Senter).";

        if (stepIndex == 6)
            return "Kondektur berjaga ketat! Ambil Gunting Dapur di meja kantin Gerbong 1 untuk memotong kabel listrik.";

        if (stepIndex == 7)
            return "Pergilah ke Gerbong Mekanik dan gunakan Gunting Dapur pada panel listrik untuk memadamkan daya!";

        if (stepIndex >= 0 && stepIndex < missionTasks.Length)
            return missionTasks[stepIndex].Hint;

        return "Semua rencana investigasi telah terselesaikan! Kereta telah aman.";
    }

    private void TriggerHUDGlow()
    {
        if (hudNotificationGlow == null) return;
        if (hudGlowCoroutine != null) StopCoroutine(hudGlowCoroutine);
        hudGlowCoroutine = StartCoroutine(AnimateHUDGlow());
    }

    private IEnumerator AnimateHUDGlow()
    {
        hudNotificationGlow.gameObject.SetActive(true);
        Color c = hudNotificationGlow.color;

        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime * 2f)
        {
            c.a = Mathf.PingPong(t * 3f, 0.8f);
            hudNotificationGlow.color = c;
            yield return null;
        }

        c.a = 0f;
        hudNotificationGlow.color = c;
        hudNotificationGlow.gameObject.SetActive(false);
    }

    private void HandleTimeTick(float time)
    {
        float startUnattended = NPC2Manager.Instance != null ? NPC2Manager.Instance.UnattendedStartTime : 1115f;
        float endUnattended = NPC2Manager.Instance != null ? NPC2Manager.Instance.UnattendedEndTime : 1127f;

        if (time >= startUnattended && time < endUnattended)
        {
            knownToiletSchedule = true;
        }

        RefreshProgression();
    }

    /// <summary>
    /// Melakukan reset total seluruh catatan bukti, target, dan buku investigasi ke kondisi awal (Langkah 0)
    /// </summary>
    [ContextMenu("🔄 Reset Total Seluruh Task & Buku")]
    public void ResetAllTasksAndNotebook()
    {
        knownExploredCarriages = false;
        knownNewspaperStory = false;
        knownToiletSchedule = false;
        knownSuitcaseCode = false;
        knownNeedsScissors = false;
        knownNeedsFlashlight = false;
        knownNeedsBlackout = false;
        currentObjectiveIndex = 0;

        if (isNotebookOpen)
        {
            CloseNotebook();
        }

        RefreshProgression();
        Debug.Log("[DetectiveNotebook] Reset TOTAL seluruh target & task berhasil dilakukan! Target kembali ke Langkah 0 (Eksplorasi Gerbong).");
    }

    private void HandleLoopReset()
    {
        Debug.Log("[DetectiveNotebook] Loop waktu berulang! Melakukan reset total seluruh target dan buku catatan detektif.");
        ResetAllTasksAndNotebook();
    }

    #region Modal Buka / Tutup Buku
    public void ToggleNotebook()
    {
        if (isNotebookOpen) CloseNotebook();
        else OpenNotebook();
    }

    public void OpenNotebook()
    {
        isNotebookOpen = true;

        if (notebookModalRoot != null)
        {
            notebookModalRoot.SetActive(true);
        }

        if (pauseGameWhileOpen)
        {
            Time.timeScale = 0f;
        }

        UpdateBookContent();

        if (bookFrameRect != null && gameObject.activeInHierarchy)
        {
            if (bookOpenAnimCoroutine != null) StopCoroutine(bookOpenAnimCoroutine);
            bookOpenAnimCoroutine = StartCoroutine(AnimateBookOpen());
        }
    }

    public void CloseNotebook()
    {
        isNotebookOpen = false;

        if (notebookModalRoot != null)
        {
            notebookModalRoot.SetActive(false);
        }

        if (pauseGameWhileOpen)
        {
            Time.timeScale = 1f;
        }
    }

    private IEnumerator AnimateBookOpen()
    {
        Vector3 targetScale = Vector3.one;
        bookFrameRect.localScale = new Vector3(0.85f, 0.85f, 1f);

        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime * 6f)
        {
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            bookFrameRect.localScale = Vector3.LerpUnclamped(new Vector3(0.85f, 0.85f, 1f), targetScale, ease);
            yield return null;
        }

        bookFrameRect.localScale = targetScale;
    }
    #endregion

    #region Konten Halaman Kiri (Item) & Halaman Kanan (Task)
    /// <summary>
    /// Memperbarui isi kedua halaman buku
    /// </summary>
    public void UpdateBookContent()
    {
        UpdateItemPageContent();
        UpdateTaskPageContent();
    }

    /// <summary>
    /// Halaman Kiri (Item): Mengisi 9 slot item dengan barang yang telah ditemukan
    /// </summary>
    private void UpdateItemPageContent()
    {
        List<DiscoveredItem> items = GetDiscoveredItems();

        for (int i = 0; i < 9; i++)
        {
            if (itemSlotObjects[i] == null) continue;

            if (i < items.Count)
            {
                var item = items[i];
                if (itemSlotIcons[i] != null)
                {
                    itemSlotIcons[i].enabled = true;
                    itemSlotIcons[i].sprite = item.icon;
                    itemSlotIcons[i].color = Color.white;
                }

                Button btn = itemSlotObjects[i].GetComponent<Button>();
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => DisplayItemDetail(item));
                }
            }
            else
            {
                // Slot kosong
                if (itemSlotIcons[i] != null)
                {
                    itemSlotIcons[i].enabled = false;
                }

                Button btn = itemSlotObjects[i].GetComponent<Button>();
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() =>
                    {
                        if (itemDetailTitleText != null) itemDetailTitleText.text = "Slot Item Kosong";
                        if (itemDetailDescText != null) itemDetailDescText.text = "Temukan petunjuk atau barang penting di gerbong kereta untuk mengisi slot ini.";
                    });
                }
            }
        }

        // Tampilkan item paling akhir sebagai preview default
        if (items.Count > 0)
        {
            DisplayItemDetail(items[items.Count - 1]);
        }
        else
        {
            if (itemDetailTitleText != null) itemDetailTitleText.text = "Belum Ada Item";
            if (itemDetailDescText != null) itemDetailDescText.text = "Jelajahi setiap gerbong kereta untuk menemukan barang bukti dan petunjuk penting.";
        }
    }

    private void DisplayItemDetail(DiscoveredItem item)
    {
        if (itemDetailTitleText != null)
        {
            itemDetailTitleText.text = $"<b>{item.title}</b>";
        }
        if (itemDetailDescText != null)
        {
            itemDetailDescText.text = item.description;
        }
    }

    /// <summary>
    /// Mengumpulkan seluruh barang / bukti yang sudah pernah ditemukan pemain
    /// </summary>
    private List<DiscoveredItem> GetDiscoveredItems()
    {
        List<DiscoveredItem> list = new List<DiscoveredItem>();

        // 1. Koran Daily Newes
        if ((GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasReadNPC1Note) || knownNewspaperStory)
        {
            list.Add(new DiscoveredItem
            {
                title = "Koran 'Daily Newes'",
                description = "Koran pagi ini tentang berita hilangnya kereta misterius beberapa tahun lalu.",
                icon = newspaperIcon
            });
        }

        // 2. Catatan Kode Rute Dinamis
        if (knownSuitcaseCode || (GameProgressionManager.Instance != null && GameProgressionManager.Instance.isSuitcaseUnlocked))
        {
            string activeCode = (NPC2Manager.Instance != null && !string.IsNullOrEmpty(NPC2Manager.Instance.SecretCode))
                ? NPC2Manager.Instance.SecretCode
                : "852";
            string dashedCode = activeCode.Length == 3
                ? $"{activeCode[0]}-{activeCode[1]}-{activeCode[2]}"
                : activeCode;

            list.Add(new DiscoveredItem
            {
                title = $"Kode Rute Kereta [{dashedCode}]",
                description = "Kombinasi 3-digit dari poster rute untuk membuka gembok koper Ibu-ibu.",
                icon = routeCodeIcon ?? newspaperIcon
            });
        }

        // 3. Kunci Masinis
        if ((GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasEngineKey) || (NPC2Manager.Instance != null && NPC2Manager.Instance.hasClue1))
        {
            list.Add(new DiscoveredItem
            {
                title = "Kunci Masinis [CAB-3]",
                description = "Kunci kuningan antik bertuliskan 'CAB-3' untuk membuka Ruang Kendali Masinis.",
                icon = keyIcon
            });
        }

        // 4. Senter Logam
        if ((GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasFlashlight) || knownNeedsFlashlight)
        {
            list.Add(new DiscoveredItem
            {
                title = "Senter Logam",
                description = "Senter genggam kuningan kuno pemberian penumpang kacamata di Gerbong 2.",
                icon = flashlightIcon
            });
        }

        // 5. Gunting Dapur
        if ((GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasScissor) || knownNeedsScissors)
        {
            list.Add(new DiscoveredItem
            {
                title = "Gunting Dapur Utilitas",
                description = "Gunting dapur berbilah baja tajam untuk memotong kabel di panel listrik gerbong mekanik.",
                icon = scissorIcon
            });
        }

        // 6. Sinkronkan dengan barang tambahan di InventoryUI jika ada
        if (InventoryUI.Instance != null && InventoryUI.Instance.ItemsList != null)
        {
            foreach (var invItem in InventoryUI.Instance.ItemsList)
            {
                bool alreadyExists = false;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].title == invItem.title) { alreadyExists = true; break; }
                }
                if (!alreadyExists)
                {
                    list.Add(new DiscoveredItem
                    {
                        title = invItem.title,
                        description = invItem.description,
                        icon = invItem.icon
                    });
                }
            }
        }

        return list;
    }

    /// <summary>
    /// Halaman Kanan (Task): Menampilkan tepat 4 slot tugas.
    /// FIFO SLIDING WINDOW: Task yang sudah lama selesai otomatis dibuang/dikeluarkan dari 4 slot!
    /// </summary>
    private void UpdateTaskPageContent()
    {
        if (missionTasks == null || missionTasks.Length == 0) return;

        bool allCompleted = (currentObjectiveIndex >= missionTasks.Length - 1 && 
                             missionTasks[missionTasks.Length - 1].IsCompleted());

        int activeIdx = currentObjectiveIndex;

        // ATURAN FIFO SLIDING WINDOW (MAKS 4 SLOT):
        // Jika activeIdx < 4: tampilkan dari 0 s/d activeIdx (slot sisanya disembunyikan)
        // Jika activeIdx >= 4: buang task paling lama! Tampilkan dari (activeIdx - 3) s/d activeIdx
        int startIdx = Mathf.Max(0, activeIdx - 3);

        for (int slot = 0; slot < 4; slot++)
        {
            if (taskRowObjects[slot] == null) continue;

            int taskIdx = startIdx + slot;

            if (taskIdx <= activeIdx && taskIdx < missionTasks.Length)
            {
                taskRowObjects[slot].SetActive(true);

                bool isDone = (taskIdx < activeIdx) || allCompleted;
                bool isCurrent = (taskIdx == activeIdx) && !allCompleted;

                if (isDone)
                {
                    // TASK SELESAI
                    if (taskStatusIconTexts[slot] != null)
                    {
                        taskStatusIconTexts[slot].text = "✓";
                        taskStatusIconTexts[slot].fontStyle = FontStyles.Bold;
                        taskStatusIconTexts[slot].color = new Color(0.08f, 0.40f, 0.12f, 1f);
                    }

                    if (taskTitleTexts[slot] != null)
                    {
                        taskTitleTexts[slot].text = $"<s>{taskIdx + 1}. {missionTasks[taskIdx].Title}</s>";
                        taskTitleTexts[slot].color = new Color(0.22f, 0.22f, 0.22f, 0.92f);
                    }

                    if (taskDescTexts[slot] != null)
                    {
                        string summary = !string.IsNullOrEmpty(missionTasks[taskIdx].CompletedSummary)
                            ? missionTasks[taskIdx].CompletedSummary
                            : "Tugas telah diselesaikan.";
                        taskDescTexts[slot].text = $"<s>{summary}</s>";
                        taskDescTexts[slot].color = new Color(0.26f, 0.26f, 0.26f, 0.88f);
                    }
                }
                else if (isCurrent)
                {
                    // TASK AKTIF SEKARANG
                    if (taskStatusIconTexts[slot] != null)
                    {
                        taskStatusIconTexts[slot].text = "▶";
                        taskStatusIconTexts[slot].fontStyle = FontStyles.Bold;
                        taskStatusIconTexts[slot].color = new Color(0.75f, 0.22f, 0.02f, 1f);
                    }

                    if (taskTitleTexts[slot] != null)
                    {
                        taskTitleTexts[slot].text = $"<b>TARGET {taskIdx + 1}:</b> {missionTasks[taskIdx].Title}";
                        taskTitleTexts[slot].color = new Color(0.05f, 0.05f, 0.05f, 1f);
                    }

                    if (taskDescTexts[slot] != null)
                    {
                        taskDescTexts[slot].text = GetContextualHint(taskIdx);
                        taskDescTexts[slot].color = new Color(0.06f, 0.06f, 0.06f, 1f);
                    }
                }
            }
            else
            {
                // Slot tidak terpakai: disembunyikan agar pelat kosong dari artwork terlihat rapi
                taskRowObjects[slot].SetActive(false);
            }
        }
    }
    #endregion

    #region Prosedural UI Builder (Sesuai Visual Buku_Quest_Item.png)
    public void EnsureUIBuilt()
    {
        if (canvas == null)
        {
            canvas = FindObjectOfType<Canvas>();
        }

        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas_System");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
        }

        TMP_FontAsset fontAsset = Resources.Load<TMP_FontAsset>("Fonts/Poppins-Bold SDF");
#if UNITY_EDITOR
        if (fontAsset == null)
        {
            fontAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/Poppins/Poppins-Bold SDF.asset")
                        ?? UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        }
#endif

        // 1. Bangun Mini HUD Target Misi di Pojok Kiri Atas
        if (hudTargetRoot == null)
        {
            BuildMiniHUD(fontAsset);
        }

        // 2. Bangun Modal Buku Catatan Sesuai Desain Baru
        BuildOrRefreshNotebookModal(fontAsset);
    }

    private void BuildMiniHUD(TMP_FontAsset font)
    {
        GameObject hudObj = new GameObject("HUD_TargetMission", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        hudObj.transform.SetParent(canvas.transform, false);
        hudTargetRoot = hudObj;

        RectTransform rt = hudObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(24f, -24f);
        rt.sizeDelta = new Vector2(400f, 82f);

        Image bg = hudObj.GetComponent<Image>();
        bg.color = new Color(0.08f, 0.10f, 0.14f, 0.88f);

        Button btn = hudObj.GetComponent<Button>();
        btn.onClick.AddListener(ToggleNotebook);

        // Gold Left Accent Border
        GameObject leftBorder = new GameObject("Gold_Bar", typeof(RectTransform), typeof(Image));
        leftBorder.transform.SetParent(hudObj.transform, false);
        RectTransform lbRT = leftBorder.GetComponent<RectTransform>();
        lbRT.anchorMin = new Vector2(0f, 0f);
        lbRT.anchorMax = new Vector2(0f, 1f);
        lbRT.pivot = new Vector2(0f, 0.5f);
        lbRT.anchoredPosition = Vector2.zero;
        lbRT.sizeDelta = new Vector2(5f, 0f);
        leftBorder.GetComponent<Image>().color = new Color(0.92f, 0.75f, 0.28f, 1f);

        // Icon Buku
        GameObject iconObj = new GameObject("Icon_Book", typeof(RectTransform), typeof(Image));
        iconObj.transform.SetParent(hudObj.transform, false);
        RectTransform iconRT = iconObj.GetComponent<RectTransform>();
        iconRT.anchorMin = new Vector2(0f, 0.5f);
        iconRT.anchorMax = new Vector2(0f, 0.5f);
        iconRT.pivot = new Vector2(0.5f, 0.5f);
        iconRT.anchoredPosition = new Vector2(30f, 0f);
        iconRT.sizeDelta = new Vector2(40f, 40f);
        Image iconImg = iconObj.GetComponent<Image>();
        if (notebookIcon != null) iconImg.sprite = notebookIcon;
        iconImg.color = Color.white;

        // Header Title Text
        GameObject titleObj = new GameObject("Text_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleObj.transform.SetParent(hudObj.transform, false);
        RectTransform titleRT = titleObj.GetComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0f, 1f);
        titleRT.anchorMax = new Vector2(1f, 1f);
        titleRT.pivot = new Vector2(0f, 1f);
        titleRT.anchoredPosition = new Vector2(58f, -10f);
        titleRT.sizeDelta = new Vector2(-68f, 22f);

        hudTargetTitleText = titleObj.GetComponent<TextMeshProUGUI>();
        if (font != null) hudTargetTitleText.font = font;
        hudTargetTitleText.fontSize = 12f;
        hudTargetTitleText.fontStyle = FontStyles.Bold;
        hudTargetTitleText.color = new Color(0.92f, 0.75f, 0.28f, 1f);
        hudTargetTitleText.text = "TARGET SEKARANG  [TAB]";

        // Desc Hint Text
        GameObject descObj = new GameObject("Text_Desc", typeof(RectTransform), typeof(TextMeshProUGUI));
        descObj.transform.SetParent(hudObj.transform, false);
        RectTransform descRT = descObj.GetComponent<RectTransform>();
        descRT.anchorMin = new Vector2(0f, 0f);
        descRT.anchorMax = new Vector2(1f, 1f);
        descRT.pivot = new Vector2(0f, 0f);
        descRT.anchoredPosition = new Vector2(58f, 8f);
        descRT.sizeDelta = new Vector2(-68f, -38f);

        hudTargetDescText = descObj.GetComponent<TextMeshProUGUI>();
        if (font != null) hudTargetDescText.font = font;
        hudTargetDescText.fontSize = 12f;
        hudTargetDescText.color = new Color(0.92f, 0.94f, 0.96f, 0.95f);
        hudTargetDescText.enableWordWrapping = true;
        hudTargetDescText.overflowMode = TextOverflowModes.Ellipsis;
        hudTargetDescText.text = "Jelajahi seluruh gerbong kereta untuk memahami denah dan situasi penumpang.";

        // Notification Glow overlay
        GameObject glowObj = new GameObject("Glow_Overlay", typeof(RectTransform), typeof(Image));
        glowObj.transform.SetParent(hudObj.transform, false);
        RectTransform glowRT = glowObj.GetComponent<RectTransform>();
        glowRT.anchorMin = Vector2.zero;
        glowRT.anchorMax = Vector2.one;
        glowRT.sizeDelta = Vector2.zero;
        hudNotificationGlow = glowObj.GetComponent<Image>();
        hudNotificationGlow.color = new Color(1f, 0.85f, 0.3f, 0f);
        glowObj.SetActive(false);
    }

    private void BuildOrRefreshNotebookModal(TMP_FontAsset font)
    {
        // 1. Root Modal
        if (notebookModalRoot == null)
        {
            GameObject modalObj = new GameObject("Modal_DetectiveNotebook", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            modalObj.transform.SetParent(canvas.transform, false);
            notebookModalRoot = modalObj;

            RectTransform modalRT = modalObj.GetComponent<RectTransform>();
            modalRT.anchorMin = Vector2.zero;
            modalRT.anchorMax = Vector2.one;
            modalRT.sizeDelta = Vector2.zero;

            Image modalDim = modalObj.GetComponent<Image>();
            modalDim.color = new Color(0.04f, 0.05f, 0.08f, 0.82f); // Dark Dimmed Backdrop

            // Klik backdrop luar juga bisa menutup buku
            Button backdropBtn = modalObj.GetComponent<Button>();
            backdropBtn.onClick.AddListener(CloseNotebook);
        }

        // Hapus Book_Frame lama jika masih berformat lama
        Transform existingBF = notebookModalRoot.transform.Find("Book_Frame");
        if (existingBF != null)
        {
            if (existingBF.Find("ItemSlots_Container") == null)
            {
#if UNITY_EDITOR
                DestroyImmediate(existingBF.gameObject);
#else
                Destroy(existingBF.gameObject);
#endif
                existingBF = null;
            }
        }

        if (existingBF != null)
        {
            bookFrameRect = existingBF.GetComponent<RectTransform>();
            CacheSlotReferences(existingBF);
            return;
        }

        // 2. Book Frame Baru menggunakan Buku_Quest_Item.png
        GameObject bookFrame = new GameObject("Book_Frame", typeof(RectTransform), typeof(Image));
        bookFrame.transform.SetParent(notebookModalRoot.transform, false);
        bookFrameRect = bookFrame.GetComponent<RectTransform>();
        bookFrameRect.anchorMin = new Vector2(0.5f, 0.5f);
        bookFrameRect.anchorMax = new Vector2(0.5f, 0.5f);
        bookFrameRect.pivot = new Vector2(0.5f, 0.5f);
        bookFrameRect.sizeDelta = new Vector2(1024f, 765f);

        Image bfImg = bookFrame.GetComponent<Image>();
        if (bookBackgroundSprite != null)
        {
            bfImg.sprite = bookBackgroundSprite;
            bfImg.color = Color.white;
        }
        else
        {
            bfImg.color = new Color(0.95f, 0.92f, 0.84f, 1f);
        }

        // 3. Halaman Kiri: 9 Item Slots (3x3 Grid)
        GameObject itemSlotsContainer = new GameObject("ItemSlots_Container", typeof(RectTransform));
        itemSlotsContainer.transform.SetParent(bookFrame.transform, false);
        RectTransform iscRT = itemSlotsContainer.GetComponent<RectTransform>();
        iscRT.anchorMin = new Vector2(0.5f, 0.5f);
        iscRT.anchorMax = new Vector2(0.5f, 0.5f);
        iscRT.pivot = new Vector2(0.5f, 0.5f);
        iscRT.anchoredPosition = Vector2.zero;
        iscRT.sizeDelta = new Vector2(1024f, 765f);

        float[] colX = new float[] { -314.5f, -204.5f, -94.5f };
        float[] rowY = new float[] { 132.5f, 22.5f, -87.5f };

        for (int r = 0; r < 3; r++)
        {
            for (int c = 0; c < 3; c++)
            {
                int index = (r * 3) + c;
                GameObject slotObj = new GameObject($"ItemSlot_{index}", typeof(RectTransform), typeof(Image), typeof(Button));
                slotObj.transform.SetParent(itemSlotsContainer.transform, false);
                itemSlotObjects[index] = slotObj;

                RectTransform slotRT = slotObj.GetComponent<RectTransform>();
                slotRT.anchorMin = new Vector2(0.5f, 0.5f);
                slotRT.anchorMax = new Vector2(0.5f, 0.5f);
                slotRT.pivot = new Vector2(0.5f, 0.5f);
                slotRT.anchoredPosition = new Vector2(colX[c], rowY[r]);
                slotRT.sizeDelta = new Vector2(72f, 72f);

                Image slotBg = slotObj.GetComponent<Image>();
                slotBg.color = new Color(1f, 1f, 1f, 0.005f); // Transparan agar frame ukiran bawaan terlihat

                Button slotBtn = slotObj.GetComponent<Button>();
                ColorBlock cb = slotBtn.colors;
                cb.normalColor = Color.clear;
                cb.highlightedColor = new Color(1f, 0.92f, 0.65f, 0.22f);
                cb.pressedColor = new Color(0.9f, 0.75f, 0.4f, 0.35f);
                cb.selectedColor = new Color(1f, 0.92f, 0.65f, 0.15f);
                slotBtn.colors = cb;

                // Icon Gambar Item
                GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(slotObj.transform, false);
                RectTransform iconRT = iconObj.GetComponent<RectTransform>();
                iconRT.anchorMin = new Vector2(0.5f, 0.5f);
                iconRT.anchorMax = new Vector2(0.5f, 0.5f);
                iconRT.pivot = new Vector2(0.5f, 0.5f);
                iconRT.anchoredPosition = Vector2.zero;
                iconRT.sizeDelta = new Vector2(54f, 54f);

                itemSlotIcons[index] = iconObj.GetComponent<Image>();
                itemSlotIcons[index].enabled = false;
                itemSlotIcons[index].preserveAspect = true;
            }
        }

        // Area Detail Item di Bawah Grid Kiri
        GameObject detailBox = new GameObject("ItemDetail_Box", typeof(RectTransform));
        detailBox.transform.SetParent(bookFrame.transform, false);
        RectTransform dbRT = detailBox.GetComponent<RectTransform>();
        dbRT.anchorMin = new Vector2(0.5f, 0.5f);
        dbRT.anchorMax = new Vector2(0.5f, 0.5f);
        dbRT.pivot = new Vector2(0.5f, 0.5f);
        dbRT.anchoredPosition = new Vector2(-204.5f, -195f);
        dbRT.sizeDelta = new Vector2(310f, 90f);

        GameObject titleDetailObj = new GameObject("Text_ItemTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleDetailObj.transform.SetParent(detailBox.transform, false);
        RectTransform tdbRT = titleDetailObj.GetComponent<RectTransform>();
        tdbRT.anchorMin = new Vector2(0f, 1f);
        tdbRT.anchorMax = new Vector2(1f, 1f);
        tdbRT.pivot = new Vector2(0f, 1f);
        tdbRT.anchoredPosition = new Vector2(0f, 0f);
        tdbRT.sizeDelta = new Vector2(0f, 24f);

        itemDetailTitleText = titleDetailObj.GetComponent<TextMeshProUGUI>();
        if (font != null) itemDetailTitleText.font = font;
        itemDetailTitleText.fontSize = 14f;
        itemDetailTitleText.fontStyle = FontStyles.Bold;
        itemDetailTitleText.color = new Color(0.05f, 0.05f, 0.05f, 1f);
        itemDetailTitleText.text = "Item & Bukti Temuan";

        GameObject descDetailObj = new GameObject("Text_ItemDesc", typeof(RectTransform), typeof(TextMeshProUGUI));
        descDetailObj.transform.SetParent(detailBox.transform, false);
        RectTransform ddbRT = descDetailObj.GetComponent<RectTransform>();
        ddbRT.anchorMin = new Vector2(0f, 0f);
        ddbRT.anchorMax = new Vector2(1f, 1f);
        ddbRT.pivot = new Vector2(0f, 1f);
        ddbRT.anchoredPosition = new Vector2(0f, 0f);
        ddbRT.sizeDelta = new Vector2(0f, -26f);

        itemDetailDescText = descDetailObj.GetComponent<TextMeshProUGUI>();
        if (font != null) itemDetailDescText.font = font;
        itemDetailDescText.fontSize = 11f;
        itemDetailDescText.color = new Color(0.06f, 0.06f, 0.06f, 1f);
        itemDetailDescText.enableWordWrapping = true;
        itemDetailDescText.text = "Klik salah satu item di atas untuk membaca deskripsi dan fungsinya.";

        // 4. Halaman Kanan: 4 Task Rows (Sliding Window FIFO)
        GameObject taskContainer = new GameObject("TaskRows_Container", typeof(RectTransform));
        taskContainer.transform.SetParent(bookFrame.transform, false);
        RectTransform tcRT = taskContainer.GetComponent<RectTransform>();
        tcRT.anchorMin = new Vector2(0.5f, 0.5f);
        tcRT.anchorMax = new Vector2(0.5f, 0.5f);
        tcRT.pivot = new Vector2(0.5f, 0.5f);
        tcRT.anchoredPosition = Vector2.zero;
        tcRT.sizeDelta = new Vector2(1024f, 765f);

        float[] taskRowY = new float[] { 132.5f, 27.5f, -77.5f, -182.5f };

        for (int i = 0; i < 4; i++)
        {
            GameObject rowObj = new GameObject($"TaskRow_{i}", typeof(RectTransform));
            rowObj.transform.SetParent(taskContainer.transform, false);
            taskRowObjects[i] = rowObj;

            RectTransform rowRT = rowObj.GetComponent<RectTransform>();
            rowRT.anchorMin = new Vector2(0.5f, 0.5f);
            rowRT.anchorMax = new Vector2(0.5f, 0.5f);
            rowRT.pivot = new Vector2(0.5f, 0.5f);
            rowRT.anchoredPosition = new Vector2(0f, taskRowY[i]);
            rowRT.sizeDelta = new Vector2(340f, 75f);

            // Kotak Status di Kiri (✓ atau ▶)
            GameObject statusBox = new GameObject("Box_Status", typeof(RectTransform));
            statusBox.transform.SetParent(rowObj.transform, false);
            RectTransform sbRT = statusBox.GetComponent<RectTransform>();
            sbRT.anchorMin = new Vector2(0.5f, 0.5f);
            sbRT.anchorMax = new Vector2(0.5f, 0.5f);
            sbRT.pivot = new Vector2(0.5f, 0.5f);
            sbRT.anchoredPosition = new Vector2(78f, 0f);
            sbRT.sizeDelta = new Vector2(52f, 52f);

            GameObject statusIconObj = new GameObject("Text_StatusIcon", typeof(RectTransform), typeof(TextMeshProUGUI));
            statusIconObj.transform.SetParent(statusBox.transform, false);
            RectTransform siRT = statusIconObj.GetComponent<RectTransform>();
            siRT.anchorMin = Vector2.zero;
            siRT.anchorMax = Vector2.one;
            siRT.sizeDelta = Vector2.zero;

            taskStatusIconTexts[i] = statusIconObj.GetComponent<TextMeshProUGUI>();
            if (font != null) taskStatusIconTexts[i].font = font;
            taskStatusIconTexts[i].fontSize = 26f;
            taskStatusIconTexts[i].fontStyle = FontStyles.Bold;
            taskStatusIconTexts[i].alignment = TextAlignmentOptions.Center;
            taskStatusIconTexts[i].text = "✓";

            // Pelat Teks Task di Kanan
            GameObject textPlate = new GameObject("Plate_Text", typeof(RectTransform));
            textPlate.transform.SetParent(rowObj.transform, false);
            RectTransform tpRT = textPlate.GetComponent<RectTransform>();
            tpRT.anchorMin = new Vector2(0.5f, 0.5f);
            tpRT.anchorMax = new Vector2(0.5f, 0.5f);
            tpRT.pivot = new Vector2(0.5f, 0.5f);
            tpRT.anchoredPosition = new Vector2(242f, 0f);
            tpRT.sizeDelta = new Vector2(236f, 68f);

            // Judul Task
            GameObject titleObj = new GameObject("Text_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(textPlate.transform, false);
            RectTransform trtRT = titleObj.GetComponent<RectTransform>();
            trtRT.anchorMin = new Vector2(0f, 1f);
            trtRT.anchorMax = new Vector2(1f, 1f);
            trtRT.pivot = new Vector2(0f, 1f);
            trtRT.anchoredPosition = new Vector2(8f, -6f);
            trtRT.sizeDelta = new Vector2(-16f, 20f);

            taskTitleTexts[i] = titleObj.GetComponent<TextMeshProUGUI>();
            if (font != null) taskTitleTexts[i].font = font;
            taskTitleTexts[i].fontSize = 11.5f;
            taskTitleTexts[i].fontStyle = FontStyles.Bold;
            taskTitleTexts[i].color = new Color(0.05f, 0.05f, 0.05f, 1f);
            taskTitleTexts[i].text = "Target Tugas";

            // Deskripsi / Petunjuk Task
            GameObject descObj = new GameObject("Text_Desc", typeof(RectTransform), typeof(TextMeshProUGUI));
            descObj.transform.SetParent(textPlate.transform, false);
            RectTransform drtRT = descObj.GetComponent<RectTransform>();
            drtRT.anchorMin = new Vector2(0f, 0f);
            drtRT.anchorMax = new Vector2(1f, 1f);
            drtRT.pivot = new Vector2(0f, 1f);
            drtRT.anchoredPosition = new Vector2(8f, -27f);
            drtRT.sizeDelta = new Vector2(-16f, -31f);

            taskDescTexts[i] = descObj.GetComponent<TextMeshProUGUI>();
            if (font != null) taskDescTexts[i].font = font;
            taskDescTexts[i].fontSize = 10f;
            taskDescTexts[i].color = new Color(0.06f, 0.06f, 0.06f, 1f);
            taskDescTexts[i].enableWordWrapping = true;
            taskDescTexts[i].overflowMode = TextOverflowModes.Ellipsis;
            taskDescTexts[i].text = "Petunjuk misi investigasi";
        }

        // 5. Tombol Tutup Pita Merah [X] di Pojok Kanan Atas
        GameObject closeBtnObj = new GameObject("Button_CloseRibbon", typeof(RectTransform), typeof(Image), typeof(Button));
        closeBtnObj.transform.SetParent(bookFrame.transform, false);
        RectTransform closeRT = closeBtnObj.GetComponent<RectTransform>();
        closeRT.anchorMin = new Vector2(0.5f, 0.5f);
        closeRT.anchorMax = new Vector2(0.5f, 0.5f);
        closeRT.pivot = new Vector2(0.5f, 0.5f);
        closeRT.anchoredPosition = new Vector2(353f, 272.5f);
        closeRT.sizeDelta = new Vector2(50f, 60f);

        Image closeImg = closeBtnObj.GetComponent<Image>();
        closeImg.color = new Color(1f, 1f, 1f, 0.005f); // Transparan agar pita merah 'X' bawaan gambar terlihat

        Button closeBtn = closeBtnObj.GetComponent<Button>();
        closeBtn.onClick.AddListener(CloseNotebook);

        // Pastikan modal awal tertutup
        notebookModalRoot.SetActive(false);
    }

    private void CacheSlotReferences(Transform bf)
    {
        Transform isc = bf.Find("ItemSlots_Container");
        if (isc != null)
        {
            for (int i = 0; i < 9; i++)
            {
                Transform slot = isc.Find($"ItemSlot_{i}");
                if (slot != null)
                {
                    itemSlotObjects[i] = slot.gameObject;
                    itemSlotIcons[i] = slot.Find("Icon")?.GetComponent<Image>();
                }
            }
        }

        Transform db = bf.Find("ItemDetail_Box");
        if (db != null)
        {
            itemDetailTitleText = db.Find("Text_ItemTitle")?.GetComponent<TextMeshProUGUI>();
            itemDetailDescText = db.Find("Text_ItemDesc")?.GetComponent<TextMeshProUGUI>();
        }

        Transform trc = bf.Find("TaskRows_Container");
        if (trc != null)
        {
            for (int i = 0; i < 4; i++)
            {
                Transform row = trc.Find($"TaskRow_{i}");
                if (row != null)
                {
                    taskRowObjects[i] = row.gameObject;
                    taskStatusIconTexts[i] = row.Find("Box_Status/Text_StatusIcon")?.GetComponent<TextMeshProUGUI>();
                    taskTitleTexts[i] = row.Find("Plate_Text/Text_Title")?.GetComponent<TextMeshProUGUI>();
                    taskDescTexts[i] = row.Find("Plate_Text/Text_Desc")?.GetComponent<TextMeshProUGUI>();
                }
            }
        }

        Transform closeBtn = bf.Find("Button_CloseRibbon");
        if (closeBtn != null)
        {
            Button btn = closeBtn.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(CloseNotebook);
            }
        }
    }
    #endregion
}
