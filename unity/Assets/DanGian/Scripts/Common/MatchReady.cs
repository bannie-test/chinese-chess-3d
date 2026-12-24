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
        private static GUIStyle? _titleStyle;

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
            _panel = new SkinPanel(game);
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

        private static GUIStyle? _timer, _bot;
        private static GUIStyle TimerStyle => _timer ??= new GUIStyle(FolkUi.Big) { alignment = TextAnchor.MiddleRight };
        private static GUIStyle BotStyle => _bot ??= new GUIStyle(FolkUi.Small) { fontSize = 15, alignment = TextAnchor.MiddleLeft, wordWrap = false };

        /// <summary>
        /// Vẽ lớp sẵn sàng. Vị trí tính ở <see cref="UiLayout.Ready"/> (có test trên nhiều cỡ màn).
        /// Trả true khi người chơi bấm "Rời bàn" (bên gọi đưa về màn của trò).
        /// </summary>
        public bool OnGUI()
        {
            if (Started) return false;
            var p = UiLayout.Ready(Gui.Width, Gui.Height, _bots.Length);
            FolkUi.Shade(0.45f);
            GUI.Box(Gui.R(p.Panel), GUIContent.none);
            if (FolkUi.Back(Gui.R(p.Leave), "Rời bàn")) return true;
            GUI.Label(Gui.R(p.Title), _title, _titleStyle ??= new GUIStyle(FolkUi.Big) { alignment = TextAnchor.MiddleLeft, wordWrap = false });
            double remaining = _phase.Remaining(Now);
            int left = Mathf.CeilToInt((float)remaining);
            GUI.Label(Gui.R(p.Timer), "Còn " + left + " giây", TimerStyle);

            var bar = Gui.R(p.Bar);
            GUI.DrawTexture(bar, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, new Color(0, 0, 0, 0.18f), 0, 4);
            var fill = new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01((float)(remaining / _phase.Seconds)), bar.height);
            GUI.DrawTexture(fill, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, left <= 10 ? FolkUi.Son : FolkUi.Luc, 0, 4);

            _panel.Editable = !_phase.IsReady(Me);
            _panel.DrawGrid(Gui.R(p.View));

            for (int i = 0; i < _bots.Length; i++)
                GUI.Label(Gui.R(p.Bots[i]), _bots[i] + (_phase.IsReady(_bots[i]) ? ": đã sẵn sàng" : ": đang chọn..."), BotStyle);
            GUI.enabled = !_phase.IsReady(Me);
            if (GUI.Button(Gui.R(p.Ready), _phase.IsReady(Me) ? "Chờ bàn..." : "Sẵn sàng"))
            {
                _phase.SetReady(Me, Now);
                AudioDirector.Instance.Play(SoundCue.UiClick);
            }
            GUI.enabled = true;
            return false;
        }
    }
}
