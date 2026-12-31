using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Third-person orbit camera attached to the Main Camera.
/// Mouse (or right stick) orbits around the player, wheel zooms, right
/// mouse aims over the shoulder and pulls the camera in close.
/// The camera lifts over the player's shoulder while aiming so the
/// crosshair sits beside the character, and a sphere-cast keeps the
/// camera out of walls and the ground.
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public ThirdPersonPlayer player;

    [Header("Orbit")]
    // Degrees per pixel of raw mouse movement (Mouse.current.delta is in pixels).
    public float mouseSensitivity = 0.35f;
    // Degrees per second at full right-stick deflection.
    public float stickSensitivity = 170f;
    public float minPitch = -35f;
    public float maxPitch = 70f;
    public float normalDistance = 6.2f;
    public float aimDistance = 2.6f;
    public float zoomSpeed = 2.2f;
    public float minDistance = 1.6f;
    public float maxDistance = 10f;

    public float YawDegrees { get; private set; }
    public float PitchDegrees { get; private set; }   // + = looking up
    public bool IsAiming { get; private set; }
    public bool IsLocked => Cursor.lockState == CursorLockMode.Locked;

    private float _zoomOffset;        // wheel zoom added to the base distance
    private float _recoilPitch;
    private Vector3 _currentPos;
    private bool _hasPosition;

    private void Awake()
    {
        YawDegrees = 180f; // behind a player who spawns facing -Z... set properly in SnapBehindPlayer
        PitchDegrees = 6f;
        _zoomOffset = 0f;
    }

    /// <summary>Points the camera behind the player. Call once after spawn.</summary>
    public void SnapBehindPlayer()
    {
        if (target == null) return;
        YawDegrees = target.eulerAngles.y;
        PitchDegrees = 6f; // near-level: camera stays above ground at normal distance
        _hasPosition = false;
        UpdateCamera(0f, true);
    }

    /// <summary>Small upward kick on each shot; decays back to zero.</summary>
    public void AddRecoil(float degrees)
    {
        _recoilPitch = Mathf.Clamp(_recoilPitch + degrees, 0f, 6f);
    }

    private void Update()
    {
        bool locked = IsLocked;

        // --- aim state -----------------------------------------------------
        bool aiming = false;
        if (locked)
        {
            if (Mouse.current != null && Mouse.current.rightButton.isPressed) aiming = true;
            Gamepad pad = Gamepad.current;
            if (pad != null && pad.leftTrigger.isPressed) aiming = true;
        }
        IsAiming = aiming;

        // --- look input ----------------------------------------------------
        if (locked)
        {
            Vector2 look = Vector2.zero;
            if (Mouse.current != null) look += Mouse.current.delta.ReadValue();

            float sens = mouseSensitivity * (aiming ? 0.55f : 1f);
            YawDegrees += look.x * sens;
            // Mouse up = positive Y delta = look up = positive pitch here.
            PitchDegrees += look.y * sens;

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.rightStick.ReadValue();
                float stickSpeed = stickSensitivity * (aiming ? 0.55f : 1f);
                YawDegrees += stick.x * stickSpeed * Time.deltaTime;
                PitchDegrees += stick.y * stickSpeed * Time.deltaTime;
            }
            PitchDegrees = Mathf.Clamp(PitchDegrees, minPitch, maxPitch);

            // --- wheel zoom -------------------------------------------------
            // Scroll magnitudes vary by device/OS (1 or 120 per notch), so step
            // by sign rather than raw magnitude. Up/forward = zoom in.
            float scroll = 0f;
            if (Mouse.current != null) scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
                _zoomOffset = Mathf.Clamp(_zoomOffset - Mathf.Sign(scroll) * 0.45f * zoomSpeed, -2.5f, 3.5f);
        }

        _recoilPitch = Mathf.Lerp(_recoilPitch, 0f, 1f - Mathf.Exp(-9f * Time.deltaTime));
    }

    private void LateUpdate()
    {
        UpdateCamera(Time.deltaTime, false);
    }

    private void UpdateCamera(float dt, bool snap)
    {
        if (target == null) return;

        float headHeight = 1.55f;
        if (player != null) headHeight = player.Crouching ? 1.25f : 1.55f;

        float baseDist = IsAiming ? aimDistance : normalDistance + _zoomOffset;
        if (IsAiming) baseDist = aimDistance + _zoomOffset * 0.3f;
        baseDist = Mathf.Clamp(baseDist, minDistance, maxDistance);

        float pitch = PitchDegrees + _recoilPitch;
        Quaternion orbit = Quaternion.Euler(-pitch, YawDegrees, 0f);

        // Shoulder offset while aiming: pivot sits right of the head so the
        // character rests left-of-centre and the crosshair is clear.
        Vector3 pivot = target.position + Vector3.up * headHeight;
        if (IsAiming)
        {
            Vector3 right = Quaternion.Euler(0f, YawDegrees, 0f) * Vector3.right;
            pivot += right * 0.85f;
        }

        Vector3 desired = pivot + orbit * (Vector3.back * baseDist);
        // Note: orbit * back places the camera behind the yaw direction,
        // pitched up/down by pitch (positive pitch = camera lower, looking up).

        // Keep the camera off the ground.
        if (desired.y < 0.35f) desired.y = 0.35f;

        // Sphere-cast from just outside the player capsule toward desired.
        Vector3 castOrigin = pivot + orbit * (Vector3.back * 0.55f);
        Vector3 castDir = (desired - castOrigin);
        float castLen = castDir.magnitude;
        float finalDist = castLen;
        if (castLen > 0.05f)
        {
            castDir /= castLen;
            int mask = ~(1 << LayerMask.NameToLayer("Ignore Raycast"));
            if (Physics.SphereCast(castOrigin, 0.28f, castDir, out RaycastHit hit, castLen, mask, QueryTriggerInteraction.Ignore))
            {
                finalDist = Mathf.Max(hit.distance - 0.08f, 0.15f);
            }
        }
        Vector3 finalPos = castOrigin + castDir * finalDist;
        if (finalPos.y < 0.25f) finalPos.y = 0.25f;

        if (snap || !_hasPosition)
        {
            _currentPos = finalPos;
            _hasPosition = true;
        }
        else
        {
            float responsiveness = IsAiming ? 28f : 18f;
            _currentPos = Vector3.Lerp(_currentPos, finalPos, 1f - Mathf.Exp(-responsiveness * dt));
        }

        transform.position = _currentPos;

        // Look at a point just past the pivot along the aim direction.
        Quaternion lookRot = Quaternion.Euler(-pitch, YawDegrees, 0f);
        Vector3 lookTarget = pivot + (lookRot * Vector3.forward) * 12f;
        transform.LookAt(lookTarget);
    }
}
