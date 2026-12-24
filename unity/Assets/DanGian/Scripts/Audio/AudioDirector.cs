#nullable enable
using System.Collections.Generic;
using DanGian.Presentation;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Phát hiệu ứng âm thanh và nhạc nền. Ưu tiên file thật trong Resources/DanGian/Audio/&lt;TênTínHiệu&gt;
    /// (và Resources/DanGian/Music/&lt;TênBài&gt;); thiếu thì dùng âm tổng hợp tạm.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        private const string SfxKey = "dangian.sfx_volume";
        private const string MusicKey = "dangian.music_volume";

        private static AudioDirector? _instance;
        private readonly Dictionary<SoundCue, AudioClip> _clips = new Dictionary<SoundCue, AudioClip>();
        private readonly Dictionary<MusicTrack, AudioClip> _music = new Dictionary<MusicTrack, AudioClip>();
        private readonly List<AudioSource> _sfx = new List<AudioSource>();
        private AudioSource _musicSource = null!;
        private MusicTrack _currentTrack;
        private int _next;

        public static AudioDirector Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("Âm thanh");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<AudioDirector>();
                }
                return _instance;
            }
        }

        public float SfxVolume
        {
            get => PlayerPrefs.GetFloat(SfxKey, 0.9f);
            set => PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value));
        }

        public float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicKey, 0.45f);
            set
            {
                PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
                if (_musicSource != null) _musicSource.volume = MusicVolume;
            }
        }

        private void Awake()
        {
            for (int i = 0; i < 8; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                _sfx.Add(s);
            }
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;
            _musicSource.volume = MusicVolume;
        }

        public void Play(SoundCue cue, float delay = 0f)
        {
            var clip = Clip(cue);
            var src = _sfx[_next];
            _next = (_next + 1) % _sfx.Count;
            src.clip = clip;
            src.volume = SfxVolume;
            // Lệch cao độ chút ít cho tiếng bài / quân lặp lại đỡ nhàm.
            src.pitch = IsRepetitive(cue) ? Random.Range(0.94f, 1.06f) : 1f;
            if (delay > 0f) src.PlayDelayed(delay);
            else src.Play();
        }

        public void Play(IEnumerable<SoundCue> cues, float spacing = 0.12f)
        {
            float d = 0f;
            foreach (var c in cues)
            {
                Play(c, d);
                d += spacing;
            }
        }

        public void PlayMusic(MusicTrack track)
        {
            if (track == _currentTrack && _musicSource.isPlaying) return;
            _currentTrack = track;
            if (track == MusicTrack.None)
            {
                _musicSource.Stop();
                return;
            }
            if (!_music.TryGetValue(track, out var clip))
            {
                clip = Resources.Load<AudioClip>("DanGian/Music/" + track);
                if (clip == null) clip = AudioSynth.CreateMusic(track);
                _music[track] = clip;
            }
            _musicSource.clip = clip;
            _musicSource.volume = MusicVolume;
            _musicSource.Play();
        }

        private AudioClip Clip(SoundCue cue)
        {
            if (!_clips.TryGetValue(cue, out var clip))
            {
                clip = Resources.Load<AudioClip>("DanGian/Audio/" + cue);
                if (clip == null) clip = AudioSynth.Create(cue);
                _clips[cue] = clip;
            }
            return clip;
        }

        private static bool IsRepetitive(SoundCue cue) =>
            cue == SoundCue.CardPlace || cue == SoundCue.CardPick || cue == SoundCue.CardDeal || cue == SoundCue.CardFaceDown ||
            cue == SoundCue.PieceMove || cue == SoundCue.PiecePick || cue == SoundCue.PieceFlip || cue == SoundCue.UiClick;
    }
}
