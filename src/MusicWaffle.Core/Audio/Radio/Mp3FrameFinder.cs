namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// Tells whether bytes are MP3 (MPEG audio, layer III) and where its first frame starts. Look-alike formats (AAC in ADTS, MP2) are rejected.
/// So is a stream whose frame headers carry no bitrate ("free format"): only frames that say how long they are can be followed
/// </summary>
internal static class Mp3FrameFinder
{
    // how many frames in a row, each starting where the previous one ends, are required; bytes that merely look like a header do not do that
    private const int RequiredFrames = 3;
    private const int HeaderBytes = 4;
    // the bitrate (in kilobits per second) for each index in the header; 0 for the first index (free format) and for the last one (not allowed)
    private static readonly int[] RatesMpeg1 =
    [
        0,
        32,
        40,
        48,
        56,
        64,
        80,
        96,
        112,
        128,
        160,
        192,
        224,
        256,
        320,
        0
    ];
    private static readonly int[] RatesMpeg2 =
    [
        0,
        8,
        16,
        24,
        32,
        40,
        48,
        56,
        64,
        80,
        96,
        112,
        128,
        144,
        160,
        0
    ];
    private static readonly int[] SampleRatesMpeg1 =
    [
        44100,
        48000,
        32000
    ];
    
    /// <summary>
    /// The offset of the first frame that is followed by more frames, or null when there is none
    /// </summary>
    public static int? FindStart(ReadOnlySpan<byte> data)
    {
        int? found = null;
        for (var i = 0; found == null && i <= data.Length - HeaderBytes; i++)
        {
            if (IsChain(data, i))
            {
                found = i;
            }
        }
        
        return found;
    }
    
    private static bool IsChain(ReadOnlySpan<byte> data, int start)
    {
        var at = start;
        var frames = 0;
        var kind = 0;
        var valid = true;
        while (valid && frames < RequiredFrames)
        {
            valid = TryReadHeader(data, at, out var length, out var frameKind) && (frames == 0 || frameKind == kind);
            if (valid)
            {
                kind = frameKind;
                at += length;
                frames++;
            }
        }
        
        return valid;
    }
    
    // the length of the frame, and what stays the same in all frames of a stream (the version and the sample rate)
    private static bool TryReadHeader(ReadOnlySpan<byte> data, int at, out int length, out int kind)
    {
        length = 0;
        kind = 0;
        var valid = false;
        if (at + HeaderBytes <= data.Length && data[at] == 0xFF && (data[at + 1] & 0xE0) == 0xE0)
        {
            var version = (data[at + 1] >> 3) & 3; // 0 = MPEG 2.5, 1 = not used, 2 = MPEG 2, 3 = MPEG 1
            var layer = (data[at + 1] >> 1) & 3; // 1 = layer III
            var rateIndex = data[at + 2] >> 4;
            var sampleIndex = (data[at + 2] >> 2) & 3;
            var padding = (data[at + 2] >> 1) & 1;
            if (version != 1 && layer == 1 && sampleIndex < 3)
            {
                var kilobits = (version == 3 ? RatesMpeg1 : RatesMpeg2)[rateIndex];
                
                // MPEG 2 sample rates are half those of MPEG 1, and MPEG 2.5 a quarter
                var sampleRate = SampleRatesMpeg1[sampleIndex] >> (version == 3 ? 0 : (version == 2 ? 1 : 2));
                if (kilobits > 0)
                {
                    // MPEG 1 has 1152 samples per frame and the others 576, so a frame is 144 (or 72) times the bitrate divided by the sample rate, in bytes
                    length = (version == 3 ? 144 : 72) * kilobits * 1000 / sampleRate + padding;
                    kind = (version << 2) | sampleIndex;
                    valid = true;
                }
            }
        }
        
        return valid;
    }
}