using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Menu Editor untuk merakit seluruh GameObjects Pop-Up UI (beserta Overlay Hitam)
/// dan UI Inventaris di pojok kiri bawah ke Hierarchy dalam 1 klik!
/// Akses melalui menu: Tools -> Buat Item Popup & Inventory UI Otomatis
/// </summary>
public class PopupUIBuilder : Editor
{
    [MenuItem("Tools/Buat Item Popup & Inventory UI Otomatis")]
    [MenuItem("Tools/Buat Item Popup UI Otomatis")]
    public static void CreatePopupUIInScene()
    {
        // 1. Cari atau buat Canvas
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();
            Undo.RegisterCreatedObjectUndo(canvasObj, "Create Canvas");
        }

        // 2. Pastikan EventSystem ada
        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        // 3. Cek apakah Overlay Background sudah ada, jika belum buatkan
        Transform existingOverlay = canvas.transform.Find("Popup_Overlay");
        GameObject overlayObj;
        if (existingOverlay != null)
        {
            overlayObj = existingOverlay.gameObject;
        }
        else
        {
            overlayObj = new GameObject("Popup_Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlayObj.transform.SetParent(canvas.transform, false);

            RectTransform overlayRT = overlayObj.GetComponent<RectTransform>();
            overlayRT.anchorMin = Vector2.zero;
            overlayRT.anchorMax = Vector2.one;
            overlayRT.offsetMin = Vector2.zero;
            overlayRT.offsetMax = Vector2.zero;

            Image overlayImg = overlayObj.GetComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.75f); // Hitam 75% opacity untuk efek redup/dimming
            overlayImg.raycastTarget = true;

            Button overlayBtn = overlayObj.AddComponent<Button>();
            overlayBtn.transition = Selectable.Transition.None;

            Undo.RegisterCreatedObjectUndo(overlayObj, "Create Popup Overlay");
        }

        // 4. Cek apakah Panel Popup sudah ada sebelumnya
        Transform existingPanel = canvas.transform.Find("Popup_Item_Panel");
        GameObject panelObj;
        TextMeshProUGUI tTMP = null;
        TextMeshProUGUI dTMP = null;
        Button btn = null;

        if (existingPanel != null)
        {
            panelObj = existingPanel.gameObject;
            tTMP = panelObj.transform.Find("Title_Text")?.GetComponent<TextMeshProUGUI>();
            dTMP = panelObj.transform.Find("Desc_Text")?.GetComponent<TextMeshProUGUI>();
            btn = panelObj.transform.Find("Button_Tutup")?.GetComponent<Button>();
        }
        else
        {
            // Buat Panel Pop-Up (Background Kartu Gelap Elegan)
            panelObj = new GameObject("Popup_Item_Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelObj.transform.SetParent(canvas.transform, false);
            RectTransform panelRT = panelObj.GetComponent<RectTransform>();
            panelRT.anchorMin = new Vector2(0.5f, 0.5f);
            panelRT.anchorMax = new Vector2(0.5f, 0.5f);
            panelRT.pivot = new Vector2(0.5f, 0.5f);
            panelRT.sizeDelta = new Vector2(620f, 360f);

            Image panelImg = panelObj.GetComponent<Image>();
            panelImg.color = new Color(0.12f, 0.14f, 0.18f, 0.95f);

            Outline outline = panelObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.9f, 0.75f, 0.25f, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);

            // Judul
            GameObject titleObj = new GameObject("Title_Text", typeof(RectTransform));
            titleObj.transform.SetParent(panelObj.transform, false);
            RectTransform titleRT = titleObj.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.5f, 1f);
            titleRT.anchorMax = new Vector2(0.5f, 1f);
            titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -25f);
            titleRT.sizeDelta = new Vector2(550f, 50f);

            tTMP = titleObj.AddComponent<TextMeshProUGUI>();
            tTMP.text = "Barang Ditemukan!";
            tTMP.fontSize = 28;
            tTMP.fontStyle = FontStyles.Bold;
            tTMP.alignment = TextAlignmentOptions.Center;
            tTMP.color = new Color(1f, 0.85f, 0.35f, 1f);

            // Garis Pembatas
            GameObject lineObj = new GameObject("Separator_Line", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            lineObj.transform.SetParent(panelObj.transform, false);
            RectTransform lineRT = lineObj.GetComponent<RectTransform>();
            lineRT.anchorMin = new Vector2(0.5f, 1f);
            lineRT.anchorMax = new Vector2(0.5f, 1f);
            lineRT.anchoredPosition = new Vector2(0f, -80f);
            lineRT.sizeDelta = new Vector2(520f, 2f);
            Image lineImg = lineObj.GetComponent<Image>();
            lineImg.color = new Color(0.9f, 0.75f, 0.25f, 0.5f);

            // Deskripsi
            GameObject descObj = new GameObject("Desc_Text", typeof(RectTransform));
            descObj.transform.SetParent(panelObj.transform, false);
            RectTransform descRT = descObj.GetComponent<RectTransform>();
            descRT.anchorMin = new Vector2(0.5f, 0.5f);
            descRT.anchorMax = new Vector2(0.5f, 0.5f);
            descRT.pivot = new Vector2(0.5f, 0.5f);
            descRT.anchoredPosition = new Vector2(0f, 10f);
            descRT.sizeDelta = new Vector2(520f, 140f);

            dTMP = descObj.AddComponent<TextMeshProUGUI>();
            dTMP.text = "Sebuah catatan tertinggal di atas meja:\n'Jangan percaya siapapun di gerbong ini...'";
            dTMP.fontSize = 20;
            dTMP.alignment = TextAlignmentOptions.Center;
            dTMP.color = new Color(0.92f, 0.92f, 0.92f, 1f);
            dTMP.enableWordWrapping = true;

            // Tombol Tutup
            GameObject btnObj = new GameObject("Button_Tutup", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(panelObj.transform, false);
            RectTransform btnRT = btnObj.GetComponent<RectTransform>();
            btnRT.anchorMin = new Vector2(0.5f, 0f);
            btnRT.anchorMax = new Vector2(0.5f, 0f);
            btnRT.pivot = new Vector2(0.5f, 0f);
            btnRT.anchoredPosition = new Vector2(0f, 25f);
            btnRT.sizeDelta = new Vector2(200f, 50f);

            Image btnImg = btnObj.GetComponent<Image>();
            btnImg.color = new Color(0.85f, 0.35f, 0.25f, 1f);

            btn = btnObj.GetComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.highlightedColor = new Color(1f, 0.45f, 0.35f);
            colors.pressedColor = new Color(0.7f, 0.25f, 0.15f);
            btn.colors = colors;

            GameObject btnTextObj = new GameObject("Text_Button", typeof(RectTransform));
            btnTextObj.transform.SetParent(btnObj.transform, false);
            RectTransform btnTextRT = btnTextObj.GetComponent<RectTransform>();
            btnTextRT.anchorMin = Vector2.zero;
            btnTextRT.anchorMax = Vector2.one;
            btnTextRT.sizeDelta = Vector2.zero;

            TextMeshProUGUI btnTMP = btnTextObj.AddComponent<TextMeshProUGUI>();
            btnTMP.text = "TUTUP [E]";
            btnTMP.fontSize = 20;
            btnTMP.fontStyle = FontStyles.Bold;
            btnTMP.alignment = TextAlignmentOptions.Center;
            btnTMP.color = Color.white;

            Undo.RegisterCreatedObjectUndo(panelObj, "Create Popup UI");
        }

        // 5. Pastikan urutan sibling: Overlay HARUS di belakang Panel
        int panelIndex = panelObj.transform.GetSiblingIndex();
        int overlayIndex = overlayObj.transform.GetSiblingIndex();
        if (overlayIndex >= panelIndex)
        {
            overlayObj.transform.SetSiblingIndex(Mathf.Max(0, panelIndex));
        }

        // 6. Pasang / Konfigurasi script ItemPopupUI
        ItemPopupUI popupScript = canvas.GetComponent<ItemPopupUI>();
        if (popupScript == null)
        {
            popupScript = panelObj.GetComponent<ItemPopupUI>() ?? canvas.gameObject.AddComponent<ItemPopupUI>();
        }

        // Hubungkan referensi melalui SerializedObject agar tersimpan sempurna di Inspector
        SerializedObject so = new SerializedObject(popupScript);
        SerializedProperty propPanel = so.FindProperty("popupPanel");
        if (propPanel != null) propPanel.objectReferenceValue = panelObj;

        SerializedProperty propOverlay = so.FindProperty("darkOverlay");
        if (propOverlay != null) propOverlay.objectReferenceValue = overlayObj;

        SerializedProperty propTitle = so.FindProperty("titleTMP");
        if (propTitle != null && tTMP != null) propTitle.objectReferenceValue = tTMP;

        SerializedProperty propDesc = so.FindProperty("descTMP");
        if (propDesc != null && dTMP != null) propDesc.objectReferenceValue = dTMP;

        SerializedProperty propClose = so.FindProperty("closeButton");
        if (propClose != null && btn != null) propClose.objectReferenceValue = btn;

        so.ApplyModifiedProperties();

        // 7. Sembunyikan panel dan overlay di awal game
        panelObj.SetActive(false);
        overlayObj.SetActive(false);

        EditorUtility.SetDirty(popupScript);
        EditorUtility.SetDirty(panelObj);
        EditorUtility.SetDirty(overlayObj);

        // 8. Buat atau perbarui UI Inventaris di Pojok Kiri Bawah (Bottom-Left)
        CreateOrUpdateInventoryUI(canvas);

        Selection.activeGameObject = panelObj;
        EditorUtility.DisplayDialog("Sukses!", "Item Popup UI (dengan Overlay Hitam) dan Tombol Inventaris di pojok kiri bawah berhasil dirakit dan dihubungkan secara otomatis di Canvas!", "OK");
    }

    private static void CreateOrUpdateInventoryUI(Canvas canvas)
    {
        Transform existingInv = canvas.transform.Find("Inventory_Root");
        GameObject rootObj;
        Button toggleBtn = null;
        TextMeshProUGUI bagTMP = null;
        Transform trayTransform = null;

        if (existingInv != null)
        {
            rootObj = existingInv.gameObject;
            toggleBtn = rootObj.transform.Find("Button_Toggle_Bag")?.GetComponent<Button>();
            bagTMP = toggleBtn?.transform.Find("Text_Bag")?.GetComponent<TextMeshProUGUI>();
            trayTransform = rootObj.transform.Find("Items_Tray");
        }
        else
        {
            rootObj = new GameObject("Inventory_Root", typeof(RectTransform));
            rootObj.transform.SetParent(canvas.transform, false);
            RectTransform rootRT = rootObj.GetComponent<RectTransform>();
            rootRT.anchorMin = new Vector2(0f, 0f);
            rootRT.anchorMax = new Vector2(0f, 0f);
            rootRT.pivot = new Vector2(0f, 0f);
            rootRT.anchoredPosition = new Vector2(35f, 35f);
            rootRT.sizeDelta = new Vector2(240f, 320f);

            // Tombol Tas
            GameObject btnObj = new GameObject("Button_Toggle_Bag", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(rootObj.transform, false);
            RectTransform btnRT = btnObj.GetComponent<RectTransform>();
            btnRT.anchorMin = new Vector2(0f, 0f);
            btnRT.anchorMax = new Vector2(0f, 0f);
            btnRT.pivot = new Vector2(0f, 0f);
            btnRT.anchoredPosition = new Vector2(0f, 0f);
            btnRT.sizeDelta = new Vector2(230f, 48f);

            Image btnImg = btnObj.GetComponent<Image>();
            btnImg.color = new Color(0.10f, 0.12f, 0.16f, 0.95f);

            Outline btnOutline = btnObj.AddComponent<Outline>();
            btnOutline.effectColor = new Color(0.9f, 0.75f, 0.25f, 0.9f);
            btnOutline.effectDistance = new Vector2(2.5f, -2.5f);

            toggleBtn = btnObj.GetComponent<Button>();
            ColorBlock btnColors = toggleBtn.colors;
            btnColors.highlightedColor = new Color(0.25f, 0.30f, 0.40f);
            btnColors.pressedColor = new Color(0.08f, 0.10f, 0.12f);
            toggleBtn.colors = btnColors;

            // Teks Tombol Tas
            GameObject btnTextObj = new GameObject("Text_Bag", typeof(RectTransform));
            btnTextObj.transform.SetParent(btnObj.transform, false);
            RectTransform btnTextRT = btnTextObj.GetComponent<RectTransform>();
            btnTextRT.anchorMin = Vector2.zero;
            btnTextRT.anchorMax = Vector2.one;
            btnTextRT.sizeDelta = Vector2.zero;

            bagTMP = btnTextObj.AddComponent<TextMeshProUGUI>();
            bagTMP.text = "🎒 TAS (0) [I]";
            bagTMP.fontSize = 18;
            bagTMP.fontStyle = FontStyles.Bold;
            bagTMP.alignment = TextAlignmentOptions.Center;
            bagTMP.color = new Color(1f, 0.85f, 0.35f, 1f);

            // Container Tray Slot Barang
            GameObject containerObj = new GameObject("Items_Tray", typeof(RectTransform));
            containerObj.transform.SetParent(rootObj.transform, false);
            RectTransform containerRT = containerObj.GetComponent<RectTransform>();
            containerRT.anchorMin = new Vector2(0f, 0f);
            containerRT.anchorMax = new Vector2(0f, 0f);
            containerRT.pivot = new Vector2(0f, 0f);
            containerRT.anchoredPosition = new Vector2(0f, 56f);
            containerRT.sizeDelta = new Vector2(230f, 250f);

            VerticalLayoutGroup vlg = containerObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childAlignment = TextAnchor.LowerLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = containerObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            trayTransform = containerObj.transform;

            Undo.RegisterCreatedObjectUndo(rootObj, "Create Inventory UI");
        }

        // Pasang script InventoryUI
        InventoryUI invScript = rootObj.GetComponent<InventoryUI>();
        if (invScript == null) invScript = rootObj.AddComponent<InventoryUI>();

        // Sambungkan referensi serialized properties
        SerializedObject so = new SerializedObject(invScript);
        SerializedProperty propRoot = so.FindProperty("inventoryRoot");
        if (propRoot != null) propRoot.objectReferenceValue = rootObj;

        SerializedProperty propBtn = so.FindProperty("toggleBagButton");
        if (propBtn != null && toggleBtn != null) propBtn.objectReferenceValue = toggleBtn;

        SerializedProperty propText = so.FindProperty("bagButtonText");
        if (propText != null && bagTMP != null) propText.objectReferenceValue = bagTMP;

        SerializedProperty propContainer = so.FindProperty("itemsContainer");
        if (propContainer != null && trayTransform != null) propContainer.objectReferenceValue = trayTransform;

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(invScript);
        EditorUtility.SetDirty(rootObj);
    }

    [MenuItem("Tools/Buat Pintu & Sistem Pindah Gerbong")]
    public static void CreateCarriageDoorSystem()
    {
        // 1. Pastikan ScreenFader ada di Canvas
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            CreatePopupUIInScene(); // Buat canvas jika belum ada
            canvas = Object.FindObjectOfType<Canvas>();
        }

        ScreenFader fader = Object.FindObjectOfType<ScreenFader>();
        if (fader == null)
        {
            GameObject faderObj = new GameObject("ScreenFader");
            if (canvas != null) faderObj.transform.SetParent(canvas.transform, false);
            fader = faderObj.AddComponent<ScreenFader>();
            fader.BuildFaderUIAutomatically();
            Undo.RegisterCreatedObjectUndo(faderObj, "Create Screen Fader");
        }

        // 2. Cari objek Gerbong 1 atau Background yang sudah ada
        SpriteRenderer bg1 = null;
        CameraFollow2D camFollow = Object.FindObjectOfType<CameraFollow2D>();
        PlayerController2D player = Object.FindObjectOfType<PlayerController2D>();

        // Cek apakah sudah ada objek TrainCarriage untuk Gerbong 1
        TrainCarriage carriage1 = null;
        TrainCarriage[] existingCarriages = Object.FindObjectsOfType<TrainCarriage>();
        if (existingCarriages.Length > 0)
        {
            carriage1 = existingCarriages[0];
        }

        // Jika belum ada TrainCarriage untuk Gerbong 1, buat atau pasang ke Background saat ini
        if (carriage1 == null)
        {
            GameObject g1Obj = GameObject.Find("Gerbong_1") ?? GameObject.Find("Background");
            if (g1Obj == null)
            {
                // Cari SpriteRenderer terbesar di scene
                SpriteRenderer[] srs = Object.FindObjectsOfType<SpriteRenderer>();
                foreach (var sr in srs)
                {
                    if (sr.gameObject.name.ToLower().Contains("bg") || sr.gameObject.name.ToLower().Contains("background") || sr.gameObject.name.ToLower().Contains("kereta"))
                    {
                        g1Obj = sr.gameObject;
                        bg1 = sr;
                        break;
                    }
                }
            }
            else
            {
                bg1 = g1Obj.GetComponent<SpriteRenderer>() ?? g1Obj.GetComponentInChildren<SpriteRenderer>();
            }

            if (g1Obj == null)
            {
                g1Obj = new GameObject("Gerbong_1");
                Undo.RegisterCreatedObjectUndo(g1Obj, "Create Gerbong 1");
            }

            carriage1 = g1Obj.GetComponent<TrainCarriage>() ?? g1Obj.AddComponent<TrainCarriage>();
            SerializedObject soC1 = new SerializedObject(carriage1);
            soC1.FindProperty("carriageName").stringValue = "Gerbong 1 - Penumpang";
            if (bg1 != null) soC1.FindProperty("backgroundSprite").objectReferenceValue = bg1;
            soC1.ApplyModifiedProperties();
        }
        else
        {
            bg1 = carriage1.BackgroundSprite;
        }

        // Tentukan posisi pintu kanan Gerbong 1
        float g1RightX = 7.5f;
        float g1Y = 0f;
        if (bg1 != null)
        {
            g1RightX = bg1.bounds.max.x - 1.2f;
            g1Y = bg1.bounds.min.y + 1.6f;
        }

        // Buat Pintu Kanan Gerbong 1 jika belum ada
        GameObject door1Obj = GameObject.Find("Pintu_Kanan_Gerbong1");
        if (door1Obj == null)
        {
            door1Obj = new GameObject("Pintu_Kanan_Gerbong1");
            door1Obj.transform.position = new Vector3(g1RightX, g1Y, 0f);
            if (carriage1 != null) door1Obj.transform.SetParent(carriage1.transform, true);

            BoxCollider2D col1 = door1Obj.AddComponent<BoxCollider2D>();
            col1.size = new Vector2(1.5f, 3.2f);
            col1.isTrigger = true;

            CarriageDoor door1 = door1Obj.AddComponent<CarriageDoor>();

            // Titik mendarat saat masuk kembali ke Gerbong 1 (sedikit di kiri pintu)
            GameObject spawn1 = new GameObject("Arrival_Spawn");
            spawn1.transform.SetParent(door1Obj.transform, false);
            spawn1.transform.localPosition = new Vector2(-1.2f, 0f);

            // Prompt teks 3D mengambang
            GameObject promptObj = new GameObject("Prompt_Text");
            promptObj.transform.SetParent(door1Obj.transform, false);
            promptObj.transform.localPosition = new Vector2(0f, 2.2f);
            TextMeshPro tmp = promptObj.AddComponent<TextMeshPro>();
            tmp.text = "[E] Ke Gerbong 2";
            tmp.fontSize = 4f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.9f, 0.4f, 1f);

            SerializedObject soD1 = new SerializedObject(door1);
            soD1.FindProperty("arrivalSpawnPoint").objectReferenceValue = spawn1.transform;
            soD1.FindProperty("interactionPrompt").objectReferenceValue = promptObj;
            soD1.ApplyModifiedProperties();

            promptObj.SetActive(false);
            Undo.RegisterCreatedObjectUndo(door1Obj, "Create Pintu Kanan Gerbong 1");
        }

        // 3. Buat Gerbong 2 jika belum ada (Ditempatkan di sebelah kanan Gerbong 1 dengan jarak lega)
        float offsetBetweenCarriages = 80f;
        if (bg1 != null)
        {
            offsetBetweenCarriages = bg1.bounds.size.x + 60f; // Jarak lega 60 unit antar batas gerbong
        }

        GameObject g2Obj = GameObject.Find("Gerbong_2");
        TrainCarriage carriage2 = null;
        if (g2Obj == null)
        {
            g2Obj = new GameObject("Gerbong_2");
            g2Obj.transform.position = new Vector3(carriage1.transform.position.x + offsetBetweenCarriages, carriage1.transform.position.y, 0f);

            // Duplikasi visual background ke Gerbong 2 jika ada
            if (bg1 != null)
            {
                GameObject bg2Obj = Object.Instantiate(bg1.gameObject, g2Obj.transform.position, Quaternion.identity, g2Obj.transform);
                bg2Obj.name = "Background_Gerbong2";

                // Bersihkan jika ada pintu atau NPC yang ikut terduplikasi dari Gerbong 1
                for (int i = bg2Obj.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = bg2Obj.transform.GetChild(i);
                    if (child.name.Contains("Pintu") || child.name.Contains("Door") || child.name.Contains("NPC") || child.name.Contains("Item"))
                    {
                        Object.DestroyImmediate(child.gameObject);
                    }
                }

                SpriteRenderer sr2 = bg2Obj.GetComponent<SpriteRenderer>();
                if (sr2 != null)
                {
                    // Beri sedikit nuansa warna berbeda (misal warna hangat untuk Gerbong Resto)
                    sr2.color = new Color(0.95f, 0.95f, 1f, 1f);
                }
            }

            carriage2 = g2Obj.AddComponent<TrainCarriage>();
            SerializedObject soC2 = new SerializedObject(carriage2);
            soC2.FindProperty("carriageName").stringValue = "Gerbong 2 - Resto & Kafe";
            SpriteRenderer srInG2 = g2Obj.GetComponentInChildren<SpriteRenderer>();
            if (srInG2 != null) soC2.FindProperty("backgroundSprite").objectReferenceValue = srInG2;
            soC2.ApplyModifiedProperties();

            Undo.RegisterCreatedObjectUndo(g2Obj, "Create Gerbong 2");
        }
        else
        {
            carriage2 = g2Obj.GetComponent<TrainCarriage>() ?? g2Obj.AddComponent<TrainCarriage>();
        }

        // Tentukan posisi pintu kiri Gerbong 2
        SpriteRenderer bg2 = carriage2.BackgroundSprite ?? g2Obj.GetComponentInChildren<SpriteRenderer>();
        float g2LeftX = g2Obj.transform.position.x - 7.5f;
        float g2Y = g1Y;
        if (bg2 != null)
        {
            g2LeftX = bg2.bounds.min.x + 1.2f;
            g2Y = bg2.bounds.min.y + 1.6f;
        }

        // Buat Pintu Kiri Gerbong 2 jika belum ada
        GameObject door2Obj = GameObject.Find("Pintu_Kiri_Gerbong2");
        if (door2Obj == null)
        {
            door2Obj = new GameObject("Pintu_Kiri_Gerbong2");
            door2Obj.transform.position = new Vector3(g2LeftX, g2Y, 0f);
            door2Obj.transform.SetParent(g2Obj.transform, true);

            BoxCollider2D col2 = door2Obj.AddComponent<BoxCollider2D>();
            col2.size = new Vector2(1.5f, 3.2f);
            col2.isTrigger = true;

            CarriageDoor door2 = door2Obj.AddComponent<CarriageDoor>();

            // Titik mendarat saat masuk ke Gerbong 2 (sedikit di kanan pintu)
            GameObject spawn2 = new GameObject("Arrival_Spawn");
            spawn2.transform.SetParent(door2Obj.transform, false);
            spawn2.transform.localPosition = new Vector2(1.2f, 0f);

            // Prompt teks 3D mengambang
            GameObject promptObj = new GameObject("Prompt_Text");
            promptObj.transform.SetParent(door2Obj.transform, false);
            promptObj.transform.localPosition = new Vector2(0f, 2.2f);
            TextMeshPro tmp = promptObj.AddComponent<TextMeshPro>();
            tmp.text = "[E] Ke Gerbong 1";
            tmp.fontSize = 4f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.9f, 0.4f, 1f);

            SerializedObject soD2 = new SerializedObject(door2);
            soD2.FindProperty("arrivalSpawnPoint").objectReferenceValue = spawn2.transform;
            soD2.FindProperty("interactionPrompt").objectReferenceValue = promptObj;
            soD2.ApplyModifiedProperties();

            promptObj.SetActive(false);
            Undo.RegisterCreatedObjectUndo(door2Obj, "Create Pintu Kiri Gerbong 2");
        }

        // 4. Hubungkan Pintu 1 <-> Pintu 2 bolak-balik secara otomatis!
        CarriageDoor cd1 = door1Obj.GetComponent<CarriageDoor>();
        CarriageDoor cd2 = door2Obj.GetComponent<CarriageDoor>();

        if (cd1 != null && cd2 != null)
        {
            SerializedObject so1 = new SerializedObject(cd1);
            so1.FindProperty("destinationDoor").objectReferenceValue = cd2;
            so1.FindProperty("destinationCarriage").objectReferenceValue = carriage2;
            so1.ApplyModifiedProperties();

            SerializedObject so2 = new SerializedObject(cd2);
            so2.FindProperty("destinationDoor").objectReferenceValue = cd1;
            so2.FindProperty("destinationCarriage").objectReferenceValue = carriage1;
            so2.ApplyModifiedProperties();

            EditorUtility.SetDirty(cd1);
            EditorUtility.SetDirty(cd2);
        }

        Selection.activeGameObject = door1Obj;
        EditorUtility.DisplayDialog("Sukses!", 
            "Sistem Pindah Gerbong berhasil dirakit!\n\n" +
            "• Gerbong 1 & Gerbong 2 telah disiapkan dengan jarak lega di dalam 1 scene.\n" +
            "• Pintu Kanan Gerbong 1 dan Pintu Kiri Gerbong 2 telah otomatis terhubung bolak-balik.\n" +
            "• Efek Layar Hitam (Fade to Black) & Banner Nama Gerbong siap digunakan saat menekan [E].", 
            "OK");
    }

    [MenuItem("Tools/Perbaiki & Beri Jarak Gerbong (Hapus Parallax Gerbong)")]
    [MenuItem("Tools/Beri Jarak Antar Gerbong (Geser Gerbong 2 ke Kanan)")]
    public static void AdjustCarriageSpacing()
    {
        // 1. Cari Gerbong 1 (bisa bernama Gerbong_1, BG, atau memiliki TrainCarriage)
        GameObject g1Obj = null;
        TrainCarriage[] carriages = Object.FindObjectsOfType<TrainCarriage>();
        foreach (var c in carriages)
        {
            if (c.gameObject.name != "Gerbong_2" && !c.CarriageName.Contains("2"))
            {
                g1Obj = c.gameObject;
                break;
            }
        }
        if (g1Obj == null)
        {
            g1Obj = GameObject.Find("Gerbong_1") ?? GameObject.Find("BG") ?? GameObject.Find("Background");
        }

        GameObject g2Obj = GameObject.Find("Gerbong_2");

        if (g2Obj == null)
        {
            EditorUtility.DisplayDialog("Info", "Gerbong_2 belum ditemukan di Scene! Silakan klik menu 'Tools -> Buat Pintu & Sistem Pindah Gerbong' terlebih dahulu.", "OK");
            return;
        }

        // 2. KUNCI UTAMA MASALAH: Lepas ParallaxBackground dari interior gerbong!
        // ParallaxBackground hanya boleh untuk pemandangan luar jendela, TIDAK boleh di gerbong interior!
        if (g1Obj != null)
        {
            ParallaxBackground pb1 = g1Obj.GetComponent<ParallaxBackground>();
            if (pb1 != null)
            {
                Object.DestroyImmediate(pb1);
                Debug.Log("[CarriageFix] ParallaxBackground dilepas dari Gerbong 1.");
            }

            // Kembalikan Gerbong 1 ke titik origin aslinya jika sempat terseret
            Undo.RecordObject(g1Obj.transform, "Reset Posisi Gerbong 1");
            g1Obj.transform.position = new Vector3(-0.46f, 0.04f, 0f);
            EditorUtility.SetDirty(g1Obj);
        }

        // Lepas ParallaxBackground dari Gerbong 2
        ParallaxBackground[] pbInG2 = g2Obj.GetComponentsInChildren<ParallaxBackground>();
        foreach (var pb in pbInG2)
        {
            Object.DestroyImmediate(pb);
            Debug.Log("[CarriageFix] ParallaxBackground dilepas dari Gerbong 2.");
        }

        // 3. Posisikan Gerbong 2 di jarak 60 unit ke kanan
        float targetG2X = 60f;
        Undo.RecordObject(g2Obj.transform, "Geser Gerbong 2 Beri Jarak");
        g2Obj.transform.position = new Vector3(targetG2X, g2Obj.transform.position.y, g2Obj.transform.position.z);
        EditorUtility.SetDirty(g2Obj);

        // 4. Pastikan posisi kedua pintu pas di ujung gerbong
        GameObject door1Obj = GameObject.Find("Pintu_Kanan_Gerbong1");
        GameObject door2Obj = GameObject.Find("Pintu_Kiri_Gerbong2");

        SpriteRenderer bg1 = (g1Obj != null) ? (g1Obj.GetComponent<SpriteRenderer>() ?? g1Obj.GetComponentInChildren<SpriteRenderer>()) : null;
        if (door1Obj != null && bg1 != null)
        {
            Undo.RecordObject(door1Obj.transform, "Posisi Pintu Gerbong 1");
            door1Obj.transform.position = new Vector3(bg1.bounds.max.x - 1.2f, bg1.bounds.min.y + 1.6f, 0f);
            EditorUtility.SetDirty(door1Obj);
        }

        SpriteRenderer bg2 = g2Obj.GetComponentInChildren<SpriteRenderer>();
        if (door2Obj != null && bg2 != null)
        {
            Undo.RecordObject(door2Obj.transform, "Posisi Pintu Gerbong 2");
            door2Obj.transform.position = new Vector3(bg2.bounds.min.x + 1.2f, bg2.bounds.min.y + 1.6f, 0f);
            EditorUtility.SetDirty(door2Obj);
        }

        // 5. Perbarui batas awal pemain di Inspector agar tidak tembus melebihi dinding gerbong
        PlayerController2D player = Object.FindObjectOfType<PlayerController2D>();
        if (player != null && bg1 != null)
        {
            Undo.RecordObject(player, "Batas Gerak Pemain Gerbong 1");
            SerializedObject soP = new SerializedObject(player);
            float calculatedMinX = bg1.bounds.min.x + 1f;
            float calculatedMaxX = bg1.bounds.max.x - 1f;
            soP.FindProperty("minX").floatValue = calculatedMinX;
            soP.FindProperty("maxX").floatValue = calculatedMaxX;
            soP.FindProperty("useHorizontalLimits").boolValue = true;
            soP.ApplyModifiedProperties();
            EditorUtility.SetDirty(player);
            Debug.Log($"[CarriageFix] Batas pemain di Gerbong 1 di-update ke Inspector: minX={calculatedMinX:F2}, maxX={calculatedMaxX:F2}");
        }

        Selection.activeGameObject = g2Obj;
        EditorUtility.DisplayDialog("Sukses!", 
            "Batas pemain dan posisi gerbong berhasil diperbaiki!\n\n" +
            "1. Batas gerak pemain di Gerbong 1 sekarang otomatis diatur pas di dalam dinding gerbong (tidak akan tembus lagi!).\n" +
            "2. Komponen ParallaxBackground telah dilepas dari interior Gerbong (Gerbong 1 tidak akan ikut terseret).\n" +
            $"3. Gerbong 1 berada di posisi X = -0.46, dan Gerbong 2 di X = {targetG2X:F1} (jarak 60 unit yang sangat lega).\n" +
            "4. Pintu dan sistem teleportasi otomatis tetap berfungsi sempurna.", 
            "OK");
    }

    [MenuItem("Tools/NPC 2/Setup NPC 2 Manager & Poster Rute")]
    public static void SetupNPC2ManagerAndPoster()
    {
        // 1. Buat atau cari NPC2Manager
        NPC2Manager manager = Object.FindObjectOfType<NPC2Manager>();
        if (manager == null)
        {
            GameObject managerObj = new GameObject("[NPC 2 Manager]");
            manager = managerObj.AddComponent<NPC2Manager>();
            Undo.RegisterCreatedObjectUndo(managerObj, "Create NPC 2 Manager");
        }

        TimerUI timer = TimerUI.Instance ?? Object.FindObjectOfType<TimerUI>();
        if (timer != null)
        {
            SerializedObject soM = new SerializedObject(manager);
            soM.FindProperty("timerUI").objectReferenceValue = timer;
            soM.ApplyModifiedProperties();
            EditorUtility.SetDirty(manager);
        }

        // 2. Cari Gerbong 2
        GameObject g2Obj = GameObject.Find("Gerbong_2");
        if (g2Obj == null)
        {
            foreach (var c in Object.FindObjectsOfType<TrainCarriage>())
            {
                if (c.CarriageName.Contains("2") || c.name.Contains("2"))
                {
                    g2Obj = c.gameObject;
                    break;
                }
            }
        }

        if (g2Obj == null)
        {
            EditorUtility.DisplayDialog("Perhatian", "Objek Gerbong_2 tidak ditemukan di Scene. Pastikan Gerbong 2 sudah ada di Hierarchy.", "OK");
            return;
        }

        // 3. Buat atau perbarui Poster_Rute_Kereta di dinding Gerbong 2
        GameObject posterObj = GameObject.Find("Poster_Rute_Kereta");
        if (posterObj == null)
        {
            posterObj = new GameObject("Poster_Rute_Kereta");
            Undo.RegisterCreatedObjectUndo(posterObj, "Create Poster Rute Kereta");
        }

        // Posisikan poster di dinding Gerbong 2 (sedikit di kiri tengah gerbong)
        posterObj.transform.SetParent(g2Obj.transform, true);
        float posterWorldX = g2Obj.transform.position.x - 2f;
        float posterWorldY = 0.5f;
        posterObj.transform.position = new Vector3(posterWorldX, posterWorldY, -0.2f);

        // Pasang SpriteRenderer untuk visual poster jika belum ada
        SpriteRenderer sr = posterObj.GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = posterObj.AddComponent<SpriteRenderer>();
        }
        sr.sortingOrder = 4; // Di depan background gerbong

        // Buat Texture poster sederhana jika belum ada sprite
        if (sr.sprite == null)
        {
            Texture2D tex = new Texture2D(64, 84);
            Color paperBg = new Color(0.92f, 0.90f, 0.82f, 1f); // Kertas krem vintage
            Color borderCol = new Color(0.25f, 0.15f, 0.08f, 1f); // Bingkai kayu cokelat tua
            for (int x = 0; x < 64; x++)
            {
                for (int y = 0; y < 84; y++)
                {
                    bool isBorder = (x < 3 || x >= 61 || y < 3 || y >= 81);
                    tex.SetPixel(x, y, isBorder ? borderCol : paperBg);
                }
            }
            tex.Apply();
            Sprite posterSprite = Sprite.Create(tex, new Rect(0, 0, 64, 84), new Vector2(0.5f, 0.5f), 50f);
            sr.sprite = posterSprite;
        }

        // Pasang BoxCollider2D trigger
        BoxCollider2D col = posterObj.GetComponent<BoxCollider2D>();
        if (col == null)
        {
            col = posterObj.AddComponent<BoxCollider2D>();
        }
        col.size = new Vector2(1.5f, 2.2f);
        col.isTrigger = true;

        // Pasang TrainRoutePoster script
        TrainRoutePoster posterScript = posterObj.GetComponent<TrainRoutePoster>();
        if (posterScript == null)
        {
            posterScript = posterObj.AddComponent<TrainRoutePoster>();
        }

        // Pasang prompt teks melayang "[E] Periksa Poster"
        Transform promptTrans = posterObj.transform.Find("Prompt_Text");
        GameObject promptObj;
        if (promptTrans == null)
        {
            promptObj = new GameObject("Prompt_Text");
            promptObj.transform.SetParent(posterObj.transform, false);
            promptObj.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            TextMeshPro tmp = promptObj.AddComponent<TextMeshPro>();
            tmp.text = "[E] Periksa Poster Rute";
            tmp.fontSize = 3.5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.95f, 0.5f, 1f);
        }
        else
        {
            promptObj = promptTrans.gameObject;
        }
        promptObj.SetActive(false);

        // Hubungkan interactionPrompt ke TrainRoutePoster via SerializedObject
        SerializedObject soPoster = new SerializedObject(posterScript);
        soPoster.FindProperty("interactionPrompt").objectReferenceValue = promptObj;
        soPoster.ApplyModifiedProperties();

        EditorUtility.SetDirty(posterObj);
        EditorUtility.SetDirty(g2Obj);

        Selection.activeGameObject = posterObj;
        EditorUtility.DisplayDialog("Sukses!",
            "Tahap 1 & 2 Berhasil Dikonfigurasi!\n\n" +
            "1. NPC 2 Manager aktif dan terhubung ke TimerUI.\n" +
            "2. Objek 'Poster_Rute_Kereta' telah dipasang di dinding Gerbong 2.\n" +
            "3. Pemain dapat mendekati poster dan menekan [E] untuk membaca kode stasiun (852).",
            "OK");
    }

    private const string PATH_GEMBOK_FRAME = "Assets/Aset/Gembok_Frame.png";
    private const string PATH_TUMBLER_PLATE = "Assets/Aset/Tumbler_Plate.png";
    private const string PATH_TUMBLER_SHADOW = "Assets/Aset/Tumbler_Shadow.png";

    [MenuItem("Tools/NPC 2/Generate Aset Gembok Sliced (Frame, Plate, Shadow)")]
    public static void GenerateSlicedLockAssetsMenu()
    {
        EnsureSlicedAssetsExist(true);
        EditorUtility.DisplayDialog("Sukses!", 
            "Aset Gembok Sliced berhasil dibuat di Assets/Aset/:\n\n" +
            "1. Gembok_Frame.png (Bingkai depan dengan 3 jendela transparan)\n" +
            "2. Tumbler_Plate.png (Plat logam silinder yang bergerak bersama angka)\n" +
            "3. Tumbler_Shadow.png (Bayangan kelengkungan 3D silinder)\n\n" +
            "Kamu bisa langsung menimpa (overwrite) gambar-gambar tersebut kapan saja jika ingin mengubah desain seninya!", 
            "OK");
    }

    [InitializeOnLoadMethod]
    public static void EnsureGembokAssetCopied()
    {
        EnsureSlicedAssetsExist(false);
    }

    /// <summary>
    /// Memastikan 3 aset visual gembok koper sliced (Bingkai Jendela Transparan, Plat Bergerak, Bayangan 3D)
    /// telah di-generate ke Assets/Aset/ dan diatur sebagai Sprite (2D and UI).
    /// </summary>
    public static void EnsureSlicedAssetsExist(bool forceRecreate = false)
    {
        string frameFullPath = Application.dataPath + "/Aset/Gembok_Frame.png";
        string plateFullPath = Application.dataPath + "/Aset/Tumbler_Plate.png";
        string shadowFullPath = Application.dataPath + "/Aset/Tumbler_Shadow.png";

        if (!forceRecreate && System.IO.File.Exists(frameFullPath) && System.IO.File.Exists(plateFullPath) && System.IO.File.Exists(shadowFullPath))
        {
            return;
        }

        // Cari sumber gambar gembok asli yang diunggah
        string[] searchPaths = new string[]
        {
            Application.dataPath + "/Aset/Gembok.png",
            @"C:\Users\Napal\.gemini\antigravity-ide\brain\ef6e5bb4-1d35-465c-8520-6cef42ce760f\.user_uploaded\media_1792082015033.jpg",
            @"C:\Users\Napal\.gemini\antigravity-ide\brain\ef6e5bb4-1d35-465c-8520-6cef42ce760f\.tempmediaStorage\media_1792082154905.jpg"
        };

        string foundSource = null;
        foreach (var p in searchPaths)
        {
            if (System.IO.File.Exists(p))
            {
                foundSource = p;
                break;
            }
        }

        if (foundSource == null)
        {
            Debug.LogWarning("[PopupUIBuilder] Sumber gambar gembok tidak ditemukan!");
            return;
        }

        byte[] rawBytes = System.IO.File.ReadAllBytes(foundSource);
        Texture2D sourceTex = new Texture2D(2, 2);
        sourceTex.LoadImage(rawBytes);

        int w = sourceTex.width; // 1024
        int h = sourceTex.height; // 576

        string dir = Application.dataPath + "/Aset";
        if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);

        // Salin juga file aslinya ke Gembok.png jika belum ada
        string gembokCopyPath = Application.dataPath + "/Aset/Gembok.png";
        if (!System.IO.File.Exists(gembokCopyPath))
        {
            System.IO.File.Copy(foundSource, gembokCopyPath, true);
            AssetDatabase.ImportAsset("Assets/Aset/Gembok.png", ImportAssetOptions.ForceUpdate);
            SetSpriteImportSettings("Assets/Aset/Gembok.png");
        }

        // 1. GENERATE Gembok_Frame.png (Bingkai luar dengan 3 jendela transparan)
        Texture2D frameTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color pixel = sourceTex.GetPixel(x, y);

                bool inW1 = (x >= 122 && x <= 296 && y >= 112 && y <= 464);
                bool inW2 = (x >= 425 && x <= 599 && y >= 112 && y <= 464);
                bool inW3 = (x >= 728 && x <= 902 && y >= 112 && y <= 464);

                if (inW1 || inW2 || inW3)
                {
                    int minX = inW1 ? 122 : (inW2 ? 425 : 728);
                    int maxX = inW1 ? 296 : (inW2 ? 599 : 902);
                    int minY = 112;
                    int maxY = 464;

                    int edgeDist = Mathf.Min(Mathf.Min(x - minX, maxX - x), Mathf.Min(y - minY, maxY - y));
                    if (edgeDist < 4)
                    {
                        float alpha = 1f - (edgeDist / 4f);
                        pixel.a = alpha;
                        frameTex.SetPixel(x, y, pixel);
                    }
                    else
                    {
                        frameTex.SetPixel(x, y, Color.clear);
                    }
                }
                else
                {
                    frameTex.SetPixel(x, y, pixel);
                }
            }
        }
        frameTex.Apply();
        System.IO.File.WriteAllBytes(frameFullPath, frameTex.EncodeToPNG());

        // 2. GENERATE Tumbler_Plate.png (Crop plat logam dari jendela tengah)
        int plateW = 174;
        int plateH = 116;
        Texture2D plateTex = new Texture2D(plateW, plateH, TextureFormat.RGBA32, false);
        for (int py = 0; py < plateH; py++)
        {
            for (int px = 0; px < plateW; px++)
            {
                Color c = sourceTex.GetPixel(425 + px, 230 + py);
                plateTex.SetPixel(px, py, c);
            }
        }
        plateTex.Apply();
        System.IO.File.WriteAllBytes(plateFullPath, plateTex.EncodeToPNG());

        // 3. GENERATE Tumbler_Shadow.png (Bayangan kelengkungan 3D silinder)
        int shadowW = 174;
        int shadowH = 352;
        Texture2D shadowTex = new Texture2D(shadowW, shadowH, TextureFormat.RGBA32, false);
        for (int py = 0; py < shadowH; py++)
        {
            float ny = (float)py / (shadowH - 1);
            float distFromCenter = Mathf.Abs(ny - 0.5f) * 2f; // 0 di tengah, 1 di ujung atas/bawah

            float shadowAlpha = 0f;
            if (distFromCenter > 0.30f)
            {
                float t = (distFromCenter - 0.30f) / 0.70f;
                shadowAlpha = Mathf.SmoothStep(0f, 0.88f, t);
            }

            for (int px = 0; px < shadowW; px++)
            {
                shadowTex.SetPixel(px, py, new Color(0f, 0f, 0f, shadowAlpha));
            }
        }
        shadowTex.Apply();
        System.IO.File.WriteAllBytes(shadowFullPath, shadowTex.EncodeToPNG());

        // Import aset ke Unity AssetDatabase
        AssetDatabase.ImportAsset(PATH_GEMBOK_FRAME, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(PATH_TUMBLER_PLATE, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(PATH_TUMBLER_SHADOW, ImportAssetOptions.ForceUpdate);

        SetSpriteImportSettings(PATH_GEMBOK_FRAME);
        SetSpriteImportSettings(PATH_TUMBLER_PLATE);
        SetSpriteImportSettings(PATH_TUMBLER_SHADOW);
        SetSpriteImportSettings("Assets/Aset/image 36.png");
        SetSpriteImportSettings("Assets/Aset/image 32.png");
        SetSpriteImportSettings("Assets/Aset/Anim/NPC Ibu Ibu/Mask group (4).png");
        SetSpriteImportSettings("Assets/Aset/Anim/NPC Ibu Ibu/Mask group (5).png");

        Debug.Log("[PopupUIBuilder] Aset Sliced & Sprites berhasil di-import!");
    }

    private static void SetSpriteImportSettings(string assetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }
    }

    [MenuItem("Tools/NPC 2/Setup Koper & UI Gembok 3-Digit")]
    public static void SetupSuitcaseAndLockUI()
    {
        // 1. Pastikan aset Gembok Sliced sudah di-generate dan di-import sebagai Sprite
        EnsureSlicedAssetsExist(false);

        Sprite frameSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PATH_GEMBOK_FRAME);
        Sprite plateSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PATH_TUMBLER_PLATE);
        Sprite shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PATH_TUMBLER_SHADOW);

        // 2. Pastikan Canvas ada
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();
            Undo.RegisterCreatedObjectUndo(canvasObj, "Create Canvas");
        }

        // 3. Buat atau cari SuitcaseLockUI di Canvas
        SuitcaseLockUI lockUI = Object.FindObjectOfType<SuitcaseLockUI>();
        if (lockUI == null)
        {
            GameObject lockUIObj = new GameObject("SuitcaseLockUI");
            lockUIObj.transform.SetParent(canvas.transform, false);
            lockUI = lockUIObj.AddComponent<SuitcaseLockUI>();
            Undo.RegisterCreatedObjectUndo(lockUIObj, "Create Suitcase Lock UI");
        }

        // Hubungkan Sprite Sliced ke SuitcaseLockUI
        SerializedObject soLockUI = new SerializedObject(lockUI);
        if (frameSprite != null)
        {
            SerializedProperty propFrame = soLockUI.FindProperty("lockFrameSprite");
            if (propFrame != null) propFrame.objectReferenceValue = frameSprite;
        }
        if (plateSprite != null)
        {
            SerializedProperty propPlate = soLockUI.FindProperty("tumblerPlateSprite");
            if (propPlate != null) propPlate.objectReferenceValue = plateSprite;
        }
        if (shadowSprite != null)
        {
            SerializedProperty propShadow = soLockUI.FindProperty("tumblerShadowSprite");
            if (propShadow != null) propShadow.objectReferenceValue = shadowSprite;
        }
        soLockUI.ApplyModifiedProperties();

        // Rakit UI Berlapis secara otomatis
        lockUI.BuildUIAutomatically();
        EditorUtility.SetDirty(lockUI);

        // 4. Cari Gerbong 2
        GameObject g2Obj = GameObject.Find("Gerbong_2");
        if (g2Obj == null)
        {
            foreach (var c in Object.FindObjectsOfType<TrainCarriage>())
            {
                if (c.CarriageName.Contains("2") || c.name.Contains("2"))
                {
                    g2Obj = c.gameObject;
                    break;
                }
            }
        }

        if (g2Obj == null)
        {
            EditorUtility.DisplayDialog("Perhatian", "Objek Gerbong_2 tidak ditemukan di Scene!", "OK");
            return;
        }

        // 5. Buat atau perbarui Suitcase_Object di Gerbong 2
        GameObject suitcaseObj = GameObject.Find("Suitcase_Object");
        if (suitcaseObj == null)
        {
            suitcaseObj = new GameObject("Suitcase_Object");
            Undo.RegisterCreatedObjectUndo(suitcaseObj, "Create Suitcase Object");
        }

        suitcaseObj.transform.SetParent(g2Obj.transform, true);
        float suitcaseX = g2Obj.transform.position.x + 0.5f;
        float suitcaseY = -1.8f;
        suitcaseObj.transform.position = new Vector3(suitcaseX, suitcaseY, -0.3f);

        // Pasang SpriteRenderer (ambil Koper.png jika sprite masih kosong)
        SpriteRenderer sr = suitcaseObj.GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = suitcaseObj.AddComponent<SpriteRenderer>();
        }
        sr.sortingOrder = 4;
        if (sr.sprite == null)
        {
            Sprite koperSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Koper.png");
            if (koperSprite != null) sr.sprite = koperSprite;
        }

        // Pasang BoxCollider2D trigger
        BoxCollider2D col = suitcaseObj.GetComponent<BoxCollider2D>();
        if (col == null)
        {
            col = suitcaseObj.AddComponent<BoxCollider2D>();
        }
        col.size = new Vector2(1.4f, 1.0f);
        col.isTrigger = true;

        // Pasang SuitcaseObject script
        SuitcaseObject suitcaseScript = suitcaseObj.GetComponent<SuitcaseObject>();
        if (suitcaseScript == null)
        {
            suitcaseScript = suitcaseObj.AddComponent<SuitcaseObject>();
        }

        // Pasang prompt teks melayang "[E] Periksa Koper"
        Transform promptTrans = suitcaseObj.transform.Find("Prompt_Text");
        GameObject promptObj;
        if (promptTrans == null)
        {
            promptObj = new GameObject("Prompt_Text");
            promptObj.transform.SetParent(suitcaseObj.transform, false);
            promptObj.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            TextMeshPro tmp = promptObj.AddComponent<TextMeshPro>();
            tmp.text = "[E] Periksa Koper";
            tmp.fontSize = 3.5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.9f, 0.4f, 1f);
        }
        else
        {
            promptObj = promptTrans.gameObject;
        }
        promptObj.SetActive(false);

        // Cari gambar clueIcon image 20 atau Petunjuk 1 jika ada
        Sprite clueSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Petunjuk 1.png") 
                         ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/image 20.png");

        SerializedObject soSuitcase = new SerializedObject(suitcaseScript);
        soSuitcase.FindProperty("interactionPrompt").objectReferenceValue = promptObj;
        soSuitcase.FindProperty("promptTMP").objectReferenceValue = promptObj.GetComponent<TextMeshPro>();
        if (clueSprite != null)
        {
            soSuitcase.FindProperty("clueIcon").objectReferenceValue = clueSprite;
        }
        soSuitcase.ApplyModifiedProperties();

        EditorUtility.SetDirty(suitcaseObj);
        EditorUtility.SetDirty(g2Obj);

        Selection.activeGameObject = suitcaseObj;
        EditorUtility.DisplayDialog("Sukses!",
            "UI Gembok Sliced & Animasi Silinder Bergerak Berhasil Dikonfigurasi!\n\n" +
            "1. Sistem Berlapis Aktif:\n" +
            "   - 'Gembok_Frame.png': Bingkai kuningan di depan dengan jendela tembus pandang.\n" +
            "   - 'Tumbler_Plate.png': Plat logam silinder yang bergerak serempak dengan angka.\n" +
            "   - 'Tumbler_Shadow.png': Overlay bayangan 3D silinder otomatis.\n" +
            "   - Tombol Panah Emas (▲ / ▼) aktif di atas & bawah silinder.\n" +
            "2. File placeholder PNG telah tersimpan di folder 'Assets/Aset/'. Kamu bisa menimpa filenya langsung kapan saja!\n" +
            "3. Pemain bisa memutar silinder dengan klik tombol panah, klik plat, atau Scroll Mouse!",
            "OK");
    }

    [MenuItem("Tools/NPC 2/Setup Tahap 4 (NPC 2 Ibu-ibu & Rutinitas Toilet)")]
    public static void SetupTahap4_NPC2Character()
    {
        // 1. Cari Gerbong 2
        GameObject g2Obj = GameObject.Find("Gerbong_2");
        if (g2Obj == null)
        {
            foreach (var c in Object.FindObjectsOfType<TrainCarriage>())
            {
                if (c.CarriageName.Contains("2") || c.name.Contains("2"))
                {
                    g2Obj = c.gameObject;
                    break;
                }
            }
        }

        if (g2Obj == null)
        {
            EditorUtility.DisplayDialog("Perhatian", "Objek Gerbong_2 tidak ditemukan di Scene!", "OK");
            return;
        }

        // 2. Pastikan NPC2Manager ada
        NPC2Manager manager = Object.FindObjectOfType<NPC2Manager>();
        if (manager == null)
        {
            SetupNPC2ManagerAndPoster();
            manager = Object.FindObjectOfType<NPC2Manager>();
        }

        // 3. Buat Waypoint Titik Duduk (Seat_Point) di samping meja koper
        Transform seatTrans = g2Obj.transform.Find("Seat_Point_NPC2");
        GameObject seatObj;
        if (seatTrans == null)
        {
            seatObj = new GameObject("Seat_Point_NPC2");
            seatObj.transform.SetParent(g2Obj.transform, false);
            seatObj.transform.localPosition = new Vector3(1.6f, 0.45f, 0f);
            Undo.RegisterCreatedObjectUndo(seatObj, "Create Seat Point NPC2");
        }
        else
        {
            seatObj = seatTrans.gameObject;
        }

        // 4. Buat Waypoint Titik Toilet (Toilet_Point) di dekat pintu kanan Gerbong 2
        Transform toiletTrans = g2Obj.transform.Find("Toilet_Point_NPC2");
        GameObject toiletObj;
        if (toiletTrans == null)
        {
            toiletObj = new GameObject("Toilet_Point_NPC2");
            toiletObj.transform.SetParent(g2Obj.transform, false);
            toiletObj.transform.localPosition = new Vector3(6.8f, 0.45f, 0f);
            Undo.RegisterCreatedObjectUndo(toiletObj, "Create Toilet Point NPC2");
        }
        else
        {
            toiletObj = toiletTrans.gameObject;
        }

        // 5. Buat atau perbarui Karakter NPC 2 (Ibu-ibu Koper)
        GameObject npc2Obj = GameObject.Find("NPC2_IbuKoper");
        if (npc2Obj == null)
        {
            npc2Obj = new GameObject("NPC2_IbuKoper");
            Undo.RegisterCreatedObjectUndo(npc2Obj, "Create NPC 2 Ibu Koper");
        }

        npc2Obj.transform.SetParent(g2Obj.transform, true);
        npc2Obj.transform.position = new Vector3(g2Obj.transform.position.x + 1.6f, -1.35f, -0.4f);
        npc2Obj.transform.localScale = new Vector3(-0.85f, 0.85f, 1f); // Hadap kiri ke arah meja & koper

        // SpriteRenderer
        SpriteRenderer sr = npc2Obj.GetComponent<SpriteRenderer>();
        if (sr == null) sr = npc2Obj.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 5;

        // Muat sprite visual Ibu-ibu (Mask group (4).png & Mask group (5).png)
        Sprite sitSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Anim/NPC Ibu Ibu/Mask group (4).png");
        Sprite altSitSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Anim/NPC Ibu Ibu/Mask group (5).png");
        if (sitSprite != null) sr.sprite = sitSprite;

        // BoxCollider2D trigger
        BoxCollider2D col = npc2Obj.GetComponent<BoxCollider2D>();
        if (col == null) col = npc2Obj.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.2f, 2.2f);
        col.isTrigger = true;

        // Pasang Script NPC2Character
        NPC2Character npc2Script = npc2Obj.GetComponent<NPC2Character>();
        if (npc2Script == null) npc2Script = npc2Obj.AddComponent<NPC2Character>();

        // Prompt Teks Melayang "[E] Bicara"
        Transform promptTrans = npc2Obj.transform.Find("Prompt_Text");
        GameObject promptObj;
        if (promptTrans == null)
        {
            promptObj = new GameObject("Prompt_Text");
            promptObj.transform.SetParent(npc2Obj.transform, false);
            promptObj.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            TextMeshPro tmp = promptObj.AddComponent<TextMeshPro>();
            tmp.text = "[E] Bicara";
            tmp.fontSize = 3.5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.9f, 0.4f, 1f);
        }
        else
        {
            promptObj = promptTrans.gameObject;
        }
        promptObj.SetActive(false);

        // Sambungkan Serialized Properties ke NPC2Character
        SerializedObject soNPC2 = new SerializedObject(npc2Script);
        soNPC2.FindProperty("seatPoint").objectReferenceValue = seatObj.transform;
        soNPC2.FindProperty("toiletPoint").objectReferenceValue = toiletObj.transform;
        if (sitSprite != null) soNPC2.FindProperty("sittingSprite").objectReferenceValue = sitSprite;
        if (altSitSprite != null) soNPC2.FindProperty("altSittingSprite").objectReferenceValue = altSitSprite;
        soNPC2.FindProperty("interactionPrompt").objectReferenceValue = promptObj;
        soNPC2.FindProperty("promptTMP").objectReferenceValue = promptObj.GetComponent<TextMeshPro>();
        soNPC2.ApplyModifiedProperties();

        EditorUtility.SetDirty(npc2Obj);
        EditorUtility.SetDirty(g2Obj);

        Selection.activeGameObject = npc2Obj;
        EditorUtility.DisplayDialog("Sukses!",
            "Tahap 4 (Karakter NPC 2 Ibu-ibu & Rutinitas Toilet) Berhasil Dikonfigurasi!\n\n" +
            "1. Karakter 'NPC2_IbuKoper' diposisikan di kursi samping meja Gerbong 2.\n" +
            "2. Jadwal Rutinitas Otomatis:\n" +
            "   - 11:00 - 11:15: Duduk menjaga koper. Bisa diajak bicara [E].\n" +
            "   - 11:15: Berdiri dan berjalan ke toilet (Koper kosong tanpa pengawasan!).\n" +
            "   - 11:27: Keluar dari toilet, berjalan kembali ke meja, dan memeriksa koper:\n" +
            "     * Jika koper dibiarkan terbuka -> NPC 2 berteriak, memanggil kondektur, layar fade to black & reset loop!\n" +
            "     * Jika koper ditutup rapi & Petunjuk diambil -> Puzzle WIN & memicu NPC 3 di Gerbong 1!",
            "OK");
    }

    [MenuItem("Tools/Sistem Dialog/Rakit UI Dialog di Scene Sekarang (Edit Mode)")]
    [MenuItem("Tools/Sistem Dialog/Setup UI Dialog Visual Novel (Homescapes Style)")]
    [MenuItem("Tools/NPC 2/Setup UI Dialog Visual Novel (Homescapes Style)")]
    [MenuItem("Tools/NPC 2/Rakit UI Dialog di Scene Sekarang (Edit Mode)")]
    public static void SetupNPCDialogueUIMenu()
    {
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            CreatePopupUIInScene();
            canvas = Object.FindObjectOfType<Canvas>();
        }

        Transform targetParent = canvas.transform.Find("[HUD & SYSTEM]") 
                              ?? canvas.transform.Find("[NPC 2 - GERBONG 2]") 
                              ?? canvas.transform;

        NPCDialogueUI dialogue = Object.FindObjectOfType<NPCDialogueUI>();
        if (dialogue == null)
        {
            GameObject dialogueObj = new GameObject("NPCDialogueUI");
            dialogueObj.transform.SetParent(targetParent, false);
            dialogue = dialogueObj.AddComponent<NPCDialogueUI>();
            Undo.RegisterCreatedObjectUndo(dialogueObj, "Create NPC Dialogue UI");
        }
        else
        {
            if (dialogue.transform.parent != targetParent) dialogue.transform.SetParent(targetParent, false);
        }

        dialogue.BuildUIAutomatically();
        dialogue.ShowInScene();
        EditorUtility.SetDirty(dialogue);

        GameObject selectTarget = dialogue.DialogueBoxBg != null ? dialogue.DialogueBoxBg.gameObject : dialogue.DialogueRoot;
        if (selectTarget != null)
        {
            Selection.activeGameObject = selectTarget;
            SceneView.lastActiveSceneView?.FrameSelected();
        }

        EditorUtility.DisplayDialog("Sukses!",
            "UI Dialog Karakter Bergaya Visual Novel Berhasil Dimunculkan di Scene!\n\n" +
            "Objek sudah aktif di Scene View dan Hierarchy:\n" +
            "• Dialogue_Box (Kotak dialog krem di bawah)\n" +
            "• Character_Portrait (Foto karakter di kiri)\n" +
            "• Name_Badge & Dialogue_Text (Plat nama & Teks)\n\n" +
            "Silakan geser atau atur tata letak (layout) sesuka Anda dengan Rect Tool (T)!\n" +
            "(UI akan otomatis tersembunyi saat game dimainkan)",
            "OK");
    }

    [MenuItem("Tools/NPC 2/Setup LENGKAP Semua Tahap (1, 2, 3, 4)")]
    public static void SetupAllNPC2Stages()
    {
        // Jalankan Tahap 1 & 2: NPC 2 Manager & Poster Rute
        SetupNPC2ManagerAndPoster();

        // Jalankan Tahap 3: Koper & UI Gembok 3-Digit
        SetupSuitcaseAndLockUI();

        // Jalankan Tahap 4: NPC 2 Ibu-ibu & Rutinitas Toilet
        SetupTahap4_NPC2Character();

        // Setup UI Dialog Visual Novel (Homescapes Style)
        SetupNPCDialogueUIMenu();

        // Rapikan Hierarki ke dalam folder-folder terstruktur
        OrganizeAndCleanUIHierarchy();

        EditorUtility.DisplayDialog("Sukses Besar!",
            "SELURUH TAHAP PUZZLE NPC 2 (Tahap 1, 2, 3, 4 + DIALOG UI) TELAH AKTIF!\n\n" +
            "• Tahap 1 & 2: Poster Rute Kereta (Kode 852) & Sistem Waktu Game.\n" +
            "• Tahap 3: Koper Gembok 3-Digit dengan Animasi Silinder Bergerak & 6 Tombol Panah Emas.\n" +
            "• Tahap 4: Karakter Ibu-ibu Penumpang di Gerbong 2 lengkap dengan rutinitas toilet dan deteksi Win/Fail.\n" +
            "• UI Dialog: Tampilan Dialog Visual Novel (Homescapes Style) dengan Portrait & Name Badge!\n" +
            "• Hierarki UI: Sudah dirapikan rapi ke dalam folder [NPC 1] dan [NPC 2]!",
            "SIAP DIMAINKAN!");
    }

    [MenuItem("Tools/Rapikan & Atur Hierarki UI (NPC 1 & NPC 2)")]
    public static void OrganizeAndCleanUIHierarchy()
    {
        // 1. Pastikan Canvas & EventSystem ada
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            CreatePopupUIInScene();
            canvas = Object.FindObjectOfType<Canvas>();
        }

        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        // 2. Buat / Cari Folder Parent terstruktur di bawah Canvas
        Transform hudGroup = GetOrCreateCategoryFolder(canvas.transform, "[HUD & SYSTEM]");
        Transform npc1Group = GetOrCreateCategoryFolder(canvas.transform, "[NPC 1 - GERBONG 1]");
        Transform npc2Group = GetOrCreateCategoryFolder(canvas.transform, "[NPC 2 - GERBONG 2]");

        // 3. Masukkan Objek Sistem & HUD ke [HUD & SYSTEM] (mencari rekursif jika ada di subfolder lain)
        MoveIfExists(canvas.transform, "Popup_Overlay", hudGroup);
        MoveIfExists(canvas.transform, "Timer_Clock", hudGroup);
        MoveIfExists(canvas.transform, "Inventory_Root", hudGroup);
        MoveIfExists(canvas.transform, "ScreenFader", hudGroup);
        MoveIfExists(canvas.transform, "NPCDialogueUI", hudGroup);
        MoveIfExists(canvas.transform, "NPCDialogue_Root", hudGroup);

        TimerUI timer = Object.FindObjectOfType<TimerUI>();
        if (timer != null && timer.transform.parent != hudGroup)
        {
            timer.transform.SetParent(hudGroup, false);
        }

        // Pastikan Popup_Overlay ada di [HUD & SYSTEM]
        Transform overlayTrans = hudGroup.Find("Popup_Overlay") ?? canvas.transform.Find("Popup_Overlay");
        GameObject overlayObj;
        if (overlayTrans == null)
        {
            overlayObj = new GameObject("Popup_Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            overlayObj.transform.SetParent(hudGroup, false);
            RectTransform oRT = overlayObj.GetComponent<RectTransform>();
            oRT.anchorMin = Vector2.zero;
            oRT.anchorMax = Vector2.one;
            oRT.offsetMin = Vector2.zero;
            oRT.offsetMax = Vector2.zero;
            Image oImg = overlayObj.GetComponent<Image>();
            oImg.color = new Color(0f, 0f, 0f, 0.75f);
            overlayObj.SetActive(false);
        }
        else
        {
            overlayObj = overlayTrans.gameObject;
            if (overlayObj.transform.parent != hudGroup) overlayObj.transform.SetParent(hudGroup, false);
        }

        // Pastikan Sistem Dialog Modular ada di [HUD & SYSTEM]
        NPCDialogueUI dialogue = Object.FindObjectOfType<NPCDialogueUI>();
        if (dialogue == null)
        {
            GameObject dialogueObj = new GameObject("NPCDialogueUI");
            dialogueObj.transform.SetParent(hudGroup, false);
            dialogue = dialogueObj.AddComponent<NPCDialogueUI>();
            Undo.RegisterCreatedObjectUndo(dialogueObj, "Create NPC Dialogue UI");
        }
        else
        {
            if (dialogue.transform.parent != hudGroup) dialogue.transform.SetParent(hudGroup, false);
        }

        dialogue.BuildUIAutomatically();
        if (dialogue.DialogueRoot != null)
        {
            if (dialogue.DialogueRoot.transform.parent != hudGroup)
            {
                dialogue.DialogueRoot.transform.SetParent(hudGroup, false);
            }
            dialogue.DialogueRoot.SetActive(false); // Nonaktifkan agar tidak menutupi layar saat game dimainkan
        }
        EditorUtility.SetDirty(dialogue);

        // 4. KONFIGURASI NPC 1 (GERBONG 1):
        // Muat Sprite Koran (Petunjuk 1.png)
        Sprite koranSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Petunjuk 1.png");

        // Buat atau rapikan Pop-up khusus Koran Petunjuk 1 di bawah folder [NPC 1 - GERBONG 1]
        ItemPopupUI popupPetunjuk1 = CreateOrGetPopupPanel(npc1Group, "Popup_Petunjuk1_Koran",
            "Petunjuk 1: Koran Misterius",
            "Koran bertanggal lama 'Daily Newes' yang tertinggal di atas meja gerbong.\n\n" +
            "Judul Utama: 'MYSTERY TRAIN DISAPPEARANCE - LAST SEEN POLICE SEARCH'. " +
            "Berita mengenai hilangnya sebuah kereta ekspres secara misterius beberapa tahun silam...",
            koranSprite, overlayObj);

        // Cari objek 'image 20' di meja Gerbong 1 (termasuk jika dalam kondisi nonaktif)
        GameObject image20Obj = GameObject.Find("image 20") ?? GameObject.Find("Barang_DiMeja");
        if (image20Obj == null)
        {
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t.hideFlags == HideFlags.None && (t.name == "image 20" || t.name == "Barang_DiMeja"))
                {
                    image20Obj = t.gameObject;
                    break;
                }
            }
        }

        if (image20Obj != null)
        {
            SpriteRenderer sr20 = image20Obj.GetComponent<SpriteRenderer>();
            if (sr20 != null && koranSprite != null) sr20.sprite = koranSprite;

            // Pastikan memiliki BoxCollider2D trigger
            BoxCollider2D c20 = image20Obj.GetComponent<BoxCollider2D>();
            if (c20 == null)
            {
                c20 = Undo.AddComponent<BoxCollider2D>(image20Obj) ?? image20Obj.AddComponent<BoxCollider2D>();
            }
            if (c20 != null)
            {
                c20.size = new Vector2(1.5f, 1.5f);
                c20.isTrigger = true;
            }

            PickupItem pickup = image20Obj.GetComponent<PickupItem>();
            if (pickup == null)
            {
                pickup = Undo.AddComponent<PickupItem>(image20Obj) ?? image20Obj.AddComponent<PickupItem>();
            }

            if (pickup != null)
            {
                pickup.SetItemInfo(
                    "Petunjuk 1: Koran Misterius",
                    "Koran bertanggal lama 'Daily Newes' yang tertinggal di atas meja gerbong.\n\n" +
                    "Judul Utama: 'MYSTERY TRAIN DISAPPEARANCE - LAST SEEN POLICE SEARCH'. " +
                    "Berita mengenai hilangnya sebuah kereta ekspres secara misterius beberapa tahun silam...",
                    koranSprite
                );
                pickup.SetCustomPopup(popupPetunjuk1);
                EditorUtility.SetDirty(pickup);
            }
            image20Obj.SetActive(true);
            EditorUtility.SetDirty(image20Obj);
        }

        // Sambungkan & Konfigurasi Fitur Dialog Interaktif pada TrainNPC di Gerbong 1
        TrainNPC trainNPC = Object.FindObjectOfType<TrainNPC>();
        if (trainNPC != null)
        {
            SerializedObject soNPC1 = new SerializedObject(trainNPC);
            if (image20Obj != null && soNPC1.FindProperty("existingItemToActivate") != null) 
                soNPC1.FindProperty("existingItemToActivate").objectReferenceValue = image20Obj;

            Sprite pelayanSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/NPC Pelayan Duduk.png")
                                ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Anim/NPC Pelayan/Duduk/1.png");
            if (pelayanSprite != null)
            {
                if (soNPC1.FindProperty("sittingSprite") != null) soNPC1.FindProperty("sittingSprite").objectReferenceValue = pelayanSprite;
                if (soNPC1.FindProperty("dialoguePortrait") != null) soNPC1.FindProperty("dialoguePortrait").objectReferenceValue = pelayanSprite;
            }
            if (soNPC1.FindProperty("characterName") != null) soNPC1.FindProperty("characterName").stringValue = "Pelayan Kereta";
            if (soNPC1.FindProperty("canTalk") != null) soNPC1.FindProperty("canTalk").boolValue = true;
            if (soNPC1.FindProperty("enableDialogue") != null) soNPC1.FindProperty("enableDialogue").boolValue = true;
            soNPC1.ApplyModifiedProperties();

            // Pastikan BoxCollider2D trigger ada pada TrainNPC
            BoxCollider2D bc1 = trainNPC.GetComponent<BoxCollider2D>();
            if (bc1 == null) bc1 = trainNPC.gameObject.AddComponent<BoxCollider2D>();
            bc1.size = new Vector2(1.2f, 2.0f);
            bc1.isTrigger = true;

            EditorUtility.SetDirty(trainNPC);
        }

        // 5. KONFIGURASI NPC 2 (GERBONG 2):
        MoveIfExists(canvas.transform, "SuitcaseLockUI", npc2Group);

        // Muat Sprite Nomor Rute (852)
        Sprite ruteSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Nomor Rute.png")
                         ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Rute.png");

        // Buat atau rapikan Pop-up khusus Poster Rute di bawah [NPC 2 - GERBONG 2]
        ItemPopupUI popupPosterRute = CreateOrGetPopupPanel(npc2Group, "Popup_Poster_Rute",
            "POSTER JADWAL & RUTE KERETA",
            "Peta jalur kereta ekspres lintas kota terpampang rapi di dinding gerbong:\n\n" +
            "• Stasiun 1 (Asal): Stasiun Manggarai — [KODE: 104]\n" +
            "• Stasiun 2 (Transit): Stasiun Cirebon — [KODE: 412]\n" +
            "• Stasiun 3 (Tujuan Akhir): STASIUN KERTAJAYA — [KODE: 852]\n\n" +
            "💡 Catatan Ketentuan Bagasi:\n" +
            "\"Gunakan 3-digit kode stasiun tujuan (8-5-2) sebagai kombinasi pengaman gembok koper atau loker kabin penumpang.\"",
            ruteSprite, overlayObj);

        // Hubungkan ke TrainRoutePoster di Scene
        TrainRoutePoster poster = Object.FindObjectOfType<TrainRoutePoster>();
        if (poster != null)
        {
            SerializedObject soPoster = new SerializedObject(poster);
            if (ruteSprite != null && soPoster.FindProperty("posterSprite") != null) 
                soPoster.FindProperty("posterSprite").objectReferenceValue = ruteSprite;
            if (soPoster.FindProperty("customPopupUI") != null)
                soPoster.FindProperty("customPopupUI").objectReferenceValue = popupPosterRute;
            soPoster.ApplyModifiedProperties();
            EditorUtility.SetDirty(poster);
        }

        // Buat atau rapikan Pop-up khusus Petunjuk 2 Koper di bawah [NPC 2 - GERBONG 2]
        Sprite koperSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Koper.png");
        ItemPopupUI popupPetunjuk2Koper = CreateOrGetPopupPanel(npc2Group, "Popup_Petunjuk2_Koper",
            "Petunjuk 2: Tiket & Catatan Rahasia",
            "Tiket kereta atas nama penumpang misterius dan secarik catatan rahasia yang ditemukan di dalam koper.\n\n" +
            "⚠️ PENTING: Jangan lupa TUTUP kembali koper ini sebelum pukul 11:27 agar tidak dicurigai!",
            koperSprite, overlayObj);

        // Hubungkan ke SuitcaseObject di Scene
        SuitcaseObject suitcase = Object.FindObjectOfType<SuitcaseObject>();
        if (suitcase != null)
        {
            SerializedObject soSuitcase = new SerializedObject(suitcase);
            if (soSuitcase.FindProperty("clueName") != null)
                soSuitcase.FindProperty("clueName").stringValue = "Petunjuk 2: Tiket & Catatan Rahasia";
            if (soSuitcase.FindProperty("clueDescription") != null)
                soSuitcase.FindProperty("clueDescription").stringValue = 
                    "Tiket kereta atas nama penumpang misterius dan secarik catatan rahasia yang ditemukan di dalam koper.\n\n" +
                    "⚠️ PENTING: Jangan lupa TUTUP kembali koper ini sebelum pukul 11:27 agar tidak dicurigai!";
            if (koperSprite != null && soSuitcase.FindProperty("clueIcon") != null) 
                soSuitcase.FindProperty("clueIcon").objectReferenceValue = koperSprite;
            if (soSuitcase.FindProperty("customPopupUI") != null)
                soSuitcase.FindProperty("customPopupUI").objectReferenceValue = popupPetunjuk2Koper;
            soSuitcase.ApplyModifiedProperties();
            EditorUtility.SetDirty(suitcase);
        }

        // Hapus Popup_Item_Panel lama yang tidak terpakai jika ada
        Transform oldPanel = canvas.transform.Find("Popup_Item_Panel");
        if (oldPanel != null)
        {
            Object.DestroyImmediate(oldPanel.gameObject);
        }
        ItemPopupUI oldCanvasPopup = canvas.GetComponent<ItemPopupUI>();
        if (oldCanvasPopup != null)
        {
            Object.DestroyImmediate(oldCanvasPopup);
        }

        EditorUtility.SetDirty(canvas);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog("Sukses!",
            "Hierarki UI & Sistem Dialog Modular Berhasil Dikonfigurasi!\n\n" +
            "📁 [HUD & SYSTEM] (Sistem Global):\n" +
            "   • NPCDialogue_Root (SISTEM DIALOG MODULAR untuk SEMUA NPC)\n" +
            "   • Timer_Clock (Jam in-game)\n" +
            "   • Inventory_Root (Tombol Tas & Slot)\n" +
            "   • ScreenFader & Popup_Overlay\n\n" +
            "📁 [NPC 1 - GERBONG 1]:\n" +
            "   • Pelayan Kereta (Bisa diajak bicara [E])\n" +
            "   • Popup_Petunjuk1_Koran (Koran 'Daily Newes' Petunjuk 1)\n\n" +
            "📁 [NPC 2 - GERBONG 2]:\n" +
            "   • Ibu-ibu Koper (Bisa diajak bicara [E])\n" +
            "   • SuitcaseLockUI (Gembok 3-Digit)\n" +
            "   • Popup_Poster_Rute (Poster Rute Kode 852)\n" +
            "   • Popup_Petunjuk2_Koper (Tiket & Catatan Koper)\n\n" +
            "✅ Pop-up Petunjuk 1, Poster Kode Rute, dan Koper kini 100% aktif dan terhubung!",
            "OK");
    }

    private static Transform GetOrCreateCategoryFolder(Transform parent, string folderName)
    {
        Transform folder = parent.Find(folderName);
        if (folder == null)
        {
            GameObject fObj = new GameObject(folderName, typeof(RectTransform));
            fObj.transform.SetParent(parent, false);
            RectTransform rt = fObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            folder = fObj.transform;
            Undo.RegisterCreatedObjectUndo(fObj, "Create " + folderName);
        }
        return folder;
    }

    private static void MoveIfExists(Transform root, string childName, Transform toParent)
    {
        Transform child = root.Find(childName);
        if (child == null)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == childName && t != toParent && !t.IsChildOf(toParent))
                {
                    child = t;
                    break;
                }
            }
        }
        if (child != null && child != toParent && child.parent != toParent)
        {
            child.SetParent(toParent, false);
        }
    }

    private static ItemPopupUI CreateOrGetPopupPanel(Transform parent, string panelName, string title, string defaultDesc, Sprite defaultIcon, GameObject darkOverlay)
    {
        Transform existing = parent.Find(panelName);
        GameObject panelObj;
        TextMeshProUGUI tTMP = null;
        TextMeshProUGUI dTMP = null;
        Image iconImg = null;
        Button btn = null;

        if (existing == null)
        {
            // Buat Panel Pop-Up Baru
            panelObj = new GameObject(panelName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelObj.transform.SetParent(parent, false);
            RectTransform panelRT = panelObj.GetComponent<RectTransform>();
            panelRT.anchorMin = new Vector2(0.5f, 0.5f);
            panelRT.anchorMax = new Vector2(0.5f, 0.5f);
            panelRT.pivot = new Vector2(0.5f, 0.5f);
            panelRT.sizeDelta = new Vector2(680f, 620f);

            Image panelImg = panelObj.GetComponent<Image>();
            panelImg.color = new Color(0.12f, 0.14f, 0.18f, 0.96f);

            Outline outline = panelObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.9f, 0.75f, 0.25f, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);

            Undo.RegisterCreatedObjectUndo(panelObj, "Create " + panelName);
        }
        else
        {
            panelObj = existing.gameObject;
        }

        // 1. Judul
        Transform titleChild = panelObj.transform.Find("Title_Text") ?? panelObj.transform.Find("Title");
        if (titleChild == null)
        {
            GameObject titleObj = new GameObject("Title_Text", typeof(RectTransform));
            titleObj.transform.SetParent(panelObj.transform, false);
            RectTransform titleRT = titleObj.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.5f, 1f);
            titleRT.anchorMax = new Vector2(0.5f, 1f);
            titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -20f);
            titleRT.sizeDelta = new Vector2(620f, 45f);

            tTMP = titleObj.AddComponent<TextMeshProUGUI>();
            tTMP.fontSize = 26;
            tTMP.fontStyle = FontStyles.Bold;
            tTMP.alignment = TextAlignmentOptions.Center;
            tTMP.color = new Color(1f, 0.85f, 0.35f, 1f);
        }
        else
        {
            tTMP = titleChild.GetComponent<TextMeshProUGUI>();
        }
        if (tTMP != null) tTMP.text = title;

        // 2. Garis Pembatas
        Transform lineChild = panelObj.transform.Find("Separator_Line");
        if (lineChild == null)
        {
            GameObject lineObj = new GameObject("Separator_Line", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            lineObj.transform.SetParent(panelObj.transform, false);
            RectTransform lineRT = lineObj.GetComponent<RectTransform>();
            lineRT.anchorMin = new Vector2(0.5f, 1f);
            lineRT.anchorMax = new Vector2(0.5f, 1f);
            lineRT.anchoredPosition = new Vector2(0f, -70f);
            lineRT.sizeDelta = new Vector2(580f, 2f);
            Image lineImg = lineObj.GetComponent<Image>();
            if (lineImg != null) lineImg.color = new Color(0.9f, 0.75f, 0.25f, 0.5f);
        }

        // 3. Item_Icon (Gambar/Visual Barang Khusus)
        Transform iconChild = panelObj.transform.Find("Item_Icon") ?? panelObj.transform.Find("Icon");
        if (iconChild == null)
        {
            GameObject iconObj = new GameObject("Item_Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObj.transform.SetParent(panelObj.transform, false);
            RectTransform iconRT = iconObj.GetComponent<RectTransform>();
            iconRT.anchorMin = new Vector2(0.5f, 1f);
            iconRT.anchorMax = new Vector2(0.5f, 1f);
            iconRT.pivot = new Vector2(0.5f, 1f);
            iconRT.anchoredPosition = new Vector2(0f, -85f);
            iconRT.sizeDelta = new Vector2(280f, 280f);
            iconImg = iconObj.GetComponent<Image>();
        }
        else
        {
            iconImg = iconChild.GetComponent<Image>();
        }

        if (iconImg != null)
        {
            iconImg.preserveAspect = true;
            if (defaultIcon != null)
            {
                iconImg.sprite = defaultIcon;
                iconImg.gameObject.SetActive(true);
            }
            else
            {
                iconImg.gameObject.SetActive(false);
            }
        }

        // 4. Teks Deskripsi
        Transform descChild = panelObj.transform.Find("Desc_Text") ?? panelObj.transform.Find("Desc") ?? panelObj.transform.Find("Description");
        if (descChild == null)
        {
            GameObject descObj = new GameObject("Desc_Text", typeof(RectTransform));
            descObj.transform.SetParent(panelObj.transform, false);
            RectTransform descRT = descObj.AddComponent<RectTransform>();
            descRT.anchorMin = new Vector2(0.5f, 0f);
            descRT.anchorMax = new Vector2(0.5f, 0f);
            descRT.pivot = new Vector2(0.5f, 0f);
            descRT.anchoredPosition = new Vector2(0f, 85f);
            descRT.sizeDelta = new Vector2(580f, 150f);

            dTMP = descObj.AddComponent<TextMeshProUGUI>();
            dTMP.fontSize = 18;
            dTMP.alignment = TextAlignmentOptions.Center;
            dTMP.color = new Color(0.92f, 0.92f, 0.92f, 1f);
            dTMP.enableWordWrapping = true;
        }
        else
        {
            dTMP = descChild.GetComponent<TextMeshProUGUI>();
        }
        if (dTMP != null) dTMP.text = defaultDesc;

        // 5. Tombol Tutup
        Transform btnChild = panelObj.transform.Find("Button_Tutup") ?? panelObj.transform.Find("CloseButton");
        if (btnChild == null)
        {
            GameObject btnObj = new GameObject("Button_Tutup", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(panelObj.transform, false);
            RectTransform btnRT = btnObj.GetComponent<RectTransform>();
            btnRT.anchorMin = new Vector2(0.5f, 0f);
            btnRT.anchorMax = new Vector2(0.5f, 0f);
            btnRT.pivot = new Vector2(0.5f, 0f);
            btnRT.anchoredPosition = new Vector2(0f, 20f);
            btnRT.sizeDelta = new Vector2(200f, 48f);

            Image btnImg = btnObj.GetComponent<Image>();
            if (btnImg != null) btnImg.color = new Color(0.85f, 0.35f, 0.25f, 1f);

            btn = btnObj.GetComponent<Button>();
            if (btn != null)
            {
                ColorBlock colors = btn.colors;
                colors.highlightedColor = new Color(1f, 0.45f, 0.35f);
                colors.pressedColor = new Color(0.7f, 0.25f, 0.15f);
                btn.colors = colors;
            }

            GameObject btnTextObj = new GameObject("Text_Button", typeof(RectTransform));
            btnTextObj.transform.SetParent(btnObj.transform, false);
            RectTransform btnTextRT = btnTextObj.GetComponent<RectTransform>();
            btnTextRT.anchorMin = Vector2.zero;
            btnTextRT.anchorMax = Vector2.one;
            btnTextRT.sizeDelta = Vector2.zero;

            TextMeshProUGUI btnTMP = btnTextObj.AddComponent<TextMeshProUGUI>();
            btnTMP.text = "TUTUP [E]";
            btnTMP.fontSize = 18;
            btnTMP.fontStyle = FontStyles.Bold;
            btnTMP.alignment = TextAlignmentOptions.Center;
            btnTMP.color = Color.white;
        }
        else
        {
            btn = btnChild.GetComponent<Button>();
        }

        // Pasang / Konfigurasi script ItemPopupUI pada panel ini
        ItemPopupUI popupScript = panelObj.GetComponent<ItemPopupUI>();
        if (popupScript == null) popupScript = panelObj.AddComponent<ItemPopupUI>();

        SerializedObject so = new SerializedObject(popupScript);
        var pPanel = so.FindProperty("popupPanel");
        if (pPanel != null) pPanel.objectReferenceValue = panelObj;
        var pTitle = so.FindProperty("titleTMP");
        if (pTitle != null) pTitle.objectReferenceValue = tTMP;
        var pDesc = so.FindProperty("descTMP");
        if (pDesc != null) pDesc.objectReferenceValue = dTMP;
        var pIcon = so.FindProperty("itemIconImage");
        if (pIcon != null) pIcon.objectReferenceValue = iconImg;
        var pClose = so.FindProperty("closeButton");
        if (pClose != null) pClose.objectReferenceValue = btn;
        var pDark = so.FindProperty("darkOverlay");
        if (pDark != null && darkOverlay != null) pDark.objectReferenceValue = darkOverlay;

        so.ApplyModifiedProperties();

        panelObj.SetActive(false);
        EditorUtility.SetDirty(popupScript);
        EditorUtility.SetDirty(panelObj);

        return popupScript;
    }
}
