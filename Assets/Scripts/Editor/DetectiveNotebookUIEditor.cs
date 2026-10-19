using UnityEngine;
using UnityEditor;

/// <summary>
/// Custom Inspector & Editor Setup Tool untuk DetectiveNotebookUI.
/// Memudahkan pengaturan dan pengujian sistem Buku Catatan & Mini HUD Misi.
/// </summary>
[CustomEditor(typeof(DetectiveNotebookUI))]
public class DetectiveNotebookUIEditor : Editor
{
    [InitializeOnLoadMethod]
    private static void AutoSetupBookUI()
    {
        EditorApplication.delayCall += () =>
        {
            if (Application.isPlaying) return;

            DetectiveNotebookUI nb = Object.FindObjectOfType<DetectiveNotebookUI>();
            if (nb == null) return;

            SerializedObject so = new SerializedObject(nb);
            bool modified = SyncAssetProperties(so);

            GameObject modalObj = null;
            SerializedProperty rootProp = so.FindProperty("notebookModalRoot");
            if (rootProp != null && rootProp.objectReferenceValue != null)
            {
                modalObj = (GameObject)rootProp.objectReferenceValue;
            }

            bool needsRebuild = modalObj == null || modalObj.transform.Find("Book_Frame/ItemSlots_Container") == null;

            if (modified || needsRebuild)
            {
                so.ApplyModifiedProperties();
                nb.EnsureUIBuilt();
                EditorUtility.SetDirty(nb.gameObject);
                if (nb.gameObject.scene.IsValid())
                {
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(nb.gameObject.scene);
                    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(nb.gameObject.scene);
                }
            }
        };
    }

    private static bool SyncAssetProperties(SerializedObject so)
    {
        bool modified = false;

        SerializedProperty bgProp = so.FindProperty("bookBackgroundSprite");
        if (bgProp != null && bgProp.objectReferenceValue == null)
        {
            Sprite bg = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Buku_Quest_Item.png");
            if (bg != null) { bgProp.objectReferenceValue = bg; modified = true; }
        }

        SerializedProperty iconProp = so.FindProperty("notebookIcon");
        if (iconProp != null && iconProp.objectReferenceValue == null)
        {
            Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Icon_Notebook.png");
            if (icon != null) { iconProp.objectReferenceValue = icon; modified = true; }
        }

        SerializedProperty newsProp = so.FindProperty("newspaperIcon");
        if (newsProp != null && newsProp.objectReferenceValue == null)
        {
            Sprite news = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Petunjuk 1.png");
            if (news != null) { newsProp.objectReferenceValue = news; modified = true; }
        }

        SerializedProperty routeProp = so.FindProperty("routeCodeIcon");
        if (routeProp != null && routeProp.objectReferenceValue == null)
        {
            Sprite route = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Nomor Rute.png");
            if (route != null) { routeProp.objectReferenceValue = route; modified = true; }
        }

        SerializedProperty keyProp = so.FindProperty("keyIcon");
        if (keyProp != null && keyProp.objectReferenceValue == null)
        {
            Sprite key = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Key.png");
            if (key != null) { keyProp.objectReferenceValue = key; modified = true; }
        }

        SerializedProperty scissorProp = so.FindProperty("scissorIcon");
        if (scissorProp != null && scissorProp.objectReferenceValue == null)
        {
            Sprite scissor = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Gunting.png");
            if (scissor != null) { scissorProp.objectReferenceValue = scissor; modified = true; }
        }

        SerializedProperty flashProp = so.FindProperty("flashlightIcon");
        if (flashProp != null && flashProp.objectReferenceValue == null)
        {
            Sprite flash = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Senter.png");
            if (flash != null) { flashProp.objectReferenceValue = flash; modified = true; }
        }

        return modified;
    }

    public override void OnInspectorGUI()
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.HelpBox(
            "SISTEM BUKU CATATAN DETEKTIF (GRIMOIRE) & MINI HUD TARGET MISI\n\n" +
            "• Mini HUD (Pojok Kiri Atas): Menampilkan 1 baris target aktif yang otomatis berubah seiring alur game.\n" +
            "• Halaman Kiri (Item): Menampilkan 9 slot barang & bukti yang ditemukan dalam grid 3x3, serta kotak detail deskripsi di bawah.\n" +
            "• Halaman Kanan (Task): Tepat 4 slot misi dengan sistem FIFO Sliding Window (task yang sudah lama otomatis dibuang).\n" +
            "• Cross-Loop Memory: Bukti & catatan tetap diingat pemain meskipun waktu mengalami reset (Loop).",
            MessageType.Info
        );
        EditorGUILayout.Space(4);

        DrawDefaultInspector();

        EditorGUILayout.Space(10);
        DetectiveNotebookUI nb = (DetectiveNotebookUI)target;

        if (Application.isPlaying)
        {
            EditorGUILayout.LabelField("Playmode Quick Testing", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("📖 Buka Buku Catatan", GUILayout.Height(30)))
            {
                nb.OpenNotebook();
            }
            if (GUILayout.Button("✕ Tutup Buku Catatan", GUILayout.Height(30)))
            {
                nb.CloseNotebook();
            }
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("🔄 Perbarui Status Misi Sekarang", GUILayout.Height(28)))
            {
                nb.RefreshProgression();
            }
        }
        else
        {
            if (GUILayout.Button("🛠️ Bangun Ulang UI Prosedural (Buku_Quest_Item)", GUILayout.Height(30)))
            {
                SerializedObject so = new SerializedObject(nb);
                SyncAssetProperties(so);
                so.ApplyModifiedProperties();

                nb.EnsureUIBuilt();
                EditorUtility.SetDirty(nb);
                if (nb.gameObject.scene.IsValid())
                {
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(nb.gameObject.scene);
                }
            }
        }
    }

    [MenuItem("Tools/🕵️ Pasang Buku Catatan Detektif & Mini HUD (Task System)", priority = 11)]
    public static void SetupDetectiveNotebook()
    {
        DetectiveNotebookUI nb = Object.FindObjectOfType<DetectiveNotebookUI>();
        if (nb == null)
        {
            GameObject go = new GameObject("[DetectiveNotebook_Manager]");
            nb = Undo.AddComponent<DetectiveNotebookUI>(go);
        }

        SerializedObject so = new SerializedObject(nb);
        SyncAssetProperties(so);
        so.ApplyModifiedProperties();

        nb.EnsureUIBuilt();

        Selection.activeGameObject = nb.gameObject;
        EditorUtility.SetDirty(nb.gameObject);
        if (nb.gameObject.scene.IsValid())
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(nb.gameObject.scene);
        }

        EditorUtility.DisplayDialog(
            "Berhasil Memasang Sistem Misi & Buku Catatan!",
            "Sistem Buku Catatan Detektif & Mini HUD Target Misi telah berhasil dipasang di scene!\n\n" +
            "Fitur yang aktif:\n" +
            "• Desain Buku Grimoire (Buku_Quest_Item.png)\n" +
            "• Halaman Kiri (Item): 9 slot item bukti & deskripsi detail\n" +
            "• Halaman Kanan (Task): 4 slot task dengan sistem FIFO sliding window\n" +
            "• Tombol Tutup pada Pita Merah [X] di pojok kanan atas buku\n" +
            "• Mini HUD di pojok kiri atas [TAB / Q]",
            "OK"
        );
    }
}
