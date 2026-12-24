using System;

namespace DanGian.Presentation
{
    /// <summary>
    /// Âm thanh tổng hợp bằng code, dùng tạm khi chưa có file ghi âm thật.
    /// Gõ gỗ, trống, chiêng, chuông theo thang ngũ cung, tiếng gảy dây kiểu đàn tranh (Karplus–Strong).
    /// Unity dùng qua AudioSynth; thay bằng file thật: đặt AudioClip tên trùng tên <see cref="SoundCue"/> vào Resources/DanGian/Audio/.
    /// </summary>
    public static class ProceduralAudio
    {
        public const int Rate = 22050;

        // Thang ngũ cung (cung Bắc): Đô Rê Fa Sol La, tính bằng bán cung từ Đô.
        private static readonly int[] Pentatonic = { 0, 2, 5, 7, 9 };

        private static float Note(int degree, int octave = 4)
        {
            int idx = ((degree % 5) + 5) % 5;
            int oct = octave + (int)Math.Floor(degree / 5.0);
            int semis = Pentatonic[idx] + (oct - 4) * 12;
            return 261.63f * MathF.Pow(2f, semis / 12f);
        }

        private sealed class Buf
        {
            public readonly float[] S;
            public Buf(float seconds) { S = new float[Max(1, (int)(seconds * Rate))]; }
            public int Len => S.Length;

            /// <summary>Vòng lặp: phần tràn qua cuối được cộng vòng về đầu, để nhạc lặp liền không bị "bụp".</summary>
            public bool Wrap;

            public void Add(float startSec, float[] src, float gain = 1f)
            {
                int o = (int)(startSec * Rate);
                for (int i = 0; i < src.Length; i++)
                {
                    int k = o + i;
                    if (k >= S.Length)
                    {
                        if (!Wrap) break;
                        k %= S.Length;
                    }
                    if (k >= 0) S[k] += src[i] * gain;
                }
            }
        }

        private static System.Random _rng = new System.Random(1234);
        private static float Noise() => (float)(_rng.NextDouble() * 2.0 - 1.0);

        // ---------------- Các khối âm ----------------

        /// <summary>Tiếng gõ gỗ: vài hoạ âm tắt rất nhanh + tiếng "tách".</summary>
        private static float[] Wood(float freq, float seconds = 0.12f, float decay = 45f)
        {
            var b = new float[(int)(seconds * Rate)];
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = MathF.Exp(-t * decay);
                b[i] = env * (0.6f * MathF.Sin(2 * MathF.PI * freq * t) + 0.3f * MathF.Sin(2 * MathF.PI * freq * 2.71f * t))
                       + MathF.Exp(-t * 400f) * Noise() * 0.5f;
            }
            return b;
        }

        /// <summary>Trống: tần số trượt xuống nhanh, thêm tiếng da trống.</summary>
        private static float[] Drum(float freq = 90f, float seconds = 0.45f, float gain = 1f)
        {
            var b = new float[(int)(seconds * Rate)];
            float phase = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float f = freq * (1f + 1.5f * MathF.Exp(-t * 30f));
                phase += 2 * MathF.PI * f / Rate;
                b[i] = gain * (MathF.Exp(-t * 7f) * MathF.Sin(phase) + MathF.Exp(-t * 60f) * Noise() * 0.25f);
            }
            return b;
        }

        /// <summary>Chuông / chiêng: các hoạ âm không điều hoà tắt dần.</summary>
        private static float[] Bell(float freq, float seconds = 1.2f, float decay = 3f, bool gong = false)
        {
            var b = new float[(int)(seconds * Rate)];
            float[] ratios = gong ? new[] { 1f, 1.48f, 2.03f, 2.74f } : new[] { 1f, 2.76f, 5.4f };
            float[] amps = gong ? new[] { 1f, 0.6f, 0.35f, 0.2f } : new[] { 1f, 0.4f, 0.15f };
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float v = 0;
                for (int k = 0; k < ratios.Length; k++)
                    v += amps[k] * MathF.Exp(-t * decay * (1 + k * 0.7f)) * MathF.Sin(2 * MathF.PI * freq * ratios[k] * t);
                float attack = Min(1f, t * (gong ? 60f : 400f));
                b[i] = v * attack * 0.5f;
            }
            return b;
        }

        /// <summary>Gảy dây (Karplus–Strong), có thể nhấn nhá luyến xuống kiểu đàn bầu.</summary>
        private static float[] Pluck(float freq, float seconds = 1.0f, float bend = 0f, float damping = 0.996f)
        {
            var b = new float[(int)(seconds * Rate)];
            int period = Max(2, (int)(Rate / freq));
            var line = new float[period];
            for (int i = 0; i < period; i++) line[i] = Noise();
            float pos = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                int p = (int)pos % period;
                int q = (p + 1) % period;
                float v = line[p];
                line[p] = damping * 0.5f * (line[p] + line[q]);
                b[i] = v * 0.6f;
                // Luyến: đọc nhanh/chậm hơn để đổi cao độ.
                pos += 1f + bend * Min(1f, t * 2f);
            }
            return b;
        }

        /// <summary>Tiếng giấy / vải: nhiễu qua lọc thông thấp, có bao hình.</summary>
        private static float[] Swish(float seconds, float cutoff, float attack, float release)
        {
            var b = new float[(int)(seconds * Rate)];
            float y = 0, a = Clamp01(cutoff / Rate * 2 * MathF.PI);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                y += a * (Noise() - y);
                float env = Min(1f, t / attack) * MathF.Exp(-Max(0, t - attack) * release);
                b[i] = y * env * 1.6f;
            }
            return b;
        }

        /// <summary>Nước bắn: nhiễu có tần số cắt quét lên rồi xuống, thêm vài giọt "lóc tóc".</summary>
        private static float[] Splash(float seconds = 0.9f)
        {
            var b = new float[(int)(seconds * Rate)];
            float y = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float cutoff = 400f + 3000f * MathF.Exp(-t * 4f);
                float a = Clamp01(cutoff / Rate * 2 * MathF.PI);
                y += a * (Noise() - y);
                b[i] = y * Min(1f, t * 40f) * MathF.Exp(-t * 3.5f) * 1.4f;
            }
            for (int d = 0; d < 6; d++)
            {
                float start = 0.15f + d * 0.11f + (float)_rng.NextDouble() * 0.05f;
                float f = 700f + (float)_rng.NextDouble() * 900f;
                int o = (int)(start * Rate);
                for (int i = 0; i < Rate / 20 && o + i < b.Length; i++)
                {
                    float t = i / (float)Rate;
                    b[o + i] += 0.25f * MathF.Exp(-t * 60f) * MathF.Sin(2 * MathF.PI * f * (1 + t * 8) * t);
                }
            }
            return b;
        }

        // ---------------- Hiệu ứng theo tín hiệu ----------------

        /// <summary>Mẫu âm (mono, <see cref="Rate"/> Hz, đã chuẩn hoá). Tách riêng để kiểm thử ngoài Unity.</summary>
        public static float[] Samples(SoundCue cue)
        {
            Buf b;
            switch (cue)
            {
                case SoundCue.UiClick: b = new Buf(0.08f); b.Add(0, Wood(1600f, 0.08f, 70f), 0.5f); break;
                case SoundCue.CardDeal:
                    // Một lá: tiếng phẩy giấy ngắn rồi chạm chiếu nhẹ.
                    b = new Buf(0.14f);
                    b.Add(0, Swish(0.09f, 3200f, 0.004f, 40f), 0.55f);
                    b.Add(0.07f, Wood(420f, 0.06f, 70f), 0.25f);
                    break;
                case SoundCue.CardShuffle:
                    // Xào: hai nửa cỗ bài đan vào nhau, chuỗi tiếng lách tách dày dần rồi thưa, kết bằng tiếng gõ cỗ bài cho đều.
                    b = new Buf(1.1f);
                    for (int i = 0; i < 26; i++)
                    {
                        float t = 0.1f + 0.75f * i / 25f + (float)_rng.NextDouble() * 0.012f;
                        b.Add(t, Swish(0.03f, 5200f, 0.001f, 120f), 0.35f + 0.2f * (float)_rng.NextDouble());
                    }
                    b.Add(0.95f, Wood(380f, 0.1f, 45f), 0.5f);
                    break;
                case SoundCue.CardPick: b = new Buf(0.1f); b.Add(0, Swish(0.1f, 4000f, 0.005f, 45f), 0.5f); break;
                case SoundCue.CardPlace:
                    b = new Buf(0.2f);
                    b.Add(0, Swish(0.1f, 1800f, 0.004f, 40f), 0.7f);
                    b.Add(0.01f, Wood(320f, 0.12f, 50f), 0.5f);
                    break;
                case SoundCue.CardSlam:
                    b = new Buf(0.4f);
                    b.Add(0, Drum(110f, 0.3f), 0.9f);
                    b.Add(0, Wood(520f, 0.15f, 35f), 0.9f);
                    b.Add(0, Swish(0.08f, 5000f, 0.002f, 60f), 0.8f);
                    break;
                case SoundCue.CardFaceDown: b = new Buf(0.25f); b.Add(0, Swish(0.25f, 900f, 0.04f, 18f), 0.7f); break;
                case SoundCue.TrickWon:
                    b = new Buf(1.0f);
                    b.Add(0, Bell(Note(3, 5), 0.8f, 4f), 0.6f);
                    b.Add(0.1f, Bell(Note(1, 6), 0.9f, 4f), 0.6f);
                    b.Add(0, Swish(0.4f, 1500f, 0.1f, 8f), 0.4f);
                    break;
                case SoundCue.TrickLost: b = new Buf(0.4f); b.Add(0, Wood(220f, 0.3f, 18f), 0.6f); b.Add(0, Swish(0.3f, 1200f, 0.08f, 10f), 0.3f); break;
                case SoundCue.ChungCall:
                    b = new Buf(1.0f);
                    for (int i = 0; i < 3; i++) b.Add(i * 0.18f, Drum(80f, 0.4f), 0.9f);
                    b.Add(0.55f, Bell(Note(0, 5), 0.5f, 5f), 0.4f);
                    break;
                case SoundCue.ChungSuccess:
                case SoundCue.DealWin:
                case SoundCue.GameWin:
                    b = new Buf(2.2f);
                    for (int i = 0; i < 6; i++) b.Add(i * 0.11f, Pluck(Note(i, 4), 1.2f), 0.7f);
                    b.Add(0.7f, Bell(Note(0, 5), 1.4f, 2.2f), 0.7f);
                    b.Add(0.7f, Drum(70f, 0.6f), 0.8f);
                    break;
                case SoundCue.ChungCaught:
                    b = new Buf(1.2f);
                    b.Add(0, Drum(120f, 0.3f), 0.9f);
                    b.Add(0.12f, Drum(150f, 0.3f), 0.9f);
                    b.Add(0.25f, Bell(Note(4, 5), 0.9f, 3f), 0.6f);
                    break;
                case SoundCue.ChungBeaten:
                case SoundCue.DealLose:
                case SoundCue.GameLose:
                    b = new Buf(1.8f);
                    b.Add(0, Pluck(Note(3, 3), 1.6f, -0.35f), 0.9f);
                    b.Add(0.3f, Bell(Note(0, 3), 1.4f, 2f, gong: true), 0.6f);
                    break;
                case SoundCue.Mom:
                    b = new Buf(1.2f);
                    b.Add(0, Pluck(Note(2, 4), 1.1f, -0.6f, 0.993f), 1f);
                    b.Add(0.15f, Wood(180f, 0.2f, 20f), 0.5f);
                    break;
                case SoundCue.BuaTrigger:
                    b = new Buf(1.0f);
                    for (int i = 0; i < 4; i++) b.Add(i * 0.06f, Bell(Note(5 + i, 5), 0.7f, 5f), 0.35f);
                    break;
                case SoundCue.StageClear:
                    b = new Buf(2.4f);
                    for (int i = 0; i < 8; i++) b.Add(i * 0.09f, Pluck(Note(i, 4), 1.2f), 0.6f);
                    for (int i = 0; i < 3; i++) b.Add(0.75f + i * 0.2f, Drum(75f, 0.5f), 0.9f);
                    b.Add(1.35f, Bell(Note(0, 4), 1.0f, 1.5f, gong: true), 0.6f);
                    break;
                case SoundCue.StageFail: b = new Buf(2.2f); b.Add(0, Bell(Note(0, 2) * 1.5f, 2.2f, 1.4f, gong: true), 0.9f); break;

                // Cờ tướng: tiếng gỗ là chính. Ăn quân "nặng" và gắt hơn đi thường; chiếu có trống và chiêng riêng,
                // để nghe là biết mà không cần nhìn bàn.
                case SoundCue.PiecePick:
                    b = new Buf(0.1f);
                    b.Add(0, Wood(1900f, 0.06f, 90f), 0.45f);
                    b.Add(0, Swish(0.06f, 7000f, 0.002f, 60f), 0.2f);
                    break;
                case SoundCue.PieceMove:
                    b = new Buf(0.18f);
                    b.Add(0, Wood(820f, 0.14f, 48f), 0.85f);
                    b.Add(0.003f, Wood(1350f, 0.08f, 75f), 0.45f);
                    b.Add(0, Swish(0.05f, 3000f, 0.002f, 60f), 0.25f);
                    break;
                case SoundCue.PieceCapture:
                    // Đập mạnh: hai tiếng gỗ chồng nhau + tiếng trầm "bộp" + chiêng nhỏ ngân ngắn.
                    b = new Buf(0.75f);
                    b.Add(0, Wood(640f, 0.16f, 32f), 1f);
                    b.Add(0.012f, Wood(980f, 0.12f, 45f), 0.8f);
                    b.Add(0, Drum(120f, 0.25f), 0.7f);
                    b.Add(0, Swish(0.08f, 8000f, 0.001f, 55f), 0.5f);
                    b.Add(0.05f, Bell(Note(0, 5), 0.6f, 6f), 0.35f);
                    break;
                case SoundCue.PieceCaptured:
                    // Bị ăn: tiếng đập như trên nhưng trầm hơn, theo sau là tiếng đàn luyến xuống.
                    b = new Buf(0.95f);
                    b.Add(0, Wood(520f, 0.16f, 30f), 0.9f);
                    b.Add(0, Drum(80f, 0.5f), 0.9f);
                    b.Add(0.08f, Pluck(Note(2, 3), 0.8f, -0.5f), 0.6f);
                    break;
                case SoundCue.CheckGiven:
                    b = new Buf(1.1f);
                    b.Add(0, Drum(85f, 0.45f), 1f);
                    b.Add(0.15f, Drum(85f, 0.45f), 1f);
                    b.Add(0.3f, Bell(Note(4, 4), 0.8f, 3f, gong: true), 0.6f);
                    break;
                case SoundCue.PieceFlip:
                    // Lật quân úp: gỗ cọ nhẹ rồi "tách" khi ngửa mặt.
                    b = new Buf(0.3f);
                    b.Add(0, Swish(0.12f, 2500f, 0.01f, 30f), 0.5f);
                    b.Add(0.1f, Wood(1500f, 0.09f, 70f), 0.7f);
                    b.Add(0.1f, Bell(Note(3, 5), 0.2f, 14f), 0.25f);
                    break;
                case SoundCue.InvalidMove:
                    b = new Buf(0.22f);
                    b.Add(0, Wood(200f, 0.18f, 30f), 0.8f);
                    b.Add(0.07f, Wood(170f, 0.14f, 35f), 0.6f);
                    break;
                case SoundCue.TurnStart:
                    b = new Buf(0.5f);
                    b.Add(0, Bell(Note(2, 5), 0.5f, 7f), 0.35f);
                    break;
                case SoundCue.ClockTick:
                    b = new Buf(0.07f);
                    b.Add(0, Wood(2600f, 0.05f, 120f), 0.6f);
                    break;
                case SoundCue.CheckReceived: b = new Buf(2.0f); b.Add(0, Bell(98f, 2.0f, 1.6f, gong: true), 1f); break;
                case SoundCue.CrossRiver: b = new Buf(0.9f); b.Add(0, Splash(0.9f), 0.8f); break;
                case SoundCue.GameDraw:
                    b = new Buf(1.2f);
                    b.Add(0, Bell(Note(2, 4), 1.0f, 3f), 0.5f);
                    b.Add(0.25f, Bell(Note(2, 4), 1.0f, 3f), 0.5f);
                    break;
                default: b = new Buf(0.05f); break;
            }
            return Normalize(b.S);
        }

        // ---------------- Nhạc nền ----------------

        /// <summary>
        /// Nhạc nền lặp: tiếng đàn gảy theo ngũ cung trên nền trống và âm trầm giữ (drone).
        /// Sinh từ seed nên lần nào cũng như nhau; vòng lặp khớp đầu–cuối.
        /// </summary>
        public static float[] MusicSamples(MusicTrack track)
        {
            float bpm; int bars; int seed; bool drums; int octave; float drone;
            switch (track)
            {
                case MusicTrack.TamCucBoss: bpm = 96; bars = 8; seed = 7; drums = true; octave = 4; drone = Note(0, 2); break;
                case MusicTrack.CoTuongBattle: bpm = 84; bars = 8; seed = 3; drums = true; octave = 4; drone = Note(3, 1); break;
                case MusicTrack.Menu: bpm = 64; bars = 8; seed = 11; drums = false; octave = 4; drone = Note(0, 2); break;
                default: bpm = 72; bars = 8; seed = 5; drums = false; octave = 4; drone = Note(0, 2); break;
            }
            float beat = 60f / bpm;
            float seconds = bars * 4 * beat;
            var b = new Buf(seconds) { Wrap = true };
            var rng = new System.Random(seed);

            // Âm trầm giữ, vòng pha khớp chiều dài để lặp không bị "bụp".
            // Làm tròn để số chu kỳ trong một vòng là số nguyên (cả hoạ âm quãng 5 = ×1.5 → làm tròn theo 2 chu kỳ).
            float droneF = MathF.Round(drone * seconds / 2f) * 2f / seconds;
            for (int i = 0; i < b.Len; i++)
            {
                float t = i / (float)Rate;
                float swell = 0.75f + 0.25f * MathF.Sin(2 * MathF.PI * t / seconds * 2);
                b.S[i] += 0.07f * swell * (MathF.Sin(2 * MathF.PI * droneF * t) + 0.4f * MathF.Sin(2 * MathF.PI * droneF * 1.5f * t));
            }

            // Giai điệu: đi bước nhỏ trên thang ngũ cung, nhịp thưa ở đầu câu, dày ở giữa.
            int degree = 0;
            for (int bar = 0; bar < bars; bar++)
            {
                for (int step = 0; step < 8; step++)
                {
                    float t = (bar * 4 + step * 0.5f) * beat;
                    bool play = step % 2 == 0 || rng.NextDouble() < 0.35;
                    if (bar % 4 == 3 && step >= 4) play = step == 4; // cuối câu ngân dài
                    if (!play) continue;
                    degree += rng.Next(-2, 3);
                    degree = Clamp(degree, -2, 7);
                    if (bar == bars - 1 && step == 4) degree = 0; // về chủ âm để lặp tròn
                    float bend = rng.NextDouble() < 0.15 ? -0.08f : 0f; // thỉnh thoảng luyến như đàn bầu
                    b.Add(t, Pluck(Note(degree, octave), 1.4f, bend, 0.997f), 0.35f);
                }
            }

            if (drums)
            {
                for (int bar = 0; bar < bars; bar++)
                {
                    b.Add((bar * 4) * beat, Drum(70f, 0.5f), 0.5f);
                    b.Add((bar * 4 + 2) * beat, Drum(70f, 0.5f), 0.4f);
                    b.Add((bar * 4 + 3.5f) * beat, Drum(110f, 0.25f), 0.25f);
                    if (bar % 2 == 1) b.Add((bar * 4 + 3) * beat, Wood(700f, 0.1f, 40f), 0.25f);
                }
            }

            return Normalize(b.S, boostTo: 0.8f);
        }

        /// <summary>Hạ đỉnh về tối đa 0.95 để không rè; với nhạc thì nâng lên <paramref name="boostTo"/> cho đều âm lượng giữa các bài.</summary>
        private static float[] Normalize(float[] samples, float boostTo = 0f)
        {
            float peak = 0.0001f;
            foreach (var s in samples) peak = Max(peak, MathF.Abs(s));
            float g = peak > 0.95f ? 0.95f / peak : boostTo > 0f ? boostTo / peak : 1f;
            for (int i = 0; i < samples.Length; i++) samples[i] *= g;
            return samples;
        }

        // Hàm phụ thay cho thư viện toán của Unity, để chạy được cả ngoài Unity (test, công cụ).
        private static float Min(float a, float b) => a < b ? a : b;
        private static float Max(float a, float b) => a > b ? a : b;
        private static int Max(int a, int b) => a > b ? a : b;
        private static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        private static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;

    }
}
