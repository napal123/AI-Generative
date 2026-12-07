using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// Komponen Karakter untuk NPC 2 (Ibu-ibu Penumpang Koper) di Gerbong 2.
/// Mengatur visual, pergerakan, dialog interaksi, serta rutinitas toilet:
/// - 11:00 - 11:20: Duduk di kursi menjaga koper. Bisa diajak bicara [E].
/// - 11:20 - 11:28: Berdiri dan pergi ke toilet gerbong (Koper tanpa pengawasan).
/// - 11:28: Kembali dari toilet ke meja, memeriksa koper (Evaluasi Win / Fail).
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class NPC2Character : MonoBehaviour
{
    public enum NPC2State
    {
        SittingGuarding,     // 11:00 - 11:20: Duduk menjaga koper di samping meja
        WalkingToToilet,     // 11:20: Berjalan ke toilet
        InToilet,            // 11:20 - 11:28: Di dalam toilet (koper kosong)
        WalkingBack,         // 11:28: Berjalan kembali dari toilet ke meja
        InspectingSuitcase,   // 11:28: Memeriksa koper (Cek apakah terbuka / tertutup)
        SolvedSitting        // Setelah puzzle sukses selesai
    }

    [Header("State Saat Ini")]
    [SerializeField] private NPC2State currentState = NPC2State.SittingGuarding;

    [Header("Waypoint Posisi")]
    [Tooltip("Titik duduk NPC 2 di samping meja koper")]
    [SerializeField] private Transform seatPoint;
    [Tooltip("Titik pintu toilet di ujung Gerbong 2")]
    [SerializeField] private Transform toiletPoint;

    [Tooltip("Koordinat alternatif kursi jika seatPoint kosong")]
    [SerializeField] private Vector2 fallbackSeatPos = new Vector2(59.5f, -1.35f);
    [Tooltip("Koordinat alternatif toilet jika toiletPoint kosong")]
    [SerializeField] private Vector2 fallbackToiletPos = new Vector2(65.5f, -1.35f);

    [Header("Kecepatan & Pergerakan")]
    [SerializeField] private float walkSpeed = 1.6f;
    [SerializeField] private float fixedZPosition = -0.4f;
    [SerializeField] private int orderInLayer = 5;

    [Header("Visual & Sprite NPC 2 (Di Dunia Game)")]
    [SerializeField] private Animator animator;
    [Tooltip("Sprite NPC 2 duduk normal (Mask group (4).png)")]
    [SerializeField] private Sprite sittingSprite;
    [Tooltip("Sprite NPC 2 alternatif (Mask group (5).png)")]
    [SerializeField] private Sprite altSittingSprite;
    [Tooltip("Sprite saat berdiri/berjalan (opsional)")]
    [SerializeField] private Sprite standingSprite;

    [Header("Identitas & Avatar Dialog (Homescapes Style)")]
    [Tooltip("Nama karakter yang muncul di badge nama kotak dialog")]
    [SerializeField] private string characterName = "Ibu-ibu Penumpang";

    [Tooltip("Foto/Avatar portrait khusus untuk UI Dialog (misal close-up wajah). Jika kosong, otomatis memakai sittingSprite")]
    [SerializeField] private Sprite dialoguePortrait;

    [Tooltip("Foto/Avatar saat perut sakit / gelisah sebelum ke toilet (opsional)")]
    [SerializeField] private Sprite stomachAchePortrait;

    [Tooltip("Foto/Avatar saat panik koper kecurian (opsional)")]
    [SerializeField] private Sprite panicStolenPortrait;

    [Tooltip("Gambar di dalam awan pikiran saat bicara normal (misal gambar koper)")]
    [SerializeField] private Sprite thoughtBubbleIcon;

    [Header("Isi Dialog NPC 2 (Dapat Diedit Manual di Inspector)")]
    [TextArea(2, 4)]
    [Tooltip("Dialog pertama saat menjaga koper")]
    [SerializeField] private string[] normalDialogue = new string[]
    {
        "Eh—iya, ada apa ya, Mas? Maaf, kursi di sebelah sini sudah ada barang saya.",
        "...Ah, koper ini? Bukan apa-apa kok, cuma barang titipan keluarga. Tolong jangan terlalu dekat ya, saya kurang nyaman."
    };

    [TextArea(2, 4)]
    [Tooltip("Dialog kedua jika pemain kembali mengajak bicara sebelum dia ke toilet")]
    [SerializeField] private string[] secondVisitDialogue = new string[]
    {
        "Lho, Mas balik lagi? Saya kan sudah bilang tadi, tidak ada apa-apa di sini.",
        "(Merapatkan koper ke kakinya sambil melirik cemas) Memangnya ada perlu apa sampai terus memperhatikan barang orang?"
    };

    [TextArea(2, 4)]
    [Tooltip("Dialog saat mendekati waktu ke toilet (5 menit sebelum ke toilet)")]
    [SerializeField] private string[] stomachAcheDialogue = new string[]
    {
        "Aduh... maaf Mas, perut saya dari tadi melilit tidak karuan gara-gara makan pedas sebelum naik...",
        "(Menghela napas gelisah sambil memeriksa gembok kopernya) Rasanya tidak tahan lagi... saya harus sebentar ke toilet belakang, walau rasanya berat meninggalkan koper ini."
    };

    [TextArea(2, 4)]
    [Tooltip("Dialog saat mendapati koper terbuka (Gagal)")]
    [SerializeField] private string[] panicStolenDialogue = new string[]
    {
        "ASTAGA!! KENAPA KOPER SAYA TERBUKA?!",
        "KONDEKTUR!! ADA YANG MEMBONGKAR BARANG SAYA DI GERBONG 2!!"
    };

    [TextArea(2, 4)]
    [Tooltip("Dialog saat kembali dari toilet & koper aman")]
    [SerializeField] private string[] safeReturnDialogue = new string[]
    {
        "(Mengembuskan napas lega sambil meraba gembok koper) Syukurlah... masih terkunci rapat, posisinya juga tidak bergeser.",
        "Perjalanan malam ini terasa ganjil sekali, Mas. Sebaiknya kita tidak usah terlalu mencampuri urusan masing-masing ya."
    };

    [TextArea(2, 4)]
    [Tooltip("Dialog setelah puzzle selesai terpecahkan")]
    [SerializeField] private string[] solvedDialogue = new string[]
    {
        "Saya cuma ingin kereta ini segera sampai tujuan... itu saja. Tolong jangan tanya-tanya soal koper itu lagi."
    };

    [Header("Batas Kesabaran Bertanya (Maks 3 Kali)")]
    [Tooltip("Maksimal berapa kali pemain boleh bertanya sebelum NPC 2 curiga dan marah")]
    [SerializeField] private int maxTalkAttempts = 3;

    [TextArea(2, 4)]
    [Tooltip("Dialog peringatan saat pemain bertanya ke-3 kalinya (Peringatan sebelum lapor)")]
    [SerializeField] private string[] warningDialogue = new string[]
    {
        "Mas... jujur saja, kamu sebenarnya mau apa sih dari tadi bolak-balik ke kursi ini?!",
        "Ini barang pribadi saya, tidak ada urusannya dengan kamu!",
        "Sekali lagi kamu berdiri dekat-dekat sini sambil tanya macam-macam, saya panggil Kondektur sekarang juga!"
    };

    [TextArea(2, 4)]
    [Tooltip("Dialog kemarahan saat pemain bertanya lebih dari 3 kali -> Berteriak & Lapor Kondektur")]
    [SerializeField] private string[] angryDialogue = new string[]
    {
        "Sudah keterlaluan kamu! Dari tadi mengincar koper saya terus ya?!",
        "Jangan harap kamu bisa mengambil apa pun dari dalam sini!!",
        "KONDEKTUR!! TOLONG KE GERBONG 2! ADA PENUMPANG MENCURIGAKAN DI SINI!!"
    };

    [TextArea(2, 4)]
    [Tooltip("Dialog saat pemain tertangkap basah sedang membuka koper saat NPC 2 kembali dari toilet")]
    [SerializeField] private string[] caughtOpeningDialogue = new string[]
    {
        "PENCURIII!! KAMU SEDANG MEMBUKA KOPER SAYA!!",
        "TANGKAP DIA!! DIA MAU MEMBOBOL KOPER SAYA!!",
        "KONDEKTUR!! TOLONG TANGKAP PENCURI INI SEKARANG JUGA!!"
    };

    [Header("Interaksi Dialog Pemain")]
    [SerializeField] private KeyCode talkKey = KeyCode.E;
    [SerializeField] private GameObject interactionPrompt;
    [SerializeField] private TextMeshPro promptTMP;

    private SpriteRenderer spriteRenderer;
    private bool isPlayerNearby = false;
    private bool hasTriggeredToiletRoutine = false;
    private bool hasTriggeredReturnRoutine = false;
    private Coroutine movementCoroutine;
    private int talkCount = 0;
    private bool hasSpokenSafeReturn = false;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = orderInLayer;
        }

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        if (interactionPrompt != null)
        {
            if (promptTMP == null) promptTMP = interactionPrompt.GetComponentInChildren<TextMeshPro>();
            interactionPrompt.SetActive(false);
        }

        // Sinkronisasi teks dialog lama yang tersimpan di Scene agar memakai versi dialog natural terbaru
        if (normalDialogue != null && normalDialogue.Length > 0 && normalDialogue[0].Contains("Koper kulit di bawah meja ini milik saya"))
        {
            normalDialogue = new string[]
            {
                "Eh—iya, ada apa ya, Mas? Maaf, kursi di sebelah sini sudah ada barang saya.",
                "...Ah, koper ini? Bukan apa-apa kok, cuma barang titipan keluarga. Tolong jangan terlalu dekat ya, saya kurang nyaman."
            };
        }
        if (stomachAcheDialogue != null && stomachAcheDialogue.Length > 1 && (stomachAcheDialogue[1].Contains("sebentar lagi saya harus izin") || stomachAcheDialogue[1].Contains("sekitar jam 11:15")))
        {
            stomachAcheDialogue = new string[]
            {
                "Aduh... maaf Mas, perut saya dari tadi melilit tidak karuan gara-gara makan pedas sebelum naik...",
                "(Menghela napas gelisah sambil memeriksa gembok kopernya) Rasanya tidak tahan lagi... saya harus sebentar ke toilet belakang, walau rasanya berat meninggalkan koper ini."
            };
        }
        if (warningDialogue != null && warningDialogue.Length > 0 && warningDialogue[0].Contains("bolak-balik nanya saya terus"))
        {
            warningDialogue = new string[]
            {
                "Mas... jujur saja, kamu sebenarnya mau apa sih dari tadi bolak-balik ke kursi ini?!",
                "Ini barang pribadi saya, tidak ada urusannya dengan kamu!",
                "Sekali lagi kamu berdiri dekat-dekat sini sambil tanya macam-macam, saya panggil Kondektur sekarang juga!"
            };
        }
        if (safeReturnDialogue != null && safeReturnDialogue.Length > 0 && safeReturnDialogue[0].Contains("Huft... segarnya"))
        {
            safeReturnDialogue = new string[]
            {
                "(Mengembuskan napas lega sambil meraba gembok koper) Syukurlah... masih terkunci rapat, posisinya juga tidak bergeser.",
                "Perjalanan malam ini terasa ganjil sekali, Mas. Sebaiknya kita tidak usah terlalu mencampuri urusan masing-masing ya."
            };
        }

        // Muat sprite visual Ibu-ibu jika belum diset
        EnsureNPCSprites();
    }

    private void Start()
    {
        // Dengarkan event dari NPC2Manager
        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.OnLoopResetTriggered += HandleLoopReset;
            NPC2Manager.Instance.OnNPC2PuzzleSolved += HandlePuzzleSolved;
        }

        ResetToSittingPosition();
    }

    private void OnDestroy()
    {
        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.OnLoopResetTriggered -= HandleLoopReset;
            NPC2Manager.Instance.OnNPC2PuzzleSolved -= HandlePuzzleSolved;
        }
    }

    private void Update()
    {
        CheckScheduleRoutines();

        if (!isPlayerNearby) return;

        // Cegah dialog jika pop-up lain sedang aktif
        if (ItemPopupUI.IsOpen || SuitcaseLockUI.IsOpen || NPCDialogueUI.IsOpen) return;

        if (Input.GetKeyDown(talkKey))
        {
            TalkToNPC();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isPlayerNearby = true;
            UpdatePrompt();
            if (interactionPrompt != null && CanInteract())
            {
                interactionPrompt.SetActive(true);
            }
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

    private bool CanInteract()
    {
        // Hanya bisa diajak bicara saat duduk (tidak sedang di dalam toilet)
        return currentState == NPC2State.SittingGuarding || currentState == NPC2State.SolvedSitting;
    }

    private void UpdatePrompt()
    {
        if (promptTMP == null) return;
        promptTMP.text = "[E] Bicara";
    }

    /// <summary>
    /// Memeriksa jadwal waktu dari NPC2Manager untuk memicu jalan ke toilet dan kembali
    /// </summary>
    private void CheckScheduleRoutines()
    {
        NPC2Manager mgr = NPC2Manager.Instance;
        if (mgr == null) return;
        if (mgr.IsResettingLoop) return;

        // Jika sudah selesai puzzle dan sudah duduk tenang di kursinya, tidak perlu cek jadwal lagi
        if (currentState == NPC2State.SolvedSitting) return;

        float time = mgr.currentTime;
        float startTime = mgr.UnattendedStartTime;
        float endTime = mgr.UnattendedEndTime;

        // Waktu mulai pergi ke Toilet (default 11:20)
        if (time >= startTime && time < endTime && !hasTriggeredToiletRoutine && currentState == NPC2State.SittingGuarding)
        {
            hasTriggeredToiletRoutine = true;
            if (movementCoroutine != null) StopCoroutine(movementCoroutine);
            movementCoroutine = StartCoroutine(GoToToiletRoutine());
        }

        // Waktu kembali dari Toilet (default 11:28)
        if (time >= endTime && !hasTriggeredReturnRoutine && (currentState == NPC2State.InToilet || currentState == NPC2State.WalkingToToilet))
        {
            hasTriggeredReturnRoutine = true;
            if (movementCoroutine != null) StopCoroutine(movementCoroutine);
            movementCoroutine = StartCoroutine(ReturnFromToiletRoutine());
        }
    }

    /// <summary>
    /// Rutinitas 11:20: NPC 2 berdiri, pamit ke toilet, berjalan ke pintu toilet, lalu masuk
    /// </summary>
    private IEnumerator GoToToiletRoutine()
    {
        currentState = NPC2State.WalkingToToilet;
        if (interactionPrompt != null) interactionPrompt.SetActive(false);

        NPC2Manager mgr = NPC2Manager.Instance;
        string leaveTimeStr = mgr != null ? $"{mgr.ToiletLeaveHour:00}:{mgr.ToiletLeaveMinute:00}" : "11:15";
        Debug.Log($"[NPC2Character] Pukul {leaveTimeStr}: NPC 2 bergegas pergi ke toilet...");

        // Efek visual berdiri
        SetVisualStanding();
        yield return new WaitForSeconds(0.6f);

        // Berjalan menuju pintu toilet
        Vector3 targetToilet = GetToiletPosition();
        FaceDirection(targetToilet.x - transform.position.x);
        SetVisualWalking();

        while (Vector2.Distance(transform.position, targetToilet) > 0.08f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetToilet, walkSpeed * Time.deltaTime);
            yield return null;
        }

        transform.position = targetToilet;
        currentState = NPC2State.InToilet;
        SetVisualStanding();

        // Sembunyikan karakter saat masuk ke dalam toilet
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        Debug.Log("[NPC2Character] NPC 2 telah masuk ke dalam toilet. Koper sekarang kosong tanpa pengawasan!");
    }

    /// <summary>
    /// Rutinitas saat NPC 2 keluar dari toilet, berjalan kembali ke meja, dan memeriksa koper
    /// </summary>
    private IEnumerator ReturnFromToiletRoutine()
    {
        currentState = NPC2State.WalkingBack;

        // Munculkan kembali karakter di depan toilet
        transform.position = GetToiletPosition();
        if (spriteRenderer != null) spriteRenderer.enabled = true;
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = true;

        NPC2Manager mgr = NPC2Manager.Instance;
        string returnTimeStr = mgr != null ? $"{mgr.ToiletReturnHour:00}:{mgr.ToiletReturnMinute:00}" : "11:27";
        Debug.Log($"[NPC2Character] Pukul {returnTimeStr}: NPC 2 keluar dari toilet dan berjalan kembali ke meja...");

        // Berjalan kembali menuju kursi meja
        Vector3 targetSeat = GetSeatPosition();
        FaceDirection(targetSeat.x - transform.position.x);
        SetVisualWalking();

        while (Vector2.Distance(transform.position, targetSeat) > 0.08f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetSeat, walkSpeed * Time.deltaTime);
            yield return null;
        }

        transform.position = targetSeat;
        currentState = NPC2State.InspectingSuitcase;

        // Hadap ke arah koper untuk memeriksa
        SetFacing(false); // Hadap kiri ke arah koper/meja
        SetVisualStanding();
        yield return new WaitForSeconds(0.8f);

        // EVALUASI KONDISI KOPER
        EvaluateSuitcaseInspection();
    }

    /// <summary>
    /// NPC 2 memeriksa kondisi koper setelah kembali dari toilet
    /// </summary>
    private void EvaluateSuitcaseInspection()
    {
        NPC2Manager mgr = NPC2Manager.Instance;
        if (mgr == null) return;

        bool isUnlocked = mgr.isSuitcaseUnlocked;
        bool isClosed = mgr.isSuitcaseClosed;
        bool hasClue = mgr.hasClue1;
        bool isLockUIOpen = SuitcaseLockUI.IsOpen;

        // KASUS GAGAL: Tertangkap basah sedang membuka koper atau koper ditinggalkan terbuka!
        if (isLockUIOpen || (isUnlocked && !isClosed))
        {
            // Tutup UI gembok jika sedang terbuka di layar pemain
            SuitcaseLockUI.Instance?.CloseLockUI();

            Debug.LogWarning("[NPC2Character] NPC 2 melihat koper terbuka / pemain membuka koper! Berteriak memanggil Kondektur!");
            Sprite portrait = panicStolenPortrait ?? altSittingSprite ?? dialoguePortrait ?? sittingSprite;

            string[] linesToUse = isLockUIOpen ? caughtOpeningDialogue : panicStolenDialogue;

            NPCDialogueUI.Show(characterName, linesToUse, portrait, null, () =>
            {
                mgr.TriggerFail("Tertangkap basah membuka koper saat NPC 2 kembali dari toilet!");
            });
        }
        // KASUS BERHASIL: Petunjuk sudah diambil DAN koper ditutup rapi
        else if (hasClue && isClosed)
        {
            Debug.Log("[NPC2Character] NPC 2 melihat kopernya tertutup aman. Duduk tenang tanpa memunculkan dialog otomatis.");
            currentState = NPC2State.SolvedSitting;
            SetVisualSitting();
            mgr.TriggerSuccess();

            // Dialog TIDAK otomatis muncul. Pemain dapat menekan [E] untuk bicara secara manual.
            if (isPlayerNearby && interactionPrompt != null)
            {
                UpdatePrompt();
                interactionPrompt.SetActive(true);
            }
        }
        // KASUS NETRAL: Belum sempat dibuka atau pemain kehabisan waktu
        else
        {
            Debug.Log("[NPC2Character] Waktu habis, koper masih terkunci. NPC 2 kembali duduk menjaga koper.");
            currentState = NPC2State.SittingGuarding;
            SetVisualSitting();

            if (isPlayerNearby && interactionPrompt != null)
            {
                UpdatePrompt();
                interactionPrompt.SetActive(true);
            }
        }
    }

    /// <summary>
    /// Dialog interaktif saat pemain menekan [E] pada NPC 2
    /// </summary>
    public void TalkToNPC()
    {
        NPC2Manager mgr = NPC2Manager.Instance;
        float time = mgr != null ? mgr.currentTime : 1100f;
        float leaveTime = mgr != null ? mgr.UnattendedStartTime : 1120f;

        // 1. Jika puzzle sudah selesai, dia ramah dan tenang
        if (currentState == NPC2State.SolvedSitting || (mgr != null && mgr.isNPC2Solved))
        {
            Sprite portrait = dialoguePortrait ?? sittingSprite;
            if (!hasSpokenSafeReturn && safeReturnDialogue != null && safeReturnDialogue.Length > 0)
            {
                hasSpokenSafeReturn = true;
                NPCDialogueUI.Show(characterName, safeReturnDialogue, portrait);
            }
            else
            {
                NPCDialogueUI.Show(characterName, solvedDialogue, portrait);
            }
            return;
        }

        // 2. Tambah hitungan berapa kali pemain bertanya
        talkCount++;
        Debug.Log($"[NPC2Character] Pemain berbicara ke NPC 2 (Pertanyaan ke-{talkCount}x)");

        // 3. JIKA DITANYA LEBIH DARI 3 KALI (> 3x): MARAH & LAPOR KONDEKTUR (GAME OVER / RESET)
        if (talkCount > maxTalkAttempts)
        {
            Sprite portrait = panicStolenPortrait ?? altSittingSprite ?? dialoguePortrait ?? sittingSprite;
            NPCDialogueUI.Show(characterName, angryDialogue, portrait, null, () =>
            {
                mgr?.TriggerFail("Ibu-ibu curiga dan berteriak memanggil Kondektur karena Anda terlalu sering bertanya!");
            });
            return;
        }

        // 4. JIKA PERTANYAAN KE-3: Beri peringatan tegas sebelum marah
        if (talkCount == maxTalkAttempts)
        {
            Sprite portrait = altSittingSprite ?? panicStolenPortrait ?? dialoguePortrait ?? sittingSprite;
            NPCDialogueUI.Show(characterName, warningDialogue, portrait);
            return;
        }

        // 5. JIKA JAM 11:15 - 11:20: Fase Sakit Perut Menjelang ke Toilet
        if (time >= (leaveTime - 5f) && time < leaveTime)
        {
            Sprite portrait = stomachAchePortrait ?? altSittingSprite ?? dialoguePortrait ?? sittingSprite;
            NPCDialogueUI.Show(characterName, stomachAcheDialogue, portrait);
        }
        else
        {
            // JAM NORMAL (sebelum fase sakit perut): Gunakan dialog berbeda pada kunjungan ke-1 vs ke-2 agar terasa natural
            Sprite thought = thoughtBubbleIcon;
#if UNITY_EDITOR
            if (thought == null)
            {
                thought = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Koper.png");
            }
#endif
            Sprite portrait = (talkCount >= 2 && altSittingSprite != null) ? altSittingSprite : (dialoguePortrait ?? sittingSprite);
            string[] lines = (talkCount >= 2 && secondVisitDialogue != null && secondVisitDialogue.Length > 0)
                ? secondVisitDialogue
                : normalDialogue;
            NPCDialogueUI.Show(characterName, lines, portrait, thought);
        }
    }

    private void HandleLoopReset(string reason)
    {
        StopAllCoroutines();
        movementCoroutine = null;
        talkCount = 0; // Reset counter pertanyaan agar pemain mendapat 3 kesempatan lagi di loop baru
        hasTriggeredToiletRoutine = false;
        hasTriggeredReturnRoutine = false;
        hasSpokenSafeReturn = false;
        ResetToSittingPosition();
    }

    private void HandlePuzzleSolved()
    {
        if (currentState == NPC2State.InspectingSuitcase || currentState == NPC2State.SittingGuarding)
        {
            currentState = NPC2State.SolvedSitting;
            SetVisualSitting();
        }
    }

    public void ResetToSittingPosition()
    {
        if (movementCoroutine != null)
        {
            StopCoroutine(movementCoroutine);
            movementCoroutine = null;
        }

        transform.position = GetSeatPosition();
        if (spriteRenderer != null) spriteRenderer.enabled = true;
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = true;

        currentState = NPC2State.SittingGuarding;
        SetFacing(false); // Hadap kiri ke arah meja
        SetVisualSitting();
    }

    private Vector3 GetSeatPosition()
    {
        Vector2 pos = (seatPoint != null) ? (Vector2)seatPoint.position : fallbackSeatPos;
        return new Vector3(pos.x, pos.y, fixedZPosition);
    }

    private Vector3 GetToiletPosition()
    {
        Vector2 pos = (toiletPoint != null) ? (Vector2)toiletPoint.position : fallbackToiletPos;
        return new Vector3(pos.x, pos.y, fixedZPosition);
    }

    private void SetVisualSitting()
    {
        if (animator != null)
        {
            animator.SetInteger("State", 0);
            animator.SetBool("IsWalking", false);
        }
        else if (spriteRenderer != null && sittingSprite != null)
        {
            spriteRenderer.sprite = sittingSprite;
        }
    }

    private void SetVisualStanding()
    {
        if (animator != null)
        {
            animator.SetInteger("State", 1);
            animator.SetBool("IsWalking", false);
        }
        else if (spriteRenderer != null)
        {
            if (standingSprite != null) spriteRenderer.sprite = standingSprite;
            else if (sittingSprite != null) spriteRenderer.sprite = sittingSprite;
        }
    }

    private void SetVisualWalking()
    {
        if (animator != null)
        {
            animator.SetInteger("State", 2);
            animator.SetBool("IsWalking", true);
        }
        else
        {
            SetVisualStanding();
        }
    }

    public void SetFacing(bool faceRight)
    {
        Vector3 cur = transform.localScale;
        float mag = Mathf.Abs(cur.x);
        if (mag < 0.01f) mag = 0.85f;
        float targetX = faceRight ? mag : -mag;
        transform.localScale = new Vector3(targetX, cur.y, cur.z);
    }

    private void FaceDirection(float dirX)
    {
        if (Mathf.Abs(dirX) > 0.01f)
        {
            SetFacing(dirX > 0f);
        }
    }

    private void EnsureNPCSprites()
    {
#if UNITY_EDITOR
        if (sittingSprite == null)
        {
            sittingSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Anim/NPC Ibu Ibu/Mask group (4).png");
        }
        if (altSittingSprite == null)
        {
            altSittingSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Anim/NPC Ibu Ibu/Mask group (5).png");
        }
        if (standingSprite == null)
        {
            standingSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Anim/NPC Ibu Ibu/NPC2_Berdiri.png");
        }
#endif
        if (spriteRenderer != null && sittingSprite != null)
        {
            spriteRenderer.sprite = sittingSprite;
        }
    }

    private bool IsPlayer(Collider2D col)
    {
        return col.CompareTag("Player") || col.GetComponent<PlayerController2D>() != null;
    }

    private void OnDrawGizmos()
    {
        Vector2 seat = (seatPoint != null) ? (Vector2)seatPoint.position : fallbackSeatPos;
        Vector2 toilet = (toiletPoint != null) ? (Vector2)toiletPoint.position : fallbackToiletPos;

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(seat, new Vector3(0.6f, 1.2f, 0.1f));

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube(toilet, new Vector3(0.8f, 1.6f, 0.1f));

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(seat, toilet);
    }
}
