using UnityEngine;
using UnityEditor;

/// <summary>
/// Custom Inspector & Setup Tool untuk GameEndingUI (4-Panel Ending Cutscene).
/// </summary>
[CustomEditor(typeof(GameEndingUI))]
public class GameEndingUIEditor : Editor
{
    [InitializeOnLoadMethod]
    private static void AutoSetupEndingAssets()
    {
        EditorApplication.delayCall += () =>
        {
            if (Application.isPlaying) return;

            GameEndingUI endingUI = Object.FindObjectOfType<GameEndingUI>();
            if (endingUI == null) return;

            SerializedObject so = new SerializedObject(endingUI);
            bool modified = SyncEndingPanelSprites(so);

            GameObject endingRoot = null;
            SerializedProperty rootProp = so.FindProperty("endingRoot");
            if (rootProp != null && rootProp.objectReferenceValue != null)
            {
                endingRoot = (GameObject)rootProp.objectReferenceValue;
            }

            bool needsRebuild = endingRoot == null || endingRoot.transform.Find("TheEnd_Card") == null;

            if (modified || needsRebuild)
            {
                so.ApplyModifiedProperties();
                endingUI.EnsureUIBuilt();
                EditorUtility.SetDirty(endingUI.gameObject);
                if (endingUI.gameObject.scene.IsValid())
                {
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(endingUI.gameObject.scene);
                    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(endingUI.gameObject.scene);
                }
            }
        };
    }

    private static bool SyncEndingPanelSprites(SerializedObject so)
    {
        SerializedProperty panelsProp = so.FindProperty("panels");
        if (panelsProp == null) return false;

        bool modified = false;

        string[] assetPaths = new string[]
        {
            "Assets/Aset/Cutscene/Ending_Panel_1.jpg",
            "Assets/Aset/Cutscene/Ending_Panel_2.jpg",
            "Assets/Aset/Cutscene/Ending_Panel_3.jpg",
            "Assets/Aset/Cutscene/Ending_Panel_4.jpg"
        };

        string[] panelNames = new string[]
        {
            "Panel 1: Penemuan Masinis & Anomali",
            "Panel 2: Close-Up Arloji Anomali",
            "Panel 3: Memutus Loop & Masinis Terbangun",
            "Panel 4: Menembus Batas Waktu (Tamat)"
        };

        string[] dialogues = new string[]
        {
            "Masinisnya tertidur pulas... Tapi benda apa yang bercahaya di panel kontrol itu?",
            "Ini dia! Jam anomali ini yang mengunci pikiran masinis dan memutar balik waktu kereta!",
            "Sudah kupotong! Pak Masinis, bangun! Cepat tarik tuas remnya!",
            "Pukul 00:01... Siklusnya terputus. Kita akhirnya sampai."
        };

        string[] badges = new string[]
        {
            "",
            "",
            "",
            "00:01 WIB - LOOP DIBERHENTIKAN"
        };

        if (panelsProp.arraySize < 4)
        {
            panelsProp.arraySize = 4;
            modified = true;
        }

        for (int i = 0; i < 4; i++)
        {
            SerializedProperty element = panelsProp.GetArrayElementAtIndex(i);
            SerializedProperty titleProp = element.FindPropertyRelative("panelTitle");
            SerializedProperty imgProp = element.FindPropertyRelative("illustration");
            SerializedProperty spkProp = element.FindPropertyRelative("speakerName");
            SerializedProperty diaProp = element.FindPropertyRelative("dialogueText");
            SerializedProperty badgeProp = element.FindPropertyRelative("timeBadgeText");

            if (titleProp != null && string.IsNullOrEmpty(titleProp.stringValue))
            {
                titleProp.stringValue = panelNames[i];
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

            if (badgeProp != null && string.IsNullOrEmpty(badgeProp.stringValue))
            {
                badgeProp.stringValue = badges[i];
                modified = true;
            }
        }

        return modified;
    }

    public override void OnInspectorGUI()
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.HelpBox(
            "SISTEM ENDING CUTSCENE SINEMATIK (4 PANEL)\n\n" +
            "• Panel 1: Penemuan Masinis & Anomali di ruang kendali\n" +
            "• Panel 2: Close-up Arloji Anomali sumber pemutarbalik waktu\n" +
            "• Panel 3: Memotong kabel anomali dengan gunting, masinis terbangun\n" +
            "• Panel 4: Kereta melaju ke stasiun fajar (Badge 00:01 WIB) & Layar Tamat\n\n" +
            "• Menggantikan teks narasi lama dengan presentasi sinematik Visual Novel.",
            MessageType.Info
        );
        EditorGUILayout.Space(4);

        DrawDefaultInspector();

        EditorGUILayout.Space(10);
        GameEndingUI endingUI = (GameEndingUI)target;

        if (Application.isPlaying)
        {
            EditorGUILayout.LabelField("Playmode Quick Testing", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("🎬 Uji Ending Cutscene", GUILayout.Height(32)))
            {
                endingUI.TriggerEndingSequence();
            }
            if (GUILayout.Button("⏭️ Lompat ke Layar Tamat", GUILayout.Height(32)))
            {
                endingUI.SkipToTheEndCard();
            }
            EditorGUILayout.EndHorizontal();
        }
        else
        {
            if (GUILayout.Button("🛠️ Bangun / Perbarui UI Ending Cutscene", GUILayout.Height(30)))
            {
                SerializedObject so = new SerializedObject(endingUI);
                SyncEndingPanelSprites(so);
                so.ApplyModifiedProperties();

                endingUI.EnsureUIBuilt();
                EditorUtility.SetDirty(endingUI);
                if (endingUI.gameObject.scene.IsValid())
                {
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(endingUI.gameObject.scene);
                    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(endingUI.gameObject.scene);
                }
            }
        }
    }

    [MenuItem("Tools/🏆 Pasang Sistem Ending Cutscene (4 Panel)", priority = 12)]
    public static void SetupGameEndingCutscene()
    {
        GameEndingUI endingUI = Object.FindObjectOfType<GameEndingUI>();
        if (endingUI == null)
        {
            GameObject go = new GameObject("[GameEnding_Manager]");
            endingUI = Undo.AddComponent<GameEndingUI>(go);
        }

        SerializedObject so = new SerializedObject(endingUI);
        SyncEndingPanelSprites(so);
        so.ApplyModifiedProperties();

        endingUI.EnsureUIBuilt();

        Selection.activeGameObject = endingUI.gameObject;
        EditorUtility.SetDirty(endingUI.gameObject);
        if (endingUI.gameObject.scene.IsValid())
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(endingUI.gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(endingUI.gameObject.scene);
        }

        EditorUtility.DisplayDialog(
            "Berhasil Memasang Ending Cutscene!",
            "Sistem Ending Cutscene 4 Panel telah berhasil dipasang di scene!\n\n" +
            "Panel yang aktif:\n" +
            "1. Panel 1: Penemuan Masinis & Anomali di panel kontrol\n" +
            "2. Panel 2: Close-Up Arloji Anomali\n" +
            "3. Panel 3: Memutus Loop & Masinis Terbangun\n" +
            "4. Panel 4: Menembus Batas Waktu (Tamat 00:01 WIB)\n\n" +
            "Teks narasi lama telah digantikan dengan cutscene visual novel sinematik.",
            "OK"
        );
    }
}
