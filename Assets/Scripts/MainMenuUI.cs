using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Sistem UI Main Menu & Pause Menu untuk 'The Last Train at 12':
/// - Tampil otomatis saat game dimulai dengan latar atmosferik gerbong malam & tema noir-emas.
/// - Tombol Mulai Investigasi (masuk ke Opening Cutscene 3 panel lalu Gameplay).
/// - Panel Panduan & Kontrol interaktif + penjelasan sistem Time Loop & Puzzle.
/// - Panel Pengaturan Audio (Master, BGM, SFX & Ketikan) tersinkron ke AudioManager + PlayerPrefs.
/// - Menu Jeda (Pause) saat menekan [ESC] di tengah gameplay.
/// </summary>
[DisallowMultipleComponent]
public class MainMenuUI : MonoBehaviour
{
    public static MainMenuUI Instance { get; private set; }

    public static bool IsOpen =>
        Instance != null && (Instance.isMainMenuOpen || Instance.isPauseMenuOpen);

    public static bool IsMainMenuShowing =>
        Instance != null && Instance.isMainMenuOpen;

    [Header("Pengaturan Startup")]
    [SerializeField] private bool showMainMenuOnStart = true;

    [Header("Aset Latar Menu (Opsional)")]
    [SerializeField] private Sprite backdropSprite;

    [Header("Aset Sprite UI Menu (Hasil Ekstrak)")]
    [SerializeField] private Sprite cardFrameSprite;
    [SerializeField] private Sprite titleBannerSprite;
    [SerializeField] private Sprite btnPrimarySprite;
    [SerializeField] private Sprite btnSecondarySprite;
    [SerializeField] private Sprite btnDangerSprite;

    // Root & Panel Utama
    private Canvas menuCanvas;
    private GameObject mainMenuRoot;
    private CanvasGroup mainMenuCanvasGroup;
    private RectTransform backdropRect;
    private GameObject pauseMenuRoot;

    // Sub-panel bersama (Panduan & Pengaturan)
    private GameObject guideModalRoot;
    private GameObject settingsModalRoot;

    // Slider Pengaturan Audio
    private Slider masterSlider;
    private Slider bgmSlider;
    private Slider sfxSlider;
    private TextMeshProUGUI masterValueTMP;
    private TextMeshProUGUI bgmValueTMP;
    private TextMeshProUGUI sfxValueTMP;

    private TMP_FontAsset fontBold;
    private TMP_FontAsset fontRegular;

    private bool isMainMenuOpen = false;
    private bool isPauseMenuOpen = false;
    private bool isTransitioning = false;
    private Coroutine backdropAnimCoroutine;

    public bool ShowMainMenuOnStart => showMainMenuOnStart;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInitialize()
    {
        if (Instance == null)
        {
            MainMenuUI existing = FindObjectOfType<MainMenuUI>();
            if (existing == null)
            {
                GameObject go = new GameObject("[MainMenu_Manager]");
                go.AddComponent<MainMenuUI>();
            }
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        LoadResources();
        EnsureMenuUIBuilt();

        if (showMainMenuOnStart)
        {
            OpenMainMenuImmediate();
        }
        else
        {
            if (mainMenuRoot != null) mainMenuRoot.SetActive(false);
            if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);
        }
    }

    private void Start()
    {
        if (isMainMenuOpen)
        {
            ApplyMenuLocks(true);
            AudioManager.Instance?.PlayCutsceneBGM(1.0f);
        }
    }

    private void Update()
    {
        if (isTransitioning) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (guideModalRoot != null && guideModalRoot.activeSelf)
            {
                AudioManager.Instance?.PlayUIClickSFX();
                guideModalRoot.SetActive(false);
                return;
            }
            if (settingsModalRoot != null && settingsModalRoot.activeSelf)
            {
                AudioManager.Instance?.PlayUIClickSFX();
                settingsModalRoot.SetActive(false);
                return;
            }
            if (isPauseMenuOpen)
            {
                ResumeFromPause();
                return;
            }

            if (!isMainMenuOpen && CanOpenPauseMenu())
            {
                OpenPauseMenu();
            }
        }
    }

    private bool CanOpenPauseMenu()
    {
        if (OpeningCutsceneUI.IsPlaying || GameEndingUI.IsOpen) return false;
        if (NPCDialogueUI.IsOpen || ItemPopupUI.IsOpen || DetectiveNotebookUI.IsOpen) return false;
        if (SuitcaseLockUI.IsOpen || WireCutMinigameUI.IsOpen || EngineLockMinigameUI.IsOpen) return false;
        if (NPC2Manager.Instance != null && NPC2Manager.Instance.IsResettingLoop) return false;
        return true;
    }

    private void LoadResources()
    {
        fontBold = LoadTMPFont("Fonts/Poppins-Bold SDF", "Assets/Font/Poppins/Poppins-Bold SDF.asset", "Poppins-Bold SDF");
        fontRegular = LoadTMPFont("Fonts/Poppins-Medium SDF", "Assets/Font/Poppins/Poppins-Medium SDF.asset", "Poppins-Medium SDF")
                      ?? fontBold;

        backdropSprite = LoadUISprite(backdropSprite, "UI/UI_MainMenu_Backdrop", "Assets/Aset/Cutscene/Cutscene_Panel_1.jpg");
#if UNITY_EDITOR
        if (backdropSprite == null)
        {
            backdropSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Background_Kereta_Bergerak.png");
        }
#endif

        cardFrameSprite = LoadUISprite(cardFrameSprite, "UI/UI_MainMenu_CardFrame", "Assets/Aset/UI/UI_MainMenu_CardFrame.png");
        titleBannerSprite = LoadUISprite(titleBannerSprite, "UI/UI_MainMenu_Title", "Assets/Aset/UI/UI_MainMenu_Title.png");
        btnPrimarySprite = LoadUISprite(btnPrimarySprite, "UI/UI_Btn_Primary", "Assets/Aset/UI/UI_Btn_Primary.png");
        btnSecondarySprite = LoadUISprite(btnSecondarySprite, "UI/UI_Btn_Secondary", "Assets/Aset/UI/UI_Btn_Secondary.png");
        btnDangerSprite = LoadUISprite(btnDangerSprite, "UI/UI_Btn_Danger", "Assets/Aset/UI/UI_Btn_Danger.png");
    }

    private TMP_FontAsset LoadTMPFont(string resourcesPath, string editorPath, string loadedAssetName)
    {
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>(resourcesPath);
#if UNITY_EDITOR
        if (font == null)
        {
            font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(editorPath)
                   ?? UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        }
#endif
        if (font == null)
        {
            foreach (TMP_FontAsset loaded in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (loaded != null && loaded.name.IndexOf(loadedAssetName, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    font = loaded;
                    break;
                }
            }
        }
        if (font == null)
        {
            TextMeshProUGUI anyTmp = FindObjectOfType<TextMeshProUGUI>(true);
            if (anyTmp != null) font = anyTmp.font;
        }
        return font ?? TMP_Settings.defaultFontAsset;
    }

    private Sprite LoadUISprite(Sprite current, string resourcesPath, string editorAssetPath)
    {
        if (current != null) return current;

        Sprite sp = Resources.Load<Sprite>(resourcesPath);
#if UNITY_EDITOR
        if (sp == null)
        {
            sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(editorAssetPath);
        }
        if (sp == null)
        {
            Texture2D edTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(editorAssetPath);
            if (edTex != null)
            {
                sp = Sprite.Create(edTex, new Rect(0f, 0f, edTex.width, edTex.height), new Vector2(0.5f, 0.5f), 100f);
            }
        }
#endif
        if (sp == null)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourcesPath);
            if (tex != null)
            {
                sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
        }
        return sp;
    }

    private void OpenMainMenuImmediate()
    {
        isMainMenuOpen = true;
        isPauseMenuOpen = false;
        Time.timeScale = 1f;

        if (guideModalRoot != null) guideModalRoot.SetActive(false);
        if (settingsModalRoot != null) settingsModalRoot.SetActive(false);
        if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);

        if (mainMenuRoot != null)
        {
            mainMenuRoot.SetActive(true);
            if (mainMenuCanvasGroup != null) mainMenuCanvasGroup.alpha = 1f;
        }

        ApplyMenuLocks(true);
        StartBackdropMotion();
    }

    private void ApplyMenuLocks(bool locked)
    {
        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        if (player != null)
        {
            player.IsMovementLocked = locked;
        }

        if (TimerUI.Instance != null)
        {
            if (locked) TimerUI.Instance.PauseTimer();
            else TimerUI.Instance.StartTimer();
        }
    }

    private void StartBackdropMotion()
    {
        if (backdropRect == null) return;
        if (backdropAnimCoroutine != null) StopCoroutine(backdropAnimCoroutine);
        backdropAnimCoroutine = StartCoroutine(AnimateBackdropRoutine());
    }

    private IEnumerator AnimateBackdropRoutine()
    {
        while (isMainMenuOpen && backdropRect != null)
        {
            float scale = 1.04f + Mathf.Sin(Time.unscaledTime * 0.25f) * 0.03f;
            backdropRect.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }
    }

    #region Button Actions (Main Menu & Pause)
    public void OnPlayClicked()
    {
        if (isTransitioning) return;
        AudioManager.Instance?.PlayUIClickSFX();
        StartCoroutine(StartNewInvestigationRoutine());
    }

    private IEnumerator StartNewInvestigationRoutine()
    {
        isTransitioning = true;

        if (guideModalRoot != null) guideModalRoot.SetActive(false);
        if (settingsModalRoot != null) settingsModalRoot.SetActive(false);

        // Siapkan playthrough baru (statistik)
        GameProgressionManager.Instance?.ResetRunStatsForNewGame();

        // Fade out Main Menu halus
        if (mainMenuCanvasGroup != null)
        {
            float dur = 0.45f;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                mainMenuCanvasGroup.alpha = 1f - (t / dur);
                yield return null;
            }
            mainMenuCanvasGroup.alpha = 0f;
        }

        isMainMenuOpen = false;
        if (mainMenuRoot != null) mainMenuRoot.SetActive(false);

        // Mulai Opening Cutscene jika tersedia, atau langsung gameplay
        OpeningCutsceneUI opening = OpeningCutsceneUI.Instance ?? FindObjectOfType<OpeningCutsceneUI>(true);
        if (opening != null)
        {
            TimerUI.Instance?.ResetTimer();
            opening.PlayCutscene();
        }
        else
        {
            ApplyMenuLocks(false);
            TimerUI.Instance?.ResetTimer();
            TimerUI.Instance?.StartTimer();
            AudioManager.Instance?.PlayGameplayBGM(1.0f);
        }

        isTransitioning = false;
    }

    public void OpenPauseMenu()
    {
        if (isMainMenuOpen || isPauseMenuOpen) return;
        AudioManager.Instance?.PlayUIClickSFX();

        isPauseMenuOpen = true;
        Time.timeScale = 0f;

        if (TimerUI.Instance != null) TimerUI.Instance.PauseTimer();
        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        if (player != null) player.IsMovementLocked = true;

        if (pauseMenuRoot != null)
        {
            pauseMenuRoot.SetActive(true);
            pauseMenuRoot.transform.SetAsLastSibling();
        }
    }

    public void ResumeFromPause()
    {
        if (!isPauseMenuOpen) return;
        AudioManager.Instance?.PlayUIClickSFX();

        if (guideModalRoot != null) guideModalRoot.SetActive(false);
        if (settingsModalRoot != null) settingsModalRoot.SetActive(false);

        isPauseMenuOpen = false;
        if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);

        Time.timeScale = 1f;
        if (TimerUI.Instance != null) TimerUI.Instance.ResumeTimer();

        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        if (player != null) player.IsMovementLocked = false;
    }

    public void OnRestartLoopFromPause()
    {
        AudioManager.Instance?.PlayUIClickSFX();
        isPauseMenuOpen = false;
        if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);
        if (guideModalRoot != null) guideModalRoot.SetActive(false);
        if (settingsModalRoot != null) settingsModalRoot.SetActive(false);

        Time.timeScale = 1f;
        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.TriggerFail("Siklus waktu diulang manual ke pukul 11:00.", false);
        }
        else
        {
            GameProgressionManager.Instance?.HandleLoopReset("Reset manual dari menu jeda");
            TimerUI.Instance?.ResetTimer();
            TimerUI.Instance?.StartTimer();
        }
    }

    public void ReturnToMainMenu()
    {
        if (isTransitioning) return;
        AudioManager.Instance?.PlayUIClickSFX();
        StartCoroutine(ReturnToMainMenuRoutine());
    }

    private IEnumerator ReturnToMainMenuRoutine()
    {
        isTransitioning = true;
        Time.timeScale = 1f;

        isPauseMenuOpen = false;
        if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);
        if (guideModalRoot != null) guideModalRoot.SetActive(false);
        if (settingsModalRoot != null) settingsModalRoot.SetActive(false);

        // Reset progres dan kembalikan pemain ke posisi awal Gerbong 1
        ResetGameplayStateSilently();

        OpenMainMenuImmediate();
        AudioManager.Instance?.PlayCutsceneBGM(0.9f);
        yield return null;

        isTransitioning = false;
    }

    private void ResetGameplayStateSilently()
    {
        if (DetectiveNotebookUI.IsOpen) DetectiveNotebookUI.Instance?.CloseNotebook();
        ItemPopupUI.Instance?.ClosePopup();
        NPCDialogueUI.Instance?.CloseDialogue();
        SuitcaseLockUI.Instance?.ResetLockState();
        WireCutMinigameUI.Instance?.ResetMinigame();
        EngineLockMinigameUI.Instance?.CloseMinigameUI();

        TrainLightingManager.Instance?.RestoreNormalLighting();
        GameProgressionManager.Instance?.ResetRunStatsForNewGame();

        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.ResetStateForNewRun("Kembali ke Menu Utama");
        }
        else
        {
            GameProgressionManager.Instance?.HandleLoopReset("Kembali ke Menu Utama");
            foreach (var npc3 in FindObjectsOfType<NPC3Passenger>(true))
            {
                if (npc3 != null) npc3.ResetForNewLoop(true);
            }
            FindObjectOfType<TrainNPC>()?.ResetToSeatA();
            FindObjectOfType<NPC2Character>()?.ResetToSittingPosition();
            FindObjectOfType<SuitcaseObject>()?.ResetSuitcaseState();
            FindObjectOfType<InventoryUI>(true)?.ResetInventory();
            FindObjectOfType<ConductorAI>()?.ResetToGuardPost();
            DetectiveNotebookUI.Instance?.ResetAllTasksAndNotebook();
        }

        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        TrainCarriage g1 = null;
        foreach (var c in FindObjectsOfType<TrainCarriage>())
        {
            if (c.CarriageName.Contains("1") || c.name.Contains("1")) { g1 = c; break; }
        }
        if (player != null)
        {
            if (g1 != null) player.SetCarriage(g1);
            player.Teleport(new Vector3(-0.1f, -1.87f, -1.38f));
            player.SetMovementLocked(true);
        }
        CameraFollow2D cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow2D>() : FindObjectOfType<CameraFollow2D>();
        if (cam != null)
        {
            if (g1 != null) cam.SetCarriage(g1);
            cam.SnapToTarget();
        }

        TimerUI.Instance?.ResetTimer();
        TimerUI.Instance?.PauseTimer();
    }

    public void OpenGuidePanel()
    {
        AudioManager.Instance?.PlayUIClickSFX();
        if (guideModalRoot != null)
        {
            guideModalRoot.SetActive(true);
            guideModalRoot.transform.SetAsLastSibling();
        }
    }

    public void OpenSettingsPanel()
    {
        AudioManager.Instance?.PlayUIClickSFX();
        SyncSlidersFromAudioManager();
        if (settingsModalRoot != null)
        {
            settingsModalRoot.SetActive(true);
            settingsModalRoot.transform.SetAsLastSibling();
        }
    }

    public void OnQuitClicked()
    {
        AudioManager.Instance?.PlayUIClickSFX();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        ScreenFader.Instance?.ShowBanner("Untuk keluar dari versi WebGL, silakan tutup tab browser.", 2.2f);
#else
        Application.Quit();
#endif
    }
    #endregion

    #region Audio Slider Callbacks
    private void SyncSlidersFromAudioManager()
    {
        AudioManager am = AudioManager.Instance;
        if (am == null) return;

        if (masterSlider != null) masterSlider.SetValueWithoutNotify(am.MasterVolume);
        if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(am.BGMVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(am.SFXVolume);
        UpdateVolumeLabels(am.MasterVolume, am.BGMVolume, am.SFXVolume);
    }

    private void UpdateVolumeLabels(float master, float bgm, float sfx)
    {
        if (masterValueTMP != null) masterValueTMP.text = $"{Mathf.RoundToInt(master * 100f)}%";
        if (bgmValueTMP != null) bgmValueTMP.text = $"{Mathf.RoundToInt(bgm * 100f)}%";
        if (sfxValueTMP != null) sfxValueTMP.text = $"{Mathf.RoundToInt(sfx * 100f)}%";
    }
    #endregion

    #region Procedural UI Builder
    public void EnsureMenuUIBuilt()
    {
        if (menuCanvas == null)
        {
            GameObject cObj = new GameObject("Canvas_MainMenu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cObj.transform.SetParent(transform, false);
            menuCanvas = cObj.GetComponent<Canvas>();
            menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            menuCanvas.sortingOrder = 600;

            CanvasScaler scaler = cObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        if (mainMenuRoot == null) BuildMainMenuPanel();
        if (pauseMenuRoot == null) BuildPauseMenuPanel();
        if (guideModalRoot == null) BuildGuideModal();
        if (settingsModalRoot == null) BuildSettingsModal();
    }

    private void BuildMainMenuPanel()
    {
        mainMenuRoot = new GameObject("Panel_MainMenu", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        mainMenuRoot.transform.SetParent(menuCanvas.transform, false);
        mainMenuCanvasGroup = mainMenuRoot.GetComponent<CanvasGroup>();

        RectTransform rootRT = mainMenuRoot.GetComponent<RectTransform>();
        rootRT.anchorMin = Vector2.zero;
        rootRT.anchorMax = Vector2.one;
        rootRT.sizeDelta = Vector2.zero;
        mainMenuRoot.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.09f, 1f);

        // Backdrop Ilustrasi Kereta Malam
        GameObject bgObj = new GameObject("Backdrop_Art", typeof(RectTransform), typeof(Image));
        bgObj.transform.SetParent(mainMenuRoot.transform, false);
        backdropRect = bgObj.GetComponent<RectTransform>();
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.sizeDelta = Vector2.zero;
        Image bgImg = bgObj.GetComponent<Image>();
        if (backdropSprite != null)
        {
            bgImg.sprite = backdropSprite;
            bgImg.preserveAspect = false;
            bgImg.color = new Color(0.84f, 0.84f, 0.88f, 1f);
        }
        else
        {
            bgImg.color = new Color(0.06f, 0.08f, 0.14f, 1f);
        }

        // Vignette Overlay Gelap (menjaga atmosfer kereta malam tanpa meredupkan ilustrasi secara berlebihan)
        GameObject vigObj = new GameObject("Backdrop_Vignette", typeof(RectTransform), typeof(Image));
        vigObj.transform.SetParent(mainMenuRoot.transform, false);
        RectTransform vigRT = vigObj.GetComponent<RectTransform>();
        vigRT.anchorMin = Vector2.zero;
        vigRT.anchorMax = Vector2.one;
        vigRT.sizeDelta = Vector2.zero;
        Image vigImg = vigObj.GetComponent<Image>();
        vigImg.color = new Color(0.02f, 0.03f, 0.06f, 0.34f);
        vigImg.raycastTarget = false;

        bool hasParchment = cardFrameSprite != null;
        Color inkHeading = hasParchment ? new Color(0.05f, 0.05f, 0.05f, 1f) : new Color(0.95f, 0.78f, 0.28f, 1f);
        Color inkSub = hasParchment ? new Color(0.06f, 0.06f, 0.06f, 1f) : new Color(0.84f, 0.87f, 0.94f, 0.95f);

        // Kartu Menu Tengah (Proporsi sesuai desain vintage frame)
        GameObject card = CreateStyledCard("MainMenu_Card", mainMenuRoot.transform, new Vector2(768f, 684f));
        card.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 18f);

        // Badge Genre
        CreateText("Text_GenreBadge", card.transform, new Vector2(0f, -72f), new Vector2(560f, 32f),
            "[ 2D SIDE-SCROLLING MYSTERY PUZZLE ]", 16.5f, FontStyles.Bold, inkHeading, TextAlignmentOptions.Center, fontBold);

        // Judul Game (pakai sprite ukiran emas jika tersedia, fallback ke teks TMP)
        if (titleBannerSprite != null)
        {
            GameObject titleObj = new GameObject("Image_GameTitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            titleObj.transform.SetParent(card.transform, false);
            RectTransform tRT = titleObj.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0.5f, 1f);
            tRT.anchorMax = new Vector2(0.5f, 1f);
            tRT.pivot = new Vector2(0.5f, 1f);
            tRT.anchoredPosition = new Vector2(0f, -106f);
            tRT.sizeDelta = new Vector2(590f, 114f);

            Image tImg = titleObj.GetComponent<Image>();
            tImg.sprite = titleBannerSprite;
            tImg.preserveAspect = true;
            tImg.color = Color.white;
            tImg.raycastTarget = false;
        }
        else
        {
            CreateText("Text_GameTitle", card.transform, new Vector2(0f, -114f), new Vector2(620f, 76f),
                "THE LAST TRAIN AT 12", 42f, FontStyles.Bold, inkHeading, TextAlignmentOptions.Center, fontBold);
        }

        // Subjudul
        CreateText("Text_Subtitle", card.transform, new Vector2(0f, -228f), new Vector2(600f, 64f),
            "Terjebak dalam siklus waktu 11:00 – 12:00.\nKumpulkan petunjuk, pecahkan puzzle, dan hentikan anomali kereta.",
            17.5f, FontStyles.Normal, inkSub, TextAlignmentOptions.Center, fontRegular);

        // 4 Tombol Utama menggunakan sprite bergaya kuningan-kayu-merah (teks putih kontras di tombol gelap)
#if UNITY_WEBGL && !UNITY_EDITOR
        Button playBtn = CreateMenuButton("Btn_Play", card.transform, new Vector2(0f, -326f), new Vector2(504f, 82f),
            new Color(0.76f, 0.56f, 0.14f, 1f), "MULAI INVESTIGASI", fontBold, btnPrimarySprite, 21f, Color.white);
        playBtn.onClick.AddListener(OnPlayClicked);

        Button guideBtn = CreateMenuButton("Btn_Guide", card.transform, new Vector2(0f, -424f), new Vector2(446f, 76f),
            new Color(0.16f, 0.21f, 0.30f, 1f), "PANDUAN & KONTROL", fontBold, btnSecondarySprite, 19.5f, Color.white);
        guideBtn.onClick.AddListener(OpenGuidePanel);

        Button settingsBtn = CreateMenuButton("Btn_Settings", card.transform, new Vector2(0f, -512f), new Vector2(446f, 76f),
            new Color(0.16f, 0.21f, 0.30f, 1f), "PENGATURAN AUDIO", fontBold, btnSecondarySprite, 19.5f, Color.white);
        settingsBtn.onClick.AddListener(OpenSettingsPanel);
#else
        Button playBtn = CreateMenuButton("Btn_Play", card.transform, new Vector2(0f, -308f), new Vector2(504f, 80f),
            new Color(0.76f, 0.56f, 0.14f, 1f), "MULAI INVESTIGASI", fontBold, btnPrimarySprite, 21f, Color.white);
        playBtn.onClick.AddListener(OnPlayClicked);

        Button guideBtn = CreateMenuButton("Btn_Guide", card.transform, new Vector2(0f, -394f), new Vector2(446f, 75f),
            new Color(0.16f, 0.21f, 0.30f, 1f), "PANDUAN & KONTROL", fontBold, btnSecondarySprite, 19.5f, Color.white);
        guideBtn.onClick.AddListener(OpenGuidePanel);

        Button settingsBtn = CreateMenuButton("Btn_Settings", card.transform, new Vector2(0f, -471f), new Vector2(446f, 75f),
            new Color(0.16f, 0.21f, 0.30f, 1f), "PENGATURAN AUDIO", fontBold, btnSecondarySprite, 19.5f, Color.white);
        settingsBtn.onClick.AddListener(OpenSettingsPanel);

        Button quitBtn = CreateMenuButton("Btn_Quit", card.transform, new Vector2(0f, -548f), new Vector2(446f, 75f),
            new Color(0.38f, 0.14f, 0.16f, 1f), "KELUAR", fontBold, btnDangerSprite, 19.5f, Color.white);
        quitBtn.onClick.AddListener(OnQuitClicked);
#endif

        // Footer Info di bawah kartu menu (sesuai tampilan referensi)
        TextMeshProUGUI footerTMP = CreateText("Text_Footer", mainMenuRoot.transform, new Vector2(0f, 52f), new Vector2(720f, 34f),
            "Workshop Kecerdasan Buatan untuk Game  ·  PENS", 18f, FontStyles.Normal, new Color(0.94f, 0.90f, 0.82f, 0.92f), TextAlignmentOptions.Center, fontRegular);
        RectTransform fRT = footerTMP.rectTransform;
        fRT.anchorMin = new Vector2(0.5f, 0f);
        fRT.anchorMax = new Vector2(0.5f, 0f);
        fRT.pivot = new Vector2(0.5f, 0.5f);
        fRT.anchoredPosition = new Vector2(0f, 54f);
        Shadow fShadow = footerTMP.gameObject.AddComponent<Shadow>();
        fShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        fShadow.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private void BuildPauseMenuPanel()
    {
        pauseMenuRoot = new GameObject("Panel_PauseMenu", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        pauseMenuRoot.transform.SetParent(menuCanvas.transform, false);
        RectTransform rt = pauseMenuRoot.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
        pauseMenuRoot.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.06f, 0.78f);

        bool hasParchment = cardFrameSprite != null;
        Color headingInk = hasParchment ? new Color(0.05f, 0.05f, 0.05f, 1f) : new Color(0.95f, 0.80f, 0.30f, 1f);

        GameObject card = CreateStyledCard("PauseMenu_Card", pauseMenuRoot.transform, new Vector2(640f, 600f));

        CreateText("Text_PauseTitle", card.transform, new Vector2(0f, -72f), new Vector2(460f, 48f),
            "PERMAINAN DIJEDA", 30f, FontStyles.Bold, headingInk, TextAlignmentOptions.Center, fontBold);

        Button resumeBtn = CreateMenuButton("Btn_Resume", card.transform, new Vector2(0f, -146f), new Vector2(420f, 68f),
            new Color(0.18f, 0.50f, 0.24f, 1f), "LANJUTKAN", fontBold, btnPrimarySprite, 19f);
        resumeBtn.onClick.AddListener(ResumeFromPause);

        Button guideBtn = CreateMenuButton("Btn_PauseGuide", card.transform, new Vector2(0f, -222f), new Vector2(380f, 64f),
            new Color(0.16f, 0.21f, 0.30f, 1f), "PANDUAN & KONTROL", fontBold, btnSecondarySprite, 18f);
        guideBtn.onClick.AddListener(OpenGuidePanel);

        Button settingsBtn = CreateMenuButton("Btn_PauseSettings", card.transform, new Vector2(0f, -294f), new Vector2(380f, 64f),
            new Color(0.16f, 0.21f, 0.30f, 1f), "PENGATURAN AUDIO", fontBold, btnSecondarySprite, 18f);
        settingsBtn.onClick.AddListener(OpenSettingsPanel);

        Button resetBtn = CreateMenuButton("Btn_RestartLoop", card.transform, new Vector2(0f, -366f), new Vector2(380f, 64f),
            new Color(0.55f, 0.38f, 0.14f, 1f), "ULANGI SIKLUS (11:00)", fontBold, btnSecondarySprite, 18f);
        resetBtn.onClick.AddListener(OnRestartLoopFromPause);

        Button mainBtn = CreateMenuButton("Btn_BackToMain", card.transform, new Vector2(0f, -438f), new Vector2(380f, 64f),
            new Color(0.42f, 0.15f, 0.18f, 1f), "KEMBALI KE MENU UTAMA", fontBold, btnDangerSprite, 17.5f);
        mainBtn.onClick.AddListener(ReturnToMainMenu);

        pauseMenuRoot.SetActive(false);
    }

    private void BuildGuideModal()
    {
        guideModalRoot = new GameObject("Modal_Guide", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        guideModalRoot.transform.SetParent(menuCanvas.transform, false);
        RectTransform rt = guideModalRoot.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
        guideModalRoot.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

        bool hasParchment = cardFrameSprite != null;
        Color headingInk = hasParchment ? new Color(0.05f, 0.05f, 0.05f, 1f) : new Color(0.95f, 0.80f, 0.30f, 1f);
        Color bodyInk = hasParchment ? new Color(0.05f, 0.05f, 0.05f, 1f) : new Color(0.92f, 0.94f, 0.98f, 1f);

        GameObject card = CreateStyledCard("Guide_Card", guideModalRoot.transform, new Vector2(920f, 720f));

        CreateText("Text_GuideTitle", card.transform, new Vector2(0f, -74f), new Vector2(720f, 42f),
            "PANDUAN & KONTROL INVESTIGASI", 27f, FontStyles.Bold, headingInk, TextAlignmentOptions.Center, fontBold);

        string guideBody =
            "<b>KONTROL PEMAIN</b>\n" +
            "• <b>[A] / [D] atau Panah Kiri/Kanan</b> : Berjalan menyusuri gerbong kereta\n" +
            "• <b>[E]</b> : Berinteraksi dengan penumpang, objek, petunjuk, & pintu gerbong\n" +
            "• <b>[Tab] / [Q]</b> : Membuka Buku Catatan Detektif (Daftar Barang & 4 Slot Tugas)\n" +
            "• <b>[F]</b> : Menyalakan / mematikan Senter saat listrik gerbong padam\n" +
            "• <b>[C] / [S]</b> : Bersembunyi di bayangan saat Kondektur berpatroli\n" +
            "• <b>[T]</b> : Mempercepat laju waktu (1x / 4x / 8x) saat menunggu jadwal NPC\n" +
            "• <b>[Esc]</b> : Menjeda permainan atau menutup jendela UI\n\n" +
            "<b>ATURAN SIKLUS WAKTU & PUZZLE</b>\n" +
            "• Waktu berjalan dari pukul <b>11:00</b> menuju <b>12:00</b>. Jika waktu habis atau ketahuan, siklus mengulang ke 11:00.\n" +
            "• Amati rutinitas NPC, baca petunjuk poster rute di dinding untuk membuka gembok koper, dan tutup kembali koper setelah mengambil kunci.\n" +
            "• Di panel listrik Gerbong Mekanik, hitung & potong <b>2 kabel</b> yang jumlah voltasenya menurunkan beban tepat ke <b>0V</b> (salah potong memicu korsleting!).";

        CreateText("Text_GuideBody", card.transform, new Vector2(0f, -134f), new Vector2(730f, 410f),
            guideBody, 17.5f, FontStyles.Normal, bodyInk, TextAlignmentOptions.TopLeft, fontRegular);

        Button closeBtn = CreateMenuButton("Btn_CloseGuide", card.transform, new Vector2(0f, -568f), new Vector2(280f, 68f),
            new Color(0.72f, 0.52f, 0.16f, 1f), "TUTUP", fontBold, btnPrimarySprite, 19f);
        closeBtn.onClick.AddListener(() =>
        {
            AudioManager.Instance?.PlayUIClickSFX();
            guideModalRoot.SetActive(false);
        });

        guideModalRoot.SetActive(false);
    }

    private void BuildSettingsModal()
    {
        settingsModalRoot = new GameObject("Modal_Settings", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        settingsModalRoot.transform.SetParent(menuCanvas.transform, false);
        RectTransform rt = settingsModalRoot.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
        settingsModalRoot.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

        bool hasParchment = cardFrameSprite != null;
        Color headingInk = hasParchment ? new Color(0.05f, 0.05f, 0.05f, 1f) : new Color(0.95f, 0.80f, 0.30f, 1f);

        GameObject card = CreateStyledCard("Settings_Card", settingsModalRoot.transform, new Vector2(720f, 560f));

        CreateText("Text_SettingsTitle", card.transform, new Vector2(0f, -74f), new Vector2(540f, 42f),
            "PENGATURAN AUDIO", 27f, FontStyles.Bold, headingInk, TextAlignmentOptions.Center, fontBold);

        CreateVolumeRow("Master", card.transform, -160f, "Volume Master", out masterSlider, out masterValueTMP);
        CreateVolumeRow("BGM", card.transform, -240f, "Musik Latar (BGM)", out bgmSlider, out bgmValueTMP);
        CreateVolumeRow("SFX", card.transform, -320f, "Efek Suara & Ketikan", out sfxSlider, out sfxValueTMP);

        masterSlider.onValueChanged.AddListener(v =>
        {
            AudioManager.Instance?.SetMasterVolume(v);
            UpdateVolumeLabels(v, bgmSlider.value, sfxSlider.value);
        });
        bgmSlider.onValueChanged.AddListener(v =>
        {
            AudioManager.Instance?.SetBGMVolume(v);
            UpdateVolumeLabels(masterSlider.value, v, sfxSlider.value);
        });
        sfxSlider.onValueChanged.AddListener(v =>
        {
            AudioManager.Instance?.SetSFXVolume(v);
            UpdateVolumeLabels(masterSlider.value, bgmSlider.value, v);
        });

        Button closeBtn = CreateMenuButton("Btn_CloseSettings", card.transform, new Vector2(0f, -412f), new Vector2(300f, 68f),
            new Color(0.72f, 0.52f, 0.16f, 1f), "SIMPAN & TUTUP", fontBold, btnPrimarySprite, 19f);
        closeBtn.onClick.AddListener(() =>
        {
            AudioManager.Instance?.PlayUIClickSFX();
            settingsModalRoot.SetActive(false);
        });

        SyncSlidersFromAudioManager();
        settingsModalRoot.SetActive(false);
    }

    private void CreateVolumeRow(string id, Transform parent, float yPos, string label, out Slider slider, out TextMeshProUGUI valueTMP)
    {
        bool hasParchment = cardFrameSprite != null;
        Color labelInk = hasParchment ? new Color(0.05f, 0.05f, 0.05f, 1f) : Color.white;
        Color valInk = hasParchment ? new Color(0.05f, 0.05f, 0.05f, 1f) : new Color(0.95f, 0.80f, 0.30f, 1f);

        CreateText($"Label_{id}", parent, new Vector2(-125f, yPos), new Vector2(240f, 34f),
            label, 18f, FontStyles.Bold, labelInk, TextAlignmentOptions.Left, fontRegular);

        valueTMP = CreateText($"Value_{id}", parent, new Vector2(215f, yPos), new Vector2(80f, 34f),
            "100%", 17f, FontStyles.Bold, valInk, TextAlignmentOptions.Right, fontBold);

        GameObject sliderObj = new GameObject($"Slider_{id}", typeof(RectTransform), typeof(Slider));
        sliderObj.transform.SetParent(parent, false);
        RectTransform sRT = sliderObj.GetComponent<RectTransform>();
        sRT.anchorMin = new Vector2(0.5f, 1f);
        sRT.anchorMax = new Vector2(0.5f, 1f);
        sRT.pivot = new Vector2(0.5f, 1f);
        sRT.anchoredPosition = new Vector2(55f, yPos - 8f);
        sRT.sizeDelta = new Vector2(220f, 20f);

        // Track background
        GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgObj.transform.SetParent(sliderObj.transform, false);
        RectTransform bgRT = bgObj.GetComponent<RectTransform>();
        bgRT.anchorMin = new Vector2(0f, 0.25f);
        bgRT.anchorMax = new Vector2(1f, 0.75f);
        bgRT.sizeDelta = Vector2.zero;
        bgObj.GetComponent<Image>().color = hasParchment ? new Color(0.28f, 0.19f, 0.12f, 0.9f) : new Color(0.22f, 0.25f, 0.34f, 1f);

        // Fill Area
        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform faRT = fillArea.GetComponent<RectTransform>();
        faRT.anchorMin = new Vector2(0f, 0.25f);
        faRT.anchorMax = new Vector2(1f, 0.75f);
        faRT.sizeDelta = Vector2.zero;

        GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObj.transform.SetParent(fillArea.transform, false);
        RectTransform fRT = fillObj.GetComponent<RectTransform>();
        fRT.anchorMin = Vector2.zero;
        fRT.anchorMax = Vector2.one;
        fRT.sizeDelta = Vector2.zero;
        fillObj.GetComponent<Image>().color = new Color(0.78f, 0.54f, 0.16f, 1f);

        // Handle
        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderObj.transform, false);
        RectTransform haRT = handleArea.GetComponent<RectTransform>();
        haRT.anchorMin = Vector2.zero;
        haRT.anchorMax = Vector2.one;
        haRT.sizeDelta = Vector2.zero;

        GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleObj.transform.SetParent(handleArea.transform, false);
        RectTransform hRT = handleObj.GetComponent<RectTransform>();
        hRT.sizeDelta = new Vector2(22f, 26f);
        handleObj.GetComponent<Image>().color = hasParchment ? new Color(0.12f, 0.08f, 0.05f, 1f) : Color.white;

        slider = sliderObj.GetComponent<Slider>();
        slider.fillRect = fRT;
        slider.handleRect = hRT;
        slider.targetGraphic = handleObj.GetComponent<Image>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
    }

    private GameObject CreateStyledCard(string name, Transform parent, Vector2 size)
    {
        GameObject card = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        card.transform.SetParent(parent, false);
        RectTransform rt = card.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;

        Image cardImg = card.GetComponent<Image>();
        if (cardFrameSprite != null)
        {
            cardImg.sprite = cardFrameSprite;
            cardImg.preserveAspect = false;
            cardImg.color = Color.white;
        }
        else
        {
            cardImg.color = new Color(0.07f, 0.08f, 0.13f, 0.96f);
            Outline outline = card.AddComponent<Outline>();
            outline.effectColor = new Color(0.92f, 0.75f, 0.28f, 0.95f);
            outline.effectDistance = new Vector2(3f, -3f);
        }
        return card;
    }

    private TextMeshProUGUI CreateText(string name, Transform parent, Vector2 anchoredTopPos, Vector2 size,
        string content, float fontSize, FontStyles style, Color color, TextAlignmentOptions align, TMP_FontAsset font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = anchoredTopPos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.enableWordWrapping = true;
        tmp.text = content;
        tmp.raycastTarget = false;
        return tmp;
    }

    private Button CreateMenuButton(string name, Transform parent, Vector2 anchoredTopPos, Vector2 size,
        Color fallbackColor, string label, TMP_FontAsset font, Sprite customSprite = null, float labelFontSize = 18f, Color? customLabelColor = null)
    {
        GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = anchoredTopPos;
        rt.sizeDelta = size;

        Image img = btnObj.GetComponent<Image>();
        if (customSprite != null)
        {
            img.sprite = customSprite;
            img.preserveAspect = true;
            img.color = Color.white;
        }
        else
        {
            img.color = fallbackColor;
            Outline outline = btnObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.92f, 0.75f, 0.28f, 0.45f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        Button btn = btnObj.GetComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.16f, 1.16f, 1.16f, 1f);
        cb.pressedColor = new Color(0.80f, 0.80f, 0.80f, 1f);
        btn.colors = cb;

        GameObject txtObj = new GameObject("Text_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform tRT = txtObj.GetComponent<RectTransform>();
        tRT.anchorMin = Vector2.zero;
        tRT.anchorMax = Vector2.one;
        tRT.sizeDelta = Vector2.zero;

        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = labelFontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = customLabelColor ?? Color.white;
        tmp.text = label;
        tmp.raycastTarget = false;

        Shadow txtShadow = txtObj.AddComponent<Shadow>();
        txtShadow.effectColor = new Color(0f, 0f, 0f, 0.78f);
        txtShadow.effectDistance = new Vector2(1.5f, -1.5f);

        return btn;
    }
    #endregion
}

