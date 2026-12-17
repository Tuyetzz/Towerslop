using UnityEngine;
using UnityEngine.Rendering;
using Towerslop.Building;
using Towerslop.CameraControl;
using Towerslop.Input;
using Towerslop.Map;
using Towerslop.UI;

namespace Towerslop
{
    /// <summary>
    /// Creates the whole game after the scene loads, so the scene stays empty
    /// and everything is built from code for the prototype phase.
    /// </summary>
    public sealed class GameRoot : MonoBehaviour
    {
        static GameRoot _created;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (_created != null) return;
            var go = new GameObject("Towerslop");
            _created = go.AddComponent<GameRoot>();
        }

        void Awake()
        {
            if (_created == null) _created = this;

            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            SetupLighting();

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

            var input = gameObject.AddComponent<TouchInput>();
            input.IsOverUi = hud.IsScreenPointOverUi;

            var build = gameObject.AddComponent<BuildController>();
            build.Init(grid, view, hud, cam);

            input.Tap += build.OnTap;
            input.Hover += build.OnHover;
            input.Drag += rig.OnDrag;
            input.Pinch += rig.OnPinch;
            input.Scroll += rig.OnScroll;

            hud.TurretButtonPressed += build.ToggleBuildType;
            hud.CancelPressed += build.CancelBuild;
            hud.DeletePressed += build.DeleteSelected;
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
