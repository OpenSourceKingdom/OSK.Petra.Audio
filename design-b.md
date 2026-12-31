# Design B: V2 of OSK.Petra.Audio

The existing library, described in the same format as [design A](design-a.md). Requirements (R) and scenarios (S) use the same numbers.

## The idea

- Game code asks `IAudioService` to create an audio source from a resource or a path, and controls it directly.
- Sources belong to groups. Groups, sources and the master group are all channels, with volume, mute, play, stop and reset.
- The core owns groups, volume and limits. The engine owns looping, following and cleaning up after one-shot sounds.

## Public API: core

This section lists the main members and leaves out method bodies.

### Entry point

```csharp api
public interface IAudioService
{
    IAudioSource CreateAudioSource(AudioConfiguration configuration);
    void SetAudioVolume(AudioGroupName groupName, float volume);
    void ToggleMute(AudioGroupName groupName, bool mute);
    void ToggleAudioPause(AudioGroupName groupName, bool pause);
    IEnumerable<IAudioGroup> GetAudioGroups(bool includeMasterAudioGroup);
}

public static class AudioServiceExtensions
{
    // Each one also has an overload that takes a string path instead of an asset
    IAudioSource CreateNonSpatialAudioSource(object asset, Action<NonSpatialAudioConfigurationBuilder> configure);
    IAudioSource Create2DAudioSource(object asset, Action<SpatialAudio2DConfigurationBuilder> configure);
    IAudioSource Create3DAudioSource(object asset, Action<SpatialAudio3DConfigurationBuilder> configure);
}
```

### Describing a sound

```csharp api
public class AudioConfiguration
{
    public AudioGroupName? GroupName { get; set; }
    public AudioPersistence Persistence { get; set; }    // Loop, OneShot or UserManaged
    public bool AutoPlay { get; set; }
    public AudioTarget AudioTarget { get; set; }         // AudioAssetTarget or AudioPathTarget
    public AudioMode AudioMode { get; set; }             // Non-spatial, a fixed position, or a custom GetPosition()
    public CancellationToken CancellationToken { get; set; }
}

public abstract class AudioConfigurationBuilder<TBuilder>
{
    TBuilder WithCancellation(CancellationToken cancellationToken);
    TBuilder WithPersistence(AudioPersistence persistence);
    TBuilder WithGroup(AudioGroupName groupName);
    TBuilder AutoStart();
}

public abstract class SpatialAudioConfigurationBuilder<TBuilder, TVector> : AudioConfigurationBuilder<TBuilder>
{
    TBuilder SetDistance(float distance);
    TBuilder WithSpatialPosition(TVector position);
    TBuilder UseSpatialMode(SpatialAudioMode<TVector> customMode);
}
```

### Controlling sounds and groups

```csharp api
public interface IAudioChannel : IDisposable
{
    event Action<AudioChannelEvent> OnChannelEvent;
    Guid Id { get; }
    float Volume { get; set; }
    float EffectiveVolume { get; }
    bool IsMuted { get; set; }
    bool IsPlaying { get; }
    void Play();
    void Stop();
    void Reset();
}

public interface IAudioSource : IAudioChannel
{
    AudioDetails Details { get; }
}

public interface IAudioGroup : IAudioChannel
{
    AudioGroupName Name { get; }
    string DisplayName { get; }
    string Description { get; }
    int TotalAudioChannels { get; }
    bool IsMaster { get; }
    IEnumerable<IAudioSource> GetAudioSources();
}
```

There are also 13 public event types for channels and players.

### Setup

```csharp api
public class AudioOptions
{
    public int? MaxConcurrentAudioSources { get; set; }
    public AudioDisposalStrategy DisposalStrategy { get; set; }    // Remove the earliest or the latest sound at the limit
}

public class AudioGroupOptions
{
    public bool IsMaster { get; init; }
    public bool IsPausable { get; init; }
    public bool IsDefault { get; init; }
    public float DefaultVolume { get; init; }
    public int? MaxConcurrentAudio { get; init; }
}

services.AddAudio(options => { });
```

### For engine integrations

```csharp api
public interface IAudioEngine
{
    IEnumerable<IAudioGroupDescriptor> GetAudioGroupDescriptors();
    IAudioPlayer CreateAudioPlayer(AudioConfiguration configuration);
}

public interface IAudioPlayer : IDisposable
{
    event Action<AudioPlayerEvent> OnAudioPlayerEvent;
    bool IsPlaying { get; }
    void Start();
    void Stop();
    void Reset();
    void SetMute(bool mute);
    void SetVolume(float volume);
}
```

An engine must also loop, remove one-shot sounds, and follow entities. The contract doesn't say so.

## Public API: Godot

```csharp api
public partial class GodotAudioResource : Resource           // Group, stream and loop, set in the inspector
public partial class GodotAudioGroupDescriptor : Resource    // Name, display name, volume, limit, pausable
public partial class GodotAudioInformation : Resource        // The list of groups
public partial class GodotAudioEngine : Node, IAudioEngine

public static class AudioServiceExtensions
{
    IAudioSource CreateAudioSource(GodotAudioResource audioResource);
    IAudioSource CreateAudioSource(GodotAudioResource audioResource, Vector3 position);    // Also Vector2
    IAudioSource CreateAudioSource(GodotAudioResource audioResource, Node3D audioSource);  // Also Node2D
}

services.AddGodotAudio(options => { });
```

## Scenarios

The verdicts describe V2 as it runs today. The numbers in brackets refer to [What was verified](#what-was-verified).

### S1. Button click: passes

```csharp game
using Godot;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public partial class S1Menu : Node
{
    [Export] private GodotAudioResource _click;

    public IAudioService Audio { get; set; }

    public void OnButtonPressed() => Audio.CreateAudioSource(_click);
}
```

The sound is assigned in the inspector, so there's no id to mistype and nothing to register.

### S2. Level music and the pause menu: fails

Music and Interface have `AllowPausing` turned off. The game pauses Master, because pausing a group only pauses the groups inside it (5).

```csharp game
using OSK.Petra.Audio;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public class S2Level(IAudioService audio, GodotAudioResource music, GodotAudioResource generator)
{
    private IAudioSource _music;
    private IAudioSource _generator;

    public void Start()
    {
        _music = audio.CreateAudioSource(music);
        _generator = audio.CreateAudioSource(generator);
    }

    // Starts again when the menu closes, because resuming plays every sound in the group
    public void TurnGeneratorOff() => _generator.Stop();

    public void SetGamePaused(bool isPaused) => audio.ToggleAudioPause(DefaultAudioGroupNames.Master, isPaused);

    public void End() => _music.Dispose();
}
```

Resuming restarts sounds that the game stopped (6), and starts every sound from its beginning (7). Sounds started during the pause
play anyway (8).

### S3. Vehicle with an engine loop: partly passes

```csharp game
using Godot;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public partial class S3Vehicle : Node3D
{
    [Export] private GodotAudioResource _engineLoop;
    [Export] private GodotAudioResource _explosion;

    private IAudioSource _engineSource;

    public IAudioService Audio { get; set; }

    public void StartEngine() => _engineSource = Audio.CreateAudioSource(_engineLoop, this);

    public void Destroy()
    {
        // Without this, the loop plays forever at the last position
        _engineSource?.Dispose();
        Audio.CreateAudioSource(_explosion, GlobalPosition);
        QueueFree();
    }
}
```

The game has to clean up the loop itself (9). If a followed sound ends before its entity is removed, the engine throws every frame (10).

### S4. Fifty explosions in one frame: partly passes

The effects group has a limit of 8, and a total limit must be set as well (11).

```csharp game
using System.Collections.Generic;
using Godot;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public class S4Airstrike(IAudioService audio, GodotAudioResource explosion, GodotAudioResource warning)
{
    public void Hit(IEnumerable<Vector3> positions)
    {
        foreach (var position in positions)
        {
            audio.CreateAudioSource(explosion, position);
        }

        audio.CreateAudioSource(warning);
    }
}
```

The dialogue plays, because it's in another group. All 50 explosions start, and each one past the limit cuts off an earlier one. There
are no priorities: if the total limit is reached, the oldest sound goes first, which is usually the music (12). The caller can't tell
that a sound was removed.

### S5. Stale handle: fails

```csharp game
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public class S5Charge(IAudioService audio, GodotAudioResource charge)
{
    private IAudioSource _charge;

    public void Begin() => _charge = audio.CreateAudioSource(charge);

    // Stop() throws if the sound has ended. Dispose() is safe
    public void Release() => _charge?.Dispose();
}
```

`Stop` and `IsPlaying` throw a `NullReferenceException` after the sound ends (13). It never affects another sound.

### S6. Missing content: fails

```csharp game
using System;
using Godot;
using OSK.Petra.Audio;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;

namespace MyGame;

public class S6DlcVehicle(IAudioService audio)
{
    public void Update()
    {
        try
        {
            audio.CreateNonSpatialAudioSource("res://dlc/engine.ogg", builder => builder
                .WithPersistence(AudioPersistence.OneShot)
                .AutoStart());
        }
        catch (InvalidOperationException ex)
        {
            // Called 60 times a second, so the game also has to limit this
            GD.PushWarning(ex.Message);
        }
    }
}
```

A missing file throws (14).

### S7. No audio device: passes, with more code

```csharp game
using System.Threading.Tasks;
using OSK.Petra.Audio.Events;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public class S7Cutscene(IAudioService audio, GodotAudioResource intro)
{
    public async Task PlayLineAsync()
    {
        var ended = new TaskCompletionSource();
        var line = audio.CreateAudioSource(intro);
        line.OnChannelEvent += channelEvent =>
        {
            if (channelEvent is AudioChannelDisposedEvent)
            {
                ended.TrySetResult();
            }
        };

        await ended.Task;

        // Next line
    }
}
```

### S8. Split-screen: passes

```csharp game
using System.Collections.Generic;
using Godot;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public class S8SplitScreen(IAudioService audio, GodotAudioResource explosion, GodotAudioResource lowHealth)
{
    public void Setup(IEnumerable<SubViewport> playerViews)
    {
        foreach (var view in playerViews)
        {
            view.AudioListenerEnable3D = true;
        }
    }

    public void Explode(Vector3 position) => audio.CreateAudioSource(explosion, position);

    public void WarnLowHealth() => audio.CreateAudioSource(lowHealth);
}
```

### S9. Volume sliders: fails

```csharp game
using OSK.Petra.Audio;
using OSK.Petra.Audio.Ports;

namespace MyGame;

public record SavedVolumes(float Music, float VoiceChat);

public class S9AudioSettings(IAudioService audio)
{
    public void Apply(SavedVolumes saved)
    {
        // Without a master volume, changing any group's volume silences it
        audio.SetAudioVolume(DefaultAudioGroupNames.Master, 1);
        audio.SetAudioVolume(DefaultAudioGroupNames.Background, saved.Music);

        // Does nothing for another library's voice chat
        audio.SetAudioVolume(DefaultAudioGroupNames.VOIP, saved.VoiceChat);
    }
}
```

Volumes saved at startup are ignored by every sound that starts afterwards (1). Voice chat can't work with this engine contract, because
volume is only applied to players that the library created.

### S10. Designer adds a sound, and a mod adds another: partly passes

```csharp game
using Godot;
using OSK.Petra.Audio;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;

namespace MyGame;

public class S10Mods(IAudioService audio)
{
    public void PlayHorn(string filePath)
        => audio.CreateNonSpatialAudioSource(AudioStreamOggVorbis.LoadFromFile(filePath), builder => builder
            .WithGroup(DefaultAudioGroupNames.SoundEffects)
            .WithPersistence(AudioPersistence.OneShot)
            .AutoStart());
}
```

A designer can add the footstep with a `GodotAudioResource` and an `AudioStreamRandomizer`. A sound can't have its own limit or cooldown.
Sounds have no identity, so there are no duplicates to report, but game code also can't ask for a mod's sound by name.

### S11. Another engine, or a test: partly passes

```csharp game
using System;
using System.Collections.Generic;
using OSK.Petra.Audio;
using OSK.Petra.Audio.Events;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;

namespace MyGame;

public class S11FakeEngine : IAudioEngine
{
    public List<S11FakePlayer> Players { get; } = [];

    public IEnumerable<IAudioGroupDescriptor> GetAudioGroupDescriptors() => [];

    public IAudioPlayer CreateAudioPlayer(AudioConfiguration configuration)
    {
        var player = new S11FakePlayer();
        Players.Add(player);

        return player;
    }
}

public class S11FakePlayer : IAudioPlayer
{
    public event Action<AudioPlayerEvent> OnAudioPlayerEvent;

    public bool IsPlaying { get; private set; }

    public void Start() => IsPlaying = true;

    public void Stop() => IsPlaying = false;

    public void Reset() { }

    public void SetMute(bool mute) { }

    public void SetVolume(float volume) { }

    // The core only forgets a sound if the player raises this
    public void Dispose()
    {
        IsPlaying = false;
        OnAudioPlayerEvent?.Invoke(new AudioPlayerEndedEvent(this));
    }
}
```

A fake is easy. A real engine also has to write looping, following, cleanup and resuming, which is where V2's Godot bugs are.

### S12. Fades are added later: passes

Players already have `SetVolume`, and games don't implement `IAudioChannel`, so a fade can be added without breaking them. The core has no
per-frame update, so it would need one.

## What was verified

V2's real code was run, with a fake engine for the core and in Godot 4.7.2 headless for the integration.

| # | Finding | Result |
|---|---|---|
| 1 | New sounds ignore their group's volume, mute and default volume | Confirmed. Volume 1 instead of 0.2, not muted, and 1 instead of 0.5 |
| 2 | Setting a group's volume silences it until Master is also set | Confirmed, also in Godot: -12.2 dB became -200 dB, then -18.3 dB once Master was set |
| 3 | Setting the Master volume silences groups with no volume of their own | Confirmed. Volume 0 instead of 0.8 |
| 4 | A volume of 1.5 is read as 1.5% | Not confirmed. The code divides anything above 1 by 100, but bug 2 hid the result |
| 5 | Pausing a group does nothing to its own sounds | Confirmed. Pausing Master does pause the groups inside it |
| 6 | Resuming restarts sounds that the game stopped | Confirmed |
| 7 | Resuming starts from the beginning | Confirmed in Godot: paused at 0.93s, resumed at 0s |
| 8 | Sounds started while paused play anyway | Confirmed |
| 9 | A loop keeps playing after its entity is removed | Confirmed in Godot |
| 10 | The engine throws when a followed sound ends before its entity | Confirmed in Godot: `ObjectDisposedException` on every frame, which also stops other sounds from following |
| 11 | Reaching a group's limit throws if there's no total limit | Confirmed |
| 12 | At the total limit, music is cut off first | Confirmed: 50 explosions removed the looping music |
| 13 | `Stop` and `IsPlaying` throw after a sound ends | Confirmed. `Dispose` and `Volume` are safe |
| 14 | A missing file throws | The Godot engine throws by design, and the core passes it on |
| 15 | The total limit counts groups as sounds | Confirmed: with 6 groups, a limit of 8 kept 3 sounds |
| 16 | The default group only works if it's last in the list | Confirmed |
| 17 | The disposal strategy set in Godot is ignored | Confirmed |
| 18 | Unmuting a group unmutes sounds that the game muted | Confirmed |
| 19 | Ended sounds stay in memory while their cancellation token lives | Confirmed: 1000 of 1000 |
| 20 | Only one of the channel events is ever raised | Confirmed: `AudioChannelDisposedEvent` |
| 21 | 2D sounds that follow an entity can't be heard | **Wrong.** They play normally, but Godot logs an error because their distance is 0 |

The scenario code compiles against V2.
