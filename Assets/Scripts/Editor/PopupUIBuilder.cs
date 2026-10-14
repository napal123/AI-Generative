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
}
