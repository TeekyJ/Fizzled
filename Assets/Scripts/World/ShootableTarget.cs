using System.Collections.Generic;
using UnityEngine;

/// <summary>Kinds of range target that react differently when shot.</summary>
public enum TargetKind
{
    Balloon,
    Bottle,
    PaperTarget
}

/// <summary>
/// A target on the little shooting range. Balloons pop, bottles topple and
/// paper targets flip back and wobble. Every target can be reset with T.
/// Registering hits updates the shared <see cref="Score"/> shown in the HUD.
/// </summary>
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public partial class ShootableTarget : MonoBehaviour
{
    public TargetKind kind = TargetKind.Balloon;

    /// <summary>Targets hit since the last reset (shown in the HUD).</summary>
    public static int Score { get; private set; }
    public static int TotalTargets => AllTargets.Count;
    public static readonly List<ShootableTarget> AllTargets = new List<ShootableTarget>();

    private bool _hit;
    private float _animTime;
    private Quaternion _startLocalRot;
    private Vector3 _startLocalPos;
    private Transform _visualRoot;
    private Renderer[] _renderers;

    private void Awake()
    {
        _startLocalRot = transform.localRotation;
        _startLocalPos = transform.localPosition;
        _visualRoot = transform;
        _renderers = GetComponentsInChildren<Renderer>();
        if (!AllTargets.Contains(this)) AllTargets.Add(this);
    }

    private void OnEnable()
    {
        if (_renderers == null || _renderers.Length == 0)
            _renderers = GetComponentsInChildren<Renderer>();
        if (!AllTargets.Contains(this)) AllTargets.Add(this);
    }

    private void OnDestroy()
    {
        AllTargets.Remove(this);
    }

    public bool IsHit => _hit;

    public void RegisterHit(Vector3 hitPoint)
    {
        if (_hit) return;
        _hit = true;
        Score++;
        _animTime = 0f;

        if (kind == TargetKind.Balloon)
        {
            // Balloon pops instantly; a small burst is spawned by re-using
            // the pistol impact effect visual language here (coloured bits).
            SpawnPop(hitPoint);
            if (_visualRoot != null) _visualRoot.gameObject.SetActive(false);
        }
        // Bottles and paper targets animate in Update().
    }

    public void ResetTarget()
    {
        _hit = false;
        _animTime = 0f;
        transform.localRotation = _startLocalRot;
        transform.localPosition = _startLocalPos;
        if (_visualRoot != null) _visualRoot.gameObject.SetActive(true);
        if (_renderers != null)
        {
            foreach (Renderer r in _renderers) if (r != null) r.enabled = true;
        }
    }

    public static void ResetAll()
    {
        Score = 0;
        foreach (ShootableTarget t in AllTargets)
            if (t != null) t.ResetTarget();
    }

    private void Update()
    {
        if (!_hit) return;
        _animTime += Time.deltaTime;

        if (kind == TargetKind.Bottle)
        {
            // Topple away from whoever shot it: fall backwards (+local X topples
            // around Z) until lying down, with a little bounce settle.
            float fall = Mathf.Clamp01(_animTime * 3.2f);
            float ease = 1f - Mathf.Pow(1f - fall, 3f);
            float bounce = fall >= 1f ? Mathf.Sin(Mathf.Min(_animTime - 0.31f, 0.6f) * 18f) * 0.06f * Mathf.Exp(-(_animTime - 0.31f) * 6f) : 0f;
            // Negative Z rotation topples the bottle toward local +X — away
            // from a shooter standing west of the range table.
            transform.localRotation = _startLocalRot * Quaternion.Euler(0f, 0f, -88f * ease - bounce * 57.3f);
            // Lift by roughly the bottle radius as it falls so it rests on the
            // surface instead of clipping into it.
            transform.localPosition = _startLocalPos + Vector3.up * (0.055f * ease);
        }
        else if (kind == TargetKind.PaperTarget)
        {
            // Flip back then spring-wobble like a hinged target.
            float t = _animTime;
            float flip = Mathf.Clamp01(t * 5f);
            float wobble = Mathf.Sin(t * 11f) * 10f * Mathf.Exp(-t * 2.2f);
            float angle = -55f * (1f - Mathf.Pow(1f - flip, 2f)) + wobble * flip;
            transform.localRotation = _startLocalRot * Quaternion.Euler(angle, 0f, 0f);
        }
    }

    private void SpawnPop(Vector3 at)
    {
        var root = new GameObject("BalloonPop");
        root.transform.position = at;
        root.transform.SetParent(null);

        // Match the popped balloon's colour when we can read it back.
        Color popColor = new Color(0.9f, 0.3f, 0.3f);
        if (_renderers != null && _renderers.Length > 0 && _renderers[0] != null && _renderers[0].sharedMaterial != null)
        {
            Material m = _renderers[0].sharedMaterial;
            if (m.HasProperty("_BaseColor")) popColor = m.GetColor("_BaseColor");
            else if (m.HasProperty("_Color")) popColor = m.GetColor("_Color");
        }
        Material mat = MaterialLibrary.Get(popColor, 0.4f);

        var shards = new List<Transform>();
        for (int i = 0; i < 8; i++)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(root.transform, false);
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial = mat;
            go.transform.localScale = Vector3.one * Random.Range(0.02f, 0.05f);
            go.transform.rotation = Random.rotation;
            shards.Add(go.transform);
        }
        var driver = root.AddComponent<BalloonPopDriver>();
        driver.Init(shards);
    }
}
