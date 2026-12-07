using UnityEngine;
using TMPro;

/// <summary>
/// Komponen untuk Poster Rute Kereta di dinding Gerbong 2.
/// Pemain dapat berinteraksi (menekan tombol E) untuk melihat peta rute
/// dan menemukan kode 3-digit (8-5-2) yang dibutuhkan untuk membuka koper NPC 2.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class TrainRoutePoster : MonoBehaviour
{
    [Header("Informasi Poster")]
    [Tooltip("Judul yang akan ditampilkan di pop-up pemeriksaan poster")]
    [SerializeField] private string posterTitle = "POSTER JADWAL & RUTE KERETA";

    [TextArea(5, 10)]
    [Tooltip("Isi teks penjelasan poster rute yang menampilkan kode 3-digit (852)")]
    [SerializeField] private string posterContent = 
        "Peta jalur kereta ekspres lintas kota terpampang rapi di dinding gerbong:\n\n" +
        "• Stasiun 1 (Asal): Stasiun Manggarai — [KODE: 104]\n" +
        "• Stasiun 2 (Transit): Stasiun Cirebon — [KODE: 412]\n" +
        "• Stasiun 3 (Tujuan Akhir): STASIUN KERTAJAYA — [KODE: 852]\n\n" +
        "💡 Catatan Ketentuan Bagasi:\n" +
        "\"Gunakan 3-digit kode stasiun tujuan (8-5-2) sebagai kombinasi pengaman gembok koper atau loker kabin penumpang.\"";

    [Tooltip("Gambar/Sprite visual poster rute (opsional)")]
    [SerializeField] private Sprite posterSprite;

    [Header("Referensi UI Pop-up (Opsional)")]
    [Tooltip("Panel pop-up khusus untuk poster ini. Jika kosong, akan mencari ItemPopupUI di Scene")]
    [SerializeField] private ItemPopupUI customPopupUI;

    [Header("Interaksi Pemain")]
    [Tooltip("Tombol interaksi untuk memeriksa poster")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Tooltip("Petunjuk teks melayang (misal: '[E] Periksa Poster')")]
    [SerializeField] private GameObject interactionPrompt;

    private bool isPlayerNearby = false;

    private void Awake()
    {
        // Pastikan collider berfungsi sebagai sensor trigger
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        EnsureInteractionPrompt();

        // Sembunyikan prompt di awal
        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }
    }

    private void Start()
    {
        EnsureInteractionPrompt();
        if (posterSprite == null)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                posterSprite = sr.sprite;
            }
#if UNITY_EDITOR
            if (posterSprite == null)
            {
                posterSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Nomor Rute.png")
                            ?? UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Rute.png");
            }
#endif
        }
    }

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
                GameObject promptObj = new GameObject("Prompt_Text");
                promptObj.transform.SetParent(transform, false);
                promptObj.transform.localPosition = new Vector3(0f, 1.4f, 0f);

                TextMeshPro tmp = promptObj.AddComponent<TextMeshPro>();
                tmp.text = $"[E] Periksa Poster Rute";
                tmp.fontSize = 3.5f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(1f, 0.95f, 0.5f, 1f);

                MeshRenderer mr = promptObj.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = 10;

                promptObj.SetActive(false);
                interactionPrompt = promptObj;
            }
        }
    }

    private void Update()
    {
        if (!isPlayerNearby) return;

        // Cegah interaksi jika pop-up dialog sedang terbuka
        if (ItemPopupUI.IsOpen || NPCDialogueUI.IsOpen) return;

        // Buka pop-up saat tombol interaksi ditekan
        if (Input.GetKeyDown(interactKey))
        {
            InspectPoster();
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
    /// Mengembalikan isi poster rute dengan menyisipkan kode gembok dinamis dari NPC2Manager.
    /// </summary>
    public string GetFormattedPosterContent()
    {
        string activeCode = (NPC2Manager.Instance != null && !string.IsNullOrEmpty(NPC2Manager.Instance.SecretCode))
            ? NPC2Manager.Instance.SecretCode
            : "852";

        string dashedCode = activeCode.Length == 3
            ? $"{activeCode[0]}-{activeCode[1]}-{activeCode[2]}"
            : activeCode;

        string formatted = posterContent
            .Replace("[KODE: 852]", $"[KODE: {activeCode}]")
            .Replace("8-5-2", dashedCode)
            .Replace("852", activeCode);

        return formatted;
    }

    /// <summary>
    /// Membuka pop-up UI inspeksi poster yang menampilkan kode rute stasiun
    /// </summary>
    public void InspectPoster()
    {
        string dynamicContent = GetFormattedPosterContent();
        string activeCode = (NPC2Manager.Instance != null && !string.IsNullOrEmpty(NPC2Manager.Instance.SecretCode))
            ? NPC2Manager.Instance.SecretCode
            : "852";
        Debug.Log($"[Poster] Pemain memeriksa Poster Rute Kereta. Petunjuk kode: {activeCode}");

        Sprite iconToShow = posterSprite;
        if (iconToShow == null)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) iconToShow = sr.sprite;
        }

        // 1. Tampilkan pop-up dialog petunjuk secara modular
        ItemPopupUI.Show(posterTitle, dynamicContent, iconToShow);

        // 2. Masukkan catatan/kode rute ke dalam inventaris pemain
        InventoryUI inv = InventoryUI.Instance ?? FindObjectOfType<InventoryUI>(true);
        if (inv != null)
        {
            inv.AddItem(posterTitle, dynamicContent, iconToShow);
        }
    }

    private bool IsPlayer(Collider2D col)
    {
        return col.CompareTag("Player") || 
               col.GetComponent<PlayerController2D>() != null || 
               col.GetComponentInParent<PlayerController2D>() != null;
    }

    private void OnDrawGizmos()
    {
        // Tampilkan kotak penanda posisi poster di Scene View
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.6f);
        Gizmos.DrawWireCube(transform.position, new Vector3(1.2f, 1.8f, 0.1f));
    }
}
