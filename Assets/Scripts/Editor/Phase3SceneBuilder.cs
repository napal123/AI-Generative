#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using TMPro;

/// <summary>
/// Tool Editor untuk merakit dan mengintegrasikan seluruh elemen Fase 3 ke Scene:
/// 1. EngineDoor_Object (Objek pintu baja Ruang Kendali Masinis di ujung kanan Gerbong 2)
/// 2. EngineLockMinigameUI (Pop-up modal Mini-Game 2: Putar Silinder Kunci Masinis di Canvas)
/// 3. GameEndingUI (Layar Kemenangan & Pemecahan Time-Loop Kereta di Canvas)
/// Posisi dapat digeser dan disesuaikan manual oleh pengguna kapan saja di Scene View.
/// </summary>
public static class Phase3SceneBuilder
{
    [MenuItem("Tools/🚂 Fase 3: Pasang Pintu Masinis, Minigame Kunci, & Ending UI", false, 22)]
    public static void SetupPhase3Objects()
    {
        // -------------------------------------------------------------
        // 1. CARI GERBONG 2
        // -------------------------------------------------------------
        Transform gerbong2Tr = null;
        foreach (var c in Object.FindObjectsOfType<TrainCarriage>())
        {
            if (c.name.Contains("2") || c.CarriageName.Contains("2"))
            {
                gerbong2Tr = c.transform;
                break;
            }
        }

        if (gerbong2Tr == null)
        {
            GameObject g2Obj = GameObject.Find("Gerbong_2");
            if (g2Obj != null) gerbong2Tr = g2Obj.transform;
        }

        // Posisi default: Gerbong 2 biasanya di x ≈ 36.87f
        Vector3 g2Pos = (gerbong2Tr != null) ? gerbong2Tr.position : new Vector3(36.87f, 0.04f, 0f);

        // Cari posisi Conductor_AI untuk menentukan posisi pintu yang pas tepat di belakangnya
        float doorWorldX = g2Pos.x + 11.2f; // Default ujung kanan gerbong 2 (~48.0f)
        ConductorAI conductor = Object.FindObjectOfType<ConductorAI>();
        if (conductor != null)
        {
            doorWorldX = conductor.transform.position.x + 1.2f;
        }

        // -------------------------------------------------------------
        // 2. SETUP ENGINEDOOR_OBJECT DI GERBONG 2
        // -------------------------------------------------------------
        GameObject doorObj = GameObject.Find("EngineDoor_Object");
        if (doorObj == null)
        {
            doorObj = new GameObject("EngineDoor_Object");
            if (gerbong2Tr != null) doorObj.transform.SetParent(gerbong2Tr, true);
            doorObj.transform.position = new Vector3(doorWorldX, -1.35f, -0.2f);

            Undo.RegisterCreatedObjectUndo(doorObj, "Create EngineDoor_Object");
            Debug.Log($"[Phase 3] EngineDoor_Object dibuat di koordinat world x={doorWorldX:F2}.");
        }
        else
        {
            doorObj.transform.position = new Vector3(doorWorldX, -1.35f, -0.2f);
        }

        BoxCollider2D col = doorObj.GetComponent<BoxCollider2D>();
        if (col == null) col = doorObj.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(2.4f, 3.2f);

        // Floating Prompt Text
        GameObject promptObj = CreatePromptChild(doorObj.transform, "[E] Pintu Ruang Masinis", new Vector3(0f, 2.0f, 0f));

        EngineDoorObject doorComp = doorObj.GetComponent<EngineDoorObject>();
        if (doorComp == null) doorComp = doorObj.AddComponent<EngineDoorObject>();

        SerializedObject doorSO = new SerializedObject(doorComp);
        doorSO.FindProperty("interactionPrompt").objectReferenceValue = promptObj;
        doorSO.FindProperty("promptTMP").objectReferenceValue = promptObj.GetComponent<TextMeshPro>();
        doorSO.ApplyModifiedProperties();

        // -------------------------------------------------------------
        // 3. SETUP ENGINELOCK_MINIGAME_UI DI CANVAS
        // -------------------------------------------------------------
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas != null)
        {
            EngineLockMinigameUI lockUI = Object.FindObjectOfType<EngineLockMinigameUI>(true);
            if (lockUI == null)
            {
                // Tambahkan script manager ke Canvas atau objek baru di Canvas
                GameObject lockMgrObj = new GameObject("EngineLock_Manager");
                lockMgrObj.transform.SetParent(canvas.transform, false);
                lockUI = lockMgrObj.AddComponent<EngineLockMinigameUI>();
                Undo.RegisterCreatedObjectUndo(lockMgrObj, "Create EngineLock_Manager");
            }

            lockUI.BuildUIAutomatically();
            Debug.Log("[Phase 3] EngineLockMinigameUI berhasil dirakit pada Canvas.");

            // -------------------------------------------------------------
            // 4. SETUP GAMEENDING_UI DI CANVAS
            // -------------------------------------------------------------
            GameEndingUI endingUI = Object.FindObjectOfType<GameEndingUI>(true);
            if (endingUI == null)
            {
                GameObject endingMgrObj = new GameObject("GameEnding_Manager");
                endingMgrObj.transform.SetParent(canvas.transform, false);
                endingUI = endingMgrObj.AddComponent<GameEndingUI>();
                Undo.RegisterCreatedObjectUndo(endingMgrObj, "Create GameEnding_Manager");
            }

            endingUI.BuildUIAutomatically();
            Debug.Log("[Phase 3] GameEndingUI berhasil dirakit pada Canvas.");
        }
        else
        {
            Debug.LogWarning("[Phase 3] Canvas tidak ditemukan di Scene!");
        }

        // Simpan perubahan ke Scene
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
        );

        EditorUtility.DisplayDialog(
            "Fase 3 & Alur Masinis Terintegrasi!",
            "Semua objek Fase 3 berhasil dipasang dan terintegrasi:\n\n" +
            "1. 🚪 EngineDoor_Object di ujung kanan Gerbong 2 (x ≈ " + doorWorldX.ToString("F1") + ")\n" +
            "   • Interaktif jika Kondektur sudah terpancing ke Ruang Mekanik\n" +
            "   • Memeriksa kepemilikan Senter & Kunci Masinis [CAB-3]\n\n" +
            "2. 🔦 EngineLockMinigameUI (Mini-Game Senter & Gagang Pintu)\n" +
            "   • Layar blackout total, kursor mouse mengarahkan cahaya senter\n" +
            "   • Cari lubang kunci di sekitar gagang pintu dan klik untuk membuka!\n\n" +
            "3. 🏆 GameEndingUI (Cutscene Masuk Masinis & Layar Kemenangan Tamat)\n" +
            "   • Menghentikan timer & menampilkan rekap 8 investigasi\n" +
            "   • Tombol 'Main Lagi (Restart)' & 'Jelajahi Kereta'\n\n" +
            "Semua siap dimainkan!",
            "Mantap, Lanjutkan!"
        );
    }

    private static GameObject CreatePromptChild(Transform parent, string defaultText, Vector3 localPos)
    {
        Transform existing = parent.Find("Prompt_Text");
        GameObject promptObj = (existing != null) ? existing.gameObject : new GameObject("Prompt_Text");
        promptObj.transform.SetParent(parent, false);
        promptObj.transform.localPosition = localPos;

        TextMeshPro tmp = promptObj.GetComponent<TextMeshPro>();
        if (tmp == null) tmp = promptObj.AddComponent<TextMeshPro>();
        tmp.text = defaultText;
        tmp.fontSize = 3.2f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.yellow;
        tmp.sortingOrder = 10;

        promptObj.SetActive(false);
        return promptObj;
    }
}
#endif
