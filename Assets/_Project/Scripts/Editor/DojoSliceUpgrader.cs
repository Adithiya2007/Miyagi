#if UNITY_EDITOR
using Miyagi.Audio;
using Miyagi.Combat;
using Miyagi.Interaction;
using Miyagi.Player;
using Miyagi.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Miyagi.EditorTools
{
    /// <summary>
    /// Additive 1-click upgrade turning Dojo_Genzan.unity into the complete
    /// "The Beginning" vertical slice WITHOUT replacing Kaito/Airi's Mixamo models:
    /// - Adds Master Genzan NPC ([F] Talk to start the slice)
    /// - Adds PlayerInteractor on Kaito
    /// - Adds DuelAudio & DojoTrainingSequence on GameSystems
    /// - Configures DuelManager (explore first, canonical Airi win + performance tiers, training)
    /// - Adds Cinemachine 3 Over-the-Shoulder Camera Rig
    /// </summary>
    public static class DojoSliceUpgrader
    {
        [MenuItem("Miyagi/Upgrade Dojo To Full Vertical Slice")]
        public static void UpgradeDojoSlice()
        {
            GameObject kaito = GameObject.Find("Kaito");
            GameObject airi = GameObject.Find("Airi");
            GameObject systems = GameObject.Find("GameSystems");

            if (kaito == null || airi == null || systems == null)
            {
                EditorUtility.DisplayDialog("Open Dojo_Genzan First",
                    "Could not find Kaito, Airi, and GameSystems in the active scene. Open Dojo_Genzan.unity first.",
                    "OK");
                return;
            }

            // 1. Add PlayerInteractor on Kaito (if missing)
            if (kaito.GetComponent<PlayerInteractor>() == null)
            {
                kaito.AddComponent<PlayerInteractor>();
            }

            // 2. Spawn Master Genzan NPC near the back wall (or reuse existing)
            GameObject genzanObj = GameObject.Find("MasterGenzan");
            InteractableNPC genzanNpc;
            if (genzanObj == null)
            {
                genzanObj = new GameObject("MasterGenzan");
                genzanObj.transform.position = new Vector3(-2.6f, 0f, 5.2f);
                genzanObj.transform.rotation = Quaternion.Euler(0f, 160f, 0f);

                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "BodyMesh";
                body.transform.SetParent(genzanObj.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
                body.transform.localScale = new Vector3(0.78f, 0.95f, 0.78f);

                Material genzanMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials_Shaders/Mat_Genzan.mat");
                if (genzanMat == null)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    genzanMat = new Material(shader);
                    Color robe = new Color(0.24f, 0.20f, 0.16f);
                    if (genzanMat.HasProperty("_BaseColor")) genzanMat.SetColor("_BaseColor", robe);
                    if (genzanMat.HasProperty("_Color")) genzanMat.color = robe;
                    AssetDatabase.CreateAsset(genzanMat, "Assets/_Project/Materials_Shaders/Mat_Genzan.mat");
                }
                body.GetComponent<Renderer>().sharedMaterial = genzanMat;

                SphereCollider interactTrigger = genzanObj.AddComponent<SphereCollider>();
                interactTrigger.isTrigger = true;
                interactTrigger.center = new Vector3(0f, 1f, 0f);
                interactTrigger.radius = 1.4f;

                genzanNpc = genzanObj.AddComponent<InteractableNPC>();
            }
            else
            {
                genzanNpc = genzanObj.GetComponent<InteractableNPC>() ?? genzanObj.AddComponent<InteractableNPC>();
            }
            genzanNpc.SetInteractable(true, "Challenge");

            // 3. Add DuelAudio & DojoTrainingSequence on GameSystems
            if (systems.GetComponent<DuelAudio>() == null) systems.AddComponent<DuelAudio>();
            DojoTrainingSequence training = systems.GetComponent<DojoTrainingSequence>() ?? systems.AddComponent<DojoTrainingSequence>();

            // 4. Configure DuelManager for full slice flow
            DuelManager dm = systems.GetComponent<DuelManager>();
            if (dm != null)
            {
                SerializedObject dmSO = new SerializedObject(dm);
                dmSO.FindProperty("introNpc").objectReferenceValue = genzanNpc;
                dmSO.FindProperty("trainingSequence").objectReferenceValue = training;
                dmSO.FindProperty("enforceCanonicalLoss").boolValue = true;
                dmSO.FindProperty("canonicalCounterThreshold").floatValue = 0.25f;
                dmSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(dm);
            }

            // 5. Setup Cinemachine 3 Over-the-Shoulder Camera Rig
            SetupCinemachineOverTheShoulder(kaito.transform, airi.transform);

            Scene scene = SceneManager.GetActiveScene();
            if (scene.IsValid()) EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[Miyagi] Dojo upgraded to Full Vertical Slice! Explore the dojo, approach Master Genzan [F], duel Airi (canonical loss + performance tiers), then complete the 3-lesson training!");
        }

        private static void SetupCinemachineOverTheShoulder(Transform kaito, Transform airi)
        {
            Camera mainCam = Camera.main;
            if (mainCam == null) return;

            if (mainCam.GetComponent<CinemachineBrain>() == null)
            {
                mainCam.gameObject.AddComponent<CinemachineBrain>();
            }

            // Disable manual camera transform overwrite in PlayerController so Cinemachine owns the camera cleanly.
            PlayerController pc = kaito.GetComponent<PlayerController>();
            if (pc != null)
            {
                SerializedObject pcSO = new SerializedObject(pc);
                pcSO.FindProperty("driveCameraDirectly").boolValue = false;
                pcSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pc);
            }

            GameObject rigObj = GameObject.Find("CM_OverTheShoulder");
            if (rigObj == null)
            {
                rigObj = new GameObject("CM_OverTheShoulder");
            }

            CinemachineCamera cmCam = rigObj.GetComponent<CinemachineCamera>() ?? rigObj.AddComponent<CinemachineCamera>();
            cmCam.Target.TrackingTarget = kaito;
            cmCam.Target.LookAtTarget = airi;
            cmCam.Priority.Value = 10;

            CinemachineThirdPersonFollow follow = rigObj.GetComponent<CinemachineThirdPersonFollow>()
                                                  ?? rigObj.AddComponent<CinemachineThirdPersonFollow>();
            follow.ShoulderOffset = new Vector3(0.65f, 1.55f, 0f);
            follow.VerticalArmLength = 0.25f;
            follow.CameraSide = 0.8f;
            follow.CameraDistance = 3.8f;

            CinemachineRotationComposer composer = rigObj.GetComponent<CinemachineRotationComposer>()
                                                   ?? rigObj.AddComponent<CinemachineRotationComposer>();
            composer.TargetOffset = new Vector3(0f, 1.35f, 0f);

            EditorUtility.SetDirty(rigObj);
        }
    }
}
#endif
