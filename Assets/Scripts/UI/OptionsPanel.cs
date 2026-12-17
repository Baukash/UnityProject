using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Blinkstrike
{
    [DefaultExecutionOrder(-60)]
    public sealed class OptionsPanel : MonoBehaviour
    {
        GameManager game;
        GameObject canvas, pause, settings;
        Text[] keys = new Text[12];
        Text look, sound, motion, resolution;
        int capture = -1, opened;
        public bool Visible => canvas != null && canvas.activeSelf;
        static readonly Color Ink = new Color(.08f,.13f,.28f);
        static readonly Color Accent = new Color(1,.32f,.32f);

        public void OpenPause(GameManager owner)
        {
            game = owner;
            Time.timeScale = 0;
            AudioListener.pause = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Show(false);
        }
        public void OpenSettings() => Show(true);

        void Show(bool edit)
        {
            if (canvas == null) Build();
            opened = Time.frameCount;
            canvas.SetActive(true);
            pause.SetActive(!edit);
            settings.SetActive(edit);
            capture = -1;
            EventSystem.current?.SetSelectedGameObject(null);
            Refresh();
        }
        void Back()
        {
            if (capture >= 0) { capture = -1; Refresh(); return; }
            SaveOptions();
            if (settings.activeSelf && game != null) { Show(false); return; }
            Controls.BlockThrough = Time.frameCount + 1;
            canvas.SetActive(false);
            if (game == null) return;
            Time.timeScale = 1;
            AudioListener.pause = false;
            PlayerController.LockCursor();
        }
        void Update()
        {
            if (!Visible || Time.frameCount == opened || Keyboard.current == null) return;
            if (Keyboard.current.escapeKey.wasPressedThisFrame) { Back(); return; }
            if (capture < 0) return;
            foreach (var button in Keyboard.current.allKeys)
            {
                if (!button.wasPressedThisFrame) continue;
                Key k = button.keyCode;
                if (k == Key.UpArrow || k == Key.DownArrow || k == Key.LeftArrow || k == Key.RightArrow) continue;
                Controls.Bind((Command)capture, k);
                capture = -1;
                Refresh();
                break;
            }
        }
        void OnApplicationFocus(bool focus)
        {
            if (focus && Visible) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }
        void OnApplicationQuit() => SaveOptions();
        static void SaveOptions()
        {
            // A Play Mode script reload can clear static input state before OnApplicationQuit.
            // Valid sensitivity starts at 0.1, even when sound and motion are disabled.
            if (Controls.Sensitivity <= 0f) return;
            StretchedDisplay.Save();
            Controls.Save();
        }
        void Refresh()
        {
            for (int i = 0; i < keys.Length; i++)
                keys[i].text = ((Command)i).ToString().ToUpperInvariant() + "     " +
                    (capture == i ? "[ PRESS KEY ]" : Controls.Label((Command)i));
            resolution.text = StretchedDisplay.Label;
            look.text = $"SENSITIVITY    {Controls.Sensitivity:0.0}x";
            sound.text = $"VOLUME    {Mathf.RoundToInt(Controls.Volume * 100)}%";
            motion.text = $"CAMERA MOTION    {Mathf.RoundToInt(Controls.Motion * 100)}%";
        }
        void Adjust(int index, float d)
        {
            Controls.Set(Mathf.Clamp(Controls.Sensitivity + (index == 0 ? d : 0), .1f, 3),
                Mathf.Clamp01(Controls.Volume + (index == 1 ? d : 0)),
                Mathf.Clamp01(Controls.Motion + (index == 2 ? d : 0)));
            Refresh();
        }
        void Build()
        {
            MainMenu.EnsureEventSystem();
            canvas = new GameObject("Options", typeof(Canvas), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            var c = canvas.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 100;
            var root = StretchedDisplay.Layout(canvas).gameObject;
            var shade = Box(root, "Shade", 0, 0, 0, 0);
            shade.gameObject.AddComponent<Image>().color = new Color(.015f,.025f,.07f,.96f);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            pause = Box(root,"Pause",0,0,1440,960).gameObject;
            settings = Box(root,"Settings",0,0,1440,960).gameObject;
            Label(pause,"PAUSED",0,270,64).color = Accent;
            Button(pause,"RESUME",0,110,550,Back);
            Button(pause,"SETTINGS",0,20,550,OpenSettings);
            Button(pause,"MAIN MENU",0,-70,550,()=> { SaveOptions(); game.BackToMenu(); });
            Button(pause,"QUIT GAME",0,-160,550,MainMenu.Quit);
            Label(settings,"SETTINGS",0,384,54).color = Accent;
            for (int i=0; i<3; i++)
            {
                int n=i;
                float x=(i-1)*454;
                var t=Label(settings,"",x,284,24);
                if(i==0) look=t; else if(i==1) sound=t; else motion=t;
                Button(settings,"-",x-85,216,150,()=>Adjust(n,-.1f));
                Button(settings,"+",x+85,216,150,()=>Adjust(n,.1f));
            }
            Label(settings,"Select an action, then press a key. Shared keys swap. Esc cancels. Arrows also move.",0,132,23);
            for(int i=0;i<keys.Length;i++)
            {
                int n=i;
                keys[i]=Button(settings,"", (i%3-1)*454, 55-82*(i/3), 434, ()=>{
                    capture=n; EventSystem.current?.SetSelectedGameObject(null); Refresh();
                });
            }
            resolution = Label(settings,"",0,-270,26);
            Button(settings,"<",-306,-270,108,()=>{ StretchedDisplay.Cycle(-1); Refresh(); });
            Button(settings,">",306,-270,108,()=>{ StretchedDisplay.Cycle(1); Refresh(); });
            Button(settings,"RESET DEFAULTS",-240,-367,430,()=>{capture=-1; Controls.Reset(); StretchedDisplay.ResetMode(); Refresh();});
            Button(settings,"SAVE & BACK",240,-367,430,()=>{capture=-1; Back();});
        }
        static RectTransform Box(GameObject parent,string name,float x,float y,float w,float h)
        {
            var rt=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rt.SetParent(parent.transform,false);
            rt.anchoredPosition=new Vector2(x,y);
            rt.sizeDelta=new Vector2(w,h);
            return rt;
        }
        static Text Label(GameObject parent,string value,float x,float y,int size)
        {
            var t=Box(parent,"Label",x,y,1400,76).gameObject.AddComponent<Text>();
            t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize=size;
            t.alignment=TextAnchor.MiddleCenter;
            t.raycastTarget=false;
            t.text=value;
            return t;
        }
        static Text Button(GameObject parent,string value,float x,float y,float width,UnityEngine.Events.UnityAction action)
        {
            var go=Box(parent,value,x,y,width,68).gameObject;
            var img=go.AddComponent<Image>();
            var button=go.AddComponent<Button>();
            button.targetGraphic=img;
            var colors=button.colors;
            colors.normalColor=colors.selectedColor=Ink;
            colors.highlightedColor=new Color(.16f,.27f,.55f);
            colors.pressedColor=Accent;
            button.colors=colors;
            button.navigation=new Navigation { mode=Navigation.Mode.None };
            button.onClick.AddListener(action);
            var label=Label(go,value,0,0,25);
            label.rectTransform.sizeDelta=new Vector2(width-10,68);
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=16;
            label.resizeTextMaxSize=25;
            return label;
        }
    }
}
