using System.Text;
using System.IO;
using UnityEngine;

public static class FrameTraceLogger
{
    private static StringBuilder _logBuilder = new StringBuilder();
    private static bool _isEnabled = true;
    private static int _frameCount = 0; // Frame counter for unique filenames
    private static string _screenshotPath = "";

    public static void StartSession()
    {
        if (!_isEnabled) return;
        _logBuilder.Clear();
        _frameCount = 0;

        // Create a unique directory for this session's screenshots
        _screenshotPath = Path.Combine(
            Application.persistentDataPath,
            $"TraceSession_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}"
        );
        Directory.CreateDirectory(_screenshotPath);

        _logBuilder.AppendLine($"--- MOVEMENT TRACE SESSION START ---");
        _logBuilder.AppendLine($"Timestamp: {System.DateTime.Now}");
        _logBuilder.AppendLine($"Log Path: {Path.Combine(_screenshotPath, "MovementTrace.txt")}");
        _logBuilder.AppendLine("------------------------------------");
    }

    /// <summary>
    /// Call this once per physics frame to keep logs and screenshots in sync.
    /// </summary>
    public static void Tick()
    {
        _frameCount++;
    }

    public static void Log(string message)
    {
        if (!_isEnabled) return;
        // Add frame count to every log message
        _logBuilder.AppendLine($"[F:{_frameCount}] {message}");
    }

    /// <summary>
    /// Captures a screenshot and saves it to the session folder.
    /// </summary>
    public static void CaptureScreenshot(string suffix)
    {
        if (!_isEnabled) return;
        string fileName = $"Frame_{_frameCount}_{suffix}.png";
        string path = Path.Combine(_screenshotPath, fileName);

        ScreenCapture.CaptureScreenshot(path);
        Log($"<color=orange>!!! CAPTURE: Saved screenshot '{fileName}' !!!</color>");
    }

    public static void EndSessionAndWriteFile()
    {
        if (!_isEnabled) return;

        string logFilePath = Path.Combine(_screenshotPath, "MovementTrace.txt");

        try
        {
            File.WriteAllText(logFilePath, _logBuilder.ToString());

            Debug.Log($"<color=lime><b>[FrameTraceLogger]</b> Trace session complete. Files saved to:</color>\n{_screenshotPath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FrameTraceLogger] FAILED to write trace file: {e.Message}");
        }

        _logBuilder.Clear();
    }
}