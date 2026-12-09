using UnityEngine;
using UnityEngine.InputSystem;

namespace Blinkstrike
{
    /// <summary>Q teleports the player to where the last enemy died. The point moves with every kill.</summary>
    [RequireComponent(typeof(PlayerController))]
    public class TeleportAbility : MonoBehaviour
    {
        private InputAction _action;
        private PlayerController _player;
        private bool _hasPoint;
        private Vector3 _point;
        private GameObject _marker;
        private Material _mat;
        private GUIStyle _style;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _action = new InputAction("Teleport", InputActionType.Button, "<Keyboard>/q");
        }

        private void OnEnable() { _action.Enable(); }
        private void OnDisable() { _action.Disable(); }

        private void Start()
        {
            if (GameManager.Instance != null) GameManager.Instance.EnemyKilled += OnEnemyKilled;
            BuildMarker();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.EnemyKilled -= OnEnemyKilled;
            _action.Dispose();
            if (_marker != null) Destroy(_marker);
            if (_mat != null) Destroy(_mat);
        }

        private void OnEnemyKilled(Vector3 position)
        {
            _point = Snap(position);
            _hasPoint = true;
            _marker.transform.position = _point;
            _marker.SetActive(true);
        }

        private void Update()
        {
            if (!_action.WasPressedThisFrame()) return;
            if (!_hasPoint || !_player.ControlEnabled || !GameManager.IsPlaying) return;
            _player.TeleportTo(_point + Vector3.up * 0.05f);
        }

        // Find the floor under the death position (ignores enemies and the player)
        private Vector3 Snap(Vector3 p)
        {
            var hits = Physics.RaycastAll(p + Vector3.up * 1.5f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3 result = p;
            foreach (var h in hits)
            {
                if (h.collider.GetComponentInParent<Grunt>() != null) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.distance < best) { best = h.distance; result = h.point; }
            }
            return result;
        }

        private void BuildMarker()
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            Color c = new Color(0.1f, 0.9f, 1f);
            _mat = new Material(sh);
            _mat.color = c;
            if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", c);

            _marker = new GameObject("TeleportMarker");
            MakePart("Ring", new Vector3(0f, 0.03f, 0f), new Vector3(1.3f, 0.02f, 1.3f));
            MakePart("Beam", new Vector3(0f, 1.2f, 0f), new Vector3(0.08f, 1.2f, 0.08f));

            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(_marker.transform, false);
            lightGo.transform.localPosition = Vector3.up;
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.intensity = 3f;
            l.range = 6f;
            l.shadows = LightShadows.None;

            _marker.SetActive(false);
        }

        private void MakePart(string name, Vector3 localPos, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_marker.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = _mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void OnGUI()
        {
            if (!GameManager.IsPlaying) return;
            if (_style == null)
                _style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerRight, fontStyle = FontStyle.Bold };
            _style.fontSize = Mathf.RoundToInt(Screen.height * 0.028f);
            _style.normal.textColor = _hasPoint ? Color.cyan : new Color(1f, 1f, 1f, 0.45f);
            string text = _hasPoint ? "Q  TELEPORT  READY" : "Q  TELEPORT  -  kill an enemy to mark a point";
            GUI.Label(new Rect(0f, 0f, Screen.width - 30f, Screen.height - 110f), text, _style);
        }
    }
}