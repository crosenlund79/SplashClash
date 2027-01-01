using System.Collections;
using FrogBox.GraphicsPresets;
using FrogBox.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SplashClash
{
    /// <summary>Entry point: builds the arena and services, and runs the menu - class - match - results loop.</summary>
    public sealed class GameApp : MonoBehaviour
    {
        public static GameApp Instance { get; private set; }
        public PlayerCamera Camera { get; private set; }
        public GameUi Ui { get; private set; }
        public HumanInput Input { get; private set; }
        public DevMenu Dev { get; private set; }
        public AiDifficulty Difficulty { get { return GameConfig.Active.difficulties[_difficulty]; } }
        public bool Paused { get; private set; }
        /// <summary>Set by the automated drivers to replace keyboard and mouse.</summary>
        public System.Func<Participant, ICommandSource> SourceOverride;

        Light _sun; int _difficulty = 1; bool _inLab; MatchSetup _last = new MatchSetup();
        PreviewStage _preview; float _hitStop; float _devTimeScale = 1f;

        public float Sensitivity { get { return Camera.Sensitivity; } set { Camera.Sensitivity = value; } }
        public bool InvertY { get { return Camera.InvertY; } set { Camera.InvertY = value; } }
        public float DevTimeScale { get { return _devTimeScale; } set { _devTimeScale = value; ApplyTime(); } }

        void Awake()
        {
            Instance = this;
            Application.runInBackground = true;
            var cfg = GameConfig.Active;
            Layers.ConfigureCollisions(cfg.impact);
            Physics.gravity = new Vector3(0f, -15f, 0f);
            _difficulty = Mathf.Clamp(FrogBoxSettings.GetInt("difficulty", 1), 0, cfg.difficulties.Length - 1);
            SetupView();
            gameObject.AddComponent<AudioManager>();
            Setup = MatchSetup.Load(); ArenaBuilder.Build(Setup.arena); Mood();
            World.Bolts = Service<WaterBoltSystem>("Water"); World.Balloons = Service<BalloonSystem>("Balloons");
            World.Match = Service<MatchManager>("Match"); World.Match.Finished += OnFinished;
            Service<FxManager>("Effects");
            var tp = Service<TrajectoryPreview>("Trajectory"); tp.App = this;
            _preview = Service<PreviewStage>("Class preview"); _preview.Init();
            Input = new HumanInput(Camera);
            Ui = Service<GameUi>("UI"); Ui.Init(this);
            Dev = Service<DevMenu>("Developer menu"); Dev.Init(this);
            Ui.Hud.Bind();
            ApplyQuality();
            if (!AutomationDriver.TryStart(this)) ToMenu();
        }

        public MatchSetup Setup { get; private set; }
        public float Fov { get { return Camera.Fov; } set { Camera.Fov = value; } }
        public float ShakeScale { get { return Camera.ShakeScale; } set { Camera.ShakeScale = value; } }

        /// <summary>Loads another arena when needed. The current match is cleared first.</summary>
        public void LoadArena(ArenaId id)
        {
            if (World.Arena != null && World.Arena.Id == id) return;
            World.Match.Clear(); World.Bolts.Clear(); World.Balloons.Clear();
            ArenaBuilder.Build(id); Mood();
        }

        /// <summary>Same clear summer day, different hour: noon, bright morning, late afternoon.</summary>
        void Mood()
        {
            int i = (int)World.Arena.Id;
            _sun.transform.rotation = new[] { Quaternion.Euler(47f, -38f, 0f), Quaternion.Euler(54f, 30f, 0f), Quaternion.Euler(34f, -62f, 0f) }[i];
            _sun.color = new[] { Palette.SunLight, Color.Lerp(Palette.SunLight, Color.white, 0.5f), new Color(1f, 0.84f, 0.62f) }[i]; _sun.intensity = new[] { 1.5f, 1.5f, 1.6f }[i];
            Color sky = i == 2 ? Color.Lerp(Palette.AmbientSky, new Color(0.62f, 0.6f, 0.78f), 0.3f) : Palette.AmbientSky;
            RenderSettings.ambientSkyColor = sky * (i == 2 ? 0.92f : 0.85f); RenderSettings.ambientEquatorColor = Palette.AmbientEquator * (i == 2 ? 0.8f : 0.72f); RenderSettings.ambientGroundColor = Palette.AmbientGround * 0.5f;
            var m = MaterialLibrary.Sky;
            m.SetColor("_Top", new[] { new Color(0.27f, 0.6f, 0.93f), new Color(0.24f, 0.62f, 0.96f), new Color(0.36f, 0.58f, 0.88f) }[i]);
            m.SetColor("_Horizon", new[] { new Color(0.82f, 0.94f, 1f), new Color(0.86f, 0.97f, 0.98f), new Color(1f, 0.88f, 0.72f) }[i]);
            m.SetColor("_Ground", new[] { new Color(0.62f, 0.78f, 0.55f), new Color(0.6f, 0.8f, 0.52f), new Color(0.5f, 0.62f, 0.45f) }[i]);
            foreach (var c in new[] { "Top", "Horizon", "Ground" }) Shader.SetGlobalColor("_SCSky" + c, m.GetColor("_" + c));
            AudioManager.Ambience(i);
        }

        T Service<T>(string name) where T : Component { var go = new GameObject(name); go.transform.SetParent(transform, false); return go.AddComponent<T>(); }

        void SetupView()
        {
            var sun = _sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = Palette.SunLight; sun.intensity = 1.5f; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.82f;
            sun.transform.rotation = Quaternion.Euler(47f, -38f, 0f);
            RenderSettings.sun = sun; RenderSettings.skybox = MaterialLibrary.Sky; RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = Palette.AmbientSky * 0.85f; RenderSettings.ambientEquatorColor = Palette.AmbientEquator * 0.72f; RenderSettings.ambientGroundColor = Palette.AmbientGround * 0.5f;
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>(); cam.nearClipPlane = 0.08f; cam.farClipPlane = 160f; cam.allowHDR = true;
            go.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.None;
            var vol = new GameObject("Volume").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = Resources.Load<VolumeProfile>("Config/SplashVolume");
            Camera = go.AddComponent<PlayerCamera>(); Camera.Cam = cam;
            Camera.Sensitivity = FrogBoxSettings.GetFloat("sensitivity", 1f); Camera.InvertY = FrogBoxSettings.GetBool("invertY"); Camera.Fov = Mathf.Clamp(FrogBoxSettings.GetFloat("fov", 62f), 50f, 85f); Camera.ShakeScale = Mathf.Clamp01(FrogBoxSettings.GetFloat("shake", 1f));
        }

        public void ApplyQuality()
        {
            int q = QualitySettings.GetQualityLevel(); FxManager.Density = q == 0 ? 0.4f : q == 1 ? 0.75f : 1f;
            // Water bends the picture behind it on High only: that needs a copy of the frame.
            bool bend = q >= 2; Shader.SetGlobalFloat("_SCRefract", bend ? 1f : 0f); if (Camera) Camera.Cam.GetUniversalAdditionalCameraData().requiresColorOption = bend ? CameraOverrideOption.On : CameraOverrideOption.Off;
            GrassField.Range = q == 0 ? 0f : q == 1 ? 12f : 20f; Shader.SetGlobalFloat("_SCGrassRange", GrassField.Range);
        }

        public void SaveSettings() { FrogBoxSettings.SetFloat("sensitivity", Sensitivity); FrogBoxSettings.SetBool("invertY", InvertY); FrogBoxSettings.SetFloat("fov", Fov); FrogBoxSettings.SetFloat("shake", ShakeScale); FrogBoxSettings.SetInt("difficulty", _difficulty); FrogBoxSettings.Save(); }
        public void NextDifficulty(int step = 1) { _difficulty = (_difficulty + step + GameConfig.Active.difficulties.Length) % GameConfig.Active.difficulties.Length; SaveSettings(); }
        public void SetDifficulty(int i) { _difficulty = i; foreach (var p in World.Match.Participants) { var b = p.Source as BotBrain; if (b != null) b.SetDifficulty(Difficulty); } }
        public void ToggleFullscreen()
        {
            if (Screen.fullScreen) FrogBoxGraphics.SetDisplay(1600, 900, FullScreenMode.Windowed);
            else FrogBoxGraphics.SetDisplay(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        }

        public RenderTexture Preview(int i) { return _preview.Texture(i); }
        public void PreviewVisible(bool on) { if (_preview) _preview.SetActive(on); }
        public void PreviewPick(int i) { if (_preview) _preview.Pick(i); }

        // ------------------------------------------------------------ flow

        public void ToMenu()
        {
            StopAllCoroutines(); SetPaused(false); _inLab = false;
            ImpactLog.Enabled = false;
            LoadArena(Setup.arena);
            World.Match.Begin(null, new MatchSetup { arena = Setup.arena, cls = ClassId.Sprayer }, 0, GameConfig.Active.difficulties[1], true);
            Camera.Target = null; Camera.Current = PlayerCamera.Mode.Orbit;
            Ui.Show(GameUi.Screen.Main); Lock(false);
        }

        public void ToClassSelect() { ToMenu(); Ui.Show(GameUi.Screen.Classes); }
        public void ToSetup() { ToMenu(); Ui.Show(GameUi.Screen.Setup); }

        /// <summary>Standard Splash Battle in the loaded arena, with the length from the match config.</summary>
        public void StartMatch(ClassId cls) { StartMatch(new MatchSetup { cls = cls, arena = World.Arena.Id, seconds = GameConfig.Active.match.matchSeconds }); }

        public void StartMatch(MatchSetup setup)
        {
            StopAllCoroutines(); SetPaused(false); _inLab = false; _last = setup; ImpactLog.Enabled = false; Dev.HideLabHint();
            LoadArena(setup.arena);
            World.Match.Begin(Input, setup, 0, Difficulty);
            Enter();
        }

        public void StartLab(ClassId cls)
        {
            StopAllCoroutines(); SetPaused(false); _inLab = true; _last = new MatchSetup { cls = cls, gun = Setup.gun, arena = World.Arena.Id };
            World.Match.BeginSandbox(Input, cls, Setup.gun);
            Enter();
            { Vector3 d = World.Match.Participants[2].Position - World.Match.Human.Position; Camera.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
            ImpactLog.Enabled = true; Dev.ShowLabHint();
        }

        void Enter()
        {
            var me = World.Match.Human;
            if (SourceOverride != null) me.Source = SourceOverride(me);
            Camera.Follow(me); Ui.Show(GameUi.Screen.Hud); Lock(true);
        }

        public void Restart() { if (_inLab) StartLab(_last.cls); else StartMatch(_last); }

        void OnFinished() { StartCoroutine(FinishRoutine()); }

        IEnumerator FinishRoutine()
        {
            yield return new WaitForSecondsRealtime(1.8f);
            Camera.Current = PlayerCamera.Mode.Overview;
            bool won = World.Match.Human != null && World.Match.Winner == World.Match.Human.Team;
            AudioManager.PlayUi(won || World.Match.Winner < 0 ? Sfx.Victory : Sfx.Defeat);
            if (World.Match.Winner >= 0) for (int i = 0; i < 3; i++) FxManager.Confetti(World.Arena.SpawnCenters[World.Match.Setup.Solo ? i : World.Match.Winner] * (0.3f + 0.3f * i) + Vector3.up * 2f, Palette.Team[World.Match.Winner]);
            Ui.Show(GameUi.Screen.Results); Lock(false);
        }

        public RenderTexture GunPreview(int i) { return _preview.GunTexture(i); }
        public void PreviewGun(int i) { if (_preview) _preview.PickGun(i); }

        public void SetPaused(bool on)
        {
            Paused = on; ApplyTime();
            if (Ui != null && World.Match != null && World.Match.Human != null) { Ui.Show(on ? GameUi.Screen.Pause : GameUi.Screen.Hud); Lock(!on); }
        }

        public void HitStop(float seconds) { if (!World.Headless && Time.captureDeltaTime <= 0f) { _hitStop = seconds; ApplyTime(); } }
        void ApplyTime() { Time.timeScale = Paused ? 0f : _hitStop > 0f ? 0.06f : _devTimeScale; }
        public static void Lock(bool on) { if (AutomationDriver.Active) on = false; Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !on; }

        void Update()
        {
            if (_hitStop > 0f) { _hitStop -= Time.unscaledDeltaTime; if (_hitStop <= 0f) ApplyTime(); }
            var k = Keyboard.current; var m = Mouse.current;
            bool playing = Ui.Current == GameUi.Screen.Hud;
            if (k != null)
            {
                if (k.escapeKey.wasPressedThisFrame)
                {
                    if (Dev.Open) Dev.Toggle();
                    else if (playing && World.Match.Phase != MatchPhase.Finished) SetPaused(true);
                    else if (Ui.Current == GameUi.Screen.Pause) SetPaused(false);
                    else if (Ui.Current == GameUi.Screen.Classes) Ui.Show(GameUi.Screen.Setup);
                    else if (Ui.Current == GameUi.Screen.Setup) Ui.Show(GameUi.Screen.Main);
                }
                if (k.f1Key.wasPressedThisFrame) Dev.Toggle();
            }
            Input.Enabled = playing && !Dev.Open && !Paused;
            if (Input.Enabled && m != null && Camera.Current == PlayerCamera.Mode.Follow && SourceOverride == null && Cursor.lockState == CursorLockMode.Locked) Camera.Look(m.delta.ReadValue());
        }

        void OnApplicationFocus(bool focus) { if (!focus && !AutomationDriver.Active && Ui != null && Ui.Current == GameUi.Screen.Hud && World.Match.Phase == MatchPhase.Playing && !Application.isEditor) SetPaused(true); }

        public void Quit()
        {
            SaveSettings();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
