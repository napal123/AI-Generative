using UnityEngine;
using UnityEditor;

/// <summary>
/// Custom Inspector & Editor Setup Tool untuk PlayerInteractionPromptUI.
/// Memudahkan pemasangan dan pengaturan sistem petunjuk interaksi di atas pemain
/// dengan sprite berbeda untuk: Ngobrol (NPC), Keluar Gerbong (Pintu), dan Interaksi Barang.
/// </summary>
[CustomEditor(typeof(PlayerInteractionPromptUI))]
public class PlayerInteractionPromptUIEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.HelpBox(
            "SISTEM UI INTERAKSI UNIVERSAL DI ATAS PEMAIN (KATEGORISASI SPRITE)\n\n" +
            "• Ngobrol (NPC)         : Menampilkan ikon balon obrolan emas [E] (Prompt_Talk_E.png).\n" +
            "• Keluar Gerbong (Pintu): Menampilkan ikon pintu gerbong & panah keluar [E] (Prompt_Door_E.png).\n" +
            "• Interaksi Barang      : Menampilkan ikon kaca pembesar & bintang [E] (Prompt_Item_E.png).\n\n" +
            "Ikon melayang tepat di atas kepala pemain, anti-terbalik saat pemain menghadap kiri, " +
            "dan otomatis menyembunyikan teks prompt lama pada objek.",
            MessageType.Info
        );
        EditorGUILayout.Space(4);

        DrawDefaultInspector();

        EditorGUILayout.Space(10);
        if (Application.isPlaying)
        {
            EditorGUILayout.LabelField("Playmode Quick Testing (Uji Coba Kategori)", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("🗣️ Test Ngobrol (NPC)", GUILayout.Height(28)))
            {
                PlayerInteractionPromptUI.ShowPrompt("Bicara", null, PlayerInteractionPromptUI.InteractionCategory.Talk);
            }
            if (GUILayout.Button("🚪 Test Keluar Gerbong", GUILayout.Height(28)))
            {
                PlayerInteractionPromptUI.ShowPrompt("Pindah Gerbong", null, PlayerInteractionPromptUI.InteractionCategory.Door);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("🔍 Test Interaksi Barang", GUILayout.Height(28)))
            {
                PlayerInteractionPromptUI.ShowPrompt("Periksa Barang", null, PlayerInteractionPromptUI.InteractionCategory.Item);
            }
            if (GUILayout.Button("❌ Sembunyikan Prompt", GUILayout.Height(28)))
            {
                PlayerInteractionPromptUI.HidePrompt();
            }
            EditorGUILayout.EndHorizontal();
        }
        else
        {
            if (GUILayout.Button("🔄 Muat Ulang Sprite Default Kategori", GUILayout.Height(30)))
            {
                PlayerInteractionPromptUI promptUI = (PlayerInteractionPromptUI)target;
                promptUI.LoadDefaultSpriteIfNeeded();
                EditorUtility.SetDirty(promptUI);
            }
        }
    }

    [MenuItem("Tools/🎯 Pasang UI Interaksi di Atas Pemain (Prompt UI)", priority = 10)]
    public static void SetupPlayerInteractionPrompt()
    {
        PlayerController2D player = Object.FindObjectOfType<PlayerController2D>();
        if (player == null)
        {
            EditorUtility.DisplayDialog(
                "Pemain Tidak Ditemukan",
                "Karakter pemain dengan komponen PlayerController2D tidak ditemukan di scene saat ini.",
                "OK"
            );
            return;
        }

        PlayerInteractionPromptUI promptUI = player.GetComponent<PlayerInteractionPromptUI>();
        if (promptUI == null)
        {
            promptUI = Undo.AddComponent<PlayerInteractionPromptUI>(player.gameObject);
        }

        SerializedObject so = new SerializedObject(promptUI);

        // Pasang sprite sesuai 3 kategori
        AssignSpriteIfEmpty(so, "talkPromptSprite", "Assets/Aset/Prompt_Talk_E.png");
        AssignSpriteIfEmpty(so, "doorPromptSprite", "Assets/Aset/Prompt_Door_E.png");
        AssignSpriteIfEmpty(so, "itemPromptSprite", "Assets/Aset/Prompt_Item_E.png");
        AssignSpriteIfEmpty(so, "defaultPromptSprite", "Assets/Aset/Prompt_Interact_E.png");

        so.ApplyModifiedProperties();

        Selection.activeGameObject = player.gameObject;
        EditorUtility.SetDirty(player.gameObject);

        EditorUtility.DisplayDialog(
            "Berhasil Memasang UI Interaksi!",
            "Komponen PlayerInteractionPromptUI telah berhasil dipasang pada karakter pemain '" + player.gameObject.name + "'!\n\n" +
            "3 Ikon Kategori Telah Terhubung:\n" +
            "1. 🗣️ Ngobrol (NPC)         -> Prompt_Talk_E.png\n" +
            "2. 🚪 Keluar Gerbong (Pintu) -> Prompt_Door_E.png\n" +
            "3. 🔍 Interaksi Barang       -> Prompt_Item_E.png\n\n" +
            "Sistem siap dimainkan!",
            "OK"
        );
    }

    private static void AssignSpriteIfEmpty(SerializedObject so, string propName, string assetPath)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop != null)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite != null)
            {
                prop.objectReferenceValue = sprite;
            }
        }
    }
}
