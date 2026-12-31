# Comparing design A with V2

See [design A](design-a.md) and [V2 (design B)](design-b.md).

**Read this with one caution:** V2 was run, and design A only exists on paper. V2's column shows real results. A's column shows what its
rules promise, which stays unproven until step 7.

## Scenarios

| Scenario | V2, as tested | Can V2's API be fixed without breaking it? | A, as designed |
|---|---|---|---|
| S1 Button click | Passes, with no registration or id | Not needed | Passes, but needs a registered id |
| S2 Pause menu | Fails | Yes, mostly bugs | Passes |
| S3 Vehicle | Partly | Yes, but in every engine | Passes |
| S4 Fifty explosions | Partly | Partly. It has no way to report a skipped sound | Passes |
| S5 Stale handle | Fails | Yes, a bug | Passes |
| S6 Missing content | Fails | No. Errors are exceptions | Passes |
| S7 No device | Passes, with more code | Yes, by adding a method | Passes |
| S8 Split-screen | Passes | Not needed | Passes |
| S9 Volume sliders | Fails | Own sounds yes, voice chat no | Passes |
| S10 Designer and mod | Partly | Yes, by adding options | Passes |
| S11 Another engine | Partly | No. The engine contract asks for too much | Passes |
| S12 Fades | Passes | Not needed | Passes |

About half of V2's failures are bugs, not design problems. Three are in the design: errors, voice chat and the engine contract.

## Part by part

"Change" means keep the idea but alter it. "Replace" means use design A's version.

| Part of V2 | Recommendation | Why |
|---|---|---|
| Playing a resource directly, `CreateAudioSource(_click)` | **Keep** | Better than A for most game code: nothing to register, and no id to mistype |
| Groups set up in the inspector, with a display name, default volume and limit | **Keep** | Better than A, which lists categories in code and repeats the names in Godot's bus layout |
| Loop as a setting of the sound | **Keep** | Better than A, where it's hidden in the audio file's import settings |
| Removing the earliest sound at the limit | **Change** | Useful for rapid sounds, but it cuts off music. Make it a choice for each sound, next to priorities |
| `IAudioService` | **Change** | Same role. Rename it to `IAudioSystem`, and return `Output` instead of throwing |
| Custom position modes, `GetPosition()` | **Change** | Same idea as A's `ISoundTarget`, but it can't say that the entity is gone |
| Group limits | **Change** | Keep a limit for each category, along with the total and each sound's own |
| Configuration builders | **Replace** | Three builders and two overloads each, for what a sound and a placement can say |
| `IAudioChannel`, shared by sounds and groups | **Replace** | Groups and sounds need different controls. Sharing them is behind bugs 6 and 18 |
| Nested groups and the master group | **Replace** | Godot's audio buses already do this, and also reach audio from other libraries |
| `IAudioEngine` and `IAudioPlayer` | **Replace** | Each engine must write looping, following, cleanup and resuming. V2's three Godot players repeat the same code |
| Channel and player events | **Replace** | 13 public types. Only one channel event is ever raised. `WaitForEndAsync` covers the scenarios |
| `UserManaged` sounds and `Reset` | **Replace** | No requirement needs them. Playing the sound again does the same |
| Cancellation tokens | **Replace** | `Stop` does the same, and long-lived tokens keep ended sounds in memory |

The core would go from 43 public types to about 16, before the additions below.

## The best case for replacing V2 entirely

- Three requirements can't be met without breaking its API: errors as `Output` (R13), voice chat volume (R10) and telling a skipped sound
  from a failed one (R14).
- Its most used feature, volume, doesn't work, so little working behavior would be lost.
- Its engine contract puts the hard parts in the integration. A Unity version would have to solve them all again.
- It has no tests of its own, so fixing it safely means writing the same tests as a new version.
- Nothing published depends on it, so this is the cheapest time to break it.

## The best case for keeping V2 as it is

- It exists, builds, and plays sounds in Godot today. Design A has never played one.
- Most failures are small, known bugs. Volume, pausing, limits and stale handles could be fixed without changing its API.
- Playing a resource directly, inspector groups and the loop setting are better for daily use than design A's first draft.
- It came from a real game, so its features may answer needs that aren't in our requirements, such as a volume for each sound.
- Design A's rules look clean partly because nobody has tried to implement them.

## Recommendation

**Build design A's core, with V2's way of setting up and playing sounds.** Keeping V2 would still mean breaking its entry point, its engine
contract and its error handling, which is most of the library.

Proposed changes to design A:

1. **Play a sound directly.** Add `Play(SoundDefinition, SoundPlacement?)`, and Godot methods that take a `SoundResource`. Ids and
   `AddSounds` stay for mods and for code that doesn't have the resource.
2. **Set up categories in the inspector.** Each has a name, display name, default volume and optional limit, and the engine provides them.
   This replaces `AudioOptions.Categories`.
3. **Add `IsLooping` to `SoundDefinition`.** The Godot integration uses seamless looping if the audio supports it, and otherwise restarts it.
4. **Add a choice for each sound at its limit:** skip the new one, or replace the oldest. Skipping stays the default.

## Questions for step 5

1. Do you agree with the recommendation, and with the four changes?
2. Did your game use a sound's own volume, `UserManaged` sounds or the events? Design A has none of them.
3. V2 lets a category opt out of pausing (`AllowPausing`), so one call pauses the game's audio. In design A, the game pauses each category
   itself. Is one call worth adding?
