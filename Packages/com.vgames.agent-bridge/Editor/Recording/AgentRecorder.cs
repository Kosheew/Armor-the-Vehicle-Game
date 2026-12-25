using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace VGames.AgentBridge
{
    /// <summary>
    /// Plugs Unity Recorder into <see cref="Bridge"/> (this assembly compiles only when com.unity.recorder is installed).
    /// Studio format: MP4 (H.264), Game view, 30 fps, no audio; size from the job (720 x 1560 by default).
    /// </summary>
    [InitializeOnLoad]
    public static class AgentRecorder
    {
        static AgentRecorder()
        {
            Bridge.StartRecorder = Start;
            Bridge.StopRecorder = handle => ((RecorderController)handle).StopRecording();
            Bridge.IsRecorderBusy = handle => ((RecorderController)handle).IsRecording();
        }

        private static object Start(string output, int width, int height)
        {
            string full = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(full) ?? ".");
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "Agent check";
            movie.Enabled = true;
            movie.CaptureAudio = false;
            movie.OutputFile = full;
            movie.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Medium
            };
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = width, OutputHeight = height };

            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRate = 30f;

            var controller = new RecorderController(settings);
            controller.PrepareRecording();
            controller.StartRecording();
            return controller;
        }
    }
}
