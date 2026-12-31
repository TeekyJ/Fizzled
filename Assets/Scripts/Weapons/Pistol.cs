using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// A hitscan pistol held in the character's right hand.
/// Left mouse / right trigger fires, R reloads. Shots are resolved with a
/// raycast from the camera centre (so they land on the crosshair) while the
/// visible tracer streaks from the muzzle to the impact point. Includes a
/// muzzle flash, procedural gunshot audio, recoil and impact bursts.
/// Ammunition: 12-round magazine, infinite reserve.
/// </summary>
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public partial class Pistol : MonoBehaviour
{
    [Header("Pistol")]
    public int magazineSize = 12;
    public float fireInterval = 0.22f;      // seconds between shots
    public float reloadTime = 1.15f;
    public float range = 120f;
    public float hipSpreadDeg = 1.6f;
    public float aimSpreadDeg = 0.25f;
    public float moveSpreadDeg = 1.2f;

    public int AmmoInMag { get; private set; }
    public bool IsReloading { get; private set; }
    public float Reload01 { get; private set; }
    public float Recoil01 { get; private set; }

    /// <summary>Set by the player controller each frame (right mouse held).</summary>
    public bool IsAiming { get; set; }
    /// <summary>Set by the player controller: extra spread while moving.</summary>
    public float MoveSpread01 { get; set; }

    /// <summary>Raised so the camera/HUD can react (pitch kick, ammo display).</summary>
    public event System.Action OnFired;
    public event System.Action OnAmmoChanged;

    private Transform _muzzle;
    private Transform _slide;
    private GameObject _muzzleFlash;
    private Light _flashLight;
    private float _flashTimer;
    private float _nextFireTime;
    private float _reloadEndTime;
    private AudioSource _audio;
    private AudioClip _shotClip;
    private AudioClip _clickClip;
    private AudioClip _reloadClip;

    private static readonly List<Tracer> Tracers = new List<Tracer>();
    private static readonly List<ImpactBurst> Bursts = new List<ImpactBurst>();
    private static Transform _effectsRoot;

    private class Tracer
    {
        public Transform Obj;
        public float Life;
    }

    private class ImpactBurst
    {
        public readonly List<Transform> Shards = new List<Transform>();
        public readonly List<Vector3> Velocities = new List<Vector3>();
        public float Life;
        public float MaxLife;
    }

    // ------------------------------------------------------------------ build
    /// <summary>Builds the pistol meshes under the given hand holder transform.</summary>
    public void BuildPistol(Transform holder)
    {
        if (holder == null || _muzzle != null) return;

        Material metal = MaterialLibrary.Get(new Color(0.13f, 0.13f, 0.15f), 0.55f, 0.75f);
        Material gripMat = MaterialLibrary.Get(new Color(0.32f, 0.19f, 0.10f), 0.65f, 0f);
        Material accent = MaterialLibrary.Get(new Color(0.75f, 0.55f, 0.20f), 0.35f, 0.85f);

        var root = new GameObject("Pistol");
        root.transform.SetParent(holder, false);
        root.transform.localPosition = Vector3.zero;
        root.transform.localRotation = Quaternion.identity;

        // Grip (angled slightly back) + frame + slide. Barrel points +Z.
        Transform grip = Child(root.transform, "Grip", new Vector3(0f, -0.055f, -0.015f), Quaternion.Euler(14f, 0f, 0f));
        Box(grip, "GripMesh", Vector3.zero, new Vector3(0.035f, 0.115f, 0.055f), gripMat);
        Box(root.transform, "Frame", new Vector3(0f, 0.005f, 0.035f), new Vector3(0.034f, 0.045f, 0.17f), metal);
        _slide = Child(root.transform, "Slide", new Vector3(0f, 0.038f, 0.040f), Quaternion.identity);
        Box(_slide, "SlideMesh", Vector3.zero, new Vector3(0.038f, 0.038f, 0.185f), metal);
        Box(_slide, "BarrelTip", new Vector3(0f, 0.002f, 0.10f), new Vector3(0.020f, 0.020f, 0.030f), accent);
        // Front + rear sights.
        Box(_slide, "FrontSight", new Vector3(0f, 0.032f, 0.082f), new Vector3(0.008f, 0.022f, 0.010f), metal);
        Box(_slide, "RearSight", new Vector3(0f, 0.032f, -0.080f), new Vector3(0.026f, 0.022f, 0.010f), metal);
        // Trigger guard hint.
        Box(root.transform, "TriggerGuard", new Vector3(0f, -0.028f, 0.055f), new Vector3(0.010f, 0.045f, 0.060f), metal);

        _muzzle = Child(root.transform, "Muzzle", new Vector3(0f, 0.042f, 0.155f), Quaternion.identity);

        // Muzzle flash: flattened emissive star of two crossed boxes + light.
        Material flashMat = MaterialLibrary.Get(new Color(1f, 0.72f, 0.25f), 0.2f, 0f, new Color(1f, 0.62f, 0.18f), 6f);
        _muzzleFlash = new GameObject("MuzzleFlash");
        _muzzleFlash.transform.SetParent(_muzzle, false);
        Box(_muzzleFlash.transform, "FlashA", new Vector3(0f, 0f, 0.05f), new Vector3(0.16f, 0.035f, 0.14f), flashMat);
        Box(_muzzleFlash.transform, "FlashB", new Vector3(0f, 0f, 0.05f), new Vector3(0.035f, 0.16f, 0.14f), flashMat);
        Sphere(_muzzleFlash.transform, "FlashCore", new Vector3(0f, 0f, 0.03f), Vector3.one * 0.09f, flashMat);
        _muzzleFlash.SetActive(false);

        var lightGo = new GameObject("MuzzleLight");
        lightGo.transform.SetParent(_muzzle, false);
        _flashLight = lightGo.AddComponent<Light>();
        _flashLight.type = LightType.Point;
        _flashLight.color = new Color(1f, 0.72f, 0.35f);
        _flashLight.intensity = 0f;
        _flashLight.range = 9f;
        _flashLight.shadows = LightShadows.None;

        // Audio (all clips are synthesised — no audio files needed).
        _audio = gameObject.GetComponent<AudioSource>();
        if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();
        _audio.playOnAwake = false;
        _audio.spatialBlend = 0.25f;
        _shotClip = MakeGunshotClip();
        _clickClip = MakeClickClip();
        _reloadClip = MakeReloadClip();

        AmmoInMag = magazineSize;
        EnsureEffectsRoot();
    }

    /// <summary>
    /// Re-finds muzzle/slide/flash transforms in an already-built pistol.
    /// Needed for the baked Village scene, where these private references
    /// are not serialised into the scene file.
    /// </summary>
    public void AcquireBuiltParts()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            switch (t.name)
            {
                case "Muzzle": _muzzle = t; break;
                case "Slide": _slide = t; break;
                case "MuzzleFlash": _muzzleFlash = t.gameObject; break;
                case "MuzzleLight":
                    _flashLight = t.GetComponent<Light>();
                    break;
            }
        }
    }

    private void Awake()
    {
        // When the scene is baked by the editor builder, BuildPistol has
        // already run in edit mode; just make sure audio fields exist.
        if (_muzzle == null) AcquireBuiltParts();
        if (_audio == null)
        {
            _audio = gameObject.GetComponent<AudioSource>();
            if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0.25f;
        }
        if (_shotClip == null) _shotClip = MakeGunshotClip();
        if (_clickClip == null) _clickClip = MakeClickClip();
        if (_reloadClip == null) _reloadClip = MakeReloadClip();
        if (AmmoInMag == 0 && !IsReloading) AmmoInMag = magazineSize;
        EnsureEffectsRoot();
    }

    // ------------------------------------------------------------------- shoot
    private void Update()
    {
        // Recoil + flash decay.
        Recoil01 = Mathf.Max(0f, Recoil01 - Time.deltaTime * 6f);
        if (_flashTimer > 0f)
        {
            _flashTimer -= Time.deltaTime;
            if (_flashTimer <= 0f && _muzzleFlash != null)
            {
                _muzzleFlash.SetActive(false);
                if (_flashLight != null) _flashLight.intensity = 0f;
            }
        }
        if (_slide != null)
        {
            // Slide snaps back briefly on each shot.
            float kick = Recoil01 * 0.045f;
            _slide.localPosition = new Vector3(0f, 0.038f, 0.040f - kick);
        }

        // Reload progress.
        if (IsReloading)
        {
            Reload01 = 1f - Mathf.Clamp01((_reloadEndTime - Time.time) / reloadTime);
            if (Time.time >= _reloadEndTime)
            {
                IsReloading = false;
                Reload01 = 0f;
                AmmoInMag = magazineSize;
                OnAmmoChanged?.Invoke();
            }
        }

        bool locked = Cursor.lockState == CursorLockMode.Locked;
        bool trigger = false;
        if (locked)
        {
            if (Mouse.current != null && Mouse.current.leftButton.isPressed) trigger = true;
            Gamepad pad = Gamepad.current;
            if (pad != null && pad.rightTrigger.isPressed) trigger = true;
        }

        if (trigger && !IsReloading && Time.time >= _nextFireTime)
        {
            if (AmmoInMag > 0) Fire();
            else
            {
                // Dry click throttled by the fire interval, then auto-reload.
                _nextFireTime = Time.time + fireInterval;
                if (_audio != null && _clickClip != null) _audio.PlayOneShot(_clickClip, 0.5f);
                StartReload();
            }
        }

        if (locked && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            StartReload();

        TickEffects(Time.deltaTime);
    }

    public void StartReload()
    {
        if (IsReloading || AmmoInMag >= magazineSize) return;
        IsReloading = true;
        Reload01 = 0f;
        _reloadEndTime = Time.time + reloadTime;
        if (_audio != null && _reloadClip != null) _audio.PlayOneShot(_reloadClip, 0.6f);
        OnAmmoChanged?.Invoke();
    }

    private void Fire()
    {
        _nextFireTime = Time.time + fireInterval;
        AmmoInMag--;
        Recoil01 = 1f;
        if (_audio != null && _shotClip != null) _audio.PlayOneShot(_shotClip, 0.85f);
        OnAmmoChanged?.Invoke();
        OnFired?.Invoke();

        // Ray from the camera centre so shots follow the crosshair.
        Camera cam = Camera.main;
        Vector3 origin = cam != null ? cam.transform.position : transform.position;
        Vector3 baseDir = cam != null ? cam.transform.forward : transform.forward;

        float spreadDeg = IsAiming ? aimSpreadDeg : hipSpreadDeg;
        spreadDeg += moveSpreadDeg * MoveSpread01;
        float spreadRad = Mathf.Deg2Rad * spreadDeg;
        Vector3 dir = baseDir
                      + camRight(cam) * (Random.Range(-1f, 1f) * spreadRad)
                      + camUp(cam) * (Random.Range(-1f, 1f) * spreadRad);
        dir.Normalize();

        int mask = ~(1 << LayerMask.NameToLayer("Ignore Raycast"));
        Vector3 muzzlePos = _muzzle != null ? _muzzle.position : origin + baseDir;
        Vector3 endPoint = origin + dir * range;

        if (Physics.Raycast(origin, dir, out RaycastHit hit, range, mask, QueryTriggerInteraction.Ignore))
        {
            endPoint = hit.point;
            SpawnImpact(hit.point, hit.normal);
            ShootableTarget target = hit.collider.GetComponentInParent<ShootableTarget>();
            if (target != null) target.RegisterHit(hit.point);
        }

        SpawnTracer(muzzlePos, endPoint);
        ShowMuzzleFlash();

        if (AmmoInMag == 0)
        {
            // Brief delay feel: reload starts immediately so flow stays smooth.
            StartReload();
        }
    }

    private static Vector3 camRight(Camera cam)
    {
        return cam != null ? cam.transform.right : Vector3.right;
    }

    private static Vector3 camUp(Camera cam)
    {
        return cam != null ? cam.transform.up : Vector3.up;
    }

    private void ShowMuzzleFlash()
    {
        if (_muzzleFlash != null)
        {
            _muzzleFlash.SetActive(true);
            _muzzleFlash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            float s = Random.Range(0.85f, 1.25f);
            _muzzleFlash.transform.localScale = Vector3.one * s;
        }
        if (_flashLight != null) _flashLight.intensity = 26f;
        _flashTimer = 0.05f;
    }

    // ---------------------------------------------------------------- effects
    private static void EnsureEffectsRoot()
    {
        if (_effectsRoot != null) return;
        var go = new GameObject("FizzledEffects");
        _effectsRoot = go.transform;
        Object.DontDestroyOnLoad(go);
    }

    private static void SpawnTracer(Vector3 from, Vector3 to)
    {
        EnsureEffectsRoot();
        Material mat = MaterialLibrary.Get(new Color(1f, 0.85f, 0.4f), 0.2f, 0f, new Color(1f, 0.8f, 0.35f), 3.5f);

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Tracer";
        go.transform.SetParent(_effectsRoot, false);
        Collider col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        var rend = go.GetComponent<Renderer>();
        if (rend != null) rend.sharedMaterial = mat;

        Vector3 mid = (from + to) * 0.5f;
        float len = Vector3.Distance(from, to);
        go.transform.position = mid;
        if (len > 0.05f) go.transform.LookAt(to);
        go.transform.localScale = new Vector3(0.012f, 0.012f, Mathf.Max(len, 0.1f));
        go.layer = LayerMask.NameToLayer("Ignore Raycast");

        Tracers.Add(new Tracer { Obj = go.transform, Life = 0.075f });
    }

    private static void SpawnImpact(Vector3 point, Vector3 normal)
    {
        EnsureEffectsRoot();
        Material mat = MaterialLibrary.Get(new Color(0.95f, 0.75f, 0.35f), 0.3f, 0f, new Color(0.9f, 0.6f, 0.2f), 1.2f);
        Material dustMat = MaterialLibrary.Get(new Color(0.72f, 0.64f, 0.5f), 0.8f);

        var burst = new ImpactBurst { Life = 0.38f, MaxLife = 0.38f };
        const int count = 9;
        for (int i = 0; i < count; i++)
        {
            GameObject go = GameObject.CreatePrimitive(i % 3 == 0 ? PrimitiveType.Sphere : PrimitiveType.Cube);
            go.name = "ImpactShard";
            go.transform.SetParent(_effectsRoot, false);
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial = i % 3 == 0 ? mat : dustMat;

            go.transform.position = point + normal * 0.02f;
            float size = Random.Range(0.015f, 0.045f);
            go.transform.localScale = Vector3.one * size;
            go.transform.rotation = Random.rotation;
            go.layer = LayerMask.NameToLayer("Ignore Raycast");

            Vector3 vel = normal * Random.Range(1.2f, 3.2f)
                          + Random.onUnitSphere * Random.Range(0.6f, 1.8f);
            vel.y += 1.2f;
            burst.Shards.Add(go.transform);
            burst.Velocities.Add(vel);
        }
        Bursts.Add(burst);
    }

    private static void TickEffects(float dt)
    {
        for (int i = Tracers.Count - 1; i >= 0; i--)
        {
            Tracer t = Tracers[i];
            t.Life -= dt;
            if (t.Life <= 0f || t.Obj == null)
            {
                if (t.Obj != null) Object.Destroy(t.Obj.gameObject);
                Tracers.RemoveAt(i);
            }
        }

        for (int i = Bursts.Count - 1; i >= 0; i--)
        {
            ImpactBurst b = Bursts[i];
            b.Life -= dt;
            float shrink = Mathf.Clamp01(b.Life / b.MaxLife);
            bool dead = b.Life <= 0f;
            for (int j = 0; j < b.Shards.Count; j++)
            {
                Transform shard = b.Shards[j];
                if (shard == null) continue;
                if (dead)
                {
                    Object.Destroy(shard.gameObject);
                    continue;
                }
                Vector3 vel = b.Velocities[j];
                vel.y -= 6.5f * dt;
                b.Velocities[j] = vel;
                shard.position += vel * dt;
                shard.localScale = Vector3.Max(shard.localScale * (0.5f + 0.5f * shrink), Vector3.zero);
                // Fade by shrinking toward the end of life.
                if (b.Life < 0.08f) shard.localScale *= 0.8f;
            }
            if (dead) Bursts.RemoveAt(i);
        }
    }

    // ------------------------------------------------------------------- audio
    private static AudioClip MakeGunshotClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.28f;
        int samples = Mathf.CeilToInt(sampleRate * duration);
        var data = new float[samples];
        float low = 0f;
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)sampleRate;
            float env = Mathf.Exp(-t * 26f);
            float crackEnv = Mathf.Exp(-t * 90f);
            float noise = Random.Range(-1f, 1f);
            // Cheap low-pass for the body of the shot.
            low += 0.35f * (noise - low);
            float thump = Mathf.Sin(2f * Mathf.PI * (95f - t * 220f) * t) * Mathf.Exp(-t * 20f) * 0.7f;
            data[i] = Mathf.Clamp((low * env * 1.5f + noise * crackEnv * 0.9f + thump) * 0.75f, -1f, 1f);
        }
        AudioClip clip = AudioClip.Create("PistolShot", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip MakeClickClip()
    {
        return MakeNoiseBurst("DryClick", 0.05f, 60f, 0.6f);
    }

    private static AudioClip MakeReloadClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.85f;
        int samples = Mathf.CeilToInt(sampleRate * duration);
        var data = new float[samples];
        // Two metallic clicks: mag out (~0.12s) and mag in + slide (~0.62s).
        AddClick(data, sampleRate, 0.10f, 45f, 0.5f);
        AddClick(data, sampleRate, 0.58f, 60f, 0.65f);
        AddClick(data, sampleRate, 0.74f, 80f, 0.55f);
        AudioClip clip = AudioClip.Create("PistolReload", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static void AddClick(float[] data, int sampleRate, float atTime, float decay, float amp)
    {
        int start = Mathf.FloorToInt(atTime * sampleRate);
        float low = 0f;
        for (int i = start; i < data.Length; i++)
        {
            float t = (i - start) / (float)sampleRate;
            if (t > 0.12f) break;
            float noise = Random.Range(-1f, 1f);
            low += 0.5f * (noise - low);
            data[i] += (low * 0.8f + noise * 0.35f) * Mathf.Exp(-t * decay) * amp;
        }
    }

    private static AudioClip MakeNoiseBurst(string name, float duration, float decay, float amp)
    {
        const int sampleRate = 44100;
        int samples = Mathf.CeilToInt(sampleRate * duration);
        var data = new float[samples];
        AddClick(data, sampleRate, 0f, decay, amp);
        AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // --------------------------------------------------------------- build util
    private static Transform Child(Transform parent, string name, Vector3 pos, Quaternion rot)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        return go.transform;
    }

    private static void Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = size;
        if (mat != null)
        {
            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial = mat;
        }
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        go.layer = LayerMask.NameToLayer("Ignore Raycast");
    }

    private static void Sphere(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = size;
        if (mat != null)
        {
            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial = mat;
        }
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        go.layer = LayerMask.NameToLayer("Ignore Raycast");
    }
}
