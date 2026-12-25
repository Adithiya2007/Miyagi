#if UNITY_EDITOR
using System.IO;
using Miyagi.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Miyagi.EditorTools
{
    /// <summary>
    /// Automates upgrading greybox capsules to real Mixamo / ActorCore / Rokoko humanoid fighters.
    /// 1) Miyagi -> Build Base Duelist Animator
    /// 2) Select a Humanoid FBX/Prefab in Project window -> Miyagi -> Attach Selected Model To Kaito / Airi
    /// </summary>
    [InitializeOnLoad]
    public static class HumanoidSetupHelper
    {
        private const string ControllersFolder = "Assets/_Project/Animations/Controllers";
        private const string BaseControllerPath = ControllersFolder + "/Duelist_Base.controller";
        private const string MixamoFolder = "Assets/_Project/Animations/Mixamo";

        static HumanoidSetupHelper()
        {
            EditorApplication.delayCall += AutoWireIfControllerEmpty;
        }

        private static void AutoWireIfControllerEmpty()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BaseControllerPath);
            if (controller == null || controller.layers == null || controller.layers.Length == 0) return;

            foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
            {
                if (child.state.name == "Locomotion" && child.state.motion is BlendTree bt && (bt.children == null || bt.children.Length == 0))
                {
                    Debug.Log("[Miyagi] Duelist_Base.controller had no clips — auto-wiring Mixamo clips now...");
                    AutoWireMixamoClips();
                    break;
                }
            }
        }

        [MenuItem("Miyagi/Auto-Setup Real Fighters & Animations")]
        public static void AutoSetupRealFightersAndAnimations()
        {
            AutoWireMixamoClips();

            GameObject kaitoModel = AssetDatabase.LoadAssetAtPath<GameObject>($"{MixamoFolder}/Ch24_nonPBR.fbx");
            GameObject airiModel = AssetDatabase.LoadAssetAtPath<GameObject>($"{MixamoFolder}/Kachujin G Rosales.fbx");

            if (kaitoModel != null) AttachModelToFighter(kaitoModel, "Kaito");
            else Debug.LogWarning("[Miyagi] Kaito model not found at " + MixamoFolder + "/Ch24_nonPBR.fbx");

            if (airiModel != null) AttachModelToFighter(airiModel, "Airi");
            else Debug.LogWarning("[Miyagi] Airi model not found at " + MixamoFolder + "/Kachujin G Rosales.fbx");

            UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.IsValid())
            {
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            }

            Debug.Log("[Miyagi] All done! Real humanoid fighters + Mixamo clips are wired and saved. Press Play!");
        }

        [MenuItem("Miyagi/Auto-Wire Mixamo Clips Into Animator")]
        public static void AutoWireMixamoClips()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BaseControllerPath)
                                            ?? BuildBaseDuelistAnimator();

            AnimationClip idle = LoadFirstClip($"{MixamoFolder}/Ch24_nonPBR@Sword And Shield Idle.fbx");
            AnimationClip run = LoadFirstClip($"{MixamoFolder}/Ch24_nonPBR@Sword And Shield Run.fbx");
            AnimationClip slash = LoadFirstClip($"{MixamoFolder}/Ch24_nonPBR@Sword And Shield Slash.fbx");
            AnimationClip heavy = LoadFirstClip($"{MixamoFolder}/Ch24_nonPBR@Great Sword Slash.fbx");
            AnimationClip block = LoadFirstClip($"{MixamoFolder}/Ch24_nonPBR@Sword And Shield Block.fbx");
            AnimationClip impact = LoadFirstClip($"{MixamoFolder}/Ch24_nonPBR@Sword And Shield Impact.fbx");
            AnimationClip death = LoadFirstClip($"{MixamoFolder}/Ch24_nonPBR@Sword And Shield Death.fbx");

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in sm.states)
            {
                AnimatorState st = child.state;
                switch (st.name)
                {
                    case "Locomotion":
                        if (st.motion is BlendTree bt)
                        {
                            bt.blendType = BlendTreeType.Simple1D;
                            bt.blendParameter = "Speed";
                            bt.children = new ChildMotion[0];
                            if (idle != null) bt.AddChild(idle, 0f);
                            if (run != null) bt.AddChild(run, 1f);
                            EditorUtility.SetDirty(bt);
                        }
                        break;
                    case "Guard_Loop":
                        if (block != null) st.motion = block;
                        break;
                    case "ATK_Light_1":
                        if (slash != null) { st.motion = slash; st.mirror = false; st.speed = 1.15f; }
                        break;
                    case "ATK_Light_2":
                        if (slash != null) { st.motion = slash; st.mirror = true; st.speed = 1.2f; }
                        break;
                    case "ATK_Light_3":
                        if (heavy != null) { st.motion = heavy; st.speed = 1.15f; }
                        break;
                    case "ATK_Heavy":
                        if (heavy != null) { st.motion = heavy; st.speed = 0.95f; }
                        break;
                    case "DEF_Dodge":
                        if (run != null) { st.motion = run; st.speed = 1.6f; }
                        break;
                    case "DEF_BlockImpact":
                        if (block != null) { st.motion = block; st.speed = 1.2f; }
                        break;
                    case "DEF_Parry":
                        if (slash != null) { st.motion = slash; st.speed = 1.65f; }
                        break;
                    case "HIT_Light":
                        if (impact != null) { st.motion = impact; st.speed = 1.2f; }
                        break;
                    case "HIT_Stagger":
                        if (impact != null) { st.motion = impact; st.speed = 0.7f; }
                        break;
                    case "HIT_Disarm":
                        if (impact != null) { st.motion = impact; st.speed = 0.6f; }
                        break;
                    case "HIT_Defeated":
                        if (death != null) { st.motion = death; st.speed = 1.0f; }
                        break;
                }
                EditorUtility.SetDirty(st);
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Miyagi] Auto-wired all Mixamo clips into Duelist_Base.controller!");
        }

        private static AnimationClip LoadFirstClip(string fbxPath)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            if (assets == null) return null;
            foreach (Object obj in assets)
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }
            Debug.LogWarning("[Miyagi] No AnimationClip found inside: " + fbxPath);
            return null;
        }

        [MenuItem("Miyagi/Build Base Duelist Animator")]
        public static AnimatorController BuildBaseDuelistAnimator()
        {
            EnsureFolder("Assets/_Project/Animations");
            EnsureFolder("Assets/_Project/Animations/Mixamo");
            EnsureFolder("Assets/_Project/Animations/ActorCore");
            EnsureFolder("Assets/_Project/Animations/Rokoko");
            EnsureFolder(ControllersFolder);

            AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(BaseControllerPath);
            if (existing != null)
            {
                Selection.activeObject = existing;
                Debug.Log("[Miyagi] Opened existing Duelist_Base.controller at " + BaseControllerPath);
                return existing;
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(BaseControllerPath);

            // Parameters matching SwordFighter.cs
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Guarding", AnimatorControllerParameterType.Bool);
            controller.AddParameter("LightAttack1", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("LightAttack2", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("LightAttack3", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("HeavyAttack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Dodge", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("BlockImpact", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Parry", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("HitLight", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Stagger", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Disarm", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Defeated", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            // Locomotion BlendTree (Idle at 0 -> Walk/Run at 1)
            BlendTree locoTree;
            AnimatorState locoState = controller.CreateBlendTreeInController("Locomotion", out locoTree, 0);
            locoTree.blendParameter = "Speed";
            locoTree.blendType = BlendTreeType.Simple1D;
            sm.defaultState = locoState;

            // Guard Loop state
            AnimatorState guardState = sm.AddState("Guard_Loop", new Vector3(320, -100, 0));
            var toGuard = locoState.AddTransition(guardState);
            toGuard.hasExitTime = false;
            toGuard.duration = 0.1f;
            toGuard.AddCondition(AnimatorConditionMode.If, 0f, "Guarding");

            var fromGuard = guardState.AddTransition(locoState);
            fromGuard.hasExitTime = false;
            fromGuard.duration = 0.12f;
            fromGuard.AddCondition(AnimatorConditionMode.IfNot, 0f, "Guarding");

            // Combat & reaction trigger states
            AddTriggerState(sm, locoState, "ATK_Light_1", "LightAttack1", new Vector3(320, 40, 0), true);
            AddTriggerState(sm, locoState, "ATK_Light_2", "LightAttack2", new Vector3(320, 100, 0), true);
            AddTriggerState(sm, locoState, "ATK_Light_3", "LightAttack3", new Vector3(320, 160, 0), true);
            AddTriggerState(sm, locoState, "ATK_Heavy", "HeavyAttack", new Vector3(320, 220, 0), true);
            AddTriggerState(sm, locoState, "DEF_Dodge", "Dodge", new Vector3(560, 40, 0), true);
            AddTriggerState(sm, locoState, "DEF_BlockImpact", "BlockImpact", new Vector3(560, 100, 0), true);
            AddTriggerState(sm, locoState, "DEF_Parry", "Parry", new Vector3(560, 160, 0), true);
            AddTriggerState(sm, locoState, "HIT_Light", "HitLight", new Vector3(560, 220, 0), true);
            AddTriggerState(sm, locoState, "HIT_Stagger", "Stagger", new Vector3(560, 280, 0), true);

            // Terminal states (stay in pose until reset)
            AddTriggerState(sm, locoState, "HIT_Disarm", "Disarm", new Vector3(800, 100, 0), false);
            AddTriggerState(sm, locoState, "HIT_Defeated", "Defeated", new Vector3(800, 180, 0), false);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = controller;

            Debug.Log("[Miyagi] Created Duelist_Base.controller at " + BaseControllerPath +
                      ". Drag Mixamo/ActorCore/Rokoko clips into Locomotion BlendTree & attack states!");
            return controller;
        }

        [MenuItem("Miyagi/Attach Selected Model To Kaito")]
        public static void AttachSelectedToKaito() => AttachSelectedToFighter("Kaito");

        [MenuItem("Miyagi/Attach Selected Model To Airi")]
        public static void AttachSelectedToAiri() => AttachSelectedToFighter("Airi");

        private static void AttachSelectedToFighter(string fighterName)
        {
            GameObject selectedAsset = Selection.activeObject as GameObject;
            if (selectedAsset == null)
            {
                EditorUtility.DisplayDialog("Select a Character Model",
                    "First click your imported Mixamo/ActorCore/Rokoko character FBX (or Prefab) in the Project window, then run this menu item again.",
                    "OK");
                return;
            }
            AttachModelToFighter(selectedAsset, fighterName);
        }

        private static void AttachModelToFighter(GameObject selectedAsset, string fighterName)
        {
            GameObject fighterRoot = GameObject.Find(fighterName);
            if (fighterRoot == null)
            {
                EditorUtility.DisplayDialog("Fighter Not Found",
                    $"Could not find '{fighterName}' in the active scene. Open Dojo_Genzan.unity first.",
                    "OK");
                return;
            }

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BaseControllerPath)
                                            ?? BuildBaseDuelistAnimator();

            // Preserve WeaponPivot before removing any previously attached model.
            Transform weaponPivot = fighterRoot.transform.Find("WeaponPivot");
            if (weaponPivot == null)
            {
                HitboxWeapon existingWeapon = fighterRoot.GetComponentInChildren<HitboxWeapon>(true);
                if (existingWeapon != null && existingWeapon.transform.parent != null)
                {
                    weaponPivot = existingWeapon.transform.parent;
                }
            }
            if (weaponPivot != null)
            {
                weaponPivot.SetParent(fighterRoot.transform, false);
            }

            // Remove previously attached visual model if replacing.
            Transform oldModel = fighterRoot.transform.Find("CharacterModel");
            if (oldModel != null) Object.DestroyImmediate(oldModel.gameObject);

            // Hide greybox capsule mesh cleanly (keeps CharacterController untouched).
            Transform bodyMesh = fighterRoot.transform.Find("BodyMesh");
            if (bodyMesh != null) bodyMesh.gameObject.SetActive(false);

            // Spawn the new humanoid model neatly aligned inside the fighter root.
            GameObject modelInstance = PrefabUtility.InstantiatePrefab(selectedAsset) as GameObject
                                       ?? Object.Instantiate(selectedAsset);
            modelInstance.name = "CharacterModel";
            modelInstance.transform.SetParent(fighterRoot.transform, false);
            modelInstance.transform.localPosition = Vector3.zero;
            modelInstance.transform.localRotation = Quaternion.identity;

            Animator anim = modelInstance.GetComponentInChildren<Animator>();
            if (anim == null) anim = modelInstance.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false; // Locomotion driven cleanly by CharacterController

            // Wire Animator into SwordFighter & GreyboxBladeVisual so procedural swings yield cleanly.
            SwordFighter sf = fighterRoot.GetComponent<SwordFighter>();
            if (sf != null)
            {
                SerializedObject sfSO = new SerializedObject(sf);
                sfSO.FindProperty("animator").objectReferenceValue = anim;
                sfSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(sf);
            }

            GreyboxBladeVisual vis = fighterRoot.GetComponent<GreyboxBladeVisual>();
            if (vis != null)
            {
                SerializedObject visSO = new SerializedObject(vis);
                visSO.FindProperty("targetAnimator").objectReferenceValue = anim;
                visSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(vis);
            }

            // Re-parent katana WeaponPivot to Humanoid RightHand bone if rig is set to Humanoid.
            if (weaponPivot != null && anim.isHuman)
            {
                Transform rightHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
                if (rightHand != null)
                {
                    weaponPivot.SetParent(rightHand, false);
                    weaponPivot.localPosition = Vector3.zero;
                    weaponPivot.localRotation = Quaternion.identity;
                    Debug.Log($"[Miyagi] Attached Katana WeaponPivot to {fighterName}'s RightHand bone! Fine-tune its rotation in Scene view to match the grip.");
                }
            }
            else if (weaponPivot != null)
            {
                Debug.LogWarning($"[Miyagi] {selectedAsset.name} is not set to Humanoid rig yet. Select the FBX -> Rig -> Animation Type: Humanoid -> Apply, then attach again so the katana snaps into RightHand.");
            }

            EditorUtility.SetDirty(fighterRoot);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(fighterRoot.scene);
            Selection.activeGameObject = modelInstance;
        }

        private static void AddTriggerState(AnimatorStateMachine sm, AnimatorState returnState, string stateName, string triggerName, Vector3 pos, bool returnOnExit)
        {
            AnimatorState state = sm.AddState(stateName, pos);
            var enter = sm.AddAnyStateTransition(state);
            enter.hasExitTime = false;
            enter.duration = 0.08f;
            enter.canTransitionToSelf = false;
            enter.AddCondition(AnimatorConditionMode.If, 0f, triggerName);

            if (returnOnExit)
            {
                var exit = state.AddTransition(returnState);
                exit.hasExitTime = true;
                exit.exitTime = 0.88f;
                exit.duration = 0.12f;
            }
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
            string leaf = Path.GetFileName(folderPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
#endif
