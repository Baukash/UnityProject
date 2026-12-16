using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Blinkstrike
{
    [RequireComponent(typeof(CharacterController), typeof(PlayerInputHandler), typeof(Health))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Look")]
        [Tooltip("Degrees of rotation per mouse pixel. A settings menu can change this later.")]
        [SerializeField, Range(0.02f, 1f)] private float _mouseSensitivity = 0.12f;
        [SerializeField] private float _maxPitch = 88f;
        [SerializeField] private float _recoilRecovery = 14f;

        [Header("Movement")]
        [SerializeField] private float _walkSpeed = 8.5f;
        [Header("Dash")]
        [SerializeField, Min(1)] private int _maxDashCharges = 3;
        [SerializeField, Min(1f)] private float _dashSpeed = 28f;
        [SerializeField, Min(0.01f)] private float _dashDuration = 0.22f;
        [SerializeField, Min(1f)] private float _dashJumpMultiplier = 1.5f;
        [SerializeField, Range(0f, 1f)] private float _dashExitFraction = .6f;
        private float _dashTimeRemaining;
        private Vector3 _dashDirection;
        public int DashCharges { get; private set; }
        public int MaxDashCharges => _maxDashCharges;
        [Header("Momentum")]
        [SerializeField, Min(1f)] private float _coastDeceleration = 50f;
        [SerializeField] private float _groundAcceleration = 70f;
        [SerializeField] private float _airAcceleration = 18f;

        [Header("Jump")]
        [SerializeField] private float _jumpHeight = 1.35f;
        [SerializeField] private float _gravity = -33f;
        [Tooltip("Jump still works this long after leaving a ledge.")]
        [SerializeField] private float _coyoteTime = 0.1f;
        [Tooltip("A jump pressed slightly before landing is remembered.")]
        [SerializeField] private float _jumpBuffer = 0.12f;

        [Header("Safety")]
        [SerializeField] private float _killY = -10f;
        [SerializeField] private float _maxDistanceFromOrigin = 45f;

        private CharacterController _controller;
        private PlayerInputHandler _input;
        private Transform _cameraPivot;
        private Vector3 _pivotRestLocalPosition;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;

        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _pitch;
        private float _recoil;
        private float _deathRoll;
        private Camera view;
        private float landingTime, landingStrength, blinkTime;
        private float baseFov, slide, slideReady, bobPhase, lean, rush, drop;
        private Vector3 slideHeading;
        private AudioSource movementSound;

        public bool ControlEnabled { get; private set; } = true;
        public Health Health { get; private set; }
        public bool IsDead => Health.IsDead;
        public Transform CameraTransform => _cameraPivot;
        public Vector3 HeadPosition => _cameraPivot.position;

        public float MouseSensitivity
        {
            get => _mouseSensitivity;
            set => _mouseSensitivity = Mathf.Max(0.001f, value);
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<PlayerInputHandler>();
            Health = GetComponent<Health>();
            DashCharges = _maxDashCharges;

            Camera cam = GetComponentInChildren<Camera>();
            if (cam == null)
            {
                Debug.LogError("PlayerController needs a child Camera.", this);
                enabled = false;
                return;
            }

            view = cam;
            baseFov = cam.fieldOfView;
            StretchedDisplay.Attach(cam);
            movementSound = gameObject.AddComponent<AudioSource>();
            movementSound.playOnAwake = false;
            _cameraPivot = cam.transform;
            _pivotRestLocalPosition = _cameraPivot.localPosition;
            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;

            Health.Died += OnDied;
        }

        private void Start()
        {
            LockCursor();
        }

        private void OnDestroy()
        {
            if (Health != null) Health.Died -= OnDied;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && !GameManager.Paused) LockCursor();
        }

        private void Update()
        {
            if (GameManager.Paused) return;
            float dt = Time.deltaTime;
            RelockCursorOnClick();
            HandleLook(dt);
            HandleMovement(dt);
            RespawnIfOutOfBounds();
            if (ControlEnabled && !IsDead) MotionFeedback(dt);
        }

        public void SetControl(bool enabledControl)
        {
            ControlEnabled = enabledControl;
            if (!enabledControl) _dashTimeRemaining = 0;
        }

        public void AddRecoil(float degrees)
        {
            _recoil -= degrees;
        }

        public static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void RelockCursorOnClick()
        {
            if (Cursor.lockState != CursorLockMode.Locked &&
                Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                LockCursor();
            }
        }

        private void HandleLook(float dt)
        {
            if (ControlEnabled)
            {
                Vector2 look = _input.Look * _mouseSensitivity * Controls.Sensitivity;
                transform.Rotate(0f, look.x, 0f, Space.Self);
                _pitch = Mathf.Clamp(_pitch - look.y, -_maxPitch, _maxPitch);
            }

            _recoil = Mathf.Lerp(_recoil, 0f, _recoilRecovery * dt);
            _cameraPivot.localRotation = Quaternion.Euler(_pitch + _recoil, 0f, _deathRoll);
        }

        private void HandleMovement(float dt)
        {
            if (!ControlEnabled || IsDead || !GameManager.IsPlaying)
                _dashTimeRemaining = 0;
            else if (_input.DashPressed && DashCharges > 0 && _dashTimeRemaining <= 0 && dt > 0)
            {
                DashCharges--;
                slide = 0;
                movementSound.PlayOneShot(ProceduralSfx.Wind);
                rush = 1;
                // Capture one of eight horizontal directions when Shift is pressed.
                Vector2 dashInput = _input.Move;
                if (dashInput.sqrMagnitude < 0.01f) dashInput = Vector2.up;
                float dashAngle = Mathf.Atan2(dashInput.x, dashInput.y) * Mathf.Rad2Deg;
                dashAngle = Mathf.Round(dashAngle / 45f) * 45f;
                _dashDirection = Quaternion.Euler(0f, transform.eulerAngles.y + dashAngle, 0f) * Vector3.forward;
                _dashTimeRemaining = _dashDuration;
                _horizontalVelocity = Vector3.zero;
                _verticalVelocity = 0;
                _jumpBufferTimer = 0;
                _coyoteTimer = 0;
            }
            // A jump cancels the active dash, including on its first frame.
            bool dashJump = _dashTimeRemaining > 0 && _input.JumpPressed;
            if (dashJump)
            {
                _dashTimeRemaining = 0;
                _horizontalVelocity = _dashDirection * (_walkSpeed * _dashJumpMultiplier);
                rush = 1f;
            }
            if (_dashTimeRemaining > 0)
            {
                float dashDt = Mathf.Min(dt, _dashTimeRemaining);
                _dashTimeRemaining -= dashDt;
                float distance = _dashSpeed * dashDt;
                // Short controller moves preserve collisions even during a slow frame.
                int steps = Mathf.Max(1, Mathf.CeilToInt(distance / .25f));
                Vector3 step = _dashDirection * (distance / steps);
                bool blockedDash = false;
                for (int i = 0; i < steps; i++)
                {
                    CollisionFlags dashFlags = _controller.Move(step);
                    bool blocked = (dashFlags & CollisionFlags.Sides) != 0 ||
                        (_dashDirection.y > 0 && (dashFlags & CollisionFlags.Above) != 0) ||
                        (_dashDirection.y < -0.05f && (dashFlags & CollisionFlags.Below) != 0);
                    if (blocked)
                    {
                        blockedDash = true;
                        _dashTimeRemaining = 0;
                        break;
                    }
                }
                if (_dashTimeRemaining <= 0 && !blockedDash)
                    _horizontalVelocity = _dashDirection * Mathf.Min(_dashSpeed * _dashExitFraction, _walkSpeed * _dashJumpMultiplier);
                return;
            }
            Vector2 moveInput = ControlEnabled ? _input.Move : Vector2.zero;

            Vector3 wish = transform.right * moveInput.x + transform.forward * moveInput.y;
            if (wish.sqrMagnitude > 1f) wish.Normalize();


            bool slow = Controls.Down(Command.Walk);
            Vector3 targetVelocity = wish * _walkSpeed * (slow ? .38f : 1f);

            bool grounded = _controller.isGrounded;
            if (grounded && ControlEnabled && !_input.JumpPressed && !slow && wish.sqrMagnitude > .1f &&
                Controls.Down(Command.Slide, true) && Time.time >= slideReady)
            {
                slide = .62f;
                slideReady = Time.time + 1.05f;
                slideHeading = wish.normalized;
                movementSound.PlayOneShot(ProceduralSfx.Skid);
            }
            if (!ControlEnabled || slow || _input.JumpPressed || !grounded) slide = 0;
            if (slide > 0)
            {
                slide = Mathf.Max(0, slide - dt);
                if (wish.sqrMagnitude > .1f)
                    slideHeading = Vector3.RotateTowards(slideHeading, wish.normalized, dt * 1.9f, 0);
                _horizontalVelocity = slideHeading * Mathf.Lerp(_walkSpeed * .65f, _walkSpeed * 1.48f, slide / .62f);
            }

            if (grounded)
            {
                _coyoteTimer = _coyoteTime;
                if (_verticalVelocity < 0f) _verticalVelocity = -2f; // keeps the controller glued to the ground
            }
            else
            {
                _coyoteTimer -= dt;
            }

            if (ControlEnabled && _input.JumpPressed) _jumpBufferTimer = _jumpBuffer;
            else _jumpBufferTimer -= dt;

            bool jumping = dashJump || (_jumpBufferTimer > 0f && _coyoteTimer > 0f);
            if (jumping)
            {
                slide = 0;
                _verticalVelocity = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
            }

            if (slide <= 0 && !dashJump)
            {
                if ((grounded && !jumping) || slow || !ControlEnabled)
                {
                    float rate = slow ? _groundAcceleration * 1.6f :
                        wish.sqrMagnitude > .01f ? _groundAcceleration : _coastDeceleration;
                    _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, targetVelocity, rate * dt);
                }
                else if (wish.sqrMagnitude > .01f)
                {
                    // Keep takeoff speed when steering forward. Opposite input can brake.
                    float speed = Mathf.Max(_walkSpeed, _horizontalVelocity.magnitude);
                    _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, wish * speed, _airAcceleration * dt);
                }
            }

            float gravity = _gravity * (_verticalVelocity < 0 ? 1.38f : 1f);
            float averageY = _verticalVelocity + gravity * dt * .5f;
            _verticalVelocity += gravity * dt;

            Vector3 velocity = _horizontalVelocity + Vector3.up * averageY;
            CollisionFlags flags = _controller.Move(velocity * dt);

            if (!grounded && (flags & CollisionFlags.Below) != 0 && _verticalVelocity < -6f)
            {
                landingTime = .24f;
                landingStrength = Mathf.Clamp01(-_verticalVelocity / 11f);
                movementSound.PlayOneShot(ProceduralSfx.Landing, landingStrength * .72f);
            }
            if ((flags & CollisionFlags.Sides) != 0 && slide > 0) { slide = 0; _horizontalVelocity = Vector3.zero; }
            if ((flags & CollisionFlags.Above) != 0 && _verticalVelocity > 0f) _verticalVelocity = 0f;
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            // Remove only the part of momentum pushing into a wall.
            if (Mathf.Abs(hit.normal.y) > .2f) return;
            Vector3 normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
            float inward = Vector3.Dot(_horizontalVelocity, normal);
            if (inward < 0) _horizontalVelocity -= normal * inward;
        }

        private void MotionFeedback(float dt)
        {
            float strength = Controls.Motion;
            bool sliding = slide > 0;
            Vector3 planar = Vector3.ProjectOnPlane(_controller.velocity, Vector3.up);
            float pace = _controller.isGrounded && !sliding ? Mathf.Clamp01(planar.magnitude / _walkSpeed) : 0;
            landingTime = Mathf.Max(0, landingTime - dt);
            blinkTime = Mathf.Max(0, blinkTime - dt);
            float impact = Mathf.Sin(Mathf.PI * landingTime / .24f) * landingStrength * .13f;
            bobPhase += dt * 15 * pace;
            rush = Mathf.MoveTowards(rush, 0, dt * 2.8f);
            float smooth = 1 - Mathf.Exp(-17 * dt);
            drop = Mathf.Lerp(drop, sliding ? .52f : 0, smooth);
            lean = Mathf.Lerp(lean, sliding ? -3.5f : -Vector3.Dot(transform.right, _dashDirection) * 4 * rush, smooth);
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, baseFov + strength * (blinkTime * 68 + rush * 14 + (sliding ? 7 : 0)), smooth);
            _cameraPivot.localPosition = _pivotRestLocalPosition + Vector3.up * ((Mathf.Sin(bobPhase) * pace * .058f - impact) * strength - drop);
            _cameraPivot.localRotation *= Quaternion.Euler(0, 0, (lean + Mathf.Sin(bobPhase * .5f) * pace * .82f) * strength);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || GameManager.Paused || !ControlEnabled) return;
            if (blinkTime > 0)
            {
                Color previous = GUI.color;
                GUI.color = new Color(.12f, .88f, 1f, blinkTime * 1.15f * Controls.Motion);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = previous;
            }
            float amount = Mathf.Max(Mathf.Max(rush, slide * .85f), blinkTime * 4) * Controls.Motion;
            if (amount < .01f) return;
            Matrix4x4 old = GUI.matrix;
            Color tint = GUI.color;
            Vector2 center = new Vector2(Screen.width, Screen.height) * .5f;
            for (int i = 0; i < 32; i++)
            {
                float a = i * 2.39996f;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float edge = 1 / Mathf.Max(Mathf.Abs(d.x)/center.x, Mathf.Abs(d.y)/center.y);
                float t = Mathf.Repeat(Time.time * 3.7f + i * .618f, 1);
                GUI.color = new Color(.68f,.9f,1,amount * .48f * Mathf.Sin(t * Mathf.PI));
                GUIUtility.RotateAroundPivot(a * Mathf.Rad2Deg, center);
                GUI.DrawTexture(new Rect(center.x + edge * (.59f + .41f*t),center.y,edge * (.07f + .12f*t),Mathf.Max(1, Screen.height/650f)),Texture2D.whiteTexture);
                GUI.matrix = old;
            }
            GUI.color = tint;
        }

        public void TeleportTo(Vector3 position)
        {
            blinkTime = .24f;
            landingTime = 0;
            movementSound.PlayOneShot(ProceduralSfx.Blink);
            _dashTimeRemaining = 0;
            slide = 0;
            _controller.enabled = false;
            transform.position = position;
            _controller.enabled = true;
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
        }

        private void RespawnIfOutOfBounds()
        {
            Vector3 p = transform.position;
            bool outside = p.y < _killY || p.sqrMagnitude > _maxDistanceFromOrigin * _maxDistanceFromOrigin;
            if (!outside) return;

            _dashTimeRemaining = 0;
            slide = 0;
            _controller.enabled = false;
            transform.SetPositionAndRotation(_spawnPosition, _spawnRotation);
            _controller.enabled = true;
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
        }

        private void OnDied(Health health)
        {
            ControlEnabled = false;
            _dashTimeRemaining = 0;
            ProceduralSfx.Play(ProceduralSfx.PlayerDeath, HeadPosition, 0.8f);
            StartCoroutine(DeathCamera());
        }

        private IEnumerator DeathCamera()
        {
            Vector3 start = _pivotRestLocalPosition;
            Vector3 end = start + Vector3.down * 1.0f;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.5f;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                _deathRoll = Mathf.Lerp(0f, 70f, k);
                _cameraPivot.localPosition = Vector3.Lerp(start, end, k);
                yield return null;
            }
        }
    }
}
