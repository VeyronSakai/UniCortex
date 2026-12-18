# UniCortex Specification

## Overview

UniCortex is a toolkit for controlling the Unity Editor from external processes.
It embeds an HTTP server inside the Unity Editor and lets AI agents drive the Editor directly through an MCP server.

The primary goal is to let AI agents (Claude Code, Codex CLI, etc.) operate the Unity Editor through the MCP protocol.

## Design Principles

- **C#-only stack**: no dependency on external runtimes such as Python or Node.js
- **MCP protocol support**: AI agents can drive the Editor directly via MCP
- **Distributed as a UPM package**

## Naming

- GitHub repository: `UniCortex`
- UPM package name: `com.veyron-sakai.uni-cortex`
- MCP server launch: `dotnet run --project <path>/Tools~/UniCortex.Mcp/`

---

## Directory Layout

```
UniCortex/
├── Editor/                      ← Unity Editor extensions
│   ├── Domains/
│   │   ├── Interfaces/          ← Abstractions over Unity APIs
│   │   └── Models/              ← DTOs and route constants (shared with Core)
│   ├── Handlers/                ← HTTP request handlers
│   ├── Infrastructures/         ← HttpListener, MainThreadDispatcher, etc.
│   └── UseCases/                ← Business logic
├── Tools~/
│   ├── UniCortex.sln            ← Solution file
│   ├── UniCortex.Core/          ← Shared library (use case layer + HTTP infrastructure)
│   │   ├── Domains/
│   │   ├── Extensions/
│   │   ├── Infrastructures/
│   │   └── UseCases/            ← 11 use case classes
│   ├── UniCortex.Mcp/           ← MCP server (thin wrapper around Core)
│   │   └── Tools/               ← MCP tool definitions
│   ├── UniCortex.Core.Test/     ← Core integration tests
│   ├── UniCortex.Cli/           ← CLI tool
│   │   └── Commands/            ← CLI command definitions
├── Tests/
│   └── Editor/
│       ├── Infrastructures/     ← Adapter and infrastructure tests
│       ├── Presentations/       ← Handler unit tests
│       ├── TestDoubles/         ← Fakes, spies, and other test doubles
│       └── UseCases/            ← UseCase unit tests
└── Documentations~/
    └── SPEC.md                  ← This document
```

- `Editor/` — Unity Editor extensions. asmdef uses `includePlatforms: ["Editor"]`
- Each layer folder under `Editor/` and `Tests/Editor/` is split into feature subfolders named after the
  `Handlers/` subfolders (e.g. `Timeline/`, `AudioMixer/`). `Server/` holds the HTTP server plumbing and
  `SerializedProperty/` the SerializedProperty helpers; files shared by several features stay directly in the layer folder
- Namespaces follow the layer, not the feature subfolder (e.g. `UniCortex.Editor.UseCases`), because feature names such as
  `GameObject`, `Scene` or `AudioMixer` would hide the Unity types of the same name. `Handlers/` is the exception and uses
  `UniCortex.Editor.Handlers.<Feature>`
- `Tools~/` — Excluded from Unity import via the `~` suffix. .NET 10 projects

---

## Component 1: Unity Editor HTTP Server

### Technical Elements

- Listens on `http://127.0.0.1:<port>/` via `System.Net.HttpListener`. The literal IPv4 loopback address is used rather than `localhost`, which resolves to both `127.0.0.1` and `::1`: `HttpListener` binds only one of them, so a process of another OS account could listen on the same port of the other address and receive the requests of a client that tries that address first
- Rejects requests for a host other than `127.0.0.1:<port>` with `400` (`HttpListener` matches the `Host` header against its prefix), which blocks DNS rebinding, requests from web pages with `403`, and requests without a valid signature made with the session's token with `401`; it signs its responses (see API Endpoints)
- Answers a method other than `GET` and `POST` (e.g. the `OPTIONS` of a browser's CORS preflight) with `405` and an `Allow: GET, POST` header, without a body and before any other check, so that such a request does not end the listen loop
- The port is a random free port (obtained with `TcpListener` port 0), chosen anew every time the server starts, which includes every domain reload. Clients read the address again for every attempt of a request, so they follow it; and a process that took the previous port while the domain reloaded cannot keep the server down. Another process can take the port between choosing it and listening on it, so the server tries up to 3 free ports
- The token is 256 random bits (hex) from a cryptographic random number generator, created every time the server starts, which includes every domain reload, and again before it tries another port (the token written for a port that turns out to be taken may already have been sent there). The token itself is never sent; requests and responses carry signatures made with it. The port is free while the domain reloads, and clients resend their requests until the server answers, so a process of another OS account that listens on the port meanwhile receives their signed requests. It cannot send them to the server again (the server accepts each nonce once, and a new token comes with every start), and the clients do not accept its responses, which it cannot sign
- Starts automatically at Editor startup using `[InitializeOnLoad]`
- Main-thread dispatch using `EditorApplication.update` + `ConcurrentQueue<Action>`
- Graceful shutdown on `AssemblyReloadEvents.beforeAssemblyReload`, then restarts after the reload
- The URL and the new token are written to `Library/UniCortex/config.json` just before the server starts listening, so the server never answers while the file still holds the previous token. If the server fails to start, the file is deleted, so that clients do not send requests signed with its token to whatever else holds the port, before the file is written again for the next port
- `Library/UniCortex/config.json` is deleted on `EditorApplication.quitting`

### Config File

`Library/UniCortex/config.json` contains the server URL and the session's token (e.g. `{"serverUrl":"http://127.0.0.1:54321","token":"<64 hex digits>"}`).

- Project-specific (under `Library/`), so multiple Unity instances remain isolated
- `Library/` is typically gitignored, so the file is not committed
- The MCP server and the CLI read this file via the `UNICORTEX_PROJECT_PATH` environment variable
- On macOS and Linux, the file is readable by its owner only (`600`), in a folder that only its owner can open (`700`), both set with `chmod` (libc, since Mono in Unity has no `File.SetUnixFileMode`). Permissions are checked only when a file is opened, so the folder is restricted first, and the token is written to a new temporary file that then replaces the old file with `rename`: the token is never in a file that someone else could have opened, and a client never reads a half-written file
- On macOS, every ACL entry of the folder is also removed (`acl_set_file` with an empty ACL, libc) after the `chmod`, so that the file inherits none. A file or folder inherits the entries of its parent that are marked for inheritance (Finder adds them when a folder is shared with another account), `chmod` changes only the mode, and an entry that allows reading is checked before the mode. On Linux, `chmod 600` also sets the mask of a POSIX ACL, which masks the entries for other accounts
- On Windows, the folder is restricted the same way first, with `icacls`: the entries that it inherits from the project are removed, and the current user gets full control of the folder and of everything in it. The user is given by account name, since `WindowsIdentity.User` (the SID) throws `NotImplementedException` in the Editor's Mono. In a folder under the user's profile, icacls may keep the entries for SYSTEM and Administrators as explicit ones; those accounts can read any file anyway. The token is written to a new temporary file, which inherits that ACL, and the file is replaced with `File.Replace` (or moved into place when there is none). Reading the token is enough to run code in the Editor, and a project folder is often readable by more accounts than can write to it (e.g. a folder outside the user profile), so the file cannot keep the ACL that the project passes down

### Main-thread Dispatch

Unity APIs can only be called from the main thread. Since `HttpListener` callbacks run on the thread pool, they are bridged like so:

1. On the HTTP thread, call `MainThreadDispatcher.RunOnMainThread<T>(Func<T> func)`
2. Create a `TaskCompletionSource<T>` and enqueue it into a `ConcurrentQueue`
3. On the main thread (`EditorApplication.update`), dequeue → run `func()` → `tcs.SetResult()`
4. The HTTP thread awaits completion → returns the response

A request is canceled through the server's token, which lives until the server stops (at the next domain reload). The callback that each request registers on the token is released once the request has run: left registered, it would keep the task and its result (e.g. the PNG of a capture) until the reload. `PlayerLoopDispatcher` does the same.

Some operations must run inside the player loop in Play Mode, because APIs such as `Screen.width` / `Screen.height` return Game View values only there (from `EditorApplication.update` they return the size of another view). For these, `PlayerLoopDispatcher` (`IPlayerLoopDispatcher`) inserts a system at the end of the `PostLateUpdate` phase (after Canvas layout updates and rendering, so that UI positions and raycasts match the frame shown in the Game View) through `IPlayerLoop` (implemented by `PlayerLoopAdapter`, so that tests do not change the real player loop) and runs queued functions there. It is called on the main thread (through `MainThreadDispatcher`) and returns a `Task` that completes in the next frame. It takes a `Func<T>` (the task returns its result) or an `Action`. Each update runs only the requests queued before it, so a request queued during an update runs in the next frame. It fails immediately outside Play Mode and while the Editor is paused (the player loop does not run then), and fails pending requests when Play Mode exits. `EntryPoint` creates it and subscribes it to `EditorApplication.playModeStateChanged`.

### Allocations in the Editor

Code on the main thread that runs once for every GameObject, component, Console row or Profiler sample keeps its garbage small, since a scene can hold tens of thousands of them and the garbage is collected on the Editor's main thread:

- A list that does not leave the method comes from `UnityEngine.Pool` (`ListPool<T>`, `HashSetPool<T>`) and is filled by the Unity API that takes a list (`Scene.GetRootGameObjects(List<GameObject>)`, `GameObject.GetComponents(List<T>)`) in place of the one that returns a new array. The pools are not thread-safe, so they are used on the main thread only (not in `GET /csharp/references`, which is answered on the server's thread)
- A list that is returned in a response is created with its capacity when the number of entries is known
- A loop over a `Transform`, an `Array` or an interface such as `IReadOnlyList<T>` uses `for` with an index: `foreach` allocates an enumerator for them. `foreach` over a `List<T>`, an array or a `Dictionary<TKey, TValue>` allocates nothing and stays
- LINQ and lambdas that capture a variable are avoided there; they stay where they run once for a request (e.g. to build an error message)
- A value that is the same for many entries is read once (the name of the scene of consecutive search results, the name of a `SerializedPropertyType`, the assembly name of consecutive curve bindings)

---

### JSON Serialization

Request/response JSON serialization uses DTO classes.

- Placed under `Editor/Domains/Models/<Feature>/`. namespace: `UniCortex.Editor.Domains.Models`
- `[Serializable]` attribute + public fields (camelCase)
- Must not contain Unity dependencies (`using UnityEngine`, etc.) since they are shared with the MCP server
- Unity side: `JsonUtility.ToJson()` / `JsonUtility.FromJson<T>()`
- MCP server / CLI side: `System.Text.Json` + `JsonOptions.Default` (`IncludeFields = true`, null values left out, and `JavaScriptEncoder.UnsafeRelaxedJsonEscaping`). The relaxed encoder writes characters such as `'` and non-ASCII letters (e.g. Japanese names and log messages) as they are instead of as `\uXXXX`: the output is read by agents and in a terminal, not put into HTML, and an escaped character takes six characters
- What the MCP server and the CLI return is read by agents as tokens, so they leave out fields that are empty in most entries of a long list: `children` of a GameObject without listed children, `components` of a search result without them, `stackTrace` of a log entry, `message` of a test result and `reference` of a property (`JsonOptions.CreateOmittingEmpty`, see each endpoint). Unity's `JsonUtility` always writes them, as `[]` or `""`
- The UniCortex.Core .csproj shares source via `<Compile Include="../../Editor/Domains/Models/**/*.cs" LinkBase="Models" />`

---

## API Endpoints

Responses are always `application/json; charset=utf-8`.
On error: an HTTP status code plus `{"error": "message"}`.
Requests with an `Origin` header get `403 Forbidden` before they are routed. Browsers add the header to the requests that a web page sends, and other clients (the MCP server, the CLI) do not. A web page can send a simple `POST` to `localhost` without a CORS preflight, so it could otherwise drive the Editor, and run any code through `/csharp/execute`, while the user browses the web.
Every request must prove that it knows the session's token (from `Library/UniCortex/config.json`) without sending it: it sends a new random value in the `X-UniCortex-Nonce` header, the SHA-256 of its body in the `X-UniCortex-Content-SHA256` header (`UniCortexSignature.HashBody`) and, in the `X-UniCortex-Signature` header, an HMAC-SHA256 with the token as the key over the nonce, its method, its path with the query as sent and that SHA-256 (`UniCortexSignature.SignRequest`). A request without a valid signature, with a nonce that the server accepted before, or with a body that does not have the SHA-256 that its header names, gets `401 Unauthorized` before it is routed. The server checks the signature and the nonce with the headers alone and reads the body only after that: it handles one request at a time, so a process without the token must not be able to hold it with a body that does not end. For the same reason it closes the connection after it answers a request whose body it did not read (`HttpListener` would otherwise read the rest of the body to keep the connection). The loopback address is reachable from every OS account on the machine (including services), and the file is readable by its owner only, so this keeps other accounts from running code in the Editor; and since the token itself never goes over the connection, a process of another account that holds the port while the domain reloads receives signatures instead, which the server does not accept again. It does see the bodies of the requests resent to it (e.g. the assembly of `/csharp/execute`); they are not encrypted, which is accepted, since it can neither run them in the Editor nor answer them. The checks run in `RequestAccessGuard`, which wraps the router: `403` first, then `401`.
A rejected request is logged to the Unity Console as a warning without its path: senders without the token choose the path, and the agent reads the Console (`GET /console/logs`), so its text must not come from them. A `405` is not logged.
Every response to a request with a valid signature carries an `X-UniCortex-Signature` header too: an HMAC-SHA256 with the token over the request's nonce, the status code and the SHA-256 of the body (`UniCortexSignature.SignResponse`), including the error responses that the server writes when a handler throws or the server stops. The MCP server and the CLI pass on only responses with a valid signature, so a process that holds the port cannot answer in the Editor's place: they resend the request (see `HttpRequestHandler`), and an unsigned `401` gets a message of their own, since its body may come from that process. The `403` and `401` responses are not signed.
An exception that a handler does not answer itself is answered by the router: an `ArgumentException` with `400 Bad Request` and `Invalid request: <message>`, any other exception with `500 Internal Server Error` and `Internal server error: <exception type>: <message>` (e.g. `Internal server error: InvalidOperationException: Failed to duplicate GameObject 'Cube'.`). The message is included so that the caller can tell why the request failed without reading the Unity Console; the full exception, with its stack trace, is also logged to the Console.
If the server is stopped while handling a request (e.g. by a domain reload), it answers `503 Service Unavailable`. The request has not been run in that case: requests and the server stop both run on the main thread, and the server waits (up to 10 seconds) for the response of a request that has run to be written before it closes.
The client resends a request, four times a second, until the server answers: on a refused connection, a 503, a dropped connection, an empty response, or a response that is not JSON (every response written by a request handler is JSON; a non-JSON one, such as a `400` written by the listener itself while it is closing, means the request never reached a handler). It stops resending after an hour, e.g. when the Editor is not running.
On macOS and Windows, while a request waits for its response (including the time spent resending it), the client reads the Editor's modal dialogs with the OS window APIs (see Editor Dialog), first after 5 seconds and then every 2 seconds. If one is open, the Editor cannot respond until it is closed, so the request fails at once with the dialog's title, message, and buttons, and tells the caller to close it with `click_editor_dialog_button`. This covers both a dialog shown while the request waits in the queue (e.g. a scene reload confirmation) and one shown by the request itself (e.g. "Saving failed", or the save panel of an untitled scene). The request is not cancelled in the Editor, so it may still run after the dialog is closed. When the dialogs cannot be read (e.g. without the Accessibility permission on macOS), and on Linux, where they are not read, the request keeps waiting until the dialog is closed. The client has no time limit for a request: a long operation that blocks the main thread (e.g. a platform switch or a large import) cannot be told apart from a dialog, and how long it takes cannot be known in advance. The caller stops waiting by cancelling the request (an MCP cancellation, or Ctrl+C in the CLI). To tell why a request may keep waiting, the MCP server checks the permission when it starts on macOS and, if it is missing, says so and how to grant it in the server's `instructions`. The CLI has no such startup message, so it prints a warning to stderr when it first fails to read the dialogs while a request waits, with the reason and how to grant the permission.
All scene-mutating operations support Undo.
Scenes are never saved implicitly. Endpoints that would close the loaded scenes or start the Test Runner (`/scene/create`, `/scene/open`, `/tests/run`) return `400 Bad Request` while a loaded scene has unsaved changes (`Scene.isDirty`): closing the scenes would drop the changes, and the Test Runner would ask to save them in a dialog that blocks the Editor. The error lists the scenes (an untitled one as `Untitled`) and tells the caller to save them with `save` or discard them with `discard_scene_changes`. An untitled scene can be neither saved with `save` (File/Save opens the save panel, which also blocks the Editor) nor discarded (it has no saved state), so when an untitled scene has changes, the error tells the caller to save it to an asset path with `save_scene_as` instead.

The same applies to the Prefab open in Prefab Mode. With Auto Save off (a toggle in the Prefab Mode header), its changes stay unsaved (`PrefabStage.scene.isDirty`), and leaving Prefab Mode makes Unity ask whether to save them in the "Prefab Has Been Modified" dialog (Save / Discard Changes / Cancel), which blocks the Editor. Cancelling it does not cancel the operation: `/scene/create` still replaced the main scenes behind Prefab Mode. So the endpoints that leave Prefab Mode (`/prefab/close`, `/prefab/open`, even for the Prefab already open, `/scene/create`, `/scene/open`, `/tests/run`) return `400 Bad Request` while it has unsaved changes, checked before the loaded scenes, and the error tells the caller to save them with `save` (File/Save saves the Prefab in Prefab Mode) or to discard them with `/prefab/close` with `discardChanges`. With Auto Save on, the changes are saved as they are made, so the Prefab has none. Entering play mode keeps Prefab Mode and does not ask.
Endpoints that save a new asset at a given path (`/scene/create`, `/scriptable-object/create`, `/animation-clip/create`, `/audio-mixer/create`, `/prefab/create`, `/timeline/create`) create any missing parent folders under `Assets/` first. A path outside `Assets/` or an asset that still cannot be saved returns `400 Bad Request` with the reason.

### Editor Control

#### GET `/editor/ping`

Server reachability check. **Logs `pong` to the Unity Console** and returns a response.

Response:
```json
{"status": "ok", "message": "pong"}
```

#### GET `/editor/status`
Returns the current state of the Editor. Also used for internal polling inside MCP tools.

Response:
```json
{"isPlaying": false, "isPaused": false, "isPlayingOrWillChangePlaymode": false}
```

`isPlayingOrWillChangePlaymode` is `EditorApplication.isPlayingOrWillChangePlaymode`: where the Editor is heading. It becomes `true` as soon as play mode is requested and stays so while the Editor enters it (e.g. while scripts that are still compiling are compiled first). It becomes `false` when the Editor starts exiting play mode (`ExitingPlayMode`), while `isPlaying` is still `true`, but not as soon as exiting is requested: after `isPlaying` is set to `false`, it stays `true` until the Editor starts exiting at a later frame (in Unity 6000.3, about 1.7 seconds after the request).

#### POST `/editor/play`
Enters Play mode. `EditorApplication.isPlaying = true`

The client then polls `GET /editor/status` four times a second until `isPlaying` is `true`, without a time limit: entering play mode waits for a running script compilation, which the Editor runs without blocking requests and which can take minutes in a large project. If `isPlayingOrWillChangePlaymode` is `false` before that, the Editor did not enter play mode (e.g. because of compile errors), and the request fails at once. `POST /editor/stop` is waited for in the same way until `isPlaying` is `false`, without checking `isPlayingOrWillChangePlaymode`: it stays `true` until the Editor starts exiting, so it cannot tell a request that has not started yet from one that was refused.

Response: `{"success": true}`

#### POST `/editor/stop`
Exits Play mode. `EditorApplication.isPlaying = false`

Response: `{"success": true}`

#### POST `/editor/step`
Advances one frame while paused. `EditorApplication.Step()`. Used for frame-by-frame game control.

Response: `{"success": true}`

#### POST `/editor/domain-reload`
Requests a domain reload (script recompilation). `CompilationPipeline.RequestScriptCompilation()`

The response is held until the compilation finishes:
- Compilation succeeded: `{"success": true}`, written right before the domain reload starts. The server stops for the reload only after this response has been written, so the request is not cancelled with a `503` (which would make the client resend it and reload the domain again)
- Compilation failed with errors (the domain is not reloaded): `400 Bad Request` with `{"error": "Script compilation failed, ..."}`
- In play mode: `400 Bad Request` without compiling. Depending on the "Script Changes While Playing" preference, compilation may be put off until play mode ends, and the held request would block every other request (the server handles one request at a time)

After a successful response, the client waits for `GET /editor/status` to succeed. It runs on the main thread, which is busy with the reload until the old server has stopped, so the answer comes from the new domain.

#### GET `/editor/platform`
Returns the active build target platform. `EditorUserBuildSettings.activeBuildTarget`

Response:
```json
{"activeBuildTarget": "StandaloneOSX"}
```

Build targets are named by the non-obsolete names of the `UnityEditor.BuildTarget` enum (an obsolete alias such as `iPhone` shares its value with `iOS`).

#### POST `/editor/platform/switch`
Switches the active build target platform. `EditorUserBuildSettings.SwitchActiveBuildTarget()`

Request body:
```json
{"buildTarget": "Android"}
```

- `buildTarget`: required. Name of the `UnityEditor.BuildTarget` enum, case-insensitive

Response:
```json
{"previousBuildTarget": "StandaloneOSX", "activeBuildTarget": "Android"}
```

- The switch runs synchronously on the main thread: assets are reimported and scripts are recompiled before the response, which can take several minutes. The domain reload starts after the call returns, and the server writes the response before it stops for the reload (same as `/editor/domain-reload`)
- Switching to the active build target does nothing and returns the same name in both fields. This also makes a request resent after a lost response harmless
- Unknown build target, or a build target whose platform module is not installed (`BuildPipeline.IsBuildTargetSupported`): `400 Bad Request`. The error lists the supported build targets
- In play mode, or when the switch fails: `400 Bad Request`

After a switch, the client waits for `GET /editor/status` to succeed, so that the answer comes from the new domain (see `/editor/domain-reload`).

#### POST `/editor/undo`
Undoes the most recent operation. `Undo.PerformUndo()`

Response: `{"success": true}`

#### POST `/editor/redo`
Redoes the most recently undone operation. `Undo.PerformRedo()`

Response: `{"success": true}`

#### POST `/editor/save`
Executes File/Save, saving the currently active stage. Applies to anything File/Save can save — scenes, Prefabs, Timeline, etc. `EditorApplication.ExecuteMenuItem("File/Save")`. For an untitled scene with unsaved changes, File/Save opens the save panel, which blocks the Editor; use `/scene/save-as` for it.

Request body: none

Response: `{"success": true}`

### Scene

#### POST `/scene/create`
Creates a new empty scene and saves it to the specified asset path. Returns 400 in Play Mode or while a loaded scene or the Prefab in Prefab Mode has unsaved changes.

Request body:
```json
{"scenePath": "Assets/Scenes/NewScene.unity"}
```

Response: `{"success": true}`

#### POST `/scene/open`
Opens a scene. `EditorSceneManager.OpenScene()`. Returns 400 in Play Mode or while a loaded scene or the Prefab in Prefab Mode has unsaved changes.

Request body:
```json
{"scenePath": "Assets/Scenes/Main.unity"}
```

Response: `{"success": true}`

#### POST `/scene/discard`
Discards the unsaved changes of every loaded scene. Does nothing when no scene has unsaved changes.

- Each scene with unsaved changes is reloaded from disk with `EditorSceneManager.ReloadScene()`, which is what the "Discard changes" item of the Hierarchy window's scene context menu calls. The method is internal, so it is called through reflection; if it is missing, the request returns `400` with the reason
- An untitled scene has no saved state to go back to. While one has unsaved changes, the request returns `400` without discarding anything
- Not undoable. Returns 400 in Play Mode

Request body: none

Response: `{"success": true}`

#### POST `/scene/save-as`
Saves the active scene to the specified asset path without the save panel, like File > Save As. `EditorSceneManager.SaveScene(activeScene, scenePath)`. This is how an untitled scene with unsaved changes gets saved, since `/editor/save` would open the save panel for it.

- The scene then refers to the new path. The file at its previous path (if any) keeps its last saved state
- Only the active scene (`SceneManager.GetActiveScene()`) is saved, as with File > Save As. Other loaded scenes are left as they are
- `scenePath` must end with `.unity`. Missing parent folders under `Assets/` are created
- Returns 400 when a file or folder already exists at `scenePath`, since `SaveScene` would overwrite it without asking, unlike the save panel. Saving to the scene's own path is a plain save
- Not undoable. Returns 400 in Play Mode

Request body:
```json
{"scenePath": "Assets/Scenes/NewScene.unity"}
```

Response: `{"success": true}`

#### GET `/scene/hierarchy`
Returns the GameObject hierarchy of every loaded scene as a tree, one entry per scene in Hierarchy window order.

- Scenes are enumerated with `SceneManager.sceneCount` / `GetSceneAt(i)`; scenes with `isLoaded == false` are skipped
- In Play Mode, the `DontDestroyOnLoad` scene is appended when it has root objects. The scene is obtained by calling the internal `EditorSceneManager.GetDontDestroyOnLoadScene()` through reflection (present in 2022.3 / 6000.2 / 6000.3); if the method is missing, the scene is skipped
- `isActive` is `true` for the scene returned by `SceneManager.GetActiveScene()`
- In Prefab Mode, a single entry for the Prefab contents is returned (`sceneName` is the root name, `scenePath` is the Prefab asset path, `isActive` is `true`)

Query parameters:
- `parentInstanceId`: return only the subtree of this GameObject (optional). The response has one entry, for the scene (or the Prefab contents) that holds it, whose `gameObjects` is the GameObject itself. 400 when it is not a GameObject in a loaded scene (for example, a GameObject of a Prefab asset that is not open in Prefab Mode)
- `depth`: how many levels to list below the top-level GameObjects, which are the scene roots or `parentInstanceId` (optional, 0 or greater). `0` lists the top-level GameObjects only. Omitted lists every level

Every node has `childCount`, the number of its children including the ones `depth` left out. In a large scene the whole tree can be thousands of nodes, so a caller can list the roots with `depth=0` and then expand the nodes it needs with `parentInstanceId`.

The MCP server and the CLI write `childCount` only on nodes whose children were left out (`childCount` is greater than the length of `children`), and `children` only on nodes that have some listed, so that a leaf is its `name` and `instanceId` only (e.g. `{"name":"Main Camera","instanceId":10200}`): most GameObjects of a large scene are leaves.

Response:
```json
{
  "scenes": [
    {
      "sceneName": "Boot",
      "scenePath": "Assets/Scenes/Boot.unity",
      "isActive": true,
      "gameObjects": [
        {
          "name": "Main Camera",
          "instanceId": 10200,
          "children": [],
          "childCount": 0
        }
      ]
    },
    {
      "sceneName": "Menu",
      "scenePath": "Assets/Scenes/Menu.unity",
      "isActive": false,
      "gameObjects": [
        {
          "name": "Canvas",
          "instanceId": 10300,
          "children": [
            {
              "name": "Button",
              "instanceId": 10400,
              "children": [],
              "childCount": 0
            }
          ],
          "childCount": 1
        }
      ]
    }
  ]
}
```

### GameObject

#### GET `/gameobjects?query=...`
Searches GameObjects in every loaded scene (including additively loaded scenes and, in Play Mode, the `DontDestroyOnLoad` scene) with the same query syntax as the Hierarchy window's search field. In Prefab Mode, only the Prefab contents are searched.

Query parameters:
- `query`: search query string (required)
- `parentInstanceId`: search only the descendants of this GameObject, inactive ones included (optional). The GameObject itself is not included. 400 when it is not a GameObject
- `maxResults`: return at most this many matches (optional, 0 or greater). Omitted returns every match; `0` returns only `totalCount`
- `includeComponents`: `true` or `false` (optional, default `true`). `false` leaves `components` empty, which is the largest part of each result; the MCP server and the CLI then leave the field out

Uses `HierarchyProperty(HierarchyType.GameObjects)` with `SetSearchFilter(query, SearchMode.All)`, the same search that backs the Hierarchy window. It reads the live scene state on every call, so objects created or loaded at runtime are always included. In Prefab Mode, `SetCustomScenes` restricts the search to the Prefab stage's scene. Scene header rows returned by `HierarchyProperty` are skipped. Results are in Hierarchy order and include inactive objects.

Unity Search (`SearchService`) is not used: its `scene` provider caches the object list and stops refreshing it after the domain reload on entering Play Mode, so runtime changes were missed.

Query tokens:

| Token | Example | Description |
|-------|---------|-------------|
| Plain text | `Main Camera` | Partial name match, case-insensitive. Multiple words must all match (AND) |
| `t:` | `t:Camera` / `t:Graphic` | Component type, case-insensitive. Derived types match too. Multiple `t:` tokens match any of them (OR) |
| `ref:` | `ref:12345:` | GameObjects that reference the object with that instanceId (including the object itself) |

Wildcards (`*`) are not supported. To narrow results by tag, layer, active state or scene, use the corresponding fields of each result. `path` is the Hierarchy path from the scene root, which tells apart objects with the same name; use `get_hierarchy` for the whole parent-child structure.

`totalCount` counts every match, including the ones left out by `maxResults`, so that a caller can tell whether the list is complete. Matches past `maxResults` are only counted: their components and paths are not built. In a large scene, a type query can match hundreds of objects, so narrow with `parentInstanceId` (for example, the root of one screen), `maxResults` or `includeComponents=false`.

Response:
```json
{
  "totalCount": 1,
  "gameObjects": [
    {
      "name": "Player",
      "instanceId": 10500,
      "activeSelf": true,
      "tag": "Untagged",
      "layer": 0,
      "isStatic": false,
      "hideFlags": 0,
      "components": ["UnityEngine.Transform", "UnityEngine.CharacterController"],
      "sceneName": "Menu",
      "path": "World/Player"
    }
  ]
}
```

#### POST `/gameobject/create`
Creates a GameObject. Undo-supported via `Undo.RegisterCreatedObjectUndo`.

Request body:
```json
{
  "name": "MyObject",
  "parentInstanceId": 67890,
  "siblingIndex": 0,
  "useRectTransform": true
}
```

- `name`: name of the GameObject to create (required)
- `parentInstanceId`: instanceId of the parent GameObject (optional). The object is placed with `GameObjectUtility.SetParentAndAlign`, so its local transform is reset and it inherits the parent's layer. If omitted, the object is created at the root of the active scene. An unknown instanceId returns an error
- `siblingIndex`: position among siblings, `0` = first (optional). Values beyond the last sibling place the object last; negative values are rejected. If omitted, the object is placed last
- `useRectTransform`: create the object with a `RectTransform` (optional). A `RectTransform` is also used automatically when the parent has one, mirroring the Editor's "Create Empty Child"

Response:
```json
{"name": "MyCube", "instanceId": 12345}
```

#### POST `/gameobject/delete`
Deletes a GameObject. Undo-supported via `Undo.DestroyObjectImmediate`.

Request body: `{"instanceId": 12345}`

Response: `{"success": true}`

#### POST `/gameobject/modify`
Modifies properties of a GameObject. Only the supplied fields are updated. Undo-supported via `Undo.RecordObject`.

Request body:
```json
{
  "instanceId": 12345,
  "name": "RenamedCube",
  "activeSelf": false,
  "tag": "Player",
  "layer": 8,
  "parentInstanceId": 67890,
  "siblingIndex": 0,
  "worldPositionStays": false
}
```

All fields other than `instanceId` are optional. Setting `parentInstanceId` to `0` moves the object to the root.

- `siblingIndex`: position among siblings, `0` = first. Without `parentInstanceId` it reorders the object within its current parent; with it, the index is applied after reparenting. Values beyond the last sibling place the object last; negative values are rejected. Undo-supported via `Undo.SetSiblingIndex`
- `worldPositionStays`: when changing the parent, keep the world transform (`true`, default) or keep the local transform (`false`). `false` is useful when moving between parents with different scales (e.g. another Canvas) or when the local values should be kept as-is. Passed to `Undo.SetTransformParent`

Response: `{"success": true}`

#### POST `/gameobject/duplicate`
Duplicates a GameObject with the Editor's own "Duplicate" command (Ctrl+D, `Unsupported.DuplicateGameObjectsUsingPasteboard()`). Children and components are copied, and prefab instances (including nested ones) stay linked to their prefab with their overrides; `Object.Instantiate` is not used because it would unpack them. The copy is placed under the same parent, directly after the original. The command works on the selection, so the selection is set to the source and restored afterwards. Undo-supported: the duplicate and the optional rename are collapsed into one Undo step.

Request body:
```json
{
  "instanceId": 12345,
  "name": "MyCopy"
}
```

- `instanceId`: instance ID of the GameObject to duplicate (required)
- `name`: name for the duplicate (optional). If omitted, the Editor's unique sibling name (e.g. `Cube (1)`) is kept.

Response:
```json
{"name": "Cube (1)", "instanceId": 67890}
```

### Component

Type resolution uses the pair `componentType` (fully qualified type name including namespace) and `assemblyName` (the name of the assembly that defines the type). Internally `Type.GetType($"{componentType}, {assemblyName}")` is used, so `assemblyName` should be the CLR assembly simple name (e.g. `UnityEngine.PhysicsModule`, `Assembly-CSharp`).

#### POST `/component/add`
Adds a component to a GameObject. Undo-supported via `Undo.AddComponent`.

Request body: `{"instanceId": 12345, "componentType": "UnityEngine.Rigidbody", "assemblyName": "UnityEngine.PhysicsModule"}`

Response: `{"success": true}`

#### POST `/component/remove`
Removes a component from a GameObject. Undo-supported via `Undo.DestroyObjectImmediate`.

Request body: `{"instanceId": 12345, "componentType": "UnityEngine.Rigidbody", "assemblyName": "UnityEngine.PhysicsModule", "componentIndex": 0}`

- `componentIndex`: index used when multiple components of the same type exist (default: 0)

Response: `{"success": true}`

#### GET `/component/properties?instanceId=12345&componentType=UnityEngine.Transform&assemblyName=UnityEngine.CoreModule`
Returns the visible serialized properties of the specified component (`SerializedProperty.NextVisible`).

Query parameters:
- `instanceId`: instanceId of the target GameObject (required)
- `componentType`: fully qualified component type name including namespace (required)
- `assemblyName`: assembly name that defines the type (required)
- `componentIndex`: index used when multiple components of the same type exist (optional, default: 0)
- `depth`: how many levels of children to list below the top-level properties (optional, 0 or greater). `0` lists the top-level properties only. Omitted, every level is listed

The children of arrays and lists, nested `[Serializable]` values and `[SerializeReference]` values (`Generic` and `ManagedReference` properties) are listed after them, with the full paths that `/component/property` accepts, e.g. `m_SceneBindings.Array.data[0].value`. An array lists its size (`<path>.Array.size`, which can be set to resize it) and then its elements. A `[SerializeReference]` value is expanded only where it first appears, since it can be referenced from several places and from itself (a cycle that would otherwise be followed forever). Other properties (strings, vectors, colors, curves, ...) are single entries, since their value is shown whole. Most components grow by a few dozen entries at most, but some are large (a ParticleSystem lists about 725 entries instead of 40), and so is a long list in a MonoBehaviour: use `depth: 0` for an overview.

Object references have a `reference` that names their target (see Object reference values).

Response (excerpt; `reference` of the other entries left out as in the MCP / CLI output):
```json
{
  "componentType": "UnityEngine.Playables.PlayableDirector",
  "properties": [
    {"path": "m_PlayableAsset", "type": "ObjectReference", "value": "Assets/Timelines/Intro.playable", "reference": "Assets/Timelines/Intro.playable (UnityEngine.Timeline.TimelineAsset)"},
    {"path": "m_InitialTime", "type": "Float", "value": "0"},
    {"path": "m_SceneBindings", "type": "Generic", "value": "Generic"},
    {"path": "m_SceneBindings.Array.size", "type": "ArraySize", "value": "1"},
    {"path": "m_SceneBindings.Array.data[0]", "type": "Generic", "value": "Generic"},
    {"path": "m_SceneBindings.Array.data[0].key", "type": "ObjectReference", "value": "Assets/Timelines/Intro.playable", "reference": "Assets/Timelines/Intro.playable: Activation Track (UnityEngine.Timeline.ActivationTrack)"},
    {"path": "m_SceneBindings.Array.data[0].value", "type": "ObjectReference", "value": "12346", "reference": "Stage/Door (UnityEngine.GameObject)"}
  ]
}
```

#### POST `/component/property`
Modifies a serialized property of a component. Uses the `SerializedObject` / `SerializedProperty` APIs, which automatically record an Undo entry.

Request body:
```json
{
  "instanceId": 12345,
  "componentType": "UnityEngine.Transform",
  "assemblyName": "UnityEngine.CoreModule",
  "propertyPath": "m_LocalPosition.x",
  "value": "1.5"
}
```

- `componentIndex`: index used when multiple components of the same type exist (optional, default: 0). Out of range returns 400
- `propertyPath`: Unity's `SerializedProperty.propertyPath` format
- `value`: passed as a string. The type is inferred automatically from `SerializedProperty.propertyType`
- `<array>.Array.size` (`ArraySize`) resizes the array. It must be 0 or greater

Response: `{"success": true}`

##### Object reference values

`ObjectReference` / `ExposedReference` properties accept the following `value` formats. The same rules apply to every tool that writes serialized properties (`/scriptable-object/property`, `/timeline/track/property`, `/timeline/clip/property`).

| Format | Example | Resolution |
|--------|---------|------------|
| Asset path | `Assets/Timelines/Intro.playable` | `AssetDatabase.LoadMainAssetAtPath` |
| Asset GUID (32 hex characters) | `0123456789abcdef0123456789abcdef` | `AssetDatabase.GUIDToAssetPath` |
| instanceId | `12345` | `EditorUtility.InstanceIDToObject` (scene / Prefab Mode objects, components, assets) |
| `null` | `null` | Clears the reference |

The resolved object is assigned as-is when it matches the field type. Otherwise the following candidates are tried in order, and the first one Unity accepts is assigned:

1. Components of the GameObject (for an instanceId of a GameObject, or a Prefab asset's root GameObject), in `GetComponents` order
2. Sub-assets stored in the same asset file (`AssetDatabase.LoadAllAssetsAtPath`, e.g. a Sprite inside a Texture)

If no candidate is accepted (type mismatch, or a scene object assigned to an asset), the property is left unchanged and 400 is returned.

When these properties are read (`/component/properties`, `/scriptable-object/properties`, `/timeline/track/properties`, `/timeline/clip/properties`), `value` is in the format above (an asset path, an instanceId, or `null`), so it can be passed back as-is. Since an instanceId does not say what the object is, the entry also has a `reference` that names the target, followed by its type:

| Target | `reference` |
|--------|-------------|
| Main asset | `Assets/Timelines/Intro.playable (UnityEngine.Timeline.TimelineAsset)` |
| Object inside an asset (e.g. a component of a Prefab asset, a sub-asset) | `Assets/Prefabs/Row.prefab: Row/Button (UnityEngine.UI.Image)` |
| Scene or Prefab Mode object | `Canvas/Panel/Button (UnityEngine.UI.Image)`: the hierarchy path |
| Set, but the target no longer exists (e.g. it was destroyed) | `Missing` (`value` is `null`) |

For entries that are not object references, and for references that are not set, `reference` is an empty string in the HTTP response (JsonUtility writes every field), and the MCP server / CLI leave it out of their output.

Example: assign a Timeline to a PlayableDirector:
```json
{
  "instanceId": 12345,
  "componentType": "UnityEngine.Playables.PlayableDirector",
  "assemblyName": "UnityEngine.DirectorModule",
  "propertyPath": "m_PlayableAsset",
  "value": "Assets/Timelines/Intro.playable"
}
```

### ScriptableObject

Create, read, and write `.asset` files (ScriptableObjects). Type resolution uses the `typeName` + `assemblyName` pair, the same as components. Property read/write reuses `SerializedPropertyValueConverter` / `SerializedPropertyValueParser` and shares the same string-based format as `get_component_properties` / `set_component_property`.

Reads only enumerate top-level properties. Nested `[Serializable]` types appear as a single `Generic` entry. Writes use `SerializedObject.FindProperty`, so dotted paths like `nestedField.x` or `arrayField.Array.data[0].value` are supported.

#### POST `/scriptable-object/create`
Creates a new `.asset` given a fully qualified type name. `ScriptableObject.CreateInstance` + `AssetDatabase.CreateAsset` + `Undo.RegisterCreatedObjectUndo`.

Request body:
```json
{
  "typeName": "MyNamespace.MyScriptableObject",
  "assemblyName": "Assembly-CSharp",
  "assetPath": "Assets/Data/MyData.asset"
}
```

Response: `{"success": true, "instanceId": 56789}`

#### GET `/scriptable-object/properties?assetPath=Assets/Data/MyData.asset`
Returns the list of top-level properties of an existing `.asset` file.

Query parameters:
- `assetPath`: asset path of the target `.asset` file (required)

Response:
```json
{
  "typeName": "MyNamespace.MyScriptableObject",
  "properties": [
    {"path": "m_Speed", "type": "Float", "value": "1.5"}
  ]
}
```

#### POST `/scriptable-object/property`
Updates a specific property on an `.asset`. Automatic Undo via `SerializedObject.ApplyModifiedProperties`, then `EditorUtility.SetDirty` + `AssetDatabase.SaveAssets`.

Request body:
```json
{
  "assetPath": "Assets/Data/MyData.asset",
  "propertyPath": "m_Speed",
  "value": "2.5"
}
```

Response: `{"success": true}`

### AnimationClip

Create `.anim` files (AnimationClip) and edit their float curves, e.g. to author clips for Timeline Animation tracks. Implemented with `AnimationUtility.SetEditorCurve` / `GetCurveBindings` / `GetEditorCurve` and `AnimationClipSettings`. Only float curves are supported (object reference curves such as sprite swaps are not).

A curve is identified by the binding triple `animatorRelativePath` + component type + `propertyName`:
- `animatorRelativePath`: path of the animated object relative to the Animator root (`EditorCurveBinding.path`) (e.g. `Root/Child`). Empty string (default) targets the Animator's own GameObject
- `componentType` + `assemblyName`: resolved the same way as components (e.g. `UnityEngine.UI.Image` + `UnityEngine.UI`, `UnityEngine.Transform` + `UnityEngine.CoreModule`). `UnityEngine.GameObject` is also accepted (e.g. `m_IsActive`)
- `propertyName`: serialized property name (e.g. `m_Color.a`, `m_AnchoredPosition.y`, `m_LocalScale.x`)

Curve writes are Undo-supported (`Undo.RegisterCompleteObjectUndo`), followed by `EditorUtility.SetDirty` + `AssetDatabase.SaveAssets`.

#### POST `/animation-clip/create`
Creates an empty AnimationClip. `AssetDatabase.CreateAsset` + `Undo.RegisterCreatedObjectUndo`.

Request body:
```json
{"assetPath": "Assets/Animations/FadeIn.anim", "loop": false, "frameRate": 60}
```

- `assetPath`: required. Must end with `.anim`
- `loop`: optional. Loop Time setting. Default: false
- `frameRate`: optional. Sample rate. `0` or omitted uses 60

Response: `{"success": true, "assetPath": "Assets/Animations/FadeIn.anim"}`

#### GET `/animation-clip/curves?assetPath=Assets/Animations/FadeIn.anim`
Returns the clip settings and all float curves with their keys.

Query parameters:
- `assetPath`: asset path of the AnimationClip (required)
- `animatorRelativePath`: return only the curves of this path (optional, exact match). An empty value selects the GameObject with the Animator; omitted returns every path
- `propertyName`: return only the curves of this property, e.g. `m_LocalPosition.x` (optional, exact match)
- `includeKeys`: `true` or `false` (optional, default `true`). `false` leaves `keys` empty; `keyCount` still tells the number of keys

A clip with many curves and keys is large, so a caller can list the curves with `includeKeys=false` and then get the keys of one curve with `animatorRelativePath` and `propertyName`.

Response:
```json
{
  "frameRate": 60,
  "loop": false,
  "length": 0.5,
  "curves": [
    {
      "animatorRelativePath": "Root/Child",
      "componentType": "UnityEngine.UI.Image",
      "assemblyName": "UnityEngine.UI",
      "propertyName": "m_Color.a",
      "keys": [
        {"time": 0, "value": 0, "inTangent": 0, "outTangent": 2, "leftTangentMode": "Linear", "rightTangentMode": "Linear"},
        {"time": 0.5, "value": 1, "inTangent": 2, "outTangent": 0, "leftTangentMode": "Linear", "rightTangentMode": "Linear"}
      ],
      "keyCount": 2
    }
  ]
}
```

- `leftTangentMode` / `rightTangentMode`: `AnimationUtility.TangentMode` names (`Free`, `Auto`, `ClampedAuto`, `Linear`, `Constant`)
- Infinite tangents (stepped keys, e.g. `Constant`) are returned as `±3.4028235E+38` (`float.MaxValue`), since JSON has no literal for infinity

#### POST `/animation-clip/curve/set`
Replaces one curve entirely with the given keys (creates it if missing).

Request body:
```json
{
  "assetPath": "Assets/Animations/FadeIn.anim",
  "animatorRelativePath": "Root/Child",
  "componentType": "UnityEngine.UI.Image",
  "assemblyName": "UnityEngine.UI",
  "propertyName": "m_Color.a",
  "keys": [
    {"time": 0, "value": 0, "tangentMode": "Linear"},
    {"time": 0.5, "value": 1, "tangentMode": "Linear"}
  ]
}
```

- `keys`: required, at least one. Sorted by `time`; duplicate times are rejected
- `keys[].inTangent` / `keys[].outTangent`: optional slopes, used when `tangentMode` is `Free`. `±3.4028235E+38` (`float.MaxValue`) is converted to an infinite slope, so values read by `GET /animation-clip/curves` can be passed back as-is
- `keys[].tangentMode`: optional, applied to both sides of the key. `Free` (default), `Auto`, `ClampedAuto`, `Linear`, or `Constant`. `Free` with the tangents omitted (0) gives flat tangents, i.e. a smooth ease in / ease out

Response: `{"success": true}`

#### POST `/animation-clip/curve/remove`
Removes one curve. Returns 400 when the curve does not exist.

Request body:
```json
{"assetPath": "Assets/Animations/FadeIn.anim", "animatorRelativePath": "Root/Child", "componentType": "UnityEngine.UI.Image", "assemblyName": "UnityEngine.UI", "propertyName": "m_Color.a"}
```

Response: `{"success": true}`

### AudioMixer

Create AudioMixer (`.mixer`) assets, edit their groups, effects, parameter values, exposed parameters and snapshots, and route AudioSources to groups. Unity has no public Editor API for editing mixers (`AudioMixerController`, `AudioMixerGroupController`, `AudioMixerEffectController`, `MixerEffectDefinitions` and their members are `internal`), so `AudioMixerControllerReflection` calls the same internal members the Audio Mixer window uses through reflection. The members were checked on Unity 2022.3 and 6000.3; if one is missing, the request fails with `400 Bad Request` and a "not supported" reason.

Groups are identified by `group`: either a path from the master group (e.g. `Master/Music`) or a group name (e.g. `Music`). A path match is tried first; a name that matches several groups is rejected with the list of their paths. Effects are identified by `effectIndex`, the index in the group's effect list as `GET /audio-mixer` returns it (the group's Attenuation effect counts too). Snapshots are identified by name.

Parameter values are the raw values `AudioMixer.SetFloat` takes, in the units `GET /audio-mixer` reports (volume in dB, pitch as a ratio where 1 is normal speed, effect parameters as `MixerEffectDefinitions` defines them). The Audio Mixer window multiplies some of them by `displayScale` (e.g. 1000 to show seconds as ms).

Edits to the mixer are Undo-supported (one Undo step per request), followed by `EditorUtility.SetDirty` + `AssetDatabase.SaveAssets`.

#### POST `/audio-mixer/create`
Creates a mixer with a `Master` group and one snapshot (`AudioMixerController.CreateMixerControllerAtPath`, the same as Assets > Create > Audio Mixer). Missing parent folders are created. Returns 400 when the path does not end with `.mixer` or an asset already exists there.

Request body: `{"assetPath": "Assets/Audio/Main.mixer"}`

Response: `{"success": true, "assetPath": "Assets/Audio/Main.mixer"}`

#### GET `/audio-mixer?assetPath=Assets/Audio/Main.mixer`
Returns the groups (depth-first from the master group) with their values and effects, the snapshots and the exposed parameters. Every `volume`, `pitch` and `values` array has one value per snapshot, in the order of `snapshots`.

Response:
```json
{
  "groups": [
    {
      "name": "Music", "path": "Master/Music", "volume": [-6.0], "pitch": [1.0],
      "effects": [
        {"index": 0, "name": "Attenuation", "sendTargetGroup": "", "sendTargetEffectIndex": -1, "parameters": []},
        {
          "index": 1, "name": "Lowpass", "sendTargetGroup": "", "sendTargetEffectIndex": -1,
          "parameters": [
            {"name": "Cutoff freq", "values": [800.0], "min": 10.0, "max": 22000.0, "units": "Hz", "displayScale": 1.0},
            {"name": "Resonance", "values": [1.0], "min": 1.0, "max": 10.0, "units": "", "displayScale": 1.0}
          ]
        }
      ]
    }
  ],
  "snapshots": [{"name": "Snapshot", "isStartSnapshot": true}],
  "exposedParameters": [{"name": "MusicCutoff", "groupPath": "Master/Music", "effectIndex": 1, "parameter": "Cutoff freq"}]
}
```

- `effects[].parameters`: the parameters of the effect, plus `mix` for the send level of a Send effect, or the wet mix level of an effect with "Allow Wet Mixing" on. The Attenuation effect has none: its level is the group's `volume`
- `effects[].sendTargetGroup` / `sendTargetEffectIndex`: for a Send effect, the group and the index of the Receive or Duck Volume effect it sends to (empty and -1 otherwise)
- `exposedParameters[].effectIndex`: -1 for a group parameter
- `exposedParameters[].parameter`: `volume`, `pitch`, `mix`, an effect parameter name, or `other` when the GUID matches none of them (`groupPath` is empty then)

#### POST `/audio-mixer/group/add`
Adds a child group with an Attenuation effect (`CreateNewGroup` + `AddChildToParent`). When the mixer has been opened in the Audio Mixer window, the group is also added to the current view; a mixer that has never been opened has no views yet, and the window shows every group when it creates them.

Request body: `{"assetPath": "Assets/Audio/Main.mixer", "groupName": "Music", "parentGroup": "Master"}`

- `groupName`: required. Must not contain `/` and must be unique among its siblings (so paths stay unique)
- `parentGroup`: optional, default is the master group

Response: `{"success": true, "path": "Master/Music"}`

#### POST `/audio-mixer/group/rename`
Renames a group. The master group can be renamed too. Returns 400 when a sibling already has the name.

Request body: `{"assetPath": "Assets/Audio/Main.mixer", "group": "Master/Music", "newName": "Songs"}`

Response: `{"success": true, "path": "Master/Songs"}`

#### POST `/audio-mixer/group/remove`
Removes a group with its child groups (`DeleteGroups`, the same as Delete in the Audio Mixer window): Send effects that send to the removed groups lose their target and stop exposing their send levels, and the parameters of the removed groups stop being exposed. Returns 400 for the master group.

Request body: `{"assetPath": "Assets/Audio/Main.mixer", "group": "Master/Music"}`

Response: `{"success": true, "removedPaths": ["Master/Music", "Master/Music/BGM"]}`

#### POST `/audio-mixer/effect/add`
Adds an effect to a group, as Add Effect in the Audio Mixer window does (`InsertEffect` + `AssetDatabase.AddObjectToAsset` + `PreallocateGUIDs`).

Request body: `{"assetPath": "Assets/Audio/Main.mixer", "group": "Master/Voice", "effect": "Send", "index": -1, "sendTargetGroup": "Master/Music", "sendTargetEffectIndex": -1}`

- `effect`: required. An effect of `MixerEffectDefinitions.GetEffectList()` (built-in effects and audio plugins), case-insensitive. Attenuation cannot be added. An unknown name returns 400 with the list of effects that can be added
- `index`: where to insert the effect (0 = first). Default -1: the end. Effects before the Attenuation effect are applied before the group's volume
- `sendTargetGroup`: only for a Send effect; the group to send to. Default: no target
- `sendTargetEffectIndex`: only for a Send effect; the index of a Receive or Duck Volume effect in `sendTargetGroup`. Default -1: the only such effect of that group (400 when it has none or several)

A Send that would make a feedback loop (`AudioMixerController.WillChangeOfEffectTargetCauseFeedback`) returns 400 and leaves the group unchanged. A new Send's send level (`mix`) is -80 dB, which is silent.

Response: `{"success": true, "effectIndex": 1}`

#### POST `/audio-mixer/effect/remove`
Removes an effect from a group (`AudioMixerController.RemoveEffect`, the same as Remove in the Audio Mixer window). Its exposed parameters stop being exposed. Removing a Receive or Duck Volume effect also clears the target of the Send effects that send to it and stops exposing their send levels. Returns 400 for the Attenuation effect.

Request body: `{"assetPath": "Assets/Audio/Main.mixer", "group": "Master/Music", "effectIndex": 1}`

Response: `{"success": true, "effect": "Lowpass"}`

#### POST `/audio-mixer/parameter/value`
Sets the value of a parameter in one snapshot.

Request body: `{"assetPath": "Assets/Audio/Main.mixer", "group": "Master/Music", "effectIndex": -1, "parameter": "volume", "value": -6, "snapshot": "Paused"}`

- `effectIndex`: -1 (default) for a group parameter, otherwise the index of the effect
- `parameter`: for a group, `volume` (-80 dB to the Audio Mixer window's maximum, 20 dB) or `pitch` (0.01 to 10). For an effect, a parameter name of the effect (case-insensitive), or `mix` for its send or wet mix level (-80 to 0 dB)
- `value`: required (the key must be present, since 0 is a valid value). A value out of the parameter's range returns 400
- `snapshot`: default is the start snapshot

Response: `{"success": true, "snapshot": "Paused", "value": -6.0}`

#### POST `/audio-mixer/parameter/expose`
Exposes a group's volume or pitch (`AddExposedParameter`), or an effect parameter, and names it, so runtime code can use `AudioMixer.SetFloat` / `GetFloat`. If the parameter is already exposed, it is renamed. Exposing and renaming are one Undo step. Returns 400 when another parameter already uses the name.

Request body: `{"assetPath": "Assets/Audio/Main.mixer", "group": "Master/Music", "effectIndex": -1, "parameter": "volume", "exposedName": "MusicVolume"}`

- `effectIndex` and `parameter`: the same as for `/audio-mixer/parameter/value`

Response: `{"success": true}`

#### POST `/audio-mixer/parameter/unexpose`
Stops exposing a parameter (`RemoveExposedParameter`). The parameter keeps its values. Returns 400 when no parameter is exposed under the name.

Request body: `{"assetPath": "Assets/Audio/Main.mixer", "exposedName": "MusicVolume"}`

Response: `{"success": true}`

#### POST `/audio-mixer/snapshot/add`
Adds a snapshot copied from another one (`CloneNewSnapshotFromTarget`, as Duplicate in the Audio Mixer window does) and names it. The snapshot being edited in the Audio Mixer window stays as it was. Returns 400 when a snapshot already has the name.

Request body: `{"assetPath": "Assets/Audio/Main.mixer", "name": "Paused", "copyFrom": "Snapshot"}`

- `copyFrom`: default is the start snapshot

Response: `{"success": true, "copiedFrom": "Snapshot"}`

#### POST `/audio-mixer/snapshot/remove`
Removes a snapshot (`AudioMixerController.RemoveSnapshot`). When it is the start snapshot, the first remaining snapshot becomes the start snapshot first, since Unity would otherwise leave the start snapshot pointing at the removed one. Returns 400 for the last snapshot.

Request body: `{"assetPath": "Assets/Audio/Main.mixer", "snapshot": "Paused"}`

Response: `{"success": true, "startSnapshot": "Snapshot"}`

#### POST `/audio-source/output/set`
Sets `AudioSource.outputAudioMixerGroup` (Undo-supported via `Undo.RecordObject`; recorded as a prefab override for prefab instances). Works for objects in scenes and in Prefab Mode.

Request body: `{"instanceId": 12345, "componentIndex": 0, "assetPath": "Assets/Audio/Main.mixer", "group": "Master/Music"}`

- `componentIndex`: index used when the GameObject has several AudioSources (default: 0)

Response: `{"success": true}`

### Prefab

#### POST `/prefab/create`
Saves a GameObject in a loaded scene or in the Prefab open in Prefab Mode as a Prefab asset. `PrefabUtility.SaveAsPrefabAsset()`, or `PrefabUtility.SaveAsPrefabAssetAndConnect(go, assetPath, InteractionMode.UserAction)` with `connect`. An existing Prefab at `assetPath` is replaced.

Request body:
```json
{"instanceId": 12345, "assetPath": "Assets/Prefabs/MyCube.prefab", "connect": false}
```

- `connect` (optional, default `false`): the GameObject becomes an instance of the new Prefab, like dragging it into the Project window. The GameObject, its children and its components stay the same objects (they keep their instanceIds), so references to them from other objects stay valid. This is how part of a Prefab is extracted into its own Prefab in Prefab Mode: the open Prefab then holds an instance of the new one, and has changes to save with `/editor/save` (UniCortex does not save it), unless Auto Save is on. Leaving Prefab Mode while they are unsaved fails, as described under API Endpoints. A GameObject that is the outermost root of a prefab instance becomes an instance of a new Prefab Variant of its Prefab (unpack it with `/prefab/unpack` first to get a plain Prefab). Undo reverts the link, but the saved asset is kept. Without `connect`, the GameObject is left unlinked
- Returns 400 when `assetPath` is the Prefab open in Prefab Mode (saving would replace the Prefab being edited), and, with `connect`, for the root of the Prefab open in Prefab Mode (it would turn that Prefab into a Variant of the new one) or for a GameObject that is part of a prefab instance but not its outermost root (Unity cannot save it)

Response:
```json
{"success": true, "guid": "0123456789abcdef0123456789abcdef"}
```

- `guid`: GUID of the saved Prefab asset

#### POST `/prefab/instantiate`
Instantiates a Prefab into the scene. `PrefabUtility.InstantiatePrefab()` + `Undo.RegisterCreatedObjectUndo`

Request body:
```json
{"assetPath": "Assets/Prefabs/MyCube.prefab"}
```

Response:
```json
{"name": "MyCube", "instanceId": 56789}
```

#### POST `/prefab/open`
Opens a Prefab asset in Prefab Mode. `PrefabStageUtility.OpenPrefab()`. Returns 400 while the Prefab already open in Prefab Mode has unsaved changes.

Request body:
```json
{"assetPath": "Assets/Prefabs/MyCube.prefab"}
```

Response: `{"success": true}`

#### POST `/prefab/close`
Closes Prefab Mode and returns to the main stage. `StageUtility.GoToMainStage()`. Returns 400 while the Prefab has unsaved changes, unless `discardChanges` is true: then `PrefabStage.ClearDirtiness()` drops them first, so that Unity does not ask to save them, and the Prefab asset is left as it was saved.

Request body (optional):
```json
{"discardChanges": false}
```

Response: `{"success": true}`

#### POST `/prefab/unpack`
Unpacks a prefab instance into plain GameObjects, like the Hierarchy window's Prefab > Unpack / Unpack Completely. `PrefabUtility.UnpackPrefabInstance(go, mode, InteractionMode.UserAction)`, which records one Undo step. Works on a prefab instance in a loaded scene and on one inside the Prefab open in Prefab Mode (the Prefab then has changes to save with `/editor/save`, unless Auto Save is on). The GameObjects keep their instanceIds.

Request body:
```json
{"instanceId": 12345, "mode": "OutermostRoot"}
```

- `instanceId`: the outermost root of the prefab instance (required). Returns 400 when the GameObject is not part of a prefab instance, or when it is inside one but not its outermost root (the error names the outermost root and its instanceId)
- `mode`: `OutermostRoot` (default) unpacks only this instance, so nested prefab instances inside it stay linked to their prefabs (each becomes an outermost prefab instance root). `Completely` unpacks the nested prefab instances too. Other values return 400

Response: `{"success": true}`

### Asset

#### POST `/asset-database/refresh`
Refreshes the asset database. `AssetDatabase.Refresh()`

Response: `{"success": true}`

### Project Window

#### POST `/project-window/select`
Selects the specified asset in the Project window, brings the window to the front, and pings the asset.

Request body:
```json
{"assetPath": "Assets/Scenes/Main.unity"}
```

- `assetPath`: required. Asset path to select

Response:
```json
{"success": true}
```

### Console

#### GET `/console/logs`
Returns the most recent Unity Console log entries.

Query parameters:
- `count` (optional, default: 100): number of entries to fetch

Response:
```json
{
  "logs": [
    {
      "message": "NullReferenceException: ...",
      "stackTrace": "at MyScript.Update() ...",
      "type": "Error"
    }
  ]
}
```

- `type`: one of `Log`, `Warning`, `Error`
- `stackTrace`: empty unless stack traces were asked for. The MCP server and the CLI leave it out of the entries where it is empty

The entries are read from the last row of the Console backwards with the internal `LogEntries.GetEntryInternal`, which copies the whole message of a row with its stack trace (a few KB). When a level is left out (e.g. only errors are asked for), the mode of each row is read first with `LogEntries.GetLinesAndModeFromEntryInternal`, which the Console window draws its rows with, and the rows of the levels left out are skipped without copying their messages. If that method is missing, every row is read with `GetEntryInternal` as before.

#### POST `/console/clear`
Clears the Unity Console logs. `LogEntries.Clear()`

Response: `{"success": true}`

### Menu Items

#### POST `/menu-item/execute`
Executes a Unity menu item. `EditorApplication.ExecuteMenuItem()`

Request body: `{"menuPath": "GameObject/3D Object/Cube"}`

Response: `{"success": true}`

#### POST `/tests/run`
Starts a test run via the Unity Test Runner (`TestRunnerApi.Execute`) and returns once it has started. The results are obtained from `GET /tests/result`.

Request body:
```json
{"testMode": "EditMode", "testNames": ["MyTests.TestA"]}
```

- `testMode`: `EditMode` or `PlayMode` (optional, default: `EditMode`)
- `testNames`: array of test names (optional)
- `groupNames`: array of test group names (optional)
- `categoryNames`: array of test category names (optional)
- `assemblyNames`: array of test assembly names (optional)

Response: `202 Accepted` with `{"success": true}`. Returns 400 in Play Mode or while a loaded scene or the Prefab in Prefab Mode has unsaved changes (they are not saved before the run).

#### GET `/tests/result`
Returns the result of the latest run started by `POST /tests/run`. While the run is in progress, the body is empty; clients retry until the result is stored.

- The results are recorded by callbacks registered with `TestRunnerApi.RegisterCallbacks` once per domain (from the static constructor). They only record while a run started by `POST /tests/run` is pending, so runs started elsewhere (e.g. the Test Runner window) are ignored
- The run state is kept in `SessionState`, so it survives domain reloads during the run (e.g. entering Play Mode for Play Mode tests): the results reported so far are saved on `AssemblyReloadEvents.beforeAssemblyReload` and restored by the callbacks registered in the next domain

Response:
```json
{
  "passed": 10,
  "failed": 1,
  "skipped": 2,
  "results": [
    {"name": "MyTests.ShouldWork", "status": "Passed", "duration": 0.05},
    {"name": "MyTests.ShouldFail", "status": "Failed", "duration": 0.02, "message": "Expected true but was false"}
  ]
}
```

`message` is empty for a passed test; the MCP server and the CLI leave it out then. The `run_tests` MCP tool and the `test run` CLI command can leave out the results of passed tests (`includePassed: false` / `--no-passed`), keeping `passed`, `failed` and `skipped`. They filter on their side after reading this response: the Editor stores the result as JSON, and a large suite returns thousands of passed results that a caller rarely reads.

### View

#### POST `/scene-view/focus`
Switches focus to the Scene View.

Response: `{"success": true}`

#### GET `/scene-view/capture`
Captures the Scene View as a PNG image. Available in both Edit Mode and Play Mode.

- Focuses the Scene View first, then on a later main thread tick renders `SceneView.lastActiveSceneView.camera` into an offscreen RenderTexture at the Scene View's pixel size. The Scene View camera is only set up while the Scene View draws itself (e.g. it stays at the origin after a domain reload while hidden behind the Game View tab), so it must be shown before capturing
- In Prefab Mode, the Prefab contents are captured, because the Scene View camera renders the Prefab stage's preview scene
- Gizmos, the grid and Screen Space - Overlay UI are not included
- Returns 400 if no Scene View is open

Response: `{ "pngDataBase64": "<base64>" }` (`Content-Type: application/json`)

#### POST `/game-view/focus`
Switches focus to the Game View. When the Play Mode window is in the Simulator view, the Simulator view (the main Play Mode view, `PlayModeView.GetMainPlayModeView`) is focused instead.

Response: `{"success": true}`

#### GET `/game-view/capture`
Captures the Game View as a PNG image. Play Mode only.

Query parameters:
- `drawSafeArea` (optional, default `false`): when `true`, draws the outline of the safe area (`Screen.safeArea`, yellow) and fills the cutouts (`Screen.cutouts`, translucent red) on the image, using the values of `GET /game-view/safe-area`. Useful with the Simulator view to check whether UI overlaps the notch or the camera hole
- `deviceFrame` (optional): in the Simulator view, draws the device frame of the Simulator view (bezel, rounded corners, notch, camera hole) around the image, the way the Simulator view draws it (`DeviceView`): the game image is placed on the device screen in portrait layout according to the screen orientation (excluding the screen insets, e.g. the Android navigation bar), the frame image of the device (`DeviceLoader.LoadOverlay`, accessed via reflection; a plain border when the device has none) is drawn over it, and the whole device is rotated by the device rotation. The image is larger than the screen by the frame thickness (e.g. 1200x2460 for Google Pixel 5) and its pixels no longer match screen coordinates. When omitted, the frame is drawn in the Simulator view (so that UI overlapping the notch or the rounded corners is noticed early) and not in the Game view. `false` captures only the screen. `true` returns 400 in the Game view. Can be combined with `drawSafeArea`

- Returns 400 in Edit Mode (use `GET /scene-view/capture` instead). The Game View is not opened or focused in that case
- Captures only the game image at the Game View resolution (e.g. 1920x1080), including Screen Space - Overlay UI and without the editor chrome
- Targets the main Play Mode view (`PlayModeView.GetMainPlayModeView`, accessed via reflection), which is the Game view or the Simulator view. In the Simulator view, the simulated device screen is captured at the device resolution in the current orientation (with the device frame unless `deviceFrame` is `false`)
- Opens the Game View if no Play Mode view is open (`EditorWindow.GetWindow`) and focuses the main Play Mode view first (it only renders while visible), then on a later main thread tick reads its render target (`PlayModeView.m_TargetTexture`, accessed via reflection)
- On graphics APIs whose UV origin is at the top (`SystemInfo.graphicsUVStartsAtTop`, e.g. Metal / Direct3D / Vulkan), the render target is stored upside down, so it is flipped vertically before encoding
- Returns 400 if the Game View is not open or has not been rendered yet

Response: `{ "pngDataBase64": "<base64>" }` (`Content-Type: application/json`)

#### GET `/game-view/size`
Gets the current Game View size (width and height in pixels).

Response:
```json
{"screenWidth": 1920, "screenHeight": 1080}
```

#### GET `/game-view/size/list`
Returns the list of available Game View sizes (built-in + custom).

Response:
```json
{
  "sizes": [
    {"index": 0, "name": "Free Aspect", "width": 0, "height": 0, "sizeType": "AspectRatio"},
    {"index": 1, "name": "1920x1080", "width": 1920, "height": 1080, "sizeType": "FixedResolution"}
  ],
  "selectedIndex": 1
}
```

#### POST `/game-view/size`
Sets the Game View resolution. Specify the index obtained from `GET /game-view/size/list`.

Request body:
```json
{"index": 1}
```

Response: `{"success": true}`

#### POST `/game-view/size/add`
Adds a fixed resolution to the Game View size list of the current platform (`GameViewSizes.currentGroup`, accessed via reflection) and returns its index. The new size is not selected; select it with `POST /game-view/size`.

Request body:
```json
{"name": "Phone Half", "width": 642, "height": 1389}
```

- `name` is required and up to 40 characters. `width` and `height` must be between 10 and 99999. Unity would otherwise cut the name and clamp the size without telling, so other values return 400
- If a fixed resolution with the same name and size already exists (built-in or custom), nothing is added and its index is returned with `added: false`
- The size is added after the existing sizes (`GameViewSizeGroup.AddCustomSize`), so the indices of the existing sizes and the selected size do not change
- The size is saved to the Unity preferences (`GameViewSizes.SaveToHDD`, `GameViewSizes.asset` in the preferences folder), the same as a size added from the Game View's resolution menu. It remains after the Editor restarts and is shared by all projects on the machine
- Does not open or focus the Game View
- Useful to capture smaller images with the same aspect ratio as the device, e.g. 642x1389 for 1284x2778

Response: `{"index": 25, "added": true}`

#### GET `/game-view/scale`
Gets the current Game View scale (zoom factor, `1.0` = 100%) together with the valid range. The range is dynamic and depends on the window size and the selected resolution.

Response:
```json
{"scale": 1.0, "minScale": 0.5, "maxScale": 10.0}
```

#### POST `/game-view/scale`
Sets the Game View scale (zoom factor). The value is clamped to the valid range, and the applied (clamped) scale is returned.

Request body:
```json
{"scale": 2.0}
```

Response: `{"success": true, "scale": 2.0}`

#### GET `/game-view/view-type`
Gets whether the Play Mode window shows the Game view or the Device Simulator view (`PlayModeWindow.GetViewType`). Opens a Game View if no Play Mode view is open.

Response: `{"viewType": "GameView"}` (`"GameView"` or `"SimulatorView"`)

#### POST `/game-view/view-type`
Switches the Play Mode window between the Game view and the Device Simulator view (`PlayModeWindow.SetViewType`). The Game view does not simulate `Screen.safeArea` / `Screen.cutouts`, so switch to the Simulator view to check how UI looks on a device with a notch.

Request body:
```json
{"viewType": "SimulatorView"}
```

Response: `{"viewType": "SimulatorView"}` (the view type after switching)

- Returns 400 if `viewType` is missing or is not `"GameView"` / `"SimulatorView"`

#### GET `/game-view/simulator/devices`
Returns the devices available in the Simulator view, with the selected device and its rotation. Read from the Simulator view's internal `DeviceSimulatorMain` (via reflection).

Response:
```json
{
  "devices": [
    {"index": 0, "name": "Apple iPad Mini 4", "screenWidth": 1536, "screenHeight": 2048},
    {"index": 6, "name": "Google Pixel 5", "screenWidth": 1080, "screenHeight": 2340}
  ],
  "selectedIndex": 6,
  "rotation": 0
}
```

- `screenWidth` / `screenHeight`: the native resolution of the device's (first) screen in portrait orientation
- `rotation`: clockwise rotation of the device in degrees (0, 90, 180 or 270), the value the rotate buttons of the Simulator toolbar change
- Returns 400 if the Play Mode window is not in the Simulator view

#### POST `/game-view/simulator/device`
Selects the simulated device and/or its rotation in the Simulator view. Same as choosing a device from the device list popup (`DeviceSimulatorMain.deviceIndex`) and pressing the rotate buttons (`UserInterfaceController.Rotation`), accessed via reflection.

Request body:
```json
{"index": 6, "rotation": 90}
```

- `index`: index from `GET /game-view/simulator/devices`. `-1` keeps the current device
- `rotation`: clockwise rotation in degrees (0, 90, 180 or 270). `-1` keeps the current rotation. Whether the screen orientation follows the rotation depends on the Player Settings (auto rotation and allowed orientations)

Response: `{"deviceName": "Google Pixel 5", "rotation": 90}`

- Returns 400 if both are `-1`, if `index` is out of range, if `rotation` is not one of the allowed values, or if the Play Mode window is not in the Simulator view

#### GET `/game-view/safe-area`
Gets the screen size, the safe area and the cutouts of the main Play Mode view. Available in Edit Mode and Play Mode.

- Simulator view: the values of the simulated screen (`Screen.width` / `height` / `safeArea` / `cutouts` / `orientation` of the internal `ScreenSimulation`). Pending orientation changes are applied first (`ScreenSimulation.ApplyChanges`), so the result reflects a rotation that has just been set
- Game view: the Game view does not simulate a safe area, so the safe area is the whole screen (`Handles.GetMainGameViewSize`), `cutouts` is empty, and `deviceName` / `orientation` are empty
- Rects are in screen coordinates (origin at the bottom-left), the same as `GET /input/ui-pointer-targets` and the mouse input endpoints

Response:
```json
{
  "viewType": "SimulatorView",
  "deviceName": "Google Pixel 5",
  "orientation": "Portrait",
  "screenWidth": 1080,
  "screenHeight": 2340,
  "safeArea": {"x": 0.0, "y": 0.0, "width": 1080.0, "height": 2204.0},
  "cutouts": [{"x": 0.0, "y": 2204.0, "width": 136.0, "height": 136.0}]
}
```

### Recording

Recording features powered by the Unity Recorder package (`com.unity.recorder`). Lets you list recorders and add, remove, start, and stop Movie Recorders. The recorder list is reset on domain reload.

#### GET `/recorder/all/list`
Returns all registered recorders together with their settings and errors.

Response:
```json
{
  "recorders": [
    {
      "index": 0,
      "type": "Movie",
      "name": "MyRecorder",
      "enabled": true,
      "outputPath": "/path/to/output.mp4",
      "encoder": "UnityMediaEncoder",
      "encodingQuality": "Low",
      "errors": []
    }
  ]
}
```

#### POST `/recorder/movie/add`
Adds a Movie Recorder to the list. Source is fixed to Game View, resolution is fixed to Game View Resolution. Audio is OFF by default.

Request body:
```json
{
  "name": "MyRecorder",
  "outputPath": "/path/to/output.mp4",
  "encoder": "UnityMediaEncoder",
  "encodingQuality": "Low",
  "captureAudio": false
}
```
- `name`: required. Name of the Movie Recorder
- `outputPath`: required. Output file path
- `encoder`: optional. `"UnityMediaEncoder"` (default), `"ProRes"`, `"GIF"`
- `encodingQuality`: optional. Only valid for UnityMediaEncoder. `"Low"` (default), `"Medium"`, `"High"`
- `captureAudio`: optional. Capture audio. Default `false`
- Odd resolutions produce an error in MP4. Set the Game View size to an even resolution beforehand.

Response: `{"name": "MyRecorder"}`

#### POST `/recorder/movie/remove`
Removes the Movie Recorder at the given index from the list.

Request body: `{"index": 0}`

- Returns 400 if the index is out of range

Response: `{"success": true}`

#### POST `/recorder/movie/start`
Starts recording with the Movie Recorder at the given index. Play Mode only. Manual mode, Constant frame rate.

- Records using `RecorderController` + `MovieRecorderSettings`
- Recording is automatically stopped and cleaned up when leaving Play Mode
- Returns 400 if Unity Recorder is not installed
- Returns 400 in Edit Mode
- Returns 400 if the Movie Recorder has errors

Request body:
```json
{
  "index": 0,
  "fps": 30
}
```
- `index`: index of the Movie Recorder to use (obtained via `get_all_recorders`)
- `fps`: optional. Default 30

Response: `{"success": true}`

#### POST `/recorder/movie/stop`
Stops recording and writes the file out.

- Returns 400 if not currently recording

Response: `{"outputPath": "/path/to/output.mp4"}`

### Profiler

Records with the Unity Profiler, summarizes what it recorded, and changes what it records, so that agents can measure performance without reading the Profiler window. No additional package is needed.

- Recording is switched through the Profiler window, the same way as its Record button (the internal `ProfilerWindow.SetRecordingEnabled`, called through reflection, in every open Profiler window). The window keeps its own recording state: it writes the state back to `ProfilerDriver.enabled` when it gets focus, restores the saved state when it opens, and stops recording when it closes. Setting `ProfilerDriver.enabled` alone would be undone and leave the Record button out of step
- The target (Play Mode, Edit Mode, or a connected Player) is the one selected in the Profiler window and is not changed. With the Play Mode target, frames are recorded only in Play Mode
- The Profiler keeps only the last frames (Preferences > Analysis > Profiler > Frame count, 300 by default); older frames are dropped. In a light scene 300 frames last well under a second

#### POST `/profiler/recording/start`
Opens the Profiler window if it is not open (without focusing it), clears the recorded frames, and starts recording.

- Returns 400 if `ProfilerWindow.SetRecordingEnabled` is missing (an unsupported Unity version)

Response: `{"target": "PlayMode"}`
- `target`: `"PlayMode"`, `"EditMode"`, or `"Player"` (a Player connected to the Profiler)

#### POST `/profiler/recording/stop`
Stops recording, then saves the recorded frames when `savePath` is given. Stopping when not recording does nothing.

Request body: `{"savePath": "Temp/capture.data"}`
- `savePath`: optional. A `.data` file (the format the Profiler window loads), absolute or relative to the project root. Missing folders are created and an existing file is overwritten
- Returns 400 without stopping if `savePath` does not end with `.data`
- Returns 400 if there are no frames to save (recording has been stopped by then)

Response: `{"savedPath": "/path/to/project/Temp/capture.data"}` (empty when the frames were not saved)

#### GET `/profiler/summary?markerCount=10&threadName=Main%20Thread&counters=Batches%20Count,GPU%20Frame%20Time&callStackCount=10`
Summarizes one thread of the frames the Profiler keeps, including frames a person recorded in the Profiler window. It can be called while recording.

- `markerCount`: optional. How many markers to list. Default 10. Returns 400 if it is not an integer or is less than 1
- `threadName`: optional. The thread to summarize: its name, prefixed with its group and a dot when it has one (`Main Thread`, `Render Thread`, `Job.Worker 0`, `Background Job.Worker 0`). Names alone repeat across groups, so the group is part of the name. Threads with the same full name (e.g. several `Scripting Threads.Thread Pool Worker`) are added up. Default `Main Thread`. Thread indices change from frame to frame, so the threads are looked up by name in every frame. Returns 400 listing the threads of the last frame if no frame has the thread
- `counters`: optional. Names of Profiler counters, separated by commas (e.g. `Batches Count`, `SetPass Calls Count`, `GPU Frame Time`, `Total Used Memory`, `GC Allocated In Frame`). Counters are read from the main thread with `FrameDataView.GetCounterValueAsDouble`, whatever their type. Returns 400 listing the counters with a value in the last frame if a counter has no value in any frame
- `callStackCount`: optional. How many recorded call stacks to list. Default 10; 0 lists none and skips reading them. Returns 400 if it is not an integer or is negative
- Returns 400 if no frames are recorded
- Each frame of the thread is read with `ProfilerDriver.GetHierarchyFrameDataView` (samples with the same name under the same parent merged)
- The CPU frame time is `frameTimeMs` of the frame, the same whatever the thread. The p95 is by the nearest-rank method
- The GC Alloc of a frame is the sum of the GC Alloc column over the top-level items of the thread, because the column of an item includes its children
- Markers are added up by name over the whole hierarchy and all the frames, and sorted by total self time (then by name). `selfTimeMaxMs` is the largest self time in one frame, adding up a marker that appears under several parents. In Play Mode, `EditorLoop` is the Editor's own work outside the game. With Deep Profile, C# methods are markers too (e.g. `Assembly-CSharp.dll!::Enemy.Update()`)
- Counters: `average` is over the frames that have a value, `last` is the value in the latest frame that has one (for memory counters, the memory at the end), and `unit` is the unit of the counter's metadata (`Count`, `Bytes`, `TimeNanoseconds`, `Percent`, `FrequencyHz` or `Undefined`)
- Call stacks are read from every sample of the thread with `RawFrameDataView.GetSampleCallstack`, so they appear only for samples recorded while Call Stacks was on (see `/profiler/settings`). Samples with the same marker and the same resolved methods are added up and sorted by count (then by bytes). Methods are resolved with `FrameDataView.ResolveMethodInfo`; addresses that do not resolve are left out. `totalBytes` is the sum of the first metadata of `GC.Alloc` samples (the size allocated), and 0 for other markers. With `NativeAlloc`, the methods are native functions (e.g. `MemoryManager::Allocate(...)`)

Response:
```json
{
  "isRecording": false,
  "threadName": "Main Thread",
  "firstFrameIndex": 374,
  "lastFrameIndex": 673,
  "frameCount": 300,
  "cpuFrameTimeAverageMs": 1.19,
  "cpuFrameTimeP95Ms": 2.06,
  "cpuFrameTimeMaxMs": 22.36,
  "slowestFrameIndex": 672,
  "gcAllocAverageBytes": 1056,
  "gcAllocMaxBytes": 1056,
  "gcAllocMaxFrameIndex": 374,
  "markers": [
    {
      "name": "EditorLoop",
      "selfTimeTotalMs": 284.66,
      "selfTimePerFrameMs": 0.95,
      "selfTimeMaxMs": 22.09,
      "calls": 900
    }
  ],
  "counters": [
    {
      "name": "Batches Count",
      "unit": "Count",
      "frameCount": 300,
      "average": 4,
      "max": 4,
      "maxFrameIndex": 374,
      "last": 4
    }
  ],
  "callStacks": [
    {
      "marker": "GC.Alloc",
      "count": 300,
      "totalBytes": 316800,
      "frames": [
        {
          "method": "Assembly-CSharp.dll!::Enemy.Update()",
          "file": "/path/to/project/Assets/Enemy.cs",
          "line": 8
        }
      ]
    }
  ]
}
```

#### GET `/profiler/settings`
Opens the Profiler window if it is not open (without focusing it), and returns what the Profiler records. Modules belong to a window, so the window is needed to list them.

- Returns 400 if the internal members used for modules are missing (an unsupported Unity version)

Response:
```json
{
  "isRecording": false,
  "target": "PlayMode",
  "deepProfiling": false,
  "callStacks": ["GCAlloc"],
  "modules": [
    {"name": "CPU Usage", "active": true},
    {"name": "GPU Usage", "active": false}
  ]
}
```
- `callStacks`: the kinds of samples recorded with call stacks (`ProfilerDriver.memoryRecordMode`): `GCAlloc`, `UnsafeUtilityMalloc`, `JobHandleComplete`, `NativeAlloc`. Empty when Call Stacks is off
- `modules`: the modules of the Profiler window in the order it lists them, by the names it shows. Custom modules are included

#### POST `/profiler/settings`
Changes what the Profiler records, for the frames recorded afterwards. Only the fields given are changed, and all of them are checked before any is changed.

Request body:
```json
{
  "deepProfiling": true,
  "callStacks": ["GCAlloc", "JobHandleComplete"],
  "activateModules": ["GPU Usage"],
  "deactivateModules": ["Audio"]
}
```
- `deepProfiling`: optional. Sets `ProfilerDriver.deepProfiling`. When the Editor is recorded, scripts are instrumented only when they are loaded, so a change requests a domain reload (`EditorUtility.RequestScriptReload`, as the Profiler window does) and the response is sent right before the reload starts. A change in Play Mode returns 400, because reloading scripts there interrupts the game (the window asks with a dialog first). A connected Player applies it without a reload
- `callStacks`: optional. Replaces the kinds recorded with call stacks; an empty array turns Call Stacks off. Sets `ProfilerDriver.memoryRecordMode`, and in every open Profiler window also the private `SetCallstackRecordMode` and `m_CallstackRecordMode`, because the window shows its own copy of the mode, read from the driver only when it opens. Returns 400 for an unknown kind
- `activateModules` / `deactivateModules`: optional. Module names, as listed by `GET /profiler/settings`. Opens the Profiler window if it is not open, and switches each module in every open Profiler window with the internal `ProfilerWindow.SetProfilerModuleActiveState` (what the module's checkbox in the Profiler Modules menu does: collects its data or stops, and saves the state in the preferences). Returns 400 listing the modules for an unknown name, or for a name in both
- Returns 400 if no field is given

Response: `{"domainReloading": true}` (`true` when scripts are being reloaded for Deep Profile; the server is unavailable until the reload ends)

### Input

Device-level input dispatch via the Unity Input System package (`com.unity.inputsystem`). Queues device-level events using `InputSystem.QueueEvent()`. Requires Play mode. Only available when the Input System package is installed.

**Behavior**: Directly updates Input System actions (`InputAction`, `PlayerInput`) and the state of `Keyboard.current` / `Mouse.current`. Legacy `UnityEngine.Input.GetKey()` / `Input.GetMouseButton()` are not triggered.

**Virtual devices**: The events are sent to a virtual `Mouse` (`UniCortexMouse`) and a virtual `Keyboard` (`UniCortexKeyboard`) instead of the physical devices, so that events from the physical devices do not overwrite the simulated state (with `AllDeviceInputAlwaysGoesToGameView`, physical input also goes to the game in Play mode). A virtual device is added with `InputSystem.AddDevice` when it is first needed and made current (`MakeCurrent()`) each time an event is sent, so code reading `Mouse.current` / `Keyboard.current` sees the simulated state. The devices are removed when Play mode exits. They are found by name, so they are reused after a domain reload.

While a key press, a click or a drag runs (from the press until the release has been processed), the state events of the physical (native) keyboards (and their text input, `TextEvent`), or of the physical pointers (`Mouse`, `Pen` and `Touchscreen`), are dropped through `InputSystem.onEvent` (marked as handled), so moving the physical mouse does not move the simulated pointer. uGUI treats all mice and pens as one pointer by default (`UIPointerBehavior.SingleMouseOrPenButMultiTouchAndTrack`), so the physical pointers have to be dropped, not only kept on another device. Devices added by code (e.g. `VirtualMouseInput` of the game) are not dropped. The physical devices are not disabled with `InputSystem.DisableDevice`, because a disabled device would stay disabled after a domain reload; the block is only a counter in memory, so it ends with a domain reload. `move_mouse` does not block the physical devices.

Limitation: a `PlayerInput` that does not switch control schemes automatically (e.g. with `PlayerInputManager` for multiple players) does not receive the input of the virtual devices, because they are not paired with it.

**Optional dependency**: `UNICORTEX_INPUT_SYSTEM` is defined via `versionDefines` in `UniCortex.Editor.asmdef` when `com.unity.inputsystem` is installed. When it is not installed, a fallback adapter throws `NotSupportedException`.

#### POST `/input/key/press`
Presses keys of the keyboard through the Input System while in Play mode, keeps them pressed for a given time, and releases them.

Request body:
```json
{"keys": ["LeftCtrl", "S"], "holdDuration": 0.5}
```

- `keys`: required, at least one. Input System `Key` enum names (e.g. `"Space"`, `"A"`, `"LeftArrow"`, `"Enter"`, `"LeftShift"`). The keys are pressed together, e.g. `["LeftCtrl", "S"]` for Ctrl+S. An invalid name returns `400` and no key is pressed
- `holdDuration`: optional. Seconds to keep the keys pressed before releasing them, e.g. for a movement key (default `0`, at least `0`)

Steps (run in the same way as the mouse click, see below):

1. Press all the keys in one state event, so they are pressed in the same frame
2. Release all the keys in one state event, in the first later frame at least `holdDuration` seconds after the press (the next frame with the default `0`)
3. Wait one more frame (`PlayerLoopRunner.WaitForInputProcessedAsync`). Input queued in a frame is processed in the next frame, before `MonoBehaviour.Update` and the EventSystem, so the request returns after the game has reacted to the release (e.g. `wasReleasedThisFrame`, `Button.onClick`)

There are no endpoints to press or release a key alone, so a key never stays pressed after a request. Holding a key while sending other input (e.g. Shift + click) is not supported.

Pressing keys does not type text into text fields (see `/input/text/type`).

Response: `{"success": true}`

#### POST `/input/text/type`
Types text into the focused text field while in Play mode. Focus the field first, e.g. with `/input/mouse/click`.

Request body:
```json
{"text": "Hello あ"}
```

- `text`: required, not empty. Any characters, including upper and lower case letters, symbols and Japanese. A character outside the BMP (e.g. an emoji) is sent as its two UTF-16 surrogates

Text fields do not read typed characters from key states. uGUI `InputField`, TextMeshPro `TMP_InputField` and UI Toolkit `TextField` read them from IMGUI events with `Event.PopEvent`. So each character is sent in two ways:

1. An IMGUI `KeyDown` event with the character (`keyCode` is `None`), queued to the game with the internal `EditorGUIUtility.QueueGameViewInputEvent` (called through reflection), which the Game View uses to pass the events of the Editor to the game
2. A `TextEvent` to the virtual keyboard (`InputSystem.QueueTextEvent`), for code reading `Keyboard.onTextInput`

The two do not reach the same reader, so a character is not typed twice. Key states (`Keyboard.current`, `InputAction`) are not changed; use `/input/key/press` for them. Editing and submitting keys such as Backspace and Enter are not supported, because `/input/key/press` does not send IMGUI events.

Steps:

1. Send all the characters in one frame, while the physical keyboard is blocked (see above)
2. Wait one more frame (`PlayerLoopRunner.WaitForInputProcessedAsync`), so the request returns after the text field has received the text

Response: `{"success": true}`

#### Mouse (`/input/mouse/*`)
Mouse operations through the Input System while in Play mode. They simulate the `Mouse` device, which uGUI (`InputSystemUIInputModule`) treats as a pointer the same as a touch, so UI of a touch-screen game can be operated too. A game that reads `Touchscreen` directly does not react to them (see #260).

Every endpoint takes the position in one of two ways (`PointerPosition` in the Unity Editor side: `Coordinates` or `Target`):

- `x`, `y`: screen coordinates in pixels. The origin (0, 0) is the bottom-left of the screen. X increases to the right, Y increases upward. The value range depends on the Game View resolution (e.g. for 800x600: x: 0–800, y: 0–600). Same coordinate system as `Mouse.current.position.ReadValue()`. Note: images from `capture_game_view` are at the Game View resolution with a top-left origin and Y increasing downward, so a pixel (px, py) in the image corresponds to x = px, y = imageHeight - py.
- `instanceId`: instanceId of a GameObject, e.g. from `GET /input/ui-pointer-targets`. Its center is used. Currently only uGUI elements (a `RectTransform` under a `Canvas`) are supported, and other GameObjects return `400`; 3D / 2D objects that receive pointer events through `PhysicsRaycaster` / `Physics2DRaycaster` are planned (see #261). Requires the uGUI package (`com.unity.ugui`).
- Exactly one of the coordinates (`x` and `y` together) or `instanceId` must be given. Otherwise `400` is returned.

With a target, the event still goes through the Input System and the EventSystem raycast like a real tap. `onClick.Invoke()` is intentionally not called, so a target covered by other UI does not receive the event.

`button` is optional where it is taken: `"left"` (default), `"right"`, `"middle"`.

Click and drag run as a series of steps, each through `IPlayerLoopDispatcher.RunAsync` via `PlayerLoopRunner` (the use case awaits each step, then runs the next one). Each step runs inside the player loop in a later frame than the previous one; a frame may be skipped between steps, because each step goes back to the main thread through `MainThreadDispatcher`. The request returns after the release has been processed, so the next request sees the result. Times are given in seconds, not frames, because the frame rate depends on the environment. They are measured with unscaled time (`Time.unscaledTimeAsDouble`, through `ITime`, read inside the player loop), so `Time.timeScale` does not affect them. Like a target, click and drag return `400` while the Editor is paused.

There are no endpoints to press or release a button alone, so a button never stays pressed after a request.

##### POST `/input/mouse/click`
Clicks (or taps) at the position.

Request body: `{"x": 100.0, "y": 200.0, "button": "left", "holdDuration": 0.5}` or `{"instanceId": 12345}`

- `holdDuration`: optional. Seconds to keep the button pressed before releasing it, e.g. for a long press (default `0`, at least `0`)

Steps:

1. Press at the position
2. Release in the first later frame at least `holdDuration` seconds after the press (the next frame with the default `0`)
3. Wait one more frame (`PlayerLoopRunner.WaitForInputProcessedAsync`). Input queued in a frame is processed in the next frame, before `MonoBehaviour.Update` and the EventSystem, so the request returns after the game has reacted to the release (e.g. `wasReleasedThisFrame`, `Button.onClick`)

Response: `{"success": true, "x": 100.0, "y": 200.0}` (`x`, `y`: the position the event was sent to)

##### POST `/input/mouse/move`
Moves the mouse to the position without pressing a button, e.g. for hover.

Request body: `{"x": 100.0, "y": 200.0}` or `{"instanceId": 12345}`

Response: same as `click`

##### POST `/input/mouse/drag`
Drags (or swipes) from the start to the end in one request.

Request body:
```json
{"fromX": 100.0, "fromY": 200.0, "toX": 300.0, "toY": 200.0, "button": "left", "duration": 0.2}
```

- `fromX`, `fromY` / `fromInstanceId`: the start, in the same way as `x`, `y` / `instanceId` of the other endpoints. Exactly one of them is required
- `toX`, `toY` / `toInstanceId`: the end, in the same way as the start. Exactly one of them is required
- `duration`: optional. Seconds to move from the start to the end (default `0.2`, at least `0`; with `0`, it moves to the end in one frame)

Steps:

1. Press at the start
2. Move along a straight line toward the end, at most once per frame, by the time since the press, until `duration` seconds have passed (the last move is at the end)
3. Release at the end
4. Wait one more frame (`PlayerLoopRunner.WaitForInputProcessedAsync`). Input queued in a frame is processed in the next frame, before `MonoBehaviour.Update` and the EventSystem, so the request returns after the game has reacted to the release (e.g. `wasReleasedThisFrame`, `Button.onClick`)

Because the movement is spread over frames, components that look at movement over frames (`ScrollRect` inertia, swipe detection, the `EventSystem` drag threshold) behave as with a real drag.

Response: `{"success": true, "fromX": 100.0, "fromY": 200.0, "toX": 300.0, "toY": 200.0}` (the start and the end)

#### GET `/input/ui-pointer-targets`
Lists the uGUI objects in the Game View that can be pressed now, so that an agent can find targets for the mouse endpoints (`POST /input/mouse/*`). Play mode only. Requires the uGUI package (`com.unity.ugui`) and an active `EventSystem`.

**Optional dependency**: `UNICORTEX_UGUI` is defined via `versionDefines` in `UniCortex.Editor.asmdef` when `com.unity.ugui` is installed. When it is not installed, a fallback adapter throws `NotSupportedException`.

An object is listed when all of the following hold:
- It is active in the Hierarchy and under a `Canvas`
- It has an enabled component implementing a pointer event handler interface (`IPointerEnterHandler`, `IPointerExitHandler`, `IPointerDownHandler`, `IPointerUpHandler`, `IPointerClickHandler`, `IInitializePotentialDragHandler`, `IBeginDragHandler`, `IDragHandler`, `IEndDragHandler`, `IDropHandler`, `IScrollHandler`). This covers `Selectable` (`Button`, `Toggle`, `Slider`, ...), `ScrollRect` and custom drag / long-press components. For `EventTrigger`, which implements every interface, it must have a pointer event entry
- It is interactable: `Selectable.IsInteractable()` (including `CanvasGroup`) for a `Selectable`
- The topmost hit of an `EventSystem.RaycastAll` at its center is the object or its child. This excludes objects behind a modal, under a transparent overlay, with a wrong `raycastTarget`, and outside the screen

Results are in Hierarchy order across every loaded scene (including `DontDestroyOnLoad`). Unlike `GET /gameobjects` ("what is in the Hierarchy"), this answers "what in the Game View can be pressed now", and has no query syntax.

The positions and the raycast are computed inside the player loop: `GraphicRaycaster` uses `Screen.width` / `Screen.height`, which return the Game View resolution only while the player loop runs (from `EditorApplication.update` they return the size of another view). Because the player loop does not run while the Editor is paused, this endpoint (and the pointer endpoints with a target) returns `400` while paused.

Response:
```json
{
  "targets": [
    {
      "path": "Canvas/Menu/StartButton",
      "instanceId": 12345,
      "rect": {"x": 860.0, "y": 500.0, "width": 200.0, "height": 80.0}
    }
  ]
}
```

- `path`: Hierarchy path (names from the scene root joined with `/`)
- `rect`: bounding box in Game View coordinates (same as `x` / `y` of the mouse endpoints), computed with `RectTransformUtility.WorldToScreenPoint` and the event camera of the root Canvas's raycaster

### Timeline

Timeline control via the Unity Timeline package (`com.unity.timeline`). Operates on tracks, clips, and bindings through PlayableDirector components. Only available when the Timeline package is installed.


#### POST `/timeline/create`
Creates a TimelineAsset (`.playable` file).

Request body:
```json
{"assetPath": "Assets/Timelines/MyTimeline.playable"}
```

- `assetPath`: required. Destination path of the TimelineAsset

Response:
```json
{"success": true, "assetPath": "Assets/Timelines/MyTimeline.playable"}
```

#### POST `/timeline/track/add`
Adds a track to a TimelineAsset. Undo-supported.

Request body:
```json
{"instanceId": 12345, "trackType": "UnityEngine.Timeline.AnimationTrack", "trackName": "My Track"}
```

- `trackType`: required. Fully qualified type name (e.g. `UnityEngine.Timeline.AnimationTrack`, `UnityEngine.Timeline.AudioTrack`)
- `trackName`: optional. Track name

Response: `{"success": true}`

#### POST `/timeline/track/remove`
Removes a track from a TimelineAsset. Undo-supported.

Request body:
```json
{"instanceId": 12345, "trackIndex": 0}
```

Response: `{"success": true}`

#### POST `/timeline/track/bind`
Sets the track binding on a PlayableDirector. Undo-supported.

Request body:
```json
{"instanceId": 12345, "trackIndex": 0, "targetInstanceId": 67890}
```

Response: `{"success": true}`

#### POST `/timeline/clip/add`
Adds a default clip to a track. The clip kind is chosen automatically based on the track type. Undo-supported.

Request body:
```json
{"instanceId": 12345, "trackIndex": 0, "start": 1.0, "duration": 3.0, "clipName": "My Clip"}
```

- `trackIndex`: required. Index of the track to add the clip to (0-based)
- `start`: optional. Clip start time in seconds. Default: 0
- `duration`: optional. Clip duration in seconds. If 0, uses the track's default
- `clipName`: optional. Display name of the clip

Response: `{"success": true}`

#### POST `/timeline/clip/remove`
Removes a clip from a track. Undo-supported.

Request body:
```json
{"instanceId": 12345, "trackIndex": 0, "clipIndex": 0}
```

Response: `{"success": true}`

#### GET `/timeline/tracks?instanceId=12345`
Returns the tracks and clips of a Timeline. Specify either `instanceId` (a GameObject with a PlayableDirector) or `assetPath` (e.g. `?assetPath=Assets/Timelines/MyTimeline.playable`).

Query parameters:
- `instanceId`: instanceId of the GameObject that has the PlayableDirector. Takes precedence over `assetPath`
- `assetPath`: asset path of the TimelineAsset. Used when `instanceId` is omitted or 0

Response:
```json
{
  "assetPath": "Assets/Timelines/MyTimeline.playable",
  "duration": 3.0,
  "frameRate": 60,
  "tracks": [
    {
      "index": 0,
      "name": "Anim",
      "type": "UnityEngine.Timeline.AnimationTrack",
      "groupName": "",
      "muted": false,
      "locked": false,
      "bindingInstanceId": 12345,
      "bindingName": "Panel",
      "bindingType": "UnityEngine.Animator",
      "clips": [
        {
          "index": 0,
          "displayName": "FadeIn",
          "assetType": "UnityEngine.Timeline.AnimationPlayableAsset",
          "start": 1.0,
          "duration": 2.0,
          "timeScale": 1.0,
          "clipIn": 0.0,
          "easeInDuration": 0.0,
          "easeOutDuration": 0.0,
          "preExtrapolation": "Hold",
          "postExtrapolation": "Hold",
          "animationClipPath": "Assets/Animations/FadeIn.anim"
        }
      ]
    }
  ]
}
```

- `tracks[].index` / `clips[].index`: the `trackIndex` / `clipIndex` used by the other Timeline endpoints. Tracks are the output tracks (tracks inside groups included, group tracks themselves excluded)
- `groupName`: name of the parent group track; empty at the root
- `bindingInstanceId` / `bindingName` / `bindingType`: the bound object. `0` / empty when unbound or when read by `assetPath`
- `animationClipPath`: AnimationClip used by the clip; empty when none
- Serialized properties are not included; read them with `/timeline/track/properties` and `/timeline/clip/properties`

#### GET `/timeline/track/properties?instanceId=12345&trackIndex=0`
Returns the top-level visible serialized properties of a track (`m_Script` excluded), in the same format as `get_component_properties`. The paths and values can be passed to `/timeline/track/property/set`.

Query parameters:
- `instanceId` / `assetPath`: the target timeline, same as `/timeline/tracks`
- `trackIndex`: required

Response:
```json
{
  "typeName": "UnityEngine.Timeline.AnimationTrack",
  "properties": [{"path": "m_TrackOffset", "type": "Enum", "value": "Apply Transform Offsets"}]
}
```

- Hidden properties (e.g. `m_Muted`) are not listed but can still be set

#### GET `/timeline/clip/properties?instanceId=12345&trackIndex=0&clipIndex=0`
Returns the top-level visible serialized properties of the clip's content (its PlayableAsset), in the same format as `/timeline/track/properties`. The paths and values can be passed to `/timeline/clip/property/set`.

Query parameters:
- `instanceId` / `assetPath`: the target timeline, same as `/timeline/tracks`
- `trackIndex`, `clipIndex`: required

Response:
```json
{
  "typeName": "UnityEngine.Timeline.AnimationPlayableAsset",
  "properties": [{"path": "m_Clip", "type": "ObjectReference", "value": "Assets/Animations/FadeIn.anim"}]
}
```

- ExposedReference values are resolved through the PlayableDirector, so they are `null` when read by `assetPath`
- Returns 400 when the clip has no PlayableAsset

#### POST `/timeline/clip/modify`
Changes the timing and settings of a clip. Only the fields present in the body are changed. Undo-supported.

Request body:
```json
{"instanceId": 12345, "trackIndex": 0, "clipIndex": 0, "start": 0.5, "duration": 1.5, "easeInDuration": 0.25, "postExtrapolation": "Loop"}
```

- `start` (>= 0), `duration` (> 0), `timeScale` (> 0), `clipIn` (>= 0), `easeInDuration` / `easeOutDuration` (>= 0): seconds (timeScale is a multiplier)
- `preExtrapolation` / `postExtrapolation`: `None`, `Hold`, `Loop`, `PingPong`, or `Continue` (case-insensitive)
- `displayName`: display name of the clip
- Returns 400 when a value is out of range, or when the clip type does not support the change (`timeScale`, `clipIn`, ease, and extrapolation depend on the clip's `ClipCaps`; e.g. Activation / Control clips have no extrapolation). Ease durations are clamped to the clip duration by Timeline
- Extrapolation modes have internal setters in the Timeline package, so they are set through reflection

Response: `{"success": true}`

#### POST `/timeline/clip/property/set`
Sets a serialized property on the clip's content (its PlayableAsset), e.g. the AnimationClip of an Animation clip (`m_Clip`) or the settings of a custom clip. Timing and settings of the TimelineClip itself (start, duration, ease, extrapolation) are changed with `/timeline/clip/modify` instead. Uses `SerializedObject(asset, director)` so ExposedReference properties are resolved through the PlayableDirector. Values use the same format as `set_component_property`. Undo-supported.

Request body:
```json
{"instanceId": 12345, "trackIndex": 0, "clipIndex": 0, "propertyPath": "m_Clip", "value": "Assets/Animations/FadeIn.anim"}
```

- Assigning `m_Clip` does not change the clip duration; use `/timeline/clip/modify` to adjust it

Response: `{"success": true}`

#### POST `/timeline/track/property/set`
Sets a serialized property on a track (e.g. `m_TrackOffset`, `m_Position`, `m_EulerAngles` of an Animation track, or `m_Muted`). Values use the same format as `set_component_property`. Undo-supported.

Request body:
```json
{"instanceId": 12345, "trackIndex": 0, "propertyPath": "m_Muted", "value": "true"}
```

Response: `{"success": true}`

#### POST `/timeline/play`
Starts Timeline playback on a PlayableDirector.

Request body:
```json
{"instanceId": 12345}
```

- `instanceId`: required. instanceId of the GameObject that has the PlayableDirector

Response: `{"success": true}`

#### POST `/timeline/stop`
Stops Timeline playback on a PlayableDirector and rewinds to the start.

Request body:
```json
{"instanceId": 12345}
```

- `instanceId`: required. instanceId of the GameObject that has the PlayableDirector

Response: `{"success": true}`

#### POST `/timeline/evaluate`
Evaluates a Timeline at the specified time without playing it, so the scene reflects the state at that moment. Useful for inspecting (or capturing) an intermediate state of a Timeline.

Request body:
```json
{"instanceId": 12345, "time": 1.5}
```

- `instanceId`: required. instanceId of the GameObject that has the PlayableDirector
- `time`: required. Time in seconds to evaluate at. Must be a non-negative finite number (400 otherwise)
- Edit Mode (including Prefab Mode): opens the Timeline window (`TimelineEditor.GetOrCreateWindow()`), sets the director to it, and moves the playhead with `TimelinePlaybackControls.SetCurrentTime()`. Animated values are applied via the Timeline preview (AnimationMode), so they are reverted when the preview ends and are not written into the scene
- Play Mode: sets `PlayableDirector.time` and calls `PlayableDirector.Evaluate()`
- Returns 400 if the PlayableDirector has no PlayableAsset assigned

Response: `{"success": true}`

### C# Execution

Runs C# code in the Editor, for what the dedicated endpoints do not cover. The code is compiled on the client side (UniCortex.Core) with Roslyn, so that the Unity package needs no compiler, writes no files and causes no domain reload. A client compiles code in three steps:

1. `GET /csharp/references` lists the assembly files loaded in the Editor.
2. The client compiles the code against them into an assembly in memory. The assembly defines `public static string UniCortexScript.Run()` (in the global namespace, `CSharpScriptEntryPoint`), which runs the code and returns the string it returns.
3. `POST /csharp/execute` sends the assembly, which the Editor loads and runs.

The code runs like any other request: once at a time, on the main thread, in Edit Mode and Play Mode. Code that blocks the main thread cannot be stopped, as with any request: the Editor does not respond until the code returns, and the client waits until the caller cancels the request (see API Endpoints). A loaded assembly cannot be unloaded on Mono, so it stays in memory until the next domain reload. A compilation or domain reload that the code starts (e.g. by writing a script and calling `AssetDatabase.Refresh()`) runs after the response.

#### GET `/csharp/references`

Returns the files of the assemblies loaded in the Editor (`AppDomain.GetAssemblies()`), one per assembly name, without dynamic assemblies and assemblies loaded from bytes (e.g. by earlier `/csharp/execute` requests).

`CSharpScriptOperationsAdapter` keeps the assemblies that it has examined and the files found for them: assemblies are only added to a domain, and each `/csharp/execute` adds one, so a request examines only the assemblies loaded since the last one (reading the name and the location of every assembly again allocated about 440 KB a request). Whether a file exists is therefore checked once, when its assembly is first seen; Core skips files that no longer exist.

Unlike the other endpoints, it is answered on the server's thread, not on the main thread: listing the loaded assemblies calls no Unity API, and a request that waits for the main thread waits for the Editor's next update, which comes only about five times a second while the Editor is in the background in Edit Mode. Every `/csharp/execute` follows this request, so that wait would be paid twice for each code that is run.

Response: `{"assemblyPaths": ["/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents/Managed/UnityEngine/UnityEngine.CoreModule.dll", "..."]}`

#### POST `/csharp/execute`

Loads an assembly with `Assembly.Load(byte[])` and runs its `UniCortexScript.Run()`.

Request body: `{"assembly": "<the assembly, Base64-encoded>"}`

Response:
```json
{
  "result": "Main Camera (10500)",
  "logs": [{"type": "Log", "message": "Found 1 camera"}],
  "exception": "",
  "omittedLogCount": 0
}
```

- The code runs in its own Undo group (`Undo.IncrementCurrentGroup` / `Undo.CollapseUndoOperations`), so that one Undo reverts what it recorded through the Undo API. The group is not named (`Undo.SetCurrentGroupName` would add an Undo step even for code that records nothing, which a later Undo would revert instead of the change before it); Unity names the step after the last operation recorded
- `result`: the string that the code returned. The code returns a string, so that it decides the format and the size of what comes back (e.g. names and `GetInstanceID()` to pass to other endpoints). Empty when the code returned nothing or `null`, or threw
- `logs`: the logs emitted on the main thread while the code ran (`Application.logMessageReceived`), with their type (`Log`, `Warning`, `Error`, `Assert`, `Exception`) and message. At most the last 100 (the default of `/console/logs`): code that logs in a loop can emit tens of thousands of logs, which would all be held in memory, sent, and read by the agent as tokens. The Console still has every log
- `omittedLogCount`: the number of logs emitted before the ones in `logs`, which were left out. `0` when `logs` has them all
- `exception`: the exception that the code threw, with its stack trace (`Exception.ToString()`). The stack trace has no line numbers: Mono reads no debug symbols for an assembly loaded from bytes. Empty when the code returned. It is part of a `200` response, so that the logs emitted before it are returned with it
- Returns 400 if `assembly` is missing, is not Base64 or not an assembly, or has no `public static string UniCortexScript.Run()`

#### Compiling in UniCortex.Core

`CSharpScriptCompiler` compiles the code with Roslyn (`Microsoft.CodeAnalysis.CSharp`) as C# 9, the version of Unity 2022.3, with `unsafe` allowed:

- The code is C# statements, which become the body of `Run()`. It may start with `using` directives, which are placed outside the method, and may `return` a string (`return null;` is added after it). Returning any other type is a compile error (`CS0029`), so the code converts the value itself
- Implicit `using` directives: `System`, `System.Collections.Generic`, `System.Linq`, `UnityEngine`, `UnityEngine.SceneManagement`, `UnityEditor`, `UnityEditor.SceneManagement`, plus the aliases `Object = UnityEngine.Object` and `Random = UnityEngine.Random`, which would otherwise be ambiguous between `System` and `UnityEngine`. An alias that the code declares itself replaces the implicit one
- `#line` directives map compile errors back to the code as it was sent, as `(line,column): error CSxxxx: message`. Errors outside the code (e.g. after an unbalanced brace) have no position
- The assembly gets a new name each time, since the loaded assemblies stay in the Editor
- The references to the assembly files are kept from one compilation to the next (`CSharpScriptReferenceCache`): only the metadata of a file is read, and a file is read again when its size or its last write time has changed (a recompiled script assembly keeps its path). The Editor has about 160 assemblies loaded (60 MB of files); reading them for every compilation took about 80 ms against 3 ms with the references kept, and left their contents in native memory until a finalizer ran, so the memory of the MCP server grew with every `execute_csharp`
- `CSharpUseCase` returns the returned string as it is, followed by the logs (`Logs:` and one `[type] message` line per log) if there are any. When the Editor left earlier logs out, the heading says so (`Logs (the last 100 of 30000; the Console has the earlier ones: get_console_logs, CLI: console logs):`). When the code returned nothing and logged nothing, it returns `The code ran and returned nothing.` It throws with the compile errors, or with the exception and the logs emitted before it

### Extension

List and execute user-defined Extensions. Implementing a class derived from `ExtensionHandler` on the Unity Editor side automatically registers it for discovery.

#### GET `/extensions/list`
Returns the list of registered Extensions. Returns metadata for all Extensions discovered via `TypeCache.GetTypesDerivedFrom<ExtensionHandler>()`.

Response:
```json
{
  "extensions": [
    {
      "name": "spawn_enemy",
      "description": "Spawn an enemy prefab at the specified position.",
      "readOnly": false,
      "inputSchema": "{\"type\":\"object\",\"properties\":{\"prefabPath\":{\"type\":\"string\",\"description\":\"Path to the enemy prefab\"}},\"required\":[\"prefabPath\"]}"
    }
  ]
}
```

- `inputSchema`: JSON Schema string, generated automatically from `ExtensionSchema`. `null` for Extensions without parameters

#### POST `/extensions/execute`
Executes an Extension by name. `ExtensionHandler.Execute()` runs on the main thread, so Unity API calls are safe.

Request body:
```json
{"name": "spawn_enemy", "arguments": "{\"prefabPath\":\"Assets/Prefabs/Enemy.prefab\"}"}
```

- `name`: required. Name of the custom tool to execute
- `arguments`: optional. Tool arguments as a JSON string

Response:
```json
{"result": "Spawned Enemy (instanceId: 12345)"}
```

- Returns 404 if the Extension is not found
- Returns 400 if `name` is not provided

---

## Component 2: MCP Server (dotnet run --project)

### Structure

```
AI Agent ←(MCP/stdio)→ MCP Server ←(HTTP)→ Unity Editor HTTP Server
Terminal ←(CLI)→ CLI Tool ←(HTTP)→ Unity Editor HTTP Server

UniCortex.Core (shared library)
  ├── UniCortex.Mcp (MCP server)
  └── UniCortex.Cli (CLI tool)
```

The MCP server and CLI share their common HTTP communication logic and service layer through the `UniCortex.Core` library.

### UniCortex.Core (Shared Library)

The use case layer and HTTP infrastructure shared between the MCP server and CLI.

- **Use case layer**: `CSharpUseCase`, `EditorUseCase`, `GameObjectUseCase`, `ComponentUseCase`, `SceneUseCase`, `PrefabUseCase`, `TestUseCase`, `ConsoleUseCase`, `AssetUseCase`, `MenuItemUseCase`, `SceneViewUseCase`, `GameViewUseCase`, `ProfilerUseCase`, `InputUseCase`, `TimelineUseCase`, `EditorDialogUseCase`
- **Infrastructure**: `CSharpScriptCompiler` (Roslyn, `Microsoft.CodeAnalysis.CSharp`), `HttpRequestHandler`, `UnityServerConfigHandler`, `UnityServerUrlProvider`, `UnityServerConfigProvider`, `HttpResponseMessageExtensions`, `UnityEditorProcessProvider`, `MacEditorDialogAccessor`, `WindowsEditorDialogAccessor`
- **DI extension**: `ServiceCollectionExtensions.AddUniCortexCore()` registers all use cases and infrastructure in one call

Each use case receives `IHttpClientFactory` and `IUnityServerUrlProvider` via constructor DI and communicates with the Unity Editor HTTP server. `UnityServerConfigHandler` sends every attempt of a request to the address in the file at that moment, signed (a new `X-UniCortex-Nonce`, the `X-UniCortex-Content-SHA256` of the body and their `X-UniCortex-Signature`, see API Endpoints) with the token in the file at that moment, both from one read by `IUnityServerConfigProvider`: `HttpRequestHandler` resends a request until the server answers, and the server has a new token and a new port after each domain reload. A request signed with a token is thus never sent to a port the token was not issued for. Without a usable address or token in the file (the Editor is not running), an attempt keeps its address and goes unsigned. The handler passes on only responses that carry a valid signature for the attempt's nonce: for any other response it throws `HttpRequestException`, so that `HttpRequestHandler` resends the request, except that an unsigned `401` is replaced by a `401` with a message of its own. It replaces the headers rather than adding second values, and resends a `401` once when the file has changed since the attempt read it. Redirects are not followed (`AllowAutoRedirect = false`): following one would change the request's address, method and body in place, so a process that holds the old port while the domain reloads could have the next attempt signed for a request of its choosing; a `3xx` is unsigned and resent like any other. An attempt has no time limit, since the Editor may take long to run a request, but while it waits for an answer the handler reads the file every 250 ms, and ends the attempt with `HttpRequestException` once the file names another address or token, so that a process that holds the old port and never answers cannot keep the request waiting after the new server has started. `UnityServerUrlProvider` accepts only an `http` URL of `127.0.0.1`, where the Editor listens, so that a `config.json` that came with someone else's project cannot send the requests (with the token and the code to run) elsewhere. `localhost` is not accepted either, since it also resolves to `::1`. Return values are `string` (JSON or message) or `byte[]` (captured images). Exceptions propagate to the caller as-is.

### MCP Server (UniCortex.Mcp)

A thin wrapper that is only responsible for MCP tool definitions. Each tool class receives the corresponding Core use case via constructor DI and wraps the result in a `CallToolResult`.

### Technical Stack

- .NET 10 (`net10.0`)
- ModelContextProtocol SDK (1.0.0)
- Microsoft.Extensions.Hosting (10.0.3)
- UniCortex.Core (ProjectReference)
- Transport: stdio
- Launched directly via `dotnet run --project` (no prebuild required)

### Entry Point (Program.cs)

- Builds the MCP server with `Host.CreateApplicationBuilder`
- `.WithStdioServerTransport()` for stdio transport
- `.WithToolsFromAssembly()` for automatic tool discovery
- `builder.Services.AddUniCortexCore()` registers Core services with DI
- The URL and the token are read from `Library/UniCortex/config.json` under the `UNICORTEX_PROJECT_PATH` environment variable, for each request, so a new Editor session's port and token are picked up. Without `UNICORTEX_PROJECT_PATH`, a request fails with an error. The port changes when the Editor restarts, the token every time the server starts, and the server accepts only `127.0.0.1:<port>`, so there is no setting to give them directly
- Logs go to stderr (stdout is reserved for the MCP protocol)

### MCP Tools (107 tools total)

To prevent AI agents from getting confused, each tool maps to a clearly distinct operation and overlap is eliminated.
Each tool is defined as an `[McpServerTool]` method inside a `[McpServerToolType]` class.
The tool receives the corresponding Core service via constructor DI and wraps the result in a `CallToolResult`.
Tool and parameter descriptions are kept short because AI agents read them as tokens.
For the same reason the input schemas are shortened after the SDK has generated them (`ToolSchemaCompactor`, `ToolInputSchema.Compact`): an optional parameter such as `int? depth = null` is generated as `{"type":["integer","null"],"default":null}`, and is listed as `{"type":"integer"}`, which says the same on a parameter that is not required. The tools still accept `null` for it, since the SDK does not check arguments against the schema.
Tool results are compact JSON (not indented).

#### Editor Control (13)

| Tool | API | Description |
|------|-----|-------------|
| `ping_editor` | GET `/editor/ping` | Check connectivity with the Unity Editor |
| `enter_play_mode` | POST `/editor/play` | Enter Play mode |
| `exit_play_mode` | POST `/editor/stop` | Exit Play mode |
| `get_editor_status` | GET `/editor/status` | Get the Editor's current state (Play mode, paused) |
| `pause_editor` | POST `/editor/pause` | Pause the Editor. Combine with `step_editor` for frame-by-frame control |
| `unpause_editor` | POST `/editor/unpause` | Resume the Editor from pause |
| `step_editor` | POST `/editor/step` | Advance one frame while paused. For frame-by-frame game control |
| `reload_domain` | POST `/editor/domain-reload` | Trigger script recompilation (domain reload) |
| `undo` | POST `/editor/undo` | Undo the most recent operation |
| `redo` | POST `/editor/redo` | Redo the most recently undone operation |
| `save` | POST `/editor/save` | Execute File/Save and save the currently active stage (scenes, Prefabs, Timeline, etc.) |
| `get_active_platform` | GET `/editor/platform` | Get the active build target platform |
| `switch_platform` | POST `/editor/platform/switch` | Switch the active build target platform (reimports assets and recompiles scripts) |

#### Editor Dialog (2)

| Tool | API | Description |
|------|-----|-------------|
| `get_editor_dialogs` | — (OS window API) | Get the modal dialogs that the Unity Editor itself shows (not the game's UI) with their title, message, and button labels |
| `click_editor_dialog_button` | — (OS window API) | Click a button of an open Editor dialog by its label |

While a modal dialog (e.g. "Saving failed", a scene reload confirmation) is open, `EditorApplication.update` does not run, so the Editor's HTTP server cannot answer any request. These tools therefore do not use the HTTP server. They read and operate the dialog from the MCP server / CLI process with the OS window APIs:

- The Unity Editor process is found from `process_id` in `Library/EditorInstance.json` under `UNICORTEX_PROJECT_PATH` (written by Unity while the project is open)
- macOS: the Accessibility API (`AXUIElement`). Of the application's `AXWindows` and `AXFocusedWindow`, windows whose `AXModal` is true, and sheets, are reported. The Editor answers the Accessibility API on its main thread, also while a modal dialog runs its own event loop, so when reading `AXWindows` times out (`kAXErrorCannotComplete`, after 2 seconds), the main thread is busy otherwise (e.g. importing assets) and no dialog is reported. The subrole is not used: some windows that do not block the Editor (e.g. the "New Scene" window) have the `AXDialog` subrole, while the dialogs that block it (`EditorUtility.DisplayDialog`, the save panel, `EditorWindow.ShowModal`, the scene reload confirmation) have `AXModal` true. `AXWindows` lists only the windows in the current Space, so `AXFocusedWindow` (a modal dialog is usually the focused window) is also read to find a dialog while the Editor is in another Space. A dialog opened while the Editor is not the active application (e.g. the save panel of an untitled scene) may not become the focused window. So when no dialog is found and the focused window is not in `AXWindows`, the windows of every Space are also read: the AX elements of the process are created from their ids with the private `_AXUIElementCreateWithRemoteToken`, from id 0 until 1000 ids in a row have no element, and the scan stops when the Editor does not answer, or after 3 seconds. While a modal dialog blocks the Editor, its modal loop answers each id within milliseconds, so the scan ends within a second; an Editor that is not blocked answers only about every 100 milliseconds while it is in the background, and the scan would otherwise take about a minute. Where the function is not available, this step is skipped. An NSAlert has no window title, so its first text is reported as `title` and the rest as `message`, which matches `EditorUtility.DisplayDialog(title, message, ...)`. Buttons are pressed with `AXPress`. The contents of the save panel (`NSSavePanel`) are drawn by another process and are bridged into the Editor's AX tree only while the panel is shown, so while the Editor is in another Space or hidden, only its title is read and it lists no buttons. When `click_editor_dialog_button` does not find the button and such a dialog (found outside `AXWindows`, or while the application's `AXHidden` is true) has no buttons, it brings the Editor to the front by setting the application's `AXFrontmost` to true (activating it with `NSRunningApplication` from another process did not work) and raising the dialog with `AXRaise`, which switches the user's Space to the Editor. It then reads the dialogs again every 100 milliseconds for up to 3 seconds, until the button is found or every dialog has buttons. `get_editor_dialogs` does not do this, so that reading the dialogs does not switch the user's Space. When a dialog has no buttons, the error of other requests says so and tells the caller to call `click_editor_dialog_button` with the expected button (e.g. `Cancel`). The process that runs the MCP server / CLI (e.g. the terminal or the AI agent app) needs the Accessibility permission (System Settings > Privacy & Security > Accessibility)
- Windows: visible top-level windows of the standard dialog class (`#32770`) owned by the Editor process. `Static` children are the message and `Button` children are the buttons (`&` mnemonics removed). A button is pressed by posting `WM_COMMAND` (`BN_CLICKED`) to the dialog. A window that does not answer `WM_NULL` within 2 seconds (`SendMessageTimeout`) is excluded: a modal dialog runs its own message loop, while a window of a busy main thread does not answer
- Progress windows (with a `msctls_progress32` child on Windows, or an `AXProgressIndicator` on macOS) are excluded, even when they have a Cancel button (`EditorUtility.DisplayCancelableProgressBar`): they do not wait for a choice, and reporting one would make other tools fail while the Editor is only busy (e.g. compiling). On macOS, the Accessibility API cannot read the Editor's windows while its main thread is busy, so the dialogs are unreadable then
- Linux: not supported (the tools return an error)
- Button labels are matched ignoring case and surrounding spaces
- The MCP tools are not serialized with the other tools by `IAsyncOperationSequencer`, so they run while another tool call waits for the blocked Editor
- Other requests also read the dialogs while they wait for the Editor, and fail with the dialog's contents (see API Endpoints)

Output of `get_editor_dialogs`:

```json
{
  "dialogs": [
    {
      "title": "Saving failed",
      "message": "Check the Console window to get more insight into what needs to be fixed.\n\nAuto Save has been temporarily disabled.",
      "buttons": ["OK"]
    }
  ]
}
```

#### Scene (5)

| Tool | API | Description |
|------|-----|-------------|
| `create_scene` | POST `/scene/create` | Create a new empty scene and save it to an asset path |
| `open_scene` | POST `/scene/open` | Open a scene by path |
| `discard_scene_changes` | POST `/scene/discard` | Discard the unsaved changes of every loaded scene |
| `save_scene_as` | POST `/scene/save-as` | Save the active scene to an asset path without the save panel (e.g. an untitled scene) |
| `get_hierarchy` | GET `/hierarchy` | Get the GameObject hierarchy of every loaded scene (or the Prefab) as a tree per scene, optionally the subtree of a GameObject and down to a depth |

#### GameObject (5)

| Tool | API | Description |
|------|-----|-------------|
| `find_game_objects` | GET `/gameobjects` | Search every loaded scene with the Hierarchy window's query syntax (name, component type, references), optionally under a parent and up to a maximum count |
| `create_gameobject` | POST `/gameobject/create` | Create a GameObject (parent, sibling index, and RectTransform specification supported) |
| `delete_gameobject` | POST `/gameobject/delete` | Delete a GameObject |
| `modify_gameobject` | POST `/gameobject/modify` | Rename, enable/disable, reparent, reorder siblings, change tag/layer |
| `duplicate_game_object` | POST `/gameobject/duplicate` | Duplicate a GameObject like the Editor's Duplicate command (keeps prefab instance links) |

#### Component (4)

| Tool | API | Description |
|------|-----|-------------|
| `add_component` | POST `/component/add` | Add a component to a GameObject |
| `remove_component` | POST `/component/remove` | Remove a component from a GameObject |
| `get_component_properties` | GET `/component/properties` | Get the serialized properties of a component, including the elements of arrays and nested serializable values (`depth` to read less) |
| `set_component_property` | POST `/component/property` | Modify a component property |

Types are specified with `componentType` + `assemblyName` (e.g. `UnityEngine.Rigidbody` + `UnityEngine.PhysicsModule`).

#### ScriptableObject (3)

| Tool | API | Description |
|------|-----|-------------|
| `create_scriptable_object` | POST `/scriptable-object/create` | Create a new `.asset` from `typeName` + `assemblyName` |
| `get_scriptable_object_properties` | GET `/scriptable-object/properties` | Get the top-level property list of an `.asset` file |
| `set_scriptable_object_property` | POST `/scriptable-object/property` | Modify a specific property on an `.asset` file |

#### AudioMixer (13)

| Tool | API | Description |
|------|-----|-------------|
| `create_audio_mixer` | POST `/audio-mixer/create` | Create a `.mixer` asset with a Master group and one snapshot |
| `get_audio_mixer` | GET `/audio-mixer` | Get the groups (with values and effects), snapshots and exposed parameters of a mixer |
| `add_audio_mixer_group` | POST `/audio-mixer/group/add` | Add a child group to a mixer |
| `rename_audio_mixer_group` | POST `/audio-mixer/group/rename` | Rename a group |
| `remove_audio_mixer_group` | POST `/audio-mixer/group/remove` | Remove a group with its child groups |
| `add_audio_mixer_effect` | POST `/audio-mixer/effect/add` | Add an effect (or a Send to another group) to a group |
| `remove_audio_mixer_effect` | POST `/audio-mixer/effect/remove` | Remove an effect from a group |
| `set_audio_mixer_parameter_value` | POST `/audio-mixer/parameter/value` | Set a group's volume or pitch, or an effect parameter, in a snapshot |
| `expose_audio_mixer_parameter` | POST `/audio-mixer/parameter/expose` | Expose a group or effect parameter under a given name |
| `unexpose_audio_mixer_parameter` | POST `/audio-mixer/parameter/unexpose` | Stop exposing a parameter |
| `add_audio_mixer_snapshot` | POST `/audio-mixer/snapshot/add` | Add a snapshot copied from another one |
| `remove_audio_mixer_snapshot` | POST `/audio-mixer/snapshot/remove` | Remove a snapshot |
| `set_audio_source_output` | POST `/audio-source/output/set` | Route an AudioSource to a mixer group |

#### Prefab (5)

| Tool | API | Description |
|------|-----|-------------|
| `create_prefab` | POST `/prefab/create` | Save a GameObject (in a scene or in Prefab Mode) as a Prefab asset, optionally turning it into an instance of the new Prefab |
| `instantiate_prefab` | POST `/prefab/instantiate` | Instantiate a Prefab into the scene |
| `open_prefab` | POST `/prefab/open` | Open a Prefab in Prefab Mode |
| `close_prefab` | POST `/prefab/close` | Close Prefab Mode and return to the main stage |
| `unpack_prefab_instance` | POST `/prefab/unpack` | Unpack a prefab instance into plain GameObjects (nested instances stay linked unless `Completely`) |

#### Asset (1)

| Tool | API | Description |
|------|-----|-------------|
| `refresh_asset_database` | POST `/asset-database/refresh` | Refresh the AssetDatabase |

#### Project Window (1)

| Tool | API | Description |
|------|-----|-------------|
| `select_project_window_asset` | POST `/project-window/select` | Select an asset in the Project window, bring it to the front, and ping it |

#### Console (2)

| Tool | API | Description |
|------|-----|-------------|
| `get_console_logs` | GET `/console/logs` | Get logs from the Unity Console |
| `clear_console_logs` | POST `/console/clear` | Clear the Unity Console logs |

#### Test (1)

| Tool | API | Description |
|------|-----|-------------|
| `run_tests` | POST `/tests/run` + GET `/tests/result` | Start tests via the Test Runner, then poll for and return the results, optionally without the passed ones |

#### Menu Items (1)

| Tool | API | Description |
|------|-----|-------------|
| `execute_menu_item` | POST `/menu-item/execute` | Execute a Unity menu item by path |

#### View (13)

| Tool | API | Description |
|------|-----|-------------|
| `focus_scene_view` | POST `/scene-view/focus` | Switch focus to the Scene View |
| `capture_scene_view` | GET `/scene-view/capture` | Capture the Scene View (Edit Mode and Play Mode, including Prefab Mode) |
| `focus_game_view` | POST `/game-view/focus` | Switch focus to the Game View |
| `capture_game_view` | GET `/game-view/capture` | Capture the Game View or the Simulator view (Play Mode only), optionally drawing the safe area and cutouts and the device frame |
| `get_game_view_size` | GET `/game-view/size` | Get the current Game View size |
| `get_game_view_size_list` | GET `/game-view/size/list` | Get the list of available Game View sizes |
| `set_game_view_size` | POST `/game-view/size` | Set the Game View resolution by index |
| `add_game_view_size` | POST `/game-view/size/add` | Add a fixed resolution to the Game View size list without selecting it |
| `get_play_mode_view_type` | GET `/game-view/view-type` | Get whether the Play Mode window shows the Game view or the Simulator view |
| `set_play_mode_view_type` | POST `/game-view/view-type` | Switch the Play Mode window between the Game view and the Simulator view |
| `get_simulator_device_list` | GET `/game-view/simulator/devices` | Get the devices of the Simulator view with the selected device and rotation |
| `set_simulator_device` | POST `/game-view/simulator/device` | Select the simulated device and/or its rotation |
| `get_screen_safe_area` | GET `/game-view/safe-area` | Get the screen size, safe area and cutouts of the Game view or the Simulator view |

#### Profiler (5)

| Tool | API | Description |
|------|-----|-------------|
| `start_profiler_recording` | POST `/profiler/recording/start` | Start recording with the Profiler through the Profiler window, clearing the frames recorded before |
| `stop_profiler_recording` | POST `/profiler/recording/stop` | Stop recording, optionally saving the recorded frames to a `.data` file |
| `get_profiler_summary` | GET `/profiler/summary` | Summarize one thread of the recorded frames (CPU frame time, GC Alloc, markers with the most self time, counters, recorded call stacks) |
| `get_profiler_settings` | GET `/profiler/settings` | Get what the Profiler records (recording state, target, Deep Profile, Call Stacks, modules) |
| `set_profiler_settings` | POST `/profiler/settings` | Change Deep Profile, Call Stacks and the active modules; changing Deep Profile reloads scripts |

#### Input (6)

| Tool | API | Description |
|------|-----|-------------|
| `press_key` | POST `/input/key/press` | Press keys together, optionally holding them for a given time, and release them (requires com.unity.inputsystem) |
| `type_text` | POST `/input/text/type` | Type text into the focused text field (requires com.unity.inputsystem) |
| `click_mouse` | POST `/input/mouse/click` | Click (or tap) at coordinates or at the center of a UI object given by instanceId, optionally holding the button for a given time (requires com.unity.inputsystem, and com.unity.ugui for a target) |
| `drag_mouse` | POST `/input/mouse/drag` | Drag (or swipe) from a start to an end over a given time in one call |
| `move_mouse` | POST `/input/mouse/move` | Move the mouse without pressing a button, e.g. for hover |
| `get_ui_pointer_targets` | GET `/input/ui-pointer-targets` | List the uGUI objects that can be pressed now, with their rects in Game View coordinates (requires com.unity.ugui) |

#### Timeline (15)

| Tool | API | Description |
|------|-----|-------------|
| `create_timeline` | POST `/timeline/create` | Create a TimelineAsset (requires com.unity.timeline) |
| `get_timeline_tracks` | GET `/timeline/tracks` | Get an overview of the tracks and clips of a Timeline (requires com.unity.timeline) |
| `get_timeline_track_properties` | GET `/timeline/track/properties` | Get the serialized properties of a track (requires com.unity.timeline) |
| `get_timeline_clip_properties` | GET `/timeline/clip/properties` | Get the serialized properties of a clip's PlayableAsset (requires com.unity.timeline) |
| `add_timeline_track` | POST `/timeline/track/add` | Add a track to a TimelineAsset (requires com.unity.timeline) |
| `remove_timeline_track` | POST `/timeline/track/remove` | Remove a track from a TimelineAsset (requires com.unity.timeline) |
| `bind_timeline_track` | POST `/timeline/track/bind` | Set a track binding (requires com.unity.timeline) |
| `add_timeline_clip` | POST `/timeline/clip/add` | Add a clip to a track (requires com.unity.timeline) |
| `remove_timeline_clip` | POST `/timeline/clip/remove` | Remove a clip from a track (requires com.unity.timeline) |
| `modify_timeline_clip` | POST `/timeline/clip/modify` | Change a clip's timing, ease, and extrapolation (requires com.unity.timeline) |
| `set_timeline_clip_property` | POST `/timeline/clip/property/set` | Set a serialized property on a clip's PlayableAsset, e.g. its AnimationClip (requires com.unity.timeline) |
| `set_timeline_track_property` | POST `/timeline/track/property/set` | Set a serialized property on a track (requires com.unity.timeline) |
| `play_timeline` | POST `/timeline/play` | Start Timeline playback (requires com.unity.timeline) |
| `stop_timeline` | POST `/timeline/stop` | Stop Timeline playback (requires com.unity.timeline) |
| `evaluate_timeline` | POST `/timeline/evaluate` | Evaluate a Timeline at the specified time without playing it (requires com.unity.timeline) |

#### C# Execution (1)

| Tool | API | Description |
|------|-----|-------------|
| `execute_csharp` | GET `/csharp/references` + POST `/csharp/execute` | Compile C# statements against the assemblies loaded in the Editor and run them on the main thread; returns the string that the code returned and the logs, or the compile errors or the exception |

`execute_csharp` is annotated `ReadOnly = false` and `Destructive = true`, so that clients can keep auto-approving the read-only tools while asking before each call. Its description tells agents to prefer the dedicated tools for prefab, serialized property and Timeline edits, which go through `SerializedObject` / `Undo` and record prefab overrides and dirty state correctly.

#### Extension (dynamic)

Extensions are discovered dynamically from the Unity Editor's `GET /extensions/list` when the MCP server starts. They are integrated with the existing static tools via `WithListToolsHandler` / `WithCallToolHandler`.

Users implement an `ExtensionHandler`-derived class on the Unity Editor side and define input parameters in C# via `ExtensionSchema`.

#### Design Decisions

**Included because:**
- `remove_component` — Symmetric with `add_component`. Undo-supported, so it's safe to remove
- Separation of `find_game_objects` and `get_component_properties` — The former returns GameObject summaries (type list only); the latter returns details for a specific component. This avoids returning a flood of properties at once
- `execute_menu_item` — A general escape hatch for edge cases that dedicated tools don't cover
- `execute_csharp` — Covers the operations that have no dedicated tool (materials, lighting, build settings, …). Without it, an agent writes a temporary Editor script, waits for the domain reload, runs it and deletes it. It is always available, with no setting to turn it on: an agent can already run any code by writing an Editor script or a shell command, so a switch would only add setup work (the official Unity CLI's `eval` cannot be disabled either, for the same reason). What it does add is a way for other parties to run code through the HTTP server, which the server blocks: requests from web pages, DNS rebinding and requests without a valid signature made with the session's token (e.g. from other OS accounts) are rejected (see API Endpoints)
- `capture_game_view` / `capture_scene_view` — Required for multimodal AI agents to inspect state visually. Split by view so that the captured view is explicit: the Game View only in Play Mode, and the Scene View (including Prefab Mode) in any mode
- `focus_scene_view` / `focus_game_view` — Switch the view the user sees in the Editor
- `get_profiler_summary` — Returns a summary of the recorded frames instead of the frame data, which is too large to return. For details, `stop_profiler_recording` saves the frames to a `.data` file that a person can open in the Profiler window. One tool summarizes markers, counters and call stacks, so that agents read what Deep Profile, Profiler Modules and Call Stacks recorded without the Profiler window
- `get_profiler_settings` / `set_profiler_settings` — Kept apart from `start_profiler_recording`, so that settings can be read, changed and put back without recording again. Changing Deep Profile reloads scripts, which would be unexpected as a side effect of starting to record
- Dedicated ScriptableObject tools — Edits `.asset` files with the same `SerializedProperty`-based vocabulary as components, providing a consistent API for agents. Editing files directly on the filesystem easily breaks format and loses Undo / Inspector reflection

**Excluded:**
- `get_editor_status` — Not needed as an MCP tool. Exists as a REST API (`GET /editor/status`) for internal polling
- Dedicated Material / shader tools — Shader files can be edited directly through the filesystem by agents
- `find_assets` — Agents can search the filesystem directly
- Dedicated Transform tools — Covered generically by `set_component_property`

---

## MCP Server Setup

Just place a `.mcp.json` file at the root of your Unity project to use it. No prior build or tool installation is required.

```json
{
  "mcpServers": {
    "Unity": {
      "type": "stdio",
      "command": "/bin/bash",
      "args": ["-c", "dotnet run --project /path/to/your/unity/project/Library/PackageCache/com.veyron-sakai.uni-cortex@*/Tools~/UniCortex.Mcp/"],
      "env": {
        "UNICORTEX_PROJECT_PATH": "/path/to/your/unity/project"
      }
    }
  }
}
```

Replace `/path/to/your/unity/project` with the absolute path to your Unity project. The same path must be set both for the `--project` argument and for `UNICORTEX_PROJECT_PATH` (MCP clients don't support environment-variable expansion inside `args`). The `@*` glob pattern matches both version numbers (`@0.1.0`) and Git commit hashes (`@7bec663133`) automatically.

On first run, `dotnet run` builds automatically and launches the MCP server.

The MCP server reads the URL and the token from `Library/UniCortex/config.json` under `UNICORTEX_PROJECT_PATH`; without it, every tool fails with an error.

---

## Component 3: CLI Tool (UniCortex.Cli)

A CLI tool for operating the Unity Editor from a terminal. Uses Core services directly.

### Technical Stack

- .NET 10 (`net10.0`)
- ConsoleAppFramework (5.6.0)
- UniCortex.Core (ProjectReference)
- Launched directly via `dotnet run --project` (no prebuild required)
- Warnings go to stderr (stdout is for the command's output)

### Command Structure

```
editor ping|play|stop|status|pause|unpause|step|undo|redo|reload-domain
editor platform get|switch
editor dialog list|click
scene create|open|discard|save-as|hierarchy
game-object find|create|delete|modify
component add|remove
component property list|set
prefab create|instantiate|open|close|unpack
scriptable-object create
scriptable-object property list|set
audio-mixer create|get
audio-mixer group add|rename|remove
audio-mixer effect add|remove
audio-mixer parameter set|expose|unexpose
audio-mixer snapshot add|remove
audio-source set-output
test run
console logs|clear
asset refresh
project-window select
menu execute
scene-view focus|capture
game-view focus|capture|safe-area
game-view size get|list|set|add
game-view scale get|set
game-view view-type get|set
game-view simulator device list|set
profiler start|stop|summary
profiler settings get|set
input key press
input text type
input mouse click|drag|move
input ui-pointer targets
timeline create|play|stop
timeline track list|add|remove|bind
timeline track property list|set
timeline clip add|remove|modify
timeline clip property list|set
csharp execute
extension list|execute
```

### Parameter Conventions

- Required parameters without a default value are annotated with `[Argument]` and treated as positional arguments
- Optional parameters with a default value are not annotated with `[Argument]` (they become named options in `--option-name` form)

### Entry Point (Program.cs)

- Builds the CLI app with `ConsoleApp.Create()`
- Calls `AddUniCortexCore()` inside `.ConfigureServices()` to register DI
- Registers command groups with `app.Add<XxxCommands>("prefix")`
- Each command class receives the corresponding Core service via constructor DI

### Usage Examples

```bash
export UNICORTEX_PROJECT_PATH=/path/to/your/unity/project

dotnet run --project /path/to/UniCortex/Tools~/UniCortex.Cli/ -- editor ping
dotnet run --project /path/to/UniCortex/Tools~/UniCortex.Cli/ -- scene hierarchy
dotnet run --project /path/to/UniCortex/Tools~/UniCortex.Cli/ -- game-object find "t:Camera" --max-results 10
dotnet run --project /path/to/UniCortex/Tools~/UniCortex.Cli/ -- scene-view capture ./sceneview.png
```

---

## UPM Package (package.json)

```json
{
  "name": "com.veyron-sakai.uni-cortex",
  "displayName": "UniCortex",
  "version": "0.1.0",
  "description": "Control Unity Editor via REST API and MCP.",
  "author": {
    "name": "veyron-sakai",
    "url": "https://github.com/veyron-sakai"
  }
}
```

### Assembly Definition (UniCortex.Editor.asmdef)

```json
{
  "name": "UniCortex.Editor",
  "rootNamespace": "UniCortex.Editor",
  "includePlatforms": ["Editor"]
}
```

---

## Test Conventions

### UseCase Unit Tests

When creating or modifying a UseCase class, always create a corresponding unit test under `Tests/Editor/UseCases/<Feature>/`.

- Test class name: `<UseCase name>Test` (e.g. `PlayUseCaseTest`)
- namespace: `UniCortex.Editor.Tests.UseCases`
- Stub the dispatcher with `FakeMainThreadDispatcher` and verify invocation counts via `CallCount`
- Inject spies (`Tests/Editor/TestDoubles/`) for Unity-API-dependent interfaces (`IEditorApplication`, `ICompilationPipeline`, etc.) to verify state and calls
- Run async methods synchronously with `.GetAwaiter().GetResult()` (for compatibility with Unity Test Framework 1.1.x)

---

## Usage Examples

To use it through MCP, add the configuration to your AI agent's (e.g. Claude Code) MCP settings.
