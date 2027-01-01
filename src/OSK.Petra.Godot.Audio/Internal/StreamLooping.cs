using Godot;

namespace OSK.Petra.Godot.Audio.Internal;

internal static class StreamLooping
{
    #region Api

    /// <summary>
    /// Gets audio that loops, or doesn't. The original is never changed, because other voices can share it.
    /// </summary>
    /// <returns>The original if it's already right or can't loop by itself, or otherwise a copy.</returns>
    public static AudioStream Apply(AudioStream stream, bool isLooping)
    {
        switch (stream)
        {
            case AudioStreamWav wav when (wav.LoopMode != AudioStreamWav.LoopModeEnum.Disabled) != isLooping:
                var wavCopy = (AudioStreamWav)wav.Duplicate();
                wavCopy.LoopMode = isLooping ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled;
                if (isLooping)
                {
                    // Without a loop region, Godot would repeat nothing
                    wavCopy.LoopBegin = 0;
                    wavCopy.LoopEnd = Mathf.RoundToInt(wav.GetLength() * wav.MixRate);
                }
                return wavCopy;
            case AudioStreamOggVorbis ogg when ogg.Loop != isLooping:
                var oggCopy = (AudioStreamOggVorbis)ogg.Duplicate();
                oggCopy.Loop = isLooping;
                return oggCopy;
            case AudioStreamMP3 mp3 when mp3.Loop != isLooping:
                var mp3Copy = (AudioStreamMP3)mp3.Duplicate();
                mp3Copy.Loop = isLooping;
                return mp3Copy;
            default:
                return stream;
        }
    }

    #endregion
}
