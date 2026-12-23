#nullable enable
using System.Collections.Generic;
using System.Linq;
using DanGian.Cosmetics;
using DanGian.Presentation;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Màn sẵn sàng đầu ván: tối đa 60 giây để chọn skin. Mọi người bấm "Sẵn sàng" là vào ván ngay;
    /// hết giờ thì vào ván với skin đang chọn. Từ lúc vào ván, skin khoá đến hết ván.
    /// Bot chọn xong sau vài giây. Lõi luật thời gian nằm ở <see cref="SkinPickPhase"/> (có test).
    /// </summary>
    public sealed class MatchReady
    {
        public const string Me = "me";

        private readonly SkinPickPhase _phase;
        private readonly SkinPanel _panel;
        private readonly string[] _bots;
        private readonly Dictionary<string, float> _botReadyAt = new Dictionary<string, float>();
        private readonly string _title;
        private bool _announced;

        public MatchReady(SkinGame game, string title, params string[] botNames)
        {
            _title = title;
            _bots = botNames;
            _panel = new SkinPanel(game) { AllowTabs = false };
            var skins = new Dictionary<string, string> { [Me] = _panel.CurrentId };
            foreach (var b in botNames)
            {
                skins[b] = "";
                _botReadyAt[b] = (float)Now + Random.Range(1.2f, 3.5f);
            }
            _phase = new SkinPickPhase(skins, Now, SkinPickPhase.DefaultSeconds,
                id => game == SkinGame.TamCuc || PieceSkins.HasArt(id.Substring(CoTuongSkins.IdPrefix.Length)));
            _panel.Chosen += id => _phase.Choose(Me, id, Now);
        }

        private static double Now => Time.realtimeSinceStartup;

        /// <summary>true khi ván đã bắt đầu (cả bàn sẵn sàng hoặc hết giờ).</summary>
        public bool Started => _phase.IsStarted(Now);

        /// <summary>Gọi mỗi khung hình; trả true đúng một lần ở khung hình ván bắt đầu.</summary>
        public bool Tick()
        {
            foreach (var b in _bots)
                if (!_phase.IsReady(b) && Now >= _botReadyAt[b]) _phase.SetReady(b, Now);
            if (_announced || !_phase.IsStarted(Now)) return false;
            _announced = true;
            AudioDirector.Instance.Play(SoundCue.UiClick);
            return true;
        }

        public void OnGUI()
        {
            if (Started) return;
            float w = Gui.Width, h = Gui.Height;
            FolkUi.Shade(0.45f);
            var area = new Rect(24, 20, w - 48, h - 40);
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label(_title, FolkUi.Big);
            GUILayout.FlexibleSpace();
            int left = Mathf.CeilToInt((float)_phase.Remaining(Now));
            GUILayout.Label("Còn " + left + " giây", FolkUi.Big, GUILayout.Width(150));
            GUILayout.EndHorizontal();
            // Thanh thời gian
            var bar = GUILayoutUtility.GetRect(area.width - 60, 10);
            GUI.DrawTexture(bar, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, new Color(0, 0, 0, 0.15f), 0, 4);
            var fill = new Rect(bar.x, bar.y, bar.width * (float)(_phase.Remaining(Now) / _phase.Seconds), bar.height);
            GUI.DrawTexture(fill, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, left <= 10 ? FolkUi.Son : FolkUi.Luc, 0, 4);
            GUILayout.Label("Chọn skin cho ván này. Bấm Sẵn sàng (hoặc hết giờ) là khoá skin đến hết ván. Mọi skin đều miễn phí.", FolkUi.Small);

            _panel.Editable = !_phase.IsReady(Me);
            _panel.DrawGrid(area.width);

            GUILayout.BeginHorizontal();
            foreach (var b in _bots)
                GUILayout.Label(b + (_phase.IsReady(b) ? ": sẵn sàng ✓" : ": đang chọn..."), FolkUi.Small, GUILayout.Width(170));
            GUILayout.FlexibleSpace();
            GUI.enabled = !_phase.IsReady(Me);
            if (GUILayout.Button(_phase.IsReady(Me) ? "Chờ bàn..." : "SẴN SÀNG", GUILayout.Height(54), GUILayout.Width(220)))
            {
                _phase.SetReady(Me, Now);
                AudioDirector.Instance.Play(SoundCue.UiClick);
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
