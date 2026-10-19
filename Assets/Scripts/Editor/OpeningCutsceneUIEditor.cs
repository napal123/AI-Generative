using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// Custom Inspector & Setup Tool untuk OpeningCutsceneUI.
/// </summary>
[CustomEditor(typeof(OpeningCutsceneUI))]
public class OpeningCutsceneUIEditor : Editor
{
    [InitializeOnLoadMethod]
    private static void AutoSetupCutsceneAssets()
    {
        EditorApplication.delayCall += () =>
        {
            if (Application.isPlaying) return;

            OpeningCutsceneUI cs = Object.FindObjectOfType<OpeningCutsceneUI>();
            if (cs == null)
            {
                GameObject go = new GameObject("[OpeningCutscene_Manager]");
                cs = Undo.AddComponent<OpeningCutsceneUI>(go);
            }

            SerializedObject so = new SerializedObject(cs);
            bool modified = SyncPanelSprites(so);

            GameObject cutsceneRoot = null;
            SerializedProperty rootProp = so.FindProperty("cutsceneRoot");
            if (rootProp != null && rootProp.objectReferenceValue != null)
            {
                cutsceneRoot = (GameObject)rootProp.objectReferenceValue;
            }

            bool needsRebuild = cutsceneRoot == null || cutsceneRoot.transform.Find("DialogueBox_Container") == null;

            if (modified || needsRebuild)
            {
                so.ApplyModifiedProperties();
                cs.EnsureUIBuilt();
                EditorUtility.SetDirty(cs.gameObject);
                if (cs.gameObject.scene.IsValid())
                {
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cs.gameObject.scene);
                    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cs.gameObject.scene);
                }
            }
        };
    }

    private static bool SyncPanelSprites(SerializedObject so)
    {
        SerializedProperty panelsProp = so.FindProperty("panels");
        if (panelsProp == null) return false;

        bool modified = false;

        string[] assetPaths = new string[]
        {
            "Assets/Aset/Cutscene/Cutscene_Panel_1.jpg",
            "Assets/Aset/Cutscene/Cutscene_Panel_2.jpg",
            "Assets/Aset/Cutscene/Cutscene_Panel_3.jpg"
        };

        string[] panelNames = new string[]
        {
            "Panel 1: Karakter Terbangun",
            "Panel 2: Cek Waktu (Pukul 11:00)",
            "Panel 3: Berdiri & Siap Eksplorasi"
        };

        string[] dialogues = new string[]
        {
            "Aneh... rasanya aku sudah tertidur lama sekali...",
            "Jam 11:00 lagi? Kenapa keretanya tidak sampai-sampai?",
            "Aku harus mencari tahu apa yang terjadi di kereta ini."
        };

        if (panelsProp.arraySize < 3)
        {
            panelsProp.arraySize = 3;
            modified = true;
        }

        for (int i = 0; i < 3; i++)
        {
            SerializedProperty element = panelsProp.GetArrayElementAtIndex(i);
            SerializedProperty nameProp = element.FindPropertyRelative("panelName");
            SerializedProperty imgProp = element.FindPropertyRelative("illustration");
            SerializedProperty spkProp = element.FindPropertyRelative("speakerName");
            SerializedProperty diaProp = element.FindPropertyRelative("dialogueText");

            if (nameProp != null && string.IsNullOrEmpty(nameProp.stringValue))
            {
                nameProp.stringValue = panelNames[i];
                modified = true;
            }

            if (imgProp != null && imgProp.objectReferenceValue == null)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(assetPaths[i]);
                if (s != null)
                {
                    imgProp.objectReferenceValue = s;
                    modified = true;
                }
            }

            if (spkProp != null && string.IsNullOrEmpty(spkProp.stringValue))
            {
                spkProp.stringValue = "Karakter Utama";
                modified = true;
            }

            if (diaProp != null && string.IsNullOrEmpty(diaProp.stringValue))
            {
                diaProp.stringValue = dialogues[i];
                modified = true;
            }
        }

        return modified;
    }

    public override void OnInspectorGUI()
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.HelpBox(
            "SISTEM OPENING CUTSCENE SINEMATIK (3 PANEL)\n\n" +
            "• Panel 1: Karakter Terbangun di atas kursi busa gerbong (\"Aneh... rasanya aku sudah tertidur lama sekali...\")\n" +
            "• Panel 2: Cek Waktu jam saku 11:00 (\"Jam 11:00 lagi? Kenapa keretanya tidak sampai-sampai?\")\n" +
            "• Panel 3: Berdiri & Siap Eksplorasi (\"Aku harus mencari tahu apa yang terjadi di kereta ini.\")\n\n" +
            "• Mengetik otomatis dengan typewriter, Ken Burns zoom lembut, fade layar hitam halus, serta tombol lewati [ESC].",
            MessageType.Info
        );
        EditorGUILayout.Space(4);

        DrawDefaultInspector();

        EditorGUILayout.Space(10);
        OpeningCutsceneUI cs = (OpeningCutsceneUI)target;

        if (Application.isPlaying)
        {
            EditorGUILayout.LabelField("Playmode Controls", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("🎬 Putar Ulang Cutscene", GUILayout.Height(32)))
            {
                cs.PlayCutscene();
            }
            if (GUILayout.Button("⏭️ Lewati Cutscene (Skip)", GUILayout.Height(32)))
            {
                cs.SkipCutscene();
            }
            EditorGUILayout.EndHorizontal();
        }
        else
        {
            if (GUILayout.Button("🛠️ Bangun / Perbarui UI Cutscene", GUILayout.Height(30)))
            {
                SerializedObject so = new SerializedObject(cs);
                SyncPanelSprites(so);
                so.ApplyModifiedProperties();

                cs.EnsureUIBuilt();
                EditorUtility.SetDirty(cs);
                if (cs.gameObject.scene.IsValid())
                {
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cs.gameObject.scene);
                    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cs.gameObject.scene);
                }
            }
        }
    }

    [MenuItem("Tools/🎬 Pasang Sistem Opening Cutscene", priority = 10)]
    public static void SetupOpeningCutscene()
    {
        OpeningCutsceneUI cs = Object.FindObjectOfType<OpeningCutsceneUI>();
        if (cs == null)
        {
            GameObject go = new GameObject("[OpeningCutscene_Manager]");
            cs = Undo.AddComponent<OpeningCutsceneUI>(go);
        }

        SerializedObject so = new SerializedObject(cs);
        SyncPanelSprites(so);
        so.ApplyModifiedProperties();

        cs.EnsureUIBuilt();

        Selection.activeGameObject = cs.gameObject;
        EditorUtility.SetDirty(cs.gameObject);
        if (cs.gameObject.scene.IsValid())
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cs.gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cs.gameObject.scene);
        }

        EditorUtility.DisplayDialog(
            "Berhasil Memasang Opening Cutscene!",
            "Sistem Opening Cutscene 3 Panel telah berhasil dipasang di scene!\n\n" +
            "Panel yang aktif:\n" +
            "1. Panel 1: Karakter Terbangun di atas kursi busa gerbong\n" +
            "2. Panel 2: Cek Waktu (Close-up jam saku 11:00)\n" +
            "3. Panel 3: Berdiri & Siap Eksplorasi di lorong gerbong\n\n" +
            "Cutscene akan otomatis diputar saat game dimulai sebelum kontrol pemain dibuka.",
            "OK"
        );
    }
}
