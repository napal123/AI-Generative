using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Sistem Manajer Audio Terpusat (BGM & SFX) untuk 'The Last Train at 12':
/// - Mengelola BGM Gameplay (suasana gerbong kereta misterius + ritme rel)
/// - Mengelola BGM Cutscene (suasana sinematik dramatis & emosional)
/// - Mendukung transisi Crossfade mulus saat berpindah antara gameplay & cutscene
/// - Mengelola SFX Suara Ketikan Mesin Tik (Typewriter) dengan variasi pitch alami saat dialog diketik
/// - Otomatis terpasang di Scene saat Play Mode jika belum dirakit secara manual.
/// </summary>
[DisallowMultipleComponent]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Aset Musik Latar (BGM)")]
    [Tooltip("Musik BGM saat pemain menjelajahi gerbong kereta (Assets/Audio/BGM_Gameplay.wav)")]
    [SerializeField] private AudioClip bgmGameplay;

    [Tooltip("Musik BGM saat adegan pembuka / penutup cutscene (Assets/Audio/BGM_Cutscene.wav)")]
    [SerializeField] private AudioClip bgmCutscene;

    [Header("Aset Efek Suara (SFX)")]
    [Tooltip("Suara klik ketikan mesin tik saat dialog teks berjalan (Assets/Audio/SFX_Typewriter.wav)")]
    [SerializeField] private AudioClip sfxTypewriter;

    [Tooltip("Suara sirine peringatan saat tertangkap atau waktu habis (opsional, pakai sintetis jika kosong)")]
    [SerializeField] private AudioClip sfxSiren;

    [Header("Pengaturan Volume")]
    [Range(0f, 1f)]
    [SerializeField] private float masterVolume = 1f;

    [Range(0f, 1f)]
    [SerializeField] private float bgmVolume = 0.55f;

    [Range(0f, 1f)]
    [SerializeField] private float sfxVolume = 0.8f;

    [Range(0f, 1f)]
    [SerializeField] private float typingVolume = 0.45f;

    [Header("Opsi Otomatis")]
    [Tooltip("Mulai BGM gameplay otomatis saat scene dimuat jika cutscene tidak sedang aktif")]
    [SerializeField] private bool autoPlayGameplayBGM = true;

    // Komponen AudioSource Internal
    private AudioSource bgmSourceA;
    private AudioSource bgmSourceB;
    private AudioSource sfxSource;
    private AudioSource typingSource;

    private bool isUsingSourceA = true;
    private Coroutine crossfadeCoroutine;
    private float lastTypingTime = 0f;
    private const float MIN_TYPING_INTERVAL = 0.025f; // Mencegah clipping jika teks sangat cepat

    private const string PREF_MASTER_VOL = "LastTrain_MasterVol";
    private const string PREF_BGM_VOL = "LastTrain_BGMVol";
    private const string PREF_SFX_VOL = "LastTrain_SFXVol";

    private AudioClip cachedClickClip;
    private AudioClip cachedLockClip;
    private AudioClip cachedSuccessClip;
    private AudioClip cachedBuzzClip;
    private AudioClip cachedPowerDownClip;
    private AudioClip cachedSirenClip;

    public float MasterVolume => masterVolume;
    public float BGMVolume => bgmVolume;
    public float SFXVolume => sfxVolume;

    public AudioClip BGMGameplay => bgmGameplay;
    public AudioClip BGMCutscene => bgmCutscene;
    public AudioClip SFXTypewriter => sfxTypewriter;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureAudioManagerInScene()
    {
        if (Instance == null)
        {
            AudioManager found = FindObjectOfType<AudioManager>();
            if (found == null)
            {
                GameObject go = new GameObject("[AudioManager]");
                found = go.AddComponent<AudioManager>();
                Debug.Log("[AudioManager] Instance otomatis dibuat di Scene.");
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

        if (PlayerPrefs.HasKey(PREF_MASTER_VOL)) masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_MASTER_VOL));
        if (PlayerPrefs.HasKey(PREF_BGM_VOL)) bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_BGM_VOL));
        if (PlayerPrefs.HasKey(PREF_SFX_VOL)) sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_SFX_VOL));

        SetupAudioSources();
        LoadAssetsIfNeeded();
    }

    private void Start()
    {
        // Jika adegan cutscene pembuka sedang aktif, jangan putar BGM gameplay dulu
        // karena OpeningCutsceneUI akan memicu PlayCutsceneBGM secara otomatis
        bool cutsceneOrMenuPlaying = OpeningCutsceneUI.IsPlaying || MainMenuUI.IsMainMenuShowing;

        if (autoPlayGameplayBGM && !cutsceneOrMenuPlaying)
        {
            PlayGameplayBGM(1.2f);
        }
    }

    private void SetupAudioSources()
    {
        // 1. Dual BGM AudioSource untuk transisi crossfade mulus
        if (bgmSourceA == null)
        {
            bgmSourceA = gameObject.AddComponent<AudioSource>();
            bgmSourceA.loop = true;
            bgmSourceA.playOnAwake = false;
            bgmSourceA.volume = 0f;
        }

        if (bgmSourceB == null)
        {
            bgmSourceB = gameObject.AddComponent<AudioSource>();
            bgmSourceB.loop = true;
            bgmSourceB.playOnAwake = false;
            bgmSourceB.volume = 0f;
        }

        // 2. AudioSource untuk SFX dialog / UI
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.volume = sfxVolume * masterVolume;
        }

        // 3. AudioSource khusus ketikan mesin tik (agar tidak terpotong oleh SFX lain)
        if (typingSource == null)
        {
            typingSource = gameObject.AddComponent<AudioSource>();
            typingSource.loop = false;
            typingSource.playOnAwake = false;
            typingSource.volume = typingVolume * masterVolume;
        }
    }

    private void LoadAssetsIfNeeded()
    {
#if UNITY_EDITOR
        if (bgmGameplay == null)
        {
            bgmGameplay = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/BGM_Gameplay.wav");
        }
        if (bgmCutscene == null)
        {
            bgmCutscene = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/BGM_Cutscene.wav");
        }
        if (sfxTypewriter == null)
        {
            sfxTypewriter = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX_Typewriter.wav");
        }
#endif

        // Fallback prosedural di memori jika file fisik belum ter-load
        if (sfxTypewriter == null)
        {
            sfxTypewriter = GenerateFallbackTypewriterClip();
        }
    }

    #region Public Playback API

    /// <summary>
    /// Memutar BGM Gameplay (suasana kereta misterius & ritme rel).
    /// Melakukan crossfade halus dari musik yang sedang aktif.
    /// </summary>
    [ContextMenu("🎵 Putar BGM Gameplay")]
    public void PlayGameplayBGM(float fadeDuration = 1.0f)
    {
        if (bgmGameplay == null) LoadAssetsIfNeeded();
        if (bgmGameplay != null)
        {
            PlayBGM(bgmGameplay, fadeDuration, bgmVolume);
        }
    }

    /// <summary>
    /// Memutar BGM Cutscene (suasana sinematik dramatis & emosional).
    /// </summary>
    [ContextMenu("🎬 Putar BGM Cutscene")]
    public void PlayCutsceneBGM(float fadeDuration = 0.8f)
    {
        if (bgmCutscene == null) LoadAssetsIfNeeded();
        if (bgmCutscene != null)
        {
            PlayBGM(bgmCutscene, fadeDuration, bgmVolume);
        }
    }

    /// <summary>
    /// Memutar AudioClip BGM tertentu dengan efek crossfade
    /// </summary>
    public void PlayBGM(AudioClip clip, float fadeDuration = 1.0f, float targetVolume = -1f)
    {
        if (clip == null) return;

        AudioSource currentSource = isUsingSourceA ? bgmSourceA : bgmSourceB;
        AudioSource nextSource = isUsingSourceA ? bgmSourceB : bgmSourceA;

        // Jika klip yang sama sudah sedang berputar, cukup pastikan volume menyala
        if (currentSource.isPlaying && currentSource.clip == clip)
        {
            return;
        }

        if (targetVolume < 0f) targetVolume = bgmVolume;
        float finalVolume = targetVolume * masterVolume;

        if (crossfadeCoroutine != null) StopCoroutine(crossfadeCoroutine);
        crossfadeCoroutine = StartCoroutine(CrossfadeRoutine(currentSource, nextSource, clip, finalVolume, fadeDuration));

        isUsingSourceA = !isUsingSourceA;
    }

    /// <summary>
    /// Menghentikan BGM dengan fade out halus
    /// </summary>
    [ContextMenu("⏹️ Hentikan BGM")]
    public void StopBGM(float fadeDuration = 1.0f)
    {
        AudioSource currentSource = isUsingSourceA ? bgmSourceA : bgmSourceB;
        if (crossfadeCoroutine != null) StopCoroutine(crossfadeCoroutine);
        crossfadeCoroutine = StartCoroutine(FadeOutRoutine(currentSource, fadeDuration));
    }

    /// <summary>
    /// Memutar suara ketikan mesin tik taktil saat teks dialog dimunculkan.
    /// Dilengkapi variasi nada (pitch jitter) acak alami agar terdengar organik.
    /// </summary>
    [ContextMenu("⌨️ Tes SFX Ketikan")]
    public void PlayTypingSFX(float pitchJitter = 0.08f)
    {
        if (sfxTypewriter == null) LoadAssetsIfNeeded();
        if (sfxTypewriter == null || typingSource == null) return;

        // Interval batas minimal agar suara tidak tumpang tindih berlebih
        if (Time.unscaledTime - lastTypingTime < MIN_TYPING_INTERVAL) return;
        lastTypingTime = Time.unscaledTime;

        // Variasi pitch acak (misal 0.94 s.d. 1.06)
        float randomPitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
        typingSource.pitch = randomPitch;
        typingSource.volume = typingVolume * masterVolume;
        typingSource.PlayOneShot(sfxTypewriter);
    }

    /// <summary>
    /// Memutar SFX satu kali (one-shot) umum
    /// </summary>
    public void PlaySFX(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null || sfxSource == null) return;

        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(clip, volume * sfxVolume * masterVolume);
    }

    public void SetMasterVolume(float volume)
    {
        masterVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PREF_MASTER_VOL, masterVolume);
        ApplyActiveVolumes();
    }

    public void SetBGMVolume(float volume)
    {
        bgmVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PREF_BGM_VOL, bgmVolume);
        ApplyActiveVolumes();
    }

    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PREF_SFX_VOL, sfxVolume);
        ApplyActiveVolumes();
    }

    private void ApplyActiveVolumes()
    {
        AudioSource activeBGM = isUsingSourceA ? bgmSourceB : bgmSourceA;
        if (activeBGM != null && activeBGM.isPlaying)
        {
            activeBGM.volume = bgmVolume * masterVolume;
        }
        if (sfxSource != null) sfxSource.volume = sfxVolume * masterVolume;
        if (typingSource != null) typingSource.volume = typingVolume * sfxVolume * masterVolume;
    }

    public void PlayUIClickSFX()
    {
        if (cachedClickClip == null) cachedClickClip = GenerateToneClip("SFX_Click", 0.04f, 880f, 520f, 0.25f, true);
        PlaySFX(cachedClickClip, 0.7f, UnityEngine.Random.Range(0.96f, 1.04f));
    }

    public void PlayLockClickSFX()
    {
        if (cachedLockClip == null) cachedLockClip = GenerateToneClip("SFX_LockClick", 0.06f, 1400f, 450f, 0.35f, true);
        PlaySFX(cachedLockClip, 0.85f, UnityEngine.Random.Range(0.94f, 1.06f));
    }

    public void PlaySuccessSFX()
    {
        if (cachedSuccessClip == null) cachedSuccessClip = GenerateSuccessChimeClip();
        PlaySFX(cachedSuccessClip, 0.85f, 1f);
    }

    public void PlayErrorBuzzSFX()
    {
        if (cachedBuzzClip == null) cachedBuzzClip = GenerateToneClip("SFX_ErrorBuzz", 0.24f, 150f, 95f, 0.45f, false);
        PlaySFX(cachedBuzzClip, 0.9f, 1f);
    }

    public void PlayPowerDownSFX()
    {
        if (cachedPowerDownClip == null) cachedPowerDownClip = GenerateToneClip("SFX_PowerDown", 0.65f, 260f, 48f, 0.45f, false);
        PlaySFX(cachedPowerDownClip, 0.95f, 1f);
    }

    public void PlaySirenSFX()
    {
        AudioClip clip = sfxSiren;
        if (clip == null)
        {
            if (cachedSirenClip == null) cachedSirenClip = GenerateSirenAlarmClip();
            clip = cachedSirenClip;
        }
        PlaySFX(clip, 1.0f, 1f);
    }

    #endregion

    #region Crossfade & Volume Coroutines

    private IEnumerator CrossfadeRoutine(AudioSource fromSource, AudioSource toSource, AudioClip newClip, float targetVol, float duration)
    {
        toSource.clip = newClip;
        toSource.volume = 0f;
        toSource.Play();

        float startFromVol = fromSource.isPlaying ? fromSource.volume : 0f;
        float elapsed = 0f;

        if (duration <= 0.01f)
        {
            toSource.volume = targetVol;
            fromSource.volume = 0f;
            fromSource.Stop();
            yield break;
        }

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            toSource.volume = Mathf.Lerp(0f, targetVol, t);
            if (fromSource.isPlaying)
            {
                fromSource.volume = Mathf.Lerp(startFromVol, 0f, t);
            }

            yield return null;
        }

        toSource.volume = targetVol;
        fromSource.volume = 0f;
        fromSource.Stop();
    }

    private IEnumerator FadeOutRoutine(AudioSource source, float duration)
    {
        if (source == null || !source.isPlaying) yield break;

        float startVol = source.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            source.volume = Mathf.Lerp(startVol, 0f, elapsed / duration);
            yield return null;
        }

        source.volume = 0f;
        source.Stop();
    }

    #endregion

    #region Procedural Fallback Clip
    private static AudioClip GenerateFallbackTypewriterClip()
    {
        int sampleRate = 44100;
        float duration = 0.05f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float attack = Mathf.Clamp01(t / 0.002f);
            float snap = Mathf.Sin(2f * Mathf.PI * 3200f * t) * Mathf.Exp(-t * 220f);
            float wood = Mathf.Sin(2f * Mathf.PI * 520f * t) * Mathf.Exp(-t * 120f) * 0.6f;
            float noise = (UnityEngine.Random.value * 2f - 1f) * Mathf.Exp(-t * 260f) * 0.4f;

            samples[i] = attack * (snap + wood + noise) * 0.8f;
        }

        AudioClip clip = AudioClip.Create("ProceduralTypewriter", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip GenerateToneClip(string name, float duration, float startFreq, float endFreq, float amp, bool percussive)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float tNorm = (float)i / sampleCount;
            float freq = Mathf.Lerp(startFreq, endFreq, tNorm);
            phase += (2f * Mathf.PI * freq) / sampleRate;
            float env = percussive ? Mathf.Exp(-tNorm * 6f) : (1f - tNorm) * Mathf.Clamp01(tNorm * 15f);
            float wave = percussive ? Mathf.Sin(phase) : Mathf.Sign(Mathf.Sin(phase)) * 0.55f + Mathf.Sin(phase) * 0.45f;
            samples[i] = wave * env * amp;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip GenerateSuccessChimeClip()
    {
        int sampleRate = 44100;
        float duration = 0.42f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float f1 = t < 0.16f ? 523.25f : 659.25f;
            float f2 = t < 0.16f ? 659.25f : 783.99f;
            float localT = t < 0.16f ? t : (t - 0.16f);
            float env = Mathf.Exp(-localT * 8f) * Mathf.Clamp01(localT * 60f);
            samples[i] = (Mathf.Sin(2f * Mathf.PI * f1 * t) + 0.7f * Mathf.Sin(2f * Mathf.PI * f2 * t)) * 0.25f * env;
        }

        AudioClip clip = AudioClip.Create("SFX_SuccessChime", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip GenerateSirenAlarmClip()
    {
        const int sampleRate = 44100;
        const float duration = 1.85f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        float phase1 = 0f;
        float phase2 = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float tNorm = (float)i / sampleCount;

            // 3 siklus sapuan sirine darurat naik-turun sebelum fade out
            float sweep = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * 1.65f * t);
            float baseFreq = Mathf.Lerp(560f, 940f, sweep);

            phase1 += (2f * Mathf.PI * baseFreq) / sampleRate;
            phase2 += (2f * Mathf.PI * (baseFreq * 1.5f)) / sampleRate;

            float attack = Mathf.Clamp01(t / 0.04f);
            float release = Mathf.Clamp01((duration - t) / 0.18f);
            float env = attack * release;

            float tone = Mathf.Sin(phase1) * 0.68f + Mathf.Sin(phase2) * 0.24f + Mathf.Sin(phase1 * 2f) * 0.08f;
            samples[i] = tone * env * 0.42f * (1f - tNorm * 0.08f);
        }

        AudioClip clip = AudioClip.Create("SFX_EmergencySiren", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
    #endregion
}
