using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Sistem UI Petunjuk Interaksi Visual Universal di Atas Karakter Pemain.
/// Menampilkan ikon badge interaksi yang berbeda sesuai kategori interaksi:
/// 1. Ngobrol dengan Orang / NPC (Assets/Aset/Prompt_Talk_E.png)
/// 2. Keluar Gerbong / Pintu (Assets/Aset/Prompt_Door_E.png)
/// 3. Interaksi dengan Barang / Objek / Ambil / Periksa (Assets/Aset/Prompt_Item_E.png)
/// </summary>
[DisallowMultipleComponent]
public class PlayerInteractionPromptUI : MonoBehaviour
{
    public static PlayerInteractionPromptUI Instance { get; private set; }

    /// <summary>
    /// Kategori jenis interaksi untuk membedakan sprite visual ikon di atas kepala pemain
    /// </summary>
    public enum InteractionCategory
    {
        Item, // Interaksi dengan benda/barang/objek/ambil/periksa
        Talk, // Ngobrol dengan orang / karakter NPC
        Door  // Keluar gerbong / pintu antar gerbong / pintu masinis
    }

    [Header("Visual & Ikon Badge Interaksi (Berdasarkan Kategori)")]
    [Tooltip("Sprite ikon untuk berbicara/ngobrol dengan orang atau NPC (default: Assets/Aset/Prompt_Talk_E.png)")]
    [SerializeField] private Sprite talkPromptSprite;

    [Tooltip("Sprite ikon untuk keluar gerbong / pintu antar gerbong (default: Assets/Aset/Prompt_Door_E.png)")]
    [SerializeField] private Sprite doorPromptSprite;

    [Tooltip("Sprite ikon untuk interaksi dengan barang/objek/periksa/ambil (default: Assets/Aset/Prompt_Item_E.png)")]
    [SerializeField] private Sprite itemPromptSprite;

    [Tooltip("Sprite fallback umum jika kategori belum ditentukan (default: Assets/Aset/Prompt_Interact_E.png)")]
    [SerializeField] private Sprite defaultPromptSprite;

    [Header("Posisi & Skala")]
    [Tooltip("Offset posisi ikon di atas kepala karakter pemain (X = horizontal, Y = jarak di atas kepala, Z = kedalaman)")]
    [SerializeField] private Vector3 offsetAbovePlayer = new Vector3(0f, 0.45f, 0f);

    [Tooltip("Ukuran skala visual ikon badge di scene")]
    [SerializeField] private float baseScale = 0.55f;

    [Tooltip("Sorting layer order agar selalu muncul di depan karakter, latar, dan furnitur gerbong")]
    [SerializeField] private int sortingOrder = 100;

    [Header("Label Teks Aksi (Opsional)")]
    [Tooltip("Centang jika ingin menampilkan teks deskripsi aksi (misal: 'Bicara', 'Periksa', 'Ambil') di bawah ikon badge")]
    [SerializeField] private bool showActionLabel = false;

    [Tooltip("Warna teks label aksi")]
    [SerializeField] private Color labelColor = new Color(1f, 0.92f, 0.45f, 1f);

    [Header("Efek Animasi Mengambang (Juice)")]
    [Tooltip("Aktifkan animasi melayang naik-turun halus (bobbing) agar terasa hidup dan interaktif")]
    [SerializeField] private bool enableBobbing = true;

    [Tooltip("Kecepatan gerakan naik-turun")]
    [SerializeField] private float bobSpeed = 4.5f;

    [Tooltip("Ketinggian gerakan naik-turun")]
    [SerializeField] private float bobHeight = 0.07f;

    [Tooltip("Kecepatan transisi membesar (pop-in) dan mengecil (pop-out)")]
    [SerializeField] private float scaleTransitionSpeed = 12f;

    [Header("Deteksi Interaksi Universal")]
    [Tooltip("Radius pemindaian objek/orang di sekitar karakter pemain")]
    [SerializeField] private float scanRadius = 2.2f;

    [Tooltip("Layer mask untuk pemindaian interaksi")]
    [SerializeField] private LayerMask interactableLayers = ~0;

    [Tooltip("Sembunyikan teks petunjuk lama pada objek/NPC agar hanya ikon di atas kepala pemain yang tampil bersih")]
    [SerializeField] private bool hideObjectFloatingPrompts = true;

    [Header("Status Debug (Read Only)")]
    [SerializeField] private bool isPromptActive = false;
    [SerializeField] private InteractionCategory currentCategory = InteractionCategory.Item;
    [SerializeField] private string currentTargetName = "";
    [SerializeField] private string currentActionName = "";

    // Komponen Internal
    private Transform playerTransform;
    private SpriteRenderer playerRenderer;
    private Collider2D playerCollider;
    private PlayerController2D playerController;

    private GameObject displayRoot;
    private SpriteRenderer iconRenderer;
    private TextMeshPro actionLabelTMP;

    private float currentScale = 0f;
    private Transform activeTarget;
    private Sprite activeCustomIcon;
    private string activeActionText;

    // Cache objek petunjuk bawaan yang disembunyikan sementara agar tidak tumpang-tindih
    private readonly Dictionary<Transform, Vector3> suppressedPromptScales = new Dictionary<Transform, Vector3>();
    private readonly HashSet<Collider2D> triggerColliders = new HashSet<Collider2D>();

    // Manual override dari script eksternal
    private static bool manualOverrideActive = false;
    private static string manualActionText = null;
    private static Sprite manualCustomSprite = null;
    private static InteractionCategory manualCategory = InteractionCategory.Item;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        playerTransform = transform;
        playerRenderer = GetComponentInChildren<SpriteRenderer>();
        playerCollider = GetComponent<Collider2D>();
        playerController = GetComponent<PlayerController2D>();

        LoadDefaultSpriteIfNeeded();
        BuildVisualPromptObject();
    }

    private void Start()
    {
        // Pisahkan displayRoot dari hierarki pemain saat runtime
        // Hal ini sangat penting agar saat karakter pemain membalik badan (localScale.x = -1),
        // ikon petunjuk [E] TIDAK ikut terbalik/cermin ke kiri!
        if (displayRoot != null)
        {
            displayRoot.transform.SetParent(null);
            displayRoot.name = "Player_InteractionPrompt_FloatingBadge";
        }
    }

    private void OnDestroy()
    {
        RestoreSuppressedPrompts();

        if (displayRoot != null)
        {
            Destroy(displayRoot);
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// Memuat aset ikon default sesuai kategori jika belum diisi di Inspector
    /// </summary>
    public void LoadDefaultSpriteIfNeeded()
    {
#if UNITY_EDITOR
        if (talkPromptSprite == null)
        {
            talkPromptSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Prompt_Talk_E.png");
        }
        if (doorPromptSprite == null)
        {
            doorPromptSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Prompt_Door_E.png");
        }
        if (itemPromptSprite == null)
        {
            itemPromptSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Prompt_Item_E.png");
        }
        if (defaultPromptSprite == null)
        {
            defaultPromptSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Prompt_Interact_E.png") 
                                  ?? itemPromptSprite;
        }
#endif
    }

    /// <summary>
    /// Membangun objek visual petunjuk interaksi secara prosedural
    /// </summary>
    private void BuildVisualPromptObject()
    {
        if (displayRoot != null) return;

        displayRoot = new GameObject("InteractionPrompt_DisplayRoot");
        displayRoot.transform.position = transform.position + offsetAbovePlayer;
        displayRoot.transform.localScale = Vector3.zero;

        // 1. Icon SpriteRenderer
        GameObject iconObj = new GameObject("Prompt_BadgeIcon");
        iconObj.transform.SetParent(displayRoot.transform, false);
        iconObj.transform.localPosition = Vector3.zero;

        iconRenderer = iconObj.AddComponent<SpriteRenderer>();
        iconRenderer.sprite = itemPromptSprite ?? defaultPromptSprite;
        iconRenderer.sortingOrder = sortingOrder;
        if (playerRenderer != null)
        {
            iconRenderer.sortingLayerID = playerRenderer.sortingLayerID;
            iconRenderer.sortingLayerName = playerRenderer.sortingLayerName;
        }

        // 2. Action TextMeshPro (Opsional di bawah badge)
        GameObject labelObj = new GameObject("Prompt_ActionLabel");
        labelObj.transform.SetParent(displayRoot.transform, false);
        labelObj.transform.localPosition = new Vector3(0f, -0.65f, 0f);

        actionLabelTMP = labelObj.AddComponent<TextMeshPro>();
        actionLabelTMP.fontSize = 2.4f;
        actionLabelTMP.alignment = TextAlignmentOptions.Center;
        actionLabelTMP.color = labelColor;
        actionLabelTMP.sortingOrder = sortingOrder + 1;
        if (playerRenderer != null)
        {
            MeshRenderer labelMR = labelObj.GetComponent<MeshRenderer>();
            if (labelMR != null)
            {
                labelMR.sortingLayerID = playerRenderer.sortingLayerID;
                labelMR.sortingOrder = sortingOrder + 1;
            }
        }

        labelObj.SetActive(showActionLabel);
        displayRoot.SetActive(false);
    }

    private void Update()
    {
        EvaluateCurrentTarget();
    }

    private void LateUpdate()
    {
        UpdatePositionAndAnimation();
    }

    #region Deteksi Trigger Fisika 2D
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other != null && !triggerColliders.Contains(other))
        {
            triggerColliders.Add(other);
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other != null && !triggerColliders.Contains(other))
        {
            triggerColliders.Add(other);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other != null && triggerColliders.Contains(other))
        {
            triggerColliders.Remove(other);
        }
    }
    #endregion

    /// <summary>
    /// Memeriksa semua kandidat interaksi di sekitar pemain dan memilih target terdekat yang valid
    /// </summary>
    private void EvaluateCurrentTarget()
    {
        // 1. Jika ada UI yang sedang terbuka atau pemain sedang dikunci gerakannya (misal cutscene/transisi) -> Sembunyikan prompt!
        if (IsAnyBlockingUIOpen())
        {
            SetPromptVisible(false);
            return;
        }

        // 2. Jika ada pemanggilan manual langsung via API
        if (manualOverrideActive)
        {
            SetPromptVisible(true, null, manualActionText, manualCustomSprite, manualCategory);
            return;
        }

        // 3. Kumpulkan semua kandidat di sekitar karakter
        Transform bestTarget = null;
        string bestAction = "";
        Sprite bestIcon = null;
        InteractionCategory bestCategory = InteractionCategory.Item;
        float closestDistance = float.MaxValue;

        // Bersihkan collider yang sudah hancur/mati dari list trigger
        triggerColliders.RemoveWhere(c => c == null || !c.gameObject.activeInHierarchy || !c.enabled);

        // Tambahkan kandidat dari Physics OverlapCircle untuk memastikan tidak ada objek yang terlewat
        List<Collider2D> candidates = new List<Collider2D>(triggerColliders);
        Collider2D[] overlapHits = Physics2D.OverlapCircleAll(transform.position, scanRadius, interactableLayers);
        if (overlapHits != null)
        {
            for (int i = 0; i < overlapHits.Length; i++)
            {
                Collider2D col = overlapHits[i];
                if (col == null || col.gameObject == gameObject) continue;
                if (!candidates.Contains(col)) candidates.Add(col);
            }
        }

        // Evaluasi setiap kandidat
        for (int i = 0; i < candidates.Count; i++)
        {
            Collider2D col = candidates[i];
            if (col == null || !col.gameObject.activeInHierarchy) continue;

            if (EvaluateInteractable(col.gameObject, out string actionText, out Sprite customIcon, out InteractionCategory category))
            {
                float dist = Vector2.Distance(transform.position, col.transform.position);
                if (dist < closestDistance)
                {
                    closestDistance = dist;
                    bestTarget = col.transform;
                    bestAction = actionText;
                    bestIcon = customIcon;
                    bestCategory = category;
                }
            }
        }

        // Terapkan hasil evaluasi
        if (bestTarget != null)
        {
            SetPromptVisible(true, bestTarget, bestAction, bestIcon, bestCategory);
        }
        else
        {
            SetPromptVisible(false);
        }
    }

    /// <summary>
    /// Memeriksa apakah suatu GameObject merupakan objek atau orang yang dapat diinteraksi saat ini
    /// dan mengidentifikasi kategorinya (Talk, Door, atau Item)
    /// </summary>
    private bool EvaluateInteractable(GameObject go, out string actionText, out Sprite customIcon, out InteractionCategory category)
    {
        actionText = "Interaksi";
        customIcon = null;
        category = InteractionCategory.Item;

        if (go == null || !go.activeInHierarchy) return false;

        // A. Periksa apakah mengimplementasikan antarmuka modular IInteractable
        IInteractable interactable = go.GetComponent<IInteractable>() ?? go.GetComponentInParent<IInteractable>();
        if (interactable != null)
        {
            if (interactable.CanInteract())
            {
                actionText = interactable.GetActionPrompt();
                customIcon = interactable.GetCustomPromptIcon();
                category = InferCategory(go, actionText);
                return true;
            }
            return false;
        }

        // B. KATEGORI 1: ORANG / KARAKTER NPC (NGOBROL)

        // 1. NPC 1 - Pelayan Kereta (TrainNPC)
        TrainNPC npc1 = go.GetComponent<TrainNPC>() ?? go.GetComponentInParent<TrainNPC>();
        if (npc1 != null && npc1.isActiveAndEnabled)
        {
            actionText = "Bicara";
            category = InteractionCategory.Talk;
            return true;
        }

        // 2. NPC 2 - Ibu-ibu Koper (NPC2Character)
        NPC2Character npc2 = go.GetComponent<NPC2Character>() ?? go.GetComponentInParent<NPC2Character>();
        if (npc2 != null && npc2.isActiveAndEnabled)
        {
            // Jangan tampilkan jika sedang buang air di dalam toilet
            if (NPC2Manager.Instance != null && NPC2Manager.Instance.isSuitcaseUnattended)
            {
                return false;
            }
            actionText = "Bicara";
            category = InteractionCategory.Talk;
            return true;
        }

        // 3. NPC 3 - Penumpang Kacamata (NPC3Passenger)
        NPC3Passenger npc3 = go.GetComponent<NPC3Passenger>() ?? go.GetComponentInParent<NPC3Passenger>();
        if (npc3 != null && npc3.isActiveAndEnabled)
        {
            actionText = "Bicara";
            category = InteractionCategory.Talk;
            return true;
        }

        // 4. Kondektur Misterius (ConductorAI)
        ConductorAI conductor = go.GetComponent<ConductorAI>() ?? go.GetComponentInParent<ConductorAI>();
        if (conductor != null && conductor.isActiveAndEnabled)
        {
            actionText = "Bicara";
            category = InteractionCategory.Talk;
            return true;
        }

        // 5. Trigger Dialog Umum (NPCDialogueTrigger)
        NPCDialogueTrigger npcTrigger = go.GetComponent<NPCDialogueTrigger>() ?? go.GetComponentInParent<NPCDialogueTrigger>();
        if (npcTrigger != null && npcTrigger.isActiveAndEnabled)
        {
            actionText = "Bicara";
            category = InteractionCategory.Talk;
            return true;
        }

        // C. KATEGORI 2: KELUAR GERBONG / PINTU (DOOR)

        // 6. Pintu Pindah Gerbong (CarriageDoor)
        CarriageDoor door = go.GetComponent<CarriageDoor>() ?? go.GetComponentInParent<CarriageDoor>();
        if (door != null && door.isActiveAndEnabled)
        {
            actionText = "Pindah Gerbong";
            category = InteractionCategory.Door;
            return true;
        }

        // 7. Pintu Ruang Masinis (EngineDoorObject)
        EngineDoorObject engineDoor = go.GetComponent<EngineDoorObject>() ?? go.GetComponentInParent<EngineDoorObject>();
        if (engineDoor != null && engineDoor.isActiveAndEnabled)
        {
            actionText = "Pintu Masinis";
            category = InteractionCategory.Door;
            return true;
        }

        // D. KATEGORI 3: INTERAKSI DENGAN BARANG / OBJEK (ITEM)

        // 8. Gunting Dapur (ScissorItem)
        ScissorItem scissor = go.GetComponent<ScissorItem>() ?? go.GetComponentInParent<ScissorItem>();
        if (scissor != null && scissor.isActiveAndEnabled)
        {
            if (GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasScissor)
            {
                return false;
            }
            bool canCollect = GameProgressionManager.Instance == null || GameProgressionManager.Instance.CanCollectScissors;
            actionText = canCollect ? "Ambil Gunting" : "Periksa Gunting";
            category = InteractionCategory.Item;
            return true;
        }

        // 9. Koper Ibu-ibu (SuitcaseObject)
        SuitcaseObject suitcase = go.GetComponent<SuitcaseObject>() ?? go.GetComponentInParent<SuitcaseObject>();
        if (suitcase != null && suitcase.isActiveAndEnabled)
        {
            NPC2Manager mgr = NPC2Manager.Instance;
            // Jika Ibu-ibu sedang duduk menjaga koper dan belum diselesaikan, koper tidak bisa dibuka
            if (mgr != null && !mgr.isSuitcaseUnattended && !mgr.isSuitcaseUnlocked && !mgr.isNPC2Solved)
            {
                return false;
            }
            actionText = "Periksa Koper";
            category = InteractionCategory.Item;
            return true;
        }

        // 10. Panel Listrik / Mini-game Kabel (ElectricalPanelObject)
        ElectricalPanelObject panel = go.GetComponent<ElectricalPanelObject>() ?? go.GetComponentInParent<ElectricalPanelObject>();
        if (panel != null && panel.isActiveAndEnabled)
        {
            actionText = "Panel Listrik";
            category = InteractionCategory.Item;
            return true;
        }

        // 11. Papan Peta Kereta (TrainMapBoard)
        TrainMapBoard mapBoard = go.GetComponent<TrainMapBoard>() ?? go.GetComponentInParent<TrainMapBoard>();
        if (mapBoard != null && mapBoard.isActiveAndEnabled)
        {
            actionText = "Peta Rute";
            category = InteractionCategory.Item;
            return true;
        }

        // 12. Poster Rute Kereta (TrainRoutePoster)
        TrainRoutePoster poster = go.GetComponent<TrainRoutePoster>() ?? go.GetComponentInParent<TrainRoutePoster>();
        if (poster != null && poster.isActiveAndEnabled)
        {
            actionText = "Poster Rute";
            category = InteractionCategory.Item;
            return true;
        }

        // 13. Barang Ambilan (PickupItem)
        PickupItem pickup = go.GetComponent<PickupItem>() ?? go.GetComponentInParent<PickupItem>();
        if (pickup != null && pickup.isActiveAndEnabled)
        {
            bool hasExplored = GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasExploredCarriages;
            actionText = hasExplored ? "Baca Koran" : "Periksa Meja";
            category = InteractionCategory.Item;
            return true;
        }

        // 14. Item Interaktif Umum (InteractableItem)
        InteractableItem interactableItem = go.GetComponent<InteractableItem>() ?? go.GetComponentInParent<InteractableItem>();
        if (interactableItem != null && interactableItem.isActiveAndEnabled)
        {
            actionText = "Periksa";
            category = InteractionCategory.Item;
            return true;
        }

        // E. Fallback Umum
        if (go.CompareTag("NPC") || go.name.ToLower().Contains("npc"))
        {
            actionText = "Bicara";
            category = InteractionCategory.Talk;
            return true;
        }

        if (go.name.ToLower().Contains("door") || go.name.ToLower().Contains("pintu"))
        {
            actionText = "Pindah";
            category = InteractionCategory.Door;
            return true;
        }

        if (go.CompareTag("Interactable") || go.name.ToLower().Contains("item") || go.name.ToLower().Contains("barang"))
        {
            actionText = "Interaksi";
            category = InteractionCategory.Item;
            return true;
        }

        Transform promptChild = go.transform.Find("talkPrompt") ?? go.transform.Find("interactionPrompt") ?? go.transform.Find("Prompt");
        if (promptChild != null && promptChild.gameObject.activeInHierarchy)
        {
            actionText = promptChild.name.ToLower().Contains("talk") ? "Bicara" : "Interaksi";
            category = promptChild.name.ToLower().Contains("talk") ? InteractionCategory.Talk : InteractionCategory.Item;
            return true;
        }

        return false;
    }

    private InteractionCategory InferCategory(GameObject go, string actionText)
    {
        string lower = (actionText + " " + go.name).ToLower();
        if (lower.Contains("bicara") || lower.Contains("talk") || lower.Contains("ngobrol") || lower.Contains("npc"))
            return InteractionCategory.Talk;
        if (lower.Contains("pintu") || lower.Contains("door") || lower.Contains("gerbong") || lower.Contains("masuk") || lower.Contains("keluar"))
            return InteractionCategory.Door;
        return InteractionCategory.Item;
    }

    /// <summary>
    /// Mengatur status aktif dan data visual dari petunjuk interaksi sesuai kategori
    /// </summary>
    private void SetPromptVisible(bool visible, Transform target = null, string actionText = null, Sprite customIcon = null, InteractionCategory category = InteractionCategory.Item)
    {
        isPromptActive = visible;
        activeTarget = target;
        activeCustomIcon = customIcon;
        activeActionText = actionText;
        currentCategory = category;

        currentTargetName = target != null ? target.gameObject.name : "";
        currentActionName = actionText ?? "";

        if (visible)
        {
            if (iconRenderer != null)
            {
                // Pilih sprite spesifik sesuai kategori interaksi
                Sprite iconToUse = customIcon;
                if (iconToUse == null)
                {
                    switch (category)
                    {
                        case InteractionCategory.Talk:
                            iconToUse = talkPromptSprite ?? defaultPromptSprite;
                            break;
                        case InteractionCategory.Door:
                            iconToUse = doorPromptSprite ?? defaultPromptSprite;
                            break;
                        case InteractionCategory.Item:
                        default:
                            iconToUse = itemPromptSprite ?? defaultPromptSprite;
                            break;
                    }
                }

                if (iconToUse == null) iconToUse = defaultPromptSprite;
                iconRenderer.sprite = iconToUse;
            }

            if (actionLabelTMP != null)
            {
                actionLabelTMP.text = !string.IsNullOrEmpty(actionText) ? actionText : "Interaksi";
                actionLabelTMP.gameObject.SetActive(showActionLabel);
            }

            // Sembunyikan teks prompt melayang lama di objek agar tidak tumpang tindih
            if (hideObjectFloatingPrompts && target != null)
            {
                SuppressObjectPrompt(target);
            }
        }
        else
        {
            RestoreSuppressedPrompts();
        }
    }

    /// <summary>
    /// Memperbarui posisi ikon melayang di atas pemain dan memainkan animasi pop-in/bobbing
    /// </summary>
    private void UpdatePositionAndAnimation()
    {
        if (displayRoot == null) return;

        // 1. Hitung posisi di atas kepala pemain
        Vector3 basePlayerPos = (playerTransform != null) ? playerTransform.position : transform.position;
        float headWorldY = basePlayerPos.y;

        if (playerRenderer != null)
        {
            headWorldY = playerRenderer.bounds.max.y;
        }
        else if (playerCollider != null)
        {
            headWorldY = playerCollider.bounds.max.y;
        }
        else
        {
            headWorldY += 2.4f;
        }

        // Tambahkan offset kustom
        headWorldY += offsetAbovePlayer.y;

        // Tambahkan efek bobbing halus
        float bob = (enableBobbing && isPromptActive) ? Mathf.Sin(Time.time * bobSpeed) * bobHeight : 0f;

        Vector3 targetPos = new Vector3(
            basePlayerPos.x + offsetAbovePlayer.x,
            headWorldY + bob,
            basePlayerPos.z + offsetAbovePlayer.z - 0.2f
        );

        // Jika karakter berpindah jauh (misal teleportasi antar gerbong), langsung tempel tanpa jeda
        if (Vector3.Distance(displayRoot.transform.position, targetPos) > 4f)
        {
            displayRoot.transform.position = targetPos;
        }
        else
        {
            displayRoot.transform.position = targetPos;
        }

        // Pastikan rotasi selalu tegak lurus sempurna (tidak terpengaruh rotasi atau flip pemain)
        displayRoot.transform.rotation = Quaternion.identity;

        // 2. Animasi Skala Pop-In dan Pop-Out yang mulus
        float targetScaleValue = isPromptActive ? baseScale : 0f;
        currentScale = Mathf.MoveTowards(currentScale, targetScaleValue, Time.deltaTime * scaleTransitionSpeed);

        displayRoot.transform.localScale = Vector3.one * currentScale;

        // Nonaktifkan display saat skala mendekati 0 untuk menghemat performa rendering
        bool shouldBeActive = currentScale > 0.005f;
        if (displayRoot.activeSelf != shouldBeActive)
        {
            displayRoot.SetActive(shouldBeActive);
        }
    }

    #region Supresi Prompt Lama di Objek (Anti-Tumpang Tindih)
    /// <summary>
    /// Menyembunyikan visual prompt teks melayang lama pada objek atau NPC yang sedang didekati
    /// </summary>
    private void SuppressObjectPrompt(Transform target)
    {
        if (target == null) return;

        // Cari child yang biasanya memuat prompt lama
        string[] promptNames = new string[] { "interactionPrompt", "talkPrompt", "Prompt", "Prompt_Text", "PromptText" };
        for (int i = 0; i < promptNames.Length; i++)
        {
            Transform p = target.Find(promptNames[i]);
            if (p != null)
            {
                ApplyScaleSuppression(p);
            }
        }

        // Cari juga secara rekursif jika ada TextMeshPro yang merupakan child prompt
        TextMeshPro[] tmps = target.GetComponentsInChildren<TextMeshPro>(true);
        for (int i = 0; i < tmps.Length; i++)
        {
            Transform p = tmps[i].transform;
            if (p != target && (p.name.ToLower().Contains("prompt") || p.parent.name.ToLower().Contains("prompt")))
            {
                ApplyScaleSuppression(p);
            }
        }
    }

    private void ApplyScaleSuppression(Transform promptTransform)
    {
        if (promptTransform == null) return;

        if (!suppressedPromptScales.ContainsKey(promptTransform))
        {
            // Simpan skala asli sebelum dikecilkan ke 0
            Vector3 originalScale = promptTransform.localScale;
            if (originalScale.sqrMagnitude > 0.0001f)
            {
                suppressedPromptScales[promptTransform] = originalScale;
            }
            else
            {
                suppressedPromptScales[promptTransform] = Vector3.one;
            }
        }

        // Set skala ke 0 agar tidak tampak, namun script pemilik tetap menganggap aktif tanpa error
        promptTransform.localScale = Vector3.zero;
    }

    /// <summary>
    /// Mengembalikan skala prompt lama saat pemain menjauh
    /// </summary>
    private void RestoreSuppressedPrompts()
    {
        if (suppressedPromptScales.Count == 0) return;

        foreach (var pair in suppressedPromptScales)
        {
            if (pair.Key != null)
            {
                pair.Key.localScale = pair.Value;
            }
        }

        suppressedPromptScales.Clear();
    }
    #endregion

    #region Pengecekan UI Penghalang
    /// <summary>
    /// Memeriksa apakah ada UI dialog, mini-game, atau popup informasi yang sedang terbuka
    /// </summary>
    private bool IsAnyBlockingUIOpen()
    {
        if (NPCDialogueUI.IsOpen) return true;
        if (ItemPopupUI.IsOpen) return true;
        if (SuitcaseLockUI.IsOpen) return true;
        if (WireCutMinigameUI.IsOpen) return true;
        if (EngineLockMinigameUI.IsOpen) return true;
        if (GameEndingUI.IsOpen) return true;
        if (DetectiveNotebookUI.IsOpen) return true;
        if (OpeningCutsceneUI.IsPlaying) return true;

        if (playerController != null && playerController.IsMovementLocked) return true;

        return false;
    }
    #endregion

    #region Static Public API
    /// <summary>
    /// Menampilkan prompt interaksi secara manual melalui kode program
    /// </summary>
    public static void ShowPrompt(string actionText = null, Sprite customIcon = null, InteractionCategory category = InteractionCategory.Item)
    {
        manualOverrideActive = true;
        manualActionText = actionText;
        manualCustomSprite = customIcon;
        manualCategory = category;

        if (Instance != null)
        {
            Instance.SetPromptVisible(true, null, actionText, customIcon, category);
        }
    }

    /// <summary>
    /// Menyembunyikan prompt interaksi manual
    /// </summary>
    public static void HidePrompt()
    {
        manualOverrideActive = false;
        manualActionText = null;
        manualCustomSprite = null;

        if (Instance != null)
        {
            Instance.SetPromptVisible(false);
        }
    }
    #endregion

    #region Auto-Bootstrap Runtime
    /// <summary>
    /// Menjamin sistem UI prompt interaksi selalu terpasang otomatis pada Karakter Pemain saat game dimainkan
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoEnsurePromptOnPlayer()
    {
        if (Instance != null) return;

        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        if (player != null)
        {
            PlayerInteractionPromptUI promptUI = player.GetComponent<PlayerInteractionPromptUI>();
            if (promptUI == null)
            {
                promptUI = player.gameObject.AddComponent<PlayerInteractionPromptUI>();
                Debug.Log("[PlayerInteractionPromptUI] Berhasil dipasang otomatis ke Karakter Pemain pada Scene Load.");
            }
        }
    }
    #endregion
}
