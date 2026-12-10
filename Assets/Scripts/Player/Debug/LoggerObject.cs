using UnityEngine;

public class LoggerObject : MonoBehaviour
{
    public bool UseLogger = false;
    [Range(0f, 1f)] public float TimeScale = 1f;

    private void Awake()
    {
        //Time.timeScale = TimeScale;

        if (UseLogger)
            FrameTraceLogger.StartSession();
    }

    private void OnDisable()
    {
        if (UseLogger)
            FrameTraceLogger.EndSessionAndWriteFile();
    }
}
