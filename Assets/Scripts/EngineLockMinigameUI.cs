using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Mini-Game Terakhir: Pencarian Lubang Kunci dengan Senter (Flashlight Keyhole Search).
/// Sesuai spesifikasi pengguna:
/// - Layar blackout gelap gulita saat interaksi dengan pintu masinis.
/// - Menampilkan background close-up pintu & gagang pintu masinis dalam kegelapan.
/// - Cahaya senter mengikuti pergerakan kursor mouse pemain secara realtime.
/// - Pemain mengarahkan senter untuk mencari posisi lubang kunci di sekitar gagang pintu.
/// - Saat lubang kunci tersorot cahaya senter, lubang kunci dapat diklik untuk memasukkan Kunci Masinis.
/// - Setelah kunci masuk dan berputar, scene bertransisi ke cutscene pemain masuk ke gerbong masinis dan TAMAT!
/// </summary>
public class EngineLockMinigameUI : MonoBehaviour
{
    public static EngineLockMinigameUI Instance { get; private set; }

    [Header("Referensi UI Panel")]
    [Tooltip("Root panel pop-up di dalam Canvas")]
    [SerializeField] private GameObject rootPanel;
    [Tooltip("Panel hitam penutup layar penuh")]
    [SerializeField] private RectTransform blackoutContainerRT;

    [Header("Komponen Senter (Flashlight Spotlight)")]
    [Tooltip("Transform lingkaran cahaya senter yang mengikuti mouse")]
    [SerializeField] private RectTransform spotlightRT;
    [Tooltip("Transform scene pintu di dalam mask senter")]
    [SerializeField] private RectTransform litSceneRT;
    [Tooltip("Efek halo/gradien cahaya senter")]
    [SerializeField] private Image flashlightHaloImg;

    [Header("Komponen Gagang Pintu & Lubang Kunci")]
    [Tooltip("Transform lubang kunci di dalam scene pintu")]
    [SerializeField] private RectTransform keyholeRT;
    [Tooltip("Tombol interaksi pada lubang kunci")]
    [SerializeField] private Button keyholeButton;
    [Tooltip("Gambar lubang kunci")]
    [SerializeField] private Image keyholeImg;
    [Tooltip("Outline bercahaya pada lubang kunci saat tersorot")]
    [SerializeField] private Outline keyholeOutline;

    [Header("Visual Kunci Masinis")]
    [SerializeField] private RectTransform keyVisualRT;
    [SerializeField] private Image keyVisualImg;
    [SerializeField] private Sprite keySprite;

    [Header("Teks & Petunjuk")]
    [SerializeField] private TextMeshProUGUI headerTMP;
    [SerializeField] private TextMeshProUGUI instructionTMP;
    [SerializeField] private TextMeshProUGUI keyholePromptTMP;
    [SerializeField] private GameObject keyholePromptObj;
    [SerializeField] private Button closeButton;

    // Status internal
    public static bool IsOpen { get; private set; } = false;
    private bool isSolved = false;
    private bool isAnimating = false;
    private Canvas parentCanvas;
    private Camera canvasCamera;

    // Konfigurasi jarak jangkauan senter
    private const float SpotlightRadius = 145f;
    private const float KeyholeInteractDistance = 115f;

    private static Sprite cachedCircleSprite;
    private static Sprite cachedGlowSprite;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        EnsureKeySprite();

        if (rootPanel == null || spotlightRT == null || keyholeRT == null)
        {
            BuildUIAutomatically();
        }

        if (rootPanel != null)
        {
            rootPanel.SetActive(false);
        }

        if (keyholeButton != null)
        {
            keyholeButton.onClick.RemoveAllListeners();
            keyholeButton.onClick.AddListener(OnKeyholeClicked);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseMinigameUI);
        }
    }

    private void Start()
    {
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset += HandleLoopReset;
        }
    }

    private void OnDestroy()
    {
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset -= HandleLoopReset;
        }
    }

    private void Update()
    {
        if (!IsOpen) return;

        // Tombol Escape untuk menutup minigame
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CloseMinigameUI();
            return;
        }

#if UNITY_EDITOR
        // Shortcut instan 'K' hanya di Editor untuk testing cepat
        if (Input.GetKeyDown(KeyCode.K))
        {
            if (!isSolved && !isAnimating)
            {
                OnKeyholeClicked();
                return;
            }
        }
#endif

        if (isAnimating) return;

        // 1. Perbarui posisi senter mengikuti kursor mouse
        UpdateFlashlightPosition();

        // 2. Efek kedipan halus cahaya senter saat menyusuri kegelapan
        if (flashlightHaloImg != null)
        {
            float flicker = 0.34f + Mathf.PerlinNoise(Time.time * 7.5f, 0.5f) * 0.09f;
            flashlightHaloImg.color = new Color(1f, 0.95f, 0.75f, flicker);
        }

        // 2. Cek apakah senter sedang menyinari lubang kunci
        CheckKeyholeIllumination();

        // 3. Tombol E atau Spasi sebagai shortcut klik saat lubang kunci tersorot
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            if (IsKeyholeIlluminated())
            {
                OnKeyholeClicked();
            }
        }
    }

    private void EnsureKeySprite()
    {
        if (keySprite == null)
        {
#if UNITY_EDITOR
            keySprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Key.png");
#endif
        }
    }

    /// <summary>
    /// Membuka mini-game senter kegelapan pintu masinis
    /// </summary>
    public void OpenMinigameUI()
    {
        EnsureKeySprite();

        IsOpen = true;
        isSolved = GameProgressionManager.Instance != null && GameProgressionManager.Instance.isEngineDoorUnlocked;
        isAnimating = false;

        LockPlayerMovement(true);

        if (rootPanel != null)
        {
            rootPanel.SetActive(true);
        }

        if (parentCanvas == null)
        {
            parentCanvas = GetComponentInParent<Canvas>() ?? FindObjectOfType<Canvas>();
        }
        canvasCamera = parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay 
            ? parentCanvas.worldCamera 
            : null;

        if (keyVisualRT != null)
        {
            keyVisualRT.gameObject.SetActive(false);
            keyVisualRT.localEulerAngles = Vector3.zero;
        }

        if (keyholeOutline != null)
        {
            keyholeOutline.enabled = false;
        }

        if (keyholePromptObj != null)
        {
            keyholePromptObj.SetActive(false);
        }

        if (!isSolved)
        {
            RandomizeLockAssemblyPosition();
        }

        // Posisi awal senter tepat di posisi mouse saat ini
        UpdateFlashlightPosition();

        Debug.Log("[EngineLockMinigame] Mini-game senter gagang pintu masinis dibuka.");
    }

    /// <summary>
    /// Menutup mini-game
    /// </summary>
    public void CloseMinigameUI()
    {
        IsOpen = false;
        isAnimating = false;

        LockPlayerMovement(false);

        if (rootPanel != null)
        {
            rootPanel.SetActive(false);
        }
    }

    private void LockPlayerMovement(bool locked)
    {
        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        if (player != null)
        {
            player.SetMovementLocked(locked);
        }
    }

    /// <summary>
    /// Menggerakkan lingkaran cahaya senter mengikuti kursor mouse
    /// dan menerapkan offset terbalik pada litSceneRT agar background tetap diam di layar.
    /// </summary>
    private void UpdateFlashlightPosition()
    {
        if (spotlightRT == null || blackoutContainerRT == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            blackoutContainerRT, 
            Input.mousePosition, 
            canvasCamera, 
            out Vector2 localMousePos
        );

        spotlightRT.anchoredPosition = localMousePos;

        if (litSceneRT != null)
        {
            // Trik Stencil: Mengimbangi posisi parent mask agar isi scene tetap diam di tengah Canvas
            litSceneRT.anchoredPosition = -localMousePos;
        }
    }

    /// <summary>
    /// Mengecek apakah kursor senter berada cukup dekat untuk menyinari lubang kunci
    /// </summary>
    private bool IsKeyholeIlluminated()
    {
        if (spotlightRT == null || keyholeRT == null) return false;

        // Posisi relatif lubang kunci di canvas
        Vector2 keyholeCanvasPos = keyholeRT.anchoredPosition;
        float distance = Vector2.Distance(spotlightRT.anchoredPosition, keyholeCanvasPos);

        return distance <= KeyholeInteractDistance;
    }

    private void CheckKeyholeIllumination()
    {
        if (keyholeRT == null) return;

        bool illuminated = IsKeyholeIlluminated();

        if (keyholeOutline != null)
        {
            keyholeOutline.enabled = illuminated;
        }

        if (keyholePromptObj != null)
        {
            keyholePromptObj.SetActive(illuminated);
            if (illuminated && spotlightRT != null)
            {
                // Tempatkan prompt sedikit di atas kursor senter
                keyholePromptObj.transform.localPosition = new Vector3(
                    spotlightRT.anchoredPosition.x, 
                    spotlightRT.anchoredPosition.y + 70f, 
                    0f
                );
            }
        }
    }

    /// <summary>
    /// Aksi saat lubang kunci diklik pemain
    /// </summary>
    public void OnKeyholeClicked()
    {
        if (isAnimating || isSolved) return;

        StartCoroutine(InsertKeyAndUnlockRoutine());
    }

    private IEnumerator InsertKeyAndUnlockRoutine()
    {
        isAnimating = true;

        if (keyholePromptObj != null) keyholePromptObj.SetActive(false);

        // Kunci posisi senter tepat di atas lubang kunci
        if (spotlightRT != null && keyholeRT != null && litSceneRT != null)
        {
            Vector2 targetPos = keyholeRT.anchoredPosition;
            spotlightRT.anchoredPosition = targetPos;
            litSceneRT.anchoredPosition = -targetPos;
        }

        // 1. Munculkan Kunci Masinis di bawah lubang kunci
        if (keyVisualRT != null)
        {
            keyVisualRT.gameObject.SetActive(true);
            keyVisualRT.anchoredPosition = new Vector2(keyholeRT.anchoredPosition.x, keyholeRT.anchoredPosition.y - 75f);
            keyVisualRT.localEulerAngles = Vector3.zero;

            // Animasi meluncur masuk ke lubang kunci (0.35s)
            float elapsed = 0f;
            float duration = 0.35f;
            Vector2 startPos = keyVisualRT.anchoredPosition;
            Vector2 endPos = keyholeRT.anchoredPosition;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                keyVisualRT.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
                yield return null;
            }
            keyVisualRT.anchoredPosition = endPos;

            yield return new WaitForSeconds(0.12f);

            AudioManager.Instance?.PlayLockClickSFX();

            // 2. Animasi putar kunci 90 derajat (0.35s)
            elapsed = 0f;
            float turnDuration = 0.35f;
            while (elapsed < turnDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / turnDuration);
                keyVisualRT.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(0f, 90f, t));
                yield return null;
            }
            keyVisualRT.localEulerAngles = new Vector3(0f, 0f, 90f);
        }

        // 3. Efek Suara / Notifikasi Keberhasilan
        AudioManager.Instance?.PlaySuccessSFX();
        isSolved = true;
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.SetEngineDoorUnlocked(true);
        }

        if (instructionTMP != null)
        {
            instructionTMP.text = "<color=#50FA7B><b>KLIK-CLACK!! PINTU MASINIS BERHASIL DIBUKA!</b></color>\nMemasuki Ruang Kendali Masinis...";
        }

        // Tampilkan banner
        ScreenFader fader = ScreenFader.Instance ?? FindObjectOfType<ScreenFader>();
        if (fader != null)
        {
            fader.ShowBanner("KLIK-CLACK! PINTU MASINIS BERHASIL DIBUKA!");
        }

        yield return new WaitForSeconds(0.85f);

        // 4. Tutup minigame & beralih ke Cutscene Kemenangan / Ending
        CloseMinigameUI();

        if (GameEndingUI.Instance != null)
        {
            GameEndingUI.Instance.TriggerEndingSequence();
        }
        else
        {
            GameEndingUI ending = FindObjectOfType<GameEndingUI>(true);
            if (ending != null) ending.TriggerEndingSequence();
        }
    }

    private void RandomizeLockAssemblyPosition()
    {
        if (litSceneRT == null) return;

        // Variasikan posisi pelat gagang & lubang kunci di pintu baja agar pemain menyapu area dengan senter
        Vector2 offset = new Vector2(
            UnityEngine.Random.Range(-190f, 160f),
            UnityEngine.Random.Range(-85f, 75f)
        );

        Transform plateTr = litSceneRT.Find("Door_Handle_Plate");
        Transform leverTr = litSceneRT.Find("Door_Lever");

        if (plateTr is RectTransform pRT) pRT.anchoredPosition = new Vector2(20f, 10f) + offset;
        if (leverTr is RectTransform lRT) lRT.anchoredPosition = new Vector2(85f, 85f) + offset;
        if (keyholeRT != null) keyholeRT.anchoredPosition = new Vector2(20f, -55f) + offset;
        if (keyVisualRT != null) keyVisualRT.anchoredPosition = new Vector2(20f, -55f) + offset;
    }

    private void HandleLoopReset()
    {
        isSolved = false;
        isAnimating = false;
        if (IsOpen)
        {
            CloseMinigameUI();
        }
    }

    #region Procedural Sprites Generator
    private static Sprite GetOrCreateCircleSprite()
    {
        if (cachedCircleSprite != null) return cachedCircleSprite;

        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float radius = size * 0.5f - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                if (dist <= radius)
                {
                    tex.SetPixel(x, y, Color.white);
                }
                else
                {
                    tex.SetPixel(x, y, Color.clear);
                }
            }
        }
        tex.Apply();
        cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return cachedCircleSprite;
    }

    private static Sprite GetOrCreateGlowSprite()
    {
        if (cachedGlowSprite != null) return cachedGlowSprite;

        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float radius = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                float t = Mathf.Clamp01(dist / radius);
                float alpha = Mathf.Clamp01((1f - t) * (1f - t));
                Color c = new Color(1f, 0.96f, 0.78f, alpha * 0.40f);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        cachedGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return cachedGlowSprite;
    }
    #endregion

    /// <summary>
    /// Membangun antarmuka UI Senter Kegelapan Pintu Masinis secara otomatis pada Canvas
    /// </summary>
    public void BuildUIAutomatically()
    {
        Canvas canvas = GetComponentInParent<Canvas>() ?? FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[EngineLockMinigameUI] Tidak ada Canvas di Scene!");
            return;
        }

        EnsureKeySprite();

        // 1. Root Panel Layar Penuh
        Transform rootEx = canvas.transform.Find("EngineLock_Minigame_Root");
        if (rootEx != null) rootPanel = rootEx.gameObject;
        else
        {
            rootPanel = new GameObject("EngineLock_Minigame_Root", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rootPanel.transform.SetParent(canvas.transform, false);

            RectTransform rRT = rootPanel.GetComponent<RectTransform>();
            rRT.anchorMin = Vector2.zero;
            rRT.anchorMax = Vector2.one;
            rRT.sizeDelta = Vector2.zero;

            Image bgDim = rootPanel.GetComponent<Image>();
            bgDim.color = new Color(0.02f, 0.02f, 0.03f, 1f); // Total Blackout
            bgDim.raycastTarget = true;
        }

        blackoutContainerRT = rootPanel.GetComponent<RectTransform>();

        // 2. Header Petunjuk di Atas
        Transform hEx = rootPanel.transform.Find("Text_Header");
        GameObject hObj = hEx != null ? hEx.gameObject : new GameObject("Text_Header", typeof(RectTransform));
        hObj.transform.SetParent(rootPanel.transform, false);
        RectTransform hRT = hObj.GetComponent<RectTransform>();
        hRT.anchorMin = new Vector2(0f, 1f);
        hRT.anchorMax = new Vector2(1f, 1f);
        hRT.pivot = new Vector2(0.5f, 1f);
        hRT.anchoredPosition = new Vector2(0f, -25f);
        hRT.sizeDelta = new Vector2(-60f, 36f);

        headerTMP = hObj.GetComponent<TextMeshProUGUI>() ?? hObj.AddComponent<TextMeshProUGUI>();
        headerTMP.text = "[ RUANG KENDALI MASINIS - GELAP GULITA ]";
        headerTMP.fontSize = 22;
        headerTMP.fontStyle = FontStyles.Bold;
        headerTMP.alignment = TextAlignmentOptions.Center;
        headerTMP.color = new Color(1f, 0.85f, 0.35f, 1f);

        Transform subEx = rootPanel.transform.Find("Text_Instruction");
        GameObject subObj = subEx != null ? subEx.gameObject : new GameObject("Text_Instruction", typeof(RectTransform));
        subObj.transform.SetParent(rootPanel.transform, false);
        RectTransform subRT = subObj.GetComponent<RectTransform>();
        subRT.anchorMin = new Vector2(0f, 1f);
        subRT.anchorMax = new Vector2(1f, 1f);
        subRT.pivot = new Vector2(0.5f, 1f);
        subRT.anchoredPosition = new Vector2(0f, -65f);
        subRT.sizeDelta = new Vector2(-60f, 32f);

        instructionTMP = subObj.GetComponent<TextMeshProUGUI>() ?? subObj.AddComponent<TextMeshProUGUI>();
        instructionTMP.text = "Gerakkan mouse untuk menyorot gagang pintu dengan <b>SENTER</b>. Temukan lubang kunci di kegelapan!";
        instructionTMP.fontSize = 15;
        instructionTMP.alignment = TextAlignmentOptions.Center;
        instructionTMP.color = new Color(0.85f, 0.88f, 0.95f, 1f);

        // 3. Lingkaran Cahaya Senter (Spotlight Mask yang Mengikuti Mouse)
        Transform spotEx = rootPanel.transform.Find("Spotlight_Mask");
        GameObject spotObj = spotEx != null ? spotEx.gameObject : new GameObject("Spotlight_Mask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
        spotObj.transform.SetParent(rootPanel.transform, false);
        spotlightRT = spotObj.GetComponent<RectTransform>();
        spotlightRT.anchorMin = new Vector2(0.5f, 0.5f);
        spotlightRT.anchorMax = new Vector2(0.5f, 0.5f);
        spotlightRT.sizeDelta = new Vector2(SpotlightRadius * 2f, SpotlightRadius * 2f);

        Image maskImg = spotObj.GetComponent<Image>();
        maskImg.sprite = GetOrCreateCircleSprite();
        maskImg.color = Color.white;

        Mask maskComp = spotObj.GetComponent<Mask>();
        maskComp.showMaskGraphic = false; // Hanya sebagai stencil mask

        // 4. Scene Pintu di Dalam Senter (Lit_Scene)
        Transform sceneEx = spotObj.transform.Find("Lit_Door_Scene");
        GameObject sceneObj = sceneEx != null ? sceneEx.gameObject : new GameObject("Lit_Door_Scene", typeof(RectTransform));
        sceneObj.transform.SetParent(spotObj.transform, false);
        litSceneRT = sceneObj.GetComponent<RectTransform>();
        litSceneRT.anchorMin = new Vector2(0.5f, 0.5f);
        litSceneRT.anchorMax = new Vector2(0.5f, 0.5f);
        litSceneRT.sizeDelta = new Vector2(800f, 600f);

        // 4A. Panel Pintu Baja
        Transform doorEx = sceneObj.transform.Find("Door_Panel");
        GameObject doorObj = doorEx != null ? doorEx.gameObject : new GameObject("Door_Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        doorObj.transform.SetParent(sceneObj.transform, false);
        RectTransform dpRT = doorObj.GetComponent<RectTransform>();
        dpRT.anchorMin = new Vector2(0.5f, 0.5f);
        dpRT.anchorMax = new Vector2(0.5f, 0.5f);
        dpRT.sizeDelta = new Vector2(760f, 560f);

        Image dpImg = doorObj.GetComponent<Image>();
        dpImg.color = new Color(0.18f, 0.20f, 0.25f, 1f); // Dark industrial steel

        Outline dpOutline = doorObj.GetComponent<Outline>() ?? doorObj.AddComponent<Outline>();
        dpOutline.effectColor = new Color(0.10f, 0.11f, 0.14f, 1f);
        dpOutline.effectDistance = new Vector2(4f, -4f);

        // 4B. Pelat Gagang Pintu (Escutcheon Brass Plate)
        Transform escEx = sceneObj.transform.Find("Door_Handle_Plate");
        GameObject escObj = escEx != null ? escEx.gameObject : new GameObject("Door_Handle_Plate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        escObj.transform.SetParent(sceneObj.transform, false);
        RectTransform epRT = escObj.GetComponent<RectTransform>();
        epRT.anchorMin = new Vector2(0.5f, 0.5f);
        epRT.anchorMax = new Vector2(0.5f, 0.5f);
        epRT.anchoredPosition = new Vector2(20f, 10f);
        epRT.sizeDelta = new Vector2(100f, 320f);

        Image epImg = escObj.GetComponent<Image>();
        epImg.color = new Color(0.48f, 0.38f, 0.22f, 1f); // Kuningan tua

        Outline epOutline = escObj.GetComponent<Outline>() ?? escObj.AddComponent<Outline>();
        epOutline.effectColor = new Color(0.85f, 0.70f, 0.30f, 0.9f);
        epOutline.effectDistance = new Vector2(3f, -3f);

        // 4C. Tuas Gagang Pintu (Horizontal Lever Handle)
        Transform leverEx = sceneObj.transform.Find("Door_Lever");
        GameObject leverObj = leverEx != null ? leverEx.gameObject : new GameObject("Door_Lever", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        leverObj.transform.SetParent(sceneObj.transform, false);
        RectTransform lvRT = leverObj.GetComponent<RectTransform>();
        lvRT.anchorMin = new Vector2(0.5f, 0.5f);
        lvRT.anchorMax = new Vector2(0.5f, 0.5f);
        lvRT.anchoredPosition = new Vector2(85f, 85f);
        lvRT.sizeDelta = new Vector2(160f, 36f);

        Image lvImg = leverObj.GetComponent<Image>();
        lvImg.color = new Color(0.72f, 0.58f, 0.32f, 1f); // Gagang kuningan berkilau

        Outline lvOutline = leverObj.GetComponent<Outline>() ?? leverObj.AddComponent<Outline>();
        lvOutline.effectColor = new Color(0.25f, 0.20f, 0.10f, 0.8f);
        lvOutline.effectDistance = new Vector2(2.5f, -2.5f);

        // 4D. Lubang Kunci (Keyhole Target) di Bawah Gagang
        Transform khEx = sceneObj.transform.Find("Keyhole_Target");
        GameObject khObj = khEx != null ? khEx.gameObject : new GameObject("Keyhole_Target", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        khObj.transform.SetParent(sceneObj.transform, false);
        keyholeRT = khObj.GetComponent<RectTransform>();
        keyholeRT.anchorMin = new Vector2(0.5f, 0.5f);
        keyholeRT.anchorMax = new Vector2(0.5f, 0.5f);
        keyholeRT.anchoredPosition = new Vector2(20f, -55f);
        keyholeRT.sizeDelta = new Vector2(50f, 75f);

        keyholeImg = khObj.GetComponent<Image>();
        keyholeImg.color = new Color(0.08f, 0.08f, 0.10f, 1f); // Slot lubang hitam

        keyholeOutline = khObj.GetComponent<Outline>() ?? khObj.AddComponent<Outline>();
        keyholeOutline.effectColor = new Color(1f, 0.85f, 0.25f, 1f);
        keyholeOutline.effectDistance = new Vector2(3f, 3f);
        keyholeOutline.enabled = false;

        keyholeButton = khObj.GetComponent<Button>();

        // 4E. Visual Kunci Masinis Masuk (Key Visual)
        Transform kvEx = sceneObj.transform.Find("Key_Visual");
        GameObject kvObj = kvEx != null ? kvEx.gameObject : new GameObject("Key_Visual", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        kvObj.transform.SetParent(sceneObj.transform, false);
        keyVisualRT = kvObj.GetComponent<RectTransform>();
        keyVisualRT.anchorMin = new Vector2(0.5f, 0.5f);
        keyVisualRT.anchorMax = new Vector2(0.5f, 0.5f);
        keyVisualRT.anchoredPosition = new Vector2(20f, -55f);
        keyVisualRT.sizeDelta = new Vector2(65f, 100f);

        keyVisualImg = kvObj.GetComponent<Image>();
        if (keySprite != null) keyVisualImg.sprite = keySprite;
        keyVisualImg.preserveAspect = true;
        kvObj.SetActive(false);

        // 5. Halo Cahaya Senter di Atas Mask (Glow Lingkaran)
        Transform haloEx = spotObj.transform.Find("Flashlight_Halo");
        GameObject haloObj = haloEx != null ? haloEx.gameObject : new GameObject("Flashlight_Halo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        haloObj.transform.SetParent(spotObj.transform, false);
        RectTransform hgRT = haloObj.GetComponent<RectTransform>();
        hgRT.anchorMin = Vector2.zero;
        hgRT.anchorMax = Vector2.one;
        hgRT.sizeDelta = Vector2.zero;

        flashlightHaloImg = haloObj.GetComponent<Image>();
        flashlightHaloImg.sprite = GetOrCreateGlowSprite();
        flashlightHaloImg.color = new Color(1f, 0.95f, 0.75f, 0.35f);
        flashlightHaloImg.raycastTarget = false;

        // 6. Floating Tooltip Prompt saat Lubang Kunci Tersorot
        Transform prEx = rootPanel.transform.Find("Keyhole_Prompt");
        if (prEx != null) keyholePromptObj = prEx.gameObject;
        else
        {
            keyholePromptObj = new GameObject("Keyhole_Prompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            keyholePromptObj.transform.SetParent(rootPanel.transform, false);

            RectTransform prRT = keyholePromptObj.GetComponent<RectTransform>();
            prRT.sizeDelta = new Vector2(280f, 38f);

            Image prImg = keyholePromptObj.GetComponent<Image>();
            prImg.color = new Color(0.12f, 0.14f, 0.18f, 0.95f);
            Outline prOutline = keyholePromptObj.AddComponent<Outline>();
            prOutline.effectColor = new Color(1f, 0.85f, 0.30f, 1f);
            prOutline.effectDistance = new Vector2(2f, -2f);

            GameObject textObj = new GameObject("Text", typeof(RectTransform));
            textObj.transform.SetParent(keyholePromptObj.transform, false);
            RectTransform txtRT = textObj.GetComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero;
            txtRT.anchorMax = Vector2.one;
            txtRT.sizeDelta = Vector2.zero;

            keyholePromptTMP = textObj.AddComponent<TextMeshProUGUI>();
            keyholePromptTMP.text = "[ KLIK ] Masukkan Kunci Masinis";
            keyholePromptTMP.fontSize = 14;
            keyholePromptTMP.fontStyle = FontStyles.Bold;
            keyholePromptTMP.alignment = TextAlignmentOptions.Center;
            keyholePromptTMP.color = new Color(1f, 0.88f, 0.35f, 1f);
        }
        keyholePromptObj.SetActive(false);

        // 7. Tombol Close (X di pojok kanan atas)
        Transform closeEx = rootPanel.transform.Find("Button_Close");
        GameObject closeObj = closeEx != null ? closeEx.gameObject : new GameObject("Button_Close", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        closeObj.transform.SetParent(rootPanel.transform, false);
        RectTransform cRT = closeObj.GetComponent<RectTransform>();
        cRT.anchorMin = new Vector2(1f, 1f);
        cRT.anchorMax = new Vector2(1f, 1f);
        cRT.anchoredPosition = new Vector2(-28f, -28f);
        cRT.sizeDelta = new Vector2(38f, 38f);

        Image closeImg = closeObj.GetComponent<Image>();
        closeImg.color = new Color(0.85f, 0.25f, 0.25f, 1f);
        closeButton = closeObj.GetComponent<Button>();

        Transform cTextEx = closeObj.transform.Find("Text_X");
        GameObject cTextObj = cTextEx != null ? cTextEx.gameObject : new GameObject("Text_X", typeof(RectTransform));
        cTextObj.transform.SetParent(closeObj.transform, false);
        RectTransform cxRT = cTextObj.GetComponent<RectTransform>();
        cxRT.anchorMin = Vector2.zero;
        cxRT.anchorMax = Vector2.one;
        cxRT.sizeDelta = Vector2.zero;

        TextMeshProUGUI cxTMP = cTextObj.GetComponent<TextMeshProUGUI>() ?? cTextObj.AddComponent<TextMeshProUGUI>();
        cxTMP.text = "X";
        cxTMP.fontSize = 18;
        cxTMP.fontStyle = FontStyles.Bold;
        cxTMP.alignment = TextAlignmentOptions.Center;
        cxTMP.color = Color.white;

        Debug.Log("[EngineLockMinigameUI] UI Mini-game Senter Gagang Pintu berhasil dibangun otomatis!");
    }
}
