using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor tooling (menu: Fizzled ▸ ...).
///
/// "Build Village Scene" creates a fresh scene at Assets/Scenes/Village.unity
/// with the entire village, the player character with pistol, the main
/// camera rig, sun and bootstrap baked in — ready to open, tweak and play.
/// Materials are saved as assets under Assets/Materials/Fizzled.
///
/// The SampleScene also works as-is: GameBootstrap builds the very same
/// village at play time if it is not already present in the scene.
/// </summary>
public static class FizzledSceneBuilder
{
    private const string VillageScenePath = "Assets/Scenes/Village.unity";

    [MenuItem("Fizzled/Build Village Scene")]
    public static void BuildVillageScene()
    {
        // Fresh empty scene.
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject villageRoot;
        GameObject playerGo;
        ThirdPersonPlayer player;

        MaterialLibrary.UseAssets = true;
        try
        {
            // Village ------------------------------------------------------------
            villageRoot = VillageBuilder.BuildVillage();

            // Player -------------------------------------------------------------
            playerGo = new GameObject("Player");
            playerGo.transform.position = VillageBuilder.PlayerSpawnPosition;
            playerGo.transform.rotation = Quaternion.Euler(0f, VillageBuilder.PlayerSpawnYaw, 0f);
            playerGo.layer = LayerMask.NameToLayer("Ignore Raycast");

            var controller = playerGo.AddComponent<CharacterController>();
            controller.radius = 0.34f;
            controller.height = 1.75f;
            controller.center = Vector3.up * 0.9f;
            controller.stepOffset = 0.45f;
            controller.slopeLimit = 55f;

            var character = playerGo.AddComponent<ProceduralCharacter>();
            character.BuildCharacter();

            var pistol = playerGo.AddComponent<Pistol>();
            if (character.PistolHolder != null) pistol.BuildPistol(character.PistolHolder);

            player = playerGo.AddComponent<ThirdPersonPlayer>();
            player.character = character;
            player.pistol = pistol;

            // Main camera + sun ---------------------------------------------------
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            // URP camera data (created via the editor menu this is automatic,
            // via code we add it explicitly so the camera renders correctly).
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cam.fieldOfView = 60f;
            cam.farClipPlane = 400f;
            camGo.AddComponent<AudioListener>();
            var rig = camGo.AddComponent<ThirdPersonCamera>();
            rig.target = playerGo.transform;
            rig.player = player;
            player.playerCamera = rig;
            camGo.transform.position = VillageBuilder.PlayerSpawnPosition + new Vector3(0f, 3f, 7f);
            camGo.transform.LookAt(VillageBuilder.PlayerSpawnPosition + Vector3.up * 1.5f);

            var sunGo = new GameObject("Directional Light");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.82f);
            sun.intensity = 2.6f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(52f, -38f, 0f);

            // Bootstrap + HUD placeholders (Bootstrap detects the baked village
            // and player and only wires up camera/lighting/HUD at play time).
            var bootstrapGo = new GameObject("GameBootstrap");
            bootstrapGo.AddComponent<GameBootstrap>();

            var hudGo = new GameObject("GameHud");
            var hud = hudGo.AddComponent<GameHud>();
            hud.pistol = pistol;
            hud.player = player;
        }
        finally
        {
            MaterialLibrary.UseAssets = false;
        }

        // Settings echoed what GameBootstrap applies at runtime, so the
        // scene also looks right in the editor viewport.
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            const string skyPath = "Assets/Materials/Fizzled/FizzledSky.mat";
            var skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (skyMat == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Materials/Fizzled"))
                {
                    if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                        AssetDatabase.CreateFolder("Assets", "Materials");
                    AssetDatabase.CreateFolder("Assets/Materials", "Fizzled");
                }
                skyMat = new Material(skyShader);
                skyMat.name = "FizzledSky";
                if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", new Color(0.55f, 0.72f, 0.95f));
                if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", new Color(0.45f, 0.52f, 0.40f));
                AssetDatabase.CreateAsset(skyMat, skyPath);
            }
            RenderSettings.skybox = skyMat;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.72f, 0.82f, 0.92f);
        RenderSettings.fogStartDistance = 70f;
        RenderSettings.fogEndDistance = 160f;

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, VillageScenePath);
        AssetDatabase.Refresh();

        Selection.activeObject = villageRoot;
        EditorGUIUtility.PingObject(villageRoot);

        if (saved)
        {
            EditorUtility.DisplayDialog("Fizzled Village",
                "Village scene built and saved to:\n" + VillageScenePath + "\n\n" +
                "Press Play and click to capture the mouse.\n" +
                "WASD move · Right mouse aim · Left mouse shoot · R reload\n" +
                "The shooting range is in the south-east corner.",
                "Play!");
        }
        else
        {
            EditorUtility.DisplayDialog("Fizzled Village",
                "Something went wrong saving the scene. Check the Console for details.",
                "OK");
        }
    }

    [MenuItem("Fizzled/Build Village In Current Scene")]
    public static void BuildVillageInCurrentScene()
    {
        if (GameObject.Find(VillageBuilder.RootName) != null)
        {
            EditorUtility.DisplayDialog("Fizzled Village",
                "This scene already contains a village (" + VillageBuilder.RootName + ").\n" +
                "Delete that root object first if you want to rebuild it.",
                "OK");
            return;
        }

        if (GameObject.Find("Player") != null)
        {
            EditorUtility.DisplayDialog("Fizzled Village",
                "This scene already has a Player object. Remove it first if you want to rebuild.",
                "OK");
            return;
        }

        GameObject villageRoot;
        MaterialLibrary.UseAssets = true;
        try
        {
            villageRoot = VillageBuilder.BuildVillage();

            var playerGo = new GameObject("Player");
            playerGo.transform.position = VillageBuilder.PlayerSpawnPosition;
            playerGo.transform.rotation = Quaternion.Euler(0f, VillageBuilder.PlayerSpawnYaw, 0f);
            playerGo.layer = LayerMask.NameToLayer("Ignore Raycast");

            var controller = playerGo.AddComponent<CharacterController>();
            controller.radius = 0.34f;
            controller.height = 1.75f;
            controller.center = Vector3.up * 0.9f;
            controller.stepOffset = 0.45f;
            controller.slopeLimit = 55f;

            var character = playerGo.AddComponent<ProceduralCharacter>();
            character.BuildCharacter();

            var pistol = playerGo.AddComponent<Pistol>();
            if (character.PistolHolder != null) pistol.BuildPistol(character.PistolHolder);

            var player = playerGo.AddComponent<ThirdPersonPlayer>();
            player.character = character;
            player.pistol = pistol;

            // Wire into the existing Main Camera if there is one.
            Camera cam = Camera.main;
            if (cam != null)
            {
                var rig = cam.GetComponent<ThirdPersonCamera>();
                if (rig == null) rig = cam.gameObject.AddComponent<ThirdPersonCamera>();
                rig.target = playerGo.transform;
                rig.player = player;
                player.playerCamera = rig;
            }

            if (GameObject.Find("GameBootstrap") == null)
            {
                var bootstrapGo = new GameObject("GameBootstrap");
                bootstrapGo.AddComponent<GameBootstrap>();
            }
        }
        finally
        {
            MaterialLibrary.UseAssets = false;
        }

        Scene scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.Refresh();
        Selection.activeObject = villageRoot;
        EditorGUIUtility.PingObject(villageRoot);
        EditorUtility.DisplayDialog("Fizzled Village",
            "Village built into the current scene.\nSave the scene (Ctrl+S) to keep it.",
            "OK");
    }
}
