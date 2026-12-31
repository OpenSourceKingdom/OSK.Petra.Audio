# Final design: OSK.Petra.Audio

This is the design that was built in step 6, and changed after seven reviews (decisions 33 to 70). It replaces [design A](design-a.md), and takes several ideas from [V2](design-b.md).
Requirements (R) and scenarios (S) use the numbers agreed in steps 1 and 2.

## The idea

- Game code talks to one interface, `IAudioSystem`. It plays audio that was set up in the inspector.
- Every audio belongs to a group, such as Music, SFX or Dialogue. Each play is a new, separate voice in that group.
- Voices and groups have the same controls, so one voice and all of the music are handled the same way.
- Master is the group of groups. Its volume and mute control every group beneath it.
- The core decides **whether** a voice plays, and when it stops. It owns limits, priorities, repeat delays, pausing, looping and following.
- The engine integration only does what the core can't: play audio, move it, pause it, stop it, and set volumes.

## Public API

The code is the reference, and its comments describe every member.

| Type | What it's for |
|---|---|
| [IAudioSystem](src/OSK.Petra.Audio/Ports/IAudioSystem.cs) | Creates voices, gets groups, pauses several groups at once, and is updated every frame |
| [AudioSystemExtensions](src/OSK.Petra.Audio/AudioSystemExtensions.cs), [AudioVoiceOptions](src/OSK.Petra.Audio/Options/AudioVoiceOptions.cs) | `Play` creates a voice and starts it, and both can take only a cancellation token. The options choose how a voice is created |
| [IAudioHandler](src/OSK.Petra.Audio/Models/IAudioHandler.cs) | What voices and groups share: `Volume`, `IsPlaying`, `Play`, `Pause`, `Resume`, `Reset`, `Stop` |
| [IAudioVoice](src/OSK.Petra.Audio/Models/IAudioVoice.cs) | One voice: `State`, `PlaybackTime`, `Information`, `WaitForEndAsync`, `Dispose` |
| [ISpatialAudioVoice](src/OSK.Petra.Audio/Models/ISpatialAudioVoice.cs) | A voice with a position: `SpatialPosition`, `SetSpatialPosition` |
| [IAudioGroup](src/OSK.Petra.Audio/Models/IAudioGroup.cs) | One group: `IsMuted`, `IsPaused`, `DisplayName`, `Description` |
| [AudioInformation](src/OSK.Petra.Audio/Models/AudioInformation.cs) | The length, and a reference to the file or the engine's object |
| [IAudioDefinition](src/OSK.Petra.Audio/Models/IAudioDefinition.cs), [IAudioGroupDefinition](src/OSK.Petra.Audio/Models/IAudioGroupDefinition.cs) | Describe an audio or group, and its rules. Each engine implements them |
| [IAudioEngine](src/OSK.Petra.Audio/Ports/IAudioEngine.cs), [IAudioPlayer](src/OSK.Petra.Audio/Ports/IAudioPlayer.cs), [ISpatialAudioPlayer](src/OSK.Petra.Audio/Ports/ISpatialAudioPlayer.cs) | What an engine integration implements |
| [AudioEngine](src/OSK.Petra.Godot.Audio/Scripts/AudioEngine.cs), [AudioDefinitionResource](src/OSK.Petra.Godot.Audio/Data/AudioDefinitionResource.cs), [AudioGroupDefinitionResource](src/OSK.Petra.Godot.Audio/Data/AudioGroupDefinitionResource.cs) | The Godot node and resources |

## Rules the API promises

### Master

- Master always exists and holds every other group. Groups can't be nested in any other way.
- What the player hears is the voice's volume, multiplied by its group's volume and the Master volume.
- Changing or muting Master never changes a group's own volume or mute, so the sliders of the other groups stay where they are.
- Pausing Master is the same as `PauseGroups()`, so groups that don't allow pausing keep playing. Its `IsPaused` is true while every group that
  allows pausing is paused.
- It holds groups, not audio. Playing audio in it is an error, and its priority isn't used. Its limit is `AudioOptions.MaxVoices`, so
  setting `MaxVoices` on the group itself is invalid setup.
- To change its display name, description or default volume, set up a group with the name `Master`.

### Limits

`Play` checks the repeat delay first, and then the limits in this order: the audio's own, its group's, the whole game's. At the first limit
that's full, the new voice is compared with the **lowest-priority** voice that counts towards it:

| Lowest priority playing | Result |
|---|---|
| Lower than the new voice's | The oldest voice with that priority is replaced |
| Higher than the new voice's | The new voice is skipped |
| Equal, with `Skip` | The new voice is skipped |
| Equal, with `RemoveOldest` | The oldest voice with that priority is replaced |

- The limit of an audio and its group's limit use the group's strategy. The game-wide limit uses the one in `AudioOptions`.
- At most one voice is replaced per play, since making room at one limit also makes room at the wider ones.
- The old voice is only stopped after the new one has started, so a voice that fails to start never cuts another one off.
- Paused voices count towards the limits.

### Pausing

- `PauseGroups()` pauses every group that allows it, and leaves out the others.
- Naming a group that doesn't allow pausing logs a warning, and the other groups are still paused. Naming one that doesn't exist throws, and then
  nothing is paused. `ResumeGroups` follows the same rules.
- A group is either paused or not. Pausing it twice still takes one `ResumeGroups`.
- `IAudioVoice.Pause` works in every group, and is separate from the group's pause. Resuming the group doesn't resume that voice, but
  `IAudioGroup.Play` does.

### Everything else

1. **Voices.** A voice never controls another one, also when the engine reuses its player. Once it ends it's released, and playing it again
   returns an error. Voices of looping audio aren't released, and `ReleaseWhenEnded` can choose otherwise. Those keep their volume, and
   pausing, resuming or stopping them does nothing until they're played again. A skipped or failed voice can always be tried again.
2. **Preparing.** Creating a voice also creates its player in the engine, so a missing file is noticed early. The player is released when the
   voice ends, is skipped or fails, also if the voice itself can be played again. Only a voice that's never played has to be disposed. With
   `StartImmediately`, the player is only created if the limits allow it to start.
3. **Playback time.** It can be set while playing, while paused, or before playing. Jumping doesn't change whether the voice is paused.
   After it has ended, it starts from the beginning again, unless a time is set.
4. **Volume.** Group volumes are kept by the core and applied straight away, whether or not anything is playing. A voice's own volume starts
   at 1. A volume that isn't a number is ignored and logged.
5. **Looping.** `IsLooping` decides, not the audio file. If the core can't start the next repeat, the voice ends as `Interrupted`.
6. **Following.** The core reads the target's position each frame. On null, it applies `WhenTargetRemoved`. A target that's already gone when
   `Play` is called gives an error, because there's no last position. Setting the position of a voice makes it stop following.
7. **Failures.** They're returned and logged. The same failure of the same audio is logged once until that audio plays again. Failed audio
   doesn't use its repeat delay.
8. **Exceptions.** Only mistakes in the game's code or setup throw. Setup is checked when the system is first created, such as two groups with the
   same name or a limit below 1. Using a group that doesn't exist throws a `KeyNotFoundException`.
9. **Cancelling.** Cancelling the token of a voice stops and releases it before `Cancel` returns, whether it's playing, paused or only prepared.
   Playing it after that does nothing, and isn't an error. A voice only listens to its token while it has a player, so a token that lives
   long doesn't keep ended voices in memory. It must be cancelled on the main thread, like every other call.

## Scenarios

Shared setup for the scenarios. The groups Music, Effects, Ambience, Interface, Dialogue and VoiceChat are set up in the inspector. Music, Interface and VoiceChat don't allow pausing. Music and Dialogue have a higher priority than the others.

```csharp game
using Godot;
using Microsoft.Extensions.DependencyInjection;
using OSK.Petra.Audio.Ports;
using OSK.Petra.DependencyInjection;
using OSK.Petra.Godot.Audio;
using OSK.Petra.Godot.Audio.Scripts;

namespace MyGame;

public partial class Startup : Node
{
    [Export] private AudioEngine _audioEngine = null!;

    public IAudioSystem CreateAudio()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IAudioEngine>(_audioEngine);
        services.AddGodotAudioSystem();

        // Game modules do this for their nodes
        var provider = services.BuildServiceProvider();
        DependencyInjector.InjectDependencies(provider, _audioEngine);

        return provider.GetRequiredService<IAudioSystem>();
    }
}
```

### S1. Button click

```csharp game
using Godot;
using OSK.Petra.Audio;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public partial class S1Menu : Node
{
    [Export] private AudioDefinitionResource _buttonClick = null!;

    public IAudioSystem Audio { get; set; } = null!;

    public void OnButtonPressed() => Audio.Play(_buttonClick);
}
```

### S2. Level music and the pause menu

```csharp game
using OSK.Petra.Audio;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public class S2Level(IAudioSystem audio, AudioDefinitionResource music, AudioDefinitionResource generator)
{
    private IAudioVoice? _music;
    private IAudioVoice? _generator;

    public void Start()
    {
        _music = audio.Play(music).Data;
        _generator = audio.Play(generator).Data;
    }

    // Stays paused after the menu closes, because it's separate from the group's pause
    public void TurnGeneratorOff() => _generator?.Pause();

    // The music and the menu's own audio keep playing, because their groups don't allow pausing
    public void OpenMenu() => audio.PauseGroups();

    public void CloseMenu() => audio.ResumeGroups();

    public void End() => _music?.Stop();
}
```

Pausing only some groups:

```csharp game
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;

namespace MyGame;

public class S2Conversation(IAudioSystem audio)
{
    private static readonly AudioGroupName[] WorldGroups = ["Effects", "Ambience"];

    public void Begin() => audio.PauseGroups(WorldGroups);

    public void End() => audio.ResumeGroups(WorldGroups);
}
```

### S3. Vehicle with an engine loop

The engine loop has `IsLooping`, and the explosion uses `FinishAtLastPosition`.

```csharp game
using Godot;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public partial class S3Vehicle : Node3D
{
    [Export] private AudioDefinitionResource _engineLoop = null!;
    [Export] private AudioDefinitionResource _explosion = null!;

    private ISpatialAudioVoice? _engine;

    public IAudioSystem Audio { get; set; } = null!;

    public void StartEngine() => _engine = Audio.PlayFollowing(_engineLoop, this).Data;

    // Louder with speed, from 0 to 1
    public void SetSpeed(float speed)
    {
        if (_engine is not null)
        {
            _engine.Volume = 0.4f + 0.6f * speed;
        }
    }

    // The engine loop stops by itself when the vehicle is removed
    public void Destroy()
    {
        Audio.PlayFollowing(_explosion, this);
        QueueFree();
    }
}
```

### S4. Fifty explosions in one frame

The explosion has a `MaxVoices` of 8, and the warning is in the Dialogue group.

```csharp game
using Godot;
using OSK.Petra.Audio;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public class S4Airstrike(IAudioSystem audio, AudioDefinitionResource explosion, AudioDefinitionResource warning)
{
    public void Hit(IEnumerable<Vector3> positions)
    {
        foreach (var position in positions)
        {
            audio.PlayAt(explosion, position);
        }

        audio.Play(warning);
    }

    // Only for a caller that wants to know
    public string Describe(Vector3 position)
    {
        var result = audio.PlayAt(explosion, position);
        if (!result.IsSuccessful)
        {
            return $"failed: {result.GetErrorString()}";
        }

        return result.Data.State == AudioState.Skipped ? "skipped" : "playing";
    }
}
```

With `Skip`, 8 explosions play and 42 are skipped. With `RemoveOldest`, all 50 start and the last 8 keep playing. The warning plays either
way, and the music is never cut off by either one.

### S5. Stale handle

```csharp game
using OSK.Petra.Audio;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public class S5Charge(IAudioSystem audio, AudioDefinitionResource charge)
{
    private IAudioVoice? _charge;

    public void Begin() => _charge = audio.Play(charge).Data;

    // Does nothing if the voice has already ended, even if the engine reused its player
    public void Release() => _charge?.Stop();
}
```

### S6. Missing content

A DLC has its own audio resources along with their streams, so the game doesn't refer to files that aren't installed. If the audio of a resource is
missing anyway, playing it fails without breaking the game.

```csharp game
using OSK.Petra.Audio;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public class S6DlcVehicle(IAudioSystem audio, AudioDefinitionResource dlcEngine)
{
    // Called 60 times a second. The failure is logged once, and it works by itself once the resource has its audio
    public void Update() => audio.Play(dlcEngine);
}
```

### S7. No audio device

```csharp game
using OSK.Petra.Audio;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public class S7Cutscene(IAudioSystem audio, AudioDefinitionResource intro)
{
    public async Task PlayLineAsync(CancellationToken cancellationToken)
    {
        var line = audio.Play(intro);
        if (line.IsSuccessful)
        {
            await line.Data.WaitForEndAsync(cancellationToken);
        }

        // Next line
    }
}
```

### S8. Split-screen

The API has nothing for listeners. In Godot, each player's viewport enables its own listener, and Godot plays shared audio once at
the volume of the listener that hears it loudest.

```csharp game
using Godot;
using OSK.Petra.Audio;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public class S8SplitScreen(IAudioSystem audio, AudioDefinitionResource explosion, AudioDefinitionResource lowHealth)
{
    public void Setup(IEnumerable<SubViewport> playerViews)
    {
        foreach (var view in playerViews)
        {
            view.AudioListenerEnable3D = true;
        }
    }

    public void Explode(Vector3 position) => audio.PlayAt(explosion, position);

    // Both players hear this, because they share the speakers
    public void WarnLowHealth() => audio.Play(lowHealth);
}
```

### S9. Volume sliders

```csharp game
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;

namespace MyGame;

public class S9AudioSettings(IAudioSystem audio)
{
    public void Apply(IReadOnlyDictionary<string, float> savedVolumes)
    {
        // Goes through the groups, because a saved one may have been removed from the game since
        foreach (var group in audio.Groups)
        {
            group.Volume = savedVolumes.GetValueOrDefault(group.Name, group.Volume);
        }
    }

    // One slider for each group, including Master and voice chat
    public IEnumerable<(string Label, float Volume)> GetSliders()
        => audio.Groups.Select(group => (group.DisplayName, group.Volume));

    public void OnSliderMoved(IAudioGroup group, float volume) => group.Volume = volume;

    // Silences every group, and brings each one back as it was
    public void SetEverythingMuted(bool isMuted) => audio.Groups[AudioGroupName.Master].IsMuted = isMuted;
}
```

- **Voice chat:** the voice chat library plays on the `VoiceChat` bus, so its volume follows that group.
- **Master:** with Master at 0.5 and Music at 0.5, music plays at 0.25, and the Music slider still shows 0.5. In Godot, this uses the
  `Master` bus, which every other bus ends in.

### S10. Designer adds audio, and a mod adds more

The footstep is an `AudioDefinitionResource` with an `AudioStreamRandomizer` holding its five clips. It needs no code.

```csharp game
using Godot;
using OSK.Petra.Audio;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio.Data;

namespace MyGame;

public class S10Mods(IAudioSystem audio)
{
    // The game decides how a mod's audio is found, such as by its file name
    private readonly Dictionary<string, IAudioDefinition> _audios = [];

    public void Add(string name, string filePath)
        => _audios[name] = new AudioDefinitionResource(AudioStreamOggVorbis.LoadFromFile(filePath), "Effects") { AudioName = name };

    public void Play(string name)
    {
        if (_audios.TryGetValue(name, out var definition))
        {
            audio.Play(definition);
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
    public List<S11FakePlayer> Players { get; } = [];

    public IReadOnlyCollection<IAudioGroupDefinition> Groups { get; init; } = [];

    public int? MaxVoices => 4;

    public Output<AudioInformation> GetInformation(IAudioDefinition audio) => Out.Success(new AudioInformation(new AudioSourceReference(audio)));

    public Output<IAudioPlayer> CreatePlayer(IAudioDefinition audio) => Out.Success<IAudioPlayer>(Add());

    public Output<ISpatialAudioPlayer> CreateSpatialPlayer(IAudioDefinition audio, SpatialPosition position)
        => Out.Success<ISpatialAudioPlayer>(Add());

    public Output ApplyGroup(IAudioGroup group) => Out.Success();

    private S11FakePlayer Add()
    {
        var player = new S11FakePlayer();
        Players.Add(player);

        return player;
    }
}

public class S11FakePlayer : ISpatialAudioPlayer
{
    public bool IsPlaying { get; set; }

    public TimeSpan PlaybackTime { get; set; }

    public float Volume { get; set; }

    public bool IsDisposed { get; private set; }

    public Output Play()
    {
        IsPlaying = true;

        return Out.Success();
    }

    public void SetSpatialPosition(SpatialPosition position) { }

    public void SetVolume(float volume) => Volume = volume;

    public void SetPaused(bool isPaused) { }

    public void Dispose() => IsDisposed = true;
}
```

### S12. Fades are added later

- A game can already write its own fade by changing `IAudioVoice.Volume`.
- Games call `IAudioVoice` and `IAudioSystem` but don't implement them, so `Stop(TimeSpan fadeOut)` can be added without breaking them.
  Engines wouldn't change, because players already have `SetVolume`, and the system has `Update`.
- A new option for an audio is a new property on `IAudioDefinition`. It can have a default implementation, so engines that don't know it yet
  keep working.

### S13. Leaving a house in a city

The house is a scene inside the city. Leaving it stops its audio, and the city keeps playing. Unloading the city stops both.

```csharp game
using Godot;
using OSK.Petra.Audio;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio;
using OSK.Petra.Godot.Audio.Data;
using System.Threading;

namespace MyGame;

public partial class S13Area : Node3D
{
    private readonly CancellationTokenSource _unloaded = new();

    [Export] private AudioDefinitionResource _ambience = null!;
    [Export] private AudioDefinitionResource _door = null!;

    public IAudioSystem Audio { get; set; } = null!;

    public void PlayAmbience() => Audio.Play(_ambience, _unloaded.Token);

    public void OpenDoor(Vector3 position) => Audio.PlayAt(_door, position, _unloaded.Token);

    public override void _ExitTree() => _unloaded.Cancel();
}
```

## What was verified

| Claim | How |
|---|---|
| Every scenario works | The code in this file was run in Godot 4.7.2 headless, in a game that installs both packages: 47 checks |
| `Data` is null on a failed `Output`, so reading `Play(...).Data` never throws. Using it still needs a null check | Run with OSK.Operations.Outputs 1.4.0 |
| The rules above work | 145 unit tests for the core, and 96 other checks of the integration in Godot 4.7.2 headless |
| `IsLooping` overrides the file's own loop setting, and the file isn't changed | Same Godot checks, with WAV, MP3 and Ogg Vorbis files. The integration plays a copy |
| Jumping, resetting and pausing work for 2D, 3D and other audio, also right after starting | Same Godot checks. Godot ignores a pause before a 2D or 3D player has started, and can't move a paused player, so the integration handles both |
| A one-shot still ends without a device, on time | Godot 4.7.2 headless: 0.3s of audio ended after about 0.3s |
| A paused Godot player reports `Playing == false` | Same test. This is why a player's `IsPlaying` isn't checked while paused |
| With several listeners, Godot uses the loudest and doesn't add them together | Measured in S8: near only -6.2 dB, far only -18.7 dB, both -6.2 dB |
| Master and group volumes multiply, also for audio of other libraries | Measured in S9: both at 0.5 is 12 dB quieter, and so is voice chat at 0.25 |
| A missing bus falls back to Master, and can be detected | Same test: `GetBusIndex` returns -1 |

## Not proven

- How anything sounds. Only positions, states and volumes were measured, without a real audio device.
- Looping audio that Godot can't loop by itself, such as an `AudioStreamRandomizer`, restarts with a gap of up to about a frame.
- Using the resource path as the name of an audio in an exported game.
- Godot 4.4 itself. The tests ran on 4.7.2, the installed version.
- Unplugging a device while audio plays.
- Unity. The contract is meant to fit it, but nothing was tried.

## Known weaknesses

- `Play(...).Data` is null if playing failed, as with every `Output`. The compiler doesn't warn about it, so check it before use.
- `PauseGroups` with an empty array pauses every group, because it can't be told apart from a call without names.
- Audio without a name that plays the same file in two groups shares its limit and repeat delay. Setting `AudioName` keeps them apart.
- An engine only accepts its own kind of `IAudioDefinition`. The wrong kind is only found when a voice is created. In return, each engine can
  keep its own settings, such as the distance that audio carries.
- A voice that follows an entity is up to one frame behind it.
- In Godot, a group and its audio bus must have the same name. A mismatch gives an error.
- Two parts of a game that pause the same group affect each other: the first `ResumeGroups` resumes it for both.
- In an exported Godot game, the size of most files isn't known, because only the imported version is included.
- A group that's renamed in the inspector but not in code is only noticed when that code runs, because it throws then.
- The pitch of a voice can't be changed. It isn't in the requirements, and can be added the same way as volume.
- Audio has no volume setting in the inspector. It's set in the audio file, with an `AudioStreamRandomizer`, or in code.

## Decision log

Decisions 1 to 14 come from design A, and "Changed" shows what happened to them later.
Decisions 1 to 32 use the names from before the first review: a sound is now an audio or a voice, a sound handle is a voice, and the engine's
voice is a player.

| # | Chosen | Rejected | Why |
|---|---|---|---|
| 1 | Limits live in the core and are set by the application | Leaving limits to the engine | Consistent and testable. Godot's limit is per node with no priorities |
| 2 | Groups defined by the game | A fixed list | Games differ. **Changed:** "categories" are now called groups, and are set up in the inspector (16) |
| 3 | No music sequencing | Crossfades, playlists, layers | Not a requirement |
| 4 | Voice chat volume only | Voice transport or capture | Networking is out of scope |
| 5 | Errors returned as `Output` | Exceptions at runtime | Audio should never crash a game |
| 6 | The game connects Settings to Audio | A dependency between them | Keeps the domains separate |
| 7 | Fades stay out, but can be added | A fade duration now | Kept the requirement as it was. A game can now write its own with 20 |
| 8 | Every scenario has a pass condition | Judging by feel | Steps 3, 4 and 7 use the same test |
| 9 | A skipped sound is a success with the state `Skipped` | An error, or a null handle | It's normal, and callers can ignore it |
| 10 | The core reads positions and pushes them to the engine | Attaching players to entities | V2 did the latter in each engine, and its Godot version threw every frame |
| 11 | The engine raises `Updated` | `IAudioSystem.Update`, as in Assets | Game code can't forget or repeat it. **Changed:** it's `Update` after all (45) |
| 12 | Clip variation is part of the content | Variation in the core | Godot already has it, with an inspector |
| 13 | One way to add sounds by id, `AddSounds` | A provider as in Achievements | **Changed:** only needed for mods and code without the resource (15), and later removed (54) |
| 14 | No listener API | Listeners in the core | Godot already handles them |
| 15 | Playing a sound resource directly, as in V2 | Ids only | Nothing to register, and no id to mistype |
| 16 | Groups set up in the inspector and provided by the engine, as in V2 | A list of names in `AudioOptions` | One place for the display name, volume, pausing and limits |
| 17 | Looping is a setting of the sound, as in V2 | Leaving it to the audio file | Visible next to the sound's other settings |
| 18 | At a limit, priority decides first, then a strategy: `Skip` or `RemoveOldest` | V2's removal of the earliest or latest sound, without priorities | V2 cut off the music first |
| 19 | No `RemoveNewest` | Including it as a third strategy | In a burst, one slot keeps getting cut off and restarted. `Skip` also protects older sounds. **Best case for it:** V2 had it, and the latest sound is always heard while long-running ones survive. It can be added later |
| 20 | A volume for each playing sound, `ISoundHandle.Volume` | Volume per group only | Wanted for flexibility, such as an engine that gets louder with speed |
| 21 | `Pause` and `Resume` with `PauseOptions`, and groups that opt out | Pausing one group at a time | One call for a pause menu, and a filter when needed. **Changed:** now `PauseGroups` with names (58) |
| 22 | No sound events | V2's 13 event types | The handle covers knowing when a sound ends. **Best case for them:** reacting to every sound, such as for subtitles. One event can be added later |
| 23 | No user-managed sounds | Sounds that are kept and replayed | Playing again does the same. **Best case for them:** preparing a sound before it's needed. It can be added later. **Changed:** voices can be created, played again and reset (35) |
| 24 | Volumes are always from 0 to 1 | V2's reading of values above 1 as percentages | 1.5 would become 1.5% |
| 25 | A sound's own limit uses its group's strategy | A strategy on each sound | One setting less on every sound. It can be added later as an override |
| 26 | In Godot, a sound refers to its group's resource | Typing the group's name on each sound | It can't be mistyped |
| 27 | No default group. A sound without a group gives an error | V2's default group | A forgotten group is noticed, instead of having the wrong volume |
| 28 | Master is a special group that always exists and controls every group beneath it | Treating it as an ordinary group, which I had proposed | It's a group of groups, so it needs its own rules |
| 29 | The engine applies Master to all audio, such as with Godot's `Master` bus | The core multiplying it into each group's volume | It also reaches audio that isn't in any group. Doing both would apply it twice |
| 30 | The core repeats looping sounds, unless the engine does it without a gap | Every engine must loop by itself | Keeps engines simple. V2 left this to each engine |
| 31 | A replaced sound stops after the new one has started | Making room first | A missing file never cuts off a working sound |
| 32 | In step 6, this replaces V2's code in place | Keeping both, or migrating step by step | Nothing published depends on V2, and it stays in the git history |
| 33 | Names use Audio instead of Sound | Sound | Your preference, and it matches the library's name. The size limits became `MaxVoices`, because they count voices |
| 34 | `AudioName` | A GUID | It's readable in logs, code and mods, and works as a stable name for limits. **Best case for a GUID:** it can never clash |
| 35 | The game can create a voice, start it, and play it again | Only getting a handle for something that's already playing | It can be set up first, such as with a start position. `IAudioSystem.Play` still does both in one call |
| 36 | `IAudioVoice` and `ISpatialAudioVoice` | One type where the world position sometimes does nothing | A voice only has what works for it |
| 37 | `PlaybackPosition` and `WorldPosition` | `Position` for either of them | "Position" alone can mean both. **Changed:** now `PlaybackTime` (46) and `SpatialPosition` (47) |
| 38 | `PlaybackPosition` is a time | A position in bytes | Bytes differ for each format, and Godot and Unity both use time |
| 39 | `IsPlaying`, next to `State` | `HasFinished` | It's the usual name. `State` still tells how the voice ended |
| 40 | `AudioInformation` only has facts that don't change. The position is on the voice | The current position in it as well | The information would be out of date a moment after getting it |
| 41 | `IAudioGroup` is live, and changes apply immediately | A read-only copy of the group's state | One object to keep and use. Adding audio stays with the system |
| 42 | Voices and groups share `IAudioControl`. `Play` on a group continues its paused voices | Separate, similar methods | The same controls everywhere. A group doesn't remember audio that has ended, so there's nothing else for it to start. **Changed:** now `IAudioHandler` (61) |
| 43 | A group that doesn't exist is logged, and does nothing | Returning null, or an `Output` | `GetGroup("SFX").Volume = 0.2f` stays one line and can't crash the game. **Changed:** it throws (60) |
| 44 | Games use `IAudioVoice`, and engines implement the smaller `IAudioPlayer` | One interface for both | Limits, group pausing and playing again are done once in the core, not in every engine. The Godot node is now `AudioEngine`, so it isn't confused with a player |
| 45 | `IAudioSystem.Update(TimeSpan deltaTime)`, which the Godot node calls | An event on the engine | Your other systems work like this. The node gets the system with `[Inject]`, as `InputManager` does, and reports an error if it's missing. **Best case for the event:** a game with its own engine can't forget it |
| 46 | `PlaybackTime`, a `TimeSpan` | An index of samples or bytes, as a `long` | Godot plays and seeks in seconds, and doesn't give a sample rate for MP3. **Best case for an index:** it's exact, which helps with syncing to a beat. It can be added later where the rate is known |
| 47 | `SpatialPosition` | `WorldPosition`, `AudioPosition` | "World" can mean a planet or level in a game. `AudioPosition` could be mistaken for the position in the clip. It also matches `ISpatialAudioVoice` |
| 48 | `ToSpatialPosition()` for Godot's vectors, and implicit operators for those of `System.Numerics` | Implicit operators for both | C# only allows an operator inside one of its two types, and the core can't refer to Godot |
| 49 | `AudioInformation.Reference` is an `AudioFileReference` or an `AudioSourceReference` | A nullable file name and path | A file always has a path and name. Only facts that the engine may not know are nullable |
| 50 | The system and engine create, and `Play` is on the voice and player. `Play` on the system is an extension | `Play` on the system, `StartPlayer` on the engine | Each method does what its name says, and a missing file is noticed when creating. Button clicks still take one line |
| 51 | `AudioVoiceOptions` when creating a voice | More overloads, or options for the engine as well | One place for `StartImmediately`, `ReleaseWhenEnded`, `Volume` and `PlaybackTime`. The core applies them, so every engine behaves the same |
| 52 | Voices are released when they end, except those of looping audio, unless `ReleaseWhenEnded` is set | Keeping every voice | A replayed voice gives a clear error, instead of a forgotten one leaking silently |
| 53 | A voice that has ended never keeps its player, also if it can be played again | Keeping the player for the next time | Otherwise, the loop of every removed vehicle would leave a node behind. Playing again creates a new one |
| 54 | No playing by name | `AddAudio` and `Play(AudioName)` | There's no use for it now, and it doubled the methods for creating and playing. **Best case for it:** mods and network messages that only have a name. A dictionary in the game does the same, and it can be added later |
| 55 | `IAudioDefinition` and `IAudioGroupDefinition`, implemented by the Godot resources | Classes that the resources are converted to | An exported resource is passed in directly. The engine gets it back, so `object Content` and most of the Godot extensions aren't needed |
| 56 | `new AudioDefinitionResource(stream, "SFX")` for audio that has no resource | Playing a stream without a definition | It needs a group anyway, for its volume and limits. Without a name or path of its own, it's identified by the path of its stream, so that limits and repeat delays still work |
| 57 | A voice keeps the name it was created with, and a group its name | Reading the name from the definition each time | A definition can now change while it's used, and that shouldn't mix up limits. The other settings are read when they're needed |
| 58 | `PauseGroups("SFX", "Ambience")` and `ResumeGroups` | `Pause` and `Resume` with `PauseOptions` | The name says what they affect, and the options only held a list of names |
| 59 | `Groups["SFX"].Volume` as the only way to change a group | An indexer on the system, or `GetGroup`, `SetGroupVolume` and `MuteGroup` | One way instead of three. An indexer on the system would be unclear, because it also creates voices |
| 60 | A group that doesn't exist throws, with the names of those that do | Logging it, or returning an `Output` | It's a mistake in code or setup, not something that happens in a correct game. **Best case for logging:** a renamed group can't break a shipped game. But a volume slider that does nothing is harder to notice |
| 61 | `IAudioHandler` | `IAudioControl` | It handles audio, as `IAbilityHandler` and `IEffectHandler` in the Abilities library handle theirs |
| 62 | `RepeatDelay` | `Cooldown` | In games, a cooldown sounds like spells and abilities |
| 63 | The audio to play isn't nullable. Passing null anyway is still a logged error | A nullable parameter | Playing always needs audio, and the compiler now says so. The check stays for a field that's forgotten in the inspector, which the compiler can't see |
| 64 | In the Godot package, resources are in `Data`, the node in `Scripts`, and extension methods in the root namespace | Everything in the root namespace | It matches the other Petra Godot projects |
| 65 | A `CancellationToken` in `AudioVoiceOptions` | Only `Stop` on each voice, which I had proposed when comparing with V2 | A level can stop everything it started without keeping track of its voices, and a scene inside it can have its own token. V2 kept ended sounds in memory for as long as the token lived, and this doesn't |
| 66 | The game adds the `AudioEngine` node to its services as `IAudioEngine` | Passing the node to `AddGodotAudioSystem` | Your decision. The game may have to search the scene tree for the node, so it chooses how to get it |
| 67 | Creating and playing can take just a cancellation token, also at a position or following a node | Options for every token | It's the most common setting, and V2 had it on every form as well. Anything more needs the options. `Play` with neither uses the overload with the token, so the options aren't optional there |
| 68 | A nullable `Description` on groups | An empty text when there's none | A settings screen can tell players what a group is for. Null makes it clear that there's nothing to show. In Godot, an empty field counts as none |
| 69 | `Stream` is the only way to set the audio of a resource | `StreamPath`, a file that's loaded when it's first needed | Two fields for the same thing were confusing. DLC is made like any other content, with its own resources, so the path had no use. It can be added later |
| 70 | The Godot resources are `[Tool]` classes | Plain classes | Otherwise, the editor can't assign them to a game script that's a `[Tool]` itself, and logs an `InvalidCastException`. The resources of the other Petra projects do the same |
