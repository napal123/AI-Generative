using UnityEngine;
using TMPro;

/// <summary>
/// Objek interaktif Pintu Ruang Kendali Masinis (Gerbong 3) di ujung kanan Gerbong 2.
/// Mengatur akses pemain ke fase akhir (Fase 3):
/// 1. Jika Kondektur masih berjaga (isConductorLured == false):
///    Pemain ditolak / diperingatkan bahwa pos jaga masih dikawal ketat.
/// 2. Jika Kondektur sudah terpancing (isConductorLured == true) tetapi belum punya Kunci (hasEngineKey == false):
///    Pemain diberitahu bahwa pintu baja terkunci dengan silinder khusus dan butuh Kunci Masinis dari koper.
/// 3. Jika Kondektur sudah terpancing dan pemain punya Kunci Masinis (hasEngineKey == true):
///    Membuka Mini-Game 2 (EngineLockMinigameUI) untuk memasukkan dan memutar kunci silinder.
/// 4. Jika gembok telah dibuka (isEngineDoorUnlocked == true):
///    Pemain dapat masuk ke ruang kendali dan memicu Layar Ending Kemenangan (GameEndingUI).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class EngineDoorObject : MonoBehaviour
{
    public static EngineDoorObject Instance { get; private set; }

    [Header("Identitas & Visual Pintu")]
    [Tooltip("Sprite penanda visual pintu atau gembok masinis (opsional)")]
    [SerializeField] private Sprite doorSprite;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Interaksi & Tombol")]
    [Tooltip("Tombol interaksi (default: E)")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private GameObject interactionPrompt;
    [SerializeField] private TextMeshPro promptTMP;

    [Header("Dialog Penolakan")]
    [TextArea(2, 4)]
    [SerializeField] private string[] guardedDialogue = new string[]
    {
        "Kondektur sedang berjaga ketat tepat di depan pintu ini!",
        "Kamu tidak bisa mendekat sebelum mencari cara untuk mengalihkan perhatiannya ke gerbong lain!"
    };

    [TextArea(2, 4)]
    [SerializeField] private string[] missingFlashlightDialogue = new string[]
    {
        "Kondisi sekitar pintu masinis gelap gulita akibat listrik gerbong padam!",
        "Kamu membutuhkan SENTER dari penumpang di Gerbong 2 untuk melihat gagang pintu dan mencari lubang kuncinya!"
    };

    [TextArea(2, 4)]
    [SerializeField] private string[] missingKeyDialogue = new string[]
    {
        "Pintu baja Ruang Kendali Masinis terkunci rapat dengan slot silinder khusus bertuliskan 'CAB-3'.",
        "Kamu membutuhkan KUNCI MASINIS (Engine Key) dari koper misterius untuk membuka pintu ini!"
    };

    [TextArea(2, 4)]
    [SerializeField] private string[] doorUnlockedDialogue = new string[]
    {
        "Mekanisme silinder telah terbuka! Pintu Ruang Kendali Masinis tidak terkunci lagi.",
        "Masuk ke dalam dan tarik tuas rem darurat sebelum jam berdentang 00:00!"
    };

    private bool isPlayerNearby = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        if (interactionPrompt != null)
        {
            if (promptTMP == null) promptTMP = interactionPrompt.GetComponentInChildren<TextMeshPro>();
            interactionPrompt.SetActive(false);
        }
    }

    private void Start()
    {
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset += HandleLoopReset;
            GameProgressionManager.Instance.OnEngineDoorUnlockedChanged += HandleDoorUnlockedState;
        }
    }

    private void OnDestroy()
    {
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset -= HandleLoopReset;
            GameProgressionManager.Instance.OnEngineDoorUnlockedChanged -= HandleDoorUnlockedState;
        }
    }

    private void Update()
    {
        if (!isPlayerNearby) return;

        // Cegah interaksi jika pop-up lain sedang aktif
        if (ItemPopupUI.IsOpen || NPCDialogueUI.IsOpen || SuitcaseLockUI.IsOpen || 
            WireCutMinigameUI.IsOpen || EngineLockMinigameUI.IsOpen || GameEndingUI.IsOpen)
        {
            if (interactionPrompt != null && interactionPrompt.activeSelf)
            {
                interactionPrompt.SetActive(false);
            }
            return;
        }

        UpdatePromptDisplay();

        if (Input.GetKeyDown(interactKey))
        {
            InteractWithDoor();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isPlayerNearby = true;
            UpdatePromptDisplay();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isPlayerNearby = false;
            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(false);
            }
        }
    }

    private bool IsPlayer(Collider2D other)
    {
        if (other == null) return false;
        return other.CompareTag("Player") || other.GetComponent<PlayerController2D>() != null;
    }

    /// <summary>
    /// Memperbarui teks floating prompt secara kontekstual sesuai status progres
    /// </summary>
    public void UpdatePromptDisplay()
    {
        if (interactionPrompt == null) return;

        bool isLured = GameProgressionManager.Instance != null && GameProgressionManager.Instance.isConductorLured;
        bool hasKey = GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasEngineKey;
        bool hasFlashlight = GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasFlashlight;
        bool isUnlocked = GameProgressionManager.Instance != null && GameProgressionManager.Instance.isEngineDoorUnlocked;

        string promptText = "[E] Pintu Ruang Masinis";
        Color promptColor = Color.yellow;

        if (!isLured)
        {
            promptText = "[E] Terhalang Kondektur";
            promptColor = new Color(1f, 0.4f, 0.4f, 1f); // Merah peringatan
        }
        else if (!hasFlashlight)
        {
            promptText = "[E] Gelap Gulita (Butuh Senter)";
            promptColor = new Color(0.65f, 0.65f, 0.75f, 1f); // Abu-abu gelap
        }
        else if (!hasKey)
        {
            promptText = "[E] Pintu Terkunci (Butuh Kunci Masinis)";
            promptColor = new Color(1f, 0.75f, 0.2f, 1f); // Oranye
        }
        else if (!isUnlocked)
        {
            promptText = "[E] Cari Lubang Kunci (Gunakan Senter)";
            promptColor = new Color(0.4f, 0.95f, 0.5f, 1f); // Hijau siap
        }
        else
        {
            promptText = "[E] Masuk Ruang Kendali Masinis";
            promptColor = new Color(0.3f, 0.9f, 1f, 1f); // Cyan
        }

        if (promptTMP != null)
        {
            promptTMP.text = promptText;
            promptTMP.color = promptColor;
        }

        interactionPrompt.SetActive(true);
    }

    /// <summary>
    /// Mengeksekusi interaksi pintu saat pemain menekan tombol E
    /// </summary>
    public void InteractWithDoor()
    {
        bool isLured = GameProgressionManager.Instance != null && GameProgressionManager.Instance.isConductorLured;
        bool hasKey = GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasEngineKey;
        bool hasFlashlight = GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasFlashlight;
        bool isUnlocked = GameProgressionManager.Instance != null && GameProgressionManager.Instance.isEngineDoorUnlocked;

        // 1. Jika Kondektur masih berjaga
        if (!isLured)
        {
            NPCDialogueUI.Show("Pintu Ruang Kendali Masinis", guardedDialogue, doorSprite);
            return;
        }

        // 2. Jika belum punya Senter
        if (!hasFlashlight)
        {
            NPCDialogueUI.Show("Pintu Ruang Kendali Masinis", missingFlashlightDialogue, doorSprite);
            return;
        }

        // 3. Jika Kondektur sudah pergi tapi belum punya Kunci Masinis
        if (!hasKey)
        {
            NPCDialogueUI.Show("Pintu Ruang Kendali Masinis", missingKeyDialogue, doorSprite);
            return;
        }

        // 4. Jika punya Senter & Kunci tapi gembok belum dibuka -> Buka Mini-Game Senter
        if (!isUnlocked)
        {
            if (interactionPrompt != null) interactionPrompt.SetActive(false);

            if (EngineLockMinigameUI.Instance != null)
            {
                EngineLockMinigameUI.Instance.OpenMinigameUI();
            }
            else
            {
                EngineLockMinigameUI minigame = FindObjectOfType<EngineLockMinigameUI>(true);
                if (minigame != null) minigame.OpenMinigameUI();
                else
                {
                    Debug.LogWarning("[EngineDoorObject] EngineLockMinigameUI tidak ditemukan di Scene!");
                }
            }
            return;
        }

        // 4. Jika sudah terbuka -> Masuk ke Ruang Masinis & Pemicu Ending Sequence!
        if (interactionPrompt != null) interactionPrompt.SetActive(false);

        if (GameEndingUI.Instance != null)
        {
            GameEndingUI.Instance.TriggerEndingSequence();
        }
        else
        {
            GameEndingUI ending = FindObjectOfType<GameEndingUI>(true);
            if (ending != null) ending.TriggerEndingSequence();
            else
            {
                Debug.LogWarning("[EngineDoorObject] GameEndingUI tidak ditemukan di Scene!");
            }
        }
    }

    private void HandleDoorUnlockedState(bool unlocked)
    {
        if (isPlayerNearby)
        {
            UpdatePromptDisplay();
        }
    }

    private void HandleLoopReset()
    {
        if (isPlayerNearby)
        {
            UpdatePromptDisplay();
        }
        else if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }
    }
}
