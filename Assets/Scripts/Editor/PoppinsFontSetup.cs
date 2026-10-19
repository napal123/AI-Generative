using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using TMPro;

[InitializeOnLoad]
public static class PoppinsFontSetup
{
    private const string FontFolder = "Assets/Font/Poppins";
    private const string DoneKey = "PoppinsFontSetup_Completed_v1";

    static PoppinsFontSetup()
    {
        EditorApplication.delayCall += CheckAndRunSetup;
    }

    private static void CheckAndRunSetup()
    {
        if (!SessionState.GetBool(DoneKey, false))
        {
            SetupPoppinsFontFamily();
            SessionState.SetBool(DoneKey, true);
        }
    }

    [MenuItem("Tools/🔤 Setup Poppins Font Family (Langkah 1 - 3)", false, 50)]
    public static void SetupPoppinsFontFamily()
    {
        Debug.Log("[PoppinsSetup] Memulai proses setup font Poppins (Langkah 1 s/d 3)...");

        // 1. LANGKAH 1: Buat Font Asset SDF untuk varian utama
        TMP_FontAsset regularSDF = GetOrCreateFontAsset("Poppins-Regular");
        TMP_FontAsset boldSDF = GetOrCreateFontAsset("Poppins-Bold");
        TMP_FontAsset italicSDF = GetOrCreateFontAsset("Poppins-Italic");
        TMP_FontAsset boldItalicSDF = GetOrCreateFontAsset("Poppins-BoldItalic");
        TMP_FontAsset semiBoldSDF = GetOrCreateFontAsset("Poppins-SemiBold");
        TMP_FontAsset semiBoldItalicSDF = GetOrCreateFontAsset("Poppins-SemiBoldItalic");

        if (regularSDF == null)
        {
            Debug.LogError("[PoppinsSetup] Gagal menemukan atau membuat Poppins-Regular SDF!");
            return;
        }

        // 2. LANGKAH 2: Hubungkan Font Weights (Font Family) pada Poppins-Regular SDF
        SerializedObject regSO = new SerializedObject(regularSDF);
        SerializedProperty weightTableProp = regSO.FindProperty("m_FontWeightTable");

        if (weightTableProp != null && weightTableProp.isArray)
        {
            while (weightTableProp.arraySize < 10)
            {
                weightTableProp.InsertArrayElementAtIndex(weightTableProp.arraySize);
            }

            // Index 4: 400 - Normal (Regular)
            SetWeightPair(weightTableProp, 4, regularSDF, italicSDF);

            // Index 6: 600 - SemiBold
            if (semiBoldSDF != null)
            {
                SetWeightPair(weightTableProp, 6, semiBoldSDF, semiBoldItalicSDF ?? italicSDF);
            }

            // Index 7: 700 - Bold
            if (boldSDF != null)
            {
                SetWeightPair(weightTableProp, 7, boldSDF, boldItalicSDF ?? italicSDF);
            }

            regSO.ApplyModifiedProperties();
            EditorUtility.SetDirty(regularSDF);
            Debug.Log("[PoppinsSetup] Langkah 2 Berhasil: Font Weights (Regular, SemiBold, Bold, Italic) telah terhubung ke Poppins-Regular SDF.");
        }
        else
        {
            Debug.LogWarning("[PoppinsSetup] Properti m_FontWeightTable tidak ditemukan pada Poppins-Regular SDF.");
        }

        // 3. LANGKAH 3: Jadikan Default Font Asset di TMP Settings
        TMP_Settings tmpSettings = Resources.Load<TMP_Settings>("TMP Settings");
        if (tmpSettings == null)
        {
            tmpSettings = AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
        }

        if (tmpSettings != null)
        {
            SerializedObject settingsSO = new SerializedObject(tmpSettings);
            SerializedProperty defaultFontProp = settingsSO.FindProperty("m_defaultFontAsset");
            if (defaultFontProp != null)
            {
                defaultFontProp.objectReferenceValue = regularSDF;
                settingsSO.ApplyModifiedProperties();
                EditorUtility.SetDirty(tmpSettings);
                Debug.Log("[PoppinsSetup] Langkah 3 Berhasil: Poppins-Regular SDF telah diatur sebagai Default Font Asset di Project Settings TextMesh Pro!");
            }
        }
        else
        {
            Debug.LogWarning("[PoppinsSetup] File TMP Settings.asset tidak ditemukan di Resources.");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("<color=green><b>[PoppinsSetup] SUKSES PENUH!</b></color> Langkah 1 sampai 3 telah selesai 100%. Poppins kini siap digunakan di seluruh game.");
    }

    [MenuItem("Tools/🎨 Terapkan Font Poppins ke Seluruh Teks di Scene", false, 51)]
    public static void ApplyPoppinsToAllSceneTexts()
    {
        TMP_FontAsset regularSDF = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{FontFolder}/Poppins-Regular SDF.asset");
        if (regularSDF == null)
        {
            SetupPoppinsFontFamily();
            regularSDF = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{FontFolder}/Poppins-Regular SDF.asset");
        }

        if (regularSDF == null)
        {
            Debug.LogError("[PoppinsSetup] Gagal memuat Poppins-Regular SDF!");
            return;
        }

        int count = 0;
        foreach (TMP_Text txt in Object.FindObjectsOfType<TMP_Text>(true))
        {
            Undo.RecordObject(txt, "Apply Poppins Font");
            txt.font = regularSDF;
            EditorUtility.SetDirty(txt);
            count++;
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
        );

        Debug.Log($"<color=green><b>[PoppinsSetup]</b></color> Berhasil menerapkan Poppins ke {count} komponen teks di Scene!");
    }

    private static void SetWeightPair(SerializedProperty tableProp, int index, TMP_FontAsset regular, TMP_FontAsset italic)
    {
        SerializedProperty pair = tableProp.GetArrayElementAtIndex(index);
        SerializedProperty regProp = pair.FindPropertyRelative("regularTypeface");
        SerializedProperty itaProp = pair.FindPropertyRelative("italicTypeface");

        if (regProp != null) regProp.objectReferenceValue = regular;
        if (itaProp != null) itaProp.objectReferenceValue = italic;
    }

    private static TMP_FontAsset GetOrCreateFontAsset(string fontName)
    {
        string targetAssetPath = $"{FontFolder}/{fontName} SDF.asset";
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(targetAssetPath);
        if (existing != null)
        {
            return existing;
        }

        string sourceFontPath = $"{FontFolder}/{fontName}.ttf";
        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(sourceFontPath);
        if (sourceFont == null)
        {
            Debug.LogWarning($"[PoppinsSetup] File TTF sumber '{sourceFontPath}' tidak ditemukan.");
            return null;
        }

        // Gunakan method resmi TextMeshPro untuk membuat TMP_FontAsset
        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont);
        if (fontAsset == null)
        {
            Debug.LogWarning($"[PoppinsSetup] Gagal membuat TMP_FontAsset untuk '{fontName}'.");
            return null;
        }

        fontAsset.name = $"{fontName} SDF";
        AssetDatabase.CreateAsset(fontAsset, targetAssetPath);

        if (fontAsset.material != null)
        {
            fontAsset.material.name = $"{fontName} Atlas Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }

        if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0 && fontAsset.atlasTextures[0] != null)
        {
            fontAsset.atlasTextures[0].name = $"{fontName} Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
        }

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();

        Debug.Log($"[PoppinsSetup] Berhasil membuat SDF Font Asset: {targetAssetPath}");
        return fontAsset;
    }
}
