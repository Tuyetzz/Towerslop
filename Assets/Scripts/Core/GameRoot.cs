using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Towerslop.Building;
using Towerslop.CameraControl;
using Towerslop.Core;
using Towerslop.Enemies;
using Towerslop.Input;
using Towerslop.Map;
using Towerslop.Pathfinding;
using Towerslop.UI;
using Towerslop.Visuals;
using Towerslop.Waves;

namespace Towerslop
{
    /// <summary>
    /// Creates the whole game after each scene load, so the scene stays empty
    /// and everything is built from code for the prototype phase. Reacting to
    /// sceneLoaded (not RuntimeInitializeOnLoadMethod) means Restart via a
    /// scene reload builds a fresh game.
    /// </summary>
    public sealed class GameRoot : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (FindAnyObjectByType<GameRoot>() != null) return;
            var go = new GameObject("Towerslop");
            go.AddComponent<GameRoot>();
        }

        void Awake()
        {
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            SetupLighting();

            var economy = new Economy();
            var grid = new MapGrid();

            var view = gameObject.AddComponent<GridView>();
            view.Build(grid);

            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            var rig = gameObject.AddComponent<CameraRig>();
            rig.Init(cam);

            var hudGo = new GameObject("HUD");
            var hud = hudGo.AddComponent<GameHud>();
            hud.Build();

            var pathfinder = new Pathfinder(grid);

            var pathLine = gameObject.AddComponent<PathLine>();
            pathLine.Init(grid, pathfinder);

            var spawnerGo = new GameObject("Enemies");
            var spawner = spawnerGo.AddComponent<EnemySpawner>();
            spawner.Init(pathfinder, grid);

            var waves = gameObject.AddComponent<WaveManager>();
            waves.Init(spawner);

            var input = gameObject.AddComponent<TouchInput>();
            input.IsOverUi = hud.IsScreenPointOverUi;

            var build = gameObject.AddComponent<BuildController>();
            build.Init(grid, view, hud, cam, pathfinder, spawner, economy);

            input.Tap += build.OnTap;
            input.Hover += build.OnHover;
            input.Drag += rig.OnDrag;
            input.Pinch += rig.OnPinch;
            input.Scroll += rig.OnScroll;

            hud.TurretButtonPressed += build.ToggleBuildType;
            hud.CancelPressed += build.CancelBuild;
            hud.DeletePressed += build.DeleteSelected;

            hud.StartWavePressed += () =>
            {
                int bonus = waves.StartNextWave();
                if (bonus > 0)
                {
                    economy.Add(bonus);
                    hud.ShowMessage("Early start bonus +$" + bonus);
                }
            };

            bool paused = false;
            bool fast = false;
            void ApplyTimeScale() => Time.timeScale = paused ? 0f : (fast ? 2f : 1f);

            hud.PausePressed += () =>
            {
                paused = !paused;
                ApplyTimeScale();
                hud.SetPaused(paused);
            };

            hud.SpeedPressed += () =>
            {
                fast = !fast;
                ApplyTimeScale();
                hud.SetFast(fast);
            };

            hud.RestartPressed += Restart;

            spawner.EnemyKilled += killed => economy.Add(killed.Reward);
            spawner.EnemyEscaped += escaped =>
            {
                economy.LoseLife(escaped.LivesCost);
                hud.ShowMessage("An enemy escaped");
            };

            waves.WaveStarted += wave =>
            {
                hud.ShowMessage("Wave " + wave);
                hud.SetStats(economy.Lives, economy.Money, wave);
            };

            waves.WaveCleared += wave =>
            {
                if (wave == 10) hud.ShowMessage("You survived wave 10!");
            };

            hud.AdminSpawnEnemiesPressed += count => waves.DebugSpawnWalkers(count);
            hud.AdminKillAllPressed += spawner.KillAll;
            hud.AdminDeleteTurretsPressed += build.DeleteAllTurrets;
            hud.AdminAddMoneyPressed += amount => economy.Add(amount);
            hud.AdminSetLivesPressed += lives => economy.SetLives(lives);
            hud.AdminSetNextWavePressed += wave =>
            {
                waves.DebugSetNextWave(wave);
                hud.SetStats(economy.Lives, economy.Money, waves.Wave);
            };
            hud.AdminFinishWavePressed += waves.DebugFinishWaveSpawn;

            economy.Changed += () =>
            {
                hud.SetStats(economy.Lives, economy.Money, waves.Wave);
                if (economy.IsGameOver)
                {
                    waves.StopForGameOver();
                    hud.ShowGameOver(waves.Wave);
                }
            };

            hud.SetStats(economy.Lives, economy.Money, 0);
            hud.SetPaused(false);
            hud.SetFast(false);
        }

        static void Restart()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }

        static void SetupLighting()
        {
            foreach (var light in FindObjectsByType<Light>())
            {
                if (light.type != LightType.Directional) continue;
                light.shadows = LightShadows.None; // locked decision: no shadows
                light.intensity = 1.1f;
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.66f, 0.7f);
            RenderSettings.fog = false;
        }
    }
}
