using UnityEngine;
using UnityEditor;

/// <summary>
/// Custom Inspector untuk ItemPopupUI.
/// Menyediakan tombol kontrol praktis 1-klik untuk menampilkan / menyembunyikan
/// Panel Pop-up Barang di Scene View saat Edit Mode agar developer bisa menata layout manual dengan mudah!
/// </summary>
[CustomEditor(typeof(ItemPopupUI))]
public class ItemPopupUIEditor : Editor
{
    public override void OnInspectorGUI()
    {
        ItemPopupUI popup = (ItemPopupUI)target;

        EditorGUILayout.Space(8);

        EditorGUILayout.HelpBox(
            "📦 KONTROL TATA LETAK POP-UP BARANG (EDIT MODE)\n\n" +
            "• Klik tombol hijau di bawah untuk MEMUNCULKAN panel pop-up barang & petunjuk di Scene View.\n" +
            "• Anda bisa langsung menggeser posisi gambar (Item_Icon), teks judul (Title_Text), atau deskripsi (Desc_Text) dengan Rect Tool (T).\n" +
            "• Saat game dimainkan (Play Mode), pop-up akan otomatis tersembunyi hingga pemain berinteraksi dengan barang.",
            MessageType.Info);

        EditorGUILayout.Space(4);

        bool isVisible = popup.PopupPanel != null && popup.PopupPanel.activeSelf;

        // Tombol Show / Hide
        if (isVisible)
        {
            GUI.backgroundColor = new Color(1f, 0.45f, 0.45f);
            if (GUILayout.Button("🙈 SEMBUNYIKAN POP-UP DARI SCENE", GUILayout.Height(36)))
            {
                popup.HideInScene();
            }
        }
        else
        {
            GUI.backgroundColor = new Color(0.25f, 0.85f, 0.35f);
            if (GUILayout.Button("👁️ TAMPILKAN POP-UP DI SCENE (UNTUK DIEDIT)", GUILayout.Height(38)))
            {
                popup.ShowInScene();
            }
        }

        GUI.backgroundColor = new Color(0.3f, 0.7f, 1f);
        if (GUILayout.Button("🔨 RAKIT / RESET POSISI PLACEHOLDER POP-UP", GUILayout.Height(28)))
        {
            popup.BuildUIPanelAutomatically();
            popup.ShowInScene();
        }

        if (isVisible && popup.PopupPanel != null)
        {
            GUI.backgroundColor = new Color(1f, 0.85f, 0.3f);
            if (GUILayout.Button("🎯 FOCUS SCENE VIEW KE PANEL BARANG [F]", GUILayout.Height(26)))
            {
                Selection.activeGameObject = popup.PopupPanel;
                SceneView.lastActiveSceneView?.FrameSelected();
            }

            if (popup.ItemIconImage != null)
            {
                GUI.backgroundColor = new Color(0.4f, 0.85f, 1f);
                if (GUILayout.Button("🎯 FOCUS KE GAMBAR IKON BARANG (ITEM_ICON) [F]", GUILayout.Height(26)))
                {
                    Selection.activeGameObject = popup.ItemIconImage.gameObject;
                    SceneView.lastActiveSceneView?.FrameSelected();
                }
            }
        }

        GUI.backgroundColor = Color.white;
        EditorGUILayout.Space(10);

        // Render Inspector Bawaan
        DrawDefaultInspector();
    }
}
