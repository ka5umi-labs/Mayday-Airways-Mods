using System;
using System.Collections.Generic;
using Mayday.Mods.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mayday.CabinTriageHUD
{
    internal sealed class TriageHudController : IDisposable
    {
        private const float PollInterval = 0.20f;
        private const float PanelWidth = 340f;
        private const float HeaderHeight = 32f;
        private const float RowHeight = 26f;
        private const float FooterHeight = 20f;
        private const float Padding = 8f;
        private const int MaxPoolRows = 20;

        private readonly IModLogger _log;
        private readonly IModConfig _rawConfig;
        private readonly TriageConfig _cfg;
        private readonly TriageCollector _collector = new TriageCollector();
        private readonly List<TriageItem> _items = new List<TriageItem>(32);

        private bool _visible;
        private bool _collapsed;
        private float _nextPollAt;

        private Canvas _canvas;
        private RectTransform _rootPanel;
        private Image _rootBg;
        private Image _headerBar;
        private TextMeshProUGUI _headerTitle;
        private TextMeshProUGUI _headerStats;
        private TextMeshProUGUI _emptyLabel;
        private TextMeshProUGUI _footerLabel;

        private readonly RowView[] _rows = new RowView[MaxPoolRows];

        private sealed class RowView
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image Strip;
            public Image RowBg;
            public TextMeshProUGUI Badge;
            public TextMeshProUGUI Label;
            public TextMeshProUGUI Timer;
        }

        public TriageHudController(IModLogger log, IModConfig config)
        {
            _log = log;
            _rawConfig = config;
            _cfg = new TriageConfig(config);
        }

        public void Initialize()
        {
            _visible = _cfg.Enabled.Value;
            _collapsed = _cfg.StartCollapsed.Value;
            _log.Info($"{ModInfo.Name} v{ModInfo.Version} initialized. Toggle={_cfg.ToggleHudKey.Value}, Fold={_cfg.CollapseKey.Value}");
        }

        public void OnSceneChanged()
        {
            _collector.ResetEstimators();
        }

        public void Update()
        {
            if (ModInput.WasKeyPressedThisFrame(_cfg.ToggleHudKey.Value))
            {
                _visible = !_visible;
                _cfg.Enabled.Value = _visible;
                _rawConfig.Save();
                var gsNow = GameState.Instance;
                _log.Info($"Toggle HUD -> visible={_visible}, inGameplay={UIState.InGameplay}, anyModal={UIState.AnyModal}, phase={(gsNow != null ? gsNow.Phase.ToString() : "null")}, items={_items.Count}");
            }

            if (ModInput.WasKeyPressedThisFrame(_cfg.CollapseKey.Value))
            {
                _collapsed = !_collapsed;
                _cfg.StartCollapsed.Value = _collapsed;
                _rawConfig.Save();
                _nextPollAt = 0f;
                _log.Info($"Fold HUD -> collapsed={_collapsed}");
            }

            if (!ShouldRenderNow())
            {
                if (_canvas != null && _canvas.gameObject.activeSelf)
                    _canvas.gameObject.SetActive(false);
                return;
            }

            EnsureUi();
            if (_canvas == null)
                return;

            float now = Time.unscaledTime;
            if (now >= _nextPollAt)
            {
                _nextPollAt = now + PollInterval;
                bool zh = ModLanguage.IsChinese(_cfg.Language.Value);
                _collector.Collect(_cfg, zh, _items);
                RefreshUi(zh);
            }

            // Subtle pulse on header bar when critical emergencies exist
            if (_headerBar != null)
            {
                if (_collector.CriticalCount > 0)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(now * 6.5f);
                    _headerBar.color = Color.Lerp(
                        new Color(0.55f, 0.12f, 0.12f, 0.95f),
                        new Color(0.86f, 0.18f, 0.16f, 0.98f),
                        pulse);
                }
                else if (_collector.HighCount > 0)
                {
                    _headerBar.color = new Color(0.56f, 0.34f, 0.08f, 0.94f);
                }
                else
                {
                    _headerBar.color = new Color(0.11f, 0.16f, 0.22f, 0.94f);
                }
            }
        }

        private bool ShouldRenderNow()
        {
            if (!_visible)
                return false;

            if (!UIState.InGameplay || UIState.AnyModal)
                return false;

            var gs = GameState.Instance;
            if (gs == null)
                return false;

            if (gs.Phase == GamePhase.Flight)
                return true;

            if ((gs.Phase == GamePhase.Ground || gs.Phase == GamePhase.PreShift) && _cfg.ShowOnGround.Value)
                return true;

            return false;
        }

        private void EnsureUi()
        {
            if (_canvas != null)
                return;

            // Wait until TMP font is available in the scene
            if (UguiHudKit.ResolveGameFont() == null)
                return;

            _canvas = UguiHudKit.CreateOverlayCanvas("Mayday_CabinTriageHUD_Canvas", 480);

            _rootBg = UguiHudKit.CreatePanel("TriageRoot", _canvas.transform, new Color(0.06f, 0.08f, 0.11f, 0.78f));
            _rootPanel = _rootBg.rectTransform;
            _rootPanel.sizeDelta = new Vector2(PanelWidth, HeaderHeight + FooterHeight + Padding);

            // Header bar
            _headerBar = UguiHudKit.CreatePanel("HeaderBar", _rootPanel, new Color(0.11f, 0.16f, 0.22f, 0.94f));
            var hrt = _headerBar.rectTransform;
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.anchoredPosition = Vector2.zero;
            hrt.sizeDelta = new Vector2(0f, HeaderHeight);

            _headerTitle = UguiHudKit.CreateText("HeaderTitle", hrt, 14f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            var htrt = _headerTitle.rectTransform;
            htrt.anchorMin = new Vector2(0f, 0f);
            htrt.anchorMax = new Vector2(0.68f, 1f);
            htrt.offsetMin = new Vector2(10f, 0f);
            htrt.offsetMax = new Vector2(0f, 0f);

            _headerStats = UguiHudKit.CreateText("HeaderStats", hrt, 13f, new Color(0.92f, 0.95f, 0.98f, 1f), TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            var hsrt = _headerStats.rectTransform;
            hsrt.anchorMin = new Vector2(0.65f, 0f);
            hsrt.anchorMax = new Vector2(1f, 1f);
            hsrt.offsetMin = new Vector2(0f, 0f);
            hsrt.offsetMax = new Vector2(-10f, 0f);

            // Row pool
            for (int i = 0; i < MaxPoolRows; i++)
            {
                var bg = UguiHudKit.CreatePanel($"Row_{i}", _rootPanel, new Color(1f, 1f, 1f, 0.045f));
                var rrt = bg.rectTransform;
                rrt.anchorMin = new Vector2(0f, 1f);
                rrt.anchorMax = new Vector2(1f, 1f);
                rrt.pivot = new Vector2(0.5f, 1f);
                rrt.sizeDelta = new Vector2(-Padding * 2f, RowHeight - 2f);

                var strip = UguiHudKit.CreatePanel("Strip", rrt, Color.white);
                var srt = strip.rectTransform;
                srt.anchorMin = new Vector2(0f, 0f);
                srt.anchorMax = new Vector2(0f, 1f);
                srt.pivot = new Vector2(0f, 0.5f);
                srt.anchoredPosition = Vector2.zero;
                srt.sizeDelta = new Vector2(4f, 0f);

                var badge = UguiHudKit.CreateText("Badge", rrt, 12.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
                var brt = badge.rectTransform;
                brt.anchorMin = new Vector2(0f, 0f);
                brt.anchorMax = new Vector2(0f, 1f);
                brt.pivot = new Vector2(0f, 0.5f);
                brt.anchoredPosition = new Vector2(8f, 0f);
                brt.sizeDelta = new Vector2(46f, 0f);

                var label = UguiHudKit.CreateText("Label", rrt, 13f, new Color(0.95f, 0.96f, 0.98f, 1f), TextAlignmentOptions.MidlineLeft);
                var lrt = label.rectTransform;
                lrt.anchorMin = new Vector2(0f, 0f);
                lrt.anchorMax = new Vector2(1f, 1f);
                lrt.offsetMin = new Vector2(60f, 0f);
                lrt.offsetMax = new Vector2(-58f, 0f);

                var timer = UguiHudKit.CreateText("Timer", rrt, 13f, Color.white, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
                var trt = timer.rectTransform;
                trt.anchorMin = new Vector2(1f, 0f);
                trt.anchorMax = new Vector2(1f, 1f);
                trt.pivot = new Vector2(1f, 0.5f);
                trt.anchoredPosition = new Vector2(-8f, 0f);
                trt.sizeDelta = new Vector2(52f, 0f);

                bg.gameObject.SetActive(false);

                _rows[i] = new RowView
                {
                    Root = bg.gameObject,
                    Rect = rrt,
                    Strip = strip,
                    RowBg = bg,
                    Badge = badge,
                    Label = label,
                    Timer = timer
                };
            }

            // Empty status label
            _emptyLabel = UguiHudKit.CreateText("EmptyLabel", _rootPanel, 13f, new Color(0.65f, 0.78f, 0.72f, 0.95f), TextAlignmentOptions.Center);
            var ert = _emptyLabel.rectTransform;
            ert.anchorMin = new Vector2(0f, 1f);
            ert.anchorMax = new Vector2(1f, 1f);
            ert.pivot = new Vector2(0.5f, 1f);
            ert.anchoredPosition = new Vector2(0f, -(HeaderHeight + 4f));
            ert.sizeDelta = new Vector2(-Padding * 2f, RowHeight);

            // Footer hint
            _footerLabel = UguiHudKit.CreateText("FooterLabel", _rootPanel, 11f, new Color(0.65f, 0.70f, 0.76f, 0.85f), TextAlignmentOptions.MidlineRight);
            var frt = _footerLabel.rectTransform;
            frt.anchorMin = new Vector2(0f, 0f);
            frt.anchorMax = new Vector2(1f, 0f);
            frt.pivot = new Vector2(0.5f, 0f);
            frt.anchoredPosition = new Vector2(0f, 2f);
            frt.sizeDelta = new Vector2(-16f, FooterHeight);
        }

        private void RefreshUi(bool zh)
        {
            if (_cfg.HideWhenEmpty.Value && _items.Count == 0)
            {
                if (_canvas.gameObject.activeSelf)
                    _canvas.gameObject.SetActive(false);
                return;
            }

            if (!_canvas.gameObject.activeSelf)
                _canvas.gameObject.SetActive(true);

            ApplyLayout();

            float alpha = Mathf.Clamp(_cfg.BackgroundAlpha.Value, 0.2f, 1.0f);
            _rootBg.color = new Color(0.06f, 0.08f, 0.11f, alpha);

            _headerTitle.text = TriageStrings.HeaderTitle(zh);
            _headerStats.text = _collector.CriticalCount > 0
                ? $"!{_collector.CriticalCount}  |  {_items.Count}"
                : $"{_items.Count}";

            if (_collapsed)
            {
                for (int i = 0; i < MaxPoolRows; i++)
                    _rows[i].Root.SetActive(false);

                _emptyLabel.gameObject.SetActive(false);
                _footerLabel.gameObject.SetActive(false);
                _rootPanel.sizeDelta = new Vector2(220f, HeaderHeight);
                return;
            }

            int maxShown = Mathf.Clamp(_cfg.MaxVisibleItems.Value, 3, MaxPoolRows);
            int shownCount = Mathf.Min(_items.Count, maxShown);

            for (int i = 0; i < MaxPoolRows; i++)
            {
                if (i < shownCount)
                {
                    var item = _items[i];
                    var row = _rows[i];
                    row.Root.SetActive(true);
                    row.Rect.anchoredPosition = new Vector2(0f, -(HeaderHeight + 4f + i * RowHeight));
                    row.Strip.color = item.AccentColor;
                    row.RowBg.color = item.Severity == TriageSeverity.Critical
                        ? new Color(0.55f, 0.12f, 0.12f, 0.34f)
                        : new Color(1f, 1f, 1f, (i % 2 == 0) ? 0.055f : 0.025f);
                    row.Badge.color = item.AccentColor;
                    row.Badge.text = item.Badge;
                    row.Label.text = item.Label;
                    row.Timer.color = item.AccentColor;
                    row.Timer.text = item.TimerText;
                }
                else
                {
                    _rows[i].Root.SetActive(false);
                }
            }

            bool empty = shownCount == 0;
            _emptyLabel.gameObject.SetActive(empty);
            if (empty)
                _emptyLabel.text = TriageStrings.AllClear(zh);

            _footerLabel.gameObject.SetActive(true);
            int extra = _items.Count - shownCount;
            _footerLabel.text = extra > 0
                ? TriageStrings.MoreItems(zh, extra)
                : TriageStrings.HintKeys(zh, _cfg.ToggleHudKey.Value, _cfg.CollapseKey.Value);

            float bodyHeight = empty ? RowHeight : (shownCount * RowHeight);
            _rootPanel.sizeDelta = new Vector2(PanelWidth, HeaderHeight + 6f + bodyHeight + FooterHeight + 4f);
        }

        private void ApplyLayout()
        {
            float scale = Mathf.Clamp(_cfg.Scale.Value, 0.7f, 1.5f);
            _rootPanel.localScale = new Vector3(scale, scale, 1f);

            string anchor = (_cfg.Anchor.Value ?? "TopRight").Trim();
            float ox = _cfg.OffsetX.Value;
            float oy = _cfg.OffsetY.Value;

            // On Ground / PreShift, the vanilla Day + Money card occupies TopRight (~124px tall).
            // Automatically shift downward below it, then glide back up in Flight once Money hides.
            var gs = GameState.Instance;
            bool groundTopRightAvoid = anchor.Equals("TopRight", StringComparison.OrdinalIgnoreCase)
                && gs != null
                && gs.Phase != GamePhase.Flight;
            if (groundTopRightAvoid)
                oy += 126f;

            if (anchor.Equals("TopLeft", StringComparison.OrdinalIgnoreCase))
            {
                _rootPanel.anchorMin = new Vector2(0f, 1f);
                _rootPanel.anchorMax = new Vector2(0f, 1f);
                _rootPanel.pivot = new Vector2(0f, 1f);
                _rootPanel.anchoredPosition = new Vector2(ox, -oy);
            }
            else if (anchor.Equals("BottomLeft", StringComparison.OrdinalIgnoreCase))
            {
                _rootPanel.anchorMin = new Vector2(0f, 0f);
                _rootPanel.anchorMax = new Vector2(0f, 0f);
                _rootPanel.pivot = new Vector2(0f, 0f);
                _rootPanel.anchoredPosition = new Vector2(ox, oy);
            }
            else if (anchor.Equals("BottomRight", StringComparison.OrdinalIgnoreCase))
            {
                _rootPanel.anchorMin = new Vector2(1f, 0f);
                _rootPanel.anchorMax = new Vector2(1f, 0f);
                _rootPanel.pivot = new Vector2(1f, 0f);
                _rootPanel.anchoredPosition = new Vector2(-ox, oy);
            }
            else
            {
                _rootPanel.anchorMin = new Vector2(1f, 1f);
                _rootPanel.anchorMax = new Vector2(1f, 1f);
                _rootPanel.pivot = new Vector2(1f, 1f);
                _rootPanel.anchoredPosition = new Vector2(-ox, -oy);
            }
        }

        public void Dispose()
        {
            if (_canvas != null)
            {
                UnityEngine.Object.Destroy(_canvas.gameObject);
                _canvas = null;
            }
        }
    }
}
