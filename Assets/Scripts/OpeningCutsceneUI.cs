using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Sistem Opening Cutscene Sinematik 3 Panel sebelum gameplay dimulai:
/// Panel 1: Karakter Terbangun di atas kursi busa gerbong, kebingungan menatap jendela gelap.
///          Dialog: "Aneh... rasanya aku sudah tertidur lama sekali..."
/// Panel 2: Cek Waktu (Close-up jam saku kuningan di tangan karakter menunjukkan tepat pukul 11:00).
///          Dialog: "Jam 11:00 lagi? Kenapa keretanya tidak sampai-sampai?"
/// Panel 3: Berdiri & Siap Eksplorasi (Karakter berdiri di lorong gerbong, menatap pintu transisi depan).
///          Dialog: "Aku harus mencari tahu apa yang terjadi di kereta ini."
/// 
/// Dilengkapi transisi fade halus, efek typewriter teks, animasi Ken Burns pada ilustrasi,
/// tombol lewati (Skip), dan otomatis membuka kontrol gameplay saat cutscene usai.
/// </summary>
[DisallowMultipleComponent]
public class OpeningCutsceneUI : MonoBehaviour
{
    public static OpeningCutsceneUI Instance { get; private set; }

    /// <summary>
    /// Menandakan apakah cutscene pembuka sedang berlangsung
    /// </summary>
    public static bool IsPlaying => Instance != null && Instance.isPlaying;

    [System.Serializable]
    public class CutscenePanel
    {
        public string panelName;
        public Sprite illustration;
        public string speakerName = "Karakter Utama";
        [TextArea(2, 4)]
        public string dialogueText;
    }

    [Header("Pengaturan Cutscene")]
    [Tooltip("Mainkan cutscene secara otomatis begitu game dimulai")]
    [SerializeField] private bool playOnStart = true;

    [Tooltip("Daftar panel cutscene yang akan ditampilkan")]
    [SerializeField] private List<CutscenePanel> panels = new List<CutscenePanel>();

    [Header("Kecepatan Animasi & Teks")]
    [Tooltip("Kecepatan ketikan teks (karakter per detik)")]
    [SerializeField] private float typewriterSpeed = 35f;
    [Tooltip("Durasi transisi fade antar panel (detik)")]
    [SerializeField] private float fadeDuration = 0.6f;
    [Tooltip("Intensitas zoom halus Ken Burns pada ilustrasi")]
    [SerializeField] private float kenBurnsZoomAmount = 1.04f;

    [Header("Referensi UI")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private GameObject cutsceneRoot;
    [SerializeField] private Image illustrationImage;
    [SerializeField] private CanvasGroup illustrationCanvasGroup;
    [SerializeField] private RectTransform illustrationRect;
    [SerializeField] private GameObject dialogueBoxRoot;
    [SerializeField] private TextMeshProUGUI speakerNameText;
    [SerializeField] private TextMeshProUGUI dialogueContentText;
    [SerializeField] private TextMeshProUGUI nextPromptText;
    [SerializeField] private Button skipButton;
    [SerializeField] private CanvasGroup screenFaderGroup;

    // State Internal
    private bool isPlaying = false;
    private int currentPanelIndex = 0;
    private bool isTyping = false;
    private bool canAdvance = false;
    private Coroutine typewriterCoroutine;
    private Coroutine panelTransitionCoroutine;
    private Coroutine kenBurnsCoroutine;
    private Action onFinishedCallback;

    public event Action OnCutsceneFinished;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInitialize()
    {
        if (Instance == null)
        {
            OpeningCutsceneUI existing = FindObjectOfType<OpeningCutsceneUI>();
            if (existing == null)
            {
                GameObject go = new GameObject("[OpeningCutscene_Manager]");
                existing = go.AddComponent<OpeningCutsceneUI>();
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

        LoadAssetsIfNeeded();
        EnsureUIBuilt();
    }

    private void Start()
    {
        if (playOnStart)
        {
            StartCoroutine(DelayedPlay());
        }
        else if (cutsceneRoot != null)
        {
            cutsceneRoot.SetActive(false);
        }
    }

    private IEnumerator DelayedPlay()
    {
        // Tunggu 1 frame agar sistem lain (MainMenu, Timer, Player) selesai inisialisasi Start()
        yield return null;
        if (MainMenuUI.IsMainMenuShowing)
        {
            if (cutsceneRoot != null) cutsceneRoot.SetActive(false);
            yield break;
        }
        PlayCutscene();
    }

    private void Update()
    {
        if (!isPlaying) return;

        // Tombol Spasi, Enter, E, atau Klik Kiri untuk lanjut / percepat teks
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || 
            Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0))
        {
            HandleAdvanceInput();
        }
        else if (Input.GetKeyDown(KeyCode.Escape))
        {
            SkipCutscene();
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
            panels = new List<CutscenePanel>();

            Sprite p1 = null, p2 = null, p3 = null;
#if UNITY_EDITOR
            p1 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Cutscene/Cutscene_Panel_1.jpg");
            p2 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Cutscene/Cutscene_Panel_2.jpg");
            p3 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Cutscene/Cutscene_Panel_3.jpg");
#endif

            panels.Add(new CutscenePanel
            {
                panelName = "Panel 1: Karakter Terbangun",
                illustration = p1,
                speakerName = "Karakter Utama",
                dialogueText = "Aneh... rasanya aku sudah tertidur lama sekali..."
            });

            panels.Add(new CutscenePanel
            {
                panelName = "Panel 2: Cek Waktu (Pukul 11:00)",
                illustration = p2,
                speakerName = "Karakter Utama",
                dialogueText = "Jam 11:00 lagi? Kenapa keretanya tidak sampai-sampai?"
            });

            panels.Add(new CutscenePanel
            {
                panelName = "Panel 3: Berdiri & Siap Eksplorasi",
                illustration = p3,
                speakerName = "Karakter Utama",
                dialogueText = "Aku harus mencari tahu apa yang terjadi di kereta ini."
            });
        }
    }

    /// <summary>
    /// Memulai rangkaian pemutaran Opening Cutscene
    /// </summary>
    public void PlayCutscene(Action onFinished = null)
    {
        if (isPlaying) return;

        isPlaying = true;
        onFinishedCallback = onFinished;
        currentPanelIndex = 0;

        // Putar BGM Cutscene sinematik dramatis
        AudioManager.Instance?.PlayCutsceneBGM(0.8f);

        // Kunci input pergerakan pemain & jeda timer game saat cutscene berjalan
        LockGameplay(true);

        // Pastikan lampu menyala normal di awal cutscene
        TrainLightingManager.Instance?.RestoreNormalLighting();

        if (cutsceneRoot != null)
        {
            Canvas cutsceneCanvas = cutsceneRoot.GetComponent<Canvas>();
            if (cutsceneCanvas == null)
            {
                cutsceneCanvas = cutsceneRoot.AddComponent<Canvas>();
            }
            cutsceneCanvas.overrideSorting = true;
            cutsceneCanvas.sortingOrder = 500;

            if (cutsceneRoot.GetComponent<GraphicRaycaster>() == null)
            {
                cutsceneRoot.AddComponent<GraphicRaycaster>();
            }

            cutsceneRoot.transform.SetAsLastSibling();
            cutsceneRoot.SetActive(true);
        }

        if (panelTransitionCoroutine != null) StopCoroutine(panelTransitionCoroutine);
        panelTransitionCoroutine = StartCoroutine(PlayCutsceneSequence());
    }

    private IEnumerator PlayCutsceneSequence()
    {
        // 1. Awal layar gelap pekat
        if (screenFaderGroup != null)
        {
            screenFaderGroup.gameObject.SetActive(true);
            screenFaderGroup.alpha = 1f;
        }

        yield return new WaitForSecondsRealtime(0.25f);

        // 2. Putar panel satu per satu
        while (currentPanelIndex < panels.Count)
        {
            yield return StartCoroutine(DisplayCurrentPanel());
            currentPanelIndex++;
        }

        // 3. Layar Fade-out ke gameplay
        yield return StartCoroutine(FadeScreenTo(1f, 0.8f));

        FinishCutscene();

        // 4. Fade-in layar gameplay
        yield return StartCoroutine(FadeScreenTo(0f, 0.7f));
        if (screenFaderGroup != null)
        {
            screenFaderGroup.gameObject.SetActive(false);
        }
    }

    private IEnumerator DisplayCurrentPanel()
    {
        CutscenePanel panel = panels[currentPanelIndex];

        // Set Gambar Ilustrasi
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

        // Fade Out Layar Gelap Awal jika masih ada
        if (screenFaderGroup != null && screenFaderGroup.alpha > 0.05f)
        {
            yield return StartCoroutine(FadeScreenTo(0f, 0.4f));
        }

        // Tampilkan Nama Pembicara
        if (speakerNameText != null)
        {
            speakerNameText.text = panel.speakerName;
        }

        // Sembunyikan indikator lanjut saat teks mengetik
        canAdvance = false;
        if (nextPromptText != null)
        {
            nextPromptText.gameObject.SetActive(false);
        }

        // Efek Mesin Tik (Typewriter)
        if (typewriterCoroutine != null) StopCoroutine(typewriterCoroutine);
        typewriterCoroutine = StartCoroutine(TypeText(panel.dialogueText));

        // Tunggu pemain menekan tombol lanjut setelah kalimat selesai
        while (!canAdvance)
        {
            yield return null;
        }

        // Tunggu input pemain untuk pindah ke panel berikutnya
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
                // Instan selesai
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

            // Beri sedikit jeda lebih lama jika tanda baca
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
            // Klik saat masih mengetik -> Tampilkan seluruh kalimat langsung
            isTyping = false;
        }
    }

    /// <summary>
    /// Melewati (Skip) cutscene langsung menuju gameplay
    /// </summary>
    public void SkipCutscene()
    {
        if (!isPlaying) return;

        if (panelTransitionCoroutine != null) StopCoroutine(panelTransitionCoroutine);
        if (typewriterCoroutine != null) StopCoroutine(typewriterCoroutine);
        if (kenBurnsCoroutine != null) StopCoroutine(kenBurnsCoroutine);

        StartCoroutine(SkipTransition());
    }

    private IEnumerator SkipTransition()
    {
        yield return StartCoroutine(FadeScreenTo(1f, 0.35f));

        FinishCutscene();

        yield return StartCoroutine(FadeScreenTo(0f, 0.45f));
        if (screenFaderGroup != null)
        {
            screenFaderGroup.gameObject.SetActive(false);
        }
    }

    private void FinishCutscene()
    {
        isPlaying = false;

        if (cutsceneRoot != null)
        {
            cutsceneRoot.SetActive(false);
        }

        // Beralih ke BGM Gameplay dengan transisi crossfade mulus
        AudioManager.Instance?.PlayGameplayBGM(1.2f);

        // Buka kembali pergerakan pemain dan jalankan timer gameplay
        LockGameplay(false);

        onFinishedCallback?.Invoke();
        OnCutsceneFinished?.Invoke();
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
    }

    private void LockGameplay(bool locked)
    {
        // 1. Kunci Player Movement
        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        if (player != null)
        {
            player.IsMovementLocked = locked;
        }

        // 2. Atur Timer Gameplay
        if (TimerUI.Instance != null)
        {
            if (locked)
            {
                TimerUI.Instance.PauseTimer();
            }
            else
            {
                TimerUI.Instance.StartTimer();
            }
        }
    }

    #region Prosedural UI Builder
    public void EnsureUIBuilt()
    {
        if (canvas == null)
        {
            canvas = FindObjectOfType<Canvas>();
        }

        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas_Cutscene", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 95;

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

        if (cutsceneRoot == null)
        {
            BuildCutsceneHierarchy(fontBold, fontRegular);
        }
    }

    private void BuildCutsceneHierarchy(TMP_FontAsset fontBold, TMP_FontAsset fontRegular)
    {
        // 1. Root Cutscene Panel
        GameObject rootObj = new GameObject("Modal_OpeningCutscene", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Canvas), typeof(GraphicRaycaster));
        rootObj.transform.SetParent(canvas.transform, false);
        cutsceneRoot = rootObj;

        Canvas rootCanvas = rootObj.GetComponent<Canvas>();
        rootCanvas.overrideSorting = true;
        rootCanvas.sortingOrder = 500;
        rootObj.transform.SetAsLastSibling();

        RectTransform rootRT = rootObj.GetComponent<RectTransform>();
        rootRT.anchorMin = Vector2.zero;
        rootRT.anchorMax = Vector2.one;
        rootRT.sizeDelta = Vector2.zero;

        Image rootBg = rootObj.GetComponent<Image>();
        rootBg.color = Color.black; // Cinema black background

        // 2. Container Ilustrasi (Ken Burns & Widescreen)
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

        // 3. Cinematic Letterbox Bars (Top & Bottom Cinema Bars)
        CreateLetterboxBar("CinemaBar_Top", rootObj.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), 48f);
        CreateLetterboxBar("CinemaBar_Bottom", rootObj.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), 48f);

        // 4. Tombol Skip di Pojok Kanan Atas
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
        skipButton.onClick.AddListener(SkipCutscene);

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
        stTMP.color = new Color(0.92f, 0.82f, 0.52f, 0.95f); // Soft Gold
        stTMP.text = "Lewati [ESC] >>";

        // 5. Kotak Dialog Visual Novel di Bawah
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
        dbBg.color = new Color(0.06f, 0.07f, 0.10f, 0.92f); // Dark Slate Tint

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
        badgeImg.color = new Color(0.92f, 0.75f, 0.28f, 0.18f); // Translucent gold tint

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
        speakerNameText.color = new Color(0.96f, 0.78f, 0.26f, 1f); // Vibrant Gold
        speakerNameText.text = "Karakter Utama";

        // Teks Dialog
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
        dialogueContentText.text = "Aneh... rasanya aku sudah tertidur lama sekali...";

        // Prompt Indikator Lanjut (▶ Lanjut [Spasi / Klik])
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

        // 6. Layar Transisi Hitam (Screen Fader)
        GameObject faderObj = new GameObject("Screen_Fader", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        faderObj.transform.SetParent(rootObj.transform, false);
        RectTransform faderRT = faderObj.GetComponent<RectTransform>();
        faderRT.anchorMin = Vector2.zero;
        faderRT.anchorMax = Vector2.one;
        faderRT.sizeDelta = Vector2.zero;

        Image faderImg = faderObj.GetComponent<Image>();
        faderImg.color = Color.black;

        screenFaderGroup = faderObj.GetComponent<CanvasGroup>();
        screenFaderGroup.alpha = 1f;

        // Pastikan awal tertutup jika tidak play on start
        if (!playOnStart)
        {
            cutsceneRoot.SetActive(false);
        }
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
