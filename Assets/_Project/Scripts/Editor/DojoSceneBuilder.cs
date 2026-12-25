#if UNITY_EDITOR
using System.IO;
using Miyagi.AI;
using Miyagi.Blade;
using Miyagi.Combat;
using Miyagi.Dialogue;
using Miyagi.Ki;
using Miyagi.Player;
using Miyagi.UI;
using Miyagi.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Miyagi.EditorTools
{
    /// <summary>
    /// One-click generator for the Phase 1 greybox vertical slice:
    /// Creates starter AttackData, FighterData, materials, and a fully wired Dojo_Genzan scene.
    /// Menu: Miyagi -> Build Greybox Dojo Scene
    /// </summary>
    public static class DojoSceneBuilder
    {
        private const string AttacksFolder = "Assets/_Project/Data/Attacks";
        private const string CharactersFolder = "Assets/_Project/Data/Characters";
        private const string MaterialsFolder = "Assets/_Project/Materials_Shaders";
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string ScenePath = ScenesFolder + "/Dojo_Genzan.unity";

        [MenuItem("Miyagi/Build Greybox Dojo Scene")]
        public static void BuildGreyboxDojoScene()
        {
            EnsureFolder("Assets/_Project/Data");
            EnsureFolder(AttacksFolder);
            EnsureFolder(CharactersFolder);
            EnsureFolder(MaterialsFolder);
            EnsureFolder(ScenesFolder);

            // 1. Create starter One Sword Style AttackData assets.
            AttackData light1 = GetOrCreateAttack("ATK_Light_1", AttackDirection.Right, false, 14f, 18f, 8f, 0.26f, 0.16f, 0.30f, 1.0f, "LightAttack1");
            AttackData light2 = GetOrCreateAttack("ATK_Light_2", AttackDirection.Left, false, 16f, 20f, 9f, 0.24f, 0.16f, 0.30f, 1.1f, "LightAttack2");
            AttackData light3 = GetOrCreateAttack("ATK_Light_3", AttackDirection.Overhead, false, 20f, 26f, 12f, 0.32f, 0.18f, 0.38f, 1.3f, "LightAttack3");
            AttackData heavyOverhead = GetOrCreateAttack("ATK_Heavy_Overhead", AttackDirection.Overhead, true, 28f, 40f, 18f, 0.44f, 0.20f, 0.48f, 1.4f, "HeavyAttack");
            AttackData airiThrust = GetOrCreateAttack("ATK_Thrust", AttackDirection.Thrust, true, 22f, 30f, 14f, 0.36f, 0.18f, 0.36f, 1.6f, "HeavyAttack");

            // 2. Create Kaito & Airi FighterData profiles.
            FighterData kaitoData = GetOrCreateFighter(
                "Fighter_Kaito", "kaito", "Kaito Miyagi",
                maxHp: 110f, maxPosture: 100f, moveSpeed: 5.0f, strafeSpeed: 3.4f, dodgeDist: 3.5f,
                combo: new[] { light1, light2, light3 }, heavy: heavyOverhead,
                patience: 0.35f, aggression: 0.70f, parryChance: 0.25f, dodgeChance: 0.30f,
                spacing: 2.3f, cooldown: 1.1f, sensing: false
            );

            FighterData airiData = GetOrCreateFighter(
                "Fighter_Airi", "airi", "Airi",
                maxHp: 135f, maxPosture: 120f, moveSpeed: 4.8f, strafeSpeed: 3.6f, dodgeDist: 3.6f,
                combo: new[] { light2, light1, light3 }, heavy: airiThrust,
                patience: 0.85f, aggression: 0.42f, parryChance: 0.62f, dodgeChance: 0.42f,
                spacing: 2.5f, cooldown: 1.15f, sensing: true
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 3. Create URP-safe greybox materials.
            Material matWood = GetOrCreateMaterial("Mat_DojoWood", new Color(0.56f, 0.40f, 0.25f));
            Material matBorder = GetOrCreateMaterial("Mat_DojoStone", new Color(0.32f, 0.33f, 0.35f));
            Material matWall = GetOrCreateMaterial("Mat_DojoWall", new Color(0.84f, 0.80f, 0.70f));
            Material matPillar = GetOrCreateMaterial("Mat_DojoPillar", new Color(0.28f, 0.18f, 0.12f));
            Material matKaito = GetOrCreateMaterial("Mat_Kaito", new Color(0.20f, 0.42f, 0.72f));
            Material matAiri = GetOrCreateMaterial("Mat_Airi", new Color(0.75f, 0.26f, 0.34f));
            Material matBlade = GetOrCreateMaterial("Mat_BladeSteel", new Color(0.86f, 0.88f, 0.92f));

            // 4. Create new scene and reload FighterData assets afterwards so refs never serialize as null.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            kaitoData = AssetDatabase.LoadAssetAtPath<FighterData>($"{CharactersFolder}/Fighter_Kaito.asset");
            airiData = AssetDatabase.LoadAssetAtPath<FighterData>($"{CharactersFolder}/Fighter_Airi.asset");

            BuildDojoEnvironment(matWood, matBorder, matWall, matPillar);

            SwordFighter kaito = CreateFighterObject("Kaito", new Vector3(0f, 0f, -2.5f), Quaternion.identity, "Player", matKaito, matBlade, kaitoData, true);
            SwordFighter airi = CreateFighterObject("Airi", new Vector3(0f, 0f, 2.5f), Quaternion.Euler(0f, 180f, 0f), "Untagged", matAiri, matBlade, airiData, false);

            // 5. Wire GameSystems.
            GameObject systems = new GameObject("GameSystems");
            DialogueRunner dialogueRunner = systems.AddComponent<DialogueRunner>();
            DuelHUD duelHud = systems.AddComponent<DuelHUD>();
            DuelManager duelManager = systems.AddComponent<DuelManager>();

            SerializedObject dmSO = new SerializedObject(duelManager);
            dmSO.FindProperty("playerFighter").objectReferenceValue = kaito;
            dmSO.FindProperty("opponentFighter").objectReferenceValue = airi;
            dmSO.FindProperty("dialogueRunner").objectReferenceValue = dialogueRunner;
            dmSO.FindProperty("duelHud").objectReferenceValue = duelHud;
            dmSO.FindProperty("encounterId").stringValue = "dojo_airi_first";
            dmSO.FindProperty("dialogueRelativePath").stringValue = "dialogue/dojo_first_duel.json";
            dmSO.FindProperty("insightOnLose").intValue = 30;
            dmSO.FindProperty("insightOnWin").intValue = 60;
            dmSO.FindProperty("allowBladeBreak").boolValue = false;
            dmSO.FindProperty("isFinalRyukenDuel").boolValue = false;
            dmSO.FindProperty("unlockKiForGreyboxTesting").boolValue = true;
            dmSO.ApplyModifiedPropertiesWithoutUndo();

            // 6. Position camera for clean initial framing.
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 2.6f, -7.2f);
                cam.transform.LookAt(new Vector3(0f, 1.3f, 0f));
            }

            // 7. Save scene, auto-attach real Mixamo fighters if present, and ping scene in Project window.
            EditorSceneManager.SaveScene(scene, ScenePath);
            if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Animations/Mixamo/Ch24_nonPBR.fbx") != null ||
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Animations/Mixamo/Kachujin G Rosales.fbx") != null)
            {
                HumanoidSetupHelper.AutoSetupRealFightersAndAnimations();
            }
            AssetDatabase.Refresh();
            Object sceneAsset = AssetDatabase.LoadAssetAtPath<Object>(ScenePath);
            if (sceneAsset != null) Selection.activeObject = sceneAsset;

            Debug.Log("[Miyagi] Dojo scene built and saved at " + ScenePath + ". Press Play to duel Airi!");
        }

        private static void BuildDojoEnvironment(Material wood, Material stone, Material wall, Material pillar)
        {
            GameObject env = new GameObject("Dojo_Environment");

            // Outer stone ground plane.
            GameObject outerFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            outerFloor.name = "OuterGround";
            outerFloor.transform.SetParent(env.transform);
            outerFloor.transform.position = new Vector3(0f, -0.35f, 0f);
            outerFloor.transform.localScale = new Vector3(36f, 0.5f, 36f);
            outerFloor.GetComponent<Renderer>().sharedMaterial = stone;

            // Raised wooden dojo sparring floor.
            GameObject dojoFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dojoFloor.name = "DojoFloor";
            dojoFloor.transform.SetParent(env.transform);
            dojoFloor.transform.position = new Vector3(0f, -0.05f, 0f);
            dojoFloor.transform.localScale = new Vector3(14f, 0.1f, 14f);
            dojoFloor.GetComponent<Renderer>().sharedMaterial = wood;

            // 4 corner pillars.
            Vector3[] corners =
            {
                new Vector3(-6.6f, 2.5f, -6.6f),
                new Vector3(6.6f, 2.5f, -6.6f),
                new Vector3(-6.6f, 2.5f, 6.6f),
                new Vector3(6.6f, 2.5f, 6.6f)
            };

            for (int i = 0; i < corners.Length; i++)
            {
                GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = "Pillar_" + (i + 1);
                p.transform.SetParent(env.transform);
                p.transform.position = corners[i];
                p.transform.localScale = new Vector3(0.45f, 5f, 0.45f);
                p.GetComponent<Renderer>().sharedMaterial = pillar;
            }

            // Back dojo wall behind Airi for visual grounding.
            GameObject backWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backWall.name = "DojoBackWall";
            backWall.transform.SetParent(env.transform);
            backWall.transform.position = new Vector3(0f, 2.4f, 6.8f);
            backWall.transform.localScale = new Vector3(13.6f, 4.8f, 0.25f);
            backWall.GetComponent<Renderer>().sharedMaterial = wall;
        }

        private static SwordFighter CreateFighterObject(
            string name, Vector3 pos, Quaternion rot, string tag,
            Material bodyMat, Material bladeMat, FighterData data, bool isPlayer)
        {
            GameObject root = new GameObject(name);
            root.tag = tag;
            root.transform.SetPositionAndRotation(pos, rot);

            CharacterController cc = root.AddComponent<CharacterController>();
            cc.height = 1.85f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 0.925f, 0f);

            // Visual greybox body.
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "BodyMesh";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            body.transform.localScale = new Vector3(0.75f, 0.92f, 0.75f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;

            // Weapon pivot + katana hitbox cube.
            GameObject pivot = new GameObject("WeaponPivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(0.42f, 1.15f, 0.22f);

            GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "KatanaBlade";
            blade.transform.SetParent(pivot.transform, false);
            blade.transform.localPosition = new Vector3(0f, 0f, 0.72f);
            blade.transform.localScale = new Vector3(0.08f, 0.08f, 1.55f);
            Renderer bladeRenderer = blade.GetComponent<Renderer>();
            bladeRenderer.sharedMaterial = bladeMat;
            BoxCollider bladeCol = blade.GetComponent<BoxCollider>();
            bladeCol.isTrigger = true;
            Rigidbody bladeRb = blade.AddComponent<Rigidbody>();
            bladeRb.isKinematic = true;
            bladeRb.useGravity = false;
            HitboxWeapon hitbox = blade.AddComponent<HitboxWeapon>();

            KiSystem ki = root.AddComponent<KiSystem>();
            BladeIntegritySystem integrity = root.AddComponent<BladeIntegritySystem>();
            SwordFighter fighter = root.AddComponent<SwordFighter>();

            SerializedObject sfSO = new SerializedObject(fighter);
            sfSO.FindProperty("fighterData").objectReferenceValue = data;
            sfSO.FindProperty("weaponHitbox").objectReferenceValue = hitbox;
            sfSO.FindProperty("kiSystem").objectReferenceValue = ki;
            sfSO.FindProperty("bladeIntegrity").objectReferenceValue = integrity;
            sfSO.FindProperty("isPlayer").boolValue = isPlayer;
            sfSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(fighter);

            GreyboxBladeVisual visual = root.AddComponent<GreyboxBladeVisual>();
            SerializedObject visSO = new SerializedObject(visual);
            visSO.FindProperty("fighter").objectReferenceValue = fighter;
            visSO.FindProperty("weaponPivot").objectReferenceValue = pivot.transform;
            visSO.FindProperty("bladeRenderer").objectReferenceValue = bladeRenderer;
            visSO.ApplyModifiedPropertiesWithoutUndo();

            if (isPlayer)
            {
                PlayerController pc = root.AddComponent<PlayerController>();
                SerializedObject pcSO = new SerializedObject(pc);
                if (Camera.main != null) pcSO.FindProperty("cameraTransform").objectReferenceValue = Camera.main.transform;
                pcSO.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                root.AddComponent<DuelistBrain>();
            }

            return fighter;
        }

        private static AttackData GetOrCreateAttack(
            string assetName, AttackDirection dir, bool isHeavy, float dmg, float postureDmg, float stress,
            float windup, float active, float recovery, float lunge, string trigger)
        {
            string path = $"{AttacksFolder}/{assetName}.asset";
            AttackData existing = AssetDatabase.LoadAssetAtPath<AttackData>(path);
            if (existing != null) return existing;

            AttackData asset = ScriptableObject.CreateInstance<AttackData>();
            asset.attackId = assetName;
            asset.direction = dir;
            asset.isHeavy = isHeavy;
            asset.healthDamage = dmg;
            asset.postureDamage = postureDmg;
            asset.bladeStressOnClash = stress;
            asset.windupDuration = windup;
            asset.activeDuration = active;
            asset.recoveryDuration = recovery;
            asset.lungeDistance = lunge;
            asset.animatorTrigger = trigger;

            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static FighterData GetOrCreateFighter(
            string assetName, string id, string displayName, float maxHp, float maxPosture,
            float moveSpeed, float strafeSpeed, float dodgeDist, AttackData[] combo, AttackData heavy,
            float patience, float aggression, float parryChance, float dodgeChance,
            float spacing, float cooldown, bool sensing)
        {
            string path = $"{CharactersFolder}/{assetName}.asset";
            FighterData existing = AssetDatabase.LoadAssetAtPath<FighterData>(path);
            if (existing != null) return existing;

            FighterData asset = ScriptableObject.CreateInstance<FighterData>();
            asset.fighterId = id;
            asset.displayName = displayName;
            asset.maxHealth = maxHp;
            asset.maxPosture = maxPosture;
            asset.moveSpeed = moveSpeed;
            asset.strafeSpeed = strafeSpeed;
            asset.dodgeDistance = dodgeDist;
            asset.lightCombo = combo;
            asset.heavyAttack = heavy;
            asset.patience = patience;
            asset.aggression = aggression;
            asset.parryChance = parryChance;
            asset.dodgeChance = dodgeChance;
            asset.preferredSpacing = spacing;
            asset.attackCooldown = cooldown;
            asset.hasPresenceSensing = sensing;

            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material GetOrCreateMaterial(string matName, Color color)
        {
            string path = $"{MaterialsFolder}/{matName}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.color = color;

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
            string leaf = Path.GetFileName(folderPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
#endif
