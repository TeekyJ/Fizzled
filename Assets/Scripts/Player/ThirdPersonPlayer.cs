using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Third-person player controller built on Unity's CharacterController.
/// WASD moves relative to the camera, Shift sprints, Space jumps,
/// Ctrl/C crouches, right mouse aims (character turns with the camera),
/// left mouse fires the pistol, R reloads. The procedural character in
/// <see cref="ProceduralCharacter"/> is animated from the same state.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class ThirdPersonPlayer : MonoBehaviour
{
    [Header("References (auto-wired by the bootstrap if empty)")]
    public ProceduralCharacter character;
    public Pistol pistol;
    public ThirdPersonCamera playerCamera;

    [Header("Movement")]
    public float walkSpeed = 4.2f;
    public float sprintSpeed = 7.2f;
    public float aimSpeed = 2.6f;
    public float crouchSpeed = 2.0f;
    public float jumpHeight = 1.35f;
    public float gravity = -22f;
    public float turnSmoothTime = 0.12f;
    public float groundedStickForce = -2.5f;

    [Header("World bounds")]
    [Tooltip("Square playable half-extent; the hedge line sits just beyond this.")]
    public float worldRadius = 41f;

    public bool IsAiming { get; private set; }
    public bool Crouching { get; private set; }
    public bool Grounded { get; private set; }
    public float CurrentSpeed { get; private set; }

    private CharacterController _controller;
    private float _verticalVelocity;
    private float _turnVelocity;
    private float _currentYaw;
    private bool _wiredEvents;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _controller.radius = 0.34f;
        _controller.height = 1.75f;
        _controller.center = Vector3.up * 0.9f;
        _controller.stepOffset = 0.45f;
        _controller.slopeLimit = 55f;
        _currentYaw = transform.eulerAngles.y;

        if (character == null) character = GetComponent<ProceduralCharacter>();
        if (pistol == null) pistol = GetComponent<Pistol>();
        if (character != null && pistol != null && pistol.enabled) { /* wired below */ }
        WirePistolEvents();
    }

    private void Start()
    {
        WirePistolEvents();
        if (playerCamera != null && playerCamera.target == null)
            playerCamera.target = transform;
    }

    private void WirePistolEvents()
    {
        if (_wiredEvents || pistol == null) return;
        pistol.OnFired += HandlePistolFired;
        _wiredEvents = true;
    }

    private void OnDestroy()
    {
        if (_wiredEvents && pistol != null) pistol.OnFired -= HandlePistolFired;
    }

    private void HandlePistolFired()
    {
        if (playerCamera != null) playerCamera.AddRecoil(IsAiming ? 0.9f : 1.6f);
    }

    private void Update()
    {
        if (_controller == null) _controller = GetComponent<CharacterController>();
        WirePistolEvents();

        bool locked = Cursor.lockState == CursorLockMode.Locked;

        // --- gather input --------------------------------------------------
        Vector2 moveInput = Vector2.zero;
        bool sprintHeld = false;
        bool jumpPressed = false;
        bool crouchHeld = false;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveInput.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveInput.y -= 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveInput.x -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveInput.x += 1f;
            sprintHeld = Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed;
            jumpPressed = Keyboard.current.spaceKey.wasPressedThisFrame;
            crouchHeld = Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed
                         || Keyboard.current.cKey.isPressed;
        }

        Gamepad pad = Gamepad.current;
        if (pad != null)
        {
            Vector2 stick = pad.leftStick.ReadValue();
            if (stick.sqrMagnitude > 0.01f) moveInput = stick;
            sprintHeld = sprintHeld || pad.leftStickButton.isPressed;
            jumpPressed = jumpPressed || pad.buttonSouth.wasPressedThisFrame;
            crouchHeld = crouchHeld || pad.buttonEast.isPressed;
        }

        if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();

        // --- aim state -----------------------------------------------------
        bool aiming = false;
        if (locked)
        {
            if (Mouse.current != null && Mouse.current.rightButton.isPressed) aiming = true;
            if (pad != null && pad.leftTrigger.isPressed) aiming = true;
        }
        IsAiming = aiming;
        Crouching = crouchHeld && _controller.isGrounded;

        // --- speed selection ----------------------------------------------
        float speed = walkSpeed;
        if (Crouching) speed = crouchSpeed;
        else if (aiming) speed = aimSpeed;
        else if (sprintHeld && moveInput.sqrMagnitude > 0.05f) speed = sprintSpeed;

        // --- move direction relative to camera yaw -------------------------
        float camYaw = playerCamera != null ? playerCamera.YawDegrees : transform.eulerAngles.y;
        Quaternion yawQuat = Quaternion.Euler(0f, camYaw, 0f);
        Vector3 moveDir = yawQuat * new Vector3(moveInput.x, 0f, moveInput.y);
        if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

        // --- facing ---------------------------------------------------------
        float targetYaw = _currentYaw;
        if (aiming)
        {
            targetYaw = camYaw;
        }
        else if (moveDir.sqrMagnitude > 0.001f)
        {
            targetYaw = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;
        }
        _currentYaw = Mathf.SmoothDampAngle(_currentYaw, targetYaw, ref _turnVelocity,
                                            aiming ? 0.05f : turnSmoothTime);
        transform.rotation = Quaternion.Euler(0f, _currentYaw, 0f);

        // --- gravity / jump -------------------------------------------------
        Grounded = _controller.isGrounded;
        if (Grounded)
        {
            if (_verticalVelocity < groundedStickForce) _verticalVelocity = groundedStickForce;
            if (jumpPressed && !Crouching)
                _verticalVelocity = Mathf.Sqrt(Mathf.Abs(gravity) * 2f * jumpHeight);
        }
        // Jump only registers on fresh press while grounded; holding is harmless
        // because the velocity is reset by groundedStickForce on landing frames.
        if (!Grounded || _verticalVelocity > groundedStickForce + 0.01f)
            _verticalVelocity += gravity * Time.deltaTime;
        if (_verticalVelocity < -35f) _verticalVelocity = -35f;

        Vector3 velocity = moveDir * (speed * Mathf.Clamp01(moveInput.magnitude));
        velocity.y = _verticalVelocity;

        _controller.Move(velocity * Time.deltaTime);

        // World boundary: square clamp matching the hedge line at +-42, so
        // the corners of the map are reachable and the boundary is the hedge
        // (plus the closed gates where the roads meet it), never invisible.
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, -worldRadius, worldRadius);
        pos.z = Mathf.Clamp(pos.z, -worldRadius, worldRadius);
        transform.position = pos;

        CurrentSpeed = new Vector3(_controller.velocity.x, 0f, _controller.velocity.z).magnitude;

        // --- drive character animation + pistol state -----------------------
        if (character != null)
        {
            float pitch = playerCamera != null ? playerCamera.PitchDegrees : 0f;
            character.Animate(
                moveSpeed: CurrentSpeed,
                grounded: _controller.isGrounded,
                aiming: aiming,
                aimPitchDeg: pitch,
                crouching: Crouching,
                reloading: pistol != null && pistol.IsReloading,
                reload01: pistol != null ? pistol.Reload01 : 0f,
                recoil01: pistol != null ? pistol.Recoil01 : 0f,
                dt: Time.deltaTime);
        }

        if (pistol != null)
        {
            pistol.IsAiming = aiming;
            pistol.MoveSpread01 = Mathf.Clamp01(CurrentSpeed / sprintSpeed)
                                   * (aiming ? 0.35f : 1f);
        }

        // Click to capture the mouse (first click after pressing Play).
        if (!locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        if (locked && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
