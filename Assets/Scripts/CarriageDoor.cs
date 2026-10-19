using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// Komponen yang dipasang pada pintu di ujung gerbong kereta.
/// Mengatur transisi pindah gerbong secara mulus dengan layar hitam (Fade to Black),
/// teleportasi pemain, penyesuaian batas kamera, dan batas gerak pemain.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class CarriageDoor : MonoBehaviour
{
    [Header("Tujuan Pindah Gerbong")]
    [Tooltip("Pintu tujuan di gerbong sebelah (Otomatis mengambil data posisi & gerbong tujuan)")]
    [SerializeField] private CarriageDoor destinationDoor;

    [Tooltip("Gerbong tujuan yang dimasuki (opsional, jika kosong akan otomatis membaca dari destinationDoor)")]
    [SerializeField] private TrainCarriage destinationCarriage;

    [Tooltip("Titik spawn kustom (opsional, jika kosong akan menggunakan ArrivalSpawnPoint dari destinationDoor)")]
    [SerializeField] private Transform customSpawnPoint;

    [Header("Titik Kedatangan di Pintu Ini")]
    [Tooltip("Titik mendarat pemain saat pemain masuk KELUAR DARI pintu ini (biasanya sedikit berjarak dari pintu)")]
    [SerializeField] private Transform arrivalSpawnPoint;

    [Header("Pengaturan Interaksi")]
    [Tooltip("Jika dicentang, pemain harus menekan tombol [E] untuk masuk. Jika uncheck, langsung otomatis masuk saat disentuh")]
    [SerializeField] private bool requireButtonPress = true;

    [Tooltip("Tombol interaksi untuk masuk pintu")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Tooltip("Petunjuk interaksi (misal teks '[E] Pindah Gerbong')")]
    [SerializeField] private GameObject interactionPrompt;
    [SerializeField] private TextMeshPro promptTMP;

    [Header("Pengaturan Durasi Transisi")]
    [Tooltip("Durasi layar memudar ke hitam")]
    [SerializeField] private float fadeDuration = 0.35f;

    [Tooltip("Jeda waktu diam di layar hitam sebelum memudar terang kembali")]
    [SerializeField] private float blackDelay = 0.15f;

    // Status internal
    private bool isPlayerNearby = false;
    private static bool isTransitioning = false;
    private static float nextAllowedTransitionTime = 0f;

    public Transform ArrivalSpawnPoint => (arrivalSpawnPoint != null) ? arrivalSpawnPoint : transform;

    private void Awake()
    {
        // Pastikan collider berfungsi sebagai trigger
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        // Jika belum ada arrival spawn point, buat child objek otomatis
        if (arrivalSpawnPoint == null)
        {
            Transform existingSpawn = transform.Find("Arrival_Spawn");
            if (existingSpawn != null)
            {
                arrivalSpawnPoint = existingSpawn;
            }
            else
            {
                GameObject spawnObj = new GameObject("Arrival_Spawn");
                spawnObj.transform.SetParent(transform, false);
                spawnObj.transform.localPosition = new Vector3(0f, 0f, 0f);
                arrivalSpawnPoint = spawnObj.transform;
            }
        }

        // Sembunyikan prompt interaksi di awal
        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }
    }

    private void Update()
    {
        if (!isPlayerNearby || isTransitioning || Time.time < nextAllowedTransitionTime) return;

        // Cegah interaksi jika pop-up barang/dialog sedang terbuka
        if (ItemPopupUI.IsOpen || NPCDialogueUI.IsOpen) return;

        // Interaksi dengan tombol (misal tombol E)
        if (requireButtonPress && Input.GetKeyDown(interactKey))
        {
            StartTransition();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isTransitioning || Time.time < nextAllowedTransitionTime) return;

        if (IsPlayer(other))
        {
            isPlayerNearby = true;

            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(true);
            }

            // Jika tidak butuh tombol, langsung mulai transisi saat pemain menabrak trigger pintu
            if (!requireButtonPress)
            {
                StartTransition();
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
    /// Memulai proses transisi pindah gerbong
    /// </summary>
    public void StartTransition()
    {
        if (isTransitioning) return;
        StartCoroutine(TransitionRoutine());
    }

    private IEnumerator TransitionRoutine()
    {
        isTransitioning = true;
        isPlayerNearby = false;

        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }

        // 1. Dapatkan referensi Player
        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        if (player != null)
        {
            player.IsMovementLocked = true; // Kunci gerakan pemain
        }

        // 2. Dapatkan titik kedatangan dan gerbong tujuan
        Vector3 targetPos = transform.position;
        if (customSpawnPoint != null)
        {
            targetPos = customSpawnPoint.position;
        }
        else if (destinationDoor != null)
        {
            targetPos = destinationDoor.ArrivalSpawnPoint.position;
        }

        TrainCarriage targetCarriage = destinationCarriage;
        if (targetCarriage == null && destinationDoor != null)
        {
            targetCarriage = destinationDoor.GetComponentInParent<TrainCarriage>();
        }

        // Fallback: Cari gerbong terdekat dari titik kedatangan jika referensi pintu belum terpasang
        if (targetCarriage == null)
        {
            TrainCarriage[] allCarriages = FindObjectsOfType<TrainCarriage>();
            float closest = float.MaxValue;
            foreach (var c in allCarriages)
            {
                if (c == null) continue;
                float cx = (c.BackgroundSprite != null) ? c.BackgroundSprite.bounds.center.x : c.transform.position.x;
                float d = Mathf.Abs(cx - targetPos.x);
                if (d < closest)
                {
                    closest = d;
                    targetCarriage = c;
                }
            }
        }

        // 3. Pastikan ScreenFader siap dan lakukan Fade to Black
        ScreenFader fader = ScreenFader.Instance ?? FindObjectOfType<ScreenFader>();
        if (fader == null)
        {
            GameObject faderObj = new GameObject("ScreenFader");
            fader = faderObj.AddComponent<ScreenFader>();
        }

        yield return fader.FadeToBlack(fadeDuration);

        // 4. SAAT LAYAR HITAM: Pindahkan Pemain, Kamera, dan Batas Gerbong
        if (player != null)
        {
            // Perbarui gerbong dan batas horizontal gerak pemain TERLEBIH DAHULU sebelum teleportasi
            // agar pemain tidak terkena clamp balik ke batas gerbong sebelumnya
            if (targetCarriage != null)
            {
                player.SetCarriage(targetCarriage);
                targetCarriage.GetPlayerLimits(out float minX, out float maxX);
                player.SetHorizontalLimits(minX, maxX);
            }

            player.Teleport(new Vector3(targetPos.x, targetPos.y, player.transform.position.z));
        }

        // Perbarui batas kamera dan langsung tempatkan kamera ke target di gerbong baru
        CameraFollow2D camFollow = Camera.main != null ? Camera.main.GetComponent<CameraFollow2D>() : FindObjectOfType<CameraFollow2D>();
        if (camFollow != null)
        {
            if (targetCarriage != null)
            {
                camFollow.SetCarriage(targetCarriage);
            }
            camFollow.SnapToTarget();
        }

        // 5. Jeda sejenak di layar hitam
        yield return new WaitForSeconds(blackDelay);

        // 6. Fade In layar kembali terang
        yield return fader.FadeToClear(fadeDuration);

        // 7. Buka kunci gerakan pemain kembali
        if (player != null)
        {
            player.IsMovementLocked = false;
        }

        // 8. Tampilkan banner nama gerbong yang baru dimasuki
        if (targetCarriage != null && !string.IsNullOrEmpty(targetCarriage.CarriageName))
        {
            fader.ShowBanner(targetCarriage.CarriageName);
        }

        // Tandai bahwa pemain telah menjelajahi gerbong kereta
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.SetCarriagesExplored(true);
        }

        // 9. Cooldown pengaman: beri jeda 1.2 detik agar pintu tujuan tidak langsung terpicu otomatis
        nextAllowedTransitionTime = Time.time + 1.2f;
        isTransitioning = false;

        // Pastikan pintu tujuan tidak dalam status 'nearby' aktif secara tidak sengaja
        if (destinationDoor != null)
        {
            destinationDoor.isPlayerNearby = false;
            if (destinationDoor.interactionPrompt != null)
            {
                destinationDoor.interactionPrompt.SetActive(false);
            }
        }

        Debug.Log($"[Door] Berhasil pindah ke: {(targetCarriage != null ? targetCarriage.CarriageName : "Gerbong Sebelah")}");
    }

    private bool IsPlayer(Collider2D col)
    {
        return col.CompareTag("Player") || col.GetComponent<PlayerController2D>() != null;
    }

    // Menggambar gizmo pintu dan garis penghubung ke pintu tujuan di Scene View
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, new Vector3(1f, 2.5f, 0.1f));

        if (arrivalSpawnPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(arrivalSpawnPoint.position, 0.25f);
        }

        // Garis penghubung ke pintu tujuan
        if (destinationDoor != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, destinationDoor.transform.position);
        }
    }
}
