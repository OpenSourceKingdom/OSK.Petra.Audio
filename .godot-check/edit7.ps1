$ErrorActionPreference = 'Stop'
$u = New-Object Text.UTF8Encoding $false
$repo = 'C:\Users\Anonymous\source\osk\OSK.Petra.Audio'
$kept = 'C:\Users\Anonymous\.claude\projects\C--Users-Anonymous-source-osk\0f7f421d-e782-4314-9226-c7d6df9e31cb'

function Update-Code($path, $pairs)
{
    $raw = [IO.File]::ReadAllText($path, $u)
    $crlf = $raw.Contains("`r`n")
    $text = $raw.Replace("`r`n", "`n")
    for ($i = 0; $i -lt $pairs.Count; $i += 2)
    {
        $old = $pairs[$i].Replace("`r`n", "`n"); $new = $pairs[$i + 1].Replace("`r`n", "`n")
        $count = ([regex]::Matches($text, [regex]::Escape($old))).Count
        if ($count -ne 1) { throw "$path : found $count times: $old" }
        $text = $text.Replace($old, $new)
    }
    if ($crlf) { $text = $text.Replace("`n", "`r`n") }
    [IO.File]::WriteAllText($path, $text, $u)
    "edited $path"
}

Update-Code "$repo\src\OSK.Petra.Godot.Audio\Scripts\AudioEngine.cs" @(
'        var busIndex = AudioServer.GetBusIndex(group.Name.Name);
        if (busIndex < 0)
        {
            return MissingBus(group.Name);
        }

', '        // Godot always has a first bus that every other bus ends in, even if the project renamed it
        var busIndex = group.IsMaster ? 0 : GetOrAddBus(group.Name);
',
'        // Godot would play it on the Master bus instead, where the volume of the group doesn''t apply
        if (AudioServer.GetBusIndex(audio.Group.Name) < 0)
        {
            return MissingBus(audio.Group).As<AudioStream>();
        }

', '',
'    private static Output MissingBus(string bus)
        => Out.DataNotFound($"There''s no audio bus named \"{bus}\". Add it to the project''s audio bus layout.");
', '    private static int GetOrAddBus(string name)
    {
        var busIndex = AudioServer.GetBusIndex(name);
        if (busIndex >= 0)
        {
            return busIndex;
        }

        AudioServer.AddBus();
        busIndex = AudioServer.BusCount - 1;
        AudioServer.SetBusName(busIndex, name);

        return busIndex;
    }
')

Update-Code "$repo\src\OSK.Petra.Godot.Audio\Data\AudioGroupDefinitionResource.cs" @(
'/// <item>Each group needs an audio bus with the same name. The volume of that bus is replaced by the group''s volume.</item>', '/// <item>The group plays on the audio bus with the same name, which is created when the game runs if there isn''t one. The group''s volume replaces that of the bus.</item>',
'    /// The name of the group, which is also the name of its audio bus.', '    /// The name of the group.')

$pairs = @(
'1. In Godot''s **Audio** panel, add a bus for each group, such as `Music` and `SFX`.
2. Create an `AudioGroupDefinitionResource` for each group. Its `GroupName` must be the name of the bus.
3. Add an', '1. Create an `AudioGroupDefinitionResource` for each group, such as `Music` and `SFX`.
2. Add an',
'
4. Create an `AudioDefinitionResource`', '
3. Create an `AudioDefinitionResource`',
'
5. Register the node', '
4. Register the node',
'
6. The node updates', '
5. The node updates',
'- The volume of a group replaces the volume of its bus. Audio from other libraries follows a group if it plays on the group''s bus.', '- Each group plays on the Godot audio bus with its name, which is created when the game runs. There''s nothing to set up. To add effects such as
  reverb to a group, add a bus with its name in Godot''s **Audio** panel yourself. The volume of the group replaces that of the bus.
- Audio from other libraries follows a group if it plays on the group''s bus.')
Update-Code "$repo\README.md" $pairs
Update-Code "$repo\docs\overview.md" $pairs

Update-Code "$repo\design-final.md" @(
'(decisions 33 to 70)', '(decisions 33 to 71)',
'| A missing bus falls back to Master, and can be detected | Same test: `GetBusIndex` returns -1 |', '| Groups need no audio buses to be set up | The scenarios run in a game without any, including the measured volumes of S9 |',
'- In Godot, a group and its audio bus must have the same name. A mismatch gives an error.', '- In Godot, a group whose name doesn''t match the bus that was made for it gets a new bus, without the effects of the other one.',
'both packages: 47 checks', 'both packages: 48 checks')
$path = "$repo\design-final.md"
$raw = [IO.File]::ReadAllText($path, $u); $nl = if ($raw.Contains("`r`n")) { "`r`n" } else { "`n" }
[IO.File]::WriteAllText($path, $raw.TrimEnd() + $nl + '| 71 | In Godot, a group creates its audio bus if there isn''t one | An error for a missing bus, or not using buses at all | Naming groups and creating buses was the same setup twice, and V2 didn''t need it. Buses are still used, because they apply a group''s volume to audio of other libraries, such as voice chat, and can have effects |' + $nl, $u)

Update-Code "$kept\godot-check\Main.cs" @(
'        Check("missing bus", _audio.Play(Sound(Wav(0.1), group: noBus)).GetErrorString().Contains("NoBus"));
', '        var onNewBus = _audio.Play(Sound(Wav(0.1), group: noBus));
        Check("bus is created for its group only", onNewBus.IsSuccessful && AudioServer.GetBusIndex("NoBus") == 4 && AudioServer.BusCount == 5, AudioServer.BusCount);
        onNewBus.Data?.Stop();
')
Update-Code "$kept\godot-game\ScenarioMain.cs" @(
'            AudioServer.AddBus();
            AudioServer.SetBusName(AudioServer.BusCount - 1, name);
', '',
'        Check("Setup descriptions"', '        Check("Setup needs no buses", AudioServer.BusCount == 7 && _groups.Keys.All(name => AudioServer.GetBusSend(AudioServer.GetBusIndex(name)) == "Master"));
        Check("Setup descriptions"')
