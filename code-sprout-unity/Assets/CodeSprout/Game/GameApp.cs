using System.Collections.Generic;
using System.IO;
using CodeSprout.Core.Levels;
using CodeSprout.Core.Progress;
using CodeSprout.Game.Audio;
using CodeSprout.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace CodeSprout.Game
{
    /// <summary>
    /// The whole game in one component. It creates itself after the first scene loads, so the
    /// project needs no scene setup or prefabs: it builds the camera, the UI Toolkit panel and the
    /// screens in code, owns navigation, and saves progress.
    /// </summary>
    public sealed class GameApp : MonoBehaviour
    {
        private UIDocument document;
        private VisualElement host;
        private readonly Stack<GameScreen> screens = new Stack<GameScreen>();
        private VisualElement overlay;
        private string tourFolder;

        public ProgressStore Progress { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindAnyObjectByType<GameApp>() != null) return;
            var go = new GameObject("CodeSprout");
            go.SetActive(false);
            go.AddComponent<GameApp>();
            go.SetActive(true);
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;

            var camera = gameObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Cream;
            camera.cullingMask = 0;
            gameObject.AddComponent<AudioListener>();
            Sounds.Init(gameObject);

            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("CodeSproutTheme");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(400, 860);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0f;
            panel.clearColor = true;
            panel.colorClearValue = Palette.Cream;

            document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = panel;

            tourFolder = ScreenshotTour.RequestedFolder();
            Progress = tourFolder != null
                ? ScreenshotTour.SeededProgress()
                : new ProgressStore(Path.Combine(Application.persistentDataPath, "codesprout"));
        }

        private void Start()
        {
            var root = document.rootVisualElement;
            root.style.backgroundColor = Palette.Cream;
            host = new VisualElement();
            host.style.flexGrow = 1;
            root.Add(host);
            root.RegisterCallback<GeometryChangedEvent>(_ => ApplySafeArea());
            Push(new HomeScreen(this));
            if (tourFolder != null) gameObject.AddComponent<ScreenshotTour>().Begin(this, tourFolder);
        }

        /// <summary>Keeps content clear of the status bar, notch and gesture bar.</summary>
        private void ApplySafeArea()
        {
            var root = document.rootVisualElement;
            if (Screen.width <= 0 || root.resolvedStyle.width <= 0) return;
            float scale = root.resolvedStyle.width / Screen.width;
            var safe = Screen.safeArea;
            host.style.paddingTop = (Screen.height - safe.yMax) * scale;
            host.style.paddingBottom = safe.yMin * scale;
            host.style.paddingLeft = safe.xMin * scale;
            host.style.paddingRight = (Screen.width - safe.xMax) * scale;
        }

        private void Update()
        {
            if (screens.Count > 0) screens.Peek().Tick(Time.deltaTime, Time.time);
            Sounds.Update(Time.unscaledDeltaTime);
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
        }

        // ------------------------------------------------------------ navigation

        public void Push(GameScreen screen)
        {
            CloseOverlay();
            if (screens.Count > 0) screens.Peek().Root.RemoveFromHierarchy();
            screens.Push(screen);
            Show(screen);
        }

        /// <summary>Swaps the top screen, e.g. puzzle → next puzzle, so Back still goes to the map.</summary>
        public void Replace(GameScreen screen)
        {
            CloseOverlay();
            if (screens.Count > 0) screens.Pop().Root.RemoveFromHierarchy();
            screens.Push(screen);
            Show(screen);
        }

        public void Back()
        {
            if (overlay != null)
            {
                CloseOverlay();
                return;
            }
            if (screens.Count > 0 && screens.Peek().HandleBack()) return;
            if (screens.Count <= 1)
            {
                Application.Quit();
                return;
            }
            screens.Pop().Root.RemoveFromHierarchy();
            Show(screens.Peek());
        }

        private void Show(GameScreen screen)
        {
            screen.Root.style.flexGrow = 1;
            host.Add(screen.Root);
            screen.OnShow();
        }

        public void OpenLevel(Level level) => Push(new PuzzleScreen(this, level));

        public void OpenWorld(World world) => Push(new WorldScreen(this, world));

        // ------------------------------------------------------------ overlays

        /// <summary>Shows a card over a dimmed screen. Tapping the dim area closes it if allowed.</summary>
        public void ShowOverlay(VisualElement card, bool dismissible = true)
        {
            CloseOverlay();
            overlay = new VisualElement();
            overlay.style.position = Position.Absolute;
            overlay.style.left = overlay.style.top = overlay.style.right = overlay.style.bottom = 0;
            overlay.style.backgroundColor = Palette.Shade;
            overlay.style.justifyContent = Justify.Center;
            overlay.style.alignItems = Align.Center;
            overlay.Pad(24);
            if (dismissible) overlay.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.target == overlay) CloseOverlay();
            });
            card.style.maxWidth = 380;
            card.style.width = Length.Percent(100);
            overlay.Add(card);
            document.rootVisualElement.Add(overlay);
        }

        public void CloseOverlay()
        {
            overlay?.RemoveFromHierarchy();
            overlay = null;
        }

        public bool HasOverlay => overlay != null;
    }

    /// <summary>A full-screen page. Screens build their own tree and redraw from their state.</summary>
    public abstract class GameScreen
    {
        protected readonly GameApp App;
        public VisualElement Root { get; } = new VisualElement();

        protected GameScreen(GameApp app)
        {
            App = app;
            Root.style.flexGrow = 1;
            Root.style.backgroundColor = Palette.Cream;
        }

        /// <summary>Called each time the screen comes to the front.</summary>
        public virtual void OnShow() { }

        public virtual void Tick(float dt, float now) { }

        /// <summary>Return true to consume the Back button.</summary>
        public virtual bool HandleBack() => false;
    }
}
