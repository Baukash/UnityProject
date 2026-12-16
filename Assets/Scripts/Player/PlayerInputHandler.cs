using UnityEngine;
using UnityEngine.InputSystem;

namespace Blinkstrike
{
    public enum Command { Forward, Back, Left, Right, Jump, Dash, Slide, Walk, Teleport, Restart, Next, Fire }

    public static class Controls
    {
        static readonly Key[] DefaultKeys = { Key.W, Key.S, Key.A, Key.D, Key.Space, Key.LeftShift,
            Key.LeftCtrl, Key.LeftAlt, Key.Q, Key.R, Key.N, Key.None };
        static readonly Key[] Keys = (Key[])DefaultKeys.Clone();
        public static float Sensitivity { get; private set; }
        public static float Motion { get; private set; }
        public static float Volume { get; private set; }
        public static int BlockThrough = -1;
        const string Prefix = "Blinkstrike.Options.";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Load()
        {
            BlockThrough = -1;
            for (int i = 0; i < Keys.Length; i++)
                Keys[i] = (Key)PlayerPrefs.GetInt(Prefix + (Command)i, (int)DefaultKeys[i]);
            Sensitivity = PlayerPrefs.GetFloat(Prefix + "Look", 1);
            Motion = PlayerPrefs.GetFloat(Prefix + "Motion", 1);
            AudioListener.volume = Volume = PlayerPrefs.GetFloat(Prefix + "Volume", 1);
            AudioListener.pause = false;
        }
        public static void Set(float look, float volume, float motion)
        {
            Sensitivity = look;
            AudioListener.volume = Volume = volume;
            Motion = motion;
        }
        public static void Save()
        {
            for (int i = 0; i < Keys.Length; i++) PlayerPrefs.SetInt(Prefix + (Command)i, (int)Keys[i]);
            PlayerPrefs.SetFloat(Prefix + "Look", Sensitivity);
            PlayerPrefs.SetFloat(Prefix + "Volume", Volume);
            PlayerPrefs.SetFloat(Prefix + "Motion", Motion);
            PlayerPrefs.Save();
        }
        public static void Reset()
        {
            DefaultKeys.CopyTo(Keys, 0);
            Set(1, 1, 1);
        }
        public static void Bind(Command action, Key key)
        {
            int other = System.Array.IndexOf(Keys, key);
            if (other >= 0) Keys[other] = Keys[(int)action];
            Keys[(int)action] = key;
        }
        public static string Label(Command action)
        {
            Key key = Keys[(int)action];
            return key == Key.None ? "LMB" : key.ToString().ToUpperInvariant();
        }
        public static bool Down(Command action, bool pressed = false)
        {
            if (Time.frameCount <= BlockThrough) return false;
            Key key = Keys[(int)action];
            if (key == Key.None)
                return Mouse.current != null && (pressed ? Mouse.current.leftButton.wasPressedThisFrame : Mouse.current.leftButton.isPressed);
            var keyboard = Keyboard.current;
            if (keyboard == null) return false;
            var button = keyboard[key];
            return pressed ? button.wasPressedThisFrame : button.isPressed;
        }
    }

    public class PlayerInputHandler : MonoBehaviour
    {
        public Vector2 Move
        {
            get
            {
                var k = Keyboard.current;
                if (k == null) return Vector2.zero;
                Vector2 axis = new Vector2((Controls.Down(Command.Right) ? 1 : 0) - (Controls.Down(Command.Left) ? 1 : 0),
                    (Controls.Down(Command.Forward) ? 1 : 0) - (Controls.Down(Command.Back) ? 1 : 0));
                if (axis == Vector2.zero)
                    axis = new Vector2((k.rightArrowKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed ? 1 : 0),
                        (k.upArrowKey.isPressed ? 1 : 0) - (k.downArrowKey.isPressed ? 1 : 0));
                return axis.normalized;
            }
        }
        public Vector2 Look => Mouse.current == null || Time.frameCount <= Controls.BlockThrough ? Vector2.zero : Mouse.current.delta.ReadValue();
        public bool JumpPressed => Controls.Down(Command.Jump, true);
        public bool DashPressed => Controls.Down(Command.Dash, true);
        public bool FireHeld => Controls.Down(Command.Fire);
    }
}
