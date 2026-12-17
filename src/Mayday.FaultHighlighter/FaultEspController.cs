using System;
using System.Collections.Generic;
using Mayday.Mods.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mayday.FaultHighlighter
{
    internal sealed class FaultEspController : IDisposable
    {
        private const float PollInterval = 0.15f;
        private const int MaxPoolMarkers = 24;
        private const float EdgeMarginPx = 56f;

        private readonly IModLogger _log;
        private readonly IModConfig _rawConfig;
        private readonly FaultConfig _cfg;
        private readonly FaultCollector _collector = new FaultCollector();
        private readonly List<FaultTarget> _targets = new List<FaultTarget>(32);

        private bool _enabled;
        private float _nextPollAt;

        private Canvas _canvas;
        private RectTransform _canvasRect;
        private readonly MarkerView[] _pool = new MarkerView[MaxPoolMarkers];

        private sealed class MarkerView
        {
            public GameObject Root;
            public RectTransform Rect;
            public CanvasGroup Group;
            public RectTransform Diamond;
            public Image DiamondImg;
            public Image CoreDot;
            public RectTransform ArrowRoot;
            public TextMeshProUGUI ArrowGlyph;
            public Image PillBg;
            public Image PillAccent;
            public TextMeshProUGUI Label;
        }

        public FaultEspController(IModLogger log, IModConfig config)
        {
            _log = log;
            _rawConfig = config;
            _cfg = new FaultConfig(config);
        }

        public void Initialize()
        {
            _enabled = _cfg.Enabled.Value;
            _log.Info($"{ModInfo.Name} v{ModInfo.Version} initialized. Toggle={_cfg.ToggleKey.Value}");
        }

        public void LateUpdate()
        {
            if (ModInput.WasKeyPressedThisFrame(_cfg.ToggleKey.Value))
            {
                _enabled = !_enabled;
                _cfg.Enabled.Value = _enabled;
                _rawConfig.Save();
                var gsNow = GameState.Instance;
                var camNow = ResolveCamera();
                _log.Info($"Toggle ESP -> enabled={_enabled}, inGameplay={UIState.InGameplay}, anyModal={UIState.AnyModal}, phase={(gsNow != null ? gsNow.Phase.ToString() : "null")}, cam={(camNow != null ? camNow.name : "null")}, targets={_targets.Count}");
            }

            if (ModInput.WasKeyPressedThisFrame(_cfg.CriticalOnlyKey.Value))
            {
                _cfg.CriticalOnly.Value = !_cfg.CriticalOnly.Value;
                _rawConfig.Save();
                _nextPollAt = 0f;
            }

            if (!ShouldRenderNow(out var cam, out bool inFlight))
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
                _collector.Collect(_cfg, zh, inFlight, cam.transform.position, _targets);
            }

            if (_targets.Count == 0)
            {
                if (_canvas.gameObject.activeSelf)
                    _canvas.gameObject.SetActive(false);
                return;
            }

            if (!_canvas.gameObject.activeSelf)
                _canvas.gameObject.SetActive(true);

            RenderMarkers(cam, now);
        }

        private bool ShouldRenderNow(out Camera cam, out bool inFlight)
        {
            cam = null;
            inFlight = false;

            if (!_enabled)
                return false;

            if (!UIState.InGameplay || UIState.AnyModal)
                return false;

            var gs = GameState.Instance;
            if (gs == null)
                return false;

            inFlight = gs.Phase == GamePhase.Flight;
            bool onGround = gs.Phase == GamePhase.Ground || gs.Phase == GamePhase.PreShift;
            if (!inFlight && !(onGround && _cfg.ShowOnGround.Value))
                return false;

            cam = ResolveCamera();
            return cam != null;
        }

        private static Camera ResolveCamera()
        {
            var cam = Camera.main;
            if (cam != null && cam.isActiveAndEnabled)
                return cam;

            var all = Camera.allCameras;
            if (all != null)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].isActiveAndEnabled)
                        return all[i];
                }
            }

            return cam;
        }

        private void EnsureUi()
        {
            if (_canvas != null)
                return;

            if (UguiHudKit.ResolveGameFont() == null)
                return;

            // Sorting order below CabinTriageHUD (480) so HUD panels remain cleanly on top
            _canvas = UguiHudKit.CreateOverlayCanvas("Mayday_FaultHighlighter_Canvas", 420);
            _canvasRect = _canvas.GetComponent<RectTransform>();

            for (int i = 0; i < MaxPoolMarkers; i++)
            {
                var rootGo = new GameObject($"FaultMarker_{i}");
                rootGo.transform.SetParent(_canvas.transform, false);
                var rootRt = rootGo.AddComponent<RectTransform>();
                rootRt.anchorMin = new Vector2(0.5f, 0.5f);
                rootRt.anchorMax = new Vector2(0.5f, 0.5f);
                rootRt.pivot = new Vector2(0.5f, 0.5f);
                rootRt.sizeDelta = new Vector2(180f, 52f);

                var group = rootGo.AddComponent<CanvasGroup>();
                group.interactable = false;
                group.blocksRaycasts = false;

                // Rotated diamond reticle centered on the 3D fault point
                var diamondImg = UguiHudKit.CreatePanel("Diamond", rootRt, Color.red);
                var drt = diamondImg.rectTransform;
                drt.anchorMin = new Vector2(0.5f, 0.5f);
                drt.anchorMax = new Vector2(0.5f, 0.5f);
                drt.pivot = new Vector2(0.5f, 0.5f);
                drt.anchoredPosition = Vector2.zero;
                drt.sizeDelta = new Vector2(14f, 14f);
                drt.localRotation = Quaternion.Euler(0f, 0f, 45f);

                var coreDot = UguiHudKit.CreatePanel("CoreDot", drt, new Color(0.05f, 0.07f, 0.10f, 0.95f));
                var crt = coreDot.rectTransform;
                crt.anchorMin = new Vector2(0.5f, 0.5f);
                crt.anchorMax = new Vector2(0.5f, 0.5f);
                crt.pivot = new Vector2(0.5f, 0.5f);
                crt.anchoredPosition = Vector2.zero;
                crt.sizeDelta = new Vector2(6f, 6f);

                // Off-screen directional arrow (shown only when target is off-screen)
                var arrowGo = new GameObject("Arrow");
                arrowGo.transform.SetParent(rootRt, false);
                var arrowRt = arrowGo.AddComponent<RectTransform>();
                arrowRt.anchorMin = new Vector2(0.5f, 0.5f);
                arrowRt.anchorMax = new Vector2(0.5f, 0.5f);
                arrowRt.pivot = new Vector2(0.5f, 0.5f);
                arrowRt.anchoredPosition = Vector2.zero;
                arrowRt.sizeDelta = new Vector2(24f, 24f);

                var arrowTxt = UguiHudKit.CreateText("Glyph", arrowRt, 18f, Color.red, TextAlignmentOptions.Center, FontStyles.Bold);
                arrowTxt.text = "^";
                var agrt = arrowTxt.rectTransform;
                agrt.anchorMin = Vector2.zero;
                agrt.anchorMax = Vector2.one;
                agrt.offsetMin = Vector2.zero;
                agrt.offsetMax = Vector2.zero;

                // Compact pill label sitting directly above the reticle
                var pillBg = UguiHudKit.CreatePanel("PillBg", rootRt, new Color(0.06f, 0.08f, 0.11f, 0.82f));
                var prt = pillBg.rectTransform;
                prt.anchorMin = new Vector2(0.5f, 0.5f);
                prt.anchorMax = new Vector2(0.5f, 0.5f);
                prt.pivot = new Vector2(0.5f, 0f);
                prt.anchoredPosition = new Vector2(0f, 13f);
                prt.sizeDelta = new Vector2(184f, 22f);

                var pillAccent = UguiHudKit.CreatePanel("Accent", prt, Color.red);
                var part = pillAccent.rectTransform;
                part.anchorMin = new Vector2(0f, 0f);
                part.anchorMax = new Vector2(0f, 1f);
                part.pivot = new Vector2(0f, 0.5f);
                part.anchoredPosition = Vector2.zero;
                part.sizeDelta = new Vector2(4f, 0f);

                var label = UguiHudKit.CreateText("Label", prt, 12f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                var lrt = label.rectTransform;
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = new Vector2(8f, 0f);
                lrt.offsetMax = new Vector2(-6f, 0f);

                rootGo.SetActive(false);

                _pool[i] = new MarkerView
                {
                    Root = rootGo,
                    Rect = rootRt,
                    Group = group,
                    Diamond = drt,
                    DiamondImg = diamondImg,
                    CoreDot = coreDot,
                    ArrowRoot = arrowRt,
                    ArrowGlyph = arrowTxt,
                    PillBg = pillBg,
                    PillAccent = pillAccent,
                    Label = label
                };
            }
        }

        private void RenderMarkers(Camera cam, float now)
        {
            int maxShown = Mathf.Clamp(_cfg.MaxMarkers.Value, 4, MaxPoolMarkers);
            int count = Mathf.Min(_targets.Count, maxShown);
            bool showOffscreen = _cfg.ShowOffscreenArrows.Value;
            bool showDist = _cfg.ShowDistance.Value;
            float baseScale = Mathf.Clamp(_cfg.MarkerScale.Value, 0.7f, 1.5f);
            float nearFade = Mathf.Max(0f, _cfg.NearFadeDistance.Value);
            float pulse = 0.5f + 0.5f * Mathf.Sin(now * 7.0f);

            float sw = Screen.width;
            float sh = Screen.height;
            float cx = sw * 0.5f;
            float cy = sh * 0.5f;
            float margin = Mathf.Min(EdgeMarginPx, Mathf.Min(sw, sh) * 0.12f);
            float halfW = Mathf.Max(10f, cx - margin);
            float halfH = Mathf.Max(10f, cy - margin);

            int poolIdx = 0;

            for (int i = 0; i < count; i++)
            {
                var target = _targets[i];
                Vector3 sp = cam.WorldToScreenPoint(target.WorldPos);
                bool behind = sp.z < 0f;
                bool onScreen = !behind && sp.x >= 0f && sp.x <= sw && sp.y >= 0f && sp.y <= sh;

                if (!onScreen && !showOffscreen)
                    continue;

                var mv = _pool[poolIdx++];
                mv.Root.SetActive(true);

                Vector2 screenPos2D;
                float arrowAngleDeg = 0f;

                if (onScreen)
                {
                    screenPos2D = new Vector2(sp.x, sp.y);
                }
                else
                {
                    float dx = sp.x - cx;
                    float dy = sp.y - cy;
                    if (behind)
                    {
                        dx = -dx;
                        dy = -dy;
                    }

                    if (Mathf.Abs(dx) < 0.001f && Mathf.Abs(dy) < 0.001f)
                        dy = -1f;

                    float tx = Mathf.Abs(dx) > 0.001f ? halfW / Mathf.Abs(dx) : float.MaxValue;
                    float ty = Mathf.Abs(dy) > 0.001f ? halfH / Mathf.Abs(dy) : float.MaxValue;
                    float t = Mathf.Min(tx, ty);

                    screenPos2D = new Vector2(cx + dx * t, cy + dy * t);
                    arrowAngleDeg = Mathf.Atan2(dy, dx) * 57.29578f - 90f;
                }

                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _canvasRect, screenPos2D, null, out Vector2 localPos);

                mv.Rect.anchoredPosition = localPos;

                bool isCritical = target.Severity == FaultSeverity.Critical;
                float critBoost = isCritical ? (1.0f + 0.08f * pulse) : 1.0f;
                mv.Rect.localScale = new Vector3(baseScale * critBoost, baseScale * critBoost, 1f);

                // Gently fade when very close so marker doesn't obstruct hammer/tool aiming
                float alpha = 1f;
                if (onScreen && nearFade > 0.05f && target.Distance < nearFade)
                {
                    alpha = Mathf.Lerp(0.28f, 1f, Mathf.Clamp01(target.Distance / nearFade));
                }
                mv.Group.alpha = alpha;

                Color col = target.Color;
                mv.Diamond.gameObject.SetActive(onScreen);
                mv.ArrowRoot.gameObject.SetActive(!onScreen);

                if (onScreen)
                {
                    mv.DiamondImg.color = isCritical ? Color.Lerp(col, Color.white, pulse * 0.35f) : col;
                    mv.PillBg.rectTransform.anchoredPosition = new Vector2(0f, 13f);
                }
                else
                {
                    mv.ArrowRoot.localRotation = Quaternion.Euler(0f, 0f, arrowAngleDeg);
                    mv.ArrowGlyph.color = isCritical ? Color.Lerp(col, Color.white, pulse * 0.35f) : col;
                    mv.PillBg.rectTransform.anchoredPosition = new Vector2(0f, 15f);
                }

                mv.PillAccent.color = col;
                mv.PillBg.color = isCritical
                    ? new Color(0.22f, 0.05f, 0.05f, 0.86f)
                    : new Color(0.06f, 0.08f, 0.11f, 0.80f);

                string distPart = showDist ? $"  {target.Distance:0.0}m" : string.Empty;
                mv.Label.text = onScreen
                    ? $"[{target.Tag}] {target.Title}{distPart}"
                    : $"[{target.Tag}]{distPart}";

                // Dynamic pill width based on text
                float width = onScreen
                    ? Mathf.Clamp(mv.Label.preferredWidth + 18f, 110f, 260f)
                    : Mathf.Clamp(mv.Label.preferredWidth + 18f, 76f, 150f);
                mv.PillBg.rectTransform.sizeDelta = new Vector2(width, 22f);
            }

            for (int i = poolIdx; i < MaxPoolMarkers; i++)
            {
                if (_pool[i].Root.activeSelf)
                    _pool[i].Root.SetActive(false);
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
