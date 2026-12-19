#if UNICORTEX_RECORDER
using System;
using System.IO;
using System.Linq;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    internal sealed class MovieRecordingOperationsAdapter : IMovieRecordingOperations
    {
        private RecorderController _controller;
        private RecorderSettings _activeRecorderSettings;
        private RecorderControllerSettings _activeControllerSettings;
        private float _savedFrameRate;
        private FrameRatePlayback _savedFrameRatePlayback;
        private bool _savedCapFrameRate;

        /// <summary>
        /// Characters from the Unicode private use area, which are valid in a path on every platform.
        /// </summary>
        private const char WildcardOpenStandIn = '\uE000';
        private const char WildcardCloseStandIn = '\uE001';

        /// <summary>
        /// The wildcards that a folder of an output path may contain. The Recorder makes their values itself (e.g.
        /// a number or a date), so they cannot become "..". The values of the others can be chosen through other
        /// requests after the recorder is added (e.g. &lt;Scene&gt; for a scene file named "...unity"), and a
        /// recording can also be started without StartMovieRecording, e.g. by the Recorder's Quick Recording menu
        /// item, which does not check the path again.
        /// </summary>
        private static readonly string[] s_folderWildcards =
        {
            DefaultWildcard.Take, DefaultWildcard.Time, DefaultWildcard.Date, DefaultWildcard.Project,
            DefaultWildcard.Resolution, DefaultWildcard.Frame, DefaultWildcard.Extension
        };

        public string AddMovieRecorder(string name, string outputPath,
            string encoder = MovieRecorderEncoderType.UnityMediaEncoder,
            string encodingQuality = MovieRecorderEncodingQuality.Low,
            bool captureAudio = false)
        {
            var (folder, fileName) = SplitOutputPath(outputPath);
            var encoderSettings = CreateEncoderSettings(encoder, encodingQuality);
            var settings = RecorderControllerSettings.GetGlobalSettings();
            try
            {
                var recorder = ScriptableObject.CreateInstance<MovieRecorderSettings>();
                recorder.Enabled = true;
                recorder.name = name;

                // Not recorder.OutputFile: it takes a path that contains a folder that the Recorder knows (e.g.
                // Application.persistentDataPath) as relative to that folder, wherever the folder stands in the
                // path, and drops the folder of every other path. A path inside the project could so lead out of it.
                recorder.FileNameGenerator.Root = OutputPath.Root.Project;
                recorder.FileNameGenerator.Leaf = folder;
                recorder.FileNameGenerator.FileName = fileName;
                recorder.CaptureAudio = captureAudio;
                recorder.ImageInputSettings = new GameViewInputSettings();
                recorder.EncoderSettings = encoderSettings;

                try
                {
                    EnsureOutputIsInProject(recorder);
                }
                catch
                {
                    UnityEngine.Object.DestroyImmediate(recorder);
                    throw;
                }

                // Saves the settings with the new recorder to recorder.pref, so they can be released below.
                settings.AddRecorderSettings(recorder);

                return recorder.name;
            }
            finally
            {
                GlobalRecorderSettings.Release(settings);
            }
        }

        /// <summary>
        /// Splits an output path, given absolute or relative to the project root, into its folder relative to the
        /// project root and its file name without the extension. The Recorder's wildcards (e.g. &lt;Take&gt;) are
        /// kept in both.
        /// </summary>
        /// <exception cref="ArgumentException">The path is outside the project folder or has no file name.</exception>
        private static (string folder, string fileName) SplitOutputPath(string outputPath)
        {
            // "<" and ">" are not valid in a path on Windows, so other characters stand in for them while the path
            // is resolved. This check takes each wildcard as a plain name; EnsureOutputIsInProject checks the path
            // again with the wildcards replaced by their values.
            var resolved = ProjectPath.ResolveInProject(
                outputPath.Replace('<', WildcardOpenStandIn).Replace('>', WildcardCloseStandIn), "outputPath");
            var relative = Path.ChangeExtension(resolved[(ProjectPath.Root.Length + 1)..], null)
                .Replace('\\', '/').Replace(WildcardOpenStandIn, '<').Replace(WildcardCloseStandIn, '>');
            var separatorIndex = relative.LastIndexOf('/');
            var fileName = relative[(separatorIndex + 1)..];
            if (fileName.Length == 0)
            {
                throw new ArgumentException($"outputPath must name a file: '{outputPath}'.");
            }

            var folder = separatorIndex < 0 ? "" : relative[..separatorIndex];
            EnsureFolderWildcardsAreFixed(folder, outputPath);
            return (folder, fileName);
        }

        /// <summary>
        /// Refuses a folder that contains a wildcard other than those in s_folderWildcards. A value without a
        /// separator in the file name stays a file name, but a value of ".." in a folder turns it into its parent.
        /// </summary>
        /// <exception cref="ArgumentException">The folder contains another wildcard.</exception>
        private static void EnsureFolderWildcardsAreFixed(string folder, string outputPath)
        {
            var rest = folder;
            for (var i = 0; i < s_folderWildcards.Length; i++)
            {
                rest = rest.Replace(s_folderWildcards[i], "");
            }

            if (rest.IndexOf('<') >= 0)
            {
                throw new ArgumentException(
                    $"The folders of outputPath may contain only these wildcards: " +
                    $"{string.Join(", ", s_folderWildcards)}. Others (e.g. {DefaultWildcard.Scene}) can be used in " +
                    $"the file name: '{outputPath}'.");
            }
        }

        /// <summary>
        /// Refuses a recorder whose output file is outside the project folder once the Recorder's wildcards are
        /// replaced by their values. A value can be ".." (e.g. &lt;Recorder&gt; for a recorder of that name, or
        /// &lt;Scene&gt; for a scene file named "...unity"), which turns a folder of the path into its parent. The
        /// values can change after the recorder is added, so this is checked again when a recording starts.
        /// </summary>
        /// <exception cref="ArgumentException">The output file is outside the project folder.</exception>
        private static void EnsureOutputIsInProject(RecorderSettings recorder)
        {
            ProjectPath.ResolveInProject(recorder.FileNameGenerator.BuildAbsolutePath(null),
                $"The output path of recorder '{recorder.name}'");
        }

        public void RemoveMovieRecorder(int index)
        {
            var settings = RecorderControllerSettings.GetGlobalSettings();
            try
            {
                var allRecorders = settings.RecorderSettings.ToArray();
                if (index < 0 || index >= allRecorders.Length)
                {
                    throw new InvalidOperationException(
                        $"Recorder index {index} is out of range (0..{allRecorders.Length - 1}).");
                }

                if (allRecorders[index] is not MovieRecorderSettings)
                {
                    throw new InvalidOperationException(
                        $"Recorder at index {index} is not a MovieRecorderSettings (actual: {allRecorders[index].GetType().Name}).");
                }

                settings.RemoveRecorder(allRecorders[index]);
            }
            finally
            {
                GlobalRecorderSettings.Release(settings);
            }
        }

        public void StartMovieRecording(int index, int fps = RecorderFps.Default)
        {
            if (!EditorApplication.isPlaying)
            {
                throw new InvalidOperationException(
                    "Recording is only available in Play Mode. Enter Play Mode first.");
            }

            if (_controller != null)
            {
                throw new InvalidOperationException(
                    "A recording is already in progress. Stop the current recording first.");
            }

            // Use a single GetGlobalSettings() call to avoid instance mismatch
            // (each call may return a different deserialized instance).
            var settings = RecorderControllerSettings.GetGlobalSettings();
            try
            {
                var allRecorders = settings.RecorderSettings.ToArray();
                if (index < 0 || index >= allRecorders.Length)
                {
                    throw new InvalidOperationException(
                        $"Recorder index {index} is out of range (0..{allRecorders.Length - 1}).");
                }

                if (allRecorders[index] is not MovieRecorderSettings movie)
                {
                    throw new InvalidOperationException(
                        $"Recorder at index {index} is not a MovieRecorderSettings (actual: {allRecorders[index].GetType().Name}).");
                }

                var errors = RecorderErrorHelper.GetErrors(movie);
                if (errors.Count > 0)
                {
                    throw new InvalidOperationException(
                        $"Recorder at index {index} has errors: {string.Join("; ", errors)}");
                }

                // The controller records every enabled recorder, not only the one at the index.
                for (var i = 0; i < allRecorders.Length; i++)
                {
                    if (allRecorders[i].Enabled)
                    {
                        EnsureOutputIsInProject(allRecorders[i]);
                    }
                }

                _activeRecorderSettings = movie;
                _activeControllerSettings = settings;

                _savedFrameRate = settings.FrameRate;
                _savedFrameRatePlayback = settings.FrameRatePlayback;
                _savedCapFrameRate = settings.CapFrameRate;

                settings.FrameRate = fps;
                settings.FrameRatePlayback = FrameRatePlayback.Constant;
                settings.CapFrameRate = true;
                settings.SetRecordModeToManual();

                var controller = new RecorderController(settings);
                try
                {
                    controller.PrepareRecording();
                    controller.StartRecording();
                }
                catch
                {
                    CleanupRecordingState();
                    throw;
                }

                _controller = controller;
            }
            finally
            {
                // A started recording keeps the settings until CleanupRecordingState releases them.
                if (_activeControllerSettings != settings)
                {
                    GlobalRecorderSettings.Release(settings);
                }
            }
        }

        public string StopMovieRecording()
        {
            if (_controller == null)
            {
                throw new InvalidOperationException("No recording is in progress.");
            }

            var movie = (MovieRecorderSettings)_activeRecorderSettings;
            var outputPath = $"{movie.OutputFile}.{movie.EncoderSettings.Extension}";

            _controller.StopRecording();
            CleanupRecordingState();
            return outputPath;
        }

        private static IEncoderSettings CreateEncoderSettings(string encoder, string encodingQuality)
        {
            if (string.IsNullOrEmpty(encoder) ||
                string.Equals(encoder, MovieRecorderEncoderType.UnityMediaEncoder, StringComparison.OrdinalIgnoreCase))
            {
                return new CoreEncoderSettings
                {
                    Codec = CoreEncoderSettings.OutputCodec.MP4,
                    EncodingQuality = ParseEncodingQuality(encodingQuality)
                };
            }

            if (string.Equals(encoder, MovieRecorderEncoderType.ProRes, StringComparison.OrdinalIgnoreCase))
                return new ProResEncoderSettings();

            if (string.Equals(encoder, MovieRecorderEncoderType.Gif, StringComparison.OrdinalIgnoreCase))
                return new GifEncoderSettings();

            throw new InvalidOperationException(
                $"Unknown encoder: '{encoder}'. Available: {MovieRecorderEncoderType.UnityMediaEncoder}, {MovieRecorderEncoderType.ProRes}, {MovieRecorderEncoderType.Gif}");
        }

        private static CoreEncoderSettings.VideoEncodingQuality ParseEncodingQuality(string quality)
        {
            if (string.IsNullOrEmpty(quality) ||
                string.Equals(quality, MovieRecorderEncodingQuality.Low, StringComparison.OrdinalIgnoreCase))
                return CoreEncoderSettings.VideoEncodingQuality.Low;
            if (string.Equals(quality, MovieRecorderEncodingQuality.Medium, StringComparison.OrdinalIgnoreCase))
                return CoreEncoderSettings.VideoEncodingQuality.Medium;
            if (string.Equals(quality, MovieRecorderEncodingQuality.High, StringComparison.OrdinalIgnoreCase))
                return CoreEncoderSettings.VideoEncodingQuality.High;
            throw new InvalidOperationException(
                $"Unknown encoding quality: '{quality}'. Available: {MovieRecorderEncodingQuality.Low}, {MovieRecorderEncodingQuality.Medium}, {MovieRecorderEncodingQuality.High}");
        }

        /// <summary>
        /// Registered to EditorApplication.playModeStateChanged by EntryPoint.
        /// </summary>
        internal void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode && _controller != null)
            {
                _controller.StopRecording();
                CleanupRecordingState();
            }
        }

        private void CleanupRecordingState()
        {
            RestoreGlobalSettings();
            GlobalRecorderSettings.Release(_activeControllerSettings);
            _controller = null;
            _activeRecorderSettings = null;
            _activeControllerSettings = null;
        }

        private void RestoreGlobalSettings()
        {
            if (_activeControllerSettings == null) return;
            _activeControllerSettings.FrameRate = _savedFrameRate;
            _activeControllerSettings.FrameRatePlayback = _savedFrameRatePlayback;
            _activeControllerSettings.CapFrameRate = _savedCapFrameRate;
        }
    }
}
#endif
