using UnityEngine;

/// <summary>
/// Membuat efek pemandangan di luar jendela bergulir (Parallax) dan berulang tanpa henti (Infinite Loop)
/// mengikuti pergerakan kamera side-scroller.
/// CATATAN PENTING: Script ini HANYA untuk pemandangan luar jendela (pohon/gunung/langit),
/// BUKAN untuk dinding/lantai interior gerbong kereta!
/// </summary>
public class ParallaxBackground : MonoBehaviour
{
    [Header("Referensi Kamera")]
    [Tooltip("Kamera utama (akan dicari otomatis jika dibiarkan kosong)")]
    [SerializeField] private Transform cameraTransform;

    [Header("Parallax Effect")]
    [Tooltip("Efek kedalaman / rasio kecepatan background terhadap kamera.\n0 = Diam di tempat\n0.5 = Bergerak separuh kecepatan kamera (efek jauh)\n1 = Menempel mengikuti kamera persis")]
    [SerializeField] private Vector2 parallaxMultiplier = new Vector2(0.5f, 0f);

    [Header("Infinite Scrolling (Pengulangan Gambar)")]
    [Tooltip("Beri centang jika background pemandangan ingin berulang terus tanpa batas saat berjalan")]
    [SerializeField] private bool infiniteHorizontal = true;

    [Header("Pengaman Teleportasi")]
    [Tooltip("Batas lompatan kamera sebelum dianggap sebagai teleportasi (pindah gerbong). Parallax TIDAK AKAN menyeret background saat teleportasi!")]
    [SerializeField] private float teleportThreshold = 5f;

    private Vector3 lastCameraPosition;
    private float spriteWidth;

    private void Start()
    {
        // PENGAMAN KRUSIAL:
        // Jika script ini tidak sengaja terpasang pada interior gerbong kereta (yang memiliki TrainCarriage),
        // otomatis nonaktifkan script ini agar gerbong tidak ikut bergerak/terseret saat kamera bergerak!
        if (GetComponent<TrainCarriage>() != null || GetComponentInParent<TrainCarriage>() != null)
        {
            Debug.LogWarning($"[ParallaxBackground] Parallax otomatis DINONAKTIFKAN pada '{gameObject.name}' karena objek ini adalah gerbong kereta interior statis.");
            enabled = false;
            return;
        }

        // 1. Dapatkan kamera
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        if (cameraTransform != null)
        {
            lastCameraPosition = cameraTransform.position;
        }

        // 2. Dapatkan lebar sprite untuk kalkulasi loop tak terbatas
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            spriteWidth = sr.bounds.size.x;
        }
    }

    private void LateUpdate()
    {
        if (cameraTransform == null) return;

        // 1. Hitung pergeseran kamera sejak frame terakhir
        Vector3 deltaMovement = cameraTransform.position - lastCameraPosition;

        // PENGAMAN TELEPORTASI:
        // Jika kamera melompat jauh secara tiba-tiba (misal saat pemain melewati pintu pindah gerbong),
        // JANGAN geser background! Cukup perbarui lastCameraPosition agar tidak ikut terseret ke gerbong sebelah!
        if (Mathf.Abs(deltaMovement.x) > teleportThreshold || Mathf.Abs(deltaMovement.y) > teleportThreshold)
        {
            lastCameraPosition = cameraTransform.position;
            return;
        }

        // 2. Geser background sesuai multiplier parallax
        transform.position += new Vector3(
            deltaMovement.x * parallaxMultiplier.x,
            deltaMovement.y * parallaxMultiplier.y,
            0f
        );

        lastCameraPosition = cameraTransform.position;

        // 3. Sistem Infinite Loop (Reposisi gambar jika kamera sudah melewatinya)
        if (infiniteHorizontal && spriteWidth > 0.01f)
        {
            float distanceFromCamera = cameraTransform.position.x - transform.position.x;

            if (Mathf.Abs(distanceFromCamera) >= spriteWidth)
            {
                float offsetDirection = Mathf.Sign(distanceFromCamera);
                transform.position = new Vector3(
                    transform.position.x + (spriteWidth * offsetDirection),
                    transform.position.y,
                    transform.position.z
                );
            }
        }
    }

    /// <summary>
    /// Reset posisi pelacakan kamera (berguna dipanggil saat kamera teleportasi)
    /// </summary>
    public void ResetCameraTracking(Vector3 newCameraPosition)
    {
        lastCameraPosition = newCameraPosition;
    }
}
