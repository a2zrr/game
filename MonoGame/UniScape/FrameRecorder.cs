using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace UniScape
{
    // Records what the game draws into a video, for the short presentation video of the project.
    // Only used when the game is started with --record <file.mp4> [--ffmpeg <path to ffmpeg>].
    // Every frame we read the picture back from the graphics card and send it to ffmpeg,
    // which encodes it. Reading the picture inside the game gives exactly what was drawn,
    // even on machines where screen capture tools only see a black window.
    public sealed class FrameRecorder : IDisposable
    {
        private const int FramesPerSecond = 30;

        private readonly Process _ffmpeg;
        private readonly Stream _input;
        private readonly Color[] _pixels;
        private double _nextFrame;

        public int FramesWritten { get; private set; }

        private FrameRecorder(Process ffmpeg, int width, int height)
        {
            _ffmpeg = ffmpeg;
            _input = ffmpeg.StandardInput.BaseStream;
            _pixels = new Color[width * height];
        }

        // Starts ffmpeg, waiting for raw RGBA pictures on its input
        public static FrameRecorder Start(string output, string ffmpegPath, int width, int height)
        {
            var info = new ProcessStartInfo(string.IsNullOrEmpty(ffmpegPath) ? "ffmpeg" : ffmpegPath)
            {
                RedirectStandardInput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            foreach (string argument in new[]
            {
                "-y", "-loglevel", "error",
                "-f", "rawvideo", "-pix_fmt", "rgba", "-s", $"{width}x{height}", "-r", FramesPerSecond.ToString(), "-i", "-",
                "-c:v", "libx264", "-preset", "veryfast", "-crf", "20", "-pix_fmt", "yuv420p", "-movflags", "+faststart",
                Path.GetFullPath(output),
            })
            {
                info.ArgumentList.Add(argument);
            }
            return new FrameRecorder(Process.Start(info), width, height);
        }

        // Call at the end of Draw. The video runs at 30 pictures per second of game time:
        // if the game was slow and a slot was missed, the same picture is used twice so the
        // video keeps the real speed.
        public void Capture(GraphicsDevice device, double gameSeconds)
        {
            if (gameSeconds < _nextFrame)
            {
                return;
            }
            device.GetBackBufferData(_pixels);
            ReadOnlySpan<byte> bytes = MemoryMarshal.AsBytes(_pixels.AsSpan());
            while (_nextFrame <= gameSeconds)
            {
                _input.Write(bytes);
                FramesWritten++;
                _nextFrame += 1.0 / FramesPerSecond;
            }
        }

        public void Dispose()
        {
            _input.Flush();
            _input.Close();
            _ffmpeg.WaitForExit(60000);
            _ffmpeg.Dispose();
        }
    }
}
