using UnityEngine;
using WarehouseHunt.Interaction;
using WarehouseHunt.UI;
using WarehouseHunt.World;

namespace WarehouseHunt.Player
{
    /// <summary>
    /// First person controller: WASD / mouse, sprint, jump, crouch, flashlight, interaction ray.
    /// CharacterController based (no rigidbody) for stable movement on ramps and stairs.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Referenzen")]
        public Camera playerCamera;
        public Light flashlight;

        [Header("Bewegung")]
        public float walkSpeed = 4.2f;
        public float sprintSpeed = 7.8f;
        public float crouchSpeed = 2.0f;
        public float acceleration = 14f;
        public float airControl = 0.35f;
        public float jumpHeight = 1.1f;
        public float gravity = -22f;
        public float standingHeight = 1.8f;
        public float crouchHeight = 1.1f;

        [Header("Kamera")]
        [Range(0.01f, 1f)] public float mouseSensitivity = 0.1f;
        public bool invertY;
        [Range(60, 110)] public float fieldOfView = 75f;
        public float sprintFovBoost = 6f;
        public bool headBob = true;
        public float bobAmplitude = 0.035f;
        public float bobFrequency = 1.9f;

        [Header("Interaktion")]
        public float interactDistance = 3f;
        public LayerMask interactMask = ~0;

        public static FirstPersonController Instance { get; private set; }
        public bool InputBlocked { get; set; }
        public Vector3 Velocity => _velocity;
        public bool IsSprinting { get; private set; }

        CharacterController _cc;
        PlayerInputActions _input;
        Vector3 _velocity;
        float _pitch, _yaw;
        float _bobPhase;
        float _camBaseY;
        bool _crouching;
        float _currentFov;
        WarehouseArea _currentArea;
        float _areaTimer;

        void Awake()
        {
            Instance = this;
            _cc = GetComponent<CharacterController>();
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
            _input = new PlayerInputActions();
            _yaw = transform.eulerAngles.y;
            _camBaseY = playerCamera ? playerCamera.transform.localPosition.y : 1.65f;
            _currentFov = fieldOfView;
            mouseSensitivity = PlayerPrefs.GetFloat("wh.sensitivity", mouseSensitivity);
            fieldOfView = PlayerPrefs.GetFloat("wh.fov", fieldOfView);
            invertY = PlayerPrefs.GetInt("wh.invertY", invertY ? 1 : 0) == 1;
            headBob = PlayerPrefs.GetInt("wh.headBob", headBob ? 1 : 0) == 1;
        }

        void OnEnable()
        {
            _input.Enable();
            _input.Pause.performed += OnPause;
            _input.Flashlight.performed += OnFlashlight;
            _input.DebugStats.performed += OnStats;
            _input.Interact.performed += OnInteract;
            SetCursorLocked(true);
        }

        void OnDisable()
        {
            _input.Pause.performed -= OnPause;
            _input.Flashlight.performed -= OnFlashlight;
            _input.DebugStats.performed -= OnStats;
            _input.Interact.performed -= OnInteract;
            _input.Disable();
        }

        void OnDestroy() => _input?.Dispose();

        void OnPause(UnityEngine.InputSystem.InputAction.CallbackContext _) => PauseMenu.Instance?.Toggle();
        void OnStats(UnityEngine.InputSystem.InputAction.CallbackContext _) => GameHUD.Instance?.ToggleStats();

        void OnFlashlight(UnityEngine.InputSystem.InputAction.CallbackContext _)
        {
            if (InputBlocked || flashlight == null) return;
            flashlight.enabled = !flashlight.enabled;
        }

        void OnInteract(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (InputBlocked) return;
            if (TryGetLookTarget(out var target, out _)) target.Interact(this);
        }

        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            Look();
            Move(dt);
            CameraEffects(dt);
            UpdateInteractionHint();
            TrackArea(dt);
        }

        void Look()
        {
            if (InputBlocked) return;
            Vector2 d = _input.Look.ReadValue<Vector2>() * mouseSensitivity;
            _yaw += d.x;
            _pitch += invertY ? d.y : -d.y;
            _pitch = Mathf.Clamp(_pitch, -88f, 88f);
            transform.rotation = Quaternion.Euler(0, _yaw, 0);
            if (playerCamera) playerCamera.transform.localRotation = Quaternion.Euler(_pitch, 0, 0);
        }

        void Move(float dt)
        {
            Vector2 mv = InputBlocked ? Vector2.zero : _input.Move.ReadValue<Vector2>();
            mv = Vector2.ClampMagnitude(mv, 1f);
            bool wantsCrouch = !InputBlocked && _input.Crouch.IsPressed();
            SetCrouch(wantsCrouch);
            IsSprinting = !InputBlocked && !_crouching && _input.Sprint.IsPressed() && mv.y > 0.1f;
            float speed = _crouching ? crouchSpeed : IsSprinting ? sprintSpeed : walkSpeed;

            Vector3 wish = (transform.right * mv.x + transform.forward * mv.y) * speed;
            Vector3 horiz = new Vector3(_velocity.x, 0, _velocity.z);
            float control = _cc.isGrounded ? 1f : airControl;
            horiz = Vector3.MoveTowards(horiz, wish, acceleration * control * dt * Mathf.Max(1f, speed * 0.25f));

            if (_cc.isGrounded)
            {
                if (_velocity.y < 0) _velocity.y = -2f;
                if (!InputBlocked && _input.Jump.WasPressedThisFrame() && !_crouching)
                    _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            _velocity.y += gravity * dt;
            _velocity = new Vector3(horiz.x, _velocity.y, horiz.z);
            var flags = _cc.Move(_velocity * dt);
            if ((flags & CollisionFlags.Above) != 0 && _velocity.y > 0) _velocity.y = 0;

            // safety net: never fall out of the world
            if (transform.position.y < -50f)
            {
                var root = FindAnyObjectByType<WarehouseRoot>();
                if (root && root.playerSpawn) Teleport(root.playerSpawn.position, root.playerSpawn.rotation);
            }
        }

        void SetCrouch(bool crouch)
        {
            if (crouch == _crouching) return;
            if (!crouch)
            {
                // only stand up if there is room
                if (Physics.SphereCast(transform.position + Vector3.up * crouchHeight * 0.5f, _cc.radius * 0.9f, Vector3.up,
                        out _, standingHeight - crouchHeight * 0.5f, ~(1 << WHLayers.Player), QueryTriggerInteraction.Ignore))
                    return;
            }
            _crouching = crouch;
            _cc.height = crouch ? crouchHeight : standingHeight;
            _cc.center = Vector3.up * _cc.height * 0.5f;
        }

        void CameraEffects(float dt)
        {
            if (!playerCamera) return;
            float targetY = (_crouching ? crouchHeight - 0.15f : _camBaseY);
            float speed = new Vector3(_velocity.x, 0, _velocity.z).magnitude;
            float bob = 0f;
            if (headBob && _cc.isGrounded && speed > 0.5f)
            {
                _bobPhase += dt * bobFrequency * (speed / walkSpeed) * Mathf.PI * 2f;
                bob = Mathf.Sin(_bobPhase) * bobAmplitude * Mathf.Clamp01(speed / walkSpeed);
            }
            var lp = playerCamera.transform.localPosition;
            lp.y = Mathf.Lerp(lp.y, targetY + bob, 1f - Mathf.Exp(-12f * dt));
            playerCamera.transform.localPosition = lp;
            float fovTarget = fieldOfView + (IsSprinting ? sprintFovBoost : 0f);
            _currentFov = Mathf.Lerp(_currentFov, fovTarget, 1f - Mathf.Exp(-6f * dt));
            playerCamera.fieldOfView = _currentFov;
        }

        public bool TryGetLookTarget(out IInteractable target, out RaycastHit hit)
        {
            target = null;
            hit = default;
            if (!playerCamera) return false;
            var ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (!Physics.Raycast(ray, out hit, interactDistance, interactMask, QueryTriggerInteraction.Collide)) return false;
            target = hit.collider.GetComponentInParent<IInteractable>();
            return target != null;
        }

        void UpdateInteractionHint()
        {
            var hud = GameHUD.Instance;
            if (hud == null) return;
            if (!InputBlocked && TryGetLookTarget(out var t, out _)) hud.SetHint(t.GetPrompt());
            else hud.SetHint(null);
        }

        void TrackArea(float dt)
        {
            _areaTimer -= dt;
            if (_areaTimer > 0) return;
            _areaTimer = 0.3f;
            var a = WarehouseArea.Find(transform.position + Vector3.up);
            if (a != _currentArea)
            {
                _currentArea = a;
                if (a != null) GameHUD.Instance?.ShowArea(a.displayName, a.description);
            }
        }

        public WarehouseArea CurrentArea => _currentArea;

        public void Teleport(Vector3 pos, Quaternion rot)
        {
            _cc.enabled = false;
            transform.position = pos;
            _yaw = rot.eulerAngles.y;
            transform.rotation = Quaternion.Euler(0, _yaw, 0);
            _velocity = Vector3.zero;
            _cc.enabled = true;
        }

        public void ApplySettings(float sensitivity, float fov, bool invert, bool bob)
        {
            mouseSensitivity = sensitivity;
            fieldOfView = fov;
            invertY = invert;
            headBob = bob;
            PlayerPrefs.SetFloat("wh.sensitivity", sensitivity);
            PlayerPrefs.SetFloat("wh.fov", fov);
            PlayerPrefs.SetInt("wh.invertY", invert ? 1 : 0);
            PlayerPrefs.SetInt("wh.headBob", bob ? 1 : 0);
        }
    }
}
