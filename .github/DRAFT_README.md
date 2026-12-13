# UniCortex

> [!CAUTION]
> This project is still under active development. The API and command structure may change without notice.

A toolkit for controlling Unity Editor externally via REST API, MCP (Model Context Protocol), and CLI.

UniCortex can be used in two ways:

1. As an **MCP server** for AI agents such as Claude Code or Codex CLI
2. As a **CLI tool** for direct terminal-based control

In both cases, you must install the UniCortex Unity package into the target Unity project first.

## Requirements

- Unity 2022.3 or later
- .NET 10 SDK (for MCP server and CLI)

## Installation

Add via Unity Package Manager using a Git URL:

1. Open Package Manager
2. Click the `+` button
3. Select "Add package from git URL"
4. Enter the following URL:

```
https://github.com/VeyronSakai/UniCortex.git
```

## Use UniCortex as an MCP Server

Use this mode when you want an MCP client to call Unity operations as tools. The UniCortex Unity package must be installed in the target Unity project.

### MCP Server Setup

Add the following MCP server configuration to your MCP client's settings file (e.g., `.mcp.json`, `claude_desktop_config.json`, etc.). Refer to your client's documentation for the exact configuration location.

```json
{
  "mcpServers": {
    "Unity": {
      "type": "stdio",
      "command": "bash",
      "args": ["-c", "dotnet run --project ${UNICORTEX_PROJECT_PATH}/Library/PackageCache/com.veyron-sakai.uni-cortex@*/Tools~/UniCortex.Mcp/"],
      "env": {
        "UNICORTEX_PROJECT_PATH": "/path/to/your/unity/project"
      }
    }
  }
}
```

Replace `/path/to/your/unity/project` with the absolute path of your Unity project. After saving the configuration, restart the client to apply the changes.

The MCP server reads the URL and the session's token from `Library/UniCortex/config.json` (written automatically when Unity Editor starts) and connects to the HTTP server.

No pre-build or tool installation is required. The MCP server is built and started automatically via `dotnet run`.

Alternatively, you can specify the URL directly via the `UNICORTEX_URL` environment variable (takes priority over `UNICORTEX_PROJECT_PATH`). The token is still read from `config.json` under `UNICORTEX_PROJECT_PATH`; without `UNICORTEX_PROJECT_PATH`, set the `UNICORTEX_TOKEN` environment variable too (the token changes when the Editor restarts):

```json
{
  "mcpServers": {
    "Unity": {
      "type": "stdio",
      "command": "bash",
      "args": ["-c", "dotnet run --project ${UNICORTEX_PROJECT_PATH}/Library/PackageCache/com.veyron-sakai.uni-cortex@*/Tools~/UniCortex.Mcp/"],
      "env": {
        "UNICORTEX_PROJECT_PATH": "/path/to/your/unity/project",
        "UNICORTEX_URL": "http://localhost:12345"
      }
    }
  }
}
```

### Available MCP Tools

The MCP server exposes the following built-in tools.

#### Editor Control

| Tool | Description |
|------|-------------|
| `ping_editor` | Check connectivity with the Unity Editor |
| `enter_play_mode` | Start Play Mode |
| `exit_play_mode` | Stop Play Mode |
| `get_editor_status` | Get the current state of the Unity Editor (play mode, paused) |
| `pause_editor` | Pause the Unity Editor. Use with `step_editor` for frame-by-frame control |
| `unpause_editor` | Unpause the Unity Editor |
| `step_editor` | Advance the Unity Editor by one frame while paused |
| `reload_domain` | Request script recompilation (domain reload) |
| `undo` | Undo the last operation |
| `redo` | Redo an undone operation |
| `save` | Save the currently active stage (Scene, Prefab, Timeline, etc.) |
| `get_active_platform` | Get the active build target platform |
| `switch_platform` | Switch the active build target platform (reimports assets and recompiles scripts) |

#### Editor Dialog

| Tool | Description |
|------|-------------|
| `get_editor_dialogs` | Get the modal dialogs that the Unity Editor itself shows (e.g. "Saving failed"), not the game's UI, with their title, message, and button labels |
| `click_editor_dialog_button` | Click a button of an open Editor dialog by its label to close it |

While a modal dialog is open, the Unity Editor cannot answer the other tools. These tools read the dialog with the OS window APIs instead, so they work while the Editor is blocked. They need `UNICORTEX_PROJECT_PATH` and support macOS and Windows. On macOS, allow the app that runs the MCP server (e.g. your terminal or AI agent app) in **System Settings > Privacy & Security > Accessibility**. If the permission is missing, the MCP server tells the agent when it starts, and the CLI prints a warning to stderr while a command waits for the Editor. While the Editor is in another Space or hidden, the buttons of the save panel cannot be read, so `click_editor_dialog_button` brings the Editor to the front to read them, which switches your Space to the Editor.

#### Scene

| Tool | Description |
|------|-------------|
| `create_scene` | Create a new empty scene and save it at the specified asset path |
| `open_scene` | Open a scene by path |
| `discard_scene_changes` | Discard the unsaved changes of every loaded scene by reloading it from disk (not supported for untitled scenes) |
| `save_scene_as` | Save the active scene to the specified asset path without the save panel, like File > Save As |
| `get_hierarchy` | Get the GameObject hierarchy tree of every loaded scene or the Prefab, optionally the subtree of a GameObject and down to a depth |

UniCortex never saves scenes on its own. `create_scene`, `open_scene`, and `run_tests` fail while a loaded scene has unsaved changes; save them with `save` or discard them with `discard_scene_changes` first. An untitled scene cannot be saved with `save` (File/Save opens the save panel, which blocks the Editor) or discarded, so save it to an asset path with `save_scene_as`. With Auto Save off in Prefab Mode, the same goes for the Prefab: `open_prefab`, `close_prefab`, `create_scene`, `open_scene`, and `run_tests` fail while it has unsaved changes; save them with `save`, or discard them with `close_prefab` with `discardChanges`.

#### GameObject

| Tool | Description |
|------|-------------|
| `find_game_objects` | Search GameObjects in every loaded scene by name or component type, using the Hierarchy window's search syntax, optionally under a parent and up to a maximum count |
| `create_game_object` | Create a new empty GameObject, optionally under a parent at a given sibling index (with RectTransform support for UI) |
| `delete_game_object` | Delete a GameObject (supports Undo) |
| `modify_game_object` | Modify name, active state, tag, layer, parent, or sibling order |
| `duplicate_game_object` | Duplicate a GameObject like the Editor's Duplicate command, keeping prefab instance links (supports Undo) |

#### Component

| Tool | Description |
|------|-------------|
| `add_component` | Add a component to a GameObject |
| `remove_component` | Remove a component from a GameObject |
| `get_component_properties` | Get the serialized properties of a component, including the elements of arrays and nested serializable values, with paths that `set_component_property` accepts. Object references name their target (or `Missing`). `depth` reads less of a large component |
| `set_component_property` | Set a serialized property on a component |

Component type arguments are supplied as a fully-qualified type name plus the defining assembly name (e.g. `UnityEngine.Rigidbody` + `UnityEngine.PhysicsModule`).

Object reference properties (e.g. `PlayableDirector.m_PlayableAsset` or a `[SerializeField]` component field) accept an asset path (`Assets/Timelines/Intro.playable`), an asset GUID, an instanceId, or `null`. If the object does not match the field type, a matching component on the GameObject or a matching sub-asset in the same file is assigned instead, and an error is returned when nothing matches.

#### ScriptableObject

| Tool | Description |
|------|-------------|
| `create_scriptable_object` | Create a new ScriptableObject `.asset` file from a type name |
| `get_scriptable_object_properties` | Get serialized properties of an existing `.asset` file |
| `set_scriptable_object_property` | Set a serialized property on an existing `.asset` file |

`create_scriptable_object` takes the ScriptableObject subclass name plus the defining assembly name (e.g. `MyNamespace.MyData` + `Assembly-CSharp`). Property paths and value formats match `set_component_property`.

#### AudioMixer

| Tool | Description |
|------|-------------|
| `create_audio_mixer` | Create a new AudioMixer `.mixer` asset with a Master group and one snapshot |
| `get_audio_mixer` | Get the groups (with paths like `Master/Music`, volume, pitch and effects per snapshot), snapshots and exposed parameters of an AudioMixer |
| `add_audio_mixer_group` | Add a child group to an AudioMixer (supports Undo) |
| `rename_audio_mixer_group` | Rename a group (supports Undo) |
| `remove_audio_mixer_group` | Remove a group with its child groups (supports Undo) |
| `add_audio_mixer_effect` | Add an effect (Lowpass, SFX Reverb, Compressor, ...) or a Send to another group's Receive / Duck Volume (supports Undo) |
| `remove_audio_mixer_effect` | Remove an effect from a group (supports Undo) |
| `set_audio_mixer_parameter_value` | Set a group's volume or pitch, or an effect parameter, in a snapshot (supports Undo) |
| `expose_audio_mixer_parameter` | Expose a group's volume or pitch, or an effect parameter, under a given name for `AudioMixer.SetFloat` (supports Undo) |
| `unexpose_audio_mixer_parameter` | Stop exposing a parameter (supports Undo) |
| `add_audio_mixer_snapshot` | Add a snapshot copied from another one (supports Undo) |
| `remove_audio_mixer_snapshot` | Remove a snapshot (supports Undo) |
| `set_audio_source_output` | Route an AudioSource to an AudioMixer group (supports Undo) |

Groups are given as a path from the master group (e.g. `Master/Music`) or as a group name, and effects by their index as `get_audio_mixer` lists them. Values are the raw values `AudioMixer.SetFloat` takes (e.g. volume in dB). Unity has no public API for editing mixers, so these tools call Unity's internal AudioMixer editor API (checked on Unity 2022.3 and 6000.3).

#### AnimationClip

| Tool | Description |
|------|-------------|
| `create_animation_clip` | Create a new empty AnimationClip `.anim` file (Loop Time and frame rate configurable) |
| `get_animation_curves` | Get the settings and all float curves (with keys) of an AnimationClip, optionally only some curves or without keys |
| `set_animation_curve` | Replace one float curve of an AnimationClip with the given keys (supports Undo) |
| `remove_animation_curve` | Remove one float curve from an AnimationClip (supports Undo) |

A curve is identified by `animatorRelativePath` (path relative to the Animator root, e.g. `Root/Child`), the component type plus its assembly name (e.g. `UnityEngine.UI.Image` + `UnityEngine.UI`), and `propertyName` (e.g. `m_Color.a`). Each key takes `time` / `value` and an optional `tangentMode` (`Free`, `Auto`, `ClampedAuto`, `Linear`, `Constant`).

#### Prefab

| Tool | Description |
|------|-------------|
| `create_prefab` | Save a GameObject (in a scene or in Prefab Mode) as a Prefab asset and return its GUID. With `connect`, the GameObject becomes an instance of the new Prefab and references to it stay valid, e.g. to extract part of a Prefab into its own Prefab (supports Undo) |
| `instantiate_prefab` | Instantiate a Prefab into the scene |
| `open_prefab` | Open a Prefab asset in Prefab Mode for editing |
| `close_prefab` | Close Prefab Mode and return to the main stage (`discardChanges` drops unsaved changes of the Prefab) |
| `unpack_prefab_instance` | Unpack a prefab instance (in a scene or in Prefab Mode) into plain GameObjects (supports Undo). `mode`: `OutermostRoot` (default; nested prefab instances stay linked) or `Completely` |

#### Asset

| Tool | Description |
|------|-------------|
| `refresh_asset_database` | Refresh the Unity Asset Database |

#### Project Window

| Tool | Description |
|------|-------------|
| `select_project_window_asset` | Select an asset in the Project Window, focus the window, and ping it |

#### Console

| Tool | Description |
|------|-------------|
| `get_console_logs` | Get console log entries from the Unity Editor |
| `clear_console_logs` | Clear all console logs |

#### Test

| Tool | Description |
|------|-------------|
| `run_tests` | Run Unity Test Runner tests and return results, optionally without the passed ones |

#### Menu Item

| Tool | Description |
|------|-------------|
| `execute_menu_item` | Execute a Unity Editor menu item by path |

#### C# Execution

| Tool | Description |
|------|-------------|
| `execute_csharp` | Run C# statements on the Editor's main thread (Edit or Play Mode) and return the string that the code returned and the logs, or the compile errors or the exception. For what the dedicated tools don't cover, e.g. materials, lighting or build settings |

The code may start with `using` directives and `return` a string, which comes back as it is (any other type is a compile error, so the code formats the value itself); common namespaces (`System`, `System.Linq`, `UnityEngine`, `UnityEditor`, …) are imported. It is compiled in memory by the MCP server or the CLI, so it writes no files and causes no domain reload, and one Undo reverts what it recorded with the Undo API. The tool is marked destructive, so MCP clients that auto-approve read-only tools still ask before running code. The Editor's HTTP server only accepts requests from `localhost`, and rejects requests from web pages (with an `Origin` header).

#### View

| Tool | Description |
|------|-------------|
| `focus_scene_view` | Switch focus to the Scene View window |
| `capture_scene_view` | Capture the Scene View as a PNG image. Works in both Edit Mode and Play Mode, and captures the Prefab contents in Prefab Mode (gizmos and Screen Space - Overlay UI are not included) |
| `focus_game_view` | Switch focus to the Game View window |
| `capture_game_view` | Capture the Game View (or the Simulator view) as a PNG at its resolution (Play Mode only), with the device frame in the Simulator view by default, optionally drawing the safe area and cutouts |
| `get_game_view_size` | Get the current Game View size (width and height in pixels) |
| `get_game_view_size_list` | Get the list of available Game View sizes (built-in and custom) |
| `set_game_view_size` | Set the Game View resolution by index from the size list |
| `add_game_view_size` | Add a fixed resolution to the Game View size list of the current platform without selecting it, and return its index (an existing entry with the same name and size is returned instead) |
| `get_game_view_scale` | Get the current Game View scale (zoom factor) and its valid range |
| `set_game_view_scale` | Set the Game View scale (zoom factor); clamped to the valid range |
| `get_play_mode_view_type` | Get whether the Play Mode window shows the Game view or the Device Simulator view |
| `set_play_mode_view_type` | Switch the Play Mode window between the Game view and the Device Simulator view |
| `get_simulator_device_list` | List the devices of the Simulator view with the selected device and rotation |
| `set_simulator_device` | Select the simulated device and/or its rotation in the Simulator view |
| `get_screen_safe_area` | Get the screen size, safe area and cutouts (notch) of the Game view or the Simulator view |

#### Recorder

| Tool | Description |
|------|-------------|
| `get_all_recorders` | Get the list of all configured recorders and their settings (requires com.unity.recorder) |
| `add_movie_recorder` | Add a Movie recorder to the list with name, output path, encoder, quality, audio capture (requires com.unity.recorder) |
| `remove_movie_recorder` | Remove a Movie recorder from the list by index (requires com.unity.recorder) |
| `start_movie_recorder` | Start recording with the specified Movie recorder (Play Mode only, requires com.unity.recorder) |
| `stop_movie_recorder` | Stop recording and save the video file (requires com.unity.recorder) |

#### Profiler

| Tool | Description |
|------|-------------|
| `start_profiler_recording` | Start recording with the Unity Profiler through the Profiler window (opened if closed), clearing the frames recorded before. The target selected in the window (Play Mode, Edit Mode or a connected Player) is kept |
| `stop_profiler_recording` | Stop recording, optionally saving the recorded frames to a `.data` file that the Profiler window can load |
| `get_profiler_summary` | Summarize one thread of the recorded frames (the main thread by default): CPU frame time (average, p95, max and the slowest frame), GC Alloc per frame, the markers with the most self time, the counters asked for (e.g. `Batches Count`, `GPU Frame Time`), and the call stacks recorded with Call Stacks |
| `get_profiler_settings` | Get what the Profiler records: recording state, target, Deep Profile, Call Stacks, and the modules of the Profiler window |
| `set_profiler_settings` | Turn Deep Profile on or off (reloads scripts; not in Play Mode), choose the kinds of samples recorded with call stacks, and activate or deactivate modules of the Profiler window |

#### Input

| Tool | Description |
|------|-------------|
| `press_key` | Press keys via Input System in Play Mode (requires com.unity.inputsystem). Pass several keys for a combination such as Ctrl+S. Use holdDuration to keep them pressed. Does not type text into text fields |
| `type_text` | Type text (any characters, e.g. Japanese) into the focused text field in Play Mode: uGUI InputField, TMP_InputField or UI Toolkit TextField (requires com.unity.inputsystem) |
| `click_mouse` | Click (or tap) via Input System in Play Mode (requires com.unity.inputsystem). Accepts either x/y or the instanceId of a UI target (requires com.unity.ugui). Use holdDuration for a long press |
| `drag_mouse` | Drag (or swipe) from a start to an end over a given time in one call |
| `move_mouse` | Move the mouse without pressing a button, e.g. for hover |
| `get_ui_pointer_targets` | List the uGUI objects that can be pressed now in Play Mode, with their rects in Game View coordinates (requires com.unity.ugui) |

#### Timeline

| Tool | Description |
|------|-------------|
| `create_timeline` | Create a new TimelineAsset (.playable file) at the specified asset path (requires com.unity.timeline) |
| `get_timeline_tracks` | Get an overview of the tracks and clips of a Timeline (types, timing, extrapolation, bindings, AnimationClips) by PlayableDirector or asset path (requires com.unity.timeline) |
| `get_timeline_track_properties` | Get the serialized properties of a Timeline track (requires com.unity.timeline) |
| `get_timeline_clip_properties` | Get the serialized properties of a clip's PlayableAsset (requires com.unity.timeline) |
| `add_timeline_track` | Add a track to a TimelineAsset (requires com.unity.timeline) |
| `remove_timeline_track` | Remove a track from a TimelineAsset by index (requires com.unity.timeline) |
| `bind_timeline_track` | Set the binding of a Timeline track on a PlayableDirector (requires com.unity.timeline) |
| `add_timeline_clip` | Add a default clip to a Timeline track (requires com.unity.timeline) |
| `remove_timeline_clip` | Remove a clip from a Timeline track by index (requires com.unity.timeline) |
| `modify_timeline_clip` | Change a clip's start, duration, timeScale, clipIn, ease in/out, and pre/post extrapolation (requires com.unity.timeline) |
| `set_timeline_clip_property` | Set a serialized property on a clip's PlayableAsset, e.g. its AnimationClip (`m_Clip`) or the settings of a custom clip (requires com.unity.timeline) |
| `set_timeline_track_property` | Set a serialized property on a track, e.g. Track Offsets or mute (requires com.unity.timeline) |
| `play_timeline` | Start playback of a Timeline on a PlayableDirector (requires com.unity.timeline) |
| `stop_timeline` | Stop playback of a Timeline on a PlayableDirector and reset to the beginning (requires com.unity.timeline) |
| `evaluate_timeline` | Evaluate a Timeline at the specified time without playing it, e.g. to inspect an intermediate state. Works in Edit Mode (including Prefab Mode) via the Timeline window preview (requires com.unity.timeline) |

#### Extensions

User-defined extensions in your Unity project are automatically discovered and exposed alongside the built-in tools. See [Extension](#extension) for details.

## Use UniCortex as a CLI Tool

Use this mode when you want to control Unity Editor directly from a terminal. As with the MCP server, the UniCortex Unity package must be installed in the target Unity project, and the Unity Editor must be open with the package loaded.

### Connection settings

The CLI resolves the Unity Editor endpoint in the following order:

1. If `UNICORTEX_URL` is set, the CLI connects directly to that URL.
2. Otherwise, it uses `UNICORTEX_PROJECT_PATH` to read `Library/UniCortex/config.json`, which is written when the Unity Editor starts.
3. If neither is set, the CLI exits with an error.

The CLI sends the session's token with each request: from `UNICORTEX_TOKEN` if it is set, otherwise from `config.json` under `UNICORTEX_PROJECT_PATH`.

### Choose how to run the CLI

Choose one of the following options depending on how you want to invoke the CLI.

Whichever option you choose, make sure the CLI version matches the UniCortex package version installed in the Unity project. Running via `dotnet run --project` from `Library/PackageCache` naturally uses the same package version.

#### Option 1: Run commands with `dotnet run --project`

```bash
export UNICORTEX_PROJECT_PATH="/path/to/your/unity/project"
export UNICORTEX_CLI_PROJECT=$(echo "${UNICORTEX_PROJECT_PATH}"/Library/PackageCache/com.veyron-sakai.uni-cortex@*/Tools~/UniCortex.Cli)

dotnet run --project "$UNICORTEX_CLI_PROJECT" -- editor ping
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- scene hierarchy
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- game-object find "t:Camera"
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- component property list 1234 UnityEngine.Transform UnityEngine.CoreModule
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- test run --test-mode EditMode
```

#### Option 2: Install as a `dotnet` local tool

Install `UniCortex.Cli` from NuGet.org as a local tool.

```bash
dotnet new tool-manifest
dotnet tool install --local UniCortex.Cli

dotnet tool run unicortex -- editor ping
dotnet tool run unicortex -- scene hierarchy
```

If the tool is already installed, run `dotnet tool update --local UniCortex.Cli` instead.

If you share the tool manifest with your team, run `dotnet tool restore` before the first `dotnet tool run ...` so the manifest-defined tools are installed locally.

#### Option 3: Install as a `dotnet` global tool

Install `UniCortex.Cli` globally when you want to invoke `unicortex` directly from your shell.

```bash
dotnet tool install --global UniCortex.Cli

unicortex editor ping
unicortex scene hierarchy
```

If the tool is already installed, run `dotnet tool update --global UniCortex.Cli` instead.

### Argument and output conventions

- Required parameters are positional arguments, for example `scene open Assets/Scenes/Main.unity`.
- Optional parameters with defaults become named options, for example `game-object modify 1234 --name CameraRig --tag Player`.
- Boolean options are flags that take no value, for example `game-object modify 1234 --deactivate`.
- Read/query commands usually print JSON, such as `scene hierarchy`, `game-object find`, `component property list`, and `recorder all list`.
- State-changing commands usually print a short status message, such as `editor play`, `scene open`, `component add`, and `timeline track bind`.
- `game-view capture` and `scene-view capture` write a PNG file to the path you pass, and recorder commands create media files in the configured output path.

### Available CLI Commands

#### `editor`

| Command | Description |
| --- | --- |
| `editor ping` | Check connectivity with the Unity Editor. |
| `editor play` | Start Play Mode in the Unity Editor. |
| `editor stop` | Stop Play Mode in the Unity Editor. |
| `editor status` | Show the current play/paused state. |
| `editor pause` | Pause the Unity Editor. |
| `editor unpause` | Unpause the Unity Editor. |
| `editor step` | Advance the Unity Editor by one frame while paused. |
| `editor undo` | Perform Undo. |
| `editor redo` | Perform Redo. |
| `editor save` | Save the active stage. |
| `editor reload-domain` | Request script recompilation. |
| `editor platform get` | Show the active build target platform. |
| `editor platform switch <buildTarget>` | Switch the active build target platform (e.g. `Android`, `iOS`). |
| `editor dialog list` | List the modal dialogs open in the Unity Editor with their title, message, and button labels. |
| `editor dialog click <button>` | Click a button of an open modal dialog by its label (e.g. `OK`). |

#### `scene`

| Command | Description |
| --- | --- |
| `scene create` | Create a new empty scene at the specified asset path. |
| `scene open` | Open a scene by asset path. |
| `scene discard` | Discard the unsaved changes of every loaded scene. |
| `scene save-as` | Save the active scene to the specified asset path without the save panel. |
| `scene hierarchy` | Print the current scene hierarchy as JSON. Narrow with `--parent-instance-id` and `--depth`. |

#### `game-object`

| Command | Description |
| --- | --- |
| `game-object find` | Search GameObjects with the Hierarchy window's search syntax. Narrow with `--parent-instance-id`, `--max-results` and `--no-components`. |
| `game-object create` | Create a new empty GameObject, optionally under a parent at a given sibling index. |
| `game-object delete` | Delete a GameObject by `instanceId`. |
| `game-object modify` | Rename, reparent, reorder, or change active state, tag, or layer. |
| `game-object duplicate` | Duplicate a GameObject like the Editor's Duplicate command, keeping prefab instance links. |

#### `component`

| Command | Description |
| --- | --- |
| `component add` | Add a component to a GameObject. |
| `component remove` | Remove a component from a GameObject. |
| `component property list` | Print serialized component properties as JSON, including the elements of arrays and nested serializable values. Use `--depth` to print less. |
| `component property set` | Set a serialized property by path. |

Component commands accept the fully-qualified component type name plus the defining assembly name (e.g. `UnityEngine.Rigidbody UnityEngine.PhysicsModule`).

#### `scriptable-object`

| Command | Description |
| --- | --- |
| `scriptable-object create` | Create a new ScriptableObject `.asset` file at the specified path. |
| `scriptable-object property list` | Print serialized properties of an existing `.asset` file as JSON. |
| `scriptable-object property set` | Set a serialized property on an existing `.asset` file by path. |

`scriptable-object create` accepts the fully-qualified ScriptableObject subclass name plus the defining assembly name (e.g. `MyNamespace.MyData Assembly-CSharp`).

#### `animation-clip`

| Command | Description |
| --- | --- |
| `animation-clip create` | Create a new empty AnimationClip `.anim` file. Supports `--loop` and `--frame-rate`. |
| `animation-clip curve list` | Print the settings and all float curves of an AnimationClip as JSON. Narrow with `--animator-relative-path`, `--property-name` and `--no-keys`. |
| `animation-clip curve set` | Replace one float curve with keys given as a JSON array. Use `--animator-relative-path` for the path relative to the Animator root. |
| `animation-clip curve remove` | Remove one float curve. |

#### `audio-mixer` / `audio-source`

| Command | Description |
| --- | --- |
| `audio-mixer create` | Create a new AudioMixer `.mixer` asset with a Master group. |
| `audio-mixer get` | Print the groups, snapshots and exposed parameters of an AudioMixer as JSON. |
| `audio-mixer group add` | Add a child group. Use `--parent` to choose the parent group (default: Master). |
| `audio-mixer group rename` | Rename a group. |
| `audio-mixer group remove` | Remove a group with its child groups. |
| `audio-mixer effect add` | Add an effect to a group. Use `--index` to choose the position, and `--send-target-group` for a Send. |
| `audio-mixer effect remove` | Remove the effect at an index from a group. |
| `audio-mixer parameter set` | Set a group's `volume` / `pitch` or an effect parameter (`--effect-index`) in a snapshot (`--snapshot`, default: the start snapshot). |
| `audio-mixer parameter expose` | Expose a group's `volume` or `pitch`, or an effect parameter (`--effect-index`), under a given name. |
| `audio-mixer parameter unexpose` | Stop exposing a parameter. |
| `audio-mixer snapshot add` | Add a snapshot. Use `--copy-from` to choose the snapshot to copy (default: the start snapshot). |
| `audio-mixer snapshot remove` | Remove a snapshot. |
| `audio-source set-output` | Route an AudioSource to a mixer group. Use `--component-index` when the GameObject has several AudioSources. |

#### `prefab`

| Command | Description |
| --- | --- |
| `prefab create` | Save a GameObject (in a scene or in Prefab Mode) as a Prefab asset. Add `--connect` to turn the GameObject into an instance of the new Prefab. |
| `prefab instantiate` | Instantiate a Prefab into the current scene. |
| `prefab open` | Open a Prefab in Prefab Mode. |
| `prefab close` | Close Prefab Mode and return to the main stage. Add `--discard-changes` to drop unsaved changes of the Prefab. |
| `prefab unpack` | Unpack a prefab instance into plain GameObjects. Add `--mode Completely` to unpack nested prefab instances too. |

#### `test`

| Command | Description |
| --- | --- |
| `test run` | Run Unity Test Runner tests. Supports filters such as `--test-mode`, `--test-names`, `--group-names`, `--category-names`, and `--assembly-names`. `--no-passed` leaves out the results of passed tests. |

#### `console`

| Command | Description |
| --- | --- |
| `console logs` | Read Unity Editor console logs. Fetches every level by default; pass `--info`, `--warning`, and/or `--error` to fetch only those levels (e.g. `console logs --error`). Add `--stack-trace` to include stack traces. |
| `console clear` | Clear Unity Editor console logs. |

#### `asset`, `project-window`, `menu`

| Command | Description |
| --- | --- |
| `asset refresh` | Refresh the Unity Asset Database. |
| `project-window select` | Select and ping an asset in the Project Window. |
| `menu execute` | Execute a Unity menu item by path. |

#### `scene-view`, `game-view`, `game-view size`, `game-view scale`, `game-view view-type`, `game-view simulator device`

| Command | Description |
| --- | --- |
| `scene-view focus` | Focus the Scene View window. |
| `scene-view capture` | Capture the Scene View as a PNG file. Works in Edit Mode and Play Mode, including Prefab Mode. |
| `game-view focus` | Focus the Game View window. |
| `game-view capture` | Capture the Game View (or the Simulator view) as a PNG file at its resolution. Play Mode only. In the Simulator view the device frame is drawn by default (`--no-device-frame` to omit it). `--draw-safe-area` draws the safe area and cutouts. |
| `game-view safe-area` | Show the screen size, safe area and cutouts of the Game view or the Simulator view. |
| `game-view size get` | Show the current Game View size. |
| `game-view size list` | List available Game View sizes. |
| `game-view size set` | Set the Game View size by index. |
| `game-view size add` | Add a fixed resolution (`<name> <width> <height>`) to the Game View size list without selecting it. |
| `game-view scale get` | Show the current Game View scale and its valid range. |
| `game-view scale set` | Set the Game View scale (zoom factor). |
| `game-view view-type get` | Show whether the Play Mode window shows the Game view or the Simulator view. |
| `game-view view-type set` | Switch the Play Mode window to `GameView` or `SimulatorView`. |
| `game-view simulator device list` | List the devices of the Simulator view. |
| `game-view simulator device set` | Select the simulated device (`--index`) and/or its rotation (`--rotation`). |

#### `input`

| Command | Description |
| --- | --- |
| `input key press` | Press keys together (e.g. `LeftCtrl,S`), holding them for `--hold-duration` seconds. Requires `com.unity.inputsystem`; Play Mode only. |
| `input text type` | Type text into the focused text field. Requires `com.unity.inputsystem`; Play Mode only. |
| `input mouse click` | Click (or tap) at `--x`/`--y` or at a UI object (`--instance-id`), holding the button for `--hold-duration` seconds. Requires `com.unity.inputsystem`; Play Mode only. |
| `input mouse drag` | Drag from `--from-x`/`--from-y` or `--from-instance-id` to `--to-x`/`--to-y` or `--to-instance-id` over `--duration` seconds in one call. |
| `input mouse move` | Move the mouse without pressing a button, e.g. for hover. |
| `input ui-pointer targets` | List the uGUI objects that can be pressed now. Requires `com.unity.ugui`; Play Mode only. |

#### `recorder all`, `recorder movie`

| Command | Description |
| --- | --- |
| `recorder all list` | List configured recorders. Requires `com.unity.recorder`. |
| `recorder movie add` | Add a Movie recorder. Requires `com.unity.recorder`. |
| `recorder movie remove` | Remove a Movie recorder by index. Requires `com.unity.recorder`. |
| `recorder movie start` | Start movie recording. Play Mode only; requires `com.unity.recorder`. |
| `recorder movie stop` | Stop movie recording and save the output file. |

#### `profiler`

| Command | Description |
| --- | --- |
| `profiler start` | Start recording with the Unity Profiler through the Profiler window, clearing the frames recorded before. |
| `profiler stop` | Stop recording. `--save-path` saves the recorded frames to a `.data` file (absolute or relative to the project root). |
| `profiler summary` | Print the summary of one thread of the recorded frames as JSON. `--marker-count` sets how many markers to list (default 10), `--thread-name` the thread (default `Main Thread`; e.g. `Job.Worker 0`), `--counters` the counters to summarize, and `--call-stack-count` how many recorded call stacks to list (default 10). |
| `profiler settings get` | Print what the Profiler records as JSON: recording state, target, Deep Profile, Call Stacks, and the modules of the Profiler window. |
| `profiler settings set` | Change what the Profiler records: `--enable-deep-profile` / `--disable-deep-profile` (reloads scripts; not in Play Mode), `--call-stacks GCAlloc,JobHandleComplete` / `--no-call-stacks`, `--activate-modules` / `--deactivate-modules`. |

#### `timeline`, `timeline track`, `timeline track property`, `timeline clip`, `timeline clip property`

| Command | Description |
| --- | --- |
| `timeline create` | Create a Timeline asset. Requires `com.unity.timeline`. |
| `timeline play` | Start Timeline playback on a PlayableDirector. Requires `com.unity.timeline`. |
| `timeline stop` | Stop Timeline playback and reset to the beginning. Requires `com.unity.timeline`. |
| `timeline evaluate` | Evaluate a Timeline at the specified time without playing it, e.g. to inspect an intermediate state. Works in Edit Mode (including Prefab Mode) via the Timeline window preview, so animated values are reverted when the preview ends. Requires `com.unity.timeline`. |
| `timeline track list` | Print the tracks and clips of a Timeline as JSON. Requires `com.unity.timeline`. |
| `timeline track add` | Add a Timeline track. Requires `com.unity.timeline`. |
| `timeline track remove` | Remove a Timeline track by index. Requires `com.unity.timeline`. |
| `timeline track bind` | Bind a Timeline track to a target object. Requires `com.unity.timeline`. |
| `timeline track property list` | Print the serialized properties of a Timeline track as JSON. Requires `com.unity.timeline`. |
| `timeline track property set` | Set a serialized property on a Timeline track. Requires `com.unity.timeline`. |
| `timeline clip add` | Add a clip to a Timeline track. Requires `com.unity.timeline`. |
| `timeline clip remove` | Remove a clip from a Timeline track. Requires `com.unity.timeline`. |
| `timeline clip modify` | Change the timing, ease, and extrapolation of a Timeline clip. Requires `com.unity.timeline`. |
| `timeline clip property list` | Print the serialized properties of a clip's PlayableAsset as JSON. Requires `com.unity.timeline`. |
| `timeline clip property set` | Set a serialized property on a clip's PlayableAsset. Requires `com.unity.timeline`. |

#### `csharp`

| Command | Description |
| --- | --- |
| `csharp execute` | Run C# statements on the Editor's main thread and print the string that the code returned and the logs. |

#### `extension`

| Command | Description |
| --- | --- |
| `extension list` | List registered extensions from the Unity project. |
| `extension execute` | Execute an extension by name, optionally passing JSON through `--arguments`. |

### Representative workflows

```bash
# Find cameras and inspect a component
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- game-object find "t:Camera"
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- component property list 1234 UnityEngine.Transform UnityEngine.CoreModule

# Rename and reparent a GameObject
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- game-object modify 1234 --name CameraRig --parent-instance-id 5678

# Set a serialized property
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- component property set 1234 UnityEngine.Transform UnityEngine.CoreModule m_LocalPosition.x 1.5

# Create and edit a ScriptableObject .asset
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- scriptable-object create MyNamespace.MyData Assembly-CSharp Assets/Data/MyData.asset
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- scriptable-object property set Assets/Data/MyData.asset m_Speed 1.5

# Create an AnimationClip and key an Image fade-in
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- animation-clip create Assets/Animations/FadeIn.anim
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- animation-clip curve set Assets/Animations/FadeIn.anim UnityEngine.UI.Image UnityEngine.UI m_Color.a '[{"time":0,"value":0},{"time":0.5,"value":1}]' --animator-relative-path Root/Child

# Capture the Scene View (Edit Mode) and the Game View (Play Mode)
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- scene-view capture ./Artifacts/sceneview.png
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- game-view capture ./Artifacts/gameview.png

# Run C# code in the Editor
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- csharp execute 'return string.Join("\n", Object.FindObjectsOfType<Light>().Select(l => $"{l.name}: {l.intensity}"));'

# Discover and run a custom extension
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- extension list
dotnet run --project "$UNICORTEX_CLI_PROJECT" -- extension execute count_gameobjects --arguments '{"nameFilter":"Camera"}'
```

## Extension

You can define extensions in your Unity project by creating Editor-only C# classes that inherit from `ExtensionHandler`. They are automatically discovered via `TypeCache` and exposed as MCP tools and CLI commands.

```csharp
#if UNITY_EDITOR
using UniCortex.Editor.Handlers.Extension;
using UnityEngine;

public class CountGameObjects : ExtensionHandler
{
    public override string Name => "count_gameobjects";
    public override string Description => "Count GameObjects in the current scene.";
    public override bool ReadOnly => true;

    public override ExtensionSchema InputSchema => new ExtensionSchema(
        new ExtensionProperty("nameFilter", ExtensionPropertyType.String,
            "Only count GameObjects whose name contains this string.")
    );

    public override string Execute(string argumentsJson)
    {
        // Runs on the Unity main thread — safe to call Unity APIs
        var filter = "";
        if (!string.IsNullOrEmpty(argumentsJson))
        {
            var args = JsonUtility.FromJson<Args>(argumentsJson);
            if (!string.IsNullOrEmpty(args.nameFilter))
                filter = args.nameFilter;
        }

        var allObjects = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        var count = 0;
        foreach (var obj in allObjects)
        {
            if (string.IsNullOrEmpty(filter) || obj.name.Contains(filter))
                count++;
        }

        return $"Found {count} GameObject(s).";
    }

    [System.Serializable]
    private class Args
    {
        public string nameFilter;
    }
}
#endif
```

### API Reference

| Class | Description |
|-------|-------------|
| `ExtensionHandler` | Abstract base class. Override `Name`, `Description`, `InputSchema`, and `Execute()` |
| `ExtensionSchema` | Defines the input parameter schema via `ExtensionProperty` array |
| `ExtensionProperty` | Defines a single parameter: name, type, description, and whether it is required |
| `ExtensionPropertyType` | Parameter types: `String`, `Number`, `Integer`, `Boolean` |

> [!NOTE]
> After adding or removing extensions, restart the MCP client (e.g., Claude Code) to refresh the tool list.

## Security

The HTTP server in the Unity Editor can run any code (`execute_csharp`), so it accepts requests only from the local clients of the user who runs the Editor:

- It listens on `localhost` only, and rejects requests for another host (DNS rebinding) and requests from web pages (with an `Origin` header).
- Every request must send the session's token in the `X-UniCortex-Token` header. The token is written to `Library/UniCortex/config.json` at Editor startup; on macOS and Linux, the file is readable by you only. The MCP server and the CLI send it for you. To call the REST API directly:

  ```bash
  URL=$(grep -o '"server_url":"[^"]*"' Library/UniCortex/config.json | cut -d'"' -f4)
  TOKEN=$(grep -o '"token":"[^"]*"' Library/UniCortex/config.json | cut -d'"' -f4)
  curl -H "X-UniCortex-Token: ${TOKEN}" "${URL}/editor/ping"
  ```

- On Windows, `config.json` keeps the permissions of the project folder. On a machine that other people use, keep the project in a folder that only you can write to.

## Architecture

```mermaid
graph LR
    Agent["AI Agent"]
    MCP["UniCortex.Mcp<br/>.NET 10"]
    CLI["UniCortex.Cli<br/>.NET 10"]
    Unity["Unity Editor<br/>HTTP Server"]

    Agent -- "MCP / stdio" --> MCP
    Agent -- "CLI" --> CLI
    MCP -- "HTTP" --> Unity
    CLI -- "HTTP" --> Unity
```

- **Unity Editor side**: C# `HttpListener` HTTP server embedded in the Editor
- **Shared Core**: `UniCortex.Core` — service layer and HTTP infrastructure shared by MCP and CLI
- **MCP Server**: `UniCortex.Mcp` — .NET 10 + [Model Context Protocol C# SDK](https://github.com/modelcontextprotocol/csharp-sdk)
- **CLI Tool**: `UniCortex.Cli` — .NET 10 + [ConsoleAppFramework](https://github.com/Cysharp/ConsoleAppFramework)
- **UPM Package**: `com.veyron-sakai.uni-cortex`

## Documentation

- [`Documentations~/SPEC.md`](Documentations~/SPEC.md) — Full API endpoint and MCP tool definitions

## Development

- Do not edit `README.md` directly. Make README documentation changes in `.github/DRAFT_README.md` instead.

When developing this package locally:

```bash
# Build all projects
dotnet build Tools~/UniCortex.Core/
dotnet build Tools~/UniCortex.Mcp/
dotnet build Tools~/UniCortex.Cli/

# Run tests
UNICORTEX_PROJECT_PATH=$(pwd)/Samples~ dotnet test Tools~/UniCortex.Core.Test/

# Run MCP server
dotnet run --project Tools~/UniCortex.Mcp/

# Run CLI
dotnet run --project Tools~/UniCortex.Cli/ -- editor ping
```

## License

MIT License - [LICENSE.txt](LICENSE.txt)
