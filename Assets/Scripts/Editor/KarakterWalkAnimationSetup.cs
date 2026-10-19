using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System.IO;

[InitializeOnLoad]
public static class KarakterWalkAnimationSetup
{
    private const string AnimFolderPath = "Assets/Aset/Anim/Karakter";
    private const string WalkFolderPath = "Assets/Aset/Anim/Karakter/jalan";
    private const string IdleFolderPath = "Assets/Aset/Anim/Karakter/idle";
    private const string WalkClipPath = "Assets/Aset/Anim/Karakter/Karakter_Walk.anim";
    private const string IdleClipPath = "Assets/Aset/Anim/Karakter/Karakter_Idle.anim";
    private const string ControllerPath = "Assets/Aset/Anim/Karakter/Karakter.controller";

    static KarakterWalkAnimationSetup()
    {
        EditorApplication.delayCall += CheckAndSetupAuto;
    }

    private static void CheckAndSetupAuto()
    {
        // Jalankan setup otomatis jika Karakter di scene belum memiliki Animator controller
        PlayerController2D player = Object.FindObjectOfType<PlayerController2D>();
        if (player != null)
        {
            Animator anim = player.GetComponent<Animator>();
            if (anim == null || anim.runtimeAnimatorController == null)
            {
                SetupKarakterAnimation();
            }
        }
    }

    [MenuItem("Tools/🎬 Pasang & Konfigurasi Animasi Jalan Karakter", priority = 5)]
    public static void SetupKarakterAnimation()
    {
        Debug.Log("[KarakterWalkAnimationSetup] Memulai konfigurasi animasi jalan dan idle untuk Karakter...");

        // 1. Pastikan folder-folder tersedia
        EnsureDirectories();

        // 2. Pastikan import texture diatur sebagai Sprite
        ConfigureSpriteImporters();

        AssetDatabase.Refresh();

        // 3. Buat atau perbarui AnimationClip Karakter_Walk
        AnimationClip walkClip = CreateOrUpdateWalkClip();

        // 4. Buat atau perbarui AnimationClip Karakter_Idle
        AnimationClip idleClip = CreateOrUpdateIdleClip();

        // 5. Buat atau perbarui AnimatorController
        AnimatorController controller = CreateOrUpdateAnimatorController(idleClip, walkClip);

        // 6. Pasang ke GameObject Karakter di scene
        AttachToKarakterInScene(controller);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("<b>[KarakterWalkAnimationSetup] Selesai! Animasi jalan & idle berhasil dibuat dan dipasang ke Karakter!</b>");
    }

    private static void EnsureDirectories()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Aset/Anim"))
            AssetDatabase.CreateFolder("Assets/Aset", "Anim");
        if (!AssetDatabase.IsValidFolder(AnimFolderPath))
            AssetDatabase.CreateFolder("Assets/Aset/Anim", "Karakter");
        if (!AssetDatabase.IsValidFolder(WalkFolderPath))
            AssetDatabase.CreateFolder(AnimFolderPath, "jalan");
        if (!AssetDatabase.IsValidFolder(IdleFolderPath))
            AssetDatabase.CreateFolder(AnimFolderPath, "idle");
    }

    private static void ConfigureSpriteImporters()
    {
        string[] searchFolders = { WalkFolderPath, IdleFolderPath };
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

    private static AnimationClip CreateOrUpdateWalkClip()
    {
        // Cari 8 frame walk
        Sprite[] walkSprites = new Sprite[8];
        for (int i = 0; i < 8; i++)
        {
            string spritePath = $"{WalkFolderPath}/Karakter_Walk_{i}.png";
            walkSprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (walkSprites[i] == null)
            {
                Debug.LogWarning($"[KarakterWalkAnimationSetup] Frame jalan tidak ditemukan di: {spritePath}");
            }
        }

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(WalkClipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            clip.name = "Karakter_Walk";
            AssetDatabase.CreateAsset(clip, WalkClipPath);
        }

        // Atur sample rate 10 fps (0.1 detik per frame = 0.8 detik per langkah penuh)
        clip.frameRate = 10f;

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

        // Atur agar loop
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimationClip CreateOrUpdateIdleClip()
    {
        Sprite[] idleSprites = new Sprite[2];
        for (int i = 0; i < 2; i++)
        {
            string spritePath = $"{IdleFolderPath}/Karakter_Idle_{i}.png";
            idleSprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (idleSprites[i] == null)
            {
                // Fallback ke karakter utama jika idle frame belum ada
                idleSprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset/Karakter.png");
            }
        }

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(IdleClipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            clip.name = "Karakter_Idle";
            AssetDatabase.CreateAsset(clip, IdleClipPath);
        }

        clip.frameRate = 2f; // 0.5s per frame = 1.0s loop napas

        EditorCurveBinding spriteBinding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[2];
        for (int i = 0; i < 2; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i * 0.5f,
                value = idleSprites[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keyframes);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController CreateOrUpdateAnimatorController(AnimationClip idleClip, AnimationClip walkClip)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }

        // Pastikan parameter Speed ada
        bool hasSpeed = false;
        foreach (var p in controller.parameters)
        {
            if (p.name == "Speed")
            {
                hasSpeed = true;
                break;
            }
        }
        if (!hasSpeed)
        {
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        }

        bool hasIsGrounded = false;
        foreach (var p in controller.parameters)
        {
            if (p.name == "IsGrounded")
            {
                hasIsGrounded = true;
                break;
            }
        }
        if (!hasIsGrounded)
        {
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        }

        bool hasVertVel = false;
        foreach (var p in controller.parameters)
        {
            if (p.name == "VerticalVelocity")
            {
                hasVertVel = true;
                break;
            }
        }
        if (!hasVertVel)
        {
            controller.AddParameter("VerticalVelocity", AnimatorControllerParameterType.Float);
        }

        // Ambil StateMachine layer 0
        AnimatorStateMachine rootStateMachine = controller.layers[0].stateMachine;

        // Cari atau buat state Idle
        AnimatorState idleState = null;
        AnimatorState walkState = null;

        foreach (var childState in rootStateMachine.states)
        {
            if (childState.state.name == "Idle") idleState = childState.state;
            if (childState.state.name == "Walk") walkState = childState.state;
        }

        if (idleState == null)
        {
            idleState = rootStateMachine.AddState("Idle", new Vector3(200, 100, 0));
        }
        idleState.motion = idleClip;

        if (walkState == null)
        {
            walkState = rootStateMachine.AddState("Walk", new Vector3(200, 220, 0));
        }
        walkState.motion = walkClip;

        rootStateMachine.defaultState = idleState;

        // Bersihkan transisi lama antara Idle dan Walk agar tidak duplikat
        idleState.transitions = new AnimatorStateTransition[0];
        walkState.transitions = new AnimatorStateTransition[0];

        // Transisi Idle -> Walk (Speed > 0.05)
        AnimatorStateTransition toWalk = idleState.AddTransition(walkState);
        toWalk.hasExitTime = false;
        toWalk.duration = 0f;
        toWalk.AddCondition(AnimatorConditionMode.Greater, 0.05f, "Speed");

        // Transisi Walk -> Idle (Speed < 0.05)
        AnimatorStateTransition toIdle = walkState.AddTransition(idleState);
        toIdle.hasExitTime = false;
        toIdle.duration = 0f;
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.05f, "Speed");

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void AttachToKarakterInScene(AnimatorController controller)
    {
        PlayerController2D player = Object.FindObjectOfType<PlayerController2D>();
        if (player == null)
        {
            GameObject karakterGo = GameObject.Find("Karakter");
            if (karakterGo != null)
            {
                player = karakterGo.GetComponent<PlayerController2D>();
            }
        }

        if (player == null)
        {
            Debug.LogWarning("[KarakterWalkAnimationSetup] Karakter / PlayerController2D tidak ditemukan di active scene!");
            return;
        }

        Animator animator = player.GetComponent<Animator>();
        if (animator == null)
        {
            animator = Undo.AddComponent<Animator>(player.gameObject);
        }

        animator.runtimeAnimatorController = controller;

        // Hubungkan field animator pada PlayerController2D
        SerializedObject playerSo = new SerializedObject(player);
        SerializedProperty animProp = playerSo.FindProperty("animator");
        if (animProp != null)
        {
            animProp.objectReferenceValue = animator;
            playerSo.ApplyModifiedProperties();
        }

        EditorUtility.SetDirty(animator);
        EditorUtility.SetDirty(player);
        EditorUtility.SetDirty(player.gameObject);

        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        EditorSceneManager.SaveScene(player.gameObject.scene);

        Debug.Log($"[KarakterWalkAnimationSetup] Animator dan Controller berhasil dipasang ke {player.gameObject.name} di scene!");
    }
}
