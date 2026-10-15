using UnityEngine;
using UnityEditor;

/// <summary>
/// Custom Inspector untuk InventoryUI.
/// Menyediakan tombol kontrol 1-klik untuk menampilkan / menyembunyikan
/// nampan barang (Items_Tray) beserta contoh slot barang di Scene View
/// agar developer bisa menata posisi, ukuran, dan gambar tampilannya dengan mudah!
/// </summary>
[CustomEditor(typeof(InventoryUI))]
public class InventoryUIEditor : Editor
{
    public override void OnInspectorGUI()
    {
        InventoryUI inv = (InventoryUI)target;

        EditorGUILayout.Space(8);

        EditorGUILayout.HelpBox(
            "🎒 KONTROL TATA LETAK INVENTARIS / ITEMS TRAY (EDIT MODE)\n\n" +
            "• Klik tombol hijau di bawah untuk MEMUNCULKAN nampan barang (Items_Tray) beserta contoh slot barang di Scene View.\n" +
            "• Anda bisa langsung menggeser posisi nampan, mengubah ukuran, atau mengganti warna/gambar latar belakangnya dengan Rect Tool (T).\n" +
            "• Saat game dimainkan (Play Mode), preview contoh barang akan otomatis dibersihkan secara bersih.",
            MessageType.Info);

        EditorGUILayout.Space(4);

        bool hasPreview = inv.ItemsContainer != null && inv.ItemsContainer.childCount > 0;

        // Tombol Show / Hide Preview
        if (hasPreview)
        {
            GUI.backgroundColor = new Color(1f, 0.45f, 0.45f);
            if (GUILayout.Button("🙈 BERSIHKAN / SEMBUNYIKAN PREVIEW ITEMS TRAY", GUILayout.Height(36)))
            {
                inv.HidePreviewInScene();
            }
        }
        else
        {
            GUI.backgroundColor = new Color(0.25f, 0.85f, 0.35f);
            if (GUILayout.Button("👁️ TAMPILKAN PREVIEW ITEMS TRAY DI SCENE (UNTUK DIEDIT)", GUILayout.Height(38)))
            {
                inv.ShowTrayInScene();
            }
        }

        if (inv.ItemsContainer != null)
        {
            GUI.backgroundColor = new Color(1f, 0.85f, 0.3f);
            if (GUILayout.Button("🎯 FOCUS SCENE VIEW KE ITEMS TRAY [F]", GUILayout.Height(26)))
            {
                Selection.activeGameObject = inv.ItemsContainer.gameObject;
                SceneView.lastActiveSceneView?.FrameSelected();
            }
        }

        if (inv.ToggleBagButton != null)
        {
            GUI.backgroundColor = new Color(0.4f, 0.8f, 1f);
            if (GUILayout.Button("🎯 FOCUS KE TOMBOL TAS (BAG BUTTON) [F]", GUILayout.Height(26)))
            {
                Selection.activeGameObject = inv.ToggleBagButton.gameObject;
                SceneView.lastActiveSceneView?.FrameSelected();
            }
        }

        GUI.backgroundColor = Color.white;
        EditorGUILayout.Space(10);

        // Render Inspector bawaan
        DrawDefaultInspector();
    }
}
