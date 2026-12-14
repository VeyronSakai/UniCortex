using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Handlers.AnimationClip;
using UniCortex.Editor.Handlers.AudioMixer;
using UniCortex.Editor.Handlers.Asset;
using UniCortex.Editor.Handlers.Component;
using UniCortex.Editor.Handlers.Console;
using UniCortex.Editor.Handlers.CSharp;
using UniCortex.Editor.Handlers.Extension;
using UniCortex.Editor.Handlers.Editor;
using UniCortex.Editor.Handlers.GameObject;
using UniCortex.Editor.Handlers.Prefab;
using UniCortex.Editor.Handlers.Scene;
using UniCortex.Editor.Handlers.ScriptableObject;
using UniCortex.Editor.Handlers.Tests;
using UniCortex.Editor.Handlers.MenuItem;
using UniCortex.Editor.Handlers.Input;
using UniCortex.Editor.Handlers.SceneView;
using UniCortex.Editor.Handlers.GameView;
using UniCortex.Editor.Handlers.ProjectWindow;
using UniCortex.Editor.Handlers.MovieRecorder;
using UniCortex.Editor.Handlers.Profiler;
using UniCortex.Editor.Handlers.Timeline;
using UniCortex.Editor.Infrastructures;
using UniCortex.Editor.UseCases;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace UniCortex.Editor
{
    [InitializeOnLoad]
    internal static class EntryPoint
    {
        // How many free ports the server tries before it gives up: another process can take a port between
        // FindFreePort() and the start of the server.
        private const int MaxStartAttempts = 3;

        private const string TestResultJsonKey = "UniCortex.TestResultJson";
        private const string TestPendingResultsJsonKey = "UniCortex.TestPendingResultsJson";
        private const string DomainReloadKeyPrefix = "UniCortex.DomainReload";

        static EntryPoint()
        {
            // AssetImportWorkerProcess runs in a separate process, so it would start a server of its own and
            // overwrite Library/UniCortex/config.json, causing the MCP server to connect to a port that doesn't
            // belong to the main Editor.
            if (AssetDatabase.IsAssetImportWorkerProcess())
            {
                return;
            }

            var dispatcher = new MainThreadDispatcher();
            var playerLoopDispatcher = new PlayerLoopDispatcher(new EditorApplicationAdapter(),
                new PlayerLoopAdapter());
            var compilationPipeline = new CompilationPipelineAdapter();
            var domainReloadTimer = new DomainReloadTimer(DomainReloadKeyPrefix, () => System.DateTime.UtcNow);

            var server = StartServer(dispatcher, playerLoopDispatcher, compilationPipeline, domainReloadTimer);

            // The timer comes first, so that requests answered in the first update of this domain see this reload.
            EditorApplication.update += domainReloadTimer.OnUpdate;
            EditorApplication.update += dispatcher.OnUpdate;
            EditorApplication.playModeStateChanged += playerLoopDispatcher.OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += () => Shutdown(compilationPipeline, server);
            AssemblyReloadEvents.beforeAssemblyReload += domainReloadTimer.OnBeforeAssemblyReload;
            EditorApplication.quitting += OnQuit;
        }

        private static HttpListenerServer StartServer(IMainThreadDispatcher dispatcher,
            IPlayerLoopDispatcher playerLoopDispatcher, ICompilationPipeline compilationPipeline,
            IDomainReloadDurations domainReloadDurations)
        {
            var router = new RequestRouter();

            RegisterHandlers(router, dispatcher, playerLoopDispatcher, compilationPipeline, domainReloadDurations);

            // A new free port every time the server starts, which includes every domain reload, rather than the port
            // of the previous domain: clients read the address again for every attempt of a request, so they follow
            // it, and a process that took the previous port while the domain reloaded cannot keep the server down.
            HttpListenerServer server = null;
            for (var attempt = 0; attempt < MaxStartAttempts; attempt++)
            {
                if (TryStartServer(router, FindFreePort(), out server))
                {
                    return server;
                }
            }

            return server;
        }

        /// <summary>
        /// Starts a server on the port, and returns false when it could not; the server returned then is not
        /// running, so that stopping it is a no-op.
        /// </summary>
        private static bool TryStartServer(IRequestRouter router, int port, out HttpListenerServer server)
        {
            // A new token for every attempt to start the server. The port is free while the domain reloads, so a
            // process of another OS account can listen on it and receive requests that clients resend, signed with
            // the previous token; the new server does not accept that token. Likewise requests signed with the token
            // written for a port that turns out to be taken may have been sent there, so the server on the next port
            // must not accept it. Clients read the address and the token again for every attempt.
            var token = CreateToken();
            server = new HttpListenerServer(new RequestAccessGuard(router, token), port);
            try
            {
                // Written before the server starts, so that the server never answers while the file still holds the
                // previous token; a client that reads the new token early only finds the port closed, and resends.
                ServerConfigFile.Write(ServerConfigFile.DefaultPath, port, token);
                server.Start();
                return true;
            }
            catch (System.Exception ex)
            {
                // A server that did not start must not leave its token in the file, for clients to send to
                // whatever else holds the port.
                ServerConfigFile.Delete(ServerConfigFile.DefaultPath);
                Debug.LogError($"[UniCortex] Failed to start server on port {port}: {ex.Message}");
                return false;
            }
        }

        private static void RegisterHandlers(RequestRouter router, IMainThreadDispatcher dispatcher,
            IPlayerLoopDispatcher playerLoopDispatcher, ICompilationPipeline compilationPipeline,
            IDomainReloadDurations domainReloadDurations)
        {
            var testResultStore = new TestResultStore(TestResultJsonKey, TestPendingResultsJsonKey);
            RegisterTestCallbacks(testResultStore);

            var editorApplication = new EditorApplicationAdapter();

            var pingUseCase = new PingUseCase(dispatcher);
            var pingHandler = new PingHandler(pingUseCase);

            var sceneManagerAdapter = new EditorSceneManagerAdapter();

            var playUseCase = new PlayUseCase(dispatcher, editorApplication);
            var playHandler = new PlayHandler(playUseCase);

            var stopUseCase = new StopUseCase(dispatcher, editorApplication);
            var stopHandler = new StopHandler(stopUseCase);

            var requestDomainReloadUseCase = new RequestDomainReloadUseCase(dispatcher, compilationPipeline,
                editorApplication);
            var requestDomainReloadHandler = new DomainReloadHandler(requestDomainReloadUseCase);

            var buildTargetOps = new BuildTargetOperationsAdapter();

            var getActivePlatformUseCase = new GetActivePlatformUseCase(dispatcher, buildTargetOps);
            var getActivePlatformHandler = new GetActivePlatformHandler(getActivePlatformUseCase);

            var switchPlatformUseCase = new SwitchPlatformUseCase(dispatcher, buildTargetOps, editorApplication);
            var switchPlatformHandler = new SwitchPlatformHandler(switchPlatformUseCase);

            var getEditorStatusUseCase = new GetEditorStatusUseCase(dispatcher, editorApplication,
                domainReloadDurations);
            var editorStatusHandler = new EditorStatusHandler(getEditorStatusUseCase);

            var pauseUseCase = new PauseUseCase(dispatcher, editorApplication);
            var pauseHandler = new PauseHandler(pauseUseCase);

            var unpauseUseCase = new UnpauseUseCase(dispatcher, editorApplication);
            var unpauseHandler = new UnpauseHandler(unpauseUseCase);

            var stepUseCase = new StepUseCase(dispatcher, editorApplication);
            var stepHandler = new StepHandler(stepUseCase);

            var undoAdapter = new UndoAdapter();

            var undoUseCase = new UndoUseCase(dispatcher, undoAdapter);
            var undoHandler = new UndoHandler(undoUseCase);

            var redoUseCase = new RedoUseCase(dispatcher, undoAdapter);
            var redoHandler = new RedoHandler(redoUseCase);

            var testRunnerAdapter = new TestRunnerAdapter(dispatcher, testResultStore);
            var runTestsUseCase = new RunTestsUseCase(testRunnerAdapter, dispatcher, editorApplication,
                sceneManagerAdapter);
            var runTestsHandler = new RunTestsHandler(runTestsUseCase);
            var testResultHandler = new TestResultHandler(dispatcher, testResultStore);

            var consoleLogCollector = new ConsoleLogCollector();

            var getConsoleLogsUseCase = new GetConsoleLogsUseCase(dispatcher, consoleLogCollector);
            var consoleLogsHandler = new ConsoleLogsHandler(getConsoleLogsUseCase);

            var clearConsoleLogsUseCase = new ClearConsoleLogsUseCase(dispatcher, consoleLogCollector);
            var consoleClearHandler = new ConsoleClearHandler(clearConsoleLogsUseCase);

            var createSceneUseCase = new CreateSceneUseCase(dispatcher, sceneManagerAdapter, editorApplication);
            var createSceneHandler = new CreateSceneHandler(createSceneUseCase);

            var openSceneUseCase = new OpenSceneUseCase(dispatcher, sceneManagerAdapter, editorApplication);
            var openSceneHandler = new OpenSceneHandler(openSceneUseCase);

            var discardSceneChangesUseCase =
                new DiscardSceneChangesUseCase(dispatcher, sceneManagerAdapter, editorApplication);
            var discardSceneChangesHandler = new DiscardSceneChangesHandler(discardSceneChangesUseCase);

            var saveSceneAsUseCase = new SaveSceneAsUseCase(dispatcher, sceneManagerAdapter, editorApplication);
            var saveSceneAsHandler = new SaveSceneAsHandler(saveSceneAsUseCase);

            var saveUseCase = new SaveUseCase(dispatcher, editorApplication);
            var saveHandler = new Handlers.Editor.SaveHandler(saveUseCase);

            var getHierarchyUseCase = new GetHierarchyUseCase(dispatcher, sceneManagerAdapter);
            var hierarchyHandler = new HierarchyHandler(getHierarchyUseCase);

            var gameObjectOps = new GameObjectOperationsAdapter();

            var getGameObjectsUseCase = new GetGameObjectsUseCase(dispatcher, gameObjectOps);
            var getGameObjectsHandler = new GetGameObjectsHandler(getGameObjectsUseCase);

            var createGameObjectUseCase = new CreateGameObjectUseCase(dispatcher, gameObjectOps);
            var createGameObjectHandler = new CreateGameObjectHandler(createGameObjectUseCase);

            var deleteGameObjectUseCase = new DeleteGameObjectUseCase(dispatcher, gameObjectOps);
            var deleteGameObjectHandler = new DeleteGameObjectHandler(deleteGameObjectUseCase);

            var modifyGameObjectUseCase = new ModifyGameObjectUseCase(dispatcher, gameObjectOps);
            var modifyGameObjectHandler = new ModifyGameObjectHandler(modifyGameObjectUseCase);

            var duplicateGameObjectUseCase = new DuplicateGameObjectUseCase(dispatcher, gameObjectOps);
            var duplicateGameObjectHandler = new DuplicateGameObjectHandler(duplicateGameObjectUseCase);

            var componentOps = new ComponentOperationsAdapter();

            var addComponentUseCase = new AddComponentUseCase(dispatcher, componentOps);
            var addComponentHandler = new AddComponentHandler(addComponentUseCase);

            var removeComponentUseCase = new RemoveComponentUseCase(dispatcher, componentOps);
            var removeComponentHandler = new RemoveComponentHandler(removeComponentUseCase);

            var getComponentPropertiesUseCase = new GetComponentPropertiesUseCase(dispatcher, componentOps);
            var componentPropertiesHandler = new ComponentPropertiesHandler(getComponentPropertiesUseCase);

            var setComponentPropertyUseCase = new SetComponentPropertyUseCase(dispatcher, componentOps);
            var setComponentPropertyHandler = new SetComponentPropertyHandler(setComponentPropertyUseCase);

            var prefabOps = new PrefabOperationsAdapter();

            var createPrefabUseCase = new CreatePrefabUseCase(dispatcher, prefabOps);
            var createPrefabHandler = new CreatePrefabHandler(createPrefabUseCase);

            var instantiatePrefabUseCase = new InstantiatePrefabUseCase(dispatcher, prefabOps);
            var instantiatePrefabHandler = new InstantiatePrefabHandler(instantiatePrefabUseCase);

            var openPrefabUseCase = new OpenPrefabUseCase(dispatcher, prefabOps, sceneManagerAdapter);
            var openPrefabHandler = new OpenPrefabHandler(openPrefabUseCase);

            var closePrefabUseCase = new ClosePrefabUseCase(dispatcher, prefabOps, sceneManagerAdapter);
            var closePrefabHandler = new ClosePrefabHandler(closePrefabUseCase);

            var unpackPrefabInstanceUseCase = new UnpackPrefabInstanceUseCase(dispatcher, prefabOps);
            var unpackPrefabInstanceHandler = new UnpackPrefabInstanceHandler(unpackPrefabInstanceUseCase);

            var scriptableObjectOps = new ScriptableObjectOperationsAdapter();

            var createScriptableObjectUseCase = new CreateScriptableObjectUseCase(dispatcher, scriptableObjectOps);
            var createScriptableObjectHandler = new CreateScriptableObjectHandler(createScriptableObjectUseCase);

            var getScriptableObjectPropertiesUseCase =
                new GetScriptableObjectPropertiesUseCase(dispatcher, scriptableObjectOps);
            var scriptableObjectPropertiesHandler =
                new ScriptableObjectPropertiesHandler(getScriptableObjectPropertiesUseCase);

            var setScriptableObjectPropertyUseCase =
                new SetScriptableObjectPropertyUseCase(dispatcher, scriptableObjectOps);
            var setScriptableObjectPropertyHandler =
                new SetScriptableObjectPropertyHandler(setScriptableObjectPropertyUseCase);

            var animationClipOps = new AnimationClipOperationsAdapter();

            var createAnimationClipUseCase = new CreateAnimationClipUseCase(dispatcher, animationClipOps);
            var createAnimationClipHandler = new CreateAnimationClipHandler(createAnimationClipUseCase);

            var getAnimationCurvesUseCase = new GetAnimationCurvesUseCase(dispatcher, animationClipOps);
            var animationCurvesHandler = new AnimationCurvesHandler(getAnimationCurvesUseCase);

            var setAnimationCurveUseCase = new SetAnimationCurveUseCase(dispatcher, animationClipOps);
            var setAnimationCurveHandler = new SetAnimationCurveHandler(setAnimationCurveUseCase);

            var removeAnimationCurveUseCase = new RemoveAnimationCurveUseCase(dispatcher, animationClipOps);
            var removeAnimationCurveHandler = new RemoveAnimationCurveHandler(removeAnimationCurveUseCase);

            var audioMixerOps = new AudioMixerOperationsAdapter();

            var createAudioMixerHandler =
                new CreateAudioMixerHandler(new CreateAudioMixerUseCase(dispatcher, audioMixerOps));
            var audioMixerHandler = new AudioMixerHandler(new GetAudioMixerUseCase(dispatcher, audioMixerOps));
            var addAudioMixerGroupHandler =
                new AddAudioMixerGroupHandler(new AddAudioMixerGroupUseCase(dispatcher, audioMixerOps));
            var renameAudioMixerGroupHandler =
                new RenameAudioMixerGroupHandler(new RenameAudioMixerGroupUseCase(dispatcher, audioMixerOps));
            var removeAudioMixerGroupHandler =
                new RemoveAudioMixerGroupHandler(new RemoveAudioMixerGroupUseCase(dispatcher, audioMixerOps));
            var addAudioMixerEffectHandler =
                new AddAudioMixerEffectHandler(new AddAudioMixerEffectUseCase(dispatcher, audioMixerOps));
            var removeAudioMixerEffectHandler =
                new RemoveAudioMixerEffectHandler(new RemoveAudioMixerEffectUseCase(dispatcher, audioMixerOps));
            var setAudioMixerParameterValueHandler = new SetAudioMixerParameterValueHandler(
                new SetAudioMixerParameterValueUseCase(dispatcher, audioMixerOps));
            var exposeAudioMixerParameterHandler =
                new ExposeAudioMixerParameterHandler(new ExposeAudioMixerParameterUseCase(dispatcher, audioMixerOps));
            var unexposeAudioMixerParameterHandler = new UnexposeAudioMixerParameterHandler(
                new UnexposeAudioMixerParameterUseCase(dispatcher, audioMixerOps));
            var addAudioMixerSnapshotHandler =
                new AddAudioMixerSnapshotHandler(new AddAudioMixerSnapshotUseCase(dispatcher, audioMixerOps));
            var removeAudioMixerSnapshotHandler =
                new RemoveAudioMixerSnapshotHandler(new RemoveAudioMixerSnapshotUseCase(dispatcher, audioMixerOps));
            var setAudioSourceOutputHandler =
                new SetAudioSourceOutputHandler(new SetAudioSourceOutputUseCase(dispatcher, audioMixerOps));

            var assetDbOps = new AssetDatabaseOperationsAdapter();
            var projectWindowOps = new ProjectWindowOperationsAdapter();

            var refreshAssetDatabaseUseCase = new RefreshAssetDatabaseUseCase(dispatcher, assetDbOps);
            var assetRefreshHandler = new AssetDatabaseRefreshHandler(refreshAssetDatabaseUseCase);

            var selectProjectWindowAssetUseCase = new SelectProjectWindowAssetUseCase(dispatcher, projectWindowOps);
            var selectProjectWindowAssetHandler =
                new SelectProjectWindowAssetHandler(selectProjectWindowAssetUseCase);


            var menuItemOps = new MenuItemOperationsAdapter();
            var captureOps = new CaptureOperationsAdapter();

            var executeMenuItemUseCase = new ExecuteMenuItemUseCase(dispatcher, menuItemOps);
            var executeMenuItemHandler = new ExecuteMenuItemHandler(executeMenuItemUseCase);

            var editorWindowOps = new EditorWindowOperationsAdapter();
            var playModeViewOps = new PlayModeViewOperationsAdapter();

            var captureGameViewUseCase = new CaptureGameViewUseCase(dispatcher, editorApplication, editorWindowOps,
                captureOps, playModeViewOps);
            var captureGameViewHandler = new CaptureGameViewHandler(captureGameViewUseCase);

            var captureSceneViewUseCase = new CaptureSceneViewUseCase(dispatcher, editorWindowOps, captureOps);
            var captureSceneViewHandler = new CaptureSceneViewHandler(captureSceneViewUseCase);

            var focusSceneViewUseCase = new FocusSceneViewUseCase(dispatcher, editorWindowOps);
            var focusSceneViewHandler = new FocusSceneViewHandler(focusSceneViewUseCase);

            var focusGameViewUseCase = new FocusGameViewUseCase(dispatcher, editorWindowOps);
            var focusGameViewHandler = new FocusGameViewHandler(focusGameViewUseCase);

            var getGameViewSizeUseCase = new GetGameViewSizeUseCase(dispatcher, editorWindowOps);
            var getGameViewSizeHandler = new GetGameViewSizeHandler(getGameViewSizeUseCase);

            var getGameViewSizeListUseCase = new GetGameViewSizeListUseCase(dispatcher, editorWindowOps);
            var getGameViewSizeListHandler = new GetGameViewSizeListHandler(getGameViewSizeListUseCase);

            var setGameViewSizeUseCase = new SetGameViewSizeUseCase(dispatcher, editorWindowOps);
            var setGameViewSizeHandler = new SetGameViewSizeHandler(setGameViewSizeUseCase);

            var addGameViewSizeUseCase = new AddGameViewSizeUseCase(dispatcher, editorWindowOps);
            var addGameViewSizeHandler = new AddGameViewSizeHandler(addGameViewSizeUseCase);

            var getGameViewScaleUseCase = new GetGameViewScaleUseCase(dispatcher, editorWindowOps);
            var getGameViewScaleHandler = new GetGameViewScaleHandler(getGameViewScaleUseCase);

            var setGameViewScaleUseCase = new SetGameViewScaleUseCase(dispatcher, editorWindowOps);
            var setGameViewScaleHandler = new SetGameViewScaleHandler(setGameViewScaleUseCase);

            var getPlayModeViewTypeUseCase = new GetPlayModeViewTypeUseCase(dispatcher, playModeViewOps);
            var getPlayModeViewTypeHandler = new GetPlayModeViewTypeHandler(getPlayModeViewTypeUseCase);

            var setPlayModeViewTypeUseCase = new SetPlayModeViewTypeUseCase(dispatcher, playModeViewOps);
            var setPlayModeViewTypeHandler = new SetPlayModeViewTypeHandler(setPlayModeViewTypeUseCase);

            var getSimulatorDeviceListUseCase = new GetSimulatorDeviceListUseCase(dispatcher, playModeViewOps);
            var getSimulatorDeviceListHandler = new GetSimulatorDeviceListHandler(getSimulatorDeviceListUseCase);

            var setSimulatorDeviceUseCase = new SetSimulatorDeviceUseCase(dispatcher, playModeViewOps);
            var setSimulatorDeviceHandler = new SetSimulatorDeviceHandler(setSimulatorDeviceUseCase);

            var getScreenSafeAreaUseCase = new GetScreenSafeAreaUseCase(dispatcher, playModeViewOps);
            var getScreenSafeAreaHandler = new GetScreenSafeAreaHandler(getScreenSafeAreaUseCase);

#if UNICORTEX_RECORDER
            var allRecorderOps = new AllRecorderOperationsAdapter();
            var movieRecordingOps = new MovieRecordingOperationsAdapter();
            EditorApplication.playModeStateChanged += movieRecordingOps.OnPlayModeStateChanged;
#else
            var allRecorderOps = new AllRecorderNotSupportedAdapter();
            var movieRecordingOps = new MovieRecordingNotSupportedAdapter();
#endif

            var addMovieRecorderUseCase = new AddMovieRecorderUseCase(dispatcher, movieRecordingOps);
            var addMovieRecorderHandler = new AddMovieRecorderHandler(addMovieRecorderUseCase);

            var getRecorderListUseCase = new GetRecorderListUseCase(dispatcher, allRecorderOps);
            var getRecorderListHandler = new GetRecorderListHandler(getRecorderListUseCase);

            var removeMovieRecorderUseCase = new RemoveMovieRecorderUseCase(dispatcher, movieRecordingOps);
            var removeMovieRecorderHandler = new RemoveMovieRecorderHandler(removeMovieRecorderUseCase);

            var startMovieRecordingUseCase = new StartMovieRecordingUseCase(dispatcher, movieRecordingOps);
            var startMovieRecorderHandler = new StartMovieRecorderHandler(startMovieRecordingUseCase);

            var stopMovieRecordingUseCase = new StopMovieRecordingUseCase(dispatcher, movieRecordingOps);
            var stopMovieRecorderHandler = new StopMovieRecorderHandler(stopMovieRecordingUseCase);

            var profilerOps = new ProfilerOperationsAdapter();

            var startProfilerRecordingUseCase = new StartProfilerRecordingUseCase(dispatcher, profilerOps);
            var startProfilerRecordingHandler = new StartProfilerRecordingHandler(startProfilerRecordingUseCase);

            var stopProfilerRecordingUseCase = new StopProfilerRecordingUseCase(dispatcher, profilerOps);
            var stopProfilerRecordingHandler = new StopProfilerRecordingHandler(stopProfilerRecordingUseCase);

            var getProfilerSummaryUseCase = new GetProfilerSummaryUseCase(dispatcher, profilerOps);
            var getProfilerSummaryHandler = new GetProfilerSummaryHandler(getProfilerSummaryUseCase);

            var getProfilerSettingsUseCase = new GetProfilerSettingsUseCase(dispatcher, profilerOps);
            var getProfilerSettingsHandler = new GetProfilerSettingsHandler(getProfilerSettingsUseCase);

            var setProfilerSettingsUseCase = new SetProfilerSettingsUseCase(dispatcher, profilerOps,
                compilationPipeline);
            var setProfilerSettingsHandler = new SetProfilerSettingsHandler(setProfilerSettingsUseCase);

#if UNICORTEX_INPUT_SYSTEM
            var inputSimOps = new InputOperationsAdapter();
            EditorApplication.playModeStateChanged += inputSimOps.OnPlayModeStateChanged;
#else
            var inputSimOps = new InputNotSupportedAdapter();
#endif

#if UNICORTEX_UGUI
            var uiPointerTargetOps = new UIPointerTargetOperationsAdapter(playerLoopDispatcher);
#else
            var uiPointerTargetOps = new UIPointerTargetNotSupportedAdapter();
#endif

            var pointerPositionResolver = new PointerPositionResolver(dispatcher, uiPointerTargetOps);

            var time = new TimeAdapter();
            var playerLoopRunner = new PlayerLoopRunner(dispatcher, playerLoopDispatcher);

            var pressKeyUseCase = new PressKeyUseCase(playerLoopRunner, inputSimOps, time);
            var pressKeyHandler = new PressKeyHandler(pressKeyUseCase);

            var typeTextUseCase = new TypeTextUseCase(playerLoopRunner, inputSimOps);
            var typeTextHandler = new TypeTextHandler(typeTextUseCase);

            var clickMouseUseCase = new ClickMouseUseCase(playerLoopRunner, pointerPositionResolver, inputSimOps,
                time);
            var clickMouseHandler = new ClickMouseHandler(clickMouseUseCase);

            var moveMouseUseCase = new MoveMouseUseCase(dispatcher, pointerPositionResolver, inputSimOps);
            var moveMouseHandler = new MoveMouseHandler(moveMouseUseCase);

            var dragMouseUseCase = new DragMouseUseCase(playerLoopRunner, pointerPositionResolver, inputSimOps,
                time);
            var dragMouseHandler = new DragMouseHandler(dragMouseUseCase);

            var getUIPointerTargetsUseCase = new GetUIPointerTargetsUseCase(dispatcher, uiPointerTargetOps);
            var getUIPointerTargetsHandler = new GetUIPointerTargetsHandler(getUIPointerTargetsUseCase);

            var timelineOps = new TimelineOperationsAdapter();

            var createTimelineUseCase = new CreateTimelineUseCase(dispatcher, timelineOps);
            var createTimelineHandler = new CreateTimelineHandler(createTimelineUseCase);

            var addTimelineTrackUseCase = new AddTimelineTrackUseCase(dispatcher, timelineOps);
            var addTimelineTrackHandler = new AddTimelineTrackHandler(addTimelineTrackUseCase);

            var removeTimelineTrackUseCase = new RemoveTimelineTrackUseCase(dispatcher, timelineOps);
            var removeTimelineTrackHandler = new RemoveTimelineTrackHandler(removeTimelineTrackUseCase);

            var bindTimelineTrackUseCase = new BindTimelineTrackUseCase(dispatcher, timelineOps);
            var bindTimelineTrackHandler = new BindTimelineTrackHandler(bindTimelineTrackUseCase);

            var addTimelineClipUseCase = new AddTimelineClipUseCase(dispatcher, timelineOps);
            var addTimelineClipHandler = new AddTimelineClipHandler(addTimelineClipUseCase);

            var removeTimelineClipUseCase = new RemoveTimelineClipUseCase(dispatcher, timelineOps);
            var removeTimelineClipHandler = new RemoveTimelineClipHandler(removeTimelineClipUseCase);

            var getTimelineTracksUseCase = new GetTimelineTracksUseCase(dispatcher, timelineOps);
            var getTimelineTracksHandler = new GetTimelineTracksHandler(getTimelineTracksUseCase);

            var getTimelineTrackPropertiesUseCase = new GetTimelineTrackPropertiesUseCase(dispatcher, timelineOps);
            var getTimelineTrackPropertiesHandler = new GetTimelineTrackPropertiesHandler(getTimelineTrackPropertiesUseCase);

            var getTimelineClipPropertiesUseCase = new GetTimelineClipPropertiesUseCase(dispatcher, timelineOps);
            var getTimelineClipPropertiesHandler = new GetTimelineClipPropertiesHandler(getTimelineClipPropertiesUseCase);

            var modifyTimelineClipUseCase = new ModifyTimelineClipUseCase(dispatcher, timelineOps);
            var modifyTimelineClipHandler = new ModifyTimelineClipHandler(modifyTimelineClipUseCase);

            var setTimelineClipPropertyUseCase =
                new SetTimelineClipPropertyUseCase(dispatcher, timelineOps);
            var setTimelineClipPropertyHandler =
                new SetTimelineClipPropertyHandler(setTimelineClipPropertyUseCase);

            var setTimelineTrackPropertyUseCase = new SetTimelineTrackPropertyUseCase(dispatcher, timelineOps);
            var setTimelineTrackPropertyHandler = new SetTimelineTrackPropertyHandler(setTimelineTrackPropertyUseCase);

            var playTimelineUseCase = new PlayTimelineUseCase(dispatcher, timelineOps);
            var playTimelineHandler = new PlayTimelineHandler(playTimelineUseCase);

            var stopTimelineUseCase = new StopTimelineUseCase(dispatcher, timelineOps);
            var stopTimelineHandler = new StopTimelineHandler(stopTimelineUseCase);

            var evaluateTimelineUseCase = new EvaluateTimelineUseCase(dispatcher, timelineOps);
            var evaluateTimelineHandler = new EvaluateTimelineHandler(evaluateTimelineUseCase);

            pingHandler.Register(router);
            playHandler.Register(router);
            stopHandler.Register(router);
            requestDomainReloadHandler.Register(router);
            getActivePlatformHandler.Register(router);
            switchPlatformHandler.Register(router);
            editorStatusHandler.Register(router);
            pauseHandler.Register(router);
            unpauseHandler.Register(router);
            stepHandler.Register(router);
            undoHandler.Register(router);
            redoHandler.Register(router);
            runTestsHandler.Register(router);
            testResultHandler.Register(router);
            consoleLogsHandler.Register(router);
            consoleClearHandler.Register(router);
            createSceneHandler.Register(router);
            openSceneHandler.Register(router);
            discardSceneChangesHandler.Register(router);
            saveSceneAsHandler.Register(router);
            saveHandler.Register(router);
            hierarchyHandler.Register(router);
            getGameObjectsHandler.Register(router);
            createGameObjectHandler.Register(router);
            deleteGameObjectHandler.Register(router);
            modifyGameObjectHandler.Register(router);
            duplicateGameObjectHandler.Register(router);
            addComponentHandler.Register(router);
            removeComponentHandler.Register(router);
            componentPropertiesHandler.Register(router);
            setComponentPropertyHandler.Register(router);
            createPrefabHandler.Register(router);
            instantiatePrefabHandler.Register(router);
            openPrefabHandler.Register(router);
            closePrefabHandler.Register(router);
            unpackPrefabInstanceHandler.Register(router);
            createScriptableObjectHandler.Register(router);
            scriptableObjectPropertiesHandler.Register(router);
            setScriptableObjectPropertyHandler.Register(router);
            createAnimationClipHandler.Register(router);
            animationCurvesHandler.Register(router);
            setAnimationCurveHandler.Register(router);
            removeAnimationCurveHandler.Register(router);
            createAudioMixerHandler.Register(router);
            audioMixerHandler.Register(router);
            addAudioMixerGroupHandler.Register(router);
            renameAudioMixerGroupHandler.Register(router);
            removeAudioMixerGroupHandler.Register(router);
            addAudioMixerEffectHandler.Register(router);
            removeAudioMixerEffectHandler.Register(router);
            setAudioMixerParameterValueHandler.Register(router);
            exposeAudioMixerParameterHandler.Register(router);
            unexposeAudioMixerParameterHandler.Register(router);
            addAudioMixerSnapshotHandler.Register(router);
            removeAudioMixerSnapshotHandler.Register(router);
            setAudioSourceOutputHandler.Register(router);
            assetRefreshHandler.Register(router);
            selectProjectWindowAssetHandler.Register(router);
            executeMenuItemHandler.Register(router);
            captureGameViewHandler.Register(router);
            captureSceneViewHandler.Register(router);
            focusSceneViewHandler.Register(router);
            focusGameViewHandler.Register(router);
            getGameViewSizeHandler.Register(router);
            getGameViewSizeListHandler.Register(router);
            setGameViewSizeHandler.Register(router);
            addGameViewSizeHandler.Register(router);
            getGameViewScaleHandler.Register(router);
            setGameViewScaleHandler.Register(router);
            getPlayModeViewTypeHandler.Register(router);
            setPlayModeViewTypeHandler.Register(router);
            getSimulatorDeviceListHandler.Register(router);
            setSimulatorDeviceHandler.Register(router);
            getScreenSafeAreaHandler.Register(router);
            addMovieRecorderHandler.Register(router);
            getRecorderListHandler.Register(router);
            removeMovieRecorderHandler.Register(router);
            startMovieRecorderHandler.Register(router);
            stopMovieRecorderHandler.Register(router);
            startProfilerRecordingHandler.Register(router);
            stopProfilerRecordingHandler.Register(router);
            getProfilerSummaryHandler.Register(router);
            getProfilerSettingsHandler.Register(router);
            setProfilerSettingsHandler.Register(router);

            pressKeyHandler.Register(router);
            typeTextHandler.Register(router);
            clickMouseHandler.Register(router);
            moveMouseHandler.Register(router);
            dragMouseHandler.Register(router);
            getUIPointerTargetsHandler.Register(router);
            createTimelineHandler.Register(router);
            addTimelineTrackHandler.Register(router);
            removeTimelineTrackHandler.Register(router);
            bindTimelineTrackHandler.Register(router);
            addTimelineClipHandler.Register(router);
            removeTimelineClipHandler.Register(router);
            getTimelineTracksHandler.Register(router);
            getTimelineTrackPropertiesHandler.Register(router);
            getTimelineClipPropertiesHandler.Register(router);
            modifyTimelineClipHandler.Register(router);
            setTimelineClipPropertyHandler.Register(router);
            setTimelineTrackPropertyHandler.Register(router);
            playTimelineHandler.Register(router);
            stopTimelineHandler.Register(router);
            evaluateTimelineHandler.Register(router);

            var csharpScriptOps = new CSharpScriptOperationsAdapter();
            var csharpReferencesHandler =
                new CSharpReferencesHandler(new GetCSharpReferencesUseCase(dispatcher, csharpScriptOps));
            var executeCSharpHandler = new ExecuteCSharpHandler(new ExecuteCSharpUseCase(dispatcher, csharpScriptOps));
            csharpReferencesHandler.Register(router);
            executeCSharpHandler.Register(router);

            var extensionRegistry = new ExtensionRegistry();
            var extensionListHandler = new ExtensionListHandler(extensionRegistry);
            var extensionExecuteHandler = new ExtensionExecuteHandler(extensionRegistry, dispatcher);
            extensionListHandler.Register(router);
            extensionExecuteHandler.Register(router);
        }

        private static int FindFreePort()
        {
            var listener = new System.Net.Sockets.TcpListener(
                System.Net.IPAddress.Loopback, 0);
            listener.Start();
            var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        /// <summary>
        /// 256 random bits as hex, from a cryptographic random number generator.
        /// </summary>
        private static string CreateToken()
        {
            var bytes = new byte[32];
            using (var random = System.Security.Cryptography.RandomNumberGenerator.Create())
            {
                random.GetBytes(bytes);
            }

            return System.BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
        }

        private static void OnQuit()
        {
            ServerConfigFile.Delete(ServerConfigFile.DefaultPath);
        }

        // Registers the callbacks that record the results of runs started through POST /tests/run.
        // Registered callbacks are discarded by a domain reload, so this runs in every domain, including the one
        // that continues a run after a reload. Must be called only once per domain (it is reached only from the static
        // constructor via StartServer); a second call would register another set of callbacks and record every result twice.
        private static void RegisterTestCallbacks(ITestResultStore testResultStore)
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new SessionStoreTestCallbacks(testResultStore));
        }

        private static void Shutdown(CompilationPipelineAdapter compilationPipeline, HttpListenerServer server)
        {
            // Must run before the server stops: it lets a pending POST /editor/domain-reload request respond.
            // Stopping first would cancel the request with a 503, and the client would resend it and reload
            // the domain once more. The server waits for that response to be written before it closes.
            compilationPipeline.NotifyBeforeAssemblyReload();

            server.Stop();
        }
    }
}
