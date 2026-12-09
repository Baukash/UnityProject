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
        private float _dashTimeRemaining;
        private Vector3 _dashDirection;
        public int DashCharges { get; private set; }
        public int MaxDashCharges => _maxDashCharges;
        [Tooltip("Higher = snappier start/stop, no sliding.")]
        [SerializeField] private float _groundAcceleration = 70f;
        [SerializeField] private float _airAcceleration = 18f;

        [Header("Jump")]
        [SerializeField] private float _jumpHeight = 1.15f;
        [SerializeField] private float _gravity = -26f;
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
            if (hasFocus) LockCursor();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            RelockCursorOnClick();
            HandleLook(dt);
            HandleMovement(dt);
            RespawnIfOutOfBounds();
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
                Vector2 look = _input.Look * _mouseSensitivity;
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
            if (_dashTimeRemaining > 0)
            {
                float dashDt = Mathf.Min(dt, _dashTimeRemaining);
                _dashTimeRemaining -= dashDt;
                float distance = _dashSpeed * dashDt;
                // Short controller moves preserve collisions even during a slow frame.
                int steps = Mathf.Max(1, Mathf.CeilToInt(distance / .25f));
                Vector3 step = _dashDirection * (distance / steps);
                for (int i = 0; i < steps; i++)
                {
                    CollisionFlags dashFlags = _controller.Move(step);
                    bool blocked = (dashFlags & CollisionFlags.Sides) != 0 ||
                        (_dashDirection.y > 0 && (dashFlags & CollisionFlags.Above) != 0) ||
                        (_dashDirection.y < -0.05f && (dashFlags & CollisionFlags.Below) != 0);
                    if (blocked)
                    {
                        _dashTimeRemaining = 0;
                        break;
                    }
                }
                return;
            }
            Vector2 moveInput = ControlEnabled ? _input.Move : Vector2.zero;

            Vector3 wish = transform.right * moveInput.x + transform.forward * moveInput.y;
            if (wish.sqrMagnitude > 1f) wish.Normalize();


            Vector3 targetVelocity = wish * _walkSpeed;

            bool grounded = _controller.isGrounded;
            float acceleration = grounded ? _groundAcceleration : _airAcceleration;
            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, targetVelocity, acceleration * dt);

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

            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                _verticalVelocity = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
            }

            _verticalVelocity += _gravity * dt;

            Vector3 velocity = _horizontalVelocity + Vector3.up * _verticalVelocity;
            CollisionFlags flags = _controller.Move(velocity * dt);

            if ((flags & CollisionFlags.Above) != 0 && _verticalVelocity > 0f) _verticalVelocity = 0f;
        }

        public void TeleportTo(Vector3 position)
        {
            _dashTimeRemaining = 0;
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


