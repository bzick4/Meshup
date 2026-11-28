using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GenreMashup.Core
{
    public abstract class ScreenView : MonoBehaviour
    {
        protected Flow App { get; private set; }
        protected RectTransform Safe { get; private set; }
        protected RectTransform Overlay { get; private set; }
        protected bool Portrait { get; private set; }
        private CanvasScaler _scaler;
        private Rect _lastSafe;
        private Vector2 _lastSize;
        private Canvas _canvas;
        private AudioSource _uiSound;
        private AudioClip _click;
        protected EventSystem Events { get; private set; }

        protected virtual void Awake()
        {
            App = Flow.Get();
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput = false;
#endif
            EnsureDisplayCamera();
            var root = new GameObject("Экран", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            _canvas = root.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _scaler = root.GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Ui.Fill(root.transform, "Фон", Ui.Ink);
            Safe = Ui.Rect(root.transform, "Безопасная область");
            gameObject.AddComponent<AudioListener>();
            _uiSound = gameObject.AddComponent<AudioSource>();
            _click = Resources.Load<AudioClip>("ButtonClick");
            var events = new GameObject("Ввод", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
            Events = events.GetComponent<EventSystem>();
        }

        private void EnsureDisplayCamera()
        {
            foreach (var existing in Camera.allCameras)
                if (existing.gameObject.scene == gameObject.scene && existing.targetDisplay == 0 &&
                    existing.targetTexture == null)
                    return;

            // Камера обслуживает Display 1, а Canvas рисуется поверх её кадра.
            var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.transform.localPosition = new Vector3(0, 0, -10);
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Ui.Ink;
            camera.cullingMask = 0;
        }

        protected virtual void Start()
        {
            App.Audio.Apply();
            RefreshLayout();
        }

        protected virtual void Update()
        {
            if (_lastSize.x != Screen.width || _lastSize.y != Screen.height || _lastSafe != Screen.safeArea) RefreshLayout();
        }

        protected void RefreshLayout()
        {
            _lastSize = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            _lastSafe = Screen.safeArea;
            if (_lastSafe.width < 1 || _lastSafe.height < 1) _lastSafe = new Rect(Vector2.zero, _lastSize);
            Portrait = ScreenOrientationService.Portrait(App.Settings.Layout, _lastSafe);
            _scaler.referenceResolution = Portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            SafeAreaController.Apply(Safe, _lastSafe, _lastSize);
            OnLayout();
        }

        protected abstract void OnLayout();

        internal void PlayClick() => App.Audio.Play(_uiSound, _click, true);

        protected RectTransform Modal(string title)
        {
            CloseOverlay();
            Overlay = Ui.Fill(Safe, "Модальное окно", new Color(.025f, .02f, .06f, .93f), true).rectTransform;
            var card = Ui.Fill(Overlay, title, Ui.Panel, true).rectTransform;
            Ui.Place(card, .10f, .08f, .90f, .92f);
            Ui.Place(Ui.Text(card, title, 64, Ui.Gold).rectTransform, .06f, .85f, .94f, .98f);
            return card;
        }

        protected void CloseOverlay()
        {
            if (Overlay == null) return;
            Overlay.gameObject.SetActive(false);
            Destroy(Overlay.gameObject);
            Overlay = null;
        }

        protected void Settings(Action back, LayoutConfiguration configuration)
        {
            var card = Modal("Настройки");
            var settings = App.Settings;
            var layout = settings.Layout;
            void Save(bool reorient = false)
            {
                App.Save.Save(settings);
                if (reorient) ScreenOrientationService.Apply(layout);
                RefreshLayout();
            }

            RectTransform preview = Ui.Rect(card, "Превью расположения");
            Ui.Place(preview, .22f, .61f, .78f, .76f);
            var world = Ui.Fill(preview, "Мир", Ui.Plate).rectTransform;
            var controls = Ui.Fill(preview, "Управление", Ui.Gold).rectTransform;
            Ui.Text(world, "Мир", 34, Ui.Paper);
            Ui.Text(controls, "Управление", 34, Ui.Ink);
            void Preview()
            {
                bool vertical = layout.Orientation == ScreenOrientationMode.Portrait ||
                    layout.Orientation == ScreenOrientationMode.Auto && Portrait;
                new AdaptiveLayoutController().Apply(controls, world, vertical, layout, configuration);
            }
            var modes = new[] { "Авто", "Вертикально", "Горизонтально" };
            var orientationButtons = new Button[3];
            var hands = new Button[2];
            void RefreshChoices()
            {
                for (int i = 0; i < modes.Length; i++)
                    orientationButtons[i].image.color = i == (int)layout.Orientation ? Ui.Gold : Ui.Plate;
                for (int i = 0; i < hands.Length; i++)
                    hands[i].image.color = (i == 1) == layout.ControlsRight ? Ui.Gold : Ui.Plate;
                foreach (var button in orientationButtons) button.GetComponentInChildren<TMP_Text>().color =
                    button.image.color == Ui.Gold ? Ui.Ink : Ui.Paper;
                foreach (var button in hands) button.GetComponentInChildren<TMP_Text>().color =
                    button.image.color == Ui.Gold ? Ui.Ink : Ui.Paper;
                Preview();
            }
            for (int i = 0; i < modes.Length; i++)
            {
                var mode = (ScreenOrientationMode)i;
                orientationButtons[i] = Ui.ButtonAt(card, modes[i], () =>
                {
                    layout.Orientation = mode;
                    Save(true);
                    RefreshChoices();
                }, .06f + i * .295f, .76f, .35f + i * .295f, .85f);
            }
            hands[0] = Ui.ButtonAt(card, "Управление слева", () => { layout.ControlsRight = false; Save(); RefreshChoices(); },
                .07f, .52f, .5f, .61f);
            hands[1] = Ui.ButtonAt(card, "Управление справа", () => { layout.ControlsRight = true; Save(); RefreshChoices(); },
                .5f, .52f, .93f, .61f);
            float defaultSplit = Portrait ? configuration != null ? configuration.Portrait : .5f :
                configuration != null ? configuration.Landscape : .45f;
            var split = AddSlider(card, "Игровое поле", .45f, layout.Split > 0 ? layout.Split : defaultSplit, .4f, .6f,
                value => { layout.Split = value; Save(); Preview(); });
            Ui.ButtonAt(card, "По умолчанию", () =>
            {
                layout.Split = 0;
                split.SetValueWithoutNotify(defaultSplit);
                split.transform.parent.GetComponentInChildren<TMP_Text>().text = "Игровое поле · авто";
                Save();
                Preview();
            }, .71f, .42f, .94f, .51f, size: 29);
            void SaveAudio() { App.Save.Save(settings); App.Audio.Apply(); }
            AddSlider(card, "Общая", .37f, settings.Master, 0, 1, value => { settings.Master = value; SaveAudio(); }, .94f);
            AddSlider(card, "Музыка", .29f, settings.Music, 0, 1, value => { settings.Music = value; SaveAudio(); }, .94f);
            AddSlider(card, "Эффекты", .21f, settings.Sfx, 0, 1, value => { settings.Sfx = value; SaveAudio(); }, .94f);
            AddSlider(card, "Интерфейс", .13f, settings.Ui, 0, 1, value => { settings.Ui = value; SaveAudio(); }, .94f);
            Button swipe = null;
            swipe = Ui.ButtonAt(card, settings.Swipe ? "Свайпы: вкл." : "Свайпы: выкл.", () =>
            {
                settings.Swipe = !settings.Swipe;
                swipe.GetComponentInChildren<TMP_Text>().text = settings.Swipe ? "Свайпы: вкл." : "Свайпы: выкл.";
                App.Save.Save(settings);
            }, .07f, .015f, .49f, .10f, size: 30);
            Ui.ButtonAt(card, "Назад", back, .51f, .015f, .93f, .10f, Ui.Gold);
            RefreshChoices();
        }

        private static Slider AddSlider(RectTransform card, string name, float y, float value, float min, float max,
            Action<float> changed, float right = .69f)
        {
            var row = Ui.Rect(card, name);
            Ui.Place(row, .07f, y - .036f, right, y + .036f);
            var label = Ui.Text(row, $"{name} · {value:P0}", 29, Ui.Paper, TextAlignmentOptions.MidlineLeft);
            Ui.Place(label.rectTransform, 0, 0, .49f, 1);
            var track = Ui.Fill(row, "Дорожка", Ui.Plate, true);
            Ui.Place(track.rectTransform, .50f, .19f, 1, .81f);
            var handleArea = Ui.Rect(track.transform, "Ползунок");
            handleArea.offsetMin = new Vector2(12, 0);
            handleArea.offsetMax = new Vector2(-12, 0);
            var handle = Ui.Fill(handleArea, "Ручка", Ui.Gold, true);
            Ui.Place(handle.rectTransform, 0, 0, 0, 1);
            handle.rectTransform.sizeDelta = new Vector2(22, 0);
            var slider = track.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle;
            slider.handleRect = handle.rectTransform;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            slider.onValueChanged.AddListener(next =>
            {
                label.text = $"{name} · {next:P0}";
                changed(next);
            });
            return slider;
        }
    }
}
