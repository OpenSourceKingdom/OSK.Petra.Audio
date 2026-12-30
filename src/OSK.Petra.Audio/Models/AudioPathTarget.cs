namespace OSK.Petra.Audio.Models;

public class AudioPathTarget(string resourcePath) : AudioTarget
{
    public string ResourcePath => resourcePath;
}
