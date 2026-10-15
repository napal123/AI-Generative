using UnityEngine;
using UnityEditor;

/// <summary>
/// Custom Inspector untuk NPCDialogueUI.
/// Menyediakan tombol kontrol 1-klik untuk menampilkan / menyembunyikan
/// UI Dialog di Scene View saat Edit Mode agar developer bisa menata layout dengan mudah!
/// </summary>
[CustomEditor(typeof(NPCDialogueUI))]
public class NPCDialogueUIEditor : Editor
{
    public override void OnInspectorGUI()
    {
        NPCDialogueUI dialogue = (NPCDialogueUI)target;

        EditorGUILayout.Space(8);

        EditorGUILayout.HelpBox(
            "🎛️ KONTROL TATA LETAK UI DIALOG (EDIT MODE)\n\n" +
            "• Klik tombol hijau di bawah untuk MEMUNCULKAN kotak dialog & potret karakter di Scene View.\n" +
            "• Anda bisa langsung menggeser posisi, mengatur ukuran, atau mengubah warna elemen sesuka hati dengan Rect Tool (T).\n" +
            "• Saat game dimainkan (Play Mode), UI dialog akan otomatis tertutup sendiri hingga pemain mengajak bicara NPC.",
            MessageType.Info);

        EditorGUILayout.Space(4);

        bool isVisible = dialogue.DialogueRoot != null && dialogue.DialogueRoot.activeSelf;

        // Tombol Show / Hide
        if (isVisible)
        {
            GUI.backgroundColor = new Color(1f, 0.45f, 0.45f);
            if (GUILayout.Button("🙈 SEMBUNYIKAN UI DIALOG DARI SCENE", GUILayout.Height(36)))
            {
                dialogue.HideInScene();
            }
        }
        else
        {
            GUI.backgroundColor = new Color(0.25f, 0.85f, 0.35f);
            if (GUILayout.Button("👁️ TAMPILKAN UI DI SCENE (UNTUK DIEDIT)", GUILayout.Height(38)))
            {
                dialogue.ShowInScene();
            }
        }

        GUI.backgroundColor = new Color(0.3f, 0.7f, 1f);
        if (GUILayout.Button("🔨 RAKIT / RESET POSISI UI KE SCENE", GUILayout.Height(28)))
        {
            dialogue.BuildUIAutomatically();
            dialogue.ShowInScene();
        }

        if (isVisible && dialogue.DialogueBoxBg != null)
        {
            GUI.backgroundColor = new Color(1f, 0.85f, 0.3f);
            if (GUILayout.Button("🎯 FOCUS SCENE VIEW KE KOTAK DIALOG [F]", GUILayout.Height(26)))
            {
                Selection.activeGameObject = dialogue.DialogueBoxBg.gameObject;
                SceneView.lastActiveSceneView?.FrameSelected();
            }
        }

        GUI.backgroundColor = Color.white;
        EditorGUILayout.Space(10);

        // Render Inspector Bawaan
        DrawDefaultInspector();
    }
}
