using UnityEngine;
using TMPro;

/// <summary>
/// Objek interaktif Gunting Dapur di Gerbong 1 (Kantin).
/// Pemain dapat mengambil gunting ini untuk dimasukkan ke inventaris
/// dan nantinya digunakan untuk memotong kabel di Gerbong Mekanik (Mini-game 1).
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class ScissorItem : MonoBehaviour
{
    [Header("Visual & Ikon")]
    [Tooltip("Sprite visual gunting di dunia game dan inventaris (Assets/Aset/Gunting.png)")]
    [SerializeField] private Sprite scissorSprite;

    [Header("Detail Inventaris")]
    [SerializeField] private string itemName = "Gunting Dapur";
    [TextArea(2, 5)]
    [SerializeField] private string itemDescription = 
        "Gunting utilitas berbilah baja tajam dengan gagang kuningan dari dapur kantin kereta.\n\n" +
        "Bilahnya cukup kokoh untuk memotong tali, kawat pengaman, atau kabel listrik.";

    [Header("Interaksi")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private GameObject interactionPrompt;
    [SerializeField] private TextMeshPro promptTMP;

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

        EnsureSprite();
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

    private void UpdatePromptText()
    {
        if (promptTMP != null)
        {
            bool canCollect = GameProgressionManager.Instance == null || GameProgressionManager.Instance.CanCollectScissors;
            promptTMP.text = canCollect ? "[E] Ambil Gunting Dapur" : "[E] Periksa Gunting";
        }
    }

    private void Update()
    {
        if (!isPlayerNearby) return;

        // Cegah interaksi jika pop-up dialog lain sedang aktif
        if (ItemPopupUI.IsOpen || NPCDialogueUI.IsOpen || SuitcaseLockUI.IsOpen) return;

        if (Input.GetKeyDown(interactKey))
        {
            bool canCollect = GameProgressionManager.Instance == null || GameProgressionManager.Instance.CanCollectScissors;
            if (!canCollect)
            {
                ItemPopupUI.Show(itemName, 
                    
                    "Saat ini aku belum membutuhkannya. Biarkan tetap berada di atas meja.");
                return;
            }

            CollectScissor();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isPlayerNearby = true;
            UpdatePromptText();

            if (interactionPrompt != null)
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

    /// <summary>
    /// Logika pengambilan item Gunting ke dalam tas pemain
    /// </summary>
    public void CollectScissor()
    {
        EnsureSprite();

        // 1. Simpan ke inventaris tas di kiri bawah
        if (InventoryUI.Instance != null)
        {
            InventoryUI.Instance.AddItem(itemName, itemDescription, scissorSprite);
        }

        // 2. Set flag logic pada manager
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.SetScissorCollected(true);
        }

        // 3. Tampilkan pop-up informasi item
        ItemPopupUI.Show(itemName, itemDescription, scissorSprite);

        // 4. Sembunyikan objek gunting dari meja kantin
        if (interactionPrompt != null) interactionPrompt.SetActive(false);
        gameObject.SetActive(false);

        Debug.Log("[ScissorItem] Pemain berhasil mengambil Gunting Dapur!");
    }

    /// <summary>
    /// Saat loop reset ke jam 11:00, munculkan kembali gunting di meja kantin
    /// </summary>
    private void HandleLoopReset()
    {
        gameObject.SetActive(true);
        isPlayerNearby = false;
        if (interactionPrompt != null) interactionPrompt.SetActive(false);
    }

    private void EnsureSprite()
    {
#if UNITY_EDITOR
        if (scissorSprite == null)
        {
            scissorSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Gunting.png");
        }
#endif
        if (spriteRenderer != null && scissorSprite != null)
        {
            spriteRenderer.sprite = scissorSprite;
        }
    }

    private bool IsPlayer(Collider2D col)
    {
        return col.CompareTag("Player") || col.GetComponent<PlayerController2D>() != null;
    }
}
