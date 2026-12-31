using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// One-stop setup that runs when the scene starts:
///  1. Builds the village if the scene does not already contain one.
///  2. Builds the third-person player + procedural character + pistol if
///     they are not already in the scene.
///  3. Wires the main camera to the third-person rig.
///  4. Adds the HUD and handles the T key (reset shooting-range targets).
///
/// SampleScene.unity is the only scene; everything spawns via GameBootstrap.
/// GameBootstrap wires component references only — it never overrides
/// component defaults (camera pitch, distance, FOV, etc.) with hardcoded
/// values. Each script's own serialized defaults control its behavior.
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    private ThirdPersonPlayer _player;
    private GameHud _hud;

    private void Awake()
    {
        Application.targetFrameRate = -1;

        // 1) Village ---------------------------------------------------------
        VillageBuilder.BuildVillage();

        // 2) Player ----------------------------------------------------------
        _player = FindPlayer();
        if (_player == null) _player = CreatePlayer();

        // 3) Camera + lighting ------------------------------------------------
        SetupCameraAndLighting();

        // 4) HUD ---------------------------------------------------------------
        _hud = FindHud();
        if (_hud == null)
        {
            var hudGo = new GameObject("GameHud");
            _hud = hudGo.AddComponent<GameHud>();
        }
        _hud.pistol = _player != null ? _player.pistol : null;
        _hud.player = _player;
        _hud.BuildHud();

        // Start with the mouse free so the "click to play" overlay is seen.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        // T resets the shooting range.
        if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
        {
            ShootableTarget.ResetAll();
            if (_hud != null) _hud.BuildHud(); // harmless if already built; score text refreshes in Hud.Update
        }
    }

    private static ThirdPersonPlayer FindPlayer()
    {
        GameObject go = GameObject.Find("Player");
        if (go == null) return null;
        ThirdPersonPlayer p = go.GetComponent<ThirdPersonPlayer>();
        return p;
    }

    private static ThirdPersonPlayer CreatePlayer()
    {
        var go = new GameObject("Player");
        go.transform.position = VillageBuilder.PlayerSpawnPosition;
        go.transform.rotation = Quaternion.Euler(0f, VillageBuilder.PlayerSpawnYaw, 0f);
        go.layer = LayerMask.NameToLayer("Ignore Raycast");

        var controller = go.AddComponent<CharacterController>();
        controller.radius = 0.34f;
        controller.height = 1.75f;
        controller.center = Vector3.up * 0.9f;
        controller.stepOffset = 0.45f;
        controller.slopeLimit = 55f;

        var character = go.AddComponent<ProceduralCharacter>();
        character.BuildCharacter();

        var pistol = go.AddComponent<Pistol>();
        if (character.PistolHolder != null) pistol.BuildPistol(character.PistolHolder);

        var player = go.AddComponent<ThirdPersonPlayer>();
        player.character = character;
        player.pistol = pistol;
        return player;
    }

    private void SetupCameraAndLighting()
    {
        // Camera ----------------------------------------------------------------
        Camera cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            camGo.AddComponent<AudioListener>();
        }

        ThirdPersonCamera rig = cam.GetComponent<ThirdPersonCamera>();
        if (rig == null) rig = cam.gameObject.AddComponent<ThirdPersonCamera>();
        if (_player != null)
        {
            rig.target = _player.transform;
            rig.player = _player;
            if (_player.playerCamera == null) _player.playerCamera = rig;
        }
        rig.SnapBehindPlayer();

        // Sun --------------------------------------------------------------------
        Light sun = null;
        foreach (Light l in Object.FindObjectsByType<Light>())
        {
            if (l.type == LightType.Directional) { sun = l; break; }
        }
        if (sun == null)
        {
            var sunGo = new GameObject("Directional Light");
            sun = sunGo.AddComponent<Light>();
        }
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.94f, 0.82f);
        sun.intensity = 2.6f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(52f, -38f, 0f);

        // Sky + fog + ambient -----------------------------------------------------
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            var skyMat = new Material(skyShader);
            skyMat.name = "FizzledSky";
            if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", new Color(0.55f, 0.72f, 0.95f));
            if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", new Color(0.45f, 0.52f, 0.40f));
            RenderSettings.skybox = skyMat;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.72f, 0.82f, 0.92f);
        RenderSettings.fogStartDistance = 70f;
        RenderSettings.fogEndDistance = 160f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1.05f;
    }

    private static GameHud FindHud()
    {
        GameObject go = GameObject.Find("GameHud");
        if (go == null) return null;
        return go.GetComponent<GameHud>();
    }
}
