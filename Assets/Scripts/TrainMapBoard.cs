using UnityEngine;
using TMPro;

/// <summary>
/// Objek interaktif Papan Peta di dinding Gerbong 1 (Kantin).
/// Pemain dapat memeriksa papan ini untuk melihat susunan gerbong kereta:
/// - Gerbong 1: Kantin & Dapur
/// - Gerbong 2: Penumpang & Koper
/// - Gerbong Mekanik: Panel Listrik & Generator
/// - Gerbong 3: Ruang Kendali Masinis
/// Menyimpan peta ke inventaris tas agar bisa ditinjau kembali kapan saja.
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class TrainMapBoard : MonoBehaviour
{
    [Header("Visual & Ikon")]
    [Tooltip("Gambar denah skematik kereta (Assets/Aset/Peta_Kereta.png)")]
    [SerializeField] private Sprite mapSprite;

    [Header("Informasi Peta")]
    [SerializeField] private string mapTitle = "Denah Rangkaian Kereta No. 427";
    [TextArea(3, 7)]
    [SerializeField] private string mapDescription = 
        "Papan denah arsitektur rangkaian kereta cepat malam No. 427:\n\n" +
        "• Gerbong 1: Kantin & Dapur (Posisi Kamu saat ini)\n" +
        "• Gerbong 2: Ruang Penumpang & Koper Kulit Misterius\n" +
        "• Gerbong Mekanik: Ruang Generator & Panel Kontrol Listrik\n" +
        "• Gerbong 3: Ruang Kendali Masinis (Lokomotif Paling Depan)\n\n" +
        "💡 Catatan Penting: Ruang Masinis terkunci rapat di ujung depan dan dijaga ketat di balik Gerbong Mekanik.";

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

    private void Update()
    {
        if (!isPlayerNearby) return;

        // Cegah interaksi jika pop-up dialog lain sedang aktif
        if (ItemPopupUI.IsOpen || NPCDialogueUI.IsOpen || SuitcaseLockUI.IsOpen) return;

        if (Input.GetKeyDown(interactKey))
        {
            InspectMap();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isPlayerNearby = true;
            if (interactionPrompt != null)
            {
                if (promptTMP != null) promptTMP.text = "[E] Lihat Peta Kereta";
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
    /// Membuka tampilan pop-up denah peta dan menyimpannya ke inventaris tas
    /// </summary>
    public void InspectMap()
    {
        EnsureSprite();

        // 1. Simpan salinan peta ke tas pemain agar bisa dilihat kapan saja
        if (InventoryUI.Instance != null)
        {
            InventoryUI.Instance.AddItem(mapTitle, mapDescription, mapSprite);
        }

        // 2. Tampilkan pop-up gambar peta di tengah layar
        ItemPopupUI.Show(mapTitle, mapDescription, mapSprite);

        Debug.Log("[TrainMapBoard] Pemain memeriksa Papan Peta Kereta!");
    }

    private void EnsureSprite()
    {
#if UNITY_EDITOR
        if (mapSprite == null)
        {
            mapSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Peta_Kereta.png");
        }
#endif
        if (spriteRenderer != null && mapSprite != null)
        {
            spriteRenderer.sprite = mapSprite;
        }
    }

    private bool IsPlayer(Collider2D col)
    {
        return col.CompareTag("Player") || col.GetComponent<PlayerController2D>() != null;
    }
}
