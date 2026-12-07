using UnityEngine;
using TMPro;

/// <summary>
/// Karakter NPC 3 (Penumpang Terpelajar Berkacamata) di Gerbong 2.
/// Memberikan petunjuk tentang gelagat aneh kereta serta memberikan
/// item Senter (Flashlight) kepada pemain saat koper berhasil dibuka.
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class NPC3Passenger : MonoBehaviour
{
    [Header("Identitas & Visual")]
    [SerializeField] private string characterName = "Penumpang Berkacamata";
    [Tooltip("Sprite visual karakter di scene")]
    [SerializeField] private Sprite characterSprite;
    [Tooltip("Foto portrait untuk kotak dialog (Assets/Aset/Group 10 (2).png)")]
    [SerializeField] private Sprite dialoguePortrait;

    [Header("Item Hadiah: Senter Logam")]
    [SerializeField] private Sprite flashlightIcon;
    [SerializeField] private string flashlightName = "Senter Logam";
    [TextArea(2, 5)]
    [SerializeField] private string flashlightDesc = 
        "Senter genggam kuningan kuno pemberian penumpang di Gerbong 2.\n\n" +
        "Berguna untuk menerangi area gelap pekat saat terjadi pemadaman listrik di gerbong depan.";

    [Header("Pop-up Saat Senter Diberikan")]
    [Tooltip("Judul pop-up saat menerima senter")]
    [SerializeField] private string popupTitle = "Mendapatkan Senter Logam!";
    [TextArea(2, 5)]
    [Tooltip("Isi deskripsi pop-up saat menerima senter")]
    [SerializeField] private string popupMessage = 
        "Penumpang di Gerbong 2 memberikan sebuah senter kuningan antik yang ditemukan di bawah kursi.\n\n" +
        "Petunjuk: Senter ini dapat digunakan untuk menembus kegelapan pekat di gerbong depan.";

    [Header("Dialog: Sebelum Koper Dibuka")]
    [TextArea(2, 4)]
    [SerializeField] private string[] normalDialogue = new string[]
    {
        "Permisi, Mas... Rasanya ada yang sangat aneh dengan perjalanan malam ini.",
        "Kereta ini melaju terlalu kencang dan tidak berhenti di stasiun mana pun.",
        "Kondektur juga terlihat sangat tegang dan mondar-mandir menjaga pintu depan gerbong."
    };

    [Header("Dialog: Memberikan Senter (Saat Koper Selesai / Ada Kunci)")]
    [TextArea(2, 4)]
    [SerializeField] private string[] giveFlashlightDialogue = new string[]
    {
        "Tunggu sebentar, Mas... Kamu baru saja membuka koper kulit itu dan mengambil Kunci Masinis kan?!",
        "Syukurlah... akhirnya ada orang yang bertindak! Aku curiga masinis kita sedang dalam bahaya di lokomotif depan.",
        "Di ruang mekanik dan kabin depan sangat gelap gulita. Aku menemukan senter ini di bawah kursi, ambillah!"
    };

    [Header("Dialog: Setelah Memiliki Senter")]
    [TextArea(2, 4)]
    [SerializeField] private string[] afterFlashlightDialogue = new string[]
    {
        "Gunakan senter itu dengan hati-hati, Mas.",
        "Waspadalah terhadap Kondektur yang berpatroli jika kamu hendak menuju ke ruang depan!"
    };

    [Header("Interaksi")]
    [SerializeField] private KeyCode talkKey = KeyCode.E;
    [SerializeField] private GameObject interactionPrompt;
    [SerializeField] private TextMeshPro promptTMP;

    private bool isPlayerNearby = false;
    private bool hasGivenFlashlight = false;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        if (interactionPrompt != null)
        {
            if (promptTMP == null) promptTMP = interactionPrompt.GetComponentInChildren<TextMeshPro>();
            interactionPrompt.SetActive(false);
        }

        EnsureSprites();
    }

    private void Start()
    {
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset += HandleLoopReset;
        }
        else if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.OnLoopResetTriggered += (r) => HandleLoopReset();
        }
    }

    private void OnDestroy()
    {
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset -= HandleLoopReset;
        }
    }

    private void Update()
    {
        if (!isPlayerNearby) return;

        // Cegah interaksi jika pop-up dialog atau modal lain sedang aktif
        if (MainMenuUI.IsOpen || OpeningCutsceneUI.IsPlaying || GameEndingUI.IsOpen ||
            ItemPopupUI.IsOpen || NPCDialogueUI.IsOpen || SuitcaseLockUI.IsOpen ||
            WireCutMinigameUI.IsOpen || EngineLockMinigameUI.IsOpen ||
            DetectiveNotebookUI.IsOpen || StealthHideManager.IsHiding)
            return;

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
            if (interactionPrompt != null)
            {
                if (promptTMP != null) promptTMP.text = "[E] Bicara";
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

    public void TalkToNPC()
    {
        EnsureSprites();
        Sprite portrait = dialoguePortrait ?? characterSprite;

        bool hasFlashlight = (GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasFlashlight) || hasGivenFlashlight;
        bool hasKey = (GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasEngineKey) ||
                      (NPC2Manager.Instance != null && (NPC2Manager.Instance.hasClue1 || NPC2Manager.Instance.isNPC2Solved));

        // 1. Jika sudah pernah diberi senter
        if (hasFlashlight)
        {
            NPCDialogueUI.Show(characterName, afterFlashlightDialogue, portrait);
            return;
        }

        // 2. Jika pemain sudah mendapatkan kunci masinis dari koper -> Berikan Senter!
        if (hasKey && !hasGivenFlashlight)
        {
            NPCDialogueUI.Show(characterName, giveFlashlightDialogue, portrait, null, () =>
            {
                GiveFlashlight();
            });
            return;
        }

        // 3. Dialog biasa sebelum koper terbuka
        NPCDialogueUI.Show(characterName, normalDialogue, portrait);
    }

    private void GiveFlashlight()
    {
        hasGivenFlashlight = true;

        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.SetFlashlightCollected(true);
        }

        if (InventoryUI.Instance != null)
        {
            InventoryUI.Instance.AddItem(flashlightName, flashlightDesc, flashlightIcon);
        }

        ItemPopupUI.Show(popupTitle, popupMessage, flashlightIcon);

        Debug.Log("[NPC3Passenger] NPC 3 berhasil memberikan item Senter kepada pemain!");
    }

    public void ResetForNewLoop(bool ensureActive = true)
    {
        if (ensureActive && !gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        hasGivenFlashlight = false;
        isPlayerNearby = false;
        if (interactionPrompt != null) interactionPrompt.SetActive(false);
        EnsureSprites();
    }

    private void HandleLoopReset()
    {
        ResetForNewLoop(false);
    }

    private void EnsureSprites()
    {
#if UNITY_EDITOR
        if (dialoguePortrait == null)
        {
            dialoguePortrait = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Group 10 (2).png");
        }
        if (characterSprite == null)
        {
            characterSprite = dialoguePortrait;
        }
        if (flashlightIcon == null)
        {
            flashlightIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Senter.png");
        }
#endif
        if (spriteRenderer != null && characterSprite != null)
        {
            spriteRenderer.sprite = characterSprite;
        }
    }

    private bool IsPlayer(Collider2D col)
    {
        return col.CompareTag("Player") || col.GetComponent<PlayerController2D>() != null;
    }
}
