using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Towerslop.Turrets;

namespace Towerslop.UI
{
    /// <summary>
    /// Runtime-built touch UI: stats, pause/speed, turret buttons, selection
    /// panel, start-wave button, hints, toasts and the game-over overlay.
    /// Shows information and sends player actions; knows nothing about combat.
    /// </summary>
    public sealed class GameHud : MonoBehaviour
    {
        public event Action<TurretInfo> TurretButtonPressed;
        public event Action CancelPressed;
        public event Action DeletePressed;
        public event Action StartWavePressed;
        public event Action PausePressed;
        public event Action SpeedPressed;
        public event Action RestartPressed;

        public event Action<int> AdminSpawnEnemiesPressed;
        public event Action AdminKillAllPressed;
        public event Action AdminDeleteTurretsPressed;
        public event Action<int> AdminAddMoneyPressed;
        public event Action<int> AdminSetLivesPressed;
        public event Action<int> AdminSetNextWavePressed;
        public event Action AdminFinishWavePressed;

        static readonly Color PanelColor = new Color(0.05f, 0.07f, 0.11f, 0.88f);
        static readonly Color FrameIdle = new Color(0.14f, 0.16f, 0.21f, 1f);
        static readonly Color FrameActive = new Color(1f, 0.85f, 0.3f, 1f);
        static readonly Color SmallButtonColor = new Color(0.2f, 0.24f, 0.32f, 1f);
        static readonly Color StartWaveColor = new Color(0.24f, 0.62f, 0.33f, 1f);
        static readonly Color DeleteColor = new Color(0.78f, 0.24f, 0.2f, 1f);

        readonly Dictionary<TurretInfo, Image> _frames = new Dictionary<TurretInfo, Image>();
        readonly Dictionary<TurretInfo, Image> _fills = new Dictionary<TurretInfo, Image>();
        readonly List<RectTransform> _uiRects = new List<RectTransform>();

        Font _font;
        RectTransform _selectionPanel;
        GameObject _cancelButton;
        GameObject _gameOverPanel;
        GameObject _adminPanel;
        Text _stats;
        Text _hint;
        Text _toast;
        Text _selectionName;
        Text _selectionRange;
        Text _pauseLabel;
        Text _speedLabel;
        Text _gameOverSubtitle;
        float _toastHideTime;

        public void Build()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            EnsureEventSystem();

            var canvasGo = new GameObject("HUD Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildStats(canvasGo.transform);
            BuildTopRightButtons(canvasGo.transform);
            BuildBottomBar(canvasGo.transform);
            BuildSelectionPanel(canvasGo.transform);
            BuildStartWaveButton(canvasGo.transform);
            BuildHintAndToast(canvasGo.transform);
            BuildAdminPanel(canvasGo.transform);
            BuildGameOverPanel(canvasGo.transform);
        }

        /// <summary>True when a tap at this screen point lands on a HUD element.</summary>
        public bool IsScreenPointOverUi(Vector2 screenPosition)
        {
            for (int i = 0; i < _uiRects.Count; i++)
            {
                var rect = _uiRects[i];
                if (rect == null || !rect.gameObject.activeInHierarchy) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(rect, screenPosition, null)) return true;
            }
            return false;
        }

        public void SetHint(string text) => _hint.text = text;

        public void ShowMessage(string text)
        {
            _toast.text = text;
            var color = _toast.color;
            color.a = 1f;
            _toast.color = color;
            _toastHideTime = Time.unscaledTime + 1.5f;
        }

        public void SetStats(int lives, int money, int wave)
        {
            _stats.text =
                "<color=#FF8A80>Lives " + lives + "</color>    " +
                "<color=#FFD54A>$" + money + "</color>    " +
                "Wave " + wave;

            foreach (var pair in _fills)
            {
                var info = pair.Key;
                pair.Value.color = money >= info.Cost ? info.Color : Dim(info.Color);
            }
        }

        public void SetPaused(bool paused) => _pauseLabel.text = paused ? "Resume" : "Pause";

        public void SetFast(bool fast) => _speedLabel.text = fast ? "2x" : "1x";

        public void ShowGameOver(int waveReached)
        {
            _gameOverSubtitle.text = "Reached wave " + waveReached;
            _gameOverPanel.SetActive(true);
        }

        public void SetBuildMode(TurretInfo active)
        {
            foreach (var pair in _frames)
            {
                pair.Value.color = pair.Key == active ? FrameActive : FrameIdle;
            }
            _cancelButton.SetActive(active != null);
        }

        public void ShowSelection(TurretInfo info)
        {
            _selectionName.text = info.Name;
            _selectionRange.text = "Damage " + info.Damage.ToString("0.#") + "    Range " + info.Range.ToString("0.#");
            _selectionPanel.gameObject.SetActive(true);
        }

        public void HideSelection() => _selectionPanel.gameObject.SetActive(false);

        void Update()
        {
            if (_toast == null) return;
            var color = _toast.color;
            if (color.a <= 0f || Time.unscaledTime < _toastHideTime) return;
            color.a = Mathf.Max(0f, color.a - Time.unscaledDeltaTime * 2f);
            _toast.color = color;
        }

        void BuildStats(Transform parent)
        {
            _stats = MakeText(parent, "", 32, Color.white, TextAnchor.MiddleLeft);
            _stats.fontStyle = FontStyle.Bold;
            var rect = _stats.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(18f, -12f);
            rect.sizeDelta = new Vector2(1100f, 48f);
            AddOutline(_stats, 1.5f);
        }

        void BuildTopRightButtons(Transform parent)
        {
            var pause = MakeButton(parent, "Pause", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-16f, -16f), new Vector2(150f, 78f), SmallButtonColor, "Pause", 26,
                () => PausePressed?.Invoke());
            _pauseLabel = pause.GetComponentInChildren<Text>();
            _uiRects.Add(pause);

            var speed = MakeButton(parent, "Speed", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-178f, -16f), new Vector2(130f, 78f), SmallButtonColor, "1x", 26,
                () => SpeedPressed?.Invoke());
            _speedLabel = speed.GetComponentInChildren<Text>();
            _uiRects.Add(speed);

            var admin = MakeButton(parent, "Admin", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-324f, -16f), new Vector2(130f, 78f), SmallButtonColor, "Admin", 26,
                () => _adminPanel.SetActive(true));
            _uiRects.Add(admin);
        }

        void BuildBottomBar(Transform parent)
        {
            var bar = NewRect("BottomBar", parent);
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(0f, 170f);
            var background = bar.gameObject.AddComponent<Image>();
            background.color = PanelColor;
            _uiRects.Add(bar);

            var row = NewRect("TurretButtons", bar);
            row.anchorMin = new Vector2(0f, 0f);
            row.anchorMax = new Vector2(1f, 1f);
            row.offsetMin = new Vector2(16f, 12f);
            row.offsetMax = new Vector2(-196f, -12f); // leaves room for the Cancel button

            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            foreach (var info in TurretCatalog.Buildable)
            {
                var frame = NewRect("Turret " + info.Name, row);
                var frameImage = frame.gameObject.AddComponent<Image>();
                frameImage.color = FrameIdle;
                var button = frame.gameObject.AddComponent<Button>();
                button.targetGraphic = frameImage;
                var captured = info;
                button.onClick.AddListener(() => TurretButtonPressed?.Invoke(captured));

                var element = frame.gameObject.AddComponent<LayoutElement>();
                element.preferredWidth = 190f;
                element.preferredHeight = 146f;

                var fill = NewRect("Fill", frame);
                fill.anchorMin = Vector2.zero;
                fill.anchorMax = Vector2.one;
                fill.offsetMin = new Vector2(5f, 5f);
                fill.offsetMax = new Vector2(-5f, -5f);
                var fillImage = fill.gameObject.AddComponent<Image>();
                fillImage.color = info.Color;
                fillImage.raycastTarget = false;

                var label = MakeText(fill,
                    info.Name + "\n<color=#FFD54A>$" + info.Cost + "</color>",
                    24, Color.white, TextAnchor.MiddleCenter);
                label.fontStyle = FontStyle.Bold;

                _frames[info] = frameImage;
                _fills[info] = fillImage;
            }

            var cancel = MakeButton(bar, "Cancel", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-16f, 0f), new Vector2(164f, 120f), DeleteColor, "Cancel", 28,
                () => CancelPressed?.Invoke());
            _cancelButton = cancel.gameObject;
            _cancelButton.SetActive(false);
        }

        void BuildSelectionPanel(Transform parent)
        {
            var panel = NewRect("SelectionPanel", parent);
            panel.anchorMin = new Vector2(1f, 0f);
            panel.anchorMax = new Vector2(1f, 0f);
            panel.pivot = new Vector2(1f, 0f);
            panel.anchoredPosition = new Vector2(-16f, 300f);
            panel.sizeDelta = new Vector2(360f, 260f);
            var background = panel.gameObject.AddComponent<Image>();
            background.color = PanelColor;
            _selectionPanel = panel;
            _uiRects.Add(panel);

            _selectionName = MakeText(panel, "Turret", 32, Color.white, TextAnchor.MiddleCenter);
            _selectionName.fontStyle = FontStyle.Bold;
            var nameRect = _selectionName.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 1f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.pivot = new Vector2(0.5f, 1f);
            nameRect.anchoredPosition = new Vector2(0f, -16f);
            nameRect.sizeDelta = new Vector2(0f, 44f);

            _selectionRange = MakeText(panel, "", 24, new Color(0.8f, 0.84f, 0.9f), TextAnchor.MiddleCenter);
            var rangeRect = _selectionRange.rectTransform;
            rangeRect.anchorMin = new Vector2(0f, 1f);
            rangeRect.anchorMax = new Vector2(1f, 1f);
            rangeRect.pivot = new Vector2(0.5f, 1f);
            rangeRect.anchoredPosition = new Vector2(0f, -64f);
            rangeRect.sizeDelta = new Vector2(0f, 32f);

            MakeButton(panel, "Delete", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 14f), new Vector2(-28f, 84f), DeleteColor, "Delete", 30,
                () => DeletePressed?.Invoke());

            panel.gameObject.SetActive(false);
        }

        void BuildStartWaveButton(Transform parent)
        {
            var button = MakeButton(parent, "StartWave", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-16f, 186f), new Vector2(240f, 96f), StartWaveColor, "Start wave", 30,
                () => StartWavePressed?.Invoke());
            _uiRects.Add(button);
        }

        void BuildAdminPanel(Transform parent)
        {
            var overlay = NewRect("Admin", parent);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = Vector2.zero;
            overlay.offsetMax = Vector2.zero;
            var dim = overlay.gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.03f, 0.05f, 0.72f);
            _uiRects.Add(overlay);

            var panel = NewRect("AdminPanel", overlay);
            panel.anchorMin = new Vector2(0.5f, 0.5f);
            panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(980f, 720f);
            var background = panel.gameObject.AddComponent<Image>();
            background.color = new Color(0.06f, 0.08f, 0.13f, 0.98f);

            var title = MakeText(panel, "Admin / test tools", 32, Color.white, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -14f);
            titleRect.sizeDelta = new Vector2(-180f, 44f);

            MakeButton(panel, "Close", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-14f, -14f), new Vector2(72f, 62f), DeleteColor, "X", 30,
                () => _adminPanel.SetActive(false));

            var row0 = MakeAdminRow(panel, 0, "Enemies");
            AdminAction(row0, "Spawn 1", 150f, SmallButtonColor, () => AdminSpawnEnemiesPressed?.Invoke(1));
            AdminAction(row0, "Spawn 5", 150f, SmallButtonColor, () => AdminSpawnEnemiesPressed?.Invoke(5));
            AdminAction(row0, "Spawn 20", 160f, SmallButtonColor, () => AdminSpawnEnemiesPressed?.Invoke(20));
            AdminAction(row0, "Kill all", 160f, DeleteColor, () => AdminKillAllPressed?.Invoke());

            var row1 = MakeAdminRow(panel, 1, "Wave");
            AdminAction(row1, "Finish wave", 190f, SmallButtonColor, () => AdminFinishWavePressed?.Invoke());
            AdminAction(row1, "Next wave = 5", 190f, SmallButtonColor, () => AdminSetNextWavePressed?.Invoke(5));
            AdminAction(row1, "Next wave = 10", 200f, SmallButtonColor, () => AdminSetNextWavePressed?.Invoke(10));

            var row2 = MakeAdminRow(panel, 2, "Turrets");
            AdminAction(row2, "Delete all", 190f, DeleteColor, () => AdminDeleteTurretsPressed?.Invoke());

            var row3 = MakeAdminRow(panel, 3, "Money");
            AdminAction(row3, "+$100", 150f, SmallButtonColor, () => AdminAddMoneyPressed?.Invoke(100));
            AdminAction(row3, "+$500", 150f, SmallButtonColor, () => AdminAddMoneyPressed?.Invoke(500));

            var row4 = MakeAdminRow(panel, 4, "Lives");
            AdminAction(row4, "Lives = 1", 150f, SmallButtonColor, () => AdminSetLivesPressed?.Invoke(1));
            AdminAction(row4, "Lives = 5", 150f, SmallButtonColor, () => AdminSetLivesPressed?.Invoke(5));
            AdminAction(row4, "Lives = 20", 160f, SmallButtonColor, () => AdminSetLivesPressed?.Invoke(20));
            AdminAction(row4, "Lives = 0", 150f, DeleteColor, () => AdminSetLivesPressed?.Invoke(0));

            var note = MakeText(panel, "Changes apply to the live run immediately.", 20,
                new Color(0.65f, 0.7f, 0.78f), TextAnchor.MiddleCenter);
            var noteRect = note.rectTransform;
            noteRect.anchorMin = new Vector2(0f, 0f);
            noteRect.anchorMax = new Vector2(1f, 0f);
            noteRect.pivot = new Vector2(0.5f, 0f);
            noteRect.anchoredPosition = new Vector2(0f, 12f);
            noteRect.sizeDelta = new Vector2(0f, 28f);

            _adminPanel = overlay.gameObject;
            _adminPanel.SetActive(false);
        }

        RectTransform MakeAdminRow(Transform panel, int index, string label)
        {
            var row = NewRect("Row " + index, panel);
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, -(72f + index * 106f));
            row.sizeDelta = new Vector2(-32f, 92f);

            var rowLabel = MakeText(row, label, 26, new Color(0.78f, 0.82f, 0.9f), TextAnchor.MiddleLeft);
            rowLabel.fontStyle = FontStyle.Bold;
            var labelRect = rowLabel.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(0f, 1f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            labelRect.sizeDelta = new Vector2(200f, 0f);
            labelRect.anchoredPosition = Vector2.zero;

            var buttons = NewRect("Buttons", row);
            buttons.anchorMin = Vector2.zero;
            buttons.anchorMax = Vector2.one;
            buttons.offsetMin = new Vector2(204f, 4f);
            buttons.offsetMax = new Vector2(0f, -4f);

            var layout = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            return buttons;
        }

        void AdminAction(RectTransform buttonsRow, string label, float width, Color color, Action action)
        {
            var rect = MakeButton(buttonsRow, label, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(width, 84f), color, label, 24, action);
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = 84f;
        }

        void BuildHintAndToast(Transform parent)
        {
            _hint = MakeText(parent, "", 28, new Color(1f, 1f, 1f, 0.95f), TextAnchor.MiddleCenter);
            var hintRect = _hint.rectTransform;
            hintRect.anchorMin = new Vector2(0.5f, 0f);
            hintRect.anchorMax = new Vector2(0.5f, 0f);
            hintRect.pivot = new Vector2(0.5f, 0f);
            hintRect.anchoredPosition = new Vector2(0f, 182f);
            hintRect.sizeDelta = new Vector2(1400f, 44f);
            AddOutline(_hint, 1.5f);

            _toast = MakeText(parent, "", 34, new Color(1f, 0.86f, 0.3f, 0f), TextAnchor.MiddleCenter);
            _toast.fontStyle = FontStyle.Bold;
            var toastRect = _toast.rectTransform;
            toastRect.anchorMin = new Vector2(0.5f, 1f);
            toastRect.anchorMax = new Vector2(0.5f, 1f);
            toastRect.pivot = new Vector2(0.5f, 1f);
            toastRect.anchoredPosition = new Vector2(0f, -30f);
            toastRect.sizeDelta = new Vector2(1400f, 52f);
            AddOutline(_toast, 2f);
        }

        void BuildGameOverPanel(Transform parent)
        {
            var panel = NewRect("GameOver", parent);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            var background = panel.gameObject.AddComponent<Image>();
            background.color = new Color(0.02f, 0.03f, 0.05f, 0.82f);
            _uiRects.Add(panel);

            var title = MakeText(panel, "Game over", 84, new Color(1f, 0.42f, 0.38f), TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0.5f, 0.5f);
            titleRect.anchorMax = new Vector2(0.5f, 0.5f);
            titleRect.pivot = new Vector2(0.5f, 0.5f);
            titleRect.anchoredPosition = new Vector2(0f, 120f);
            titleRect.sizeDelta = new Vector2(1200f, 110f);
            AddOutline(title, 2f);

            _gameOverSubtitle = MakeText(panel, "", 36, new Color(0.85f, 0.88f, 0.92f), TextAnchor.MiddleCenter);
            var subtitleRect = _gameOverSubtitle.rectTransform;
            subtitleRect.anchorMin = new Vector2(0.5f, 0.5f);
            subtitleRect.anchorMax = new Vector2(0.5f, 0.5f);
            subtitleRect.pivot = new Vector2(0.5f, 0.5f);
            subtitleRect.anchoredPosition = new Vector2(0f, 30f);
            subtitleRect.sizeDelta = new Vector2(1200f, 50f);

            MakeButton(panel, "Restart", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -80f), new Vector2(320f, 100f), StartWaveColor, "Restart", 34,
                () => RestartPressed?.Invoke());

            _gameOverPanel = panel.gameObject;
            _gameOverPanel.SetActive(false);
        }

        void AddOutline(Text text, float distance)
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(distance, -distance);
        }

        void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        static Color Dim(Color color) => new Color(color.r * 0.42f, color.g * 0.42f, color.b * 0.42f, 1f);

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        RectTransform MakeButton(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 position, Vector2 size, Color color, string labelText, int fontSize, Action onClick)
        {
            var rect = NewRect(name, parent);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick());

            var label = MakeText(rect, labelText, fontSize, Color.white, TextAnchor.MiddleCenter);
            label.fontStyle = FontStyle.Bold;
            return rect;
        }

        Text MakeText(Transform parent, string text, int size, Color color, TextAnchor alignment)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var label = go.AddComponent<Text>();
            label.font = _font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }
    }
}
