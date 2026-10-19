#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using TMPro;

/// <summary>
/// Tool Editor untuk memasang objek-objek Fase 1 secara rapi ke Scene:
/// 1. GameProgressionManager (Pusat seluruh logic flags GDD)
/// 2. Gunting Dapur (Scissor_Object) di Gerbong 1
/// 3. Papan Peta Kereta (TrainMapBoard_Object) di Gerbong 1
/// 4. NPC 3 Penumpang Berkacamata (NPC3_Passenger) di Gerbong 2
/// Posisi dapat digeser dan disesuaikan manual oleh pengguna kapan saja di Scene View.
/// </summary>
public static class Phase1SceneBuilder
{
    [MenuItem("Tools/🚂 Fase 1: Pasang Objek Gunting, Papan Peta, & NPC 3 ke Scene", false, 20)]
    public static void SetupPhase1Objects()
    {
        // 1. Setup GameProgressionManager
        GameProgressionManager progMgr = Object.FindObjectOfType<GameProgressionManager>();
        if (progMgr == null)
        {
            GameObject mgrObj = new GameObject("GameProgressionManager");
            progMgr = mgrObj.AddComponent<GameProgressionManager>();
            Undo.RegisterCreatedObjectUndo(mgrObj, "Create GameProgressionManager");
            Debug.Log("[Phase 1] GameProgressionManager berhasil dibuat di Scene.");
        }

        // Cari Gerbong 1 & Gerbong 2
        Transform gerbong1Tr = null;
        Transform gerbong2Tr = null;
        foreach (var c in Object.FindObjectsOfType<TrainCarriage>())
        {
            if (c.name.Contains("1") || c.CarriageName.Contains("1")) gerbong1Tr = c.transform;
            if (c.name.Contains("2") || c.CarriageName.Contains("2")) gerbong2Tr = c.transform;
        }

        // 2. Setup Scissor_Object di Gerbong 1
        ScissorItem scissor = Object.FindObjectOfType<ScissorItem>();
        if (scissor == null)
        {
            GameObject scissorObj = new GameObject("Scissor_Object");
            if (gerbong1Tr != null) scissorObj.transform.SetParent(gerbong1Tr, false);
            scissorObj.transform.position = new Vector3(-3.5f, -1.35f, -0.4f);
            scissorObj.transform.localScale = new Vector3(0.35f, 0.35f, 1f);

            SpriteRenderer sr = scissorObj.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Gunting.png");
            sr.sortingOrder = 5;

            BoxCollider2D col = scissorObj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.5f, 2.5f);

            // Floating Prompt Text
            GameObject prompt = CreatePromptChild(scissorObj.transform, "[E] Ambil Gunting Dapur", new Vector3(0f, 1.8f, 0f));

            scissor = scissorObj.AddComponent<ScissorItem>();
            SerializedObject so = new SerializedObject(scissor);
            so.FindProperty("scissorSprite").objectReferenceValue = sr.sprite;
            so.FindProperty("interactionPrompt").objectReferenceValue = prompt;
            so.FindProperty("promptTMP").objectReferenceValue = prompt.GetComponent<TextMeshPro>();
            so.ApplyModifiedProperties();

            Undo.RegisterCreatedObjectUndo(scissorObj, "Create Scissor_Object");
            Debug.Log("[Phase 1] Scissor_Object (Gunting Dapur) berhasil dipasang di Gerbong 1.");
        }

        // 3. Setup TrainMapBoard_Object di Gerbong 1
        TrainMapBoard mapBoard = Object.FindObjectOfType<TrainMapBoard>();
        if (mapBoard == null)
        {
            GameObject mapObj = new GameObject("TrainMapBoard_Object");
            if (gerbong1Tr != null) mapObj.transform.SetParent(gerbong1Tr, false);
            mapObj.transform.position = new Vector3(2.5f, 0.5f, -0.2f);
            mapObj.transform.localScale = new Vector3(0.45f, 0.45f, 1f);

            SpriteRenderer sr = mapObj.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Peta_Kereta.png");
            sr.sortingOrder = 3;

            BoxCollider2D col = mapObj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(4.5f, 2.8f);

            // Floating Prompt Text
            GameObject prompt = CreatePromptChild(mapObj.transform, "[E] Lihat Peta Kereta", new Vector3(0f, 1.8f, 0f));

            mapBoard = mapObj.AddComponent<TrainMapBoard>();
            SerializedObject so = new SerializedObject(mapBoard);
            so.FindProperty("mapSprite").objectReferenceValue = sr.sprite;
            so.FindProperty("interactionPrompt").objectReferenceValue = prompt;
            so.FindProperty("promptTMP").objectReferenceValue = prompt.GetComponent<TextMeshPro>();
            so.ApplyModifiedProperties();

            Undo.RegisterCreatedObjectUndo(mapObj, "Create TrainMapBoard_Object");
            Debug.Log("[Phase 1] TrainMapBoard_Object (Papan Peta Kereta) berhasil dipasang di dinding Gerbong 1.");
        }

        // 4. Setup NPC3_Passenger di Gerbong 2
        NPC3Passenger npc3 = Object.FindObjectOfType<NPC3Passenger>();
        if (npc3 == null)
        {
            GameObject npc3Obj = new GameObject("NPC3_Passenger");
            if (gerbong2Tr != null) npc3Obj.transform.SetParent(gerbong2Tr, false);
            npc3Obj.transform.position = new Vector3(45.0f, -1.35f, -0.4f);
            npc3Obj.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

            SpriteRenderer sr = npc3Obj.AddComponent<SpriteRenderer>();
            Sprite avatarSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Group 10 (2).png");
            sr.sprite = avatarSprite;
            sr.sortingOrder = 5;

            BoxCollider2D col = npc3Obj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.5f, 2.2f);

            // Floating Prompt Text
            GameObject prompt = CreatePromptChild(npc3Obj.transform, "[E] Bicara", new Vector3(0f, 1.8f, 0f));

            npc3 = npc3Obj.AddComponent<NPC3Passenger>();
            SerializedObject so = new SerializedObject(npc3);
            so.FindProperty("characterSprite").objectReferenceValue = avatarSprite;
            so.FindProperty("dialoguePortrait").objectReferenceValue = avatarSprite;
            so.FindProperty("flashlightIcon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Senter.png");
            so.FindProperty("interactionPrompt").objectReferenceValue = prompt;
            so.FindProperty("promptTMP").objectReferenceValue = prompt.GetComponent<TextMeshPro>();
            so.ApplyModifiedProperties();

            // Hubungkan ke NPC2Manager jika ada
            NPC2Manager npc2Mgr = Object.FindObjectOfType<NPC2Manager>();
            if (npc2Mgr != null)
            {
                SerializedObject mgrSO = new SerializedObject(npc2Mgr);
                var npc3Prop = mgrSO.FindProperty("npc3Object");
                if (npc3Prop != null && npc3Prop.objectReferenceValue == null)
                {
                    npc3Prop.objectReferenceValue = npc3Obj;
                    mgrSO.ApplyModifiedProperties();
                }
            }

            Undo.RegisterCreatedObjectUndo(npc3Obj, "Create NPC3_Passenger");
            Debug.Log("[Phase 1] NPC3_Passenger (Penumpang Berkacamata) berhasil dipasang di Gerbong 2.");
        }

        // Tandai scene kotor agar tersimpan
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
        );

        EditorUtility.DisplayDialog(
            "Fase 1 Selesai Dirakit!",
            "Semua objek Fase 1 berhasil dipasang ke Scene:\n\n" +
            "1. ✂️ Scissor_Object (Gunting Dapur) di Gerbong 1\n" +
            "2. 🗺️ TrainMapBoard_Object (Papan Peta Kereta) di Gerbong 1\n" +
            "3. 👓 NPC3_Passenger (Penumpang Pemberi Senter) di Gerbong 2\n" +
            "4. 🧠 GameProgressionManager (Logic Flags GDD)\n\n" +
            "Kamu dapat menggeser posisi objek secara bebas di Scene View sesuai selera visualmu!",
            "Keren, Mengerti!"
        );
    }

    private static GameObject CreatePromptChild(Transform parent, string defaultText, Vector3 localPos)
    {
        GameObject promptObj = new GameObject("Prompt_Text");
        promptObj.transform.SetParent(parent, false);
        promptObj.transform.localPosition = localPos;

        TextMeshPro tmp = promptObj.AddComponent<TextMeshPro>();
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
