# OSK.Petra.Audio

Provides an engine-agnostic system for playing a game's audio, such as music, sound effects and dialogue. You describe your audio and
groups, and the library handles limits, priorities, pausing, looping and following game entities. The engine only plays the audio.

## Packages

| Package | What it contains |
|---|---|
| `OSK.Petra.Audio` | The engine-agnostic audio system |
| `OSK.Petra.Godot.Audio` | Plays the audio in Godot, with resources to configure audio and groups |

## Concepts

- `IAudioSystem`: The entry point. It creates voices, and gives access to the groups.
- `IAudioVoice`: One playing of an audio. Play, pause, reset or stop it, and change its volume or playback time.
- `ISpatialAudioVoice`: A voice at a 2D or 3D position in the game, which can be moved.
- `IAudioGroup`: Controls all the audio of a group at once, such as music or voice chat.
- `IAudioDefinition` and `IAudioGroupDefinition`: Describe an audio or a group, and its rules. The resources of the Godot package implement them.
- `IAudioEngine`: Plays the audio with a game engine. The Godot package has one.

## Getting started in Godot

1. Create an `AudioGroupDefinitionResource` for each group, such as `Music` and `SFX`.
2. Add an `AudioEngine` node that stays for the whole game, such as in an autoload scene, and list the groups on it.
3. Create an `AudioDefinitionResource` for each audio, and choose its group and stream.
4. Register the node as the `IAudioEngine`, along with the audio system:

```csharp
services.AddSingleton<IAudioEngine>(audioEngine);
services.AddGodotAudioSystem();
```

   To find the node in the scene tree instead, use `AddSingletonNode<IAudioEngine, AudioEngine>(rootNode)` from the package
   `OSK.Extensions.Petra.Godot.DependencyInjection`.

5. The node updates the audio system every frame, and gets it with `[Inject]`. A `GameServiceModule` injects it into its child nodes. Without
   modules, do it yourself after building the services:

```csharp
DependencyInjector.InjectDependencies(serviceProvider, audioEngine);
```

Then play audio:

```csharp
public partial class Vehicle : Node3D
{
    [Export]
    private AudioDefinitionResource _engineLoop;

    [Export]
    private AudioDefinitionResource _explosion;

    private ISpatialAudioVoice _engine;

    public IAudioSystem Audio { get; set; }

    public void StartEngine() => _engine = Audio.PlayFollowing(_engineLoop, this).Data;

    public void SetSpeed(float speed)
    {
        if (_engine is not null)
        {
            _engine.Volume = 0.4f + 0.6f * speed;
        }
    }

    public void Explode() => Audio.PlayAt(_explosion, GlobalPosition);
}
```

- `Play` is heard everywhere, `PlayAt` plays at a fixed position, and `PlayFollowing` follows a node until it leaves the scene tree.
- When that node is removed, the audio plays to its end where the node last was. Set `WhenTargetRemoved` to `Stop` to cut it off instead. Looping
  audio always stops.
- These take Godot's vectors and nodes. Anywhere else, `ToSpatialPosition()` converts a `Vector2` or `Vector3`.
- Each group plays on the Godot audio bus with its name, which is created when the game runs. There's nothing to set up. To add effects such as
  reverb to a group, add a bus with its name in Godot's **Audio** panel yourself. The volume of the group replaces that of the bus.
- Audio from other libraries follows a group if it plays on the group's bus.
- For several clips, or a random pitch and volume, use an `AudioStreamRandomizer` as the stream.

## Playing audio

`Play` returns an `Output` with the voice. Most games can ignore errors, because they're logged and never thrown:

```csharp
var output = audio.Play(gunshot);
if (!output.IsSuccessful)
{
    // It can't be played, such as when its file is missing
    return;
}

if (output.Data.State == AudioState.Skipped)
{
    // Nothing is wrong, but it was held back by a limit or repeat delay
    return;
}

await output.Data.WaitForEndAsync();
```

- Every `Play` on the system makes a separate voice. A voice is still safe to use after it has ended.
- An error that repeats, such as in code that runs every frame, is only logged once until the audio plays again.
- Use the audio system from the game's main thread.

To play a stream that has no resource of its own, create one with the name of its group:

```csharp
var horn = new AudioDefinitionResource(stream, "SFX") { RepeatDelay = new TimeSpanResource(TimeSpan.FromMilliseconds(50)) };
audio.Play(horn);
```

- `Play` is an extension method, which needs `using OSK.Petra.Audio;`. `TimeSpanResource` needs `using OSK.Petra.Godot.Primitives.Data;`.
- Limits and repeat delays are shared by audio with the same name. Without an `AudioName`, that's the path of the resource, or else of its stream.
  Keep the resource if neither has a path, such as for a stream that's created in code.

## Repeat delay

`RepeatDelay` is the time after an audio starts before it can start again. In Godot, it's a `TimeSpanResource`. For example, with 50 milliseconds,
picking up ten coins at once plays one coin sound instead of ten on top of each other. It's off by default, and voices that it holds back
are `Skipped`.

## Voices

Create a voice to decide yourself when it starts, or to play it again later. `Play` is the same as creating a voice with
`StartImmediately`:

```csharp
var output = audio.CreateVoice(music, new AudioVoiceOptions { ReleaseWhenEnded = false, Volume = 0.5f });
if (!output.IsSuccessful)
{
    return;
}

var voice = output.Data;
voice.PlaybackTime = TimeSpan.FromSeconds(5);
voice.Play();

voice.Pause();
voice.Resume();
voice.Reset();
voice.Stop();
voice.Dispose();
```

- A created voice is silent until you call `Play` on it. To hear audio right away, use `Play` on the system instead of `CreateVoice`.
- A voice is released once it ends, and playing it again returns an error. Voices of looping audio aren't released, so they can be played
  again. Set `ReleaseWhenEnded` to choose for yourself.
- Creating a voice already prepares it in the engine, so a missing file is noticed right away. Call `Dispose` on a voice that you never play,
  or it stays prepared. After a voice has ended, it doesn't hold on to anything, so there's nothing to dispose.
- `PlaybackTime` is how far into the audio the voice is. Set it at any time to jump, or before playing to start there.
- `Reset` goes back to the beginning without changing whether it's playing or paused. `Stop` ends it.
- `Play` starts a voice that isn't active, and resumes one that's paused. Limits and repeat delays apply each time it starts.
- `Information` has the length of the audio and a `Reference` to where it comes from: an `AudioFileReference` with the path, name and size, or
  an `AudioSourceReference` with the engine's object. A length or size that the engine doesn't know is null. In an exported Godot game, that
  includes the size of most files.
- `ISpatialAudioVoice` also has `SpatialPosition` and `SetSpatialPosition`. Moving a voice that follows a node stops it from following.

## Stopping audio with a level

Give the voices of a level the same `CancellationToken`, and cancel it when the level is unloaded. They all stop immediately, so the game doesn't
have to keep track of them:

```csharp
public partial class House : Node3D
{
    private readonly CancellationTokenSource _unloaded = new();

    [Export]
    private AudioDefinitionResource _clock;

    public IAudioSystem Audio { get; set; }

    public void StartClock() => Audio.Play(_clock, _unloaded.Token);

    public override void _ExitTree() => _unloaded.Cancel();
}
```

- Every method that creates or plays a voice takes a token. With other settings, set it in `AudioVoiceOptions` instead.
- Each scene can have its own token. Leaving a house stops the audio of the house, while the city around it keeps playing.
- The voices are released, including those of looping audio and those that haven't been played yet.
- Playing with a token that's already cancelled does nothing. It isn't an error, and the voice is `Stopped`.
- Cancel the token from the game's main thread. `CancelAfter` cancels from another thread, so don't use it here.
- The token of `WaitForEndAsync` is separate. It only cancels waiting, and the voice keeps playing.

## Groups

```csharp
var group = audio.Groups["SFX"];
group.Volume = 0.2f;
group.IsMuted = true;
group.Pause();
group.Resume();
group.Stop();

audio.Groups[AudioGroupName.Master].Volume = 0.8f;
```

- Changes apply immediately to every voice in the group. The volume of each voice itself stays the same.
- Volumes are from 0 to 1. Divide a percentage by 100 first. Anything above 1 plays at 1 and logs a warning.
- `Master` always exists and holds every other group. Its volume and mute apply on top of theirs, and never change them.
- Go through `Groups` for every group, such as to show volume sliders with their `DisplayName`. `Description` can tell players what the group is for,
  and is null if there's none.
- A name that doesn't exist throws a `KeyNotFoundException` that lists the groups. Names are case-sensitive, so it helps to keep them in one
  static class.
- The library doesn't save volumes. Set them again when the game starts.

## Pausing

```csharp
audio.PauseGroups();
audio.PauseGroups("SFX", "Ambience");
audio.ResumeGroups();
```

- `PauseGroups()` pauses every group with `AllowPausing`. Turn that off for groups that should keep playing in a pause menu, such as music. Naming one of
  those logs a warning, and it keeps playing.
- Voices continue from where they were paused. Voices that are started in a paused group wait until it's resumed.
- A voice that was paused with its own `Pause` stays paused when its group is resumed. `Play` on the group continues those as well.
- In Godot, pausing the scene tree doesn't pause audio.

## Limits

`MaxVoices` can be set for an audio, for a group and for the whole game (`AudioOptions.MaxVoices`, 32 by default). At a limit, the new
voice is compared with the least important one that's active:

| Priority of the least important voice | What happens |
|---|---|
| Lower than the new voice's | It's replaced by the new voice |
| Higher than the new voice's | The new voice is skipped |
| The same | It depends on the `LimitStrategy`: `Skip` the new voice, or `RemoveOldest` |

- An audio has the priority of its group, unless it sets its own.
- The limit of an audio uses the strategy of its group. The limit of the whole game uses the one in `AudioOptions`.

```csharp
services.AddGodotAudioSystem(options => options.MaxVoices = 64);
```

## Other engines

Implement `IAudioEngine`, `IAudioPlayer` and `ISpatialAudioPlayer`, along with `IAudioDefinition` and `IAudioGroupDefinition` for what games
configure. The engine gets the same definition back to play it, so it can hold anything the engine needs. Then register the engine with the audio system. Logging is required as
well:

```csharp
services.AddLogging();
services.AddSingleton<IAudioEngine>(myEngine);
services.AddAudioSystem();
```

The engine creates players, which play, move and pause a single voice, and applies the volume of groups. The audio system decides everything
else. Call its `Update` once every frame, including while the game is paused:

```csharp
audio.Update(deltaTime);
```

# Documentation
A [Docs Page](https://opensourcekingdom.github.io/OSK.Petra.Audio/index.html) is available to help with code search

# Contributions and Issues
Any and all contributions are appreciated! Please be sure to follow the branch naming convention OSK-{issue number}-{deliminated}-{branch}-{name} as current workflows rely on it for automatic issue closure. Please submit issues for discussion and tracking using the github issue tracker.
