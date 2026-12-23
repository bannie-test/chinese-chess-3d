#nullable enable
using DanGian.Presentation;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>Bọc <see cref="ProceduralAudio"/> (thuần C#, có test) thành AudioClip của Unity.</summary>
    public static class AudioSynth
    {
        public static AudioClip Create(SoundCue cue) => ToClip(cue.ToString(), ProceduralAudio.Samples(cue));

        public static AudioClip CreateMusic(MusicTrack track) => ToClip("Music_" + track, ProceduralAudio.MusicSamples(track));

        private static AudioClip ToClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, ProceduralAudio.Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
