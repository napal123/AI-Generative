using UnityEngine;
using TMPro;

/// <summary>
/// Komponen untuk Objek Koper Gembok 3-Digit (Suitcase_Object) di Gerbong 2.
/// Memproses logika interaksi koper bertahap:
/// 1. Dijaga (11:00 - 11:20): Pemain ditolak.
/// 2. Tanpa Pengawasan (11:20 - 11:28): Pemain membuka UI Gembok 3-Digit.
/// 3. Terbuka: Pemain mengambil Petunjuk 1 (Item_Clue1).
/// 4. Tutup Koper: Pemain menutup koper agar aman saat evaluasi jam 11:28.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class SuitcaseObject : MonoBehaviour
{
    [Header("Visual Koper (Sprite)")]
    [Tooltip("Sprite saat koper tertutup / terkunci")]
    [SerializeField] private Sprite closedSprite;
    [Tooltip("Sprite saat koper terbuka")]
    [SerializeField] private Sprite openSprite;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Barang Petunjuk 2 (Item_Clue2 dari Koper: Kunci Masinis)")]
    [Tooltip("Nama petunjuk yang akan masuk ke inventaris")]
    [SerializeField] private string clueName = "Kunci Masinis & Catatan Rahasia";

    [TextArea(3, 6)]
    [Tooltip("Deskripsi petunjuk")]
    [SerializeField] private string clueDescription = 
        "Kunci kuningan antik berukir 'CAB-3' untuk membuka Ruang Kendali Masinis di ujung depan kereta, beserta secarik catatan rahasia.\n\n" +
        "⚠️ PENTING: Jangan lupa TUTUP kembali koper ini sebelum pukul 11:27 agar tidak dicurigai!";

    [Tooltip("Gambar/Ikon petunjuk (default: Assets/Aset/Key.png)")]
    [SerializeField] private Sprite clueIcon;

    [Header("Referensi Pop-up UI (Opsional)")]
    [Tooltip("Panel pop-up khusus untuk koper ini (misal Popup_Petunjuk2_Koper). Jika kosong, mencari ItemPopupUI di Scene")]
    [SerializeField] private ItemPopupUI customPopupUI;

    [Header("Interaksi")]
    [Tooltip("Tombol interaksi")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private GameObject interactionPrompt;
    [SerializeField] private TextMeshPro promptTMP;

    private bool isPlayerNearby = false;

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        if (interactionPrompt != null)
        {
            if (promptTMP == null) promptTMP = interactionPrompt.GetComponentInChildren<TextMeshPro>();
            interactionPrompt.SetActive(false);
        }

        // Buat visual placeholder koper jika belum ada sprite
        EnsureSuitcaseVisual();
        EnsureClueIcon();
    }

    private void Start()
    {
        // Dengarkan event dari NPC2Manager jika ada
        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.OnSuitcaseUnlockedEvent += HandleSuitcaseUnlocked;
            NPC2Manager.Instance.OnSuitcaseBecameUnattended += UpdatePromptText;
            NPC2Manager.Instance.OnSuitcaseOwnerReturned += UpdatePromptText;
            NPC2Manager.Instance.OnLoopResetTriggered += HandleLoopReset;
        }

        UpdateVisualState();
    }

    private void OnDestroy()
    {
        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.OnSuitcaseUnlockedEvent -= HandleSuitcaseUnlocked;
            NPC2Manager.Instance.OnSuitcaseBecameUnattended -= UpdatePromptText;
            NPC2Manager.Instance.OnSuitcaseOwnerReturned -= UpdatePromptText;
            NPC2Manager.Instance.OnLoopResetTriggered -= HandleLoopReset;
        }
    }

    private void Update()
    {
        if (!isPlayerNearby) return;

        // Cegah interaksi jika pop-up dialog lain atau UI gembok sedang aktif
        if (ItemPopupUI.IsOpen || SuitcaseLockUI.IsOpen || NPCDialogueUI.IsOpen) return;

        UpdatePromptText();

        if (Input.GetKeyDown(interactKey))
        {
            InteractWithSuitcase();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isPlayerNearby = true;
            UpdatePromptText();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isPlayerNearby = false;
            if (interactionPrompt != null) interactionPrompt.SetActive(false);
        }
    }

    /// <summary>
    /// Memperbarui teks petunjuk tombol sesuai kondisi saat ini
    /// </summary>
    private void UpdatePromptText()
    {
        NPC2Manager mgr = NPC2Manager.Instance;
        if (mgr == null)
        {
            if (promptTMP != null) promptTMP.text = "[E] Periksa Koper";
            if (isPlayerNearby && interactionPrompt != null) interactionPrompt.SetActive(true);
            return;
        }

        // SOLUSI PROMPT TUMPANG TINDIH:
        // Saat jam 11:00 - 11:20 (NPC 2 sedang duduk menjaga), sembunyikan prompt koper
        // sehingga hanya ada 1 prompt yang muncul: "[E] Bicara" dari NPC 2!
        if (!mgr.isSuitcaseUnattended && !mgr.isSuitcaseUnlocked && !mgr.isNPC2Solved)
        {
            if (interactionPrompt != null && interactionPrompt.activeSelf)
            {
                interactionPrompt.SetActive(false);
            }
            return;
        }

        // Tampilkan prompt koper saat koper ditinggalkan ke toilet atau sudah bisa diakses
        if (isPlayerNearby && interactionPrompt != null && !interactionPrompt.activeSelf)
        {
            interactionPrompt.SetActive(true);
        }

        if (promptTMP == null) return;

        if (mgr.isNPC2Solved)
        {
            promptTMP.text = "[E] Koper Aman";
        }
        else if (mgr.isSuitcaseUnattended && !mgr.isSuitcaseUnlocked)
        {
            // 11:20 - 11:28: Tanpa pengawasan
            if (!mgr.hasNewspaperClue)
            {
                promptTMP.text = "[E] Koper Terkunci Rapat";
            }
            else
            {
                promptTMP.text = "[E] Buka Gembok Koper";
            }
        }
        else if (mgr.isSuitcaseUnlocked && !mgr.hasClue1)
        {
            // Sudah terbuka tapi clue belum diambil
            promptTMP.text = "[E] Ambil Petunjuk 2";
        }
        else if (mgr.hasClue1 && !mgr.isSuitcaseClosed)
        {
            // Clue sudah diambil tapi koper masih terbuka
            promptTMP.text = "[E] Tutup Kembali Koper";
        }
        else
        {
            promptTMP.text = "[E] Koper Tertutup Rapi";
        }
    }

    /// <summary>
    /// Logika aksi saat pemain menekan tombol E pada koper
    /// </summary>
    public void InteractWithSuitcase()
    {
        NPC2Manager mgr = NPC2Manager.Instance;

        // KASUS 1: Puzzle sudah selesai
        if (mgr != null && mgr.isNPC2Solved)
        {
            ShowInfoPopup("Koper Tertutup Rapi", "Koper sudah terkunci aman. Petunjuk 2 sudah kamu kantongi.");
            return;
        }

        // KASUS 2: Koper sedang dijaga (11:00 - 11:20) -> Alihkan langsung ke dialog NPC 2
        if (mgr != null && !mgr.isSuitcaseUnattended && !mgr.isSuitcaseUnlocked)
        {
            NPC2Character npc = FindObjectOfType<NPC2Character>();
            if (npc != null)
            {
                npc.TalkToNPC();
            }
            else
            {
                ShowInfoPopup("Koper Sedang Dijaga!", 
                    "Koper kulit cokelat ini dijaga ketat oleh Ibu-ibu penumpang di samping meja.\n\n" +
                    "\"Jangan sembarangan sentuh koper saya ya, Mas! Nanti saya laporkan ke Kondektur!\"\n\n" +
                    "💡 Petunjuk: Tunggu saat Ibu-ibu ini meninggalkan kursinya.");
            }
            return;
        }

        // KASUS 3: Koper tanpa pengawasan (11:20 - 11:28) dan gembok masih terkunci
        if (mgr != null && mgr.isSuitcaseUnattended && !mgr.isSuitcaseUnlocked)
        {
            // SYARAT BERURUTAN: Pemain harus mengambil koran dari NPC 1 terlebih dahulu!
            if (!mgr.hasNewspaperClue)
            {
                ShowInfoPopup("Koper Terkunci Rapat!", 
                    "Koper ini terkunci dengan mekanisme gembok 3-digit yang rumit.\n\n" +
                    "Kamu belum memiliki petunjuk mengenai apa yang sedang terjadi di kereta ini. " +
                    "Cobalah cari petunjuk terlebih dahulu di gerbong awal (ambil Koran yang ditinggalkan Pelayan Kereta di Gerbong 1)!");
                return;
            }

            OpenLockPuzzle();
            return;
        }

        // KASUS 4: Gembok sudah terbuka, ambil Petunjuk 1!
        if (mgr != null && mgr.isSuitcaseUnlocked && !mgr.hasClue1)
        {
            CollectClue();
            return;
        }

        // KASUS 5: Petunjuk sudah diambil, tapi koper masih terbuka -> Tutup kembali koper!
        if (mgr != null && mgr.hasClue1 && !mgr.isSuitcaseClosed)
        {
            CloseSuitcase();
            return;
        }

        // KASUS 6: Koper sudah tertutup rapi
        if (mgr != null && mgr.isSuitcaseClosed)
        {
            string returnTimeStr = $"{mgr.ToiletReturnHour:00}:{mgr.ToiletReturnMinute:00}";
            ShowInfoPopup("Koper Tertutup Rapi", $"Koper sudah ditutup kembali. Sekarang aman dan tidak akan dicurigai saat jam {returnTimeStr}.");
        }
    }

    /// <summary>
    /// Membuka UI Pop-Up Gembok 3-Digit
    /// </summary>
    private void OpenLockPuzzle()
    {
        SuitcaseLockUI lockUI = SuitcaseLockUI.Instance ?? FindObjectOfType<SuitcaseLockUI>(true);
        if (lockUI != null)
        {
            lockUI.OpenLockUI(OnLockUnlockedSuccess);
        }
        else
        {
            Debug.LogWarning("[Suitcase] SuitcaseLockUI tidak ditemukan!");
        }
    }

    private void OnLockUnlockedSuccess()
    {
        UpdateVisualState();
        UpdatePromptText();

        // Otomatis buka dialog pengambilan petunjuk
        Invoke(nameof(CollectClue), 0.8f);
    }

    /// <summary>
    /// Mengambil Kunci Masinis & Catatan Rahasia dan menyimpannya ke Inventaris
    /// </summary>
    public void CollectClue()
    {
        EnsureClueIcon();

        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.CollectClue1();
        }

        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.SetEngineKeyCollected(true);
        }

        // Masukkan ke inventaris pemain (Tas di pojok kiri bawah)
        InventoryUI inv = InventoryUI.Instance ?? FindObjectOfType<InventoryUI>(true);
        if (inv != null)
        {
            inv.AddItem(clueName, clueDescription, clueIcon);
        }

        // Tampilkan pop-up item secara modular melalui 1 UI terpusat
        ItemPopupUI.Show(clueName, clueDescription, clueIcon);

        UpdatePromptText();
    }

    /// <summary>
    /// Menutup kembali koper agar tidak memicu fail state saat jam 11:28
    /// </summary>
    public void CloseSuitcase()
    {
        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.SetSuitcaseClosed(true);
        }

        UpdateVisualState();
        UpdatePromptText();

        string returnTimeStr = NPC2Manager.Instance != null 
            ? $"{NPC2Manager.Instance.ToiletReturnHour:00}:{NPC2Manager.Instance.ToiletReturnMinute:00}" 
            : "11:27";

        ItemPopupUI.Show("Koper Berhasil Ditutup", 
            "KLIK! Koper berhasil ditutup kembali dengan rapi.\n\n" +
            $"Kini Ibu-ibu penumpang tidak akan mencurigai kopernya saat kembali pada pukul {returnTimeStr}.");
    }

    private void HandleSuitcaseUnlocked()
    {
        UpdateVisualState();
        UpdatePromptText();
    }

    /// <summary>
    /// Mengembalikan status koper ke kondisi awal (terkunci rapat) saat loop reset
    /// </summary>
    public void ResetSuitcaseState()
    {
        SuitcaseLockUI.Instance?.CloseLockUI();
        isPlayerNearby = false;
        if (interactionPrompt != null) interactionPrompt.SetActive(false);

        if (spriteRenderer != null && closedSprite != null)
        {
            spriteRenderer.sprite = closedSprite;
        }

        UpdateVisualState();
        UpdatePromptText();
    }

    private void HandleLoopReset(string reason)
    {
        ResetSuitcaseState();
    }

    private void UpdateVisualState()
    {
        if (spriteRenderer == null) return;

        bool isUnlocked = (NPC2Manager.Instance != null && NPC2Manager.Instance.isSuitcaseUnlocked);
        bool isClosed = (NPC2Manager.Instance == null || NPC2Manager.Instance.isSuitcaseClosed);

        if (isUnlocked && !isClosed && openSprite != null)
        {
            spriteRenderer.sprite = openSprite;
        }
        else if (closedSprite != null)
        {
            spriteRenderer.sprite = closedSprite;
        }
    }

    private void EnsureSuitcaseVisual()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && spriteRenderer.sprite == null)
        {
            // Buat tekstur koper kulit cokelat klasik
            Texture2D tex = new Texture2D(48, 36);
            Color leather = new Color(0.48f, 0.28f, 0.16f, 1f); // Cokelat kulit
            Color handle = new Color(0.85f, 0.70f, 0.25f, 1f);  // Handle emas/kuningan
            Color edge = new Color(0.28f, 0.16f, 0.08f, 1f);

            for (int x = 0; x < 48; x++)
            {
                for (int y = 0; y < 36; y++)
                {
                    bool isEdge = (x < 2 || x >= 46 || y < 2 || y >= 34);
                    bool isHandle = (y >= 30 && x >= 18 && x <= 30);
                    bool isLock = (y >= 16 && y <= 20 && (x == 14 || x == 34));

                    if (isHandle || isLock) tex.SetPixel(x, y, handle);
                    else if (isEdge) tex.SetPixel(x, y, edge);
                    else tex.SetPixel(x, y, leather);
                }
            }
            tex.Apply();
            closedSprite = Sprite.Create(tex, new Rect(0, 0, 48, 36), new Vector2(0.5f, 0.5f), 30f);
            spriteRenderer.sprite = closedSprite;
            spriteRenderer.sortingOrder = 4;
        }
    }

    private void EnsureClueIcon()
    {
#if UNITY_EDITOR
        if (clueIcon == null)
        {
            clueIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Key.png");
        }
#endif
    }

    private void ShowInfoPopup(string title, string desc)
    {
        ItemPopupUI.Show(title, desc, null);
    }

    private bool IsPlayer(Collider2D col)
    {
        return col.CompareTag("Player") || 
               col.GetComponent<PlayerController2D>() != null || 
               col.GetComponentInParent<PlayerController2D>() != null;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.9f, 0.6f, 0.2f, 0.8f);
        Gizmos.DrawWireCube(transform.position, new Vector3(1.2f, 0.9f, 0.1f));
    }
}
