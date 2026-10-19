#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

/// <summary>
/// Tool Editor untuk memasang sistem latar belakang bergerak (Moving Train Background)
/// ke dalam Scene secara instan dan rapi dengan 1 klik.
/// </summary>
public static class MovingTrainBackgroundEditor
{
    [InitializeOnLoadMethod]
    private static void AutoEnsureOnLoad()
    {
        EditorApplication.delayCall += () =>
        {
            if (Application.isPlaying) return;
            var activeScene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            if (activeScene.isLoaded && (activeScene.name == "SampleScene" || string.IsNullOrEmpty(activeScene.name)))
            {
                if (Object.FindObjectOfType<MovingTrainBackground>() == null)
                {
                    SetupMovingBackground();
                }
            }
        };
    }

    [MenuItem("Tools/🚂 Pasang Background Bergerak (Moving Train Scenery) ke Scene", false, 15)]
    public static void SetupMovingBackground()
    {
        MovingTrainBackground bg = Object.FindObjectOfType<MovingTrainBackground>();
        GameObject bgObj;

        if (bg == null)
        {
            bgObj = new GameObject("MovingTrainBackground");
            bg = bgObj.AddComponent<MovingTrainBackground>();
            Undo.RegisterCreatedObjectUndo(bgObj, "Create MovingTrainBackground");
            Debug.Log("[MovingTrainBackgroundEditor] Objek MovingTrainBackground baru dibuat di Scene.");
        }
        else
        {
            bgObj = bg.gameObject;
        }

        // Cari dan pasang sprite Background_Kereta_Bergerak.png
        Sprite scenery = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Background_Kereta_Bergerak.png");
        if (scenery == null)
        {
            scenery = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Background_Kereta_Bergerak_Original.png");
        }

        SerializedObject so = new SerializedObject(bg);
        if (scenery != null)
        {
            so.FindProperty("scenerySprite").objectReferenceValue = scenery;
        }

        so.FindProperty("scrollSpeed").floatValue = 7.0f;
        so.FindProperty("sliceCount").intValue = 4;
        so.FindProperty("scaleMultiplier").floatValue = 1.4f;
        so.FindProperty("verticalOffset").floatValue = 0.5f;
        so.FindProperty("sortingLayerName").stringValue = "Default";
        so.FindProperty("sortingOrder").intValue = -10;
        so.FindProperty("enableTrackSway").boolValue = true;
        so.FindProperty("swayFrequency").floatValue = 7.5f;
        so.FindProperty("swayAmplitude").floatValue = 0.025f;
        so.ApplyModifiedProperties();

        bg.SetupSlices();
        EditorUtility.SetDirty(bgObj);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

        Debug.Log("[MovingTrainBackgroundEditor] Sistem Moving Train Background berhasil dipasang dan dikonfigurasi di Scene!");
    }
}
#endif
