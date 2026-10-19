using System;
using System.IO;
using UnityEngine;
using UnityEditor;

/// <summary>
/// Tool Generator Audio Prosedural Berkualitas Tinggi untuk 'The Last Train at 12'.
/// Menghasilkan file audio WAV standar (16-bit PCM 44.1kHz Stereo/Mono):
/// 1. Assets/Audio/SFX_Typewriter.wav: Suara ketikan mesin tik taktil & renyah.
/// 2. Assets/Audio/BGM_Gameplay.wav: Musik ambient noir misterius dalam gerbong kereta (ritme rel + melodi celesta/piano).
/// 3. Assets/Audio/BGM_Cutscene.wav: Musik sinematik dramatis & emosional untuk pembuka dan penutup cutscene.
/// </summary>
public static class SoundtrackGenerator
{
    private const string AUDIO_FOLDER = "Assets/Audio";
    private const string SFX_TYPEWRITER_PATH = "Assets/Audio/SFX_Typewriter.wav";
    private const string BGM_GAMEPLAY_PATH = "Assets/Audio/BGM_Gameplay.wav";
    private const string BGM_CUTSCENE_PATH = "Assets/Audio/BGM_Cutscene.wav";

    [InitializeOnLoadMethod]
    private static void AutoCheckAndGenerateAudio()
    {
        EditorApplication.delayCall += () =>
        {
            if (Application.isPlaying) return;

            bool needsGen = !File.Exists(SFX_TYPEWRITER_PATH) ||
                             !File.Exists(BGM_GAMEPLAY_PATH) ||
                             !File.Exists(BGM_CUTSCENE_PATH);

            if (needsGen)
            {
                Debug.Log("[SoundtrackGenerator] File audio belum lengkap. Membuat aset audio WAV secara otomatis...");
                GenerateAllAudioFiles();
            }

            AudioManager audioMgr = UnityEngine.Object.FindObjectOfType<AudioManager>();
            if (audioMgr == null)
            {
                SetupAudioManagerInScene();
            }
        };
    }

    [MenuItem("Tools/🎵 Generate Ulang Musik BGM & SFX Ketikan (.wav)", false, 30)]
    public static void GenerateAllAudioFiles()
    {
        if (!Directory.Exists(AUDIO_FOLDER))
        {
            Directory.CreateDirectory(AUDIO_FOLDER);
        }

        GenerateTypewriterSFX(SFX_TYPEWRITER_PATH);
        GenerateGameplayBGM(BGM_GAMEPLAY_PATH);
        GenerateCutsceneBGM(BGM_CUTSCENE_PATH);

        AssetDatabase.Refresh();
        Debug.Log("[SoundtrackGenerator] Berhasil membuat seluruh file audio WAV di Assets/Audio/!");
    }

    [MenuItem("Tools/🔊 Pasang [AudioManager] ke Scene", false, 31)]
    public static void SetupAudioManagerInScene()
    {
        AudioManager audioMgr = UnityEngine.Object.FindObjectOfType<AudioManager>();
        if (audioMgr == null)
        {
            GameObject go = new GameObject("[AudioManager]");
            audioMgr = go.AddComponent<AudioManager>();
            Undo.RegisterCreatedObjectUndo(go, "Create [AudioManager]");
            Debug.Log("[SoundtrackGenerator] [AudioManager] berhasil dibuat di Scene.");
        }

        SerializedObject so = new SerializedObject(audioMgr);
        so.FindProperty("bgmGameplay").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/BGM_Gameplay.wav");
        so.FindProperty("bgmCutscene").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/BGM_Cutscene.wav");
        so.FindProperty("sfxTypewriter").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX_Typewriter.wav");
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(audioMgr);
        Debug.Log("[SoundtrackGenerator] [AudioManager] berhasil dikonfigurasi dengan aset audio.");
    }

    #region 1. Generator SFX Typewriter
    public static void GenerateTypewriterSFX(string filePath)
    {
        int sampleRate = 44100;
        float duration = 0.055f; // 55 ms
        int totalSamples = Mathf.RoundToInt(sampleRate * duration);

        float[] samples = new float[totalSamples];
        System.Random rnd = new System.Random(42);

        for (int i = 0; i < totalSamples; i++)
        {
            float t = (float)i / sampleRate;

            // Attack transient (0 - 2ms)
            float attack = Mathf.Clamp01(t / 0.0015f);

            // Layer 1: Sharp striker impact (high frequency noise + 3400 Hz snap)
            float noise = ((float)rnd.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 260f);
            float snap = Mathf.Sin(2f * Mathf.PI * 3400f * t) * Mathf.Exp(-t * 220f) * 0.7f;

            // Layer 2: Metal spring resonator (1850 Hz)
            float metal = Mathf.Sin(2f * Mathf.PI * 1850f * t) * Mathf.Exp(-t * 85f) * 0.4f;

            // Layer 3: Wood / Platen acoustic body thump (520 Hz)
            float body = Mathf.Sin(2f * Mathf.PI * 520f * t) * Mathf.Exp(-t * 130f) * 0.6f;

            samples[i] = attack * (noise + snap + metal + body) * 0.75f;
        }

        SaveWavFile(filePath, samples, null, sampleRate);
        Debug.Log($"[SoundtrackGenerator] Generated: {filePath}");
    }
    #endregion

    #region 2. Generator BGM Gameplay (16 Detik Loop)
    public static void GenerateGameplayBGM(string filePath)
    {
        int sampleRate = 44100;
        float duration = 16.0f; // 4 bar pada tempo 60 BPM
        int totalSamples = Mathf.RoundToInt(sampleRate * duration);

        float[] left = new float[totalSamples];
        float[] right = new float[totalSamples];

        System.Random rnd = new System.Random(101);

        // Definisi Akor 4 Bar: Dm -> Gm -> Bb -> A
        float[][] chordRoots = new float[][]
        {
            new float[] { 73.42f, 110.0f, 174.61f, 220.0f }, // Dm (D2, A2, F3, A3)
            new float[] { 98.0f, 146.83f, 233.08f, 293.66f }, // Gm (G2, D3, Bb3, D4)
            new float[] { 58.27f, 87.31f, 146.83f, 233.08f }, // Bb (Bb1, F2, D3, Bb3)
            new float[] { 55.0f, 82.41f, 138.59f, 220.0f }    // A (A1, E2, C#3, A3)
        };

        // Melodi Celesta / Music Box (waktu mulai, durasi nada, frekuensi)
        var melodyNotes = new (float time, float dur, float freq, float pan)[]
        {
            // Bar 1: Dm
            (0.5f, 1.4f, 293.66f, -0.2f), // D4
            (1.5f, 1.2f, 349.23f,  0.2f), // F4
            (2.5f, 1.6f, 440.00f, -0.3f), // A4
            (3.25f, 1.0f, 587.33f, 0.3f), // D5

            // Bar 2: Gm
            (4.5f, 1.4f, 392.00f,  0.2f), // G4
            (5.5f, 1.2f, 466.16f, -0.2f), // Bb4
            (6.5f, 1.5f, 440.00f,  0.3f), // A4
            (7.25f, 1.0f, 349.23f, -0.1f), // F4

            // Bar 3: Bb
            (8.5f, 1.4f, 466.16f, -0.3f), // Bb4
            (9.5f, 1.2f, 587.33f,  0.3f), // D5
            (10.5f, 1.5f, 523.25f, -0.2f), // C5
            (11.25f, 1.0f, 440.00f, 0.2f), // A4

            // Bar 4: A
            (12.5f, 1.4f, 392.00f,  0.3f), // G4
            (13.5f, 1.2f, 329.63f, -0.2f), // E4
            (14.25f, 1.2f, 349.23f, 0.1f), // F4
            (15.0f, 1.8f, 329.63f,  0.0f)  // E4
        };

        for (int i = 0; i < totalSamples; i++)
        {
            float t = (float)i / sampleRate;
            int bar = Mathf.FloorToInt(t / 4.0f) % 4;
            float barT = t % 4.0f;

            // 1. LAYER RITME REL KERETA (Click-Clack Track Gallop)
            // Setiap detik (1 beat): gallop pada t=0.0s (aksen), 0.26s (ringan), 0.5s (sedang), 0.74s (ringan)
            float beatT = t % 1.0f;
            float trainRhythm = 0f;

            float[] subBeats = new float[] { 0.0f, 0.26f, 0.5f, 0.74f };
            float[] subGains = new float[] { 0.22f, 0.12f, 0.17f, 0.10f };

            for (int b = 0; b < 4; b++)
            {
                float dt = beatT - subBeats[b];
                if (dt >= 0f && dt < 0.12f)
                {
                    float decay = Mathf.Exp(-dt * 38f);
                    // Suara roda rel (thump rendah 65Hz + desis sikat rel)
                    float lowWheel = Mathf.Sin(2f * Mathf.PI * (68f - dt * 120f) * dt) * decay;
                    float railHiss = ((float)rnd.NextDouble() * 2f - 1f) * Mathf.Exp(-dt * 55f) * 0.45f;
                    trainRhythm += (lowWheel + railHiss) * subGains[b];
                }
            }

            // 2. LAYER AMBIENT PAD & MISTERI (Harmoni Noir)
            float padL = 0f;
            float padR = 0f;
            float[] roots = chordRoots[bar];

            // Pad swell envelope dalam bar (lembut di awal, mekar di tengah)
            float padEnv = Mathf.Sin((barT / 4.0f) * Mathf.PI) * 0.75f + 0.25f;
            float lfoSlow = Mathf.Sin(2f * Mathf.PI * 0.18f * t) * 0.08f; // Efek analog tape flutter

            for (int r = 0; r < roots.Length; r++)
            {
                float f = roots[r];
                // Sedikit detuning stereo untuk kehangatan ruang kabin
                float sL = Mathf.Sin(2f * Mathf.PI * (f * (1f - 0.003f + lfoSlow)) * t);
                float sR = Mathf.Sin(2f * Mathf.PI * (f * (1f + 0.003f - lfoSlow)) * t);

                // Tambahkan harmonik kedua halus (oktaf atas)
                sL += Mathf.Sin(2f * Mathf.PI * (f * 2f) * t) * 0.25f;
                sR += Mathf.Sin(2f * Mathf.PI * (f * 2f) * t) * 0.25f;

                float amp = (r == 0 ? 0.35f : 0.22f) * padEnv;
                padL += sL * amp;
                padR += sR * amp;
            }

            // 3. LAYER MELODI VINTAGE MUSIC BOX / CELESTA
            float melL = 0f;
            float melR = 0f;

            foreach (var note in melodyNotes)
            {
                float noteDt = t - note.time;
                if (noteDt >= 0f && noteDt < note.dur)
                {
                    float env = Mathf.Exp(-noteDt * 2.8f) * Mathf.Clamp01(noteDt / 0.004f);
                    // Nada murni celesta (fundamental + overtones bel 2.76x & 5.4x)
                    float tone = Mathf.Sin(2f * Mathf.PI * note.freq * noteDt) * 0.75f
                               + Mathf.Sin(2f * Mathf.PI * (note.freq * 2.76f) * noteDt) * 0.20f
                               + Mathf.Sin(2f * Mathf.PI * (note.freq * 4.0f) * noteDt) * 0.08f;

                    float noteGain = tone * env * 0.42f;
                    float pan = Mathf.Clamp(note.pan, -1f, 1f);
                    melL += noteGain * (0.5f - pan * 0.4f);
                    melR += noteGain * (0.5f + pan * 0.4f);
                }
            }

            // Gabungkan seluruh lapisan
            float totalL = (trainRhythm * 0.45f) + (padL * 0.38f) + melL;
            float totalR = (trainRhythm * 0.45f) + (padR * 0.38f) + melR;

            // Seamless loop crossfade di 0.1 detik awal dan akhir
            float fadeEdge = 1f;
            if (t < 0.1f) fadeEdge = t / 0.1f;
            else if (t > duration - 0.1f) fadeEdge = (duration - t) / 0.1f;

            left[i] = totalL * fadeEdge;
            right[i] = totalR * fadeEdge;
        }

        SaveWavFile(filePath, left, right, sampleRate);
        Debug.Log($"[SoundtrackGenerator] Generated: {filePath}");
    }
    #endregion

    #region 3. Generator BGM Cutscene (16 Detik Loop Sinematik)
    public static void GenerateCutsceneBGM(string filePath)
    {
        int sampleRate = 44100;
        float duration = 16.0f; // 4 bar pada tempo 60 BPM
        int totalSamples = Mathf.RoundToInt(sampleRate * duration);

        float[] left = new float[totalSamples];
        float[] right = new float[totalSamples];

        // Progresi Akor Sinematik Emosional (Cm -> Ab -> Fm -> G)
        float[][] cutsceneChords = new float[][]
        {
            new float[] { 65.41f, 98.0f, 155.56f, 261.63f },  // Cm (C2, G2, Eb3, C4)
            new float[] { 51.91f, 77.78f, 130.81f, 207.65f },  // Ab (Ab1, Eb2, C3, Ab3)
            new float[] { 43.65f, 65.41f, 103.83f, 174.61f },  // Fm (F1, C2, Ab2, F3)
            new float[] { 49.0f, 73.42f, 123.47f, 196.00f }    // G (G1, D2, B2, G3)
        };

        // Melodi Piano Sendu / Kotak Musik Misteri
        var pianoNotes = new (float time, float dur, float freq, float pan)[]
        {
            (0.8f, 1.8f, 523.25f, -0.15f), // C5
            (2.0f, 1.6f, 622.25f,  0.20f), // Eb5
            (3.2f, 1.6f, 587.33f, -0.10f), // D5

            (4.8f, 1.8f, 392.00f, -0.25f), // G4
            (6.2f, 2.2f, 415.30f,  0.25f), // Ab4

            (8.6f, 1.6f, 523.25f,  0.15f), // C5
            (9.8f, 1.4f, 349.23f, -0.20f), // F4
            (11.0f, 2.0f, 311.13f, 0.10f), // Eb4

            (12.8f, 1.6f, 293.66f, -0.20f), // D4
            (14.0f, 1.4f, 392.00f,  0.20f), // G4
            (15.0f, 2.2f, 493.88f,  0.0f)   // B4
        };

        for (int i = 0; i < totalSamples; i++)
        {
            float t = (float)i / sampleRate;
            int bar = Mathf.FloorToInt(t / 4.0f) % 4;
            float barT = t % 4.0f;

            // 1. TENSION PULSE / HEARTBEAT TICKS (Setiap 1.0 detik)
            float pulseT = t % 1.0f;
            float pulse = 0f;
            if (pulseT < 0.18f)
            {
                float decay = Mathf.Exp(-pulseT * 32f);
                // Sub-bass thud (52 Hz turun ke 36 Hz) menyerupai detak jam saku / degup jantung
                float sub = Mathf.Sin(2f * Mathf.PI * (52f - pulseT * 85f) * pulseT) * decay;
                pulse = sub * 0.35f;
            }

            // 2. CINEMATIC ORCHESTRAL STRING & CELLO SWELL
            float[] roots = cutsceneChords[bar];
            float stringL = 0f;
            float stringR = 0f;

            // Swell dramatis (crescendo lambat lalu decrescendo halus)
            float swell = Mathf.Sin((barT / 4.0f) * Mathf.PI);
            float swellGain = Mathf.Pow(swell, 0.7f) * 0.85f + 0.15f;

            for (int r = 0; r < roots.Length; r++)
            {
                float f = roots[r];
                // Paduan multi-osilator string dengan detuning lebar untuk kedalaman sinematik
                float osc1 = Mathf.Sin(2f * Mathf.PI * (f * 0.997f) * t);
                float osc2 = Mathf.Sin(2f * Mathf.PI * (f * 1.003f) * t);
                float osc3 = Mathf.Sin(2f * Mathf.PI * (f * 2.002f) * t) * 0.35f;

                float layerL = (osc1 * 0.65f + osc2 * 0.35f + osc3);
                float layerR = (osc1 * 0.35f + osc2 * 0.65f + osc3);

                float gain = (r == 0 ? 0.32f : 0.20f) * swellGain;
                stringL += layerL * gain;
                stringR += layerR * gain;
            }

            // 3. PIANO & MUSIC BOX SUSPENSE
            float pianoL = 0f;
            float pianoR = 0f;

            foreach (var note in pianoNotes)
            {
                float noteDt = t - note.time;
                if (noteDt >= 0f && noteDt < note.dur)
                {
                    float env = Mathf.Exp(-noteDt * 2.2f) * Mathf.Clamp01(noteDt / 0.003f);
                    // Suara tuts piano sendu (harmoni nada dasar + resonansi senar)
                    float tone = Mathf.Sin(2f * Mathf.PI * note.freq * noteDt) * 0.70f
                               + Mathf.Sin(2f * Mathf.PI * (note.freq * 2.0f) * noteDt) * 0.22f
                               + Mathf.Sin(2f * Mathf.PI * (note.freq * 3.0f) * noteDt) * 0.08f;

                    float noteGain = tone * env * 0.45f;
                    float pan = Mathf.Clamp(note.pan, -1f, 1f);
                    pianoL += noteGain * (0.5f - pan * 0.38f);
                    pianoR += noteGain * (0.5f + pan * 0.38f);
                }
            }

            float totalL = (pulse * 0.35f) + (stringL * 0.42f) + pianoL;
            float totalR = (pulse * 0.35f) + (stringR * 0.42f) + pianoR;

            // Seamless loop crossfade di 0.1 detik awal dan akhir
            float fadeEdge = 1f;
            if (t < 0.1f) fadeEdge = t / 0.1f;
            else if (t > duration - 0.1f) fadeEdge = (duration - t) / 0.1f;

            left[i] = totalL * fadeEdge;
            right[i] = totalR * fadeEdge;
        }

        SaveWavFile(filePath, left, right, sampleRate);
        Debug.Log($"[SoundtrackGenerator] Generated: {filePath}");
    }
    #endregion

    #region Helper Penulisan WAV Standar (16-bit PCM RIFF)
    private static void SaveWavFile(string filePath, float[] leftChannel, float[] rightChannel, int sampleRate)
    {
        int channels = (rightChannel != null) ? 2 : 1;
        int sampleCount = leftChannel.Length;
        int byteRate = sampleRate * channels * 2;
        short blockAlign = (short)(channels * 2);
        int subChunk2Size = sampleCount * channels * 2;
        int chunkSize = 36 + subChunk2Size;

        using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            // RIFF header
            bw.Write(new char[] { 'R', 'I', 'F', 'F' });
            bw.Write(chunkSize);
            bw.Write(new char[] { 'W', 'A', 'V', 'E' });

            // fmt subchunk
            bw.Write(new char[] { 'f', 'm', 't', ' ' });
            bw.Write(16); // 16 bytes for PCM format
            bw.Write((short)1); // PCM
            bw.Write((short)channels);
            bw.Write(sampleRate);
            bw.Write(byteRate);
            bw.Write(blockAlign);
            bw.Write((short)16); // 16 bits per sample

            // data subchunk
            bw.Write(new char[] { 'd', 'a', 't', 'a' });
            bw.Write(subChunk2Size);

            for (int i = 0; i < sampleCount; i++)
            {
                short sLeft = (short)Mathf.Clamp(leftChannel[i] * 32767f, -32768f, 32767f);
                bw.Write(sLeft);

                if (channels == 2)
                {
                    short sRight = (short)Mathf.Clamp(rightChannel[i] * 32767f, -32768f, 32767f);
                    bw.Write(sRight);
                }
            }
        }
    }
    #endregion
}
