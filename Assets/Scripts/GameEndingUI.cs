using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Sistem Ending Sinematik 4 Panel untuk 'The Last Train at 12':
/// Panel 1: Penemuan Masinis & Anomali
///          Dialog: "Masinisnya tertidur pulas... Tapi benda apa yang bercahaya di panel kontrol itu?"
/// Panel 2: Close-Up Arloji Anomali (Sumber Masalah)
///          Dialog: "Ini dia! Jam anomali ini yang mengunci pikiran masinis dan memutar balik waktu kereta!"
/// Panel 3: Memutus Loop & Masinis Terbangun
///          Dialog: "Sudah kupotong! Pak Masinis, bangun! Cepat tarik tuas remnya!"
/// Panel 4: Menembus Batas Waktu (Tamat)
///          Dialog: "Pukul 00:01... Siklusnya terputus. Kita akhirnya sampai."
/// 
/// Dilengkapi efek visual novel mesin tik, Ken Burns zoom, overlay jam saku, transisi fade halus,
/// dan layar penutup Tamat dengan opsi Main Lagi (Restart Loop) & Jelajahi Kereta.
/// </summary>
[DisallowMultipleComponent]
public class GameEndingUI : MonoBehaviour
{
    public static GameEndingUI Instance { get; private set; }

    /// <summary>
    /// Menandakan apakah sequence ending sedang aktif
    /// </summary>
    public static bool IsOpen { get; private set; } = false;

    [System.Serializable]
    public class EndingPanel
    {
        public string panelTitle;
        public Sprite illustration;
        public string speakerName = "Karakter Utama";
        [TextArea(2, 4)]
        public string dialogueText;
        public string timeBadgeText; // Opsional badge jam, misal "00:01 WIB"
    }

    [Header("Daftar Panel Ending (4 Panel)")]
    [SerializeField] private List<EndingPanel> panels = new List<EndingPanel>();

    [Header("Kecepatan Animasi")]
    [SerializeField] private float typewriterSpeed = 35f;
    [SerializeField] private float fadeDuration = 0.6f;
    [SerializeField] private float kenBurnsZoomAmount = 1.04f;

    [Header("Referensi UI Cutscene")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private GameObject endingRoot;
    [SerializeField] private Image illustrationImage;
    [SerializeField] private CanvasGroup illustrationCanvasGroup;
    [SerializeField] private RectTransform illustrationRect;
    [SerializeField] private GameObject timeBadgeObj;
    [SerializeField] private TextMeshProUGUI timeBadgeText;
    [SerializeField] private GameObject dialogueBoxRoot;
    [SerializeField] private TextMeshProUGUI speakerNameText;
    [SerializeField] private TextMeshProUGUI dialogueContentText;
    [SerializeField] private TextMeshProUGUI nextPromptText;
    [SerializeField] private Button skipButton;
    [SerializeField] private CanvasGroup screenFaderGroup;

    [Header("Layar Tamat (The End Card)")]
    [SerializeField] private GameObject theEndCardRoot;
    [SerializeField] private TextMeshProUGUI theEndTitleText;
    [SerializeField] private TextMeshProUGUI theEndSubtitleText;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button replayButton;
    [SerializeField] private Button exploreButton;
    [SerializeField] private Button mainMenuButton;

    // State Internal
    private int currentPanelIndex = 0;
    private bool isTyping = false;
    private bool canAdvance = false;
    private Coroutine typewriterCoroutine;
    private Coroutine panelTransitionCoroutine;
    private Coroutine kenBurnsCoroutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInitialize()
    {
        if (Instance == null)
        {
            GameEndingUI existing = FindObjectOfType<GameEndingUI>();
            if (existing == null)
            {
                GameObject go = new GameObject("[GameEnding_Manager]");
                existing = go.AddComponent<GameEndingUI>();
            }
        }
    }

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

        LoadAssetsIfNeeded();
        EnsureUIBuilt();

        if (endingRoot != null)
        {
            endingRoot.SetActive(false);
        }
    }

    private void Update()
    {
        if (!IsOpen) return;

        // Jika layar Tamat sudah muncul, tidak perlu input teks
        if (theEndCardRoot != null && theEndCardRoot.activeSelf)
        {
            return;
        }

        // Kontrol Lanjut Teks / Percepat
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || 
            Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0))
        {
            HandleAdvanceInput();
        }
        else if (Input.GetKeyDown(KeyCode.Escape))
        {
            SkipToTheEndCard();
        }

        // Animasi denyut halus pada prompt lanjut
        if (nextPromptText != null && canAdvance)
        {
            float alpha = Mathf.PingPong(Time.unscaledTime * 2.5f, 0.7f) + 0.3f;
            Color c = nextPromptText.color;
            c.a = alpha;
            nextPromptText.color = c;
        }
    }

    private void LoadAssetsIfNeeded()
    {
        if (panels == null || panels.Count == 0)
        {
            panels = new List<EndingPanel>();

            Sprite p1 = null, p2 = null, p3 = null, p4 = null;
#if UNITY_EDITOR
            p1 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Cutscene/Ending_Panel_1.jpg");
            p2 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Cutscene/Ending_Panel_2.jpg");
            p3 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Cutscene/Ending_Panel_3.jpg");
            p4 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Cutscene/Ending_Panel_4.jpg");
#endif

            panels.Add(new EndingPanel
            {
                panelTitle = "Panel 1: Penemuan Masinis & Anomali",
                illustration = p1,
                speakerName = "Karakter Utama",
                dialogueText = "Masinisnya tertidur pulas... Tapi benda apa yang bercahaya di panel kontrol itu?",
                timeBadgeText = ""
            });

            panels.Add(new EndingPanel
            {
                panelTitle = "Panel 2: Close-Up Arloji Anomali",
                illustration = p2,
                speakerName = "Karakter Utama",
                dialogueText = "Ini dia! Jam anomali ini yang mengunci pikiran masinis dan memutar balik waktu kereta!",
                timeBadgeText = ""
            });

            panels.Add(new EndingPanel
            {
                panelTitle = "Panel 3: Memutus Loop & Masinis Terbangun",
                illustration = p3,
                speakerName = "Karakter Utama",
                dialogueText = "Sudah kupotong! Pak Masinis, bangun! Cepat tarik tuas remnya!",
                timeBadgeText = ""
            });

            panels.Add(new EndingPanel
            {
                panelTitle = "Panel 4: Menembus Batas Waktu (Tamat)",
                illustration = p4,
                speakerName = "Karakter Utama",
                dialogueText = "Pukul 00:01... Siklusnya terputus. Kita akhirnya sampai.",
                timeBadgeText = "00:01 WIB - LOOP DIBERHENTIKAN"
            });
        }
    }

    /// <summary>
    /// Memulai Rangkaian Ending Sinematik (Dipanggil dari Pintu Masinis / GameProgressionManager)
    /// </summary>
    public void TriggerEndingSequence()
    {
        if (IsOpen) return;

        IsOpen = true;
        currentPanelIndex = 0;

        // Kunci kontrol pemain & pause timer in-game
        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        if (player != null)
        {
            player.SetMovementLocked(true);
        }

        if (TimerUI.Instance != null)
        {
            TimerUI.Instance.PauseTimer();
        }

        // Matikan efek blackout dan kembalikan lampu kereta ke normal agar cutscene terang jernih
        if (TrainLightingManager.Instance != null)
        {
            TrainLightingManager.Instance.RestoreNormalLighting();
        }
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.SetPowerCut(false);
        }

        // Putar BGM Ending / Cutscene sinematik dramatis
        AudioManager.Instance?.PlayCutsceneBGM(1.0f);

        EnsureUIBuilt();

        if (endingRoot != null)
        {
            // Pastikan Canvas override sorting order tinggi agar selalu di atas overlay game apapun
            Canvas endingCanvas = endingRoot.GetComponent<Canvas>();
            if (endingCanvas == null)
            {
                endingCanvas = endingRoot.AddComponent<Canvas>();
            }
            endingCanvas.overrideSorting = true;
            endingCanvas.sortingOrder = 500;

            if (endingRoot.GetComponent<GraphicRaycaster>() == null)
            {
                endingRoot.AddComponent<GraphicRaycaster>();
            }

            endingRoot.transform.SetAsLastSibling();
            endingRoot.SetActive(true);
        }

        if (theEndCardRoot != null)
        {
            theEndCardRoot.SetActive(false);
        }

        if (dialogueBoxRoot != null)
        {
            dialogueBoxRoot.SetActive(true);
        }

        if (panelTransitionCoroutine != null) StopCoroutine(panelTransitionCoroutine);
        panelTransitionCoroutine = StartCoroutine(EndingCutsceneSequence());
    }

    private IEnumerator EndingCutsceneSequence()
    {
        // 1. Layar awal hitam pekat transisi masuk
        if (screenFaderGroup != null)
        {
            screenFaderGroup.gameObject.SetActive(true);
            screenFaderGroup.alpha = 1f;
        }

        yield return new WaitForSecondsRealtime(0.3f);

        // 2. Putar ke-4 panel satu per satu
        while (currentPanelIndex < panels.Count)
        {
            yield return StartCoroutine(DisplayCurrentPanel());
            currentPanelIndex++;
        }

        // 3. Transisi ke Layar Tamat (The End)
        yield return StartCoroutine(FadeScreenTo(1f, 0.7f));

        ShowTheEndCard();

        yield return StartCoroutine(FadeScreenTo(0f, 0.6f));
        if (screenFaderGroup != null)
        {
            screenFaderGroup.gameObject.SetActive(false);
        }
    }

    private IEnumerator DisplayCurrentPanel()
    {
        EndingPanel panel = panels[currentPanelIndex];

        // Pasang Gambar Ilustrasi
        if (illustrationImage != null && panel.illustration != null)
        {
            illustrationImage.sprite = panel.illustration;
            illustrationImage.preserveAspect = true;
        }

        // Reset Ken Burns Zoom
        if (illustrationRect != null)
        {
            illustrationRect.localScale = Vector3.one;
            if (kenBurnsCoroutine != null) StopCoroutine(kenBurnsCoroutine);
            kenBurnsCoroutine = StartCoroutine(AnimateKenBurns());
        }

        // Overlay Jam (terutama untuk Panel 4)
        if (timeBadgeObj != null)
        {
            bool hasBadge = !string.IsNullOrEmpty(panel.timeBadgeText);
            timeBadgeObj.SetActive(hasBadge);
            if (hasBadge && timeBadgeText != null)
            {
                timeBadgeText.text = panel.timeBadgeText;
            }
        }

        // Fade In Ilustrasi
        if (illustrationCanvasGroup != null)
        {
            illustrationCanvasGroup.alpha = 0f;
            for (float t = 0f; t < fadeDuration; t += Time.unscaledDeltaTime)
            {
                illustrationCanvasGroup.alpha = t / fadeDuration;
                yield return null;
            }
            illustrationCanvasGroup.alpha = 1f;
        }

        // Fade Out Layar Gelap jika masih ada
        if (screenFaderGroup != null && screenFaderGroup.alpha > 0.05f)
        {
            yield return StartCoroutine(FadeScreenTo(0f, 0.4f));
        }

        // Tampilkan Nama Pembicara
        if (speakerNameText != null)
        {
            speakerNameText.text = panel.speakerName;
        }

        // Reset Prompt
        canAdvance = false;
        if (nextPromptText != null)
        {
            nextPromptText.gameObject.SetActive(false);
        }

        // Efek Mesin Tik (Typewriter)
        if (typewriterCoroutine != null) StopCoroutine(typewriterCoroutine);
        typewriterCoroutine = StartCoroutine(TypeText(panel.dialogueText));

        // Tunggu teks selesai mengetik
        while (!canAdvance)
        {
            yield return null;
        }

        // Tunggu input pemain untuk melangkah ke panel berikutnya
        bool advancePressed = false;
        while (!advancePressed)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || 
                Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0))
            {
                advancePressed = true;
            }
            yield return null;
        }

        // Fade Out ilustrasi jika masih ada panel berikutnya
        if (currentPanelIndex < panels.Count - 1 && illustrationCanvasGroup != null)
        {
            for (float t = 0f; t < fadeDuration * 0.7f; t += Time.unscaledDeltaTime)
            {
                illustrationCanvasGroup.alpha = 1f - (t / (fadeDuration * 0.7f));
                yield return null;
            }
            illustrationCanvasGroup.alpha = 0f;
        }
    }

    private IEnumerator AnimateKenBurns()
    {
        Vector3 startScale = Vector3.one;
        Vector3 targetScale = Vector3.one * kenBurnsZoomAmount;

        float duration = 12f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            illustrationRect.localScale = Vector3.Lerp(startScale, targetScale, elapsed / duration);
            yield return null;
        }
    }

    private IEnumerator TypeText(string text)
    {
        isTyping = true;
        if (dialogueContentText != null) dialogueContentText.text = "";

        float delay = 1f / Mathf.Max(typewriterSpeed, 10f);

        for (int i = 0; i <= text.Length; i++)
        {
            if (!isTyping)
            {
                if (dialogueContentText != null) dialogueContentText.text = text;
                break;
            }

            if (dialogueContentText != null)
            {
                dialogueContentText.text = text.Substring(0, i);

                // Mainkan SFX ketikan taktil (abaikan spasi)
                if (i > 0 && !char.IsWhiteSpace(text[i - 1]))
                {
                    AudioManager.Instance?.PlayTypingSFX();
                }
            }

            if (i > 0 && i < text.Length)
            {
                char c = text[i - 1];
                if (c == '.' || c == '?' || c == '!')
                {
                    yield return new WaitForSecondsRealtime(delay * 4.5f);
                }
                else if (c == ',')
                {
                    yield return new WaitForSecondsRealtime(delay * 2.5f);
                }
                else
                {
                    yield return new WaitForSecondsRealtime(delay);
                }
            }
            else
            {
                yield return new WaitForSecondsRealtime(delay);
            }
        }

        isTyping = false;
        canAdvance = true;
        if (nextPromptText != null)
        {
            nextPromptText.gameObject.SetActive(true);
        }
    }

    private void HandleAdvanceInput()
    {
        if (isTyping)
        {
            isTyping = false; // Instan selesai teks
        }
    }

    public void SkipToTheEndCard()
    {
        if (!IsOpen) return;

        if (panelTransitionCoroutine != null) StopCoroutine(panelTransitionCoroutine);
        if (typewriterCoroutine != null) StopCoroutine(typewriterCoroutine);
        if (kenBurnsCoroutine != null) StopCoroutine(kenBurnsCoroutine);

        StartCoroutine(SkipRoutine());
    }

    private IEnumerator SkipRoutine()
    {
        yield return StartCoroutine(FadeScreenTo(1f, 0.35f));

        ShowTheEndCard();

        yield return StartCoroutine(FadeScreenTo(0f, 0.45f));
        if (screenFaderGroup != null)
        {
            screenFaderGroup.gameObject.SetActive(false);
        }
    }

    private void ShowTheEndCard()
    {
        if (dialogueBoxRoot != null) dialogueBoxRoot.SetActive(false);
        if (timeBadgeObj != null) timeBadgeObj.SetActive(false);

        // Pasang panel 4 sebagai latar belakang Tamat
        if (illustrationImage != null && panels != null && panels.Count >= 4 && panels[3].illustration != null)
        {
            illustrationImage.sprite = panels[3].illustration;
            if (illustrationCanvasGroup != null) illustrationCanvasGroup.alpha = 1f;
        }

        if (theEndCardRoot != null)
        {
            theEndCardRoot.SetActive(true);
        }
    }

    private IEnumerator FadeScreenTo(float targetAlpha, float duration)
    {
        if (screenFaderGroup == null) yield break;

        screenFaderGroup.gameObject.SetActive(true);
        float startAlpha = screenFaderGroup.alpha;

        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            screenFaderGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t / duration);
            yield return null;
        }

        screenFaderGroup.alpha = targetAlpha;
        if (targetAlpha <= 0.001f)
        {
            screenFaderGroup.gameObject.SetActive(false);
        }
    }

    #region Tombol Aksi Layar Tamat
    /// <summary>
    /// Tombol Main Lagi: Reset loop ke jam 11:00 dan posisikan pemain kembali di Gerbong 1
    /// </summary>
    public void OnRestartLoopClicked()
    {
        StartCoroutine(RestartLoopRoutine());
    }

    private IEnumerator RestartLoopRoutine()
    {
        yield return StartCoroutine(FadeScreenTo(1f, 0.5f));

        // 1. Reset seluruh flag progres, NPC, koper, dan puzzle untuk main lagi
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.ResetRunStatsForNewGame();
        }
        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.ResetStateForNewRun("Pemain memilih Main Lagi dari Layar Tamat");
        }
        else if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.HandleLoopReset("Pemain memilih Main Lagi dari Layar Tamat");
        }

        // 2. Reset dan jalankan kembali timer jam ke 11:00
        if (TimerUI.Instance != null)
        {
            TimerUI.Instance.ResetTimer();
            TimerUI.Instance.StartTimer();
        }

        // 3. Kembalikan posisi pemain ke Gerbong 1 (Kantin)
        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        if (player != null)
        {
            TrainCarriage g1Carriage = null;
            foreach (var c in FindObjectsOfType<TrainCarriage>())
            {
                if (c.name.Contains("1") || c.CarriageName.Contains("1"))
                {
                    g1Carriage = c;
                    break;
                }
            }

            if (g1Carriage != null)
            {
                player.SetCarriage(g1Carriage);
            }
            player.transform.position = new Vector3(-0.5f, -1.35f, player.transform.position.z);
            player.SetMovementLocked(false);
        }

        IsOpen = false;
        if (endingRoot != null) endingRoot.SetActive(false);

        yield return StartCoroutine(FadeScreenTo(0f, 0.5f));
        if (screenFaderGroup != null) screenFaderGroup.gameObject.SetActive(false);

        Debug.Log("[GameEndingUI] Permainan berhasil di-reset ke siklus awal 11:00!");
    }

    /// <summary>
    /// Tombol Putar Ulang: Memutar kembali 4 panel cutscene ending
    /// </summary>
    public void OnReplayCutsceneClicked()
    {
        IsOpen = false;
        TriggerEndingSequence();
    }

    /// <summary>
    /// Tombol Jelajahi Kereta: Menutup modal ending agar pemain bisa berjalan santai di kereta yang aman
    /// </summary>
    public void OnExploreClicked()
    {
        IsOpen = false;
        if (endingRoot != null) endingRoot.SetActive(false);

        // Pastikan lampu kereta menyala terang saat eksplorasi setelah menang
        if (TrainLightingManager.Instance != null)
        {
            TrainLightingManager.Instance.RestoreNormalLighting();
        }
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.SetPowerCut(false);
        }

        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        if (player != null)
        {
            player.SetMovementLocked(false);
        }
    }

    public void OnBackToMainMenuClicked()
    {
        IsOpen = false;
        if (endingRoot != null) endingRoot.SetActive(false);

        if (MainMenuUI.Instance != null)
        {
            MainMenuUI.Instance.ReturnToMainMenu();
        }
        else
        {
            OnRestartLoopClicked();
        }
    }
    #endregion

    #region Prosedural UI Builder
    /// <summary>
    /// Alias untuk kompatibilitas dengan Phase3SceneBuilder dan script editor lama
    /// </summary>
    public void BuildUIAutomatically() => EnsureUIBuilt();

    public void EnsureUIBuilt()
    {
        if (canvas == null)
        {
            canvas = FindObjectOfType<Canvas>();
        }

        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas_Ending", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 98;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
        }

        TMP_FontAsset fontBold = Resources.Load<TMP_FontAsset>("Fonts/Poppins-Bold SDF");
#if UNITY_EDITOR
        if (fontBold == null)
        {
            fontBold = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/Poppins/Poppins-Bold SDF.asset")
                       ?? UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        }
#endif

        TMP_FontAsset fontRegular = Resources.Load<TMP_FontAsset>("Fonts/Poppins-Medium SDF");
#if UNITY_EDITOR
        if (fontRegular == null)
        {
            fontRegular = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/Poppins/Poppins-Medium SDF.asset")
                          ?? fontBold;
        }
#endif

        // Hapus struktur UI Ending lama jika masih berformat teks
        Transform oldRoot = canvas.transform.Find("GameEnding_UI_Root");
        if (oldRoot != null)
        {
            if (oldRoot.Find("Card_Panel") != null || oldRoot.Find("Illustration_Frame") == null)
            {
#if UNITY_EDITOR
                DestroyImmediate(oldRoot.gameObject);
#else
                Destroy(oldRoot.gameObject);
#endif
                endingRoot = null;
            }
        }

        Transform oldModal = canvas.transform.Find("Modal_EndingCutscene");
        if (oldModal != null && endingRoot == null)
        {
            endingRoot = oldModal.gameObject;
        }

        if (endingRoot == null)
        {
            BuildEndingHierarchy(fontBold, fontRegular);
        }
    }

    private void BuildEndingHierarchy(TMP_FontAsset fontBold, TMP_FontAsset fontRegular)
    {
        // 1. Root Panel
        GameObject rootObj = new GameObject("Modal_EndingCutscene", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Canvas), typeof(GraphicRaycaster));
        rootObj.transform.SetParent(canvas.transform, false);
        endingRoot = rootObj;

        Canvas rootCanvas = rootObj.GetComponent<Canvas>();
        rootCanvas.overrideSorting = true;
        rootCanvas.sortingOrder = 500;
        rootObj.transform.SetAsLastSibling();

        RectTransform rootRT = rootObj.GetComponent<RectTransform>();
        rootRT.anchorMin = Vector2.zero;
        rootRT.anchorMax = Vector2.one;
        rootRT.sizeDelta = Vector2.zero;

        Image rootBg = rootObj.GetComponent<Image>();
        rootBg.color = Color.black;

        // 2. Illustration Frame
        GameObject illusObj = new GameObject("Illustration_Frame", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        illusObj.transform.SetParent(rootObj.transform, false);

        illustrationRect = illusObj.GetComponent<RectTransform>();
        illustrationRect.anchorMin = Vector2.zero;
        illustrationRect.anchorMax = Vector2.one;
        illustrationRect.sizeDelta = Vector2.zero;

        illustrationCanvasGroup = illusObj.GetComponent<CanvasGroup>();

        illustrationImage = illusObj.GetComponent<Image>();
        illustrationImage.preserveAspect = true;
        if (panels != null && panels.Count > 0 && panels[0].illustration != null)
        {
            illustrationImage.sprite = panels[0].illustration;
        }

        // 3. Cinematic Letterbox Bars
        CreateLetterboxBar("CinemaBar_Top", rootObj.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), 48f);
        CreateLetterboxBar("CinemaBar_Bottom", rootObj.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), 48f);

        // 4. Overlay Badge Jam di Pojok Kiri Atas (Panel 4)
        GameObject tbObj = new GameObject("Overlay_TimeBadge", typeof(RectTransform), typeof(Image));
        tbObj.transform.SetParent(rootObj.transform, false);
        timeBadgeObj = tbObj;

        RectTransform tbRT = tbObj.GetComponent<RectTransform>();
        tbRT.anchorMin = new Vector2(0f, 1f);
        tbRT.anchorMax = new Vector2(0f, 1f);
        tbRT.pivot = new Vector2(0f, 1f);
        tbRT.anchoredPosition = new Vector2(40f, -56f);
        tbRT.sizeDelta = new Vector2(300f, 44f);

        Image tbImg = tbObj.GetComponent<Image>();
        tbImg.color = new Color(0.06f, 0.08f, 0.12f, 0.90f);

        GameObject tbTextObj = new GameObject("Text_TimeBadge", typeof(RectTransform), typeof(TextMeshProUGUI));
        tbTextObj.transform.SetParent(tbObj.transform, false);
        RectTransform tbtRT = tbTextObj.GetComponent<RectTransform>();
        tbtRT.anchorMin = Vector2.zero;
        tbtRT.anchorMax = Vector2.one;
        tbtRT.sizeDelta = Vector2.zero;

        timeBadgeText = tbTextObj.GetComponent<TextMeshProUGUI>();
        if (fontBold != null) timeBadgeText.font = fontBold;
        timeBadgeText.fontSize = 14f;
        timeBadgeText.fontStyle = FontStyles.Bold;
        timeBadgeText.alignment = TextAlignmentOptions.Center;
        timeBadgeText.color = new Color(0.96f, 0.82f, 0.35f, 1f); // Vibrant Gold
        timeBadgeText.text = "00:01 WIB - LOOP DIBERHENTIKAN";
        tbObj.SetActive(false);

        // 5. Tombol Skip di Pojok Kanan Atas
        GameObject skipObj = new GameObject("Button_Skip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        skipObj.transform.SetParent(rootObj.transform, false);
        RectTransform skipRT = skipObj.GetComponent<RectTransform>();
        skipRT.anchorMin = new Vector2(1f, 1f);
        skipRT.anchorMax = new Vector2(1f, 1f);
        skipRT.pivot = new Vector2(1f, 1f);
        skipRT.anchoredPosition = new Vector2(-36f, -36f);
        skipRT.sizeDelta = new Vector2(150f, 40f);

        Image skipBg = skipObj.GetComponent<Image>();
        skipBg.color = new Color(0.08f, 0.10f, 0.14f, 0.85f);

        skipButton = skipObj.GetComponent<Button>();
        skipButton.onClick.AddListener(SkipToTheEndCard);

        GameObject skipTextObj = new GameObject("Text_Skip", typeof(RectTransform), typeof(TextMeshProUGUI));
        skipTextObj.transform.SetParent(skipObj.transform, false);
        RectTransform stRT = skipTextObj.GetComponent<RectTransform>();
        stRT.anchorMin = Vector2.zero;
        stRT.anchorMax = Vector2.one;
        stRT.sizeDelta = Vector2.zero;

        TextMeshProUGUI stTMP = skipTextObj.GetComponent<TextMeshProUGUI>();
        if (fontBold != null) stTMP.font = fontBold;
        stTMP.fontSize = 13f;
        stTMP.fontStyle = FontStyles.Bold;
        stTMP.alignment = TextAlignmentOptions.Center;
        stTMP.color = new Color(0.92f, 0.82f, 0.52f, 0.95f);
        stTMP.text = "Lewati [ESC] >>";

        // 6. Kotak Dialog Visual Novel di Bawah
        GameObject dialogBox = new GameObject("DialogueBox_Container", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dialogBox.transform.SetParent(rootObj.transform, false);
        dialogueBoxRoot = dialogBox;

        RectTransform dbRT = dialogBox.GetComponent<RectTransform>();
        dbRT.anchorMin = new Vector2(0.5f, 0f);
        dbRT.anchorMax = new Vector2(0.5f, 0f);
        dbRT.pivot = new Vector2(0.5f, 0f);
        dbRT.anchoredPosition = new Vector2(0f, 44f);
        dbRT.sizeDelta = new Vector2(1120f, 155f);

        Image dbBg = dialogBox.GetComponent<Image>();
        dbBg.color = new Color(0.06f, 0.07f, 0.10f, 0.92f);

        // Garis Aksen Emas di Atas Kotak Dialog
        GameObject goldLine = new GameObject("GoldAccent_Line", typeof(RectTransform), typeof(Image));
        goldLine.transform.SetParent(dialogBox.transform, false);
        RectTransform glRT = goldLine.GetComponent<RectTransform>();
        glRT.anchorMin = new Vector2(0f, 1f);
        glRT.anchorMax = new Vector2(1f, 1f);
        glRT.pivot = new Vector2(0.5f, 1f);
        glRT.anchoredPosition = Vector2.zero;
        glRT.sizeDelta = new Vector2(0f, 3.5f);
        goldLine.GetComponent<Image>().color = new Color(0.92f, 0.75f, 0.28f, 1f);

        // Badge Nama Pembicara
        GameObject badgeObj = new GameObject("Speaker_Badge", typeof(RectTransform), typeof(Image));
        badgeObj.transform.SetParent(dialogBox.transform, false);
        RectTransform badgeRT = badgeObj.GetComponent<RectTransform>();
        badgeRT.anchorMin = new Vector2(0f, 1f);
        badgeRT.anchorMax = new Vector2(0f, 1f);
        badgeRT.pivot = new Vector2(0f, 1f);
        badgeRT.anchoredPosition = new Vector2(36f, -12f);
        badgeRT.sizeDelta = new Vector2(170f, 32f);

        Image badgeImg = badgeObj.GetComponent<Image>();
        badgeImg.color = new Color(0.92f, 0.75f, 0.28f, 0.18f);

        GameObject speakerTextObj = new GameObject("Text_Speaker", typeof(RectTransform), typeof(TextMeshProUGUI));
        speakerTextObj.transform.SetParent(badgeObj.transform, false);
        RectTransform spkRT = speakerTextObj.GetComponent<RectTransform>();
        spkRT.anchorMin = Vector2.zero;
        spkRT.anchorMax = Vector2.one;
        spkRT.sizeDelta = Vector2.zero;

        speakerNameText = speakerTextObj.GetComponent<TextMeshProUGUI>();
        if (fontBold != null) speakerNameText.font = fontBold;
        speakerNameText.fontSize = 15f;
        speakerNameText.fontStyle = FontStyles.Bold;
        speakerNameText.alignment = TextAlignmentOptions.Center;
        speakerNameText.color = new Color(0.96f, 0.78f, 0.26f, 1f);
        speakerNameText.text = "Karakter Utama";

        // Teks Isi Dialog
        GameObject dialogContentObj = new GameObject("Text_DialogueContent", typeof(RectTransform), typeof(TextMeshProUGUI));
        dialogContentObj.transform.SetParent(dialogBox.transform, false);
        RectTransform dcRT = dialogContentObj.GetComponent<RectTransform>();
        dcRT.anchorMin = new Vector2(0f, 0f);
        dcRT.anchorMax = new Vector2(1f, 1f);
        dcRT.pivot = new Vector2(0f, 1f);
        dcRT.anchoredPosition = new Vector2(40f, -52f);
        dcRT.sizeDelta = new Vector2(-80f, -65f);

        dialogueContentText = dialogContentObj.GetComponent<TextMeshProUGUI>();
        if (fontRegular != null) dialogueContentText.font = fontRegular;
        dialogueContentText.fontSize = 19f;
        dialogueContentText.color = new Color(0.94f, 0.95f, 0.98f, 1f);
        dialogueContentText.enableWordWrapping = true;
        dialogueContentText.text = "Masinisnya tertidur pulas... Tapi benda apa yang bercahaya di panel kontrol itu?";

        // Prompt Indikator Lanjut
        GameObject nextPromptObj = new GameObject("Text_NextPrompt", typeof(RectTransform), typeof(TextMeshProUGUI));
        nextPromptObj.transform.SetParent(dialogBox.transform, false);
        RectTransform npRT = nextPromptObj.GetComponent<RectTransform>();
        npRT.anchorMin = new Vector2(1f, 0f);
        npRT.anchorMax = new Vector2(1f, 0f);
        npRT.pivot = new Vector2(1f, 0f);
        npRT.anchoredPosition = new Vector2(-36f, 14f);
        npRT.sizeDelta = new Vector2(250f, 26f);

        nextPromptText = nextPromptObj.GetComponent<TextMeshProUGUI>();
        if (fontBold != null) nextPromptText.font = fontBold;
        nextPromptText.fontSize = 13f;
        nextPromptText.alignment = TextAlignmentOptions.Right;
        nextPromptText.color = new Color(0.92f, 0.75f, 0.28f, 0.95f);
        nextPromptText.text = "Lanjut [Spasi / Klik] >>";

        // 7. Layar Tamat (The End Card)
        BuildTheEndCard(rootObj.transform, fontBold, fontRegular);

        // 8. Layar Transisi Gelap (Screen Fader)
        GameObject faderObj = new GameObject("Screen_Fader", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        faderObj.transform.SetParent(rootObj.transform, false);
        RectTransform faderRT = faderObj.GetComponent<RectTransform>();
        faderRT.anchorMin = Vector2.zero;
        faderRT.anchorMax = Vector2.one;
        faderRT.sizeDelta = Vector2.zero;

        Image faderImg = faderObj.GetComponent<Image>();
        faderImg.color = Color.black;

        screenFaderGroup = faderObj.GetComponent<CanvasGroup>();
        screenFaderGroup.alpha = 0f;
        faderObj.SetActive(false);
    }

    private void BuildTheEndCard(Transform parent, TMP_FontAsset fontBold, TMP_FontAsset fontRegular)
    {
        GameObject cardObj = new GameObject("TheEnd_Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cardObj.transform.SetParent(parent, false);
        theEndCardRoot = cardObj;

        RectTransform cardRT = cardObj.GetComponent<RectTransform>();
        cardRT.anchorMin = new Vector2(0.5f, 0.5f);
        cardRT.anchorMax = new Vector2(0.5f, 0.5f);
        cardRT.pivot = new Vector2(0.5f, 0.5f);
        cardRT.anchoredPosition = Vector2.zero;
        cardRT.sizeDelta = new Vector2(760f, 505f);

        Image cardBg = cardObj.GetComponent<Image>();
        cardBg.color = new Color(0.07f, 0.08f, 0.12f, 0.94f);

        // Border Aksen Emas
        Outline outline = cardObj.AddComponent<Outline>();
        outline.effectColor = new Color(0.92f, 0.75f, 0.28f, 0.95f);
        outline.effectDistance = new Vector2(3f, -3f);

        // Badge Atas
        GameObject badgeObj = new GameObject("Text_Badge", typeof(RectTransform), typeof(TextMeshProUGUI));
        badgeObj.transform.SetParent(cardObj.transform, false);
        RectTransform bRT = badgeObj.GetComponent<RectTransform>();
        bRT.anchorMin = new Vector2(0.5f, 1f);
        bRT.anchorMax = new Vector2(0.5f, 1f);
        bRT.pivot = new Vector2(0.5f, 1f);
        bRT.anchoredPosition = new Vector2(0f, -28f);
        bRT.sizeDelta = new Vector2(500f, 30f);

        TextMeshProUGUI bTMP = badgeObj.GetComponent<TextMeshProUGUI>();
        if (fontBold != null) bTMP.font = fontBold;
        bTMP.fontSize = 13f;
        bTMP.fontStyle = FontStyles.Bold;
        bTMP.alignment = TextAlignmentOptions.Center;
        bTMP.color = new Color(0.92f, 0.75f, 0.28f, 1f);
        bTMP.text = "[ SIKLUS WAKTU BERHASIL DIPUTUSKAN ]";

        // Judul Utama "TAMAT"
        GameObject titleObj = new GameObject("Text_Tamat", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleObj.transform.SetParent(cardObj.transform, false);
        RectTransform tRT = titleObj.GetComponent<RectTransform>();
        tRT.anchorMin = new Vector2(0.5f, 1f);
        tRT.anchorMax = new Vector2(0.5f, 1f);
        tRT.pivot = new Vector2(0.5f, 1f);
        tRT.anchoredPosition = new Vector2(0f, -65f);
        tRT.sizeDelta = new Vector2(500f, 70f);

        theEndTitleText = titleObj.GetComponent<TextMeshProUGUI>();
        if (fontBold != null) theEndTitleText.font = fontBold;
        theEndTitleText.fontSize = 44f;
        theEndTitleText.fontStyle = FontStyles.Bold;
        theEndTitleText.alignment = TextAlignmentOptions.Center;
        theEndTitleText.color = Color.white;
        theEndTitleText.text = "TAMAT";

        // Subtitle
        GameObject subObj = new GameObject("Text_Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        subObj.transform.SetParent(cardObj.transform, false);
        RectTransform sRT = subObj.GetComponent<RectTransform>();
        sRT.anchorMin = new Vector2(0.5f, 1f);
        sRT.anchorMax = new Vector2(0.5f, 1f);
        sRT.pivot = new Vector2(0.5f, 1f);
        sRT.anchoredPosition = new Vector2(0f, -145f);
        sRT.sizeDelta = new Vector2(600f, 50f);

        theEndSubtitleText = subObj.GetComponent<TextMeshProUGUI>();
        if (fontRegular != null) theEndSubtitleText.font = fontRegular;
        theEndSubtitleText.fontSize = 16f;
        theEndSubtitleText.alignment = TextAlignmentOptions.Center;
        theEndSubtitleText.color = new Color(0.85f, 0.88f, 0.94f, 0.95f);
        theEndSubtitleText.text = "Kereta misterius telah menembus batas waktu.\nSeluruh penumpang selamat tiba di stasiun fajar.";

        // Tombol 1: Main Lagi (Restart Loop)
        GameObject btnRestart = CreateActionButton("Button_Restart", cardObj.transform, new Vector2(0f, -235f), new Vector2(380f, 48f),
            new Color(0.18f, 0.49f, 0.20f, 1f), "🔄 Main Lagi (Ulangi Siklus 11:00)", fontBold);
        restartButton = btnRestart.GetComponent<Button>();
        restartButton.onClick.AddListener(OnRestartLoopClicked);

        // Tombol 2: Putar Ulang Ending
        GameObject btnReplay = CreateActionButton("Button_Replay", cardObj.transform, new Vector2(0f, -295f), new Vector2(380f, 44f),
            new Color(0.20f, 0.24f, 0.32f, 1f), "🎬 Putar Ulang Ending", fontBold);
        replayButton = btnReplay.GetComponent<Button>();
        replayButton.onClick.AddListener(OnReplayCutsceneClicked);

        // Tombol 3: Jelajahi Kereta
        GameObject btnExplore = CreateActionButton("Button_Explore", cardObj.transform, new Vector2(0f, -350f), new Vector2(380f, 40f),
            new Color(0.14f, 0.16f, 0.20f, 0.9f), "🚶 Jelajahi Kereta", fontBold);
        exploreButton = btnExplore.GetComponent<Button>();
        exploreButton.onClick.AddListener(OnExploreClicked);

        // Tombol 4: Kembali ke Menu Utama
        GameObject btnMainMenu = CreateActionButton("Button_MainMenu", cardObj.transform, new Vector2(0f, -402f), new Vector2(380f, 40f),
            new Color(0.32f, 0.15f, 0.18f, 0.95f), "Kembali ke Menu Utama", fontBold);
        mainMenuButton = btnMainMenu.GetComponent<Button>();
        mainMenuButton.onClick.AddListener(OnBackToMainMenuClicked);

        cardObj.SetActive(false);
    }

    private GameObject CreateActionButton(string name, Transform parent, Vector2 pos, Vector2 size, Color bgColor, string label, TMP_FontAsset font)
    {
        GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parent, false);

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = btnObj.GetComponent<Image>();
        img.color = bgColor;

        Button btn = btnObj.GetComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.highlightedColor = bgColor * 1.25f;
        cb.pressedColor = bgColor * 0.85f;
        btn.colors = cb;

        GameObject textObj = new GameObject("Text_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(btnObj.transform, false);
        RectTransform trt = textObj.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.sizeDelta = Vector2.zero;

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = 14f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.text = label;

        return btnObj;
    }

    private void CreateLetterboxBar(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, float height)
    {
        GameObject bar = new GameObject(name, typeof(RectTransform), typeof(Image));
        bar.transform.SetParent(parent, false);
        RectTransform rt = bar.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(0f, height);
        bar.GetComponent<Image>().color = Color.black;
    }
    #endregion
}
