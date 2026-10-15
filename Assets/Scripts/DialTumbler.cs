using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Komponen untuk 1 roda silinder tumbler gembok mekanik (Dial Tumbler).
/// Menggerakkan facet silinder (Background Plat Logam + Angka) secara bersamaan
/// dengan animasi putaran mekanik (rolling) dan efek kedalaman 3D.
/// Mendukung tombol panah ▲ / ▼, klik langsung pada facet, dan Scroll Wheel Mouse.
/// </summary>
public class DialTumbler : MonoBehaviour, IScrollHandler
{
    [Header("Komponen Teks (Facet Silinder 3D)")]
    [Tooltip("Teks angka jauh atas (buffer saat roll down)")]
    [SerializeField] private TextMeshProUGUI farTopText;
    [Tooltip("Teks angka atas (melengkung ke atas)")]
    [SerializeField] private TextMeshProUGUI topText;
    [Tooltip("Teks angka tengah (angka aktif saat ini)")]
    [SerializeField] private TextMeshProUGUI centerText;
    [Tooltip("Teks angka bawah (melengkung ke bawah)")]
    [SerializeField] private TextMeshProUGUI bottomText;
    [Tooltip("Teks angka jauh bawah (buffer saat roll up)")]
    [SerializeField] private TextMeshProUGUI farBottomText;

    [Header("Komponen Plat Logam (Facet Background)")]
    [SerializeField] private Image farTopPlate;
    [SerializeField] private Image topPlate;
    [SerializeField] private Image centerPlate;
    [SerializeField] private Image bottomPlate;
    [SerializeField] private Image farBottomPlate;

    [Header("Container Animasi")]
    [Tooltip("RectTransform yang menampung facet angka & plat logam untuk digeser bersamaan")]
    [SerializeField] private RectTransform numbersContainer;

    [Header("Tombol Putar")]
    [SerializeField] private Button btnUp;
    [SerializeField] private Button btnDown;

    [Header("Pengaturan Animasi")]
    [Tooltip("Durasi animasi putaran roda (detik)")]
    [SerializeField] private float rollDuration = 0.16f;

    [Tooltip("Jarak vertikal antar facet angka")]
    [SerializeField] private float slotSpacing = 98f;

    [Header("Audio Efek Putar")]
    [SerializeField] private AudioSource audioSource;
    private static AudioClip cachedClickSound;

    // Nilai angka saat ini (0-9)
    public int CurrentValue { get; private set; } = 0;
    public bool IsRolling { get; private set; } = false;

    // Event saat angka selesai berputar
    public event Action<int> OnValueChanged;

    private Coroutine currentRollCoroutine;

    private void Awake()
    {
        HookButtons();

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f; // 2D UI sound
            }
        }

        if (cachedClickSound == null)
        {
            cachedClickSound = CreateMechanicalClickSound();
        }

        UpdateLabelsInstant();
    }

    private void Start()
    {
        HookButtons();
    }

    /// <summary>
    /// Menghubungkan listener klik pada tombol panah Up dan Down
    /// </summary>
    public void HookButtons()
    {
        if (btnUp != null)
        {
            btnUp.onClick.RemoveAllListeners();
            btnUp.onClick.AddListener(() => Roll(1));
        }

        if (btnDown != null)
        {
            btnDown.onClick.RemoveAllListeners();
            btnDown.onClick.AddListener(() => Roll(-1));
        }
    }

    /// <summary>
    /// Mengatur referensi tombol panah dari luar (misal dari SuitcaseLockUI)
    /// </summary>
    public void SetupButtons(Button up, Button down)
    {
        this.btnUp = up;
        this.btnDown = down;
        HookButtons();
    }

    /// <summary>
    /// Mengatur angka awal tanpa animasi
    /// </summary>
    public void SetValue(int value)
    {
        CurrentValue = (value % 10 + 10) % 10;
        UpdateLabelsInstant();
    }

    /// <summary>
    /// Memutar roda dial: step +1 (naik ke angka berikutnya), step -1 (turun ke angka sebelumnya)
    /// </summary>
    public void Roll(int step)
    {
        if (step == 0) return;

        // Normalisasi step ke +1 atau -1
        int dir = step > 0 ? 1 : -1;

        // Jika sedang berputar, selesaikan putaran lama instan sebelum memulai yang baru
        if (currentRollCoroutine != null)
        {
            StopCoroutine(currentRollCoroutine);
            FinishRollInstant();
        }

        currentRollCoroutine = StartCoroutine(RollRoutine(dir));
    }

    private IEnumerator RollRoutine(int dir)
    {
        IsRolling = true;

        // Putar suara klik mekanik ratchet
        PlayClickSound();

        // Hitung nilai target berikutnya
        int targetValue = (CurrentValue + dir + 10) % 10;
        float elapsed = 0f;

        Vector2 startPos = Vector2.zero;
        Vector2 targetPos = new Vector2(0f, dir * slotSpacing);

        if (numbersContainer != null)
        {
            numbersContainer.anchoredPosition = startPos;
        }

        while (elapsed < rollDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / rollDuration);

            // Kurva putaran mekanik (SmoothStep dengan sentakan mulus)
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            if (numbersContainer != null)
            {
                numbersContainer.anchoredPosition = Vector2.Lerp(startPos, targetPos, smoothT);
            }

            yield return null;
        }

        CurrentValue = targetValue;
        FinishRollInstant();

        OnValueChanged?.Invoke(CurrentValue);
        currentRollCoroutine = null;
    }

    private void FinishRollInstant()
    {
        if (numbersContainer != null)
        {
            numbersContainer.anchoredPosition = Vector2.zero;
        }
        UpdateLabelsInstant();
        IsRolling = false;
    }

    private void UpdateLabelsInstant()
    {
        int farPrev = (CurrentValue - 2 + 10) % 10;
        int prev = (CurrentValue - 1 + 10) % 10;
        int curr = CurrentValue;
        int next = (CurrentValue + 1) % 10;
        int farNext = (CurrentValue + 2) % 10;

        if (farTopText != null) farTopText.text = farPrev.ToString();
        if (topText != null) topText.text = prev.ToString();
        if (centerText != null) centerText.text = curr.ToString();
        if (bottomText != null) bottomText.text = next.ToString();
        if (farBottomText != null) farBottomText.text = farNext.ToString();
    }

    private void PlayClickSound()
    {
        if (audioSource != null && cachedClickSound != null)
        {
            audioSource.pitch = UnityEngine.Random.Range(0.96f, 1.04f); // Sedikit variasi organik pitch mekanik
            audioSource.PlayOneShot(cachedClickSound, 0.7f);
        }
    }

    /// <summary>
    /// Membuat efek suara mekanik klik ratchet roda kombinasi secara prosedural
    /// </summary>
    private static AudioClip CreateMechanicalClickSound()
    {
        int sampleRate = 44100;
        float duration = 0.045f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float decay = Mathf.Exp(-t * 130f);
            float tone = Mathf.Sin(2f * Mathf.PI * 1900f * t) * 0.45f
                       + Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.35f
                       + (UnityEngine.Random.value * 2f - 1f) * 0.20f;
            samples[i] = tone * decay;
        }

        AudioClip clip = AudioClip.Create("TumblerTickProcedural", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// Dukungan scroll wheel mouse untuk memutar roda tumbler secara natural saat kursor diarahkan ke roda
    /// </summary>
    public void OnScroll(PointerEventData eventData)
    {
        if (eventData.scrollDelta.y > 0.05f)
        {
            Roll(1);
        }
        else if (eventData.scrollDelta.y < -0.05f)
        {
            Roll(-1);
        }
    }

    /// <summary>
    /// Menghubungkan komponen secara otomatis dari script perakit UI
    /// </summary>
    public void SetupReferences(
        TextMeshProUGUI farTop,
        TextMeshProUGUI top,
        TextMeshProUGUI center,
        TextMeshProUGUI bottom,
        TextMeshProUGUI farBottom,
        Image farTopP,
        Image topP,
        Image centerP,
        Image bottomP,
        Image farBottomP,
        RectTransform container,
        Button up,
        Button down,
        float spacing)
    {
        this.farTopText = farTop;
        this.topText = top;
        this.centerText = center;
        this.bottomText = bottom;
        this.farBottomText = farBottom;

        this.farTopPlate = farTopP;
        this.topPlate = topP;
        this.centerPlate = centerP;
        this.bottomPlate = bottomP;
        this.farBottomPlate = farBottomP;

        this.numbersContainer = container;
        this.btnUp = up;
        this.btnDown = down;
        this.slotSpacing = spacing;

        HookButtons();
        UpdateLabelsInstant();
    }

    public void SetupReferences(
        TextMeshProUGUI farTop,
        TextMeshProUGUI top,
        TextMeshProUGUI center,
        TextMeshProUGUI bottom,
        TextMeshProUGUI farBottom,
        RectTransform container,
        Button up,
        Button down,
        float spacing)
    {
        SetupReferences(farTop, top, center, bottom, farBottom, null, null, null, null, null, container, up, down, spacing);
    }
}
