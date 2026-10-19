using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System.IO;

[InitializeOnLoad]
public static class NPC2WalkAnimationSetup
{
    private const string AnimFolderPath = "Assets/Aset/Anim/NPC Ibu Ibu";
    private const string WalkFolderPath = "Assets/Aset/Anim/NPC Ibu Ibu/jalan";
    private const string DudukClipPath = "Assets/Aset/Anim/NPC Ibu Ibu/NPC2_Duduk.anim";
    private const string BerdiriClipPath = "Assets/Aset/Anim/NPC Ibu Ibu/NPC2_Berdiri.anim";
    private const string WalkClipPath = "Assets/Aset/Anim/NPC Ibu Ibu/NPC2_Jalan.anim";
    private const string ControllerPath = "Assets/Aset/Anim/NPC Ibu Ibu/NPC2.controller";

    static NPC2WalkAnimationSetup()
    {
        EditorApplication.delayCall += CheckAndSetupAuto;
    }

    private static void CheckAndSetupAuto()
    {
        NPC2Character npc2 = Object.FindObjectOfType<NPC2Character>();
        if (npc2 != null)
        {
            Animator anim = npc2.GetComponent<Animator>();
            if (anim == null || anim.runtimeAnimatorController == null)
            {
                SetupNPC2Animation();
            }
        }
    }

    [MenuItem("Tools/🎬 Pasang & Konfigurasi Animasi Jalan NPC 2", priority = 6)]
    public static void SetupNPC2Animation()
    {
        Debug.Log("[NPC2WalkAnimationSetup] Memulai konfigurasi animasi jalan, berdiri, dan duduk untuk NPC 2 (Ibu-ibu)...");

        // 1. Pastikan direktori tersedia
        EnsureDirectories();

        // 2. Konfigurasi sprite importer
        ConfigureSpriteImporters();

        AssetDatabase.Refresh();

        // 3. Buat AnimationClip Duduk
        AnimationClip dudukClip = CreateOrUpdateDudukClip();

        // 4. Buat AnimationClip Berdiri
        AnimationClip berdiriClip = CreateOrUpdateBerdiriClip();

        // 5. Buat AnimationClip Jalan (8 frame)
        AnimationClip walkClip = CreateOrUpdateWalkClip();

        // 6. Buat AnimatorController
        AnimatorController controller = CreateOrUpdateAnimatorController(dudukClip, berdiriClip, walkClip);

        // 7. Pasang ke NPC2 di scene
        AttachToNPC2InScene(controller);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("<b>[NPC2WalkAnimationSetup] Selesai! Animasi jalan, berdiri, dan duduk berhasil dibuat dan dipasang ke NPC 2!</b>");
    }

    private static void EnsureDirectories()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Aset/Anim"))
            AssetDatabase.CreateFolder("Assets/Aset", "Anim");
        if (!AssetDatabase.IsValidFolder(AnimFolderPath))
            AssetDatabase.CreateFolder("Assets/Aset/Anim", "NPC Ibu Ibu");
        if (!AssetDatabase.IsValidFolder(WalkFolderPath))
            AssetDatabase.CreateFolder(AnimFolderPath, "jalan");
    }

    private static void ConfigureSpriteImporters()
    {
        string[] searchFolders = { AnimFolderPath, WalkFolderPath };
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", searchFolders);

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }
                if (importer.spritePixelsPerUnit != 100f)
                {
                    importer.spritePixelsPerUnit = 100f;
                    dirty = true;
                }
                if (importer.spritePivot != new Vector2(0.5f, 0.5f))
                {
                    importer.spritePivot = new Vector2(0.5f, 0.5f);
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                }
            }
        }
    }

    private static AnimationClip CreateOrUpdateDudukClip()
    {
        string spritePath = $"{AnimFolderPath}/Mask group (4).png";
        Sprite dudukSprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(DudukClipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            clip.name = "NPC2_Duduk";
            AssetDatabase.CreateAsset(clip, DudukClipPath);
        }

        clip.frameRate = 1f;

        EditorCurveBinding spriteBinding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[1];
        keyframes[0] = new ObjectReferenceKeyframe
        {
            time = 0f,
            value = dudukSprite
        };

        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keyframes);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimationClip CreateOrUpdateBerdiriClip()
    {
        string spritePath = $"{AnimFolderPath}/NPC2_Berdiri.png";
        Sprite berdiriSprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        if (berdiriSprite == null)
        {
            berdiriSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{AnimFolderPath}/Mask group (4).png");
        }

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(BerdiriClipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            clip.name = "NPC2_Berdiri";
            AssetDatabase.CreateAsset(clip, BerdiriClipPath);
        }

        clip.frameRate = 1f;

        EditorCurveBinding spriteBinding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[1];
        keyframes[0] = new ObjectReferenceKeyframe
        {
            time = 0f,
            value = berdiriSprite
        };

        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keyframes);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimationClip CreateOrUpdateWalkClip()
    {
        Sprite[] walkSprites = new Sprite[8];
        for (int i = 0; i < 8; i++)
        {
            string spritePath = $"{WalkFolderPath}/NPC2_Walk_{i}.png";
            walkSprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (walkSprites[i] == null)
            {
                Debug.LogWarning($"[NPC2WalkAnimationSetup] Frame jalan tidak ditemukan di: {spritePath}");
            }
        }

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(WalkClipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            clip.name = "NPC2_Jalan";
            AssetDatabase.CreateAsset(clip, WalkClipPath);
        }

        clip.frameRate = 10f; // 0.1s per frame = 0.8s per loop

        EditorCurveBinding spriteBinding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[8];
        for (int i = 0; i < 8; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i * 0.1f,
                value = walkSprites[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keyframes);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController CreateOrUpdateAnimatorController(AnimationClip dudukClip, AnimationClip berdiriClip, AnimationClip walkClip)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }

        // Pastikan parameter State dan IsWalking ada
        bool hasState = false;
        bool hasIsWalking = false;
        foreach (var p in controller.parameters)
        {
            if (p.name == "State") hasState = true;
            if (p.name == "IsWalking") hasIsWalking = true;
        }

        if (!hasState)
            controller.AddParameter("State", AnimatorControllerParameterType.Int);
        if (!hasIsWalking)
            controller.AddParameter("IsWalking", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine rootStateMachine = controller.layers[0].stateMachine;

        AnimatorState dudukState = null;
        AnimatorState berdiriState = null;
        AnimatorState walkState = null;

        foreach (var childState in rootStateMachine.states)
        {
            if (childState.state.name == "Duduk") dudukState = childState.state;
            if (childState.state.name == "Berdiri") berdiriState = childState.state;
            if (childState.state.name == "Jalan") walkState = childState.state;
        }

        if (dudukState == null)
            dudukState = rootStateMachine.AddState("Duduk", new Vector3(200, 100, 0));
        dudukState.motion = dudukClip;

        if (berdiriState == null)
            berdiriState = rootStateMachine.AddState("Berdiri", new Vector3(200, 200, 0));
        berdiriState.motion = berdiriClip;

        if (walkState == null)
            walkState = rootStateMachine.AddState("Jalan", new Vector3(200, 300, 0));
        walkState.motion = walkClip;

        rootStateMachine.defaultState = dudukState;

        // Reset transisi lama
        dudukState.transitions = new AnimatorStateTransition[0];
        berdiriState.transitions = new AnimatorStateTransition[0];
        walkState.transitions = new AnimatorStateTransition[0];

        // Transisi Duduk -> Berdiri (State == 1)
        AnimatorStateTransition dudukToBerdiri = dudukState.AddTransition(berdiriState);
        dudukToBerdiri.hasExitTime = false;
        dudukToBerdiri.duration = 0f;
        dudukToBerdiri.AddCondition(AnimatorConditionMode.Equals, 1, "State");

        // Transisi Duduk -> Jalan (State == 2 atau IsWalking == true)
        AnimatorStateTransition dudukToJalan = dudukState.AddTransition(walkState);
        dudukToJalan.hasExitTime = false;
        dudukToJalan.duration = 0f;
        dudukToJalan.AddCondition(AnimatorConditionMode.Equals, 2, "State");

        // Transisi Berdiri -> Jalan (State == 2 atau IsWalking == true)
        AnimatorStateTransition berdiriToJalan = berdiriState.AddTransition(walkState);
        berdiriToJalan.hasExitTime = false;
        berdiriToJalan.duration = 0f;
        berdiriToJalan.AddCondition(AnimatorConditionMode.If, 0, "IsWalking");

        // Transisi Berdiri -> Duduk (State == 0)
        AnimatorStateTransition berdiriToDuduk = berdiriState.AddTransition(dudukState);
        berdiriToDuduk.hasExitTime = false;
        berdiriToDuduk.duration = 0f;
        berdiriToDuduk.AddCondition(AnimatorConditionMode.Equals, 0, "State");

        // Transisi Jalan -> Berdiri (State == 1 atau IsWalking == false)
        AnimatorStateTransition jalanToBerdiri = walkState.AddTransition(berdiriState);
        jalanToBerdiri.hasExitTime = false;
        jalanToBerdiri.duration = 0f;
        jalanToBerdiri.AddCondition(AnimatorConditionMode.IfNot, 0, "IsWalking");

        // Transisi Jalan -> Duduk (State == 0)
        AnimatorStateTransition jalanToDuduk = walkState.AddTransition(dudukState);
        jalanToDuduk.hasExitTime = false;
        jalanToDuduk.duration = 0f;
        jalanToDuduk.AddCondition(AnimatorConditionMode.Equals, 0, "State");

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void AttachToNPC2InScene(AnimatorController controller)
    {
        NPC2Character npc2 = Object.FindObjectOfType<NPC2Character>();
        if (npc2 == null)
        {
            GameObject npc2Go = GameObject.Find("NPC2_IbuKoper");
            if (npc2Go != null)
            {
                npc2 = npc2Go.GetComponent<NPC2Character>();
            }
        }

        if (npc2 == null)
        {
            Debug.LogWarning("[NPC2WalkAnimationSetup] NPC2Character / NPC2_IbuKoper tidak ditemukan di active scene!");
            return;
        }

        Animator animator = npc2.GetComponent<Animator>();
        if (animator == null)
        {
            animator = Undo.AddComponent<Animator>(npc2.gameObject);
        }

        animator.runtimeAnimatorController = controller;

        // Hubungkan field animator pada NPC2Character
        SerializedObject npc2So = new SerializedObject(npc2);
        SerializedProperty animProp = npc2So.FindProperty("animator");
        if (animProp != null)
        {
            animProp.objectReferenceValue = animator;
            npc2So.ApplyModifiedProperties();
        }

        EditorUtility.SetDirty(animator);
        EditorUtility.SetDirty(npc2);
        EditorUtility.SetDirty(npc2.gameObject);

        EditorSceneManager.MarkSceneDirty(npc2.gameObject.scene);
        EditorSceneManager.SaveScene(npc2.gameObject.scene);

        Debug.Log($"[NPC2WalkAnimationSetup] Animator dan Controller berhasil dipasang ke {npc2.gameObject.name} di scene!");
    }
}
