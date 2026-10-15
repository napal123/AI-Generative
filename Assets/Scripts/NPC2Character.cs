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
    [Tooltip("Dialog saat menjaga koper (11:00 - 11:15)")]
    [SerializeField] private string[] normalDialogue = new string[]
    {
        "Selamat siang, Mas. Koper kulit di bawah meja ini milik saya ya.",
        "Jangan sembarangan disentuh ya Mas, isinya dokumen penting dan barang berharga!"
    };

    [TextArea(2, 4)]
    [Tooltip("Dialog saat mendekati waktu ke toilet (11:15 - 11:20)")]
    [SerializeField] private string[] stomachAcheDialogue = new string[]
    {
        "Aduh Mas... dari tadi perut saya melilit sekali gara-gara makan sambal di stasiun sebelumnya.",
        "Kayaknya sebentar lagi saya harus izin ke toilet belakang sebentar nih..."
    };

    [TextArea(2, 4)]
    [Tooltip("Dialog saat mendapati koper terbuka (Gagal)")]
    [SerializeField] private string[] panicStolenDialogue = new string[]
    {
        "PENCURIII!! KOPER SAYA DIBUKA ORANG!!",
        "KONDEKTUR!! TOLONG ADA PENCURI DI GERBONG 2!!"
    };

    [TextArea(2, 4)]
    [Tooltip("Dialog saat kembali dari toilet & koper aman")]
    [SerializeField] private string[] safeReturnDialogue = new string[]
    {
        "Huft... segarnya setelah ke toilet.",
        "Syukurlah koper saya tetap tertutup rapi dan aman di tempatnya."
    };

    [TextArea(2, 4)]
    [Tooltip("Dialog setelah puzzle selesai terpecahkan")]
    [SerializeField] private string[] solvedDialogue = new string[]
    {
        "Kereta ini nyaman sekali ya, Mas. Perjalanan masih panjang, nikmati saja pemandangan di luar jendela."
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

    private void Awake()
    {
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
        if (mgr == null || mgr.isNPC2Solved) return;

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

        Debug.Log("[NPC2Character] Pukul 11:20: NPC 2 bergegas pergi ke toilet...");

        // Efek visual berdiri
        SetVisualStanding();
        yield return new WaitForSeconds(0.6f);

        // Berjalan menuju pintu toilet
        Vector3 targetToilet = GetToiletPosition();
        FaceDirection(targetToilet.x - transform.position.x);

        while (Vector2.Distance(transform.position, targetToilet) > 0.08f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetToilet, walkSpeed * Time.deltaTime);
            yield return null;
        }

        transform.position = targetToilet;
        currentState = NPC2State.InToilet;

        // Sembunyikan karakter saat masuk ke dalam toilet
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        Debug.Log("[NPC2Character] NPC 2 telah masuk ke dalam toilet. Koper sekarang kosong tanpa pengawasan!");
    }

    /// <summary>
    /// Rutinitas 11:28: NPC 2 keluar dari toilet, berjalan kembali ke meja, dan memeriksa koper
    /// </summary>
    private IEnumerator ReturnFromToiletRoutine()
    {
        currentState = NPC2State.WalkingBack;

        // Munculkan kembali karakter di depan toilet
        transform.position = GetToiletPosition();
        if (spriteRenderer != null) spriteRenderer.enabled = true;
        SetVisualStanding();
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = true;

        Debug.Log("[NPC2Character] Pukul 11:28: NPC 2 keluar dari toilet dan berjalan kembali ke meja...");

        // Berjalan kembali menuju kursi meja
        Vector3 targetSeat = GetSeatPosition();
        FaceDirection(targetSeat.x - transform.position.x);

        while (Vector2.Distance(transform.position, targetSeat) > 0.08f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetSeat, walkSpeed * Time.deltaTime);
            yield return null;
        }

        transform.position = targetSeat;
        currentState = NPC2State.InspectingSuitcase;

        // Hadap ke arah koper untuk memeriksa
        SetFacing(false); // Hadap kiri ke arah koper/meja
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

        // KASUS GAGAL: Koper pernah dibuka dan lupa ditutup kembali!
        if (isUnlocked && !isClosed)
        {
            Debug.LogWarning("[NPC2Character] NPC 2 melihat kopernya terbuka! Berteriak memanggil Kondektur!");
            Sprite portrait = panicStolenPortrait ?? altSittingSprite ?? dialoguePortrait ?? sittingSprite;
            NPCDialogueUI.Show(characterName, panicStolenDialogue, portrait, null, () =>
            {
                mgr.TriggerFail("Koper dibiarkan terbuka saat NPC 2 kembali dari toilet!");
            });
        }
        // KASUS BERHASIL: Petunjuk sudah diambil DAN koper ditutup rapi
        else if (hasClue && isClosed)
        {
            Debug.Log("[NPC2Character] NPC 2 melihat kopernya tertutup aman. Tidak curiga!");
            currentState = NPC2State.SolvedSitting;
            SetVisualSitting();
            mgr.TriggerSuccess();

            Sprite portrait = dialoguePortrait ?? sittingSprite;
            NPCDialogueUI.Show(characterName, safeReturnDialogue, portrait);
        }
        // KASUS NETRAL: Belum sempat dibuka atau pemain kehabisan waktu
        else
        {
            Debug.Log("[NPC2Character] Waktu habis, koper masih terkunci. NPC 2 kembali duduk menjaga koper.");
            currentState = NPC2State.SittingGuarding;
            SetVisualSitting();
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

        if (currentState == NPC2State.SolvedSitting || (mgr != null && mgr.isNPC2Solved))
        {
            Sprite portrait = dialoguePortrait ?? sittingSprite;
            NPCDialogueUI.Show(characterName, solvedDialogue, portrait);
        }
        else if (time >= (leaveTime - 5f) && time < leaveTime)
        {
            // Mendekati jam ke toilet: Petunjuk verbal bahwa dia akan ke toilet!
            Sprite portrait = stomachAchePortrait ?? altSittingSprite ?? dialoguePortrait ?? sittingSprite;
            NPCDialogueUI.Show(characterName, stomachAcheDialogue, portrait);
        }
        else
        {
            // Jam normal: Penjagaan koper ketat (tampilkan awan pikiran gambar koper jika ada)
            Sprite thought = thoughtBubbleIcon;
#if UNITY_EDITOR
            if (thought == null)
            {
                thought = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Koper.png");
            }
#endif
            Sprite portrait = dialoguePortrait ?? sittingSprite;
            NPCDialogueUI.Show(characterName, normalDialogue, portrait, thought);
        }
    }

    private void HandleLoopReset(string reason)
    {
        StopAllCoroutines();
        hasTriggeredToiletRoutine = false;
        hasTriggeredReturnRoutine = false;
        ResetToSittingPosition();
    }

    private void HandlePuzzleSolved()
    {
        currentState = NPC2State.SolvedSitting;
        SetVisualSitting();
    }

    public void ResetToSittingPosition()
    {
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
        if (spriteRenderer != null && sittingSprite != null)
        {
            spriteRenderer.sprite = sittingSprite;
        }
    }

    private void SetVisualStanding()
    {
        if (spriteRenderer != null)
        {
            if (standingSprite != null) spriteRenderer.sprite = standingSprite;
            else if (sittingSprite != null) spriteRenderer.sprite = sittingSprite;
        }
    }

    public void SetFacing(bool faceRight)
    {
        Vector3 cur = transform.localScale;
        float targetX = faceRight ? Mathf.Abs(cur.x) : -Mathf.Abs(cur.x);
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
