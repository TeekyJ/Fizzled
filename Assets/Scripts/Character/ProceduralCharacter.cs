using UnityEngine;

/// <summary>
/// Builds a stylised low-poly character from primitives (torso, head with cap,
/// articulated arms and legs) and animates it procedurally in code:
/// walk/run cycle, idle breathing, crouch, jump pose, two-handed pistol aim
/// and a simple reload motion. No Animator or external model is required.
///
/// The model faces local +Z. Body parts use pivot transforms so rotations
/// swing naturally from the shoulder / hip / knee / elbow.
/// </summary>
public class ProceduralCharacter : MonoBehaviour
{
    [Header("Outfit colours")]
    public Color skinColor = new Color(0.92f, 0.68f, 0.52f);
    public Color jacketColor = new Color(0.13f, 0.32f, 0.36f);   // teal jacket
    public Color shirtColor = new Color(0.92f, 0.90f, 0.86f);
    public Color pantsColor = new Color(0.23f, 0.22f, 0.28f);    // dark jeans
    public Color bootsColor = new Color(0.16f, 0.11f, 0.08f);
    public Color capColor = new Color(0.78f, 0.25f, 0.18f);      // red cap

    // Joints (exposed so the pistol can attach to the right hand).
    public Transform Hips { get; private set; }
    public Transform Torso { get; private set; }
    public Transform HeadPivot { get; private set; }
    public Transform ShoulderR { get; private set; }
    public Transform ElbowR { get; private set; }
    public Transform HandR { get; private set; }
    public Transform ShoulderL { get; private set; }
    public Transform ElbowL { get; private set; }
    public Transform HandL { get; private set; }
    public Transform HipR { get; private set; }
    public Transform KneeR { get; private set; }
    public Transform HipL { get; private set; }
    public Transform KneeL { get; private set; }

    /// <summary>Empty transform parented to the right hand; the pistol builds here.</summary>
    public Transform PistolHolder { get; private set; }

    private float _walkPhase;
    private float _idleTime;
    private float _crouchAmount;     // 0 = standing, 1 = crouching (smoothed)
    private float _aimBlend;         // 0 = relaxed arms, 1 = aiming (smoothed)
    private float _speedBlend;       // smoothed speed 0..1

    private void Awake()
    {
        // In the baked Village scene the joint references below are not
        // serialised, so re-acquire them from the built hierarchy by name.
        if (Hips == null) AcquireJoints();
    }

    /// <summary>Finds joint transforms in an already-built character hierarchy.</summary>
    public void AcquireJoints()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            switch (t.name)
            {
                case "Hips": Hips = t; break;
                case "Torso": Torso = t; break;
                case "HeadPivot": HeadPivot = t; break;
                case "ShoulderR": ShoulderR = t; break;
                case "ElbowR": ElbowR = t; break;
                case "HandR": HandR = t; break;
                case "ShoulderL": ShoulderL = t; break;
                case "ElbowL": ElbowL = t; break;
                case "HandL": HandL = t; break;
                case "HipR": HipR = t; break;
                case "KneeR": KneeR = t; break;
                case "HipL": HipL = t; break;
                case "KneeL": KneeL = t; break;
                case "PistolHolder": PistolHolder = t; break;
            }
        }
    }

    // ------------------------------------------------------------------ build
    public void BuildCharacter()
    {
        if (Hips != null) return; // already built

        Material skin = MaterialLibrary.Get(skinColor, 0.5f);
        Material jacket = MaterialLibrary.Get(jacketColor, 0.55f);
        Material shirt = MaterialLibrary.Get(shirtColor, 0.6f);
        Material pants = MaterialLibrary.Get(pantsColor, 0.6f);
        Material boots = MaterialLibrary.Get(bootsColor, 0.4f);
        Material capMat = MaterialLibrary.Get(capColor, 0.55f);
        Material dark = MaterialLibrary.Get(new Color(0.09f, 0.09f, 0.11f), 0.4f);

        Hips = Joint(transform, "Hips", new Vector3(0f, 1.00f, 0f));
        // Pelvis / belt
        Box(Hips, "Pelvis", new Vector3(0f, 0.02f, 0f), new Vector3(0.34f, 0.18f, 0.22f), pants);
        Box(Hips, "Belt", new Vector3(0f, 0.12f, 0f), new Vector3(0.35f, 0.07f, 0.23f), boots);

        Torso = Joint(Hips, "Torso", new Vector3(0f, 0.10f, 0f));
        // Jacket torso, slightly tapered look via chest + waist boxes.
        Box(Torso, "Waist", new Vector3(0f, 0.10f, 0f), new Vector3(0.36f, 0.24f, 0.24f), jacket);
        Box(Torso, "Chest", new Vector3(0f, 0.34f, 0f), new Vector3(0.42f, 0.30f, 0.26f), jacket);
        // Shirt front panel (V visible at the neckline).
        Box(Torso, "Shirt", new Vector3(0f, 0.36f, 0.115f), new Vector3(0.16f, 0.26f, 0.03f), shirt);
        // Collar.
        Box(Torso, "Collar", new Vector3(0f, 0.52f, 0f), new Vector3(0.24f, 0.07f, 0.20f), jacket);

        // ---- Head -------------------------------------------------------
        HeadPivot = Joint(Torso, "HeadPivot", new Vector3(0f, 0.54f, 0f));
        Cylinder(HeadPivot, "Neck", new Vector3(0f, 0.03f, 0f), 0.055f, 0.09f, skin);
        Sphere(HeadPivot, "Head", new Vector3(0f, 0.20f, 0f), new Vector3(0.24f, 0.27f, 0.24f), skin);
        // Ears + simple eyes / brows so the face reads from the front.
        Sphere(HeadPivot, "EarR", new Vector3(0.12f, 0.19f, 0f), Vector3.one * 0.05f, skin);
        Sphere(HeadPivot, "EarL", new Vector3(-0.12f, 0.19f, 0f), Vector3.one * 0.05f, skin);
        Box(HeadPivot, "EyeR", new Vector3(0.05f, 0.21f, 0.115f), new Vector3(0.035f, 0.045f, 0.02f), dark);
        Box(HeadPivot, "EyeL", new Vector3(-0.05f, 0.21f, 0.115f), new Vector3(0.035f, 0.045f, 0.02f), dark);
        Box(HeadPivot, "Nose", new Vector3(0f, 0.17f, 0.12f), new Vector3(0.035f, 0.05f, 0.03f), skin);
        // Cap: dome + brim facing +Z.
        Sphere(HeadPivot, "CapTop", new Vector3(0f, 0.30f, -0.01f), new Vector3(0.26f, 0.16f, 0.26f), capMat);
        Box(HeadPivot, "CapBrim", new Vector3(0f, 0.275f, 0.16f), new Vector3(0.20f, 0.025f, 0.16f), capMat);
        Sphere(HeadPivot, "CapButton", new Vector3(0f, 0.38f, -0.01f), Vector3.one * 0.045f, capMat);

        // ---- Arms -------------------------------------------------------  (+X = character's right)
        BuildArm(true, jacket, skin, boots);
        BuildArm(false, jacket, skin, boots);

        // ---- Legs -------------------------------------------------------
        BuildLeg(true, pants, boots);
        BuildLeg(false, pants, boots);

        // Backpack strap detail on the back.
        Box(Torso, "Strap", new Vector3(0f, 0.32f, -0.14f), new Vector3(0.08f, 0.34f, 0.02f), boots);
    }

    private void BuildArm(bool right, Material sleeve, Material skin, Material cuff)
    {
        float side = right ? 1f : -1f;
        string s = right ? "R" : "L";

        Transform shoulder = Joint(Torso, "Shoulder" + s, new Vector3(0.26f * side, 0.46f, 0f));
        // Shoulder pad.
        Sphere(shoulder, "ShoulderPad", Vector3.zero, Vector3.one * 0.13f, sleeve);
        // Upper arm hangs down (-Y) from the pivot.
        Box(shoulder, "UpperArm", new Vector3(0f, -0.15f, 0f), new Vector3(0.11f, 0.30f, 0.11f), sleeve);

        Transform elbow = Joint(shoulder, "Elbow" + s, new Vector3(0f, -0.30f, 0f));
        Box(elbow, "Forearm", new Vector3(0f, -0.12f, 0f), new Vector3(0.095f, 0.26f, 0.095f), sleeve);
        Box(elbow, "Cuff", new Vector3(0f, -0.235f, 0f), new Vector3(0.105f, 0.05f, 0.105f), cuff);

        Transform hand = Joint(elbow, "Hand" + s, new Vector3(0f, -0.27f, 0f));
        Box(hand, "HandMesh", new Vector3(0f, -0.03f, 0f), new Vector3(0.09f, 0.11f, 0.10f), skin);

        if (right)
        {
            ShoulderR = shoulder; ElbowR = elbow; HandR = hand;
            // Pistol holder: +90 deg about X so the gun (built pointing +Z in
            // holder space) points down when the arm hangs, and forward when
            // the arm is raised to aim.
            PistolHolder = Joint(hand, "PistolHolder", new Vector3(0f, -0.07f, 0.02f));
            PistolHolder.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        else
        {
            ShoulderL = shoulder; ElbowL = elbow; HandL = hand;
        }
    }

    private void BuildLeg(bool right, Material pants, Material boots)
    {
        float side = right ? 1f : -1f;
        string s = right ? "R" : "L";

        Transform hip = Joint(Hips, "Hip" + s, new Vector3(0.11f * side, -0.06f, 0f));
        Box(hip, "Thigh", new Vector3(0f, -0.21f, 0f), new Vector3(0.15f, 0.44f, 0.16f), pants);

        Transform knee = Joint(hip, "Knee" + s, new Vector3(0f, -0.44f, 0f));
        Box(knee, "Shin", new Vector3(0f, -0.19f, 0f), new Vector3(0.12f, 0.40f, 0.13f), pants);
        // Boot: foot extends forward (+Z).
        Box(knee, "Boot", new Vector3(0f, -0.40f, 0.045f), new Vector3(0.13f, 0.09f, 0.27f), boots);

        if (right) { HipR = hip; KneeR = knee; }
        else { HipL = hip; KneeL = knee; }
    }

    // ------------------------------------------------------------- animation
    /// <summary>
    /// Drives the procedural animation.
    /// </summary>
    /// <param name="moveSpeed">Horizontal speed in m/s (0 when still).</param>
    /// <param name="grounded">False while airborne (jump/fall pose).</param>
    /// <param name="aiming">Player is holding the aim button.</param>
    /// <param name="aimPitchDeg">Camera pitch in degrees (+ = looking up).</param>
    /// <param name="crouching">Crouch held.</param>
    /// <param name="reloading">Reload in progress.</param>
    /// <param name="reload01">Reload progress 0..1.</param>
    /// <param name="recoil01">Short-lived recoil pulse 0..1.</param>
    public void Animate(float moveSpeed, bool grounded, bool aiming, float aimPitchDeg,
                        bool crouching, bool reloading, float reload01, float recoil01, float dt)
    {
        if (Hips == null) return;
        dt = Mathf.Max(dt, 0.0001f);

        float targetSpeedBlend = grounded ? Mathf.Clamp01(moveSpeed / 7f) : 0f;
        _speedBlend = Mathf.Lerp(_speedBlend, targetSpeedBlend, 1f - Mathf.Exp(-10f * dt));
        _crouchAmount = Mathf.Lerp(_crouchAmount, crouching && grounded ? 1f : 0f, 1f - Mathf.Exp(-12f * dt));
        _aimBlend = Mathf.Lerp(_aimBlend, aiming ? 1f : 0f, 1f - Mathf.Exp(-14f * dt));

        // Walk cycle: stride frequency grows with speed. 2 strides per cycle.
        float strideFreq = 4.6f + moveSpeed * 0.85f;
        if (grounded && moveSpeed > 0.15f)
            _walkPhase += dt * strideFreq * Mathf.PI * 2f * 0.5f;

        _idleTime += dt;
        float swing = Mathf.Sin(_walkPhase);
        float swingL = Mathf.Sin(_walkPhase + Mathf.PI);
        float speedAmt = _speedBlend * (1f - _crouchAmount * 0.55f);

        // ---- vertical bob + crouch drop + breathing ----------------------
        float bob = grounded ? Mathf.Abs(Mathf.Cos(_walkPhase)) * 0.045f * speedAmt : 0f;
        float breath = Mathf.Sin(_idleTime * 1.7f) * 0.006f * (1f - speedAmt);
        float airDrop = grounded ? 0f : 0.06f;
        // 0.95 puts the boot soles right on the ground when standing; the
        // crouch drop (0.44) keeps them planted with the bent-leg pose below.
        Hips.position = transform.position + Vector3.up * (0.95f - _crouchAmount * 0.44f + bob + breath - airDrop);

        // ---- torso --------------------------------------------------------
        float lean = speedAmt * 0.16f + _crouchAmount * 0.28f;              // radians forward
        float torsoTwist = swing * 0.07f * speedAmt * (1f - _aimBlend);
        Torso.localRotation = Quaternion.Euler(
            Mathf.Rad2Deg * (lean) * (1f - _aimBlend * 0.6f),
            Mathf.Rad2Deg * (torsoTwist),
            Mathf.Rad2Deg * (swing * 0.03f * speedAmt));

        // Head looks along aim when aiming; otherwise looks where moving.
        float headPitch = aiming ? aimPitchDeg * 0.75f : -Mathf.Rad2Deg * (lean) * 0.4f;
        HeadPivot.localRotation = Quaternion.Euler(headPitch, 0f, Mathf.Sin(_idleTime * 0.6f) * 1.2f * (1f - _aimBlend));

        // ---- legs ---------------------------------------------------------
        if (!grounded)
        {
            // Air pose: front leg tucked, back leg trailing.
            HipR.localRotation = Quaternion.Euler(-38f, 0f, 0f);
            KneeR.localRotation = Quaternion.Euler(55f, 0f, 0f);
            HipL.localRotation = Quaternion.Euler(22f, 0f, 0f);
            KneeL.localRotation = Quaternion.Euler(35f, 0f, 0f);
        }
        else if (_crouchAmount > 0.5f)
        {
            HipR.localRotation = Quaternion.Euler(-88f, 0f, 4f);
            KneeR.localRotation = Quaternion.Euler(105f, 0f, 0f);
            HipL.localRotation = Quaternion.Euler(-88f, 0f, -4f);
            KneeL.localRotation = Quaternion.Euler(105f, 0f, 0f);
        }
        else
        {
            float legSwingR = swing * 0.72f * speedAmt;
            float legSwingL = swingL * 0.72f * speedAmt;
            HipR.localRotation = Quaternion.Euler(Mathf.Rad2Deg * (legSwingR), 0f, 0f);
            HipL.localRotation = Quaternion.Euler(Mathf.Rad2Deg * (legSwingL), 0f, 0f);
            // Knees bend while the leg swings forward through the air.
            float kneeR = Mathf.Max(0f, -Mathf.Cos(_walkPhase)) * 0.95f * speedAmt;
            float kneeL = Mathf.Max(0f, Mathf.Cos(_walkPhase)) * 0.95f * speedAmt;
            KneeR.localRotation = Quaternion.Euler(Mathf.Rad2Deg * (kneeR) + 3f, 0f, 0f);
            KneeL.localRotation = Quaternion.Euler(Mathf.Rad2Deg * (kneeL) + 3f, 0f, 0f);
        }

        // ---- arms ---------------------------------------------------------
        // Resting swing (opposite to the legs).
        float armSwingR = swingL * 0.55f * speedAmt;
        float armSwingL = swing * 0.55f * speedAmt;
        if (!grounded && !aiming) { armSwingR = -0.5f; armSwingL = -0.35f; }

        // Aim pose: right arm straight at the camera pitch, left arm brought
        // up to support the pistol grip.
        // The PistolHolder adds a fixed +90 deg about X, so the shoulder must
        // rotate by (aimPitchDeg - 90) to net out to the camera pitch —
        // otherwise the pistol aims the opposite way from the crosshair.
        float reloadDip = reloading ? Mathf.Sin(Mathf.Clamp01(reload01) * Mathf.PI) : 0f;
        float aimShoulderX = aimPitchDeg - 90f + recoil01 * 7f + reloadDip * 38f;
        float aimElbowX = 6f + recoil01 * 10f - reloadDip * 18f;
        float supportShoulderX = -72f - aimPitchDeg * 0.85f + reloadDip * 30f;
        float supportElbowX = 52f - reloadDip * 25f;

        // Blend relaxed <-> aiming. Aiming wins completely at _aimBlend = 1.
        float shR = Mathf.Lerp(Mathf.Rad2Deg * (armSwingR), aimShoulderX, _aimBlend);
        float elR = Mathf.Lerp(6f, aimElbowX, _aimBlend) + (reloading ? reloadDip * 22f : 0f);
        ShoulderR.localRotation = Quaternion.Euler(shR, 0f, Mathf.Lerp(-4f, -2f, _aimBlend));
        ElbowR.localRotation = Quaternion.Euler(elR, 0f, 0f);

        float shL = Mathf.Lerp(Mathf.Rad2Deg * (armSwingL), supportShoulderX, _aimBlend);
        float elL = Mathf.Lerp(10f + speedAmt * 6f, supportElbowX, _aimBlend);
        ShoulderL.localRotation = Quaternion.Euler(shL, -18f * _aimBlend, Mathf.Lerp(5f, 10f, _aimBlend));
        ElbowL.localRotation = Quaternion.Euler(elL, -22f * _aimBlend, 0f);
    }

    // --------------------------------------------------------------- helpers
    private static Transform Joint(Transform parent, string name, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go.transform;
    }

    private static GameObject Part(Transform parent, string name, Vector3 localPos, PrimitiveType type, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = scale;
        if (mat != null)
        {
            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial = mat;
        }
        // Visual only: the CharacterController handles player collision, and
        // gunfire raycasts must not hit the player's own body parts.
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        go.layer = LayerMask.NameToLayer("Ignore Raycast");
        return go;
    }

    private static void Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
    {
        Part(parent, name, pos, PrimitiveType.Cube, size, mat);
    }

    private static void Sphere(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
    {
        Part(parent, name, pos, PrimitiveType.Sphere, size, mat);
    }

    private static void Cylinder(Transform parent, string name, Vector3 pos, float radius, float height, Material mat)
    {
        // Unity's primitive cylinder is 1m diameter x 2m tall, centred.
        Part(parent, name, pos, PrimitiveType.Cylinder, new Vector3(radius * 2f, height * 0.5f, radius * 2f), mat);
    }
}
