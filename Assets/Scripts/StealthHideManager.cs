using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Titik persembunyian (bayangan meja/kursi) di dalam gerbong kereta.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class HideSpot : MonoBehaviour
{
    [SerializeField] private string spotLabel = "Bayangan Kursi";
    private TextMeshPro promptTMP;
    private GameObject promptObj;
    private SpriteRenderer shadowSR;
    private bool playerInside = false;

    private void Awake()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(2.2f, 3.0f);

        EnsureVisuals();
    }

    private void EnsureVisuals()
    {
        shadowSR = GetComponent<SpriteRenderer>();
        if (shadowSR == null) shadowSR = gameObject.AddComponent<SpriteRenderer>();
        shadowSR.sprite = CreateSoftShadowSprite();
        shadowSR.color = new Color(0.15f, 0.78f, 0.85f, 0.0f);
        shadowSR.sortingOrder = 2;

        Transform pEx = transform.Find("Hide_Prompt");
        if (pEx != null)
        {
            promptObj = pEx.gameObject;
            promptTMP = promptObj.GetComponent<TextMeshPro>();
        }
        else
        {
            promptObj = new GameObject("Hide_Prompt");
            promptObj.transform.SetParent(transform, false);
            promptObj.transform.localPosition = new Vector3(0f, 1.55f, 0f);

            promptTMP = promptObj.AddComponent<TextMeshPro>();
            promptTMP.text = "[C/S] Sembunyi";
            promptTMP.fontSize = 3.2f;
            promptTMP.fontStyle = FontStyles.Bold;
            promptTMP.alignment = TextAlignmentOptions.Center;
            promptTMP.color = new Color(0.45f, 0.95f, 1f, 1f);

            MeshRenderer mr = promptObj.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 15;
            promptObj.SetActive(false);
        }
    }

    private void Update()
    {
        bool threatActive = StealthHideManager.Instance != null && StealthHideManager.Instance.IsStealthRelevant();
        if (shadowSR != null)
        {
            float targetA = threatActive ? (playerInside ? 0.35f : 0.16f) : 0f;
            Color c = shadowSR.color;
            c.a = Mathf.Lerp(c.a, targetA, Time.deltaTime * 6f);
            shadowSR.color = c;
        }

        if (promptObj != null)
        {
            bool showPrompt = playerInside && threatActive &&
                              !NPCDialogueUI.IsOpen && !ItemPopupUI.IsOpen &&
                              !WireCutMinigameUI.IsOpen && !EngineLockMinigameUI.IsOpen &&
                              !DetectiveNotebookUI.IsOpen && !MainMenuUI.IsOpen;
            if (promptObj.activeSelf != showPrompt)
            {
                promptObj.SetActive(showPrompt);
            }
            if (showPrompt && promptTMP != null)
            {
                promptTMP.text = StealthHideManager.IsHiding
                    ? "[C/S] Keluar Sembunyi"
                    : $"[C/S] Sembunyi ({spotLabel})";
                promptTMP.color = StealthHideManager.IsHiding
                    ? new Color(1f, 0.85f, 0.35f, 1f)
                    : new Color(0.45f, 0.95f, 1f, 1f);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            playerInside = true;
            StealthHideManager.Instance?.SetNearbySpot(this);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            playerInside = false;
            StealthHideManager.Instance?.ClearNearbySpot(this);
        }
    }

    private bool IsPlayer(Collider2D col)
    {
        return col.CompareTag("Player") || col.GetComponent<PlayerController2D>() != null;
    }

    private static Sprite cachedShadowSprite;
    private static Sprite CreateSoftShadowSprite()
    {
        if (cachedShadowSprite != null) return cachedShadowSprite;
        int w = 64, h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c) / (w * 0.5f);
                float a = Mathf.Clamp01(1f - d * d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        cachedShadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        return cachedShadowSprite;
    }
}

/// <summary>
/// Mengelola mekanik Stealth / Bersembunyi di gerbong & HUD status patroli Kondektur + Suspicion Bar.
/// Otomatis memasang HideSpot di tiap gerbong saat scene dimulai.
/// </summary>
[DisallowMultipleComponent]
public class StealthHideManager : MonoBehaviour
{
    public static StealthHideManager Instance { get; private set; }
    public static bool IsHiding => Instance != null && Instance.isHiding;

    [SerializeField] private bool isHiding = false;
    private HideSpot nearbySpot;
    private PlayerController2D cachedPlayer;
    private SpriteRenderer playerSR;
    private Color savedPlayerColor = Color.white;
    private Vector3 savedPlayerScale = Vector3.one;
    private int savedSortingOrder = 5;

    // HUD Patroli & Suspicion
    private GameObject hudRoot;
    private TextMeshProUGUI statusTMP;
    private Image suspicionFillImg;
    private TextMeshProUGUI suspicionPctTMP;
    private string latestConductorStatus = "";
    private float latestSuspicion = 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInitialize()
    {
        if (Instance == null)
        {
            StealthHideManager existing = FindObjectOfType<StealthHideManager>();
            if (existing == null)
            {
                GameObject go = new GameObject("[StealthHide_Manager]");
                go.AddComponent<StealthHideManager>();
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
    }

    private void Start()
    {
        EnsureHideSpotsInCarriages();
        EnsureStealthHUD();

        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset += HandleLoopReset;
        }
        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.OnLoopResetTriggered += (_) => HandleLoopReset();
        }
    }

    private void OnDestroy()
    {
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset -= HandleLoopReset;
        }
        if (isHiding) ExitHideImmediate();
    }

    private void Update()
    {
        UpdateHUDVisibility();

        if (!IsStealthRelevant())
        {
            if (isHiding) ExitHideImmediate();
            return;
        }

        if (MainMenuUI.IsOpen || OpeningCutsceneUI.IsPlaying || GameEndingUI.IsOpen) return;
        if (NPCDialogueUI.IsOpen || ItemPopupUI.IsOpen || SuitcaseLockUI.IsOpen || WireCutMinigameUI.IsOpen || EngineLockMinigameUI.IsOpen || DetectiveNotebookUI.IsOpen) return;

        bool togglePressed = Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);

        if (isHiding)
        {
            if (togglePressed || Input.GetKeyDown(KeyCode.Space))
            {
                ExitHide();
            }
        }
        else if (nearbySpot != null && togglePressed)
        {
            EnterHide();
        }
    }

    public bool IsStealthRelevant()
    {
        if (GameProgressionManager.Instance == null) return false;
        return GameProgressionManager.Instance.isPowerCut && !GameProgressionManager.Instance.isEngineDoorUnlocked;
    }

    public void SetNearbySpot(HideSpot spot)
    {
        nearbySpot = spot;
    }

    public void ClearNearbySpot(HideSpot spot)
    {
        if (nearbySpot == spot) nearbySpot = null;
    }

    private void EnterHide()
    {
        cachedPlayer = FindObjectOfType<PlayerController2D>();
        if (cachedPlayer == null) return;

        isHiding = true;
        playerSR = cachedPlayer.GetComponent<SpriteRenderer>();
        if (playerSR != null)
        {
            savedPlayerColor = playerSR.color;
            savedSortingOrder = playerSR.sortingOrder;
            playerSR.color = new Color(0.55f, 0.72f, 0.88f, 0.42f);
            playerSR.sortingOrder = Mathf.Max(1, savedSortingOrder - 2);
        }

        savedPlayerScale = cachedPlayer.transform.localScale;
        cachedPlayer.transform.localScale = new Vector3(savedPlayerScale.x, savedPlayerScale.y * 0.78f, savedPlayerScale.z);

        // Otomatis matikan senter saat sembunyi agar tidak terlihat Kondektur
        TrainLightingManager.Instance?.ForceFlashlightOff();
        AudioManager.Instance?.PlayLockClickSFX();
    }

    public void ExitHide()
    {
        if (!isHiding) return;
        ExitHideImmediate();
        AudioManager.Instance?.PlayUIClickSFX();
    }

    private void ExitHideImmediate()
    {
        isHiding = false;
        if (cachedPlayer != null)
        {
            if (playerSR != null)
            {
                playerSR.color = savedPlayerColor;
                playerSR.sortingOrder = savedSortingOrder;
            }
            float signX = Mathf.Sign(cachedPlayer.transform.localScale.x);
            cachedPlayer.transform.localScale = new Vector3(
                Mathf.Abs(savedPlayerScale.x) * (signX >= 0 ? 1f : -1f),
                Mathf.Abs(savedPlayerScale.y),
                savedPlayerScale.z
            );
        }
    }

    private void HandleLoopReset()
    {
        ExitHideImmediate();
        nearbySpot = null;
        UpdateConductorHUD("", 0f);
    }

    public void UpdateConductorHUD(string statusText, float suspicion01)
    {
        latestConductorStatus = statusText;
        latestSuspicion = Mathf.Clamp01(suspicion01);

        if (statusTMP != null && !string.IsNullOrEmpty(statusText))
        {
            statusTMP.text = statusText;
        }
        if (suspicionFillImg != null)
        {
            suspicionFillImg.fillAmount = latestSuspicion;
            suspicionFillImg.color = Color.Lerp(
                new Color(0.95f, 0.80f, 0.25f, 1f),
                new Color(0.95f, 0.22f, 0.22f, 1f),
                latestSuspicion
            );
        }
        if (suspicionPctTMP != null)
        {
            int pct = Mathf.RoundToInt(latestSuspicion * 100f);
            suspicionPctTMP.text = isHiding
                ? "TERSEMBUNYI (AMAN)"
                : (pct > 0 ? $"WASPADA: {pct}%" : "AMAN");
            suspicionPctTMP.color = isHiding
                ? new Color(0.45f, 0.95f, 1f, 1f)
                : (pct > 40 ? new Color(1f, 0.35f, 0.35f, 1f) : new Color(0.85f, 0.90f, 0.95f, 1f));
        }
    }

    private void UpdateHUDVisibility()
    {
        if (hudRoot == null) return;
        bool visible = IsStealthRelevant() &&
                       !MainMenuUI.IsOpen && !OpeningCutsceneUI.IsPlaying && !GameEndingUI.IsOpen &&
                       !EngineLockMinigameUI.IsOpen && !WireCutMinigameUI.IsOpen && !DetectiveNotebookUI.IsOpen &&
                       !string.IsNullOrEmpty(latestConductorStatus);
        if (hudRoot.activeSelf != visible)
        {
            hudRoot.SetActive(visible);
        }
    }

    private void EnsureHideSpotsInCarriages()
    {
        TrainCarriage[] carriages = FindObjectsOfType<TrainCarriage>();
        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        float floorY = player != null ? player.transform.position.y : -1.5f;

        foreach (TrainCarriage c in carriages)
        {
            if (c == null) continue;
            if (c.GetComponentInChildren<HideSpot>(true) != null) continue;

            float cx = (c.BackgroundSprite != null) ? c.BackgroundSprite.bounds.center.x : c.transform.position.x;
            float[] offsets = new float[] { -4.0f, 4.0f };
            for (int i = 0; i < offsets.Length; i++)
            {
                GameObject spotObj = new GameObject($"HideSpot_{c.name}_{i + 1}");
                spotObj.transform.SetParent(c.transform, false);
                spotObj.transform.position = new Vector3(cx + offsets[i], floorY, -0.5f);
                spotObj.AddComponent<HideSpot>();
            }
        }
    }

    private void EnsureStealthHUD()
    {
        if (hudRoot != null) return;

        // Gunakan Canvas HUD terpisah (sortingOrder 25) agar selalu di atas overlay gelap (-50) dan UI dasar (0)
        GameObject canvasObj = new GameObject("Canvas_StealthHUD", typeof(Canvas), typeof(CanvasScaler));
        canvasObj.transform.SetParent(transform, false);
        Canvas hudCanvas = canvasObj.GetComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 25;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject root = new GameObject("Stealth_Conductor_HUD", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(hudCanvas.transform, false);
        hudRoot = root;

        RectTransform rt = root.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -18f);
        rt.sizeDelta = new Vector2(620f, 70f);

        Image bg = root.GetComponent<Image>();
        bg.color = new Color(0.06f, 0.08f, 0.13f, 0.88f);
        bg.raycastTarget = false;

        Outline ol = root.AddComponent<Outline>();
        ol.effectColor = new Color(0.92f, 0.72f, 0.25f, 0.85f);
        ol.effectDistance = new Vector2(2f, -2f);

        // Baris 1: Status Lokasi Kondektur
        GameObject stObj = new GameObject("Text_ConductorStatus", typeof(RectTransform), typeof(TextMeshProUGUI));
        stObj.transform.SetParent(root.transform, false);
        RectTransform stRT = stObj.GetComponent<RectTransform>();
        stRT.anchorMin = new Vector2(0f, 1f);
        stRT.anchorMax = new Vector2(1f, 1f);
        stRT.pivot = new Vector2(0.5f, 1f);
        stRT.anchoredPosition = new Vector2(0f, -6f);
        stRT.sizeDelta = new Vector2(-24f, 24f);

        statusTMP = stObj.GetComponent<TextMeshProUGUI>();
        statusTMP.fontSize = 15f;
        statusTMP.fontSizeMin = 11f;
        statusTMP.fontSizeMax = 15f;
        statusTMP.enableAutoSizing = true;
        statusTMP.enableWordWrapping = false;
        statusTMP.fontStyle = FontStyles.Bold;
        statusTMP.alignment = TextAlignmentOptions.Center;
        statusTMP.color = new Color(1f, 0.85f, 0.35f, 1f);
        statusTMP.raycastTarget = false;

        // Baris 2: Bar Suspicion & Status Sembunyi
        GameObject barBg = new GameObject("Bar_Bg", typeof(RectTransform), typeof(Image));
        barBg.transform.SetParent(root.transform, false);
        RectTransform bbRT = barBg.GetComponent<RectTransform>();
        bbRT.anchorMin = new Vector2(0f, 0f);
        bbRT.anchorMax = new Vector2(0f, 0f);
        bbRT.pivot = new Vector2(0f, 0f);
        bbRT.anchoredPosition = new Vector2(16f, 12f);
        bbRT.sizeDelta = new Vector2(310f, 14f);
        barBg.GetComponent<Image>().color = new Color(0.18f, 0.20f, 0.26f, 1f);

        GameObject fillObj = new GameObject("Bar_Fill", typeof(RectTransform), typeof(Image));
        fillObj.transform.SetParent(barBg.transform, false);
        RectTransform fRT = fillObj.GetComponent<RectTransform>();
        fRT.anchorMin = Vector2.zero;
        fRT.anchorMax = Vector2.one;
        fRT.sizeDelta = Vector2.zero;
        suspicionFillImg = fillObj.GetComponent<Image>();
        suspicionFillImg.type = Image.Type.Filled;
        suspicionFillImg.fillMethod = Image.FillMethod.Horizontal;
        suspicionFillImg.fillAmount = 0f;
        suspicionFillImg.color = new Color(0.95f, 0.80f, 0.25f, 1f);

        GameObject pctObj = new GameObject("Text_SuspicionState", typeof(RectTransform), typeof(TextMeshProUGUI));
        pctObj.transform.SetParent(root.transform, false);
        RectTransform pctRT = pctObj.GetComponent<RectTransform>();
        pctRT.anchorMin = new Vector2(1f, 0f);
        pctRT.anchorMax = new Vector2(1f, 0f);
        pctRT.pivot = new Vector2(1f, 0f);
        pctRT.anchoredPosition = new Vector2(-16f, 9f);
        pctRT.sizeDelta = new Vector2(190f, 22f);

        suspicionPctTMP = pctObj.GetComponent<TextMeshProUGUI>();
        suspicionPctTMP.fontSize = 13f;
        suspicionPctTMP.fontStyle = FontStyles.Bold;
        suspicionPctTMP.alignment = TextAlignmentOptions.Right;
        suspicionPctTMP.color = new Color(0.85f, 0.90f, 0.95f, 1f);
        suspicionPctTMP.raycastTarget = false;

        root.SetActive(false);
    }
}

