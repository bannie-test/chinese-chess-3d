using System.Diagnostics;
using System.Globalization;
using DanGian.Cosmetics;
using DanGian.Presentation;
using Microsoft.JSInterop;

namespace DanGian.Web
{
    /// <summary>
    /// Những gì bản Unity lấy từ máy (PlayerPrefs, Time, AudioSource), ở bản web đi qua wwwroot/js/dangian.js.
    /// </summary>
    public static class Platform
    {
        private static IJSInProcessRuntime? _js;
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        public static void Init(IServiceProvider services) =>
            _js = (IJSInProcessRuntime)services.GetService(typeof(IJSRuntime))!;

        public static IJSInProcessRuntime Js => _js ?? throw new InvalidOperationException("Platform.Init chưa chạy");

        /// <summary>Giây kể từ lúc mở trang (như Time.time / Time.realtimeSinceStartup của Unity).</summary>
        public static float Time => (float)Clock.Elapsed.TotalSeconds;

        public static string GetString(string key, string fallback = "") => Js.Invoke<string?>("dg.prefs.get", key) ?? fallback;
        public static void SetString(string key, string value) => Js.InvokeVoid("dg.prefs.set", key, value);

        public static int GetInt(string key, int fallback) =>
            int.TryParse(Js.Invoke<string?>("dg.prefs.get", key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : fallback;
        public static void SetInt(string key, int value) => SetString(key, value.ToString(CultureInfo.InvariantCulture));

        public static float GetFloat(string key, float fallback) =>
            float.TryParse(Js.Invoke<string?>("dg.prefs.get", key), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : fallback;
        public static void SetFloat(string key, float value) => SetString(key, value.ToString("R", CultureInfo.InvariantCulture));
    }

    /// <summary>Âm hiệu ứng và nhạc nền (file WAV sinh sẵn bằng tools/WebAudioGen từ ProceduralAudio).</summary>
    public static class Sound
    {
        private const string SfxKey = "sfx_volume", MusicKey = "music_volume";
        private static readonly Random Rng = new Random();
        private static MusicTrack _track;

        public static float SfxVolume
        {
            get => Platform.GetFloat(SfxKey, 0.9f);
            set => Platform.SetFloat(SfxKey, Math.Clamp(value, 0f, 1f));
        }

        public static float MusicVolume
        {
            get => Platform.GetFloat(MusicKey, 0.45f);
            set
            {
                Platform.SetFloat(MusicKey, Math.Clamp(value, 0f, 1f));
                Platform.Js.InvokeVoid("dg.audio.musicVolume", MusicVolume);
            }
        }

        public static void Play(SoundCue cue, float delay = 0f)
        {
            // Lệch cao độ chút ít cho tiếng bài / quân lặp lại đỡ nhàm (như AudioDirector của Unity).
            float pitch = IsRepetitive(cue) ? 0.94f + (float)Rng.NextDouble() * 0.12f : 1f;
            Platform.Js.InvokeVoid("dg.audio.play", cue.ToString(), SfxVolume, delay, pitch);
        }

        public static void Play(IEnumerable<SoundCue> cues, float spacing = 0.12f)
        {
            float d = 0f;
            foreach (var c in cues) { Play(c, d); d += spacing; }
        }

        public static void PlayMusic(MusicTrack track)
        {
            _track = track;
            Platform.Js.InvokeVoid("dg.audio.music", track == MusicTrack.None ? "" : "Music_" + track, MusicVolume);
        }

        public static MusicTrack CurrentTrack => _track;

        private static bool IsRepetitive(SoundCue cue) =>
            cue == SoundCue.CardPlace || cue == SoundCue.CardPick || cue == SoundCue.CardDeal || cue == SoundCue.CardFaceDown ||
            cue == SoundCue.PieceMove || cue == SoundCue.PiecePick || cue == SoundCue.PieceFlip || cue == SoundCue.UiClick;
    }

    /// <summary>Hồ sơ người chơi trên máy: skin đang dùng (mọi skin miễn phí, mở sẵn), như PlayerProfile của Unity.</summary>
    public sealed class Profile
    {
        private const string KeySkin = "card_skin", KeyPieceSkin = "piece_skin";
        private static Profile? _instance;
        public static Profile Instance => _instance ??= new Profile();

        public CosmeticCatalog Catalog { get; } = new CosmeticCatalog();
        public PlayerInventory Inventory { get; }
        public Loadout Loadout { get; }
        public event Action? Changed;

        private Profile()
        {
            TamCucCardSkins.Register(Catalog);
            CoTuongSkins.Register(Catalog);
            Inventory = new PlayerInventory(Catalog, true);
            Loadout = new Loadout(Catalog, Inventory);
            var skin = Platform.GetString(KeySkin);
            if (Catalog.TryGet(skin, out _) && Inventory.Owns(skin)) Loadout.Equip(GameScope.TamCuc, skin);
            var pieces = Platform.GetString(KeyPieceSkin);
            if (Catalog.TryGet(pieces, out _) && Inventory.Owns(pieces)) Loadout.Equip(GameScope.CoTuong, pieces);
        }

        public string PieceSkinId => Loadout.GetEquipped(GameScope.CoTuong, CosmeticCategory.PieceSet)?.Id ?? CoTuongSkins.DefaultId;
        public string CardSkinId => Loadout.GetEquipped(GameScope.TamCuc, CosmeticCategory.CardFace)?.Id ?? TamCucCardSkins.DefaultId;

        public string PieceSkinKey => CoTuongSkins.Find(PieceSkinId)?.Key ?? "go_khac";
        public string CardSkinKey => TamCucCardSkins.Find(CardSkinId)?.Key ?? "goc";

        public bool EquipPieceSkin(string id)
        {
            if (!Inventory.Owns(id)) return false;
            Loadout.Equip(GameScope.CoTuong, id);
            Platform.SetString(KeyPieceSkin, id);
            Changed?.Invoke();
            return true;
        }

        public bool EquipCardSkin(string id)
        {
            if (!Inventory.Owns(id)) return false;
            Loadout.Equip(GameScope.TamCuc, id);
            Platform.SetString(KeySkin, id);
            Changed?.Invoke();
            return true;
        }
    }
}
