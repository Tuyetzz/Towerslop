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
    /// Runtime-built touch UI: turret buttons, selection panel with Delete, hints.
    /// Shows information and sends player actions; knows nothing about combat.
    /// </summary>
    public sealed class GameHud : MonoBehaviour
    {
        public event Action<TurretInfo> TurretButtonPressed;
        public event Action CancelPressed;
        public event Action DeletePressed;

        static readonly Color PanelColor = new Color(0.05f, 0.07f, 0.11f, 0.88f);
        static readonly Color FrameIdle = new Color(0.14f, 0.16f, 0.21f, 1f);
        static readonly Color FrameActive = new Color(1f, 0.85f, 0.3f, 1f);

        readonly Dictionary<TurretInfo, Image> _frames = new Dictionary<TurretInfo, Image>();
        Font _font;
        RectTransform _bottomBar;
        RectTransform _selectionPanel;
        GameObject _cancelButton;
        Text _hint;
        Text _toast;
        Text _selectionName;
        Text _selectionRange;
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

            BuildBottomBar(canvasGo.transform);
            BuildSelectionPanel(canvasGo.transform);
            BuildHintAndToast(canvasGo.transform);
        }

        /// <summary>True when a tap at this screen point lands on a HUD element.</summary>
        public bool IsScreenPointOverUi(Vector2 screenPosition)
        {
            if (_bottomBar != null &&
                RectTransformUtility.RectangleContainsScreenPoint(_bottomBar, screenPosition, null))
            {
                return true;
            }

            if (_selectionPanel != null && _selectionPanel.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(_selectionPanel, screenPosition, null))
            {
                return true;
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
            _selectionRange.text = "Range: " + info.Range.ToString("0.#") + " squares";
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
            _bottomBar = bar;

            var row = NewRect("TurretButtons", bar);
            row.anchorMin = new Vector2(0f, 0f);
            row.anchorMax = new Vector2(1f, 1f);
            row.offsetMin = new Vector2(16f, 12f);
            row.offsetMax = new Vector2(-196f, -12f); // leaves room for the Cancel button

            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            foreach (var info in TurretCatalog.All)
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
            }

            var cancel = NewRect("Cancel", bar);
            cancel.anchorMin = new Vector2(1f, 0.5f);
            cancel.anchorMax = new Vector2(1f, 0.5f);
            cancel.pivot = new Vector2(1f, 0.5f);
            cancel.anchoredPosition = new Vector2(-16f, 0f);
            cancel.sizeDelta = new Vector2(164f, 120f);
            var cancelImage = cancel.gameObject.AddComponent<Image>();
            cancelImage.color = new Color(0.55f, 0.18f, 0.18f, 1f);
            var cancelButton = cancel.gameObject.AddComponent<Button>();
            cancelButton.targetGraphic = cancelImage;
            cancelButton.onClick.AddListener(() => CancelPressed?.Invoke());
            var cancelLabel = MakeText(cancel, "Cancel", 28, Color.white, TextAnchor.MiddleCenter);
            cancelLabel.fontStyle = FontStyle.Bold;
            _cancelButton = cancel.gameObject;
            _cancelButton.SetActive(false);
        }

        void BuildSelectionPanel(Transform parent)
        {
            var panel = NewRect("SelectionPanel", parent);
            panel.anchorMin = new Vector2(1f, 0f);
            panel.anchorMax = new Vector2(1f, 0f);
            panel.pivot = new Vector2(1f, 0f);
            panel.anchoredPosition = new Vector2(-16f, 190f);
            panel.sizeDelta = new Vector2(360f, 260f);
            var background = panel.gameObject.AddComponent<Image>();
            background.color = PanelColor;
            _selectionPanel = panel;

            _selectionName = MakeText(panel, "Turret", 32, Color.white, TextAnchor.MiddleCenter);
            _selectionName.fontStyle = FontStyle.Bold;
            var nameRect = _selectionName.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 1f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.pivot = new Vector2(0.5f, 1f);
            nameRect.anchoredPosition = new Vector2(0f, -16f);
            nameRect.sizeDelta = new Vector2(0f, 44f);

            _selectionRange = MakeText(panel, "Range", 24, new Color(0.8f, 0.84f, 0.9f), TextAnchor.MiddleCenter);
            var rangeRect = _selectionRange.rectTransform;
            rangeRect.anchorMin = new Vector2(0f, 1f);
            rangeRect.anchorMax = new Vector2(1f, 1f);
            rangeRect.pivot = new Vector2(0.5f, 1f);
            rangeRect.anchoredPosition = new Vector2(0f, -64f);
            rangeRect.sizeDelta = new Vector2(0f, 32f);

            var delete = NewRect("Delete", panel);
            delete.anchorMin = new Vector2(0f, 0f);
            delete.anchorMax = new Vector2(1f, 0f);
            delete.pivot = new Vector2(0.5f, 0f);
            delete.anchoredPosition = new Vector2(0f, 14f);
            delete.sizeDelta = new Vector2(-28f, 84f);
            var deleteImage = delete.gameObject.AddComponent<Image>();
            deleteImage.color = new Color(0.78f, 0.24f, 0.2f, 1f);
            var deleteButton = delete.gameObject.AddComponent<Button>();
            deleteButton.targetGraphic = deleteImage;
            deleteButton.onClick.AddListener(() => DeletePressed?.Invoke());
            var deleteLabel = MakeText(delete, "Delete", 30, Color.white, TextAnchor.MiddleCenter);
            deleteLabel.fontStyle = FontStyle.Bold;

            panel.gameObject.SetActive(false);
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

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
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
