using OggVorbisEncoder;

/// <summary>
/// Kokoro's WAV (16-bit PCM) turned into Ogg Vorbis, which Godot plays natively and which holds
/// speech in a fraction of the space of Kokoro's own MP3s.
/// </summary>
static class Ogg
{
    // Vorbis quality, -0.1 to 1. The lowest keeps speech clear (Whisper hears it as well as Kokoro's own
    // MP3) at under half the size.
    const float Quality = -0.1f;
    const int Block = 1024;

    /// <param name="pitch">Under 1 plays it lower and slower together; 1 leaves it be.</param>
    /// <param name="waver">0 to 1: how much an old voice's unsteadiness to give it.</param>
    public static byte[] FromWav(byte[] wav, int serial, double pitch = 1, double waver = 0)
    {
        var (rate, channels, samples) = ReadWav(wav);
        // The encoder's tuning only works at the usual rates; at Kokoro's 24 kHz it makes noise. So
        // everything goes out at 48 kHz, which is also where the pitch and waver are worked in.
        samples = samples.Select(s => Resample(s, rate, Rate, pitch, waver, serial)).ToArray();
        rate = Rate;
        using var output = new MemoryStream();
        var info = VorbisInfo.InitVariableBitRate(channels, rate, Quality);
        var stream = new OggStream(serial);
        stream.PacketIn(HeaderPacketBuilder.BuildInfoPacket(info));
        stream.PacketIn(HeaderPacketBuilder.BuildCommentsPacket(new Comments()));
        stream.PacketIn(HeaderPacketBuilder.BuildBooksPacket(info));
        Flush(stream, output, force: true);

        var state = ProcessingState.Create(info);
        var length = samples[0].Length;
        for (var at = 0; at <= length; at += Block)
        {
            if (at == length) state.WriteEndOfStream();
            else state.WriteData(samples, Math.Min(Block, length - at), at);
            while (!stream.Finished && state.PacketOut(out var packet))
            {
                stream.PacketIn(packet);
                Flush(stream, output, force: false);
            }
        }
        Flush(stream, output, force: true);
        return output.ToArray();
    }

    const int Rate = 48000;

    /// <summary>
    /// Reads <paramref name="x"/> out at <see cref="Rate"/>. Read slower than it was made
    /// (<paramref name="pitch"/> under 1), it comes out lower and longer, like a tape slowed down.
    /// <paramref name="waver"/> wobbles the reading speed and the loudness a few times a second,
    /// unevenly, the way an old voice shakes: at 1, about a third of a semitone and a fifth louder
    /// and softer. The wobble's unevenness is seeded, so a clip made twice comes out the same.
    /// </summary>
    static float[] Resample(float[] x, int from, int to, double pitch, double waver, int seed)
    {
        var step = from / (double)to * pitch;
        var output = new List<float>((int)(x.Length / step) + 16);
        var random = new Random(seed);
        var (drift, phase, wobble) = (random.NextDouble() * 6.28, random.NextDouble() * 6.28, 0.0);
        for (var (at, n) = (0.0, 0); at < x.Length - 1; n++)
        {
            var t = n / (double)to;
            var gain = 1.0;
            var speed = step;
            if (waver > 0)
            {
                // Five or six shakes a second, the rate itself drifting so it never settles.
                var hz = 5.2 + 1.1 * Math.Sin(2 * Math.PI * 0.37 * t + drift);
                wobble += 2 * Math.PI * hz / to;
                var shake = Math.Sin(wobble + phase);
                speed *= 1 + waver * 0.02 * shake;
                gain = 1 + waver * 0.2 * Math.Sin(wobble * 0.5 + 1.3 * shake);
            }
            var i = (int)at;
            var frac = (float)(at - i);
            output.Add((float)((x[i] + (x[i + 1] - x[i]) * frac) * gain));
            at += speed;
        }
        return output.ToArray();
    }

    static void Flush(OggStream stream, Stream output, bool force)
    {
        while (stream.PageOut(out var page, force))
        {
            output.Write(page.Header, 0, page.Header.Length);
            output.Write(page.Body, 0, page.Body.Length);
        }
    }

    /// <summary>
    /// The samples of a 16-bit PCM WAV, one array per channel. Kokoro streams its WAV, so the sizes in
    /// its header are placeholders: the data runs to the end of the file.
    /// </summary>
    static (int Rate, int Channels, float[][] Samples) ReadWav(byte[] wav)
    {
        if (wav.Length < 12 || System.Text.Encoding.ASCII.GetString(wav, 0, 4) != "RIFF")
            throw new InvalidDataException("Kokoro didn't send a WAV.");
        int rate = 24000, channels = 1, bits = 16, at = 12;
        while (at + 8 <= wav.Length)
        {
            var id = System.Text.Encoding.ASCII.GetString(wav, at, 4);
            var size = BitConverter.ToInt32(wav, at + 4);
            if (id == "fmt ")
            {
                channels = BitConverter.ToInt16(wav, at + 10);
                rate = BitConverter.ToInt32(wav, at + 12);
                bits = BitConverter.ToInt16(wav, at + 22);
            }
            else if (id == "data")
            {
                if (bits != 16) throw new InvalidDataException($"Expected 16-bit audio, got {bits}-bit.");
                var start = at + 8;
                var end = size > 0 && start + (long)size <= wav.Length ? start + size : wav.Length;
                var frames = (end - start) / (2 * channels);
                var samples = Enumerable.Range(0, channels).Select(_ => new float[frames]).ToArray();
                for (var f = 0; f < frames; f++)
                    for (var c = 0; c < channels; c++)
                        samples[c][f] = BitConverter.ToInt16(wav, start + (f * channels + c) * 2) / 32768f;
                return (rate, channels, samples);
            }
            at += 8 + Math.Max(0, size) + (size & 1);
        }
        throw new InvalidDataException("No audio in Kokoro's WAV.");
    }
}
