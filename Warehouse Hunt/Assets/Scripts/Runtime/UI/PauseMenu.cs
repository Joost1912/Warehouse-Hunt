using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WarehouseHunt.Player;

namespace WarehouseHunt.UI
{
    /// <summary>ESC menu: resume, settings (sensitivity, FOV, invert, head bob), restart, quit.</summary>
    public class PauseMenu : MonoBehaviour
    {
        public static PauseMenu Instance { get; private set; }
        public bool IsOpen { get; private set; }

        Canvas _canvas;
        GameObject _main, _settings;

        void Awake()
        {
            Instance = this;
            UIFactory.EnsureEventSystem();
            _canvas = UIFactory.CreateCanvas("PauseMenu", 50, transform);
            var root = _canvas.transform;
            var dim = UIFactory.Image("Dim", root, new Color(0, 0, 0, 0.55f));

            var panel = UIFactory.Rect("Panel", root, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(640, 0));
            panel.gameObject.AddComponent<Image>().color = UIFactory.Panel;
            var stripe = UIFactory.Image("Stripe", panel, UIFactory.Accent);
            ((RectTransform)stripe.transform).anchorMin = new Vector2(1, 0);
            ((RectTransform)stripe.transform).offsetMin = new Vector2(-6, 0);

            var title = UIFactory.Text("Title", panel, "WAREHOUSE HUNT", 54, TextAnchor.UpperLeft, UIFactory.TextColor, FontStyle.Bold);
            ((RectTransform)title.transform).offsetMin = new Vector2(70, 0);
            ((RectTransform)title.transform).offsetMax = new Vector2(0, -120);
            var sub = UIFactory.Text("Sub", panel, "PAUSE", 24, TextAnchor.UpperLeft, UIFactory.Accent, FontStyle.Bold);
            ((RectTransform)sub.transform).offsetMin = new Vector2(72, 0);
            ((RectTransform)sub.transform).offsetMax = new Vector2(0, -190);

            _main = BuildList(panel, "Main");
            UIFactory.Button("Fortsetzen", _main.transform, new Vector2(480, 64), Close);
            UIFactory.Button("Einstellungen", _main.transform, new Vector2(480, 64), () => ShowSettings(true));
            UIFactory.Button("Zum Start teleportieren", _main.transform, new Vector2(480, 64), Respawn);
            UIFactory.Button("Szene neu laden", _main.transform, new Vector2(480, 64), () =>
            {
                Time.timeScale = 1;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0 ? SceneManager.GetActiveScene().buildIndex : 0);
            });
            UIFactory.Button("Beenden", _main.transform, new Vector2(480, 64), Quit);

            _settings = BuildList(panel, "Settings");
            var p = FirstPersonController.Instance;
            float sens = p ? p.mouseSensitivity : 0.1f, fov = p ? p.fieldOfView : 75f;
            bool inv = p && p.invertY, bob = !p || p.headBob;
            UIFactory.Slider("Maus-Empfindlichkeit", _settings.transform, 0.02f, 0.5f, sens, v => Apply(s: v));
            UIFactory.Slider("Sichtfeld (FOV)", _settings.transform, 60, 105, fov, v => Apply(f: v), "0");
            UIFactory.Toggle("Y-Achse invertieren", _settings.transform, inv, v => Apply(i: v ? 1 : 0));
            UIFactory.Toggle("Kopfbewegung", _settings.transform, bob, v => Apply(b: v ? 1 : 0));
            UIFactory.Slider("Helligkeit", _settings.transform, -1f, 1.5f, PlayerPrefs.GetFloat("wh.exposure", 0f), v =>
            {
                PlayerPrefs.SetFloat("wh.exposure", v);
                WorldAtmosphere.SetExposureOffset(v);
            });
            UIFactory.Button("Zurück", _settings.transform, new Vector2(480, 64), () => ShowSettings(false));

            ShowSettings(false);
            _canvas.gameObject.SetActive(false);
        }

        static GameObject BuildList(Transform parent, string name)
        {
            var list = UIFactory.Rect(name, parent, new Vector2(0, 0), new Vector2(1, 1), new Vector2(70, 120), new Vector2(-40, -260));
            var v = list.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 10;
            v.childAlignment = TextAnchor.UpperLeft;
            v.childControlHeight = true;
            v.childControlWidth = true;
            v.childForceExpandHeight = false;
            v.childForceExpandWidth = false;
            return list.gameObject;
        }

        void Apply(float s = -1, float f = -1, int i = -1, int b = -1)
        {
            var p = FirstPersonController.Instance;
            if (!p) return;
            p.ApplySettings(s >= 0 ? s : p.mouseSensitivity, f >= 0 ? f : p.fieldOfView, i >= 0 ? i == 1 : p.invertY, b >= 0 ? b == 1 : p.headBob);
        }

        void ShowSettings(bool on)
        {
            _main.SetActive(!on);
            _settings.SetActive(on);
        }

        public void Toggle()
        {
            if (IsOpen) Close(); else Open();
        }

        public void Open()
        {
            IsOpen = true;
            _canvas.gameObject.SetActive(true);
            ShowSettings(false);
            Time.timeScale = 0f;
            FirstPersonController.SetCursorLocked(false);
            if (FirstPersonController.Instance) FirstPersonController.Instance.InputBlocked = true;
            AudioListener.pause = true;
        }

        public void Close()
        {
            IsOpen = false;
            _canvas.gameObject.SetActive(false);
            Time.timeScale = 1f;
            FirstPersonController.SetCursorLocked(true);
            if (FirstPersonController.Instance) FirstPersonController.Instance.InputBlocked = false;
            AudioListener.pause = false;
        }

        void Respawn()
        {
            var root = FindAnyObjectByType<World.WarehouseRoot>();
            var p = FirstPersonController.Instance;
            if (root && root.playerSpawn && p) p.Teleport(root.playerSpawn.position, root.playerSpawn.rotation);
            Close();
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
