# Design A: OSK.Petra.Audio

A proposal, not an implementation. Requirements (R) and scenarios (S) use the numbers agreed in steps 1 and 2.

## The idea

- Game code talks to one interface, `IAudioSystem`, and plays sounds by id.
- The core decides **whether** a sound plays, and when it stops. It owns limits, priorities, cooldowns, pausing and following.
- The engine integration only does what the core can't: start a voice, move it, pause it, stop it, and set the volume of a category.

## Public API: core

### Names

`SoundId` and `AudioCategoryName` follow `AchievementPlatformName`: any text works, and it converts from a string. They are
shortened here; the real ones would have the same members as that type.

```csharp core
namespace OSK.Petra.Audio.Models;

/// <summary>Identifies a sound.</summary>
public readonly record struct SoundId(string Name)
{
    public static implicit operator SoundId(string name) => new(name);
}

/// <summary>The name of a group of audio that's controlled together, such as music or voice chat.</summary>
public readonly record struct AudioCategoryName(string Name)
{
    public static implicit operator AudioCategoryName(string name) => new(name);
}
```

### Describing a sound

```csharp core
namespace OSK.Petra.Audio.Models;

/// <summary>Describes a sound and the rules for playing it.</summary>
public class SoundDefinition(SoundId id, AudioCategoryName category, object content)
{
    public SoundId Id { get; } = id;

    public AudioCategoryName Category { get; } = category;

    /// <summary>What the engine integration plays. The core never looks at it.</summary>
    public object Content { get; } = content;

    /// <summary>When the game is at its limit, a sound replaces one with a lower priority.</summary>
    public int Priority { get; init; }

    /// <summary>How many of this sound can exist at once, or null for no limit of its own.</summary>
    public int? MaxInstances { get; init; }

    /// <summary>The time after this sound starts before it can start again.</summary>
    public TimeSpan Cooldown { get; init; }

    public TargetRemovedBehavior WhenTargetRemoved { get; init; }
}

/// <summary>What happens to a sound when the entity it follows is removed.</summary>
public enum TargetRemovedBehavior
{
    Stop,
    FinishAtLastPosition
}
```

### Placing a sound

```csharp core
using System.Numerics;

namespace OSK.Petra.Audio.Models;

/// <summary>A point in a 2D or 3D world.</summary>
public readonly struct SoundPosition
{
    public SoundPosition(Vector2 position)
    {
        Value = new Vector3(position, 0);
        Is2D = true;
    }

    public SoundPosition(Vector3 position)
    {
        Value = position;
        Is2D = false;
    }

    public Vector3 Value { get; }

    public bool Is2D { get; }
}

/// <summary>Something a sound can follow.</summary>
public interface ISoundTarget
{
    /// <summary>Gets the current position, or null once the target is removed.</summary>
    SoundPosition? GetPosition();
}

/// <summary>Where a sound plays: at a fixed point, or following a target.</summary>
public sealed class SoundPlacement
{
    private SoundPlacement(SoundPosition? position, ISoundTarget? target)
    {
        Position = position;
        Target = target;
    }

    public SoundPosition? Position { get; }

    public ISoundTarget? Target { get; }

    public static SoundPlacement At(SoundPosition position) => new(position, null);

    public static SoundPlacement Following(ISoundTarget target) => new(null, target);
}
```

### Playing sounds

```csharp core
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Ports;

/// <summary>The entry point for playing and controlling audio. Use it from the game's main thread.</summary>
public interface IAudioSystem
{
    /// <summary>Adds sounds that can be played. If any id is invalid or already used, none are added.</summary>
    Output AddSounds(IEnumerable<SoundDefinition> sounds);

    /// <summary>Plays a sound, everywhere if there's no placement.</summary>
    /// <returns>
    /// The sound, or an error if it can't be played. A sound that was held back by a limit or cooldown isn't an error: its state is
    /// <see cref="SoundState.Skipped"/>.
    /// </returns>
    Output<ISoundHandle> Play(SoundId id, SoundPlacement? placement = null);

    /// <summary>The categories of the game with their current state.</summary>
    IReadOnlyCollection<AudioCategoryState> Categories { get; }

    /// <summary>Sets the volume from 0 to 1. Values outside of that are clamped.</summary>
    Output SetCategoryVolume(AudioCategoryName category, float volume);

    Output SetCategoryMuted(AudioCategoryName category, bool isMuted);

    /// <summary>Pauses the sounds that this system plays in a category. Sounds started while it's paused wait for it to resume.</summary>
    Output SetCategoryPaused(AudioCategoryName category, bool isPaused);
}
```

```csharp core
namespace OSK.Petra.Audio.Models;

/// <summary>One playing of a sound. It's always safe to use, including after the sound has ended.</summary>
public interface ISoundHandle
{
    SoundId SoundId { get; }

    SoundState State { get; }

    /// <summary>Pauses this sound, separately from its category. It only plays while neither is paused.</summary>
    void Pause();

    void Resume();

    void Stop();

    /// <summary>Waits until the sound ends for any reason, and gets how it ended.</summary>
    Task<SoundState> WaitForEndAsync(CancellationToken cancellationToken = default);
}

public enum SoundState
{
    Playing,

    /// <summary>The sound or its category is paused.</summary>
    Paused,

    /// <summary>It played to the end.</summary>
    Finished,

    /// <summary>The game stopped it, or its target was removed.</summary>
    Stopped,

    /// <summary>A sound with a higher priority took its place.</summary>
    Interrupted,

    /// <summary>It never started, because of a limit or cooldown.</summary>
    Skipped
}

public sealed record AudioCategoryState(AudioCategoryName Name, float Volume, bool IsMuted, bool IsPaused);
```

### Setup

```csharp core
using Microsoft.Extensions.DependencyInjection;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Options
{
    public class AudioOptions
    {
        /// <summary>The categories of the game. Playing or changing any other category is an error.</summary>
        public IList<AudioCategoryName> Categories { get; } = [];

        /// <summary>How many sounds can play at once. If the engine allows fewer, the engine's limit is used.</summary>
        public int MaxSounds { get; set; } = 32;
    }
}

namespace OSK.Petra.Audio
{
    using OSK.Petra.Audio.Options;

    public static class ServiceCollectionExtensions
    {
        /// <summary>Registers the audio system. An <see cref="Ports.IAudioEngine"/> must also be registered.</summary>
        public static IServiceCollection AddAudioSystem(this IServiceCollection services, Action<AudioOptions> configure)
            => throw new NotImplementedException();
    }
}
```

### For engine integrations

```csharp core
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Ports;

/// <summary>Plays audio with a game engine.</summary>
public interface IAudioEngine
{
    /// <summary>Raised every frame with the time since the last one, including while the game is paused.</summary>
    event Action<TimeSpan>? Updated;

    /// <summary>The most sounds the engine can play at once, or null if it has no fixed limit.</summary>
    int? MaxSounds { get; }

    Output<IAudioVoice> StartVoice(AudioVoiceRequest request);

    /// <summary>Applies the volume and mute of a category to all of its audio, including audio from other libraries.</summary>
    Output ApplyCategory(AudioCategoryState category);
}

/// <summary>A sound that an engine is playing.</summary>
public interface IAudioVoice
{
    /// <summary>Whether the sound played to its end. It isn't checked while the voice is paused.</summary>
    bool HasFinished { get; }

    void SetPosition(SoundPosition position);

    void SetPaused(bool isPaused);

    /// <summary>Stops the sound and releases what the engine used for it. It's called once, also for finished sounds.</summary>
    void Stop();
}

public sealed class AudioVoiceRequest(SoundDefinition sound, SoundPosition? position, bool isPaused)
{
    public SoundDefinition Sound { get; } = sound;

    public SoundPosition? Position { get; } = position;

    public bool IsPaused { get; } = isPaused;
}
```

## Public API: Godot

```csharp godot
using Godot;
using Microsoft.Extensions.DependencyInjection;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Options;
using OSK.Petra.Audio.Ports;

namespace OSK.Petra.Godot.Audio;

/// <summary>A sound that's configured in the inspector.</summary>
[GlobalClass]
public partial class SoundResource : Resource
{
    [Export] public string Id { get; set; } = "";

    /// <summary>The category, which is also the name of the audio bus.</summary>
    [Export] public string Category { get; set; } = "";

    /// <summary>The audio. Use an AudioStreamRandomizer for several clips or a random pitch and volume.</summary>
    [Export] public AudioStream? Stream { get; set; }

    /// <summary>The file to load when the sound is played, for content that may not be installed.</summary>
    [Export(PropertyHint.File)] public string StreamPath { get; set; } = "";

    [Export] public int Priority { get; set; }

    /// <summary>How many can play at once, or 0 for no limit.</summary>
    [Export] public int MaxInstances { get; set; }

    [Export] public float CooldownSeconds { get; set; }

    [Export] public TargetRemovedBehavior WhenTargetRemoved { get; set; }

    /// <summary>How far away a positional sound can be heard, or 0 for Godot's default.</summary>
    [Export] public float MaxDistance { get; set; }

    public SoundDefinition ToDefinition() => new(Id, Category, this)
    {
        Priority = Priority,
        MaxInstances = MaxInstances > 0 ? MaxInstances : null,
        Cooldown = TimeSpan.FromSeconds(CooldownSeconds),
        WhenTargetRemoved = WhenTargetRemoved
    };
}

/// <summary>A list of sounds that's configured in the inspector.</summary>
[GlobalClass]
public partial class SoundLibraryResource : Resource
{
    [Export] public SoundResource[] Sounds { get; set; } = [];

    public IEnumerable<SoundDefinition> GetDefinitions() => Sounds.Select(sound => sound.ToDefinition());
}

/// <summary>Plays the audio in Godot. Add one to the scene, where it stays for the whole game.</summary>
[GlobalClass]
public partial class AudioPlayer : Node, IAudioEngine
{
    public event Action<TimeSpan>? Updated;

    public int? MaxSounds => null;

    public override void _Process(double delta) => Updated?.Invoke(TimeSpan.FromSeconds(delta));

    public Output<IAudioVoice> StartVoice(AudioVoiceRequest request) => throw new NotImplementedException();

    public Output ApplyCategory(AudioCategoryState category) => throw new NotImplementedException();
}

public static class AudioSystemExtensions
{
    public static Output<ISoundHandle> PlayAt(this IAudioSystem audio, SoundId id, Vector3 position)
        => audio.Play(id, SoundPlacement.At(new SoundPosition(new System.Numerics.Vector3(position.X, position.Y, position.Z))));

    public static Output<ISoundHandle> PlayAt(this IAudioSystem audio, SoundId id, Vector2 position)
        => audio.Play(id, SoundPlacement.At(new SoundPosition(new System.Numerics.Vector2(position.X, position.Y))));

    /// <summary>Plays a sound that follows a node until it leaves the scene tree.</summary>
    public static Output<ISoundHandle> PlayFollowing(this IAudioSystem audio, SoundId id, Node3D node)
        => throw new NotImplementedException();

    public static Output<ISoundHandle> PlayFollowing(this IAudioSystem audio, SoundId id, Node2D node)
        => throw new NotImplementedException();
}

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddGodotAudioSystem(this IServiceCollection services, AudioPlayer player, Action<AudioOptions> configure)
        => throw new NotImplementedException();
}
```

## Rules the API promises

1. **Limits.** `Play` checks the cooldown, then `MaxInstances`, then the total. At the total, the oldest sound with the lowest priority
   is interrupted, but only if its priority is lower than the new sound's. Otherwise the new sound is skipped.
2. **Handles.** A handle belongs to one playing of a sound and is never reused. Calls on an ended sound do nothing.
3. **Pausing.** A sound plays only while neither it nor its category is paused. Paused sounds count towards the limits.
4. **Following.** The core reads the target's position each frame. On null, it applies `WhenTargetRemoved`. A target that's already
   gone when `Play` is called gives an error, because there's no last position.
5. **Failures.** They're returned and logged. The same failure of the same sound is logged once until that sound plays again.
   A failed sound doesn't use its cooldown.
6. **Exceptions.** Only invalid setup throws, when the system is first created.
7. **Volumes** are kept by the core and applied to the engine straight away, whether or not anything is playing.

## Scenarios

Shared setup for the scenarios:

```csharp game
using Godot;
using Microsoft.Extensions.DependencyInjection;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;

namespace MyGame;

public static class Categories
{
    public const string Music = "Music";
    public const string Effects = "Effects";
    public const string Ambience = "Ambience";
    public const string Interface = "Interface";
    public const string Dialogue = "Dialogue";
    public const string VoiceChat = "VoiceChat";
}

public partial class Startup : Node
{
    [Export] private AudioPlayer _audioPlayer = null!;
    [Export] private SoundLibraryResource _sounds = null!;

    public IAudioSystem CreateAudio()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddGodotAudioSystem(_audioPlayer, options =>
        {
            options.Categories.Add(Categories.Music);
            options.Categories.Add(Categories.Effects);
            options.Categories.Add(Categories.Ambience);
            options.Categories.Add(Categories.Interface);
            options.Categories.Add(Categories.Dialogue);
            options.Categories.Add(Categories.VoiceChat);
        });

        var audio = services.BuildServiceProvider().GetRequiredService<IAudioSystem>();
        audio.AddSounds(_sounds.GetDefinitions());

        return audio;
    }
}
```

### S1. Button click

```csharp game
using OSK.Petra.Audio.Ports;

namespace MyGame;

public class S1Menu(IAudioSystem audio)
{
    public void OnButtonPressed() => audio.Play("ui.click");
}
```

### S2. Level music and the pause menu

```csharp game
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;

namespace MyGame;

public class S2Level(IAudioSystem audio)
{
    private ISoundHandle? _music;
    private ISoundHandle? _generator;

    public void Start()
    {
        _music = audio.Play("music.level1").Data;
        _generator = audio.Play("ambience.generator").Data;
    }

    // Stays paused after the menu closes, because it's separate from the category's pause
    public void TurnGeneratorOff() => _generator?.Pause();

    public void SetGamePaused(bool isPaused)
    {
        audio.SetCategoryPaused(Categories.Effects, isPaused);
        audio.SetCategoryPaused(Categories.Ambience, isPaused);
    }

    public void End() => _music?.Stop();
}
```

### S3. Vehicle with an engine loop

`vehicle.engine` uses `Stop` when its target is removed, and `vehicle.explosion` uses `FinishAtLastPosition`.

```csharp game
using Godot;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;

namespace MyGame;

public partial class S3Vehicle : Node3D
{
    public IAudioSystem Audio { get; set; } = null!;

    public void StartEngine() => Audio.PlayFollowing("vehicle.engine", this);

    public void Destroy()
    {
        Audio.PlayFollowing("vehicle.explosion", this);
        QueueFree();
    }
}
```

### S4. Fifty explosions in one frame

`explosion` has `MaxInstances = 8`. `dialogue.warning` has a higher priority.

```csharp game
using Godot;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;

namespace MyGame;

public class S4Airstrike(IAudioSystem audio)
{
    public void Hit(IEnumerable<Vector3> positions)
    {
        foreach (var position in positions)
        {
            audio.PlayAt("explosion", position);
        }

        audio.Play("dialogue.warning");
    }

    // Only for a caller that wants to know
    public string Describe(Vector3 position)
    {
        var result = audio.PlayAt("explosion", position);
        if (!result.IsSuccessful)
        {
            return $"failed: {result.GetErrorString()}";
        }

        return result.Data.State == SoundState.Skipped ? "skipped" : "playing";
    }
}
```

### S5. Stale handle

```csharp game
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;

namespace MyGame;

public class S5Charge(IAudioSystem audio)
{
    private ISoundHandle? _charge;

    public void Begin() => _charge = audio.Play("weapon.charge").Data;

    // Does nothing if the sound was interrupted, even if the engine reused its player
    public void Release() => _charge?.Stop();
}
```

### S6. Missing content

`dlc.engine` uses `StreamPath`, so the game starts without the file.

```csharp game
using OSK.Petra.Audio.Ports;

namespace MyGame;

public class S6DlcVehicle(IAudioSystem audio)
{
    // Called 60 times a second. The failure is logged once, and works by itself after the content is installed
    public void Update() => audio.Play("dlc.engine");
}
```

### S7. No audio device

```csharp game
using OSK.Petra.Audio.Ports;

namespace MyGame;

public class S7Cutscene(IAudioSystem audio)
{
    public async Task PlayLineAsync(CancellationToken cancellationToken)
    {
        var line = audio.Play("dialogue.intro");
        if (line.IsSuccessful)
        {
            await line.Data.WaitForEndAsync(cancellationToken);
        }

        // Next line
    }
}
```

### S8. Split-screen

The API has nothing for listeners. In Godot, each player's viewport enables its own listener, and Godot plays a shared sound once at
the volume of the listener that hears it loudest.

```csharp game
using Godot;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;

namespace MyGame;

public class S8SplitScreen(IAudioSystem audio)
{
    public void Setup(IEnumerable<SubViewport> playerViews)
    {
        foreach (var view in playerViews)
        {
            view.AudioListenerEnable3D = true;
        }
    }

    public void Explode(Vector3 position) => audio.PlayAt("explosion", position);

    // Both players hear this, because they share the speakers
    public void WarnLowHealth() => audio.Play("ui.low-health");
}
```

### S9. Volume sliders

```csharp game
using OSK.Petra.Audio.Ports;

namespace MyGame;

public record SavedVolumes(float Music, float VoiceChat);

public class S9AudioSettings(IAudioSystem audio)
{
    public void Apply(SavedVolumes saved)
    {
        audio.SetCategoryVolume(Categories.Music, saved.Music);

        // The voice chat library plays on the "VoiceChat" bus
        audio.SetCategoryVolume(Categories.VoiceChat, saved.VoiceChat);
    }
}
```

### S10. Designer adds a sound, and a mod adds another

The footstep is a `SoundResource` in the library, with an `AudioStreamRandomizer` holding its five clips. It needs no code.

```csharp game
using Godot;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;

namespace MyGame;

public class S10Mods(IAudioSystem audio)
{
    public void AddHorn(string filePath)
    {
        var horn = new SoundResource
        {
            Id = "mod.horn",
            Category = Categories.Effects,
            Stream = AudioStreamOggVorbis.LoadFromFile(filePath)
        };

        var result = audio.AddSounds([horn.ToDefinition()]);
        if (!result.IsSuccessful)
        {
            GD.PushWarning(result.GetErrorString());
        }
    }
}
```

### S11. Another engine, or a test

This is a whole engine for unit tests. A Unity integration implements the same members.

```csharp game
using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;

namespace MyGame;

public class S11FakeEngine : IAudioEngine
{
    public List<S11FakeVoice> Voices { get; } = [];

    public event Action<TimeSpan>? Updated;

    public int? MaxSounds => 4;

    public Output<IAudioVoice> StartVoice(AudioVoiceRequest request)
    {
        var voice = new S11FakeVoice();
        Voices.Add(voice);

        return Out.Success<IAudioVoice>(voice);
    }

    public Output ApplyCategory(AudioCategoryState category) => Out.Success();

    public void Advance(TimeSpan time) => Updated?.Invoke(time);
}

public class S11FakeVoice : IAudioVoice
{
    public bool HasFinished { get; set; }

    public bool IsStopped { get; private set; }

    public void SetPosition(SoundPosition position) { }

    public void SetPaused(bool isPaused) { }

    public void Stop() => IsStopped = true;
}
```

### S12. Fades are added later

Nothing changes in existing code:

- A new per-sound option is a new property on `SoundDefinition`, with a default that keeps today's behavior.
- Games call `ISoundHandle` and `IAudioSystem` but don't implement them, so `Stop(TimeSpan fadeOut)` can be a new overload.
- Engines do implement `IAudioVoice`, so `SetVolume(float)` is added with a default body that does nothing. Existing engines still
  compile, and simply don't fade until they implement it.
- The core already has a per-frame update to drive a fade.

## What was verified

| Claim | How |
|---|---|
| The API and all scenario code compile | Extracted from this file. The core targets netstandard2.1, and the rest Godot.NET.Sdk 4.4.0 |
| A one-shot sound still ends without a device, on time | Godot 4.7.2 headless: a 0.3s sound ended after about 0.3s |
| A paused Godot player reports `Playing == false` | Same test. This is why the voice has `HasFinished`, which is ignored while paused |
| With several listeners, Godot uses the loudest and doesn't add them together | Same test: near only -12.3 dB, far only -27.1 dB, both -12.3 dB, two near -12.3 dB |
| A missing bus falls back to Master, and can be detected | Same test: `GetBusIndex` returns -1 |

## Not proven

- The behavior rules above. Compiling shows the shape works, not that an implementation does.
- Godot 4.4 itself. The tests ran on 4.7.2, the installed version.
- Unplugging a device while a sound plays.
- Unity. The contract is meant to fit it, but nothing was tried.

## Known weaknesses

- `Content` is an `object`. The wrong type is only found when the sound is played. In return, sounds need no second registry or
  generic parameters, and each engine can keep its own settings, such as the distance a sound carries.
- Looping belongs to the content. In Godot, it's set on the audio file. The core can't tell that a sound loops, so
  `WaitForEndAsync` on a loop waits until something stops it.
- A sound that follows an entity is up to one frame behind it.
- In Godot, a category and its audio bus must have the same name, in code and in the bus layout. A mismatch gives an error.
- Sounds can't be removed or replaced once added.
- A playing sound's own volume and pitch can't be changed, such as an engine that rises with speed. It isn't in the requirements.

## Decision log

| # | Chosen | Rejected | Why |
|---|---|---|---|
| 1 | Limits live in the core and are set by the application | Leaving limits to the engine | Consistent and testable. Godot's limit is per node with no priorities |
| 2 | Categories defined by the game | A fixed list | Games differ |
| 3 | No music sequencing | Crossfades, playlists, layers | Not a requirement |
| 4 | Voice chat volume only | Voice transport or capture | Networking is out of scope |
| 5 | Errors returned as `Output` | Exceptions at runtime | Audio should never crash a game |
| 6 | The game connects Settings to Audio | A dependency between them | Keeps the domains separate |
| 7 | Fades stay out, but can be added | A fade duration now | Kept the requirement as it was |
| 8 | Every scenario has a pass condition | Judging by feel | Steps 3, 4 and 7 use the same test |
| 9 | A skipped sound is a success with the state `Skipped` | An error, or a null handle | It's normal, and callers can ignore it |
| 10 | The core reads positions and pushes them to the engine | Attaching players to entities | Each engine would have to handle removed entities itself |
| 11 | The engine raises `Updated` | `IAudioSystem.Update`, as in Assets | Game code can't forget or repeat it |
| 12 | Clip variation is part of the content | Variation in the core | Godot already has it, with an inspector |
| 13 | One way to add sounds, `AddSounds` | A provider as in Achievements | Mods need to add sounds at runtime anyway |
| 14 | No listener API | Listeners in the core | Godot already handles them |
