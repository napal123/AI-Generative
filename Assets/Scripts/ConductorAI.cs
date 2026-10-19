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
        GuardingPost,     // Berjaga ketat di depan Gerbong 3
        WalkingToMechanic, // Berjalan menuju panel listrik saat lampu padam
        InspectingPanel,  // Memeriksa kerusakan di ruang mekanik (Gerbong 3 kosong!)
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
    [SerializeField] private float fixedZPosition = -0.4f;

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
        if (!isPlayerNearby) return;

        // Cegah interaksi jika pop-up dialog lain sedang aktif
        if (ItemPopupUI.IsOpen || NPCDialogueUI.IsOpen || SuitcaseLockUI.IsOpen || WireCutMinigameUI.IsOpen) return;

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
    }

    public void ResetToGuardPost()
    {
        if (movementCoroutine != null)
        {
            StopCoroutine(movementCoroutine);
            movementCoroutine = null;
        }

        transform.position = GetGuardPosition();
        currentState = ConductorState.GuardingPost;
        SetFacing(false); // Hadap kiri menghalau arah datangnya pemain
        isPlayerNearby = false;

        if (interactionPrompt != null) interactionPrompt.SetActive(false);
    }

    private void HandleLoopReset()
    {
        ResetToGuardPost();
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
