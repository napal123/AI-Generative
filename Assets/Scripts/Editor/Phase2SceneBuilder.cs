#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using TMPro;

/// <summary>
/// Tool Editor untuk merakit dan mengintegrasikan seluruh elemen Fase 2 ke Scene:
/// 1. Gerbong Mekanik (Placeholder di SEBELAH KIRI Gerbong 1, lengkap dengan background, lantai ground, & pintu)
/// 2. Pintu Dua Arah (Pintu Kiri Gerbong 1 <---> Pintu Kanan Gerbong Mekanik)
/// 3. ElectricalPanel_Object (Objek panel listrik interaktif di dalam Gerbong Mekanik)
/// 4. WireCutMinigameUI (Pop-up mini-game potong kabel di Canvas)
/// 5. TrainLightingManager (Sistem pemadaman listrik & blackout kereta)
/// 6. Conductor_AI (Kondektur penjaga pintu Gerbong 3 yang terpancing ke Gerbong Mekanik saat listrik mati)
/// </summary>
public static class Phase2SceneBuilder
{
    [MenuItem("Tools/⚡ Fase 2: Pasang Gerbong Mekanik, Panel Listrik, Blackout Manager, & Kondektur", false, 21)]
    public static void SetupPhase2Objects()
    {
        // -------------------------------------------------------------
        // 1. CARI GERBONG 1
        // -------------------------------------------------------------
        Transform gerbong1Tr = null;
        TrainCarriage gerbong1Carriage = null;
        foreach (var c in Object.FindObjectsOfType<TrainCarriage>())
        {
            if (c.name.Contains("1") || c.CarriageName.Contains("1"))
            {
                gerbong1Tr = c.transform;
                gerbong1Carriage = c;
                break;
            }
        }

        if (gerbong1Tr == null)
        {
            GameObject g1Obj = GameObject.Find("Gerbong_1");
            if (g1Obj != null)
            {
                gerbong1Tr = g1Obj.transform;
                gerbong1Carriage = g1Obj.GetComponent<TrainCarriage>();
            }
        }

        // Posisi dasar Gerbong 1 (default: x = -0.46)
        Vector3 g1Pos = (gerbong1Tr != null) ? gerbong1Tr.position : new Vector3(-0.46f, 0.04f, 0f);

        // -------------------------------------------------------------
        // 2. SETUP PLACEHOLDER GERBONG MEKANIK (DI SEBELAH KIRI GERBONG 1)
        // -------------------------------------------------------------
        // Jarak simetris ke kiri: ~36.5f unit ke kiri dari Gerbong 1
        Vector3 mechanicCarriagePos = new Vector3(g1Pos.x - 36.54f, g1Pos.y, 0f);

        GameObject gerbongMekanikObj = GameObject.Find("Gerbong_Mekanik");
        if (gerbongMekanikObj == null)
        {
            gerbongMekanikObj = new GameObject("Gerbong_Mekanik");
            gerbongMekanikObj.transform.position = mechanicCarriagePos;
            Undo.RegisterCreatedObjectUndo(gerbongMekanikObj, "Create Gerbong_Mekanik");
            Debug.Log($"[Phase 2] Gerbong_Mekanik baru dibuat di koordinat {mechanicCarriagePos} (di sebelah kiri Gerbong 1).");
        }
        else
        {
            gerbongMekanikObj.transform.position = mechanicCarriagePos;
        }

        // TrainCarriage Component pada Gerbong Mekanik
        TrainCarriage mechanicCarriage = gerbongMekanikObj.GetComponent<TrainCarriage>();
        if (mechanicCarriage == null) mechanicCarriage = gerbongMekanikObj.AddComponent<TrainCarriage>();

        // 2A. Background Placeholder (Bisa langsung ditimpa sprite oleh user)
        Transform bgTr = gerbongMekanikObj.transform.Find("Background_Placeholder");
        GameObject bgObj;
        if (bgTr == null)
        {
            bgObj = new GameObject("Background_Placeholder");
            bgObj.transform.SetParent(gerbongMekanikObj.transform, false);
            bgObj.transform.localPosition = Vector3.zero;
        }
        else
        {
            bgObj = bgTr.gameObject;
        }

        SpriteRenderer bgSr = bgObj.GetComponent<SpriteRenderer>();
        if (bgSr == null) bgSr = bgObj.AddComponent<SpriteRenderer>();
        
        Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/BG 1.png");
        if (bgSprite != null) bgSr.sprite = bgSprite;
        // Beri warna industrial slate/metallic agar langsung dapat dibedakan sebagai ruang mesin/mekanik
        bgSr.color = new Color(0.38f, 0.44f, 0.52f, 1f);
        bgSr.sortingOrder = 0;

        // Set pengaturan TrainCarriage
        SerializedObject carriageSO = new SerializedObject(mechanicCarriage);
        carriageSO.FindProperty("carriageName").stringValue = "Gerbong Mekanik - Ruang Listrik";
        carriageSO.FindProperty("backgroundSprite").objectReferenceValue = bgSr;
        carriageSO.FindProperty("useCustomPlayerLimits").boolValue = true;
        carriageSO.FindProperty("autoCalculateLimitsFromBackground").boolValue = false;
        carriageSO.FindProperty("edgeMargin").floatValue = 1.0f;
        carriageSO.FindProperty("manualMinX").floatValue = -8f;
        carriageSO.FindProperty("manualMaxX").floatValue = 8f;
        carriageSO.FindProperty("useCustomCameraLimits").boolValue = true;
        carriageSO.FindProperty("cameraMinX").floatValue = -4f;
        carriageSO.FindProperty("cameraMaxX").floatValue = 4f;
        carriageSO.ApplyModifiedProperties();

        // 2B. Lantai Ground Collider (Layer 6: 'ground' agar karakter bisa berjalan kokoh)
        int groundLayer = LayerMask.NameToLayer("ground");
        if (groundLayer == -1) groundLayer = 6;

        Transform floorTr = gerbongMekanikObj.transform.Find("Floor_Collider");
        GameObject floorObj = (floorTr != null) ? floorTr.gameObject : new GameObject("Floor_Collider");
        floorObj.transform.SetParent(gerbongMekanikObj.transform, false);
        floorObj.transform.localPosition = new Vector3(0f, -2.85f, 0f);
        floorObj.layer = groundLayer;
        BoxCollider2D floorCol = floorObj.GetComponent<BoxCollider2D>();
        if (floorCol == null) floorCol = floorObj.AddComponent<BoxCollider2D>();
        floorCol.size = new Vector2(32f, 1.2f);
        floorCol.isTrigger = false;

        // 2C. Dinding Batas Kiri Luar (Jauh di luar agar tidak mendahului script limit)
        Transform wallLeftTr = gerbongMekanikObj.transform.Find("Wall_Collider_Left");
        GameObject wallLeftObj = (wallLeftTr != null) ? wallLeftTr.gameObject : new GameObject("Wall_Collider_Left");
        wallLeftObj.transform.SetParent(gerbongMekanikObj.transform, false);
        wallLeftObj.transform.localPosition = new Vector3(-16.0f, 0f, 0f);
        BoxCollider2D wallCol = wallLeftObj.GetComponent<BoxCollider2D>();
        if (wallCol == null) wallCol = wallLeftObj.AddComponent<BoxCollider2D>();
        wallCol.size = new Vector2(1.2f, 8f);
        wallCol.isTrigger = false;

        // 2D. Label Panduan Placeholder di Scene View
        Transform noticeTr = gerbongMekanikObj.transform.Find("Placeholder_Notice");
        GameObject noticeObj = (noticeTr != null) ? noticeTr.gameObject : new GameObject("Placeholder_Notice");
        noticeObj.transform.SetParent(gerbongMekanikObj.transform, false);
        noticeObj.transform.localPosition = new Vector3(0f, 2.7f, -0.1f);
        TextMeshPro noticeTMP = noticeObj.GetComponent<TextMeshPro>();
        if (noticeTMP == null) noticeTMP = noticeObj.AddComponent<TextMeshPro>();
        noticeTMP.text = "[ PLACEHOLDER: GERBONG MEKANIK ]\nGanti gambar/sprite pada child 'Background_Placeholder'";
        noticeTMP.fontSize = 2.4f;
        noticeTMP.alignment = TextAlignmentOptions.Center;
        noticeTMP.color = new Color(1f, 1f, 1f, 0.45f);
        noticeTMP.sortingOrder = 2;

        // -------------------------------------------------------------
        // 3. SETUP ELECTRICAL PANEL OBJECT (MINI-GAME KABEL DI GERBONG MEKANIK)
        // -------------------------------------------------------------
        // Jika sebelumnya ada ElectricalPanel_Object di scene, pindahkan ke dalam Gerbong Mekanik
        ElectricalPanelObject panelComp = Object.FindObjectOfType<ElectricalPanelObject>();
        GameObject panelObj = (panelComp != null) ? panelComp.gameObject : null;

        if (panelObj == null)
        {
            panelObj = new GameObject("ElectricalPanel_Object");
            Undo.RegisterCreatedObjectUndo(panelObj, "Create ElectricalPanel_Object");
        }

        panelObj.name = "ElectricalPanel_Object";
        panelObj.transform.SetParent(gerbongMekanikObj.transform, false);
        panelObj.transform.localPosition = new Vector3(-2.5f, -0.6f, -0.2f);
        panelObj.transform.localScale = new Vector3(0.55f, 0.55f, 1f);

        SpriteRenderer panelSr = panelObj.GetComponent<SpriteRenderer>();
        if (panelSr == null) panelSr = panelObj.AddComponent<SpriteRenderer>();
        panelSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Group 1 (7).png");
        panelSr.sortingOrder = 4;

        BoxCollider2D panelCol = panelObj.GetComponent<BoxCollider2D>();
        if (panelCol == null) panelCol = panelObj.AddComponent<BoxCollider2D>();
        panelCol.isTrigger = true;
        panelCol.size = new Vector2(3.5f, 2.5f);

        GameObject panelPrompt = CreatePromptChild(panelObj.transform, "[E] Buka Panel Listrik", new Vector3(0f, 1.8f, 0f));

        if (panelComp == null) panelComp = panelObj.AddComponent<ElectricalPanelObject>();
        SerializedObject panelSO = new SerializedObject(panelComp);
        panelSO.FindProperty("panelSprite").objectReferenceValue = panelSr.sprite;
        panelSO.FindProperty("interactionPrompt").objectReferenceValue = panelPrompt;
        panelSO.FindProperty("promptTMP").objectReferenceValue = panelPrompt.GetComponent<TextMeshPro>();
        panelSO.ApplyModifiedProperties();

        // -------------------------------------------------------------
        // 4. SETUP SISTEM PINTU DUA ARAH: GERBONG 1 <---> GERBONG MEKANIK
        // -------------------------------------------------------------
        // 4A. Pintu Kanan di Gerbong Mekanik (untuk kembali ke Gerbong 1)
        Transform doorMekanikTr = gerbongMekanikObj.transform.Find("Pintu_Kanan_GerbongMekanik");
        GameObject doorMekanikObj = (doorMekanikTr != null) ? doorMekanikTr.gameObject : new GameObject("Pintu_Kanan_GerbongMekanik");
        doorMekanikObj.transform.SetParent(gerbongMekanikObj.transform, false);
        doorMekanikObj.transform.localPosition = new Vector3(12.465f, -0.5f, 0f);

        BoxCollider2D doorMekanikCol = doorMekanikObj.GetComponent<BoxCollider2D>();
        if (doorMekanikCol == null) doorMekanikCol = doorMekanikObj.AddComponent<BoxCollider2D>();
        doorMekanikCol.isTrigger = true;
        doorMekanikCol.size = new Vector2(1.5f, 3.5f);

        Transform arrivalSpawnMekanik = doorMekanikObj.transform.Find("Arrival_Spawn");
        if (arrivalSpawnMekanik == null)
        {
            GameObject sp = new GameObject("Arrival_Spawn");
            sp.transform.SetParent(doorMekanikObj.transform, false);
            sp.transform.localPosition = new Vector3(-1.8f, 0f, 0f);
            arrivalSpawnMekanik = sp.transform;
        }

        GameObject promptDoorMekanik = CreatePromptChild(doorMekanikObj.transform, "[E] Kembali ke Gerbong 1", new Vector3(0f, 1.8f, 0f));
        CarriageDoor doorMekanikComp = doorMekanikObj.GetComponent<CarriageDoor>();
        if (doorMekanikComp == null) doorMekanikComp = doorMekanikObj.AddComponent<CarriageDoor>();

        // 4B. Pintu Kiri di Gerbong 1 (untuk masuk ke Gerbong Mekanik)
        CarriageDoor doorG1Comp = null;
        if (gerbong1Tr != null)
        {
            Transform doorG1Tr = gerbong1Tr.Find("Pintu_Kiri_Gerbong1");
            GameObject doorG1Obj = (doorG1Tr != null) ? doorG1Tr.gameObject : new GameObject("Pintu_Kiri_Gerbong1");
            doorG1Obj.transform.SetParent(gerbong1Tr, false);
            doorG1Obj.transform.localPosition = new Vector3(-12.465f, -0.5f, 0f);

            BoxCollider2D doorG1Col = doorG1Obj.GetComponent<BoxCollider2D>();
            if (doorG1Col == null) doorG1Col = doorG1Obj.AddComponent<BoxCollider2D>();
            doorG1Col.isTrigger = true;
            doorG1Col.size = new Vector2(1.5f, 3.5f);

            Transform arrivalSpawnG1 = doorG1Obj.transform.Find("Arrival_Spawn");
            if (arrivalSpawnG1 == null)
            {
                GameObject sp = new GameObject("Arrival_Spawn");
                sp.transform.SetParent(doorG1Obj.transform, false);
                sp.transform.localPosition = new Vector3(1.8f, 0f, 0f);
                arrivalSpawnG1 = sp.transform;
            }

            GameObject promptDoorG1 = CreatePromptChild(doorG1Obj.transform, "[E] Masuk Gerbong Mekanik", new Vector3(0f, 1.8f, 0f));
            doorG1Comp = doorG1Obj.GetComponent<CarriageDoor>();
            if (doorG1Comp == null) doorG1Comp = doorG1Obj.AddComponent<CarriageDoor>();

            // Sambungkan Pintu Kiri Gerbong 1 -> Pintu Kanan Gerbong Mekanik
            SerializedObject doorG1SO = new SerializedObject(doorG1Comp);
            doorG1SO.FindProperty("destinationDoor").objectReferenceValue = doorMekanikComp;
            doorG1SO.FindProperty("destinationCarriage").objectReferenceValue = mechanicCarriage;
            doorG1SO.FindProperty("arrivalSpawnPoint").objectReferenceValue = arrivalSpawnG1;
            doorG1SO.FindProperty("requireButtonPress").boolValue = true;
            doorG1SO.FindProperty("interactKey").intValue = (int)KeyCode.E;
            doorG1SO.FindProperty("interactionPrompt").objectReferenceValue = promptDoorG1;
            doorG1SO.FindProperty("promptTMP").objectReferenceValue = promptDoorG1.GetComponent<TextMeshPro>();
            doorG1SO.ApplyModifiedProperties();
        }

        // Sambungkan Pintu Kanan Gerbong Mekanik -> Pintu Kiri Gerbong 1
        SerializedObject doorMekanikSO = new SerializedObject(doorMekanikComp);
        doorMekanikSO.FindProperty("destinationDoor").objectReferenceValue = doorG1Comp;
        doorMekanikSO.FindProperty("destinationCarriage").objectReferenceValue = gerbong1Carriage;
        doorMekanikSO.FindProperty("arrivalSpawnPoint").objectReferenceValue = arrivalSpawnMekanik;
        doorMekanikSO.FindProperty("requireButtonPress").boolValue = true;
        doorMekanikSO.FindProperty("interactKey").intValue = (int)KeyCode.E;
        doorMekanikSO.FindProperty("interactionPrompt").objectReferenceValue = promptDoorMekanik;
        doorMekanikSO.FindProperty("promptTMP").objectReferenceValue = promptDoorMekanik.GetComponent<TextMeshPro>();
        doorMekanikSO.ApplyModifiedProperties();

        // -------------------------------------------------------------
        // 5. SETUP TRAIN LIGHTING MANAGER (BLACKOUT KERETA)
        // -------------------------------------------------------------
        TrainLightingManager lightMgr = Object.FindObjectOfType<TrainLightingManager>();
        if (lightMgr == null)
        {
            GameObject lightObj = new GameObject("TrainLightingManager");
            lightMgr = lightObj.AddComponent<TrainLightingManager>();
            Undo.RegisterCreatedObjectUndo(lightObj, "Create TrainLightingManager");
            Debug.Log("[Phase 2] TrainLightingManager berhasil dibuat di Scene.");
        }

        // -------------------------------------------------------------
        // 6. SETUP WIRE CUT MINIGAME UI DI CANVAS
        // -------------------------------------------------------------
        WireCutMinigameUI minigameUI = Object.FindObjectOfType<WireCutMinigameUI>();
        if (minigameUI == null)
        {
            Canvas canvas = Object.FindObjectOfType<Canvas>();
            GameObject uiHost = (canvas != null) ? canvas.gameObject : new GameObject("Canvas_Minigame");
            minigameUI = uiHost.AddComponent<WireCutMinigameUI>();
            minigameUI.BuildMinigameUIAutomatically();
            Undo.RegisterCreatedObjectUndo(minigameUI.gameObject, "Create WireCutMinigameUI");
            Debug.Log("[Phase 2] WireCutMinigameUI berhasil dirakit di Canvas.");
        }
        else
        {
            minigameUI.BuildMinigameUIAutomatically();
            minigameUI.RebindWireButtons();
        }

        // -------------------------------------------------------------
        // 7. SETUP CONDUCTOR AI (POS JAGA GERBONG 3)
        // -------------------------------------------------------------
        ConductorAI conductor = Object.FindObjectOfType<ConductorAI>();
        if (conductor == null)
        {
            GameObject conductorObj = new GameObject("Conductor_AI");
            conductorObj.transform.position = new Vector3(74.0f, -1.35f, -0.4f);
            conductorObj.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

            SpriteRenderer sr = conductorObj.AddComponent<SpriteRenderer>();
            Sprite standSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Karakter.png");
            sr.sprite = standSp;
            sr.sortingOrder = 5;

            BoxCollider2D col = conductorObj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.5f, 2.2f);

            GameObject prompt = CreatePromptChild(conductorObj.transform, "[E] Bicara", new Vector3(0f, 1.8f, 0f));

            conductor = conductorObj.AddComponent<ConductorAI>();
            SerializedObject so = new SerializedObject(conductor);
            so.FindProperty("standingSprite").objectReferenceValue = standSp;
            so.FindProperty("dialoguePortrait").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Group 10 (3).png");
            so.FindProperty("interactionPrompt").objectReferenceValue = prompt;
            so.FindProperty("promptTMP").objectReferenceValue = prompt.GetComponent<TextMeshPro>();
            if (panelObj != null)
            {
                so.FindProperty("mechanicPanelPoint").objectReferenceValue = panelObj.transform;
            }
            so.ApplyModifiedProperties();

            Undo.RegisterCreatedObjectUndo(conductorObj, "Create Conductor_AI");
            Debug.Log("[Phase 2] Conductor_AI berhasil dipasang di pos jaga Gerbong 3.");
        }
        else
        {
            // Pastikan waypoint ruang mekanik Conductor terhubung ke panel di Gerbong Mekanik
            SerializedObject so = new SerializedObject(conductor);
            if (panelObj != null)
            {
                so.FindProperty("mechanicPanelPoint").objectReferenceValue = panelObj.transform;
                so.ApplyModifiedProperties();
            }
        }

        // Simpan perubahan ke Scene
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
        );

        EditorUtility.DisplayDialog(
            "Fase 2 & Gerbong Mekanik Terintegrasi!",
            "Semua objek Fase 2 berhasil dipasang dan terintegrasi:\n\n" +
            "1. 🚂 Gerbong_Mekanik di kiri Gerbong 1 (x ≈ -37.0f)\n" +
            "   • Child 'Background_Placeholder' (Tinggal ganti gambar sprite-nya!)\n" +
            "   • Child 'Floor_Collider' (Lantai kokoh ground)\n" +
            "   • Child 'ElectricalPanel_Object' (Minigame potong kabel)\n\n" +
            "2. 🚪 Pintu Terhubung Dua Arah:\n" +
            "   • Pintu Kiri Gerbong 1 ➔ Masuk ke Gerbong Mekanik\n" +
            "   • Pintu Kanan Gerbong Mekanik ➔ Kembali ke Gerbong 1\n\n" +
            "3. 💡 TrainLightingManager (Blackout & Flicker Padam Listrik)\n" +
            "4. 👮 Conductor_AI (Terpancing dari pos Gerbong 3 ke panel Gerbong Mekanik)\n\n" +
            "Semua siap dimainkan!",
            "Siap, Mantap!"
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
