using UnityEngine;
using TMPro;

/// <summary>
/// Komponen yang dipasang pada barang di atas meja agar bisa diambil oleh pemain.
/// Memicu pop-up UI saat pemain mendekat dan menekan tombol (atau saat bersentuhan).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PickupItem : MonoBehaviour
{
    [Header("Informasi Barang")]
    [Tooltip("Nama/Judul barang yang akan tampil di judul pop-up")]
    [SerializeField] private string itemName = "Petunjuk 1: Koran Misterius";

    [TextArea(3, 6)]
    [Tooltip("Isi pesan atau deskripsi barang yang akan dibaca oleh pemain")]
    [SerializeField] private string itemDescription = "Koran bertanggal lama 'Daily Newes' yang tertinggal di atas meja gerbong.\n\nJudul Utama: 'MYSTERY TRAIN DISAPPEARANCE - LAST SEEN POLICE SEARCH'. Berita mengenai hilangnya sebuah kereta ekspres secara misterius beberapa tahun silam...";

    [Tooltip("Ikon/Gambar barang untuk pop-up (opsional, jika kosong otomatis mengambil gambar dari SpriteRenderer objek ini)")]
    [SerializeField] private Sprite itemIcon;

    [Header("Referensi Pop-up UI (Opsional)")]
    [Tooltip("Panel pop-up khusus untuk barang ini (misal Popup_Petunjuk1_Koran). Jika kosong, mencari ItemPopupUI di Scene")]
    [SerializeField] private ItemPopupUI customPopupUI;

    [Header("Interaksi")]
    [Tooltip("Jika dicentang, pemain harus menekan tombol untuk mengambil. Jika uncheck, langsung terambil saat disentuh")]
    [SerializeField] private bool requireButtonPress = true;

    [Tooltip("Tombol untuk berinteraksi / mengambil barang")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Tooltip("Objek petunjuk tombol (misal teks '[E] Ambil') yang muncul saat pemain dekat")]
    [SerializeField] private GameObject interactionPrompt;

    private bool isPlayerNearby = false;

    public string ItemName { get => itemName; set => itemName = value; }
    public string ItemDescription { get => itemDescription; set => itemDescription = value; }
    public Sprite ItemIcon { get => itemIcon; set => itemIcon = value; }

    public void SetItemInfo(string name, string description, Sprite icon)
    {
        this.itemName = name;
        this.itemDescription = description;
        this.itemIcon = icon;
    }

    public void SetCustomPopup(ItemPopupUI popup)
    {
        this.customPopupUI = popup;
    }

    private void Awake()
    {
        // Pastikan Collider2D berfungsi sebagai trigger sensor
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        EnsureInteractionPrompt();

        // Sembunyikan prompt interaksi di awal
        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }

        // Otomatis pasang icon dari SpriteRenderer jika belum terpasang
        EnsureIconFromRenderer();
    }

    private void Start()
    {
        EnsureInteractionPrompt();
        EnsureIconFromRenderer();
    }

    private TextMeshPro promptTMP;

    private void EnsureInteractionPrompt()
    {
        if (interactionPrompt == null)
        {
            Transform pChild = transform.Find("Prompt_Text") ?? transform.Find("Prompt");
            if (pChild != null)
            {
                interactionPrompt = pChild.gameObject;
            }
            else
            {
                // Buat floating prompt teks "[E] Ambil" di atas objek
                GameObject promptObj = new GameObject("Prompt_Text");
                promptObj.transform.SetParent(transform, false);
                promptObj.transform.localPosition = new Vector3(0f, 0.9f, 0f);

                TextMeshPro tmp = promptObj.AddComponent<TextMeshPro>();
                tmp.text = $"[E] Ambil Petunjuk";
                tmp.fontSize = 3.5f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(1f, 0.95f, 0.5f, 1f);

                MeshRenderer mr = promptObj.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = 10;

                promptObj.SetActive(false);
                interactionPrompt = promptObj;
            }
        }

        if (interactionPrompt != null)
        {
            promptTMP = interactionPrompt.GetComponentInChildren<TextMeshPro>();
        }
    }

    private void EnsureIconFromRenderer()
    {
        if (itemIcon == null)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                itemIcon = sr.sprite;
            }
        }
    }

    private void UpdatePromptText()
    {
        if (promptTMP == null && interactionPrompt != null)
        {
            promptTMP = interactionPrompt.GetComponentInChildren<TextMeshPro>();
        }

        if (promptTMP != null)
        {
            bool hasExplored = GameProgressionManager.Instance != null && GameProgressionManager.Instance.hasExploredCarriages;
            promptTMP.text = hasExplored ? "[E] Baca Koran Misterius" : "[E] Periksa Meja";
        }
    }

    private void Update()
    {
        if (!isPlayerNearby) return;

        // Cegah interaksi jika pop-up dialog lain sedang aktif
        if (ItemPopupUI.IsOpen || NPCDialogueUI.IsOpen || SuitcaseLockUI.IsOpen) return;

        // Ambil barang saat tombol interaksi ditekan
        if (requireButtonPress && Input.GetKeyDown(interactKey))
        {
            // Jika belum menjelajahi gerbong kereta, minta pemain mengamati situasi terlebih dahulu
            if (GameProgressionManager.Instance != null && !GameProgressionManager.Instance.hasExploredCarriages)
            {
                ItemPopupUI.Show("Koran di Atas Meja", 
                    "Ada koran harian tertinggal di atas meja kantin.\n\n" +
                    "Sebaiknya aku mengamati situasi di setiap gerbong dan melihat siapa saja penumpangnya terlebih dahulu sebelum membaca ini.");
                return;
            }

            CollectItem();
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

            // Jika tidak butuh tekan tombol, langsung ambil saat disentuh
            if (!requireButtonPress)
            {
                if (GameProgressionManager.Instance != null && !GameProgressionManager.Instance.hasExploredCarriages)
                {
                    return;
                }
                CollectItem();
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

    private void CollectItem()
    {
        Debug.Log($"[Item] Pemain mengambil: {itemName}");

        Sprite iconToShow = itemIcon;
        if (iconToShow == null)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) iconToShow = sr.sprite;
        }

        // 1. Simpan barang yang diambil ke Inventaris
        InventoryUI inventory = InventoryUI.Instance ?? FindObjectOfType<InventoryUI>(true);
        if (inventory != null)
        {
            inventory.AddItem(itemName, itemDescription, iconToShow);
        }

        // 2. Beri tahu NPC2Manager & GameProgressionManager bahwa pemain telah membaca pesan NPC 1
        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.CollectNewspaperClue();
        }
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.SetNPC1NoteRead(true);
        }

        // 3. Munculkan pop-up dialog info barang secara modular melalui 1 UI terpusat
        ItemPopupUI.Show(itemName, itemDescription, iconToShow);

        // 4. Sembunyikan / hilangkan barang dari meja setelah diambil
        gameObject.SetActive(false);
    }

    private bool IsPlayer(Collider2D col)
    {
        return col.CompareTag("Player") || 
               col.GetComponent<PlayerController2D>() != null || 
               col.GetComponentInParent<PlayerController2D>() != null;
    }
}
