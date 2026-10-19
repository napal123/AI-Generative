using UnityEngine;
using TMPro;

/// <summary>
/// Objek interaktif Panel Listrik di Ruang Mekanik (Gerbong Mekanik).
/// Memerlukan item Gunting dari Gerbong 1 untuk membuka panel dan memicu Mini-Game 1: Potong Kabel.
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class ElectricalPanelObject : MonoBehaviour
{
    [Header("Visual Panel")]
    [Tooltip("Sprite panel saat normal")]
    [SerializeField] private Sprite panelSprite;
    [Tooltip("Sprite panel saat kabel sudah putus (opsional)")]
    [SerializeField] private Sprite panelCutSprite;

    [Header("Interaksi")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private GameObject interactionPrompt;
    [SerializeField] private TextMeshPro promptTMP;

    [Header("Teks Petunjuk / Prompt Melayang")]
    [Tooltip("Teks prompt melayang saat pemain belum mengambil gunting")]
    [SerializeField] private string promptNeedTool = "[E] Panel Listrik (Butuh Gunting)";
    [Tooltip("Teks prompt melayang saat siap membuka panel & potong kabel")]
    [SerializeField] private string promptReady = "[E] Buka Panel & Potong Kabel";
    [Tooltip("Teks prompt melayang saat kabel sudah dipotong")]
    [SerializeField] private string promptPowerCut = "[E] Panel Listrik (Kabel Putus)";

    [Header("Pop-up Saat Belum Punya Gunting")]
    [Tooltip("Judul pop-up saat belum punya gunting")]
    [SerializeField] private string needToolPopupTitle = "Panel Terkunci Kawat Pengaman";
    [TextArea(2, 5)]
    [Tooltip("Isi pesan pop-up saat pemain belum punya gunting")]
    [SerializeField] private string needToolPopupMessage = "Kamu membutuhkan alat pemotong tajam seperti Gunting untuk membukanya!";

    [Header("Pop-up Saat Listrik Sudah Padam (Offline)")]
    [Tooltip("Judul pop-up saat kabel sudah putus")]
    [SerializeField] private string offlinePopupTitle = "Panel Listrik (Offline)";
    [TextArea(2, 5)]
    [Tooltip("Isi pesan pop-up saat kabel sudah putus")]
    [SerializeField] private string offlinePopupMessage = "Kabel generator utama telah terputus rapi.";

    private bool isPlayerNearby = false;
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

        EnsureVisual();
    }

    private void Start()
    {
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset += HandleLoopReset;
            GameProgressionManager.Instance.OnPowerCutStateChanged += HandlePowerCutChanged;
        }
    }

    private void OnDestroy()
    {
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset -= HandleLoopReset;
            GameProgressionManager.Instance.OnPowerCutStateChanged -= HandlePowerCutChanged;
        }
    }

    private void Update()
    {
        if (!isPlayerNearby) return;

        // Cegah interaksi jika pop-up dialog lain sedang aktif
        if (ItemPopupUI.IsOpen || NPCDialogueUI.IsOpen || SuitcaseLockUI.IsOpen || WireCutMinigameUI.IsOpen) return;

        UpdatePromptText();

        if (Input.GetKeyDown(interactKey))
        {
            InteractWithPanel();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isPlayerNearby = true;
            UpdatePromptText();
            if (interactionPrompt != null) interactionPrompt.SetActive(true);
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

    private void UpdatePromptText()
    {
        if (promptTMP == null) return;

        bool isPowerCut = GameProgressionManager.Instance != null && GameProgressionManager.Instance.isPowerCut;
        bool hasScissor = GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasScissor;

        if (isPowerCut)
        {
            promptTMP.text = promptPowerCut;
        }
        else if (!hasScissor)
        {
            promptTMP.text = promptNeedTool;
        }
        else
        {
            promptTMP.text = promptReady;
        }
    }

    public void InteractWithPanel()
    {
        bool isPowerCut = GameProgressionManager.Instance != null && GameProgressionManager.Instance.isPowerCut;
        bool hasScissor = GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasScissor;

        // 1. Jika listrik sudah padam
        if (isPowerCut)
        {
            ItemPopupUI.Show(offlinePopupTitle, offlinePopupMessage);
            return;
        }

        // 2. Jika belum memiliki Gunting dari Gerbong 1
        if (!hasScissor)
        {
            ItemPopupUI.Show(needToolPopupTitle, needToolPopupMessage);
            return;
        }

        // 3. Jika memiliki Gunting -> Buka Mini-Game 1: Potong Kabel!
        OpenWireCutPuzzle();
    }

    private void OpenWireCutPuzzle()
    {
        WireCutMinigameUI lockUI = WireCutMinigameUI.Instance ?? FindObjectOfType<WireCutMinigameUI>(true);
        if (lockUI != null)
        {
            lockUI.OpenMinigameUI(OnCutSuccess);
        }
        else
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas != null)
            {
                lockUI = canvas.gameObject.AddComponent<WireCutMinigameUI>();
                lockUI.BuildMinigameUIAutomatically();
                lockUI.OpenMinigameUI(OnCutSuccess);
            }
            else
            {
                Debug.LogWarning("[ElectricalPanelObject] WireCutMinigameUI dan Canvas tidak ditemukan di Scene!");
            }
        }
    }

    private void OnCutSuccess()
    {
        UpdateVisualState();
        UpdatePromptText();
    }

    private void HandlePowerCutChanged(bool cut)
    {
        UpdateVisualState();
    }

    private void HandleLoopReset()
    {
        UpdateVisualState();
        isPlayerNearby = false;
        if (interactionPrompt != null) interactionPrompt.SetActive(false);
    }

    private void UpdateVisualState()
    {
        if (spriteRenderer == null) return;

        bool isPowerCut = GameProgressionManager.Instance != null && GameProgressionManager.Instance.isPowerCut;
        if (isPowerCut && panelCutSprite != null)
        {
            spriteRenderer.sprite = panelCutSprite;
        }
        else if (panelSprite != null)
        {
            spriteRenderer.sprite = panelSprite;
        }
    }

    private void EnsureVisual()
    {
#if UNITY_EDITOR
        if (panelSprite == null)
        {
            panelSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Group 1 (7).png");
        }
#endif
        if (spriteRenderer != null && panelSprite != null)
        {
            spriteRenderer.sprite = panelSprite;
        }
    }

    private bool IsPlayer(Collider2D col)
    {
        return col.CompareTag("Player") || col.GetComponent<PlayerController2D>() != null;
    }
}
