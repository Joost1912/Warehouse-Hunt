using UnityEngine;
using UnityEngine.UI;
using WarehouseHunt.Lighting;
using WarehouseHunt.Rendering;
using WarehouseHunt.World;

namespace WarehouseHunt.UI
{
    /// <summary>Minimal HUD: crosshair, area title when entering a zone, interaction hint, toasts, F3 stats.</summary>
    public class GameHUD : MonoBehaviour
    {
        public static GameHUD Instance { get; private set; }

        Canvas _canvas;
        Text _areaTitle, _areaSub, _hint, _toast, _stats;
        Image _crosshair;
        CanvasGroup _areaGroup, _toastGroup;
        float _areaTimer, _toastTimer;
        bool _showStats;
        float _fpsAccum; int _fpsFrames; float _fps;

        void Awake()
        {
            Instance = this;
            _canvas = UIFactory.CreateCanvas("HUD", 10, transform);
            var root = _canvas.transform;

            var ch = UIFactory.Rect("Crosshair", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-3, -3), new Vector2(3, 3));
            _crosshair = ch.gameObject.AddComponent<Image>();
            _crosshair.color = new Color(1, 1, 1, 0.75f);

            var area = UIFactory.Rect("Area", root, new Vector2(0, 0.72f), new Vector2(1, 0.9f), Vector2.zero, Vector2.zero);
            _areaGroup = area.gameObject.AddComponent<CanvasGroup>();
            _areaGroup.alpha = 0;
            _areaTitle = UIFactory.Text("Title", area, "", 54, TextAnchor.MiddleCenter, UIFactory.TextColor, FontStyle.Bold);
            ((RectTransform)_areaTitle.transform).anchorMin = new Vector2(0, 0.4f);
            _areaSub = UIFactory.Text("Sub", area, "", 24, TextAnchor.MiddleCenter, UIFactory.Accent);
            ((RectTransform)_areaSub.transform).anchorMax = new Vector2(1, 0.4f);
            AddShadow(_areaTitle); AddShadow(_areaSub);

            _hint = UIFactory.Text("Hint", root, "", 24, TextAnchor.MiddleCenter);
            var hrt = (RectTransform)_hint.transform;
            hrt.anchorMin = new Vector2(0, 0.38f); hrt.anchorMax = new Vector2(1, 0.45f);
            AddShadow(_hint);

            var toast = UIFactory.Rect("Toast", root, new Vector2(0, 0.08f), new Vector2(1, 0.14f), Vector2.zero, Vector2.zero);
            _toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0;
            _toast = UIFactory.Text("Text", toast, "", 24, TextAnchor.MiddleCenter, UIFactory.Accent);
            AddShadow(_toast);

            _stats = UIFactory.Text("Stats", root, "", 18, TextAnchor.UpperLeft, new Color(0.7f, 1f, 0.7f));
            var srt = (RectTransform)_stats.transform;
            srt.offsetMin = new Vector2(16, 0); srt.offsetMax = new Vector2(0, -12);
            _stats.enabled = false;

            var help = UIFactory.Text("Help", root, "WASD Laufen · Shift Sprinten · Leertaste Springen · Strg Ducken · F Taschenlampe · E Untersuchen · ESC Menü · F3 Statistik",
                16, TextAnchor.LowerCenter, new Color(1, 1, 1, 0.35f));
            ((RectTransform)help.transform).offsetMin = new Vector2(0, 10);
        }

        static void AddShadow(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, 0.8f);
            s.effectDistance = new Vector2(2, -2);
        }

        public void ShowArea(string title, string sub)
        {
            _areaTitle.text = title.ToUpperInvariant();
            _areaSub.text = sub ?? "";
            _areaTimer = 4.5f;
        }

        public void SetHint(string text)
        {
            _hint.text = string.IsNullOrEmpty(text) ? "" : "[E]  " + text;
            _crosshair.color = string.IsNullOrEmpty(text) ? new Color(1, 1, 1, 0.75f) : UIFactory.Accent;
        }

        public void Toast(string text)
        {
            _toast.text = text;
            _toastTimer = 3f;
        }

        public void ToggleStats()
        {
            _showStats = !_showStats;
            _stats.enabled = _showStats;
        }

        public void SetVisible(bool v) => _canvas.enabled = v;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _areaTimer -= dt;
            _areaGroup.alpha = Mathf.MoveTowards(_areaGroup.alpha, _areaTimer > 0 ? 1 : 0, dt * 1.5f);
            _toastTimer -= dt;
            _toastGroup.alpha = Mathf.MoveTowards(_toastGroup.alpha, _toastTimer > 0 ? 1 : 0, dt * 3f);

            _fpsAccum += dt; _fpsFrames++;
            if (_fpsAccum > 0.5f) { _fps = _fpsFrames / _fpsAccum; _fpsAccum = 0; _fpsFrames = 0; }
            if (_showStats)
            {
                var budget = FindAnyObjectByType<LightBudgetManager>();
                var p = Player.FirstPersonController.Instance;
                string pos = p ? p.transform.position.ToString("F0") : "-";
                var area = p ? p.CurrentArea : null;
                _stats.text = $"FPS {_fps:0}  ({1000f / Mathf.Max(1, _fps):0.0} ms)\n" +
                              $"Instanced draws {InstancedWorldRenderer.DrawCallsLastFrame}  ·  instances {InstancedWorldRenderer.InstancesLastFrame:N0}\n" +
                              $"Realtime lights {(budget ? budget.ActiveCount : 0)} / {IndustrialLamp.All.Count} lamps\n" +
                              $"Segments {StorageSegment.Active.Count}\n" +
                              $"Pos {pos}  ·  Bereich {(area ? area.displayName : "-")}";
            }
        }
    }
}
