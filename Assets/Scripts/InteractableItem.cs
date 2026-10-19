using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using TMPro;

/// <summary>
/// Komponen Modular Universal untuk Seluruh Interaksi Barang & Petunjuk:
/// Cukup pasang script ini ke barang/objek mana saja di dalam game:
/// (Koran, Poster Rute, Tumbler, Kunci, Buku Catatan, dll.)
/// 
/// Fitur:
/// - Mengatur Nama, Deskripsi/Petunjuk, dan Gambar Ilustrasi langsung di Inspector.
/// - Mode Interaksi:
///   1. InspectOnly: Hanya dibaca/diperiksa (barang tetap ada di dunia, misal poster di dinding).
///   2. PickupToInventory: Diambil & disimpan ke tas/inventaris (barang di dunia menghilang).
/// - Otomatis memunculkan teks petunjuk melayang '[E] Periksa' / '[E] Ambil' di atas objek.
/// - Terintegrasi mulus dengan panel modular ItemPopupUI!
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class InteractableItem : MonoBehaviour
{
    public enum ItemInteractionMode
    {
        [Tooltip("Hanya membaca / memeriksa petunjuk di tempat (barang tidak hilang, misal poster/papan)")]
        InspectOnly,

        [Tooltip("Diambil dan disimpan ke inventaris pemain (barang di dunia menghilang, misal koran/kunci)")]
        PickupToInventory
    }

    [Header("Informasi Barang & Petunjuk")]
    [Tooltip("Judul atau nama barang yang tampil di kartu pop-up")]
    [SerializeField] private string itemName = "Petunjuk: Koran Misterius";

    [TextArea(3, 8)]
    [Tooltip("Isi teks penjelasan, berita, atau petunjuk yang dibaca oleh pemain")]
    [SerializeField] private string itemDescription = "Koran harian yang tertinggal di atas meja gerbong.\n\nTerdapat berita mengenai misteri hilangnya kereta beberapa tahun silam...";

    [Tooltip("Gambar/Foto barang yang tampil di pop-up inspeksi (close-up). Jika kosong, otomatis mengambil gambar dari SpriteRenderer objek ini.")]
    [SerializeField] private Sprite itemIllustration;

    [Header("Mode Interaksi")]
    [Tooltip("Pilih apakah barang ini hanya diperiksa atau bisa diambil ke inventaris")]
    [SerializeField] private ItemInteractionMode interactionMode = ItemInteractionMode.InspectOnly;

    [Tooltip("Tombol keyboard untuk berinteraksi")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Tooltip("Pemain harus menekan tombol untuk interaksi (jika uncheck, otomatis terbuka saat disentuh)")]
    [SerializeField] private bool requireButtonPress = true;

    [Tooltip("Jika dicentang, salinan informasi/petunjuk barang ini akan otomatis masuk ke tas inventaris")]
    [SerializeField] private bool addToInventoryOnInspect = false;

    [Header("Petunjuk Tombol Melayang")]
    [Tooltip("Teks melayang di atas barang saat pemain mendekat")]
    [SerializeField] private string promptText = "[E] Periksa";

    [Tooltip("Jarak ketinggian teks melayang di atas barang")]
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 1.0f, 0f);

    [SerializeField] private GameObject interactionPrompt;

    [Header("Event Tambahan (Opsional)")]
    [Tooltip("Aksi yang dipanggil saat pemain pertama kali berinteraksi")]
    public UnityEvent onInteracted;

    [Tooltip("Aksi yang dipanggil tepat setelah pop-up ditutup")]
    public UnityEvent onPopupClosed;

    // State Internal
    private bool isPlayerNearby = false;

    private void Awake()
    {
        // Pastikan Collider2D menjadi sensor trigger
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        // Ambil fallback gambar dari SpriteRenderer jika slot kosong
        if (itemIllustration == null)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                itemIllustration = sr.sprite;
            }
        }

        EnsureInteractionPrompt();
        if (interactionPrompt != null) interactionPrompt.SetActive(false);
    }

    private void Start()
    {
        EnsureInteractionPrompt();
    }

    private void Update()
    {
        if (!isPlayerNearby) return;

        // Cegah interaksi jika UI pop-up lain atau dialog sedang terbuka
        if (ItemPopupUI.IsOpen || NPCDialogueUI.IsOpen || SuitcaseLockUI.IsOpen) return;

        if (requireButtonPress && Input.GetKeyDown(interactKey))
        {
            Interact();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isPlayerNearby = true;
            if (interactionPrompt != null && !ItemPopupUI.IsOpen && !NPCDialogueUI.IsOpen)
            {
                interactionPrompt.SetActive(true);
            }

            if (!requireButtonPress)
            {
                Interact();
            }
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

    /// <summary>
    /// Menjalankan interaksi membuka pop-up secara modular
    /// </summary>
    public void Interact()
    {
        if (interactionPrompt != null) interactionPrompt.SetActive(false);

        onInteracted?.Invoke();

        Sprite iconToShow = itemIllustration;
        if (iconToShow == null)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) iconToShow = sr.sprite;
        }

        Debug.Log($"[InteractableItem] Pemain berinteraksi dengan: {itemName} (Mode: {interactionMode})");

        ItemPopupUI.Show(itemName, itemDescription, iconToShow, () =>
        {
            HandlePopupClosed(iconToShow);
        });
    }

    private void HandlePopupClosed(Sprite icon)
    {
        onPopupClosed?.Invoke();

        if (interactionMode == ItemInteractionMode.PickupToInventory)
        {
            // Masukkan ke inventaris pemain
            InventoryUI inventory = InventoryUI.Instance ?? FindObjectOfType<InventoryUI>(true);
            if (inventory != null)
            {
                inventory.AddItem(itemName, itemDescription, icon);
            }

            // Sembunyikan atau hilangkan objek ini dari dunia game
            if (NPC2Manager.Instance != null)
            {
                NPC2Manager.Instance.CollectNewspaperClue();
            }
            if (GameProgressionManager.Instance != null)
            {
                GameProgressionManager.Instance.SetNPC1NoteRead(true);
            }

            gameObject.SetActive(false);
        }
        else
        {
            if (addToInventoryOnInspect)
            {
                InventoryUI inventory = InventoryUI.Instance ?? FindObjectOfType<InventoryUI>(true);
                if (inventory != null)
                {
                    inventory.AddItem(itemName, itemDescription, icon);
                }
            }

            // Jika hanya inspeksi dan pemain masih di dekat barang, aktifkan kembali prompt
            if (isPlayerNearby && interactionPrompt != null)
            {
                interactionPrompt.SetActive(true);
            }
        }
    }

    private void EnsureInteractionPrompt()
    {
        if (interactionPrompt != null) return;

        Transform pChild = transform.Find("Prompt_Text") ?? transform.Find("Prompt");
        if (pChild != null)
        {
            interactionPrompt = pChild.gameObject;
            TextMeshPro existingTMP = interactionPrompt.GetComponent<TextMeshPro>();
            if (existingTMP != null) existingTMP.text = promptText;
            return;
        }

        GameObject promptObj = new GameObject("Prompt_Text");
        promptObj.transform.SetParent(transform, false);
        promptObj.transform.localPosition = promptOffset;

        TextMeshPro tmp = promptObj.AddComponent<TextMeshPro>();
        tmp.text = promptText;
        tmp.fontSize = 3.5f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.95f, 0.5f, 1f);

        MeshRenderer mr = promptObj.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 10;

        promptObj.SetActive(false);
        interactionPrompt = promptObj;
    }

    private bool IsPlayer(Collider2D col)
    {
        return col.CompareTag("Player") ||
               col.GetComponent<PlayerController2D>() != null ||
               col.GetComponentInParent<PlayerController2D>() != null;
    }
}
