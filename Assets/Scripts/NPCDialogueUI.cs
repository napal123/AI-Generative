using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// UI Dialog Interaktif bergaya Visual Novel / Homescapes (Austin style):
/// - Panel Parchment/Krem di bagian bawah layar dengan border cokelat tua
/// - Portrait/Bust Karakter di sebelah kiri (dengan opsi Thought Bubble di atas kepala)
/// - Name Badge Biru (Pill shape) di sudut kiri atas kotak dialog
/// - Teks dialog berwarna cokelat tinta dengan efek mesin tik (typewriter)
/// - Tombol SKIP >> di kiri bawah dan panah ▼ berdenyut di kanan bawah
/// </summary>
public class NPCDialogueUI : MonoBehaviour
{
    public static NPCDialogueUI Instance { get; private set; }

    [Header("Referensi UI Dialog")]
    [Tooltip("Panel induk dialog (akan diaktifkan saat dialog mulai)")]
    [SerializeField] private GameObject dialogueRoot;

    [Tooltip("Background kotak dialog (krem parchment)")]
    [SerializeField] private Image dialogueBoxBg;

    [Tooltip("Gambar portrait karakter di sebelah kiri")]
    [SerializeField] private Image characterPortraitImage;

    [Tooltip("Thought Bubble di atas kepala karakter (opsional)")]
    [SerializeField] private GameObject thoughtBubbleObj;
    [SerializeField] private Image thoughtItemImage;

    [Tooltip("Badge plat nama karakter (pill biru)")]
    [SerializeField] private GameObject nameBadgeObj;
    [SerializeField] private TextMeshProUGUI speakerNameTMP;

    [Tooltip("Komponen teks isi dialog")]
    [SerializeField] private TextMeshProUGUI dialogueTextTMP;

    [Tooltip("Tombol Skip")]
    [SerializeField] private Button skipButton;

    [Tooltip("Indikator panah lanjut berdenyut (▼)")]
    [SerializeField] private TextMeshProUGUI nextIndicatorTMP;

    public GameObject DialogueRoot => dialogueRoot;
    public Image DialogueBoxBg => dialogueBoxBg;
    public Image CharacterPortraitImage => characterPortraitImage;
    public TextMeshProUGUI DialogueTextTMP => dialogueTextTMP;

    [ContextMenu("👁️ Tampilkan UI di Scene (Edit Mode)")]
    public void ShowInScene()
    {
        if (dialogueRoot == null)
        {
            BuildUIAutomatically();
        }
        if (dialogueRoot != null)
        {
            dialogueRoot.SetActive(true);
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                GameObject targetFocus = dialogueBoxBg != null ? dialogueBoxBg.gameObject : dialogueRoot;
                UnityEditor.Selection.activeGameObject = targetFocus;
                UnityEditor.SceneView.lastActiveSceneView?.FrameSelected();
                UnityEditor.EditorUtility.SetDirty(this);
                UnityEditor.EditorUtility.SetDirty(dialogueRoot);
            }
#endif
        }
    }

    [ContextMenu("🙈 Sembunyikan UI dari Scene")]
    public void HideInScene()
    {
        if (dialogueRoot != null)
        {
            dialogueRoot.SetActive(false);
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorUtility.SetDirty(this);
                UnityEditor.EditorUtility.SetDirty(dialogueRoot);
            }
#endif
        }
    }

    [ContextMenu("🔨 Rakit / Reset UI ke Scene Sekarang")]
    public void RebuildUIInScene()
    {
        BuildUIAutomatically();
        ShowInScene();
    }

    [Header("Pengaturan Typewriter & Suara")]
    [Tooltip("Kecepatan munculnya teks per karakter (detik)")]
    [SerializeField] private float typingSpeed = 0.025f;

    [Tooltip("Kunci pergerakan pemain saat dialog terbuka")]
    [SerializeField] private bool lockPlayerMovement = true;

    // State Variables
    public static bool IsOpen { get; private set; } = false;

    private Coroutine typingCoroutine;
    private bool isTyping = false;
    private string currentFullText = "";
    private Queue<string> dialogueLinesQueue = new Queue<string>();
    private Action onDialogueCompletedCallback;
    private int openedFrame = -1;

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

        if (dialogueRoot == null)
        {
            BuildUIAutomatically();
        }

        if (skipButton != null)
        {
            skipButton.onClick.RemoveAllListeners();
            skipButton.onClick.AddListener(SkipAllDialogue);
        }

        if (nextIndicatorTMP != null)
        {
            nextIndicatorTMP.text = ">";
        }

        if (dialogueRoot != null)
        {
            dialogueRoot.SetActive(false);
        }
    }

    private void Update()
    {
        if (!IsOpen) return;

        // Cegah penutupan instan pada frame yang sama saat tombol ditekan untuk berinteraksi
        if (Time.frameCount == openedFrame) return;

        // Lanjut atau skip saat tekan tombol E, Space, Return, atau KeypadEnter
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || 
            Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            OnBoxClicked();
        }
        else if (Input.GetKeyDown(KeyCode.Escape))
        {
            CloseDialogue();
        }
    }

    /// <summary>
    /// Panggil dialog dari script NPC mana pun hanya dengan 1 baris kode modular:
    /// NPCDialogueUI.Show("Nama Karakter", "Teks dialog...", portraitSprite);
    /// </summary>
    public static void Show(string speakerName, string text, Sprite portrait = null, Sprite thoughtSprite = null, Action onComplete = null)
    {
        NPCDialogueUI ui = Instance ?? FindObjectOfType<NPCDialogueUI>(true);
        if (ui == null)
        {
            Canvas c = FindObjectOfType<Canvas>();
            GameObject obj = new GameObject("NPCDialogueUI");
            if (c != null) obj.transform.SetParent(c.transform, false);
            ui = obj.AddComponent<NPCDialogueUI>();
        }
        ui.ShowDialogue(speakerName, text, portrait, thoughtSprite, onComplete);
    }

    /// <summary>
    /// Panggil rentetan kalimat dialog (multi-line) dari NPC mana pun secara modular:
    /// NPCDialogueUI.Show("Nama Karakter", new string[] { "Kalimat 1", "Kalimat 2" }, portraitSprite);
    /// </summary>
    public static void Show(string speakerName, string[] sentences, Sprite portrait = null, Sprite thoughtSprite = null, Action onComplete = null)
    {
        NPCDialogueUI ui = Instance ?? FindObjectOfType<NPCDialogueUI>(true);
        if (ui == null)
        {
            Canvas c = FindObjectOfType<Canvas>();
            GameObject obj = new GameObject("NPCDialogueUI");
            if (c != null) obj.transform.SetParent(c.transform, false);
            ui = obj.AddComponent<NPCDialogueUI>();
        }
        ui.ShowDialogue(speakerName, sentences, portrait, thoughtSprite, onComplete);
    }

    /// <summary>
    /// Menampilkan dialog karakter tunggal
    /// </summary>
    public void ShowDialogue(string speakerName, string text, Sprite portrait = null, Sprite thoughtSprite = null, Action onComplete = null)
    {
        ShowDialogue(speakerName, new string[] { text }, portrait, thoughtSprite, onComplete);
    }

    /// <summary>
    /// Menampilkan rentetan kalimat dialog (multi-line)
    /// </summary>
    public void ShowDialogue(string speakerName, string[] sentences, Sprite portrait = null, Sprite thoughtSprite = null, Action onComplete = null)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);

        if (dialogueRoot == null)
        {
            BuildUIAutomatically();
        }

        onDialogueCompletedCallback = onComplete;
        dialogueLinesQueue.Clear();

        if (sentences != null)
        {
            foreach (var s in sentences)
            {
                if (!string.IsNullOrEmpty(s)) dialogueLinesQueue.Enqueue(s);
            }
        }

        // 1. Tampilkan Nama Pembicara
        if (speakerNameTMP != null)
        {
            speakerNameTMP.text = speakerName;
        }
        if (nameBadgeObj != null)
        {
            nameBadgeObj.SetActive(!string.IsNullOrEmpty(speakerName));
        }

        // 2. Tampilkan Portrait Karakter
        if (characterPortraitImage != null)
        {
            if (portrait != null)
            {
                characterPortraitImage.sprite = portrait;
                characterPortraitImage.preserveAspect = true;
                characterPortraitImage.gameObject.SetActive(true);
            }
            else
            {
                characterPortraitImage.gameObject.SetActive(false);
            }
        }

        // 3. Tampilkan Thought Bubble jika ada
        if (thoughtBubbleObj != null)
        {
            if (thoughtSprite != null && thoughtItemImage != null)
            {
                thoughtItemImage.sprite = thoughtSprite;
                thoughtItemImage.preserveAspect = true;
                thoughtBubbleObj.SetActive(true);
            }
            else
            {
                thoughtBubbleObj.SetActive(false);
            }
        }

        // 4. Buka Root Dialog
        if (dialogueRoot != null)
        {
            dialogueRoot.SetActive(true);
        }

        IsOpen = true;
        openedFrame = Time.frameCount;

        // Kunci gerakan pemain
        if (lockPlayerMovement)
        {
            PlayerController2D player = FindObjectOfType<PlayerController2D>();
            if (player != null) player.SetMovementLocked(true);
        }

        DisplayNextSentence();
    }

    /// <summary>
    /// Memproses kalimat berikutnya dari antrean
    /// </summary>
    public void DisplayNextSentence()
    {
        if (dialogueLinesQueue.Count == 0)
        {
            CloseDialogue();
            return;
        }

        string sentence = dialogueLinesQueue.Dequeue();
        currentFullText = sentence;

        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypeSentenceRoutine(sentence));
    }

    private IEnumerator TypeSentenceRoutine(string sentence)
    {
        isTyping = true;
        if (nextIndicatorTMP != null) nextIndicatorTMP.gameObject.SetActive(false);

        if (dialogueTextTMP != null)
        {
            dialogueTextTMP.text = "";
            foreach (char letter in sentence.ToCharArray())
            {
                dialogueTextTMP.text += letter;

                // Putar efek suara ketikan mesin tik taktil (abaikan spasi)
                if (!char.IsWhiteSpace(letter))
                {
                    AudioManager.Instance?.PlayTypingSFX();
                }

                yield return new WaitForSeconds(typingSpeed);
            }
        }

        isTyping = false;
        if (nextIndicatorTMP != null) nextIndicatorTMP.gameObject.SetActive(true);
    }

    /// <summary>
    /// Dipanggil saat pemain klik kotak dialog atau menekan [E]/[Space]
    /// </summary>
    public void OnBoxClicked()
    {
        if (isTyping)
        {
            // Jika masih mengetik, langsung selesaikan teks kalimat ini
            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            if (dialogueTextTMP != null) dialogueTextTMP.text = currentFullText;
            isTyping = false;
            if (nextIndicatorTMP != null) nextIndicatorTMP.gameObject.SetActive(true);
        }
        else
        {
            // Jika sudah selesai mengetik, lanjut ke kalimat berikutnya
            DisplayNextSentence();
        }
    }

    /// <summary>
    /// Tombol SKIP >> untuk langsung mengakhiri dialog
    /// </summary>
    public void SkipAllDialogue()
    {
        CloseDialogue();
    }

    /// <summary>
    /// Menutup UI dialog dan memulihkan pergerakan pemain
    /// </summary>
    public void CloseDialogue()
    {
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        isTyping = false;

        if (dialogueRoot != null)
        {
            dialogueRoot.SetActive(false);
        }

        IsOpen = false;

        if (lockPlayerMovement)
        {
            PlayerController2D player = FindObjectOfType<PlayerController2D>();
            if (player != null) player.SetMovementLocked(false);
        }

        onDialogueCompletedCallback?.Invoke();
        onDialogueCompletedCallback = null;
    }

    /// <summary>
    /// Merakit seluruh elemen UI Dialog (Parchment Box, Portrait, Blue Pill Badge, Skip Button, Triangle)
    /// secara otomatis di Canvas dengan tata letak visual menyerupai Homescapes Austin!
    /// </summary>
    public void BuildUIAutomatically()
    {
        Canvas canvas = GetComponentInParent<Canvas>() ?? FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        // Cari folder parent global [HUD & SYSTEM] agar UI Dialog bisa digunakan bersama oleh SEMUA NPC
        Transform targetParent = canvas.transform.Find("[HUD & SYSTEM]") 
                              ?? canvas.transform.Find("[NPC 2 - GERBONG 2]") 
                              ?? canvas.transform;

        // Cek jika sudah ada NPCDialogue_Root sebelumnya di Canvas atau subfolder mana pun
        Transform existingRoot = canvas.transform.Find("[HUD & SYSTEM]/NPCDialogue_Root")
                              ?? canvas.transform.Find("[NPC 2 - GERBONG 2]/NPCDialogue_Root")
                              ?? targetParent.Find("NPCDialogue_Root")
                              ?? canvas.transform.Find("NPCDialogue_Root");
        if (dialogueRoot != null) existingRoot = dialogueRoot.transform;

        if (existingRoot != null)
        {
            Transform existingBox = existingRoot.Find("Dialogue_Box");
            if (existingBox != null)
            {
                this.dialogueRoot = existingRoot.gameObject;
                this.dialogueBoxBg = existingBox.GetComponent<Image>();
                this.characterPortraitImage = existingRoot.Find("Character_Portrait")?.GetComponent<Image>();
                this.thoughtBubbleObj = existingRoot.Find("Thought_Bubble")?.gameObject;
                this.thoughtItemImage = this.thoughtBubbleObj != null ? this.thoughtBubbleObj.transform.Find("Thought_Item")?.GetComponent<Image>() : null;
                this.nameBadgeObj = existingBox.Find("Name_Badge")?.gameObject;
                this.speakerNameTMP = this.nameBadgeObj != null ? this.nameBadgeObj.transform.Find("Speaker_Name")?.GetComponent<TextMeshProUGUI>() : null;
                this.dialogueTextTMP = existingBox.Find("Dialogue_Text")?.GetComponent<TextMeshProUGUI>();
                this.skipButton = existingBox.Find("Button_Skip")?.GetComponent<Button>();
                this.nextIndicatorTMP = existingBox.Find("Indicator_Next")?.GetComponent<TextMeshProUGUI>();

                if (existingRoot.parent != targetParent) existingRoot.SetParent(targetParent, false);

                if (Application.isPlaying) existingRoot.gameObject.SetActive(false);
                else existingRoot.gameObject.SetActive(true);
                return;
            }
        }

        // 1. Root Container Baru
        GameObject rootObj = new GameObject("NPCDialogue_Root", typeof(RectTransform));
        rootObj.transform.SetParent(targetParent, false);
        RectTransform rootRT = rootObj.GetComponent<RectTransform>();
        rootRT.anchorMin = Vector2.zero;
        rootRT.anchorMax = Vector2.one;
        rootRT.offsetMin = Vector2.zero;
        rootRT.offsetMax = Vector2.zero;
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.Undo.RegisterCreatedObjectUndo(rootObj, "Create NPCDialogue_Root");
        }
#endif

        // 2. Invisible Screen-Click Area (agar klik di mana saja bisa memajukan dialog)
        GameObject clickBlocker = new GameObject("Click_Blocker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        clickBlocker.transform.SetParent(rootObj.transform, false);
        RectTransform blockerRT = clickBlocker.GetComponent<RectTransform>();
        blockerRT.anchorMin = Vector2.zero;
        blockerRT.anchorMax = Vector2.one;
        blockerRT.offsetMin = Vector2.zero;
        blockerRT.offsetMax = Vector2.zero;
        Image blockerImg = clickBlocker.GetComponent<Image>();
        blockerImg.color = new Color(0f, 0f, 0f, 0.20f); // Redup halus
        Button blockerBtn = clickBlocker.GetComponent<Button>();
        blockerBtn.transition = Selectable.Transition.None;
        blockerBtn.onClick.AddListener(OnBoxClicked);

        // 3. Dialogue Box Container (Parchment Krem di Bawah)
        GameObject boxObj = new GameObject("Dialogue_Box", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        boxObj.transform.SetParent(rootObj.transform, false);
        RectTransform boxRT = boxObj.GetComponent<RectTransform>();
        boxRT.anchorMin = new Vector2(0.5f, 0f);
        boxRT.anchorMax = new Vector2(0.5f, 0f);
        boxRT.pivot = new Vector2(0.5f, 0f);
        boxRT.anchoredPosition = new Vector2(0f, 40f);
        boxRT.sizeDelta = new Vector2(1180f, 215f);

        Image boxImg = boxObj.GetComponent<Image>();
        boxImg.color = new Color(1.0f, 0.97f, 0.91f, 1f); // Warna krem parchment #FFF7E8

        // Border Outline Cokelat Tua
        Outline boxOutline = boxObj.AddComponent<Outline>();
        boxOutline.effectColor = new Color(0.42f, 0.26f, 0.15f, 0.95f); // #6B4226 cokelat klasik
        boxOutline.effectDistance = new Vector2(3.5f, -3.5f);

        // Shadow lembut
        Shadow boxShadow = boxObj.AddComponent<Shadow>();
        boxShadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        boxShadow.effectDistance = new Vector2(4f, -4f);

        Button boxBtn = boxObj.GetComponent<Button>();
        boxBtn.transition = Selectable.Transition.None;
        boxBtn.onClick.AddListener(OnBoxClicked);

        // Ekor Bubble Dialog kecil mengarah ke karakter di kiri
        GameObject tailObj = new GameObject("Bubble_Tail", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        tailObj.transform.SetParent(boxObj.transform, false);
        RectTransform tailRT = tailObj.GetComponent<RectTransform>();
        tailRT.anchorMin = new Vector2(0f, 1f);
        tailRT.anchorMax = new Vector2(0f, 1f);
        tailRT.pivot = new Vector2(0.5f, 0f);
        tailRT.anchoredPosition = new Vector2(250f, -2f);
        tailRT.sizeDelta = new Vector2(28f, 16f);
        tailRT.localEulerAngles = new Vector3(0f, 0f, 20f);
        Image tailImg = tailObj.GetComponent<Image>();
        tailImg.color = boxImg.color;

        // 4. Character Portrait Bust (di sebelah kiri, menonjol ke atas kotak dialog)
        GameObject portraitObj = new GameObject("Character_Portrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        portraitObj.transform.SetParent(rootObj.transform, false);
        RectTransform portraitRT = portraitObj.GetComponent<RectTransform>();
        portraitRT.anchorMin = new Vector2(0.5f, 0f);
        portraitRT.anchorMax = new Vector2(0.5f, 0f);
        portraitRT.pivot = new Vector2(0.5f, 0f);
        portraitRT.anchoredPosition = new Vector2(-460f, 40f);
        portraitRT.sizeDelta = new Vector2(230f, 320f);

        Image portraitImg = portraitObj.GetComponent<Image>();
        portraitImg.preserveAspect = true;

#if UNITY_EDITOR
        Sprite defaultSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Anim/NPC Ibu Ibu/Mask group (4).png");
        if (defaultSprite != null) portraitImg.sprite = defaultSprite;
#endif

        // 5. Thought Bubble di atas kepala karakter (Awan Pikiran)
        GameObject cloudObj = new GameObject("Thought_Bubble", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cloudObj.transform.SetParent(rootObj.transform, false);
        RectTransform cloudRT = cloudObj.GetComponent<RectTransform>();
        cloudRT.anchorMin = new Vector2(0.5f, 0f);
        cloudRT.anchorMax = new Vector2(0.5f, 0f);
        cloudRT.pivot = new Vector2(0.5f, 0.5f);
        cloudRT.anchoredPosition = new Vector2(-340f, 380f);
        cloudRT.sizeDelta = new Vector2(140f, 110f);

        Image cloudImg = cloudObj.GetComponent<Image>();
        cloudImg.color = new Color(1f, 1f, 1f, 0.95f); // Awan putih
        Outline cloudOutline = cloudObj.AddComponent<Outline>();
        cloudOutline.effectColor = new Color(0.42f, 0.26f, 0.15f, 0.8f);
        cloudOutline.effectDistance = new Vector2(2.5f, -2.5f);

        // Ikon Item di dalam awan pikiran
        GameObject thoughtItemObj = new GameObject("Thought_Item", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        thoughtItemObj.transform.SetParent(cloudObj.transform, false);
        RectTransform thoughtItemRT = thoughtItemObj.GetComponent<RectTransform>();
        thoughtItemRT.anchorMin = new Vector2(0.5f, 0.5f);
        thoughtItemRT.anchorMax = new Vector2(0.5f, 0.5f);
        thoughtItemRT.pivot = new Vector2(0.5f, 0.5f);
        thoughtItemRT.sizeDelta = new Vector2(90f, 80f);
        Image thoughtItemImg = thoughtItemObj.GetComponent<Image>();
        thoughtItemImg.preserveAspect = true;

        cloudObj.SetActive(false); // Default off

        // 6. Name Badge Pill (Plat Biru di Atas-Kiri Kotak Dialog)
        GameObject badgeObj = new GameObject("Name_Badge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        badgeObj.transform.SetParent(boxObj.transform, false);
        RectTransform badgeRT = badgeObj.GetComponent<RectTransform>();
        badgeRT.anchorMin = new Vector2(0f, 1f);
        badgeRT.anchorMax = new Vector2(0f, 1f);
        badgeRT.pivot = new Vector2(0f, 0.5f);
        badgeRT.anchoredPosition = new Vector2(40f, 0f);
        badgeRT.sizeDelta = new Vector2(240f, 44f);

        Image badgeImg = badgeObj.GetComponent<Image>();
        badgeImg.color = new Color(0.14f, 0.48f, 0.82f, 1f); // #247BD1 Austin Blue

        Outline badgeOutline = badgeObj.AddComponent<Outline>();
        badgeOutline.effectColor = new Color(0.08f, 0.28f, 0.52f, 0.9f);
        badgeOutline.effectDistance = new Vector2(2f, -2f);

        // Teks Nama Karakter di Badge
        GameObject nameTextObj = new GameObject("Speaker_Name", typeof(RectTransform));
        nameTextObj.transform.SetParent(badgeObj.transform, false);
        RectTransform nameTextRT = nameTextObj.GetComponent<RectTransform>();
        nameTextRT.anchorMin = Vector2.zero;
        nameTextRT.anchorMax = Vector2.one;
        nameTextRT.offsetMin = new Vector2(10f, 0f);
        nameTextRT.offsetMax = new Vector2(-10f, 0f);

        TextMeshProUGUI nameTMP = nameTextObj.AddComponent<TextMeshProUGUI>();
        nameTMP.text = "Ibu-ibu Penumpang";
        nameTMP.fontSize = 21;
        nameTMP.fontStyle = FontStyles.Bold;
        nameTMP.alignment = TextAlignmentOptions.Center;
        nameTMP.color = Color.white;

        // 7. Dialogue Text (Teks Isi di Dalam Kotak Dialog)
        GameObject textObj = new GameObject("Dialogue_Text", typeof(RectTransform));
        textObj.transform.SetParent(boxObj.transform, false);
        RectTransform textRT = textObj.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = new Vector2(50f, 45f);
        textRT.offsetMax = new Vector2(-70f, -38f);

        TextMeshProUGUI dTMP = textObj.AddComponent<TextMeshProUGUI>();
        dTMP.text = "Selamat siang, Mas. Koper kulit di bawah meja ini milik saya ya...";
        dTMP.fontSize = 24;
        dTMP.fontStyle = FontStyles.Bold;
        dTMP.lineSpacing = 18f;
        dTMP.color = new Color(0.05f, 0.05f, 0.05f, 1f); // Hitam pekat kontras tinggi di kotak krem
        dTMP.enableWordWrapping = true;

        // 8. Tombol SKIP >> (Pojok Kiri Bawah)
        GameObject skipBtnObj = new GameObject("Button_Skip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        skipBtnObj.transform.SetParent(boxObj.transform, false);
        RectTransform skipBtnRT = skipBtnObj.GetComponent<RectTransform>();
        skipBtnRT.anchorMin = new Vector2(0f, 0f);
        skipBtnRT.anchorMax = new Vector2(0f, 0f);
        skipBtnRT.pivot = new Vector2(0f, 0f);
        skipBtnRT.anchoredPosition = new Vector2(40f, 12f);
        skipBtnRT.sizeDelta = new Vector2(115f, 32f);

        Image skipBtnImg = skipBtnObj.GetComponent<Image>();
        skipBtnImg.color = new Color(0.93f, 0.88f, 0.78f, 1f); // Krem muda

        Outline skipOutline = skipBtnObj.AddComponent<Outline>();
        skipOutline.effectColor = new Color(0.65f, 0.52f, 0.38f, 0.9f);
        skipOutline.effectDistance = new Vector2(1.5f, -1.5f);

        Button sBtn = skipBtnObj.GetComponent<Button>();
        sBtn.onClick.AddListener(SkipAllDialogue);

        GameObject skipTextObj = new GameObject("Text_Skip", typeof(RectTransform));
        skipTextObj.transform.SetParent(skipBtnObj.transform, false);
        RectTransform skipTextRT = skipTextObj.GetComponent<RectTransform>();
        skipTextRT.anchorMin = Vector2.zero;
        skipTextRT.anchorMax = Vector2.one;
        skipTextRT.offsetMin = Vector2.zero;
        skipTextRT.offsetMax = Vector2.zero;

        TextMeshProUGUI skipTMP = skipTextObj.AddComponent<TextMeshProUGUI>();
        skipTMP.text = "SKIP >>";
        skipTMP.fontSize = 15;
        skipTMP.fontStyle = FontStyles.Bold;
        skipTMP.alignment = TextAlignmentOptions.Center;
        skipTMP.color = new Color(0.08f, 0.08f, 0.08f, 1f);

        // 9. Indikator Panah Lanjut (▼ di Pojok Kanan Bawah)
        GameObject indicatorObj = new GameObject("Indicator_Next", typeof(RectTransform));
        indicatorObj.transform.SetParent(boxObj.transform, false);
        RectTransform indRT = indicatorObj.GetComponent<RectTransform>();
        indRT.anchorMin = new Vector2(1f, 0f);
        indRT.anchorMax = new Vector2(1f, 0f);
        indRT.pivot = new Vector2(1f, 0f);
        indRT.anchoredPosition = new Vector2(-28f, 14f);
        indRT.sizeDelta = new Vector2(30f, 30f);

        TextMeshProUGUI indTMP = indicatorObj.AddComponent<TextMeshProUGUI>();
        indTMP.text = ">>";
        indTMP.fontSize = 18;
        indTMP.alignment = TextAlignmentOptions.Center;
        indTMP.color = new Color(0.85f, 0.55f, 0.22f, 1f); // Emas/oranye hangat

        // Sambungkan komponen ke field
        this.dialogueRoot = rootObj;
        this.dialogueBoxBg = boxImg;
        this.characterPortraitImage = portraitImg;
        this.thoughtBubbleObj = cloudObj;
        this.thoughtItemImage = thoughtItemImg;
        this.nameBadgeObj = badgeObj;
        this.speakerNameTMP = nameTMP;
        this.dialogueTextTMP = dTMP;
        this.skipButton = sBtn;
        // Jika sedang Play Mode, sembunyikan. Jika di Edit Mode, tetap tampilkan agar bisa ditata!
        if (Application.isPlaying)
        {
            rootObj.SetActive(false);
        }
        else
        {
            rootObj.SetActive(true);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.EditorUtility.SetDirty(rootObj);
#endif
        }

        Debug.Log("[NPCDialogueUI] UI Dialog Bergaya Homescapes Austin berhasil dirakit!");
    }
}
