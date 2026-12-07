using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// AI Kondektur Kereta yang berjaga di depan Gerbong 3 (Pintu Masinis).
/// Sesuai GDD:
/// - Saat normal: Berjaga ketat di depan Pintu Masinis Gerbong 3. Melarang pemain mendekat.
/// - Saat lampu padam (isPowerCut = true): Panik dan secara otomatis berjalan berpindah
///   dari Gerbong 3 menuju Ruang Mekanik untuk mengecek kerusakan panel listrik (isConductorLured = true).
/// - Hal ini membuat pos Gerbong 3 kosong dan aman dilewati pemain!
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class ConductorAI : MonoBehaviour
{
    public static ConductorAI Instance { get; private set; }

    public enum ConductorState
    {
        GuardingPost,      // Berjaga ketat di depan Gerbong 3
        WalkingToMechanic, // Berjalan menuju panel listrik saat lampu padam
        InspectingPanel,   // Memeriksa kerusakan di ruang mekanik (Gerbong 3 kosong!)
        Patrolling,        // Berpatroli menyusuri gerbong mencari pelaku sabotase
        Caught             // Pemain tertangkap saat berpatroli
    }

    [Header("State Saat Ini")]
    [SerializeField] private ConductorState currentState = ConductorState.GuardingPost;

    [Header("Waypoint Posisi")]
    [Tooltip("Posisi pos jaga di depan Gerbong 3 / Pintu Masinis")]
    [SerializeField] private Transform guardPostPoint;
    [Tooltip("Posisi panel listrik di Ruang Mekanik yang diperiksa")]
    [SerializeField] private Transform mechanicPanelPoint;

    [Tooltip("Koordinat alternatif jika transform waypoint kosong")]
    [SerializeField] private Vector2 fallbackGuardPos = new Vector2(78.0f, -1.35f);
    [SerializeField] private Vector2 fallbackMechanicPos = new Vector2(-39.5f, -1.35f);

    [Header("Kecepatan & Pergerakan")]
    [SerializeField] private float walkSpeed = 2.0f;
    [SerializeField] private float patrolWalkSpeed = 2.6f;
    [SerializeField] private float fixedZPosition = -0.4f;

    [Header("AI Patroli & Stealth")]
    [SerializeField] private bool enablePatrolAfterInspect = true;
    [SerializeField] private float panelInspectDuration = 8.0f;
    [SerializeField] private float patrolPauseSeconds = 1.25f;
    [SerializeField] private float visionRangeDark = 6.8f;
    [SerializeField] private float visionRangeFlashlightOn = 10.5f;
    [SerializeField] private float visionVerticalTolerance = 2.4f;
    [SerializeField] private float suspicionFillRate = 0.95f;
    [SerializeField] private float suspicionCooldownRate = 0.55f;
    [SerializeField] private Color visionConeColorCalm = new Color(1f, 0.92f, 0.35f, 0.22f);
    [SerializeField] private Color visionConeColorAlert = new Color(1f, 0.22f, 0.18f, 0.42f);
    [TextArea(2, 3)]
    [SerializeField] private string caughtFailReason = "Kondektur memergokimu berkeliaran di kereta!\nBersembunyilah [C]/[S] atau matikan senter [F] saat Kondektur berpatroli.";

    [Header("Identitas & Visual")]
    [SerializeField] private string characterName = "Kondektur Kereta";
    [SerializeField] private Sprite standingSprite;
    [SerializeField] private Sprite dialoguePortrait;

    [Header("Dialog Kondektur")]
    [TextArea(2, 4)]
    [SerializeField] private string[] guardDialogue = new string[]
    {
        "BERHENTI!! Penumpang dilarang keras melangkah melewati pintu ini!",
        "Gerbong depan adalah Ruang Kendali Masinis dan terlarang untuk umum!",
        "Segera kembali ke gerbong penumpang sekarang juga!!"
    };

    [TextArea(2, 4)]
    [SerializeField] private string[] startledPowerCutDialogue = new string[]
    {
        "Hah?! Kenapa tiba-tiba seluruh lampu mati total begini?!",
        "Sial! Pasti ada sekring utama yang putus di Ruang Mekanik!",
        "Aku harus segera memeriksa panel listrik sebelum kereta kehilangan kendali!!"
    };

    [TextArea(2, 4)]
    [SerializeField] private string[] inspectingDialogue = new string[]
    {
        "Kurang ajar! Kabel generator utamanya sengaja dipotong orang!!",
        "Siapa yang berani menyabotase kelistrikan kereta ini?!"
    };

    [Header("Interaksi")]
    [SerializeField] private KeyCode talkKey = KeyCode.E;
    [SerializeField] private GameObject interactionPrompt;
    [SerializeField] private TextMeshPro promptTMP;

    private SpriteRenderer spriteRenderer;
    private bool isPlayerNearby = false;
    private Coroutine movementCoroutine;
    private Transform playerTransform;
    private float suspicionLevel = 0f;
    private bool wasDetectingLastFrame = false;
    private GameObject visionConeObj;
    private SpriteRenderer visionConeRenderer;
    private GameObject alertIndicatorObj;
    private TextMeshPro alertIndicatorTMP;

    private void Awake()
    {
        if (Instance == null) Instance = this;

        // Otomatis simpan posisi tempat user menaruh Conductor di Scene
        if (guardPostPoint == null)
        {
            fallbackGuardPos = new Vector2(transform.position.x, transform.position.y);
            fixedZPosition = transform.position.z;
        }

        spriteRenderer = GetComponent<SpriteRenderer>();
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        if (interactionPrompt != null)
        {
            if (promptTMP == null) promptTMP = interactionPrompt.GetComponentInChildren<TextMeshPro>();
            interactionPrompt.SetActive(false);
        }

        EnsureSprites();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // Saat user menggeser Conductor di Scene View atau Inspector, otomatis perbarui pos jaga!
        if (guardPostPoint == null && !Application.isPlaying)
        {
            fallbackGuardPos = new Vector2(transform.position.x, transform.position.y);
            fixedZPosition = transform.position.z;
        }
    }
#endif

    [ContextMenu("📍 Simpan Posisi Saat Ini Sebagai Pos Jaga")]
    public void SaveCurrentPositionAsGuardPost()
    {
        fallbackGuardPos = new Vector2(transform.position.x, transform.position.y);
        fixedZPosition = transform.position.z;
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
        Debug.Log($"[ConductorAI] Pos jaga berhasil disimpan di: {fallbackGuardPos}");
    }

    private void Start()
    {
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset += HandleLoopReset;
            GameProgressionManager.Instance.OnPowerCutStateChanged += HandlePowerCutChanged;
        }

        ResetToGuardPost();
    }

    private void OnDestroy()
    {
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.OnProgressionReset -= HandleLoopReset;
            GameProgressionManager.Instance.OnPowerCutStateChanged -= HandlePowerCutChanged;
        }
    }

    private void Update()
    {
        UpdateDetectionAndSuspicion();

        if (currentState == ConductorState.Patrolling || currentState == ConductorState.Caught)
        {
            if (interactionPrompt != null && interactionPrompt.activeSelf)
                interactionPrompt.SetActive(false);
            return;
        }

        if (!isPlayerNearby) return;

        // Cegah interaksi jika pop-up dialog lain sedang aktif
        if (IsAnyBlockingUIOpen()) return;

        if (Input.GetKeyDown(talkKey))
        {
            TalkToConductor();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isPlayerNearby = true;
            if (interactionPrompt != null)
            {
                if (promptTMP != null) promptTMP.text = "[E] Bicara";
                interactionPrompt.SetActive(true);
            }

            // Jika masih berjaga di pos Gerbong 3 dan lampu belum padam -> Langsung tegur pemain!
            if (currentState == ConductorState.GuardingPost && !NPCDialogueUI.IsOpen)
            {
                TalkToConductor();
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isPlayerNearby = false;
            if (interactionPrompt != null) interactionPrompt.SetActive(false);
        }
    }

    public void TalkToConductor()
    {
        EnsureSprites();
        Sprite portrait = dialoguePortrait ?? standingSprite;

        if (currentState == ConductorState.GuardingPost)
        {
            NPCDialogueUI.Show(characterName, guardDialogue, portrait);
        }
        else if (currentState == ConductorState.InspectingPanel)
        {
            NPCDialogueUI.Show(characterName, inspectingDialogue, portrait);
        }
    }

    private void HandlePowerCutChanged(bool cut)
    {
        if (cut && currentState == ConductorState.GuardingPost)
        {
            LureToMechanic();
        }
    }

    /// <summary>
    /// Dipanggil saat kabel dipotong: Kondektur panik dan bergegas ke Ruang Mekanik
    /// </summary>
    public void LureToMechanic()
    {
        if (movementCoroutine != null) StopCoroutine(movementCoroutine);
        movementCoroutine = StartCoroutine(LureRoutine());
    }

    private IEnumerator LureRoutine()
    {
        currentState = ConductorState.WalkingToMechanic;
        if (interactionPrompt != null) interactionPrompt.SetActive(false);

        // Dialog kaget Kondektur saat listrik mati
        Sprite portrait = dialoguePortrait ?? standingSprite;
        NPCDialogueUI.Show(characterName, startledPowerCutDialogue, portrait);

        yield return new WaitForSeconds(1.8f);

        // Berjalan menuju Ruang Mekanik
        Vector3 targetPos = GetMechanicPosition();

        // Jika ruang mekanik berada jauh / beda gerbong (jarak > 15 unit):
        if (Mathf.Abs(targetPos.x - transform.position.x) > 15f)
        {
            // Jalan bergegas ke kiri menuju pintu keluar gerbong
            FaceDirection(-1f);
            float targetDoorX = transform.position.x - 5f;
            while (transform.position.x > targetDoorX)
            {
                transform.position = Vector3.MoveTowards(transform.position, new Vector3(targetDoorX, transform.position.y, fixedZPosition), walkSpeed * 1.5f * Time.deltaTime);
                yield return null;
            }

            // Setelah masuk pintu, muncul di Gerbong Mekanik (dari arah pintu kanan gerbong mekanik)
            transform.position = new Vector3(targetPos.x + 8f, targetPos.y, fixedZPosition);
            yield return new WaitForSeconds(0.4f);
        }

        FaceDirection(targetPos.x - transform.position.x);

        while (Vector2.Distance(transform.position, targetPos) > 1.2f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPos, walkSpeed * Time.deltaTime);
            yield return null;
        }

        currentState = ConductorState.InspectingPanel;
        SetFacing(false); // Hadap kiri memeriksa panel

        // Tandai pos Gerbong 3 kini kosong & aman!
        if (GameProgressionManager.Instance != null)
        {
            GameProgressionManager.Instance.SetConductorLured(true);
        }

        Debug.Log("[ConductorAI] Kondektur telah tiba di Ruang Mekanik. Pos Gerbong 3 KOSONG!");

        if (!enablePatrolAfterInspect) yield break;

        float inspectElapsed = 0f;
        while (inspectElapsed < panelInspectDuration)
        {
            if (GameProgressionManager.Instance != null && GameProgressionManager.Instance.isEngineDoorUnlocked)
            {
                StealthHideManager.Instance?.UpdateConductorHUD("", 0f);
                yield break;
            }

            if (!ShouldPauseAI())
            {
                inspectElapsed += Time.deltaTime;
                int remaining = Mathf.CeilToInt(Mathf.Max(0f, panelInspectDuration - inspectElapsed));
                StealthHideManager.Instance?.UpdateConductorHUD($"Kondektur memeriksa panel ({remaining}d)...", 0f);
            }
            yield return null;
        }

        yield return StartCoroutine(PatrolRoutine());
    }

    public void ResetToGuardPost()
    {
        if (movementCoroutine != null)
        {
            StopCoroutine(movementCoroutine);
            movementCoroutine = null;
        }

        StopCoroutine(nameof(CaughtRoutine));
        transform.position = GetGuardPosition();
        currentState = ConductorState.GuardingPost;
        SetFacing(false); // Hadap kiri menghalau arah datangnya pemain
        isPlayerNearby = false;
        suspicionLevel = 0f;
        wasDetectingLastFrame = false;

        ClearStealthVisualsAndHUD();
        if (interactionPrompt != null) interactionPrompt.SetActive(false);
    }

    private void HandleLoopReset()
    {
        ResetToGuardPost();
    }

    private bool IsAnyBlockingUIOpen()
    {
        return MainMenuUI.IsOpen
            || OpeningCutsceneUI.IsPlaying
            || GameEndingUI.IsOpen
            || ItemPopupUI.IsOpen
            || NPCDialogueUI.IsOpen
            || SuitcaseLockUI.IsOpen
            || WireCutMinigameUI.IsOpen
            || EngineLockMinigameUI.IsOpen
            || DetectiveNotebookUI.IsOpen;
    }

    private bool ShouldPauseAI()
    {
        return IsAnyBlockingUIOpen()
            || (NPC2Manager.Instance != null && NPC2Manager.Instance.IsResettingLoop);
    }

    private float GetCarriageCenterX(TrainCarriage carriage)
    {
        if (carriage == null) return 0f;
        return carriage.BackgroundSprite != null
            ? carriage.BackgroundSprite.bounds.center.x
            : carriage.transform.position.x;
    }

    private bool IsGerbong2(TrainCarriage carriage)
    {
        if (carriage == null) return false;
        string cname = carriage.CarriageName ?? carriage.gameObject.name;
        return cname.IndexOf("gerbong 2", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private System.Collections.Generic.List<Vector3> BuildPatrolWaypoints()
    {
        var waypoints = new System.Collections.Generic.List<Vector3>();
        float y = transform.position.y;
        TrainCarriage[] carriages = FindObjectsOfType<TrainCarriage>();

        if (carriages == null || carriages.Length == 0)
        {
            waypoints.Add(new Vector3(transform.position.x - 5f, y, fixedZPosition));
            waypoints.Add(new Vector3(transform.position.x + 5f, y, fixedZPosition));
            return waypoints;
        }

        System.Array.Sort(carriages, (a, b) => GetCarriageCenterX(a).CompareTo(GetCarriageCenterX(b)));

        // Lintasan maju: Mekanik -> Gerbong 1 -> Gerbong 2
        for (int i = 0; i < carriages.Length; i++)
        {
            float cx = GetCarriageCenterX(carriages[i]);
            float leftX = cx - 5.8f;
            float rightX = IsGerbong2(carriages[i]) ? cx + 2.5f : cx + 5.5f;
            waypoints.Add(new Vector3(leftX, y, fixedZPosition));
            waypoints.Add(new Vector3(rightX, y, fixedZPosition));
        }

        // Lintasan balik: Gerbong 2 -> Gerbong 1 -> Mekanik
        for (int i = carriages.Length - 1; i >= 0; i--)
        {
            float cx = GetCarriageCenterX(carriages[i]);
            float leftX = cx - 5.8f;
            float rightX = IsGerbong2(carriages[i]) ? cx + 2.5f : cx + 5.5f;
            if (i < carriages.Length - 1)
                waypoints.Add(new Vector3(rightX, y, fixedZPosition));
            waypoints.Add(new Vector3(leftX, y, fixedZPosition));
        }

        return waypoints;
    }

    private System.Collections.IEnumerator PatrolRoutine()
    {
        currentState = ConductorState.Patrolling;
        var waypoints = BuildPatrolWaypoints();
        if (waypoints.Count == 0) yield break;

        int wpIndex = 0;
        Debug.Log("[ConductorAI] Kondektur mulai berpatroli mencari pelaku sabotase!");

        while (currentState == ConductorState.Patrolling)
        {
            if (GameProgressionManager.Instance != null && GameProgressionManager.Instance.isEngineDoorUnlocked)
            {
                currentState = ConductorState.InspectingPanel;
                ClearStealthVisualsAndHUD();
                yield break;
            }

            Vector3 target = waypoints[wpIndex];

            // Jika beda gerbong (koordinat dunia berjauhan), simulasi menyeberangi pintu gerbong
            if (Mathf.Abs(target.x - transform.position.x) > 15f)
            {
                float dirToNext = Mathf.Sign(target.x - transform.position.x);
                FaceDirection(dirToNext);
                Vector3 doorStepPos = transform.position + new Vector3(dirToNext * 1.4f, 0f, 0f);
                float doorTimer = 0f;
                while (doorTimer < 0.35f)
                {
                    if (currentState != ConductorState.Patrolling) yield break;
                    if (!ShouldPauseAI())
                    {
                        doorTimer += Time.deltaTime;
                        transform.position = Vector3.MoveTowards(transform.position, doorStepPos, patrolWalkSpeed * Time.deltaTime);
                    }
                    yield return null;
                }

                float pauseAtDoor = 0f;
                while (pauseAtDoor < 0.3f)
                {
                    if (currentState != ConductorState.Patrolling) yield break;
                    if (!ShouldPauseAI()) pauseAtDoor += Time.deltaTime;
                    yield return null;
                }

                transform.position = target;
            }
            else
            {
                while (Mathf.Abs(transform.position.x - target.x) > 0.12f)
                {
                    if (currentState != ConductorState.Patrolling) yield break;
                    if (GameProgressionManager.Instance != null && GameProgressionManager.Instance.isEngineDoorUnlocked)
                    {
                        currentState = ConductorState.InspectingPanel;
                        ClearStealthVisualsAndHUD();
                        yield break;
                    }

                    if (!ShouldPauseAI())
                    {
                        float speedScale = suspicionLevel > 0.25f ? 0.55f : 1f;
                        FaceDirection(target.x - transform.position.x);
                        transform.position = Vector3.MoveTowards(transform.position, target, patrolWalkSpeed * speedScale * Time.deltaTime);
                    }
                    yield return null;
                }
            }

            // Berhenti sebentar di titik patroli sambil mengawasi sekitar
            float waitElapsed = 0f;
            bool flippedScan = false;
            while (waitElapsed < patrolPauseSeconds)
            {
                if (currentState != ConductorState.Patrolling) yield break;
                if (GameProgressionManager.Instance != null && GameProgressionManager.Instance.isEngineDoorUnlocked)
                {
                    currentState = ConductorState.InspectingPanel;
                    ClearStealthVisualsAndHUD();
                    yield break;
                }

                if (!ShouldPauseAI())
                {
                    waitElapsed += Time.deltaTime;
                    if (!flippedScan && waitElapsed >= patrolPauseSeconds * 0.5f && suspicionLevel < 0.2f)
                    {
                        flippedScan = true;
                        SetFacing(transform.localScale.x < 0f);
                    }
                }
                yield return null;
            }

            wpIndex = (wpIndex + 1) % waypoints.Count;
        }
    }

    private void UpdateDetectionAndSuspicion()
    {
        EnsureStealthVisuals();

        if (currentState != ConductorState.Patrolling)
        {
            if (visionConeObj != null) visionConeObj.SetActive(false);
            if (currentState != ConductorState.Caught && alertIndicatorObj != null)
                alertIndicatorObj.SetActive(false);

            if (currentState == ConductorState.GuardingPost)
            {
                suspicionLevel = 0f;
                wasDetectingLastFrame = false;
                StealthHideManager.Instance?.UpdateConductorHUD("", 0f);
            }
            return;
        }

        if (GameProgressionManager.Instance != null && GameProgressionManager.Instance.isEngineDoorUnlocked)
        {
            currentState = ConductorState.InspectingPanel;
            ClearStealthVisualsAndHUD();
            return;
        }

        if (visionConeObj != null) visionConeObj.SetActive(true);

        if (ShouldPauseAI()) return;

        if (playerTransform == null)
        {
            PlayerController2D pc = FindObjectOfType<PlayerController2D>();
            if (pc != null) playerTransform = pc.transform;
        }

        bool isHiding = StealthHideManager.IsHiding;
        bool flashlightOn = TrainLightingManager.Instance != null && TrainLightingManager.Instance.IsFlashlightOn;
        float effectiveRange = flashlightOn ? visionRangeFlashlightOn : visionRangeDark;

        bool detected = false;
        if (!isHiding && playerTransform != null)
        {
            float dx = playerTransform.position.x - transform.position.x;
            float dy = Mathf.Abs(playerTransform.position.y - transform.position.y);
            bool facingRight = transform.localScale.x >= 0f;
            bool inFront = (facingRight && dx >= -0.6f) || (!facingRight && dx <= 0.6f);

            if (dy <= visionVerticalTolerance && Mathf.Abs(dx) <= effectiveRange && inFront)
            {
                detected = true;
            }
        }

        if (detected)
        {
            float mult = flashlightOn ? 1.35f : 1f;
            suspicionLevel = Mathf.Clamp01(suspicionLevel + suspicionFillRate * mult * Time.deltaTime);
            if (!wasDetectingLastFrame)
            {
                AudioManager.Instance?.PlayLockClickSFX();
            }
            wasDetectingLastFrame = true;
        }
        else
        {
            suspicionLevel = Mathf.Clamp01(suspicionLevel - suspicionCooldownRate * Time.deltaTime);
            wasDetectingLastFrame = false;
        }

        if (visionConeRenderer != null)
        {
            visionConeRenderer.color = Color.Lerp(visionConeColorCalm, visionConeColorAlert, suspicionLevel);
        }

        if (alertIndicatorObj != null && alertIndicatorTMP != null)
        {
            bool showAlert = detected || suspicionLevel > 0.15f;
            alertIndicatorObj.SetActive(showAlert);
            if (showAlert)
            {
                alertIndicatorTMP.text = suspicionLevel >= 0.55f ? "!" : "?";
                alertIndicatorTMP.color = Color.Lerp(new Color(1f, 0.85f, 0.2f), new Color(1f, 0.22f, 0.18f), suspicionLevel);
                // Cegah teks "?" ikut terbalik saat Conductor menghadap kiri
                float signX = transform.localScale.x < 0f ? -1f : 1f;
                alertIndicatorObj.transform.localScale = new Vector3(signX, 1f, 1f);
            }
        }

        string statusText = isHiding
            ? "Bersembunyi di bayangan (Aman)"
            : (detected
                ? (flashlightOn ? "TERLIHAT! Matikan senter [F] & sembunyi [C/S]!" : "TERLIHAT! Segera sembunyi [C/S]!")
                : "Kondektur sedang berpatroli...");
        StealthHideManager.Instance?.UpdateConductorHUD(statusText, suspicionLevel);

        if (suspicionLevel >= 1f)
        {
            currentState = ConductorState.Caught;
            StartCoroutine(CaughtRoutine());
        }
    }

    private System.Collections.IEnumerator CaughtRoutine()
    {
        AudioManager.Instance?.PlayErrorBuzzSFX();
        if (alertIndicatorObj != null && alertIndicatorTMP != null)
        {
            alertIndicatorObj.SetActive(true);
            alertIndicatorTMP.text = "!";
            alertIndicatorTMP.color = new Color(1f, 0.2f, 0.18f);
            float signX = transform.localScale.x < 0f ? -1f : 1f;
            alertIndicatorObj.transform.localScale = new Vector3(signX, 1f, 1f);
        }

        StealthHideManager.Instance?.UpdateConductorHUD("TERTANGKAP KONDEKTUR!", 1f);
        yield return new WaitForSeconds(0.45f);

        if (NPC2Manager.Instance != null)
        {
            NPC2Manager.Instance.TriggerFail(caughtFailReason);
        }
        else
        {
            ResetToGuardPost();
        }
    }

    private void EnsureStealthVisuals()
    {
        if (visionConeObj == null)
        {
            visionConeObj = new GameObject("Vision_Cone");
            visionConeObj.transform.SetParent(transform, false);
            visionConeObj.transform.localPosition = new Vector3(0.35f, 0.15f, 0.02f);
            visionConeObj.transform.localScale = new Vector3(visionRangeDark, 1.55f, 1f);

            visionConeRenderer = visionConeObj.AddComponent<SpriteRenderer>();
            visionConeRenderer.sprite = CreateVisionConeSprite();
            visionConeRenderer.color = visionConeColorCalm;
            if (spriteRenderer != null)
            {
                visionConeRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
                visionConeRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;
            }
            visionConeObj.SetActive(false);
        }

        if (alertIndicatorObj == null)
        {
            alertIndicatorObj = new GameObject("Alert_Indicator");
            alertIndicatorObj.transform.SetParent(transform, false);
            alertIndicatorObj.transform.localPosition = new Vector3(0f, 1.95f, -0.05f);

            alertIndicatorTMP = alertIndicatorObj.AddComponent<TextMeshPro>();
            alertIndicatorTMP.text = "?";
            alertIndicatorTMP.fontSize = 6f;
            alertIndicatorTMP.fontStyle = FontStyles.Bold;
            alertIndicatorTMP.alignment = TextAlignmentOptions.Center;
            alertIndicatorTMP.color = new Color(1f, 0.85f, 0.2f);
            alertIndicatorTMP.rectTransform.sizeDelta = new Vector2(1.5f, 1.5f);
            if (spriteRenderer != null)
            {
                alertIndicatorTMP.sortingLayerID = spriteRenderer.sortingLayerID;
                alertIndicatorTMP.sortingOrder = spriteRenderer.sortingOrder + 5;
            }
            alertIndicatorObj.SetActive(false);
        }
    }

    private void ClearStealthVisualsAndHUD()
    {
        if (visionConeObj != null) visionConeObj.SetActive(false);
        if (alertIndicatorObj != null) alertIndicatorObj.SetActive(false);
        StealthHideManager.Instance?.UpdateConductorHUD("", 0f);
    }

    private Sprite CreateVisionConeSprite()
    {
        const int width = 64;
        const int height = 32;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int x = 0; x < width; x++)
        {
            float tx = x / (float)(width - 1);
            float halfBand = Mathf.Lerp(0.14f, 0.50f, tx);
            float lengthFade = Mathf.Pow(1f - tx, 1.35f);

            for (int y = 0; y < height; y++)
            {
                float ny = Mathf.Abs((y / (float)(height - 1)) - 0.5f);
                float edgeFade = 1f - Mathf.SmoothStep(halfBand * 0.45f, halfBand, ny);
                float alpha = Mathf.Clamp01(lengthFade * edgeFade);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0f, 0.5f), width);
    }

    private Vector3 GetGuardPosition()
    {
        Vector2 pos = (guardPostPoint != null) ? (Vector2)guardPostPoint.position : fallbackGuardPos;
        return new Vector3(pos.x, pos.y, fixedZPosition);
    }

    private Vector3 GetMechanicPosition()
    {
        Vector2 pos = (mechanicPanelPoint != null) ? (Vector2)mechanicPanelPoint.position : fallbackMechanicPos;
        return new Vector3(pos.x, pos.y, fixedZPosition);
    }

    public void SetFacing(bool faceRight)
    {
        Vector3 cur = transform.localScale;
        float targetX = faceRight ? Mathf.Abs(cur.x) : -Mathf.Abs(cur.x);
        transform.localScale = new Vector3(targetX, cur.y, cur.z);
    }

    private void FaceDirection(float dirX)
    {
        if (Mathf.Abs(dirX) > 0.01f)
        {
            SetFacing(dirX > 0f);
        }
    }

    private void EnsureSprites()
    {
#if UNITY_EDITOR
        if (standingSprite == null)
        {
            standingSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Karakter.png");
        }
        if (dialoguePortrait == null)
        {
            dialoguePortrait = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Group 10 (3).png");
        }
#endif
        if (spriteRenderer != null && standingSprite != null)
        {
            spriteRenderer.sprite = standingSprite;
        }
    }

    private bool IsPlayer(Collider2D col)
    {
        return col.CompareTag("Player") || col.GetComponent<PlayerController2D>() != null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 guardPos = GetGuardPosition();
        Gizmos.DrawWireSphere(guardPos, 0.5f);
        Gizmos.DrawLine(transform.position, guardPos);

        Gizmos.color = Color.red;
        Vector3 mechPos = GetMechanicPosition();
        Gizmos.DrawWireSphere(mechPos, 0.5f);
    }
}
