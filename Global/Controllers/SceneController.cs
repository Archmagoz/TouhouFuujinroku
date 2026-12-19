using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Godot;

namespace NighthalkCoven.TouhouFuujinroku.Global.Controllers
{
    /// <summary>
    /// Identifies every scene the controller knows how to load.
    /// Add a new entry here before registering its path in <c>SceneController._scenePaths</c>.
    /// </summary>
    public enum Scene
    {
        /// <summary>Main menu, the entry point of the game.</summary>
        MainMenu,

        /// <summary>Options menu.</summary>
        OptionsMenu,

        /// <summary>Sandbox level used to test gameplay systems.</summary>
        DebugLevel,

        /// <summary>Stage 1 level.</summary>
        Level01,
    }

    /// <summary>
    /// Autoload responsible for scene changes.
    /// <para>
    /// Transition pipeline:
    /// <list type="number">
    /// <item><description>Fade out (overlay alpha 0 to 1) while the next scene loads on worker threads.</description></item>
    /// <item><description>Wait for both the fade and the load to finish.</description></item>
    /// <item><description>Swap the scenes while the screen is fully covered.</description></item>
    /// <item><description>Fade in (overlay alpha 1 to 0).</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// Loading and fading run concurrently, so a fast load costs nothing beyond the fade itself.
    /// </para>
    /// </summary>
    public partial class SceneController : Node
    {
        #region Fields

        /// <summary>
        /// Canvas layer of the fade overlay. High enough to draw above any gameplay or UI CanvasLayer.
        /// </summary>
        private const int FadeLayerIndex = 128;

        /// <summary>
        /// Singleton instance, assigned in <c>_Ready</c> and cleared in <c>_ExitTree</c>.
        /// </summary>
        public static SceneController Instance { get; private set; }

        // Kept as plain properties because this script is typically registered as a script-only
        // autoload, where [Export] values cannot be edited in the inspector.

        /// <summary>Duration, in seconds, of the fade to the overlay color. 0 or less skips the animation.</summary>
        public float FadeOutDuration { get; set; } = 0.15f;

        /// <summary>Duration, in seconds, of the fade back to the scene. 0 or less skips the animation.</summary>
        public float FadeInDuration { get; set; } = 0.15f;

        public Color FadeColor { get; set; } = Colors.Black;

        /// <summary>True while a scene transition is in progress.</summary>
        public bool IsTransitioning => _isTransitioning;

        /// <summary>
        /// Scenes requested in the background at startup so the first transition to them is instant.
        /// </summary>
        private static readonly Scene[] WarmupScenes = [Scene.MainMenu, Scene.OptionsMenu, Scene.Level01];

        /// <summary>
        /// Single source of truth for scene paths. Every scene is loaded the same way (threaded request),
        /// so there is no distinction between "eager" and "lazy" scenes beyond whether they are listed
        /// in <see cref="WarmupScenes"/>.
        /// </summary>
        private readonly Dictionary<Scene, string> _scenePaths = new()
        {
            { Scene.MainMenu,    "res://UI/Menus/MainMenu/MainMenu.tscn" },
            { Scene.OptionsMenu, "res://UI/Menus/OptionsMenu/OptionsMenu.tscn" },
            { Scene.DebugLevel,  "res://Levels/DebugLevel/DebugLevel.tscn" },
            { Scene.Level01,     "res://Levels/Level01/Level01.tscn" },
        };

        /// <summary>
        /// Resolved scenes. Once a <see cref="PackedScene"/> is here, later transitions skip the disk entirely.
        /// </summary>
        private readonly Dictionary<Scene, PackedScene> _cache = [];

        /// <summary>Base scripts shared by the cached scenes.</summary>
        private readonly List<CSharpScript> _warmupScripts = [];

        /// <summary>
        /// Loads currently running. Prevents issuing duplicate threaded requests for the same scene
        /// (e.g. a warm-up still running when the player already clicked the button).
        /// </summary>
        private readonly Dictionary<Scene, Task<PackedScene>> _inFlight = [];

        private CanvasLayer _fadeLayer;

        /// <summary>Full-screen rectangle whose alpha is animated to cover and reveal the screen.</summary>
        private ColorRect _fadeRect;

        /// <summary>True while a transition (or a quit) is running. Further requests are rejected.</summary>
        private bool _isTransitioning;

        #endregion

        #region Signals and Events

        /// <summary>
        /// Emitted before fading out, with the target <see cref="Scene"/> identifier.
        /// </summary>
        [Signal] public delegate void TransitionStartedEventHandler(int scene);

        /// <summary>
        /// Emitted after transition cleanup, including failed navigation, with the target <see cref="Scene"/> identifier.
        /// </summary>
        [Signal] public delegate void TransitionFinishedEventHandler(int scene);

        #endregion

        #region Godot

        public override void _Ready()
        {
            if (Instance != null)
            {
                QueueFree();
                return;
            }

            Instance = this;

            // The controller must keep working while the tree is paused (e.g. leaving a
            // pause menu to the main menu). Tweens are configured the same way in FadeAsync.
            ProcessMode = ProcessModeEnum.Always;

            BuildFadeOverlay();
            SetProcessInput(false);

            // Godot 4.8 Mono leaks a RefCounted when a worker first resolves a C# base
            // script through a derived script. Resolve these dependencies on the main thread.
            _warmupScripts.Add(GD.Load<CSharpScript>("res://Components/Component.cs"));
            _warmupScripts.Add(GD.Load<CSharpScript>("res://Levels/Level.cs"));
            _warmupScripts.Add(GD.Load<CSharpScript>("res://Entities/Enemies/GenericEnemies/GenericEnemy.cs"));
            _warmupScripts.Add(GD.Load<CSharpScript>("res://Entities/Enemies/Weapons/EnemyWeapon.cs"));
            _warmupScripts.Add(GD.Load<CSharpScript>("res://Entities/PlayableCharacters/PlayableCharacter.cs"));
            _warmupScripts.Add(GD.Load<CSharpScript>("res://Entities/Enemies/Bosses/Boss.cs"));

            // Fire-and-forget: the result is stored in _cache by the loading routine.
            foreach (Scene id in WarmupScenes)
                Preload(id);
        }

        public override void _Input(InputEvent @event) => GetViewport().SetInputAsHandled();

        public override void _ExitTree()
        {
            if (Instance == this)
                Instance = null;

            // No more ProcessFrame signals will arrive to collect pending requests.
            // Wait here while the C# scripts are still available to the loader.
            foreach (Scene id in _inFlight.Keys)
                ResourceLoader.LoadThreadedGet(_scenePaths[id]);

            _inFlight.Clear();
            _warmupScripts.Clear();
            _cache.Clear();
        }

        #endregion

        #region Public Methods

        /// <summary>Requests a scene change from a Godot callback.</summary>
        public void TransitionTo(Scene id) => _ = TransitionToAsync(id);

        /// <summary>
        /// Changes scenes and waits for the fade-in. Returns false if the request is busy or fails.
        /// </summary>
        public Task<bool> TransitionToAsync(Scene id) => ChangeSceneAsync(id);

        /// <summary>Requests a restart of the current scene from a Godot callback.</summary>
        public void RestartScene() => _ = RestartSceneAsync();

        /// <summary>Restarts the current scene with the same fade and busy guard as navigation.</summary>
        public Task<bool> RestartSceneAsync() => ChangeSceneAsync(null);

        /// <summary>Requests application shutdown after fading out.</summary>
        public void QuitGame() => _ = QuitGameAsync();

        /// <summary>Fades out and requests application shutdown. Returns false if busy or on failure.</summary>
        public async Task<bool> QuitGameAsync()
        {
            if (_isTransitioning)
                return false;

            _isTransitioning = true;

            try
            {
                ShowOverlay();
                await FadeAsync(1f, FadeOutDuration);
                GetTree().Quit();
                return true;
            }
            catch (Exception e)
            {
                GD.PushError($"[SceneController] Could not quit: {e}");
                EndTransition();
                return false;
            }
        }

        /// <summary>Requests a background load without transitioning.</summary>
        public void Preload(Scene id) => _ = GetSceneAsync(id);

        /// <summary>Waits for a background load and reports whether the scene is available.</summary>
        public async Task<bool> PreloadAsync(Scene id) => await GetSceneAsync(id) is not null;

        #endregion

        #region Private Methods

        private async Task<bool> ChangeSceneAsync(Scene? destination)
        {
            if (_isTransitioning)
                return false;

            _isTransitioning = true;
            string target = destination?.ToString() ?? "current scene";
            SceneTree tree = GetTree();

            try
            {
                ShowOverlay();
                if (destination is Scene id)
                    EmitSignal(SignalName.TransitionStarted, (int)id);

                // Start loading before the fade so both can make progress together.
                Task<PackedScene> loadTask = destination.HasValue ? GetSceneAsync(destination.Value) : null;

                if (FadeOutDuration <= 0f)
                {
                    // Leave the originating callback before changing the tree, even without a tween.
                    await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }

                await FadeAsync(1f, FadeOutDuration);
                PackedScene packed = loadTask is null ? null : await loadTask;
                bool changed = false;

                if (loadTask is null || packed is not null)
                {
                    Error error = packed is null ? tree.ReloadCurrentScene() : tree.ChangeSceneToPacked(packed);
                    if (error == Error.Ok)
                    {
                        await ToSignal(tree, SceneTree.SignalName.SceneChanged);
                        changed = true;
                    }
                    else
                    {
                        GD.PushError($"[SceneController] Could not change to '{target}': {error}.");
                    }
                }

                await FadeAsync(0f, FadeInDuration);
                return changed;
            }
            catch (Exception e)
            {
                GD.PushError($"[SceneController] Transition to '{target}' failed: {e}");
                return false;
            }
            finally
            {
                EndTransition();
                if (destination is Scene id)
                {
                    try
                    {
                        EmitSignal(SignalName.TransitionFinished, (int)id);
                    }
                    catch (Exception e)
                    {
                        GD.PushError($"[SceneController] TransitionFinished handler failed: {e}");
                    }
                }
            }
        }

        /// <summary>
        /// Returns a cached scene, joins a load already in progress, or starts a new one.
        /// </summary>
        /// <param name="id">Scene to resolve.</param>
        /// <returns>A task producing the loaded scene, or null if loading failed.</returns>
        private Task<PackedScene> GetSceneAsync(Scene id)
        {
            if (_cache.TryGetValue(id, out PackedScene cached))
                return Task.FromResult(cached);

            if (_inFlight.TryGetValue(id, out Task<PackedScene> running))
                return running;

            Task<PackedScene> task = LoadSceneAsync(id);

            // Only track tasks that are genuinely asynchronous. A task that already completed
            // (early failure) would otherwise sit in the dictionary forever.
            if (!task.IsCompleted)
                _inFlight[id] = task;

            return task;
        }

        /// <summary>
        /// Loads a <see cref="PackedScene"/> using Godot's threaded <see cref="ResourceLoader"/>.
        /// Disk IO and resource parsing happen on worker threads; this method only polls the status
        /// once per frame on the main thread, so it never blocks rendering.
        /// </summary>
        /// <param name="id">Scene to load. Must be registered in <c>_scenePaths</c>.</param>
        /// <returns>The loaded scene, also stored in the cache, or null on failure.</returns>
        private async Task<PackedScene> LoadSceneAsync(Scene id)
        {
            try
            {
                if (!_scenePaths.TryGetValue(id, out string path))
                {
                    GD.PushWarning($"[SceneController] No scene registered for '{id}'. Add it to _scenePaths.");
                    return null;
                }

                // Keep the scene asynchronous without scheduling separate dependency loads.
                Error requestError = ResourceLoader.LoadThreadedRequest(path, "PackedScene");

                if (requestError != Error.Ok)
                {
                    GD.PushError($"[SceneController] Failed to request '{path}': {requestError}.");
                    return null;
                }

                while (true)
                {
                    ResourceLoader.ThreadLoadStatus status = ResourceLoader.LoadThreadedGetStatus(path);

                    switch (status)
                    {
                        case ResourceLoader.ThreadLoadStatus.InProgress:
                            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                            break;

                        case ResourceLoader.ThreadLoadStatus.Loaded:
                            if (ResourceLoader.LoadThreadedGet(path) is not PackedScene packed)
                            {
                                GD.PushError($"[SceneController] '{path}' loaded, but it is not a PackedScene.");
                                return null;
                            }

                            _cache[id] = packed;
                            return packed;

                        case ResourceLoader.ThreadLoadStatus.Failed:
                            // Retrieve the terminal result so Godot releases this threaded request.
                            ResourceLoader.LoadThreadedGet(path);
                            goto default;

                        default:
                            GD.PushError($"[SceneController] Threaded load of '{path}' ended with status '{status}'. " +
                                         "Verify the file exists and is exported.");
                            return null;
                    }
                }
            }
            catch (Exception e)
            {
                GD.PushError($"[SceneController] Loading '{id}' failed: {e}");
                return null;
            }
            finally
            {
                _inFlight.Remove(id);
            }
        }

        /// <summary>
        /// Creates the overlay nodes in code so the controller has no dependency on an extra .tscn file.
        /// The overlay starts hidden and fully transparent.
        /// </summary>
        private void BuildFadeOverlay()
        {
            _fadeLayer = new CanvasLayer
            {
                Name = "FadeLayer",
                Layer = FadeLayerIndex,
            };

            _fadeRect = new ColorRect
            {
                Name = "FadeRect",
                Color = new Color(FadeColor, 0f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Visible = false, // Hidden while idle: no draw cost, no input interception.
            };

            _fadeRect.SetAnchorsPreset(Control.LayoutPreset.FullRect);

            _fadeLayer.AddChild(_fadeRect);
            AddChild(_fadeLayer);
        }

        /// <summary>
        /// Makes the overlay visible and applies the current <see cref="FadeColor"/>, keeping its alpha.
        /// Input is blocked so the player cannot interact with the old scene mid-fade.
        /// </summary>
        private void ShowOverlay()
        {
            _fadeRect.Color = new Color(FadeColor, _fadeRect.Color.A);

            SetProcessInput(true);

            // Stop swallows clicks so the player cannot interact with the old scene mid-fade.
            _fadeRect.MouseFilter = Control.MouseFilterEnum.Stop;
            _fadeRect.Visible = true;
        }

        /// <summary>
        /// Resets the overlay to its idle state: transparent, hidden, and not intercepting input.
        /// </summary>
        private void EndTransition()
        {
            _fadeRect.Color = new Color(FadeColor, 0f);
            _fadeRect.MouseFilter = Control.MouseFilterEnum.Ignore;
            _fadeRect.Visible = false;
            _isTransitioning = false;
            SetProcessInput(false);
        }

        /// <summary>
        /// Animates the overlay alpha to the target value. Keeps running while the tree is paused.
        /// </summary>
        /// <param name="targetAlpha">Final alpha, from 0 (transparent) to 1 (opaque).</param>
        /// <param name="duration">Animation time in seconds. 0 or less applies the value instantly.</param>
        /// <returns>A task that completes when the tween ends.</returns>
        private async Task FadeAsync(float targetAlpha, float duration)
        {
            if (duration <= 0f)
            {
                _fadeRect.Color = new Color(FadeColor, targetAlpha);
                return;
            }

            Tween tween = CreateTween();

            tween.SetPauseMode(Tween.TweenPauseMode.Process);

            tween.TweenProperty(_fadeRect, "color:a", targetAlpha, duration)
                 .SetTrans(Tween.TransitionType.Sine)
                 .SetEase(Tween.EaseType.InOut);

            await ToSignal(tween, Tween.SignalName.Finished);
        }

        #endregion
    }
}
