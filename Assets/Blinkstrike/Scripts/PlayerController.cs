using UnityEngine;
using UnityEngine.InputSystem;

namespace Blinkstrike
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        CharacterController controller;
        Camera view;
        float pitch, verticalSpeed, shotReady, dashReady, dashUntil;
        Vector3 dashDirection;
        public float DashRemaining => Mathf.Max(0, dashReady - Time.time);
        public void Initialize()
        {
            controller = GetComponent<CharacterController>();
            controller.height = 1.8f;
            controller.center = new Vector3(0, .9f, 0);
            controller.radius = .32f;
            view = new GameObject("Player camera").AddComponent<Camera>();
            view.transform.SetParent(transform, false);
            view.transform.localPosition = new Vector3(0, 1.6f, 0);
            view.nearClipPlane = .05f;
            view.fieldOfView = 85;
            view.gameObject.AddComponent<AudioListener>();
        }
        void Update()
        {
            var game = GameController.Instance;
            if (!game.IsPlaying || Keyboard.current == null || Mouse.current == null) return;
            var keyboard = Keyboard.current;
            Vector2 look = Mouse.current.delta.ReadValue() * game.Sensitivity * .08f;
            transform.Rotate(0, look.x, 0);
            pitch = Mathf.Clamp(pitch - look.y, -85, 85);
            view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            Vector2 axis = new Vector2((keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0), (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
            Vector3 direction = transform.TransformDirection(new Vector3(axis.x, 0, axis.y).normalized);
            if (controller.isGrounded && verticalSpeed < 0) verticalSpeed = -2;
            if (controller.isGrounded && keyboard.spaceKey.wasPressedThisFrame) verticalSpeed = 6;
            verticalSpeed -= 20 * Time.deltaTime;
            if (game.Level >= 1 && keyboard.leftShiftKey.wasPressedThisFrame && Time.time >= dashReady)
            {
                dashDirection = direction.sqrMagnitude > .1f ? direction : transform.forward;
                dashUntil = Time.time + .16f;
                dashReady = Time.time + 1.6f;
            }
            controller.Move(((Time.time < dashUntil ? dashDirection * 25 : direction * 7) + Vector3.up * verticalSpeed) * Time.deltaTime);
            if (transform.position.y < -8) game.Fail();
            if (Mouse.current.leftButton.wasPressedThisFrame && Time.time >= shotReady)
            {
                shotReady = Time.time + .18f;
                Vector3 end = view.transform.position + view.transform.forward * 100;
                if (Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit, 100, ~0, QueryTriggerInteraction.Ignore))
                {
                    end = hit.point;
                    var enemy = hit.collider.GetComponentInParent<EnemyController>();
                    if (enemy != null)
                    {
                        Vector3 destination = enemy.transform.position;
                        enemy.Kill();
                        if (game.Level >= 2 && Mouse.current.rightButton.isPressed && game.IsPlaying && !Physics.CheckCapsule(destination + Vector3.up * .4f, destination + Vector3.up * 1.4f, .33f, ~0, QueryTriggerInteraction.Ignore))
                        {
                            controller.enabled = false;
                            transform.position = destination + Vector3.up * .05f;
                            controller.enabled = true;
                            verticalSpeed = 0;
                        }
                    }
                }
                game.Tracer(view.transform.position + view.transform.right * .2f - view.transform.up * .15f, end, Color.cyan);
            }
        }
    }
}
