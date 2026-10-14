using UnityEngine;

/// <summary>
/// Komponen yang dipasang pada barang di atas meja agar bisa diambil oleh pemain.
/// Memicu pop-up UI saat pemain mendekat dan menekan tombol (atau saat bersentuhan).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PickupItem : MonoBehaviour
{
    [Header("Informasi Barang")]
    [Tooltip("Nama/Judul barang yang akan tampil di judul pop-up")]
    [SerializeField] private string itemName = "Surat Misterius";

    [TextArea(3, 6)]
    [Tooltip("Isi pesan atau deskripsi barang yang akan dibaca oleh pemain")]
    [SerializeField] private string itemDescription = "Sebuah amplop cokelat yang tertinggal di atas meja. Di dalamnya terdapat tiket kereta atas nama orang lain dan selembar catatan rahasia...";

    [Tooltip("Ikon/Gambar barang untuk pop-up (opsional)")]
    [SerializeField] private Sprite itemIcon;

    [Header("Interaksi")]
    [Tooltip("Jika dicentang, pemain harus menekan tombol untuk mengambil. Jika uncheck, langsung terambil saat disentuh")]
    [SerializeField] private bool requireButtonPress = true;

    [Tooltip("Tombol untuk berinteraksi / mengambil barang")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Tooltip("Objek petunjuk tombol (misal teks '[E] Ambil') yang muncul saat pemain dekat")]
    [SerializeField] private GameObject interactionPrompt;

    private bool isPlayerNearby = false;

    private void Awake()
    {
        // Pastikan Collider2D berfungsi sebagai trigger sensor
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        // Sembunyikan prompt interaksi di awal
        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }
    }

    private void Update()
    {
        if (!isPlayerNearby) return;

        // Ambil barang saat tombol interaksi ditekan
        if (requireButtonPress && Input.GetKeyDown(interactKey))
        {
            CollectItem();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isPlayerNearby = true;

            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(true);
            }

            // Jika tidak butuh tekan tombol, langsung ambil saat disentuh
            if (!requireButtonPress)
            {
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

        // 1. Simpan barang yang diambil ke Inventaris (muncul tombol di pojok kiri bawah)
        InventoryUI inventory = InventoryUI.Instance ?? FindObjectOfType<InventoryUI>(true);
        if (inventory == null)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            GameObject invObj = new GameObject("InventoryUI");
            if (canvas != null) invObj.transform.SetParent(canvas.transform, false);
            inventory = invObj.AddComponent<InventoryUI>();
        }

        if (inventory != null)
        {
            inventory.AddItem(itemName, itemDescription, itemIcon);
        }

        // 2. Munculkan pop-up dialog info barang saat pertama kali diambil
        ItemPopupUI popup = ItemPopupUI.Instance ?? FindObjectOfType<ItemPopupUI>(true);
        if (popup == null)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            GameObject popupObj = new GameObject("ItemPopupUI");
            if (canvas != null) popupObj.transform.SetParent(canvas.transform, false);
            popup = popupObj.AddComponent<ItemPopupUI>();
        }

        if (popup != null)
        {
            popup.ShowPopup(itemName, itemDescription, itemIcon);
        }

        // 3. Hancurkan / hilangkan barang dari meja setelah selesai diambil
        Destroy(gameObject);
    }

    private bool IsPlayer(Collider2D col)
    {
        return col.CompareTag("Player") || col.GetComponent<PlayerController2D>() != null;
    }
}
