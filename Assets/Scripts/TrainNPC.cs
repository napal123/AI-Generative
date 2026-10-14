using System.Collections;
using UnityEngine;

/// <summary>
/// Mengontrol NPC di dalam kereta:
/// - Duduk di Kursi A dari awal permainan
/// - Pada pukul 11:15 (sesuai Timer game), berdiri dan berjalan ke Kursi B
/// - Duduk kembali di Kursi B
/// Dilengkapi sistem placeholder visual dan slot gambar untuk diisi nanti.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class TrainNPC : MonoBehaviour
{
    public enum NPCState
    {
        SittingAtSeatA,
        StandingUp,
        WalkingToSeatB,
        SittingAtSeatB
    }

    [Header("Referensi Waktu (Timer)")]
    [Tooltip("Referensi ke script TimerUI (akan otomatis dicari jika kosong)")]
    [SerializeField] private TimerUI timerUI;

    [Header("Jadwal Berpindah")]
    [Tooltip("Jam target untuk mulai berdiri (default: 11)")]
    [SerializeField] private int triggerHour = 11;
    [Tooltip("Menit target untuk mulai berdiri (default: 15)")]
    [SerializeField] private int triggerMinute = 15;

    [Header("Posisi Kursi")]
    [Tooltip("Transform kursi awal tempat duduk (Kursi A)")]
    [SerializeField] private Transform seatA;
    [Tooltip("Transform kursi tujuan (Kursi B)")]
    [SerializeField] private Transform seatB;

    [Tooltip("Koordinat kursi A jika tidak memakai Transform")]
    [SerializeField] private Vector2 fallbackSeatAPos = new Vector2(-2.5f, -2.2f);
    [Tooltip("Koordinat kursi B jika tidak memakai Transform")]
    [SerializeField] private Vector2 fallbackSeatBPos = new Vector2(2.5f, -2.2f);

    public enum ItemSpawnTiming
    {
        WhenStandingUp,    // Tepat saat mulai berdiri dari Kursi A
        WhenWalking,       // Saat mulai melangkah
        WhenSittingAtSeatB // Saat sampai di Kursi B
    }

    [Header("Barang di Atas Meja (Item Spawning)")]
    [Tooltip("Centang untuk mengaktifkan pemunculan barang di atas meja saat NPC pindah")]
    [SerializeField] private bool spawnItemOnTable = true;
    [Tooltip("Titik posisi di atas meja tempat barang muncul (Transform objek kosong)")]
    [SerializeField] private Transform tableSpawnPoint;
    [Tooltip("Koordinat alternatif jika tableSpawnPoint tidak diisi")]
    [SerializeField] private Vector2 fallbackTablePosition = new Vector2(0f, -2.0f);
    [Tooltip("Opsi A: Prefab barang yang ingin di-spawn")]
    [SerializeField] private GameObject itemPrefab;
    [Tooltip("Opsi B: Objek barang yang sudah ada di Scene (akan disembunyikan dulu, lalu diaktifkan saat NPC pindah)")]
    [SerializeField] private GameObject existingItemToActivate;
    [Tooltip("Kapan barang dimunculkan")]
    [SerializeField] private ItemSpawnTiming spawnTiming = ItemSpawnTiming.WhenStandingUp;

    [Header("Pergerakan & Waktu Jeda")]
    [Tooltip("Kecepatan jalan NPC")]
    [SerializeField] private float walkSpeed = 1.8f;
    [Tooltip("Jeda waktu setelah berdiri sebelum mulai melangkah (detik)")]
    [SerializeField] private float standDelay = 1.0f;

    [Header("Arah Hadap (Facing Direction)")]
    [Tooltip("Arah hadap saat duduk di Kursi A (Centang = Hadap Kanan, Uncheck = Hadap Kiri)")]
    [SerializeField] private bool faceRightAtSeatA = true;
    [Tooltip("Arah hadap saat duduk di Kursi B (Centang = Hadap Kanan, Uncheck = Hadap Kiri / Berbalik Arah)")]
    [SerializeField] private bool faceRightAtSeatB = false;

    [Header("Sorting Layer & Kedalaman (Agar Tidak di Belakang Background)")]
    [Tooltip("Urutan render layer. Nilai lebih tinggi (misal 5 atau 10) selalu dirender di depan background")]
    [SerializeField] private int orderInLayer = 5;
    [Tooltip("Posisi kedalaman Z (wajib bernilai minus, misal -1 atau -0.5 agar berada di depan background)")]
    [SerializeField] private float fixedZPosition = -1f;

    [Header("Visual & Slot Gambar (Placeholder)")]
    [Tooltip("Warna kotak placeholder jika belum memasukkan gambar")]
    [SerializeField] private Color placeholderColor = new Color(0.2f, 0.6f, 1f, 1f); // Biru muda
    [Tooltip("Masukkan sprite/gambar saat NPC duduk di sini")]
    [SerializeField] private Sprite sittingSprite;
    [Tooltip("Masukkan sprite/gambar saat NPC berdiri diam di sini")]
    [SerializeField] private Sprite standingSprite;
    [Tooltip("Masukkan sprite/gambar saat NPC jalan di sini")]
    [SerializeField] private Sprite walkingSprite;
    [Tooltip("Komponen Animator (opsional, jika nanti menggunakan animasi)")]
    [SerializeField] private Animator animator;

    // State Variables
    private NPCState currentState = NPCState.SittingAtSeatA;
    private SpriteRenderer spriteRenderer;
    private bool hasTriggeredMove = false;
    private Vector2 targetSeatBPosition;

    // Animator Parameters
    private static readonly int IsSittingHash = Animator.StringToHash("IsSitting");
    private static readonly int IsStandingHash = Animator.StringToHash("IsStanding");
    private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");
    private static readonly int StandTriggerHash = Animator.StringToHash("StandUp");
    private static readonly int SitTriggerHash = Animator.StringToHash("SitDown");
    private static readonly int StateHash = Animator.StringToHash("State"); // 0: Duduk, 1: Berdiri, 2: Jalan

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = orderInLayer;
        }

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        // Buat visual placeholder otomatis jika belum ada sprite
        EnsurePlaceholderVisual();
    }

    private void Start()
    {
        if (timerUI == null)
        {
            timerUI = TimerUI.Instance ?? FindObjectOfType<TimerUI>();
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = orderInLayer;
        }

        // Pengaman: Jika ada Rigidbody2D, jadikan Kinematic agar tidak terlontar oleh collider fisika
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.velocity = Vector2.zero;
        }

        // Pengaman: Jika Seat_A atau Seat_B tidak sengaja menjadi anak (child) dari NPC,
        // lepaskan agar tidak terjadi loop pergerakan tak terhingga yang melontarkan NPC
        if (seatA != null && seatA.IsChildOf(transform))
        {
            seatA.SetParent(transform.parent);
        }
        if (seatB != null && seatB.IsChildOf(transform))
        {
            seatB.SetParent(transform.parent);
        }

        // Tentukan posisi awal tepat di Kursi A
        Vector3 startPos = (seatA != null) ? seatA.position : (Vector3)fallbackSeatAPos;
        transform.position = new Vector3(startPos.x, startPos.y, fixedZPosition);

        targetSeatBPosition = (seatB != null) ? (Vector2)seatB.position : fallbackSeatBPos;

        // Sembunyikan objek barang di awal jika menggunakan objek yang sudah ada di Scene
        if (existingItemToActivate != null)
        {
            existingItemToActivate.SetActive(false);
        }

        // Atur arah hadap awal di Kursi A
        SetFacing(faceRightAtSeatA);

        // Set state awal
        SetSittingState(true);
    }

    private void LateUpdate()
    {
        // Pastikan urutan render selalu di depan background
        if (spriteRenderer != null && spriteRenderer.sortingOrder != orderInLayer)
        {
            spriteRenderer.sortingOrder = orderInLayer;
        }
    }

    private void Update()
    {
        // Cek apakah jam game sudah mencapai 11:15
        if (!hasTriggeredMove && currentState == NPCState.SittingAtSeatA)
        {
            if (timerUI != null && timerUI.HasReachedTime(triggerHour, triggerMinute))
            {
                hasTriggeredMove = true;
                StartCoroutine(StandAndMoveRoutine());
            }
        }
    }

    /// <summary>
    /// Coroutine urutan perilaku: Duduk -> Berdiri -> Berjalan -> Duduk di Kursi B
    /// </summary>
    private IEnumerator StandAndMoveRoutine()
    {
        // Phase 1: Berdiri dari Kursi A
        currentState = NPCState.StandingUp;
        SetStandingState();
        Debug.Log($"[NPC] Pukul {triggerHour}:{triggerMinute:00} tiba. NPC mulai berdiri...");

        // Cek spawn barang saat mulai berdiri
        CheckAndSpawnItem(ItemSpawnTiming.WhenStandingUp);

        // Jeda waktu berdiri sebelum mulai melangkah
        yield return new WaitForSeconds(standDelay);

        // Phase 2: Mulai berjalan ke Kursi B
        currentState = NPCState.WalkingToSeatB;
        SetWalkingState();

        // Cek spawn barang saat mulai berjalan
        CheckAndSpawnItem(ItemSpawnTiming.WhenWalking);

        // Berjalan menuju target kursi B secara dinamis mengikuti pergerakan kursi B
        while (Vector2.Distance(transform.position, GetCurrentSeatBPos()) > 0.05f)
        {
            Vector3 targetPos = GetCurrentSeatBPos();

            // Arahkan hadap (flip) ke arah tujuan saat berjalan
            FaceDirection(targetPos.x - transform.position.x);

            transform.position = Vector3.MoveTowards(
                transform.position,
                targetPos,
                walkSpeed * Time.deltaTime
            );
            yield return null;
        }

        // Phase 3: Sampai di Kursi B dan duduk kembali
        Vector3 finalSeatBPos = GetCurrentSeatBPos();
        transform.position = finalSeatBPos;
        currentState = NPCState.SittingAtSeatB;

        // Balik arah hadap saat duduk di Kursi B (misal hadap kiri ke arah meja)
        SetFacing(faceRightAtSeatB);

        SetSittingState(true);

        // Cek spawn barang saat sudah duduk di Kursi B
        CheckAndSpawnItem(ItemSpawnTiming.WhenSittingAtSeatB);

        Debug.Log("[NPC] NPC telah sampai dan duduk di Kursi B.");
    }

    private Vector3 GetCurrentSeatBPos()
    {
        Vector2 pos = (seatB != null) ? (Vector2)seatB.position : fallbackSeatBPos;
        return new Vector3(pos.x, pos.y, fixedZPosition);
    }

    private void SetSittingState(bool isSitting)
    {
        if (animator != null)
        {
            animator.SetBool(IsSittingHash, isSitting);
            if (isSitting)
            {
                animator.SetBool(IsStandingHash, false);
                animator.SetBool(IsWalkingHash, false);
                animator.SetInteger(StateHash, 0); // 0 = Duduk
                animator.SetTrigger(SitTriggerHash);
            }
            return;
        }

        // Fallback manual jika tidak menggunakan Animator
        if (isSitting)
        {
            if (sittingSprite != null) spriteRenderer.sprite = sittingSprite;
        }
        else
        {
            if (walkingSprite != null) spriteRenderer.sprite = walkingSprite;
        }
    }

    private void SetStandingState()
    {
        if (animator != null)
        {
            animator.SetBool(IsSittingHash, false);
            animator.SetBool(IsStandingHash, true);
            animator.SetBool(IsWalkingHash, false);
            animator.SetInteger(StateHash, 1); // 1 = Berdiri
            animator.SetTrigger(StandTriggerHash);
            return;
        }

        if (standingSprite != null) spriteRenderer.sprite = standingSprite;
        else if (walkingSprite != null) spriteRenderer.sprite = walkingSprite;
    }

    private void SetWalkingState()
    {
        if (animator != null)
        {
            animator.SetBool(IsSittingHash, false);
            animator.SetBool(IsStandingHash, false);
            animator.SetBool(IsWalkingHash, true);
            animator.SetInteger(StateHash, 2); // 2 = Jalan
            return;
        }

        if (walkingSprite != null) spriteRenderer.sprite = walkingSprite;
    }

    public void SetFacing(bool faceRight)
    {
        Vector3 currentScale = transform.localScale;
        float targetScaleX = faceRight ? Mathf.Abs(currentScale.x) : -Mathf.Abs(currentScale.x);
        transform.localScale = new Vector3(targetScaleX, currentScale.y, currentScale.z);
    }

    private void FaceDirection(float directionX)
    {
        if (Mathf.Abs(directionX) > 0.01f)
        {
            SetFacing(directionX > 0f);
        }
    }

    /// <summary>
    /// Membuat bentuk kotak/kapsul placeholder jika sprite gambar masih kosong
    /// </summary>
    private void EnsurePlaceholderVisual()
    {
        if (spriteRenderer.sprite == null && sittingSprite == null)
        {
            // Buat tekstur kotak placeholder sederhana
            Texture2D texture = new Texture2D(32, 48);
            Color[] pixels = new Color[32 * 48];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            texture.SetPixels(pixels);
            texture.Apply();

            Sprite placeholder = Sprite.Create(
                texture,
                new Rect(0, 0, 32, 48),
                new Vector2(0.5f, 0.5f),
                32
            );

            spriteRenderer.sprite = placeholder;
            spriteRenderer.color = placeholderColor;
        }
        else if (sittingSprite != null && spriteRenderer.sprite == null)
        {
            spriteRenderer.sprite = sittingSprite;
        }
    }

    #region Sistem Pemunculan Barang di Meja
    private bool hasSpawnedItem = false;

    private void CheckAndSpawnItem(ItemSpawnTiming currentTiming)
    {
        if (!spawnItemOnTable || hasSpawnedItem) return;
        if (spawnTiming == currentTiming)
        {
            SpawnTableItem();
        }
    }

    private void SpawnTableItem()
    {
        hasSpawnedItem = true;

        Vector3 spawnPos = (tableSpawnPoint != null)
            ? new Vector3(tableSpawnPoint.position.x, tableSpawnPoint.position.y, fixedZPosition)
            : new Vector3(fallbackTablePosition.x, fallbackTablePosition.y, fixedZPosition);

        // Opsi 1: Aktifkan objek yang sudah ada di Scene
        if (existingItemToActivate != null)
        {
            existingItemToActivate.transform.position = spawnPos;
            Transform parent = (tableSpawnPoint != null) ? tableSpawnPoint : transform.parent;
            if (parent != null) existingItemToActivate.transform.SetParent(parent);

            // Pastikan memiliki Collider2D trigger
            Collider2D c = existingItemToActivate.GetComponent<Collider2D>();
            if (c == null)
            {
                c = existingItemToActivate.AddComponent<BoxCollider2D>();
            }
            c.isTrigger = true;

            // Pastikan memiliki komponen PickupItem
            if (existingItemToActivate.GetComponent<PickupItem>() == null)
            {
                existingItemToActivate.AddComponent<PickupItem>();
            }

            existingItemToActivate.SetActive(true);
            Debug.Log("[NPC] Barang di atas meja telah aktif dan siap diambil pemain!");
            return;
        }

        // Opsi 2: Instantiate prefab baru jika dimasukkan
        if (itemPrefab != null)
        {
            Transform parent = (tableSpawnPoint != null) ? tableSpawnPoint : transform.parent;
            GameObject spawned = Instantiate(itemPrefab, spawnPos, Quaternion.identity, parent);
            SpriteRenderer sr = spawned.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sortingOrder = orderInLayer;

            Collider2D c = spawned.GetComponent<Collider2D>();
            if (c == null) c = spawned.AddComponent<BoxCollider2D>();
            c.isTrigger = true;

            if (spawned.GetComponent<PickupItem>() == null)
            {
                spawned.AddComponent<PickupItem>();
            }

            Debug.Log("[NPC] Barang baru berhasil di-spawn di atas meja dan siap diambil!");
            return;
        }

        // Opsi 3 (Fallback Otomatis): Buat placeholder barang emas di atas meja
        CreatePlaceholderTableItem(spawnPos);
    }

    private void CreatePlaceholderTableItem(Vector3 pos)
    {
        GameObject itemObj = new GameObject("Barang_DiMeja");
        itemObj.transform.position = pos;
        Transform parent = (tableSpawnPoint != null) ? tableSpawnPoint : transform.parent;
        if (parent != null) itemObj.transform.SetParent(parent);

        SpriteRenderer sr = itemObj.AddComponent<SpriteRenderer>();
        sr.sortingOrder = orderInLayer; // Tetap di depan background

        // Buat tekstur kotak kecil berwarna emas (amplop / clue misterius)
        Texture2D tex = new Texture2D(20, 16);
        Color gold = new Color(1f, 0.82f, 0.2f, 1f);
        Color[] cols = new Color[20 * 16];
        for (int i = 0; i < cols.Length; i++) cols[i] = gold;
        tex.SetPixels(cols);
        tex.Apply();

        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 20, 16), new Vector2(0.5f, 0.5f), 32);

        // Tambahkan Collider2D trigger agar dapat disentuh pemain
        BoxCollider2D col = itemObj.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.8f, 0.8f);
        col.isTrigger = true;

        // Pasang komponen PickupItem agar otomatis memicu pop-up dialog
        itemObj.AddComponent<PickupItem>();

        Debug.Log("[NPC] Placeholder barang emas berhasil muncul di atas meja dan siap diambil pemain!");
    }
    #endregion

    // Menggambar gizmo rute kursi A, kursi B, dan posisi barang di Scene View
    private void OnDrawGizmos()
    {
        Vector2 posA = (seatA != null) ? (Vector2)seatA.position : fallbackSeatAPos;
        Vector2 posB = (seatB != null) ? (Vector2)seatB.position : fallbackSeatBPos;

        // Kursi A (Biru)
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(posA, new Vector3(0.6f, 0.8f, 0.1f));

        // Kursi B (Hijau)
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(posB, new Vector3(0.6f, 0.8f, 0.1f));

        // Garis rute jalan
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(posA, posB);

        // Posisi Meja / Spawn Barang (Kuning Emas)
        if (spawnItemOnTable)
        {
            Vector3 tablePos = (tableSpawnPoint != null) ? tableSpawnPoint.position : (Vector3)fallbackTablePosition;
            Gizmos.color = new Color(1f, 0.84f, 0f);
            Gizmos.DrawWireSphere(tablePos, 0.25f);
        }
    }
}
