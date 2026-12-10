using UnityEngine;
using UnityEditor;
using UnityEngine.InputSystem;

public class DashDebugWindowSM : EditorWindow
{
    private PlayerMovementStatsSM _stats;

    // Visualization State
    private Vector2 _currentInput;
    private Vector2 _resolvedDashDir;
    private float _flashTimer;
    private const float FLASH_DURATION = 0.15f;

    // Drawing Constants
    private float _radius = 120f;
    private Vector2 _centerOffset = new Vector2(0, 20);

    public static void Open(PlayerMovementStatsSM stats)
    {
        DashDebugWindowSM window = GetWindow<DashDebugWindowSM>("Dash Input Debugger");
        window._stats = stats;
        window.Show();
    }

    private void OnEnable()
    {
        EditorApplication.update += UpdateInput;
    }

    private void OnDisable()
    {
        EditorApplication.update -= UpdateInput;
    }

    private void UpdateInput()
    {
        if (!Application.isPlaying || _stats == null) return;
        _currentInput = InputManager.Movement;

        if (_currentInput.magnitude > 0.1f) _currentInput.Normalize();

        if (InputManager.DashWasPressed)
        {
            _resolvedDashDir = CalculateDashDirection(_currentInput);
            _flashTimer = FLASH_DURATION;
        }

        if (_flashTimer > 0)
        {
            _flashTimer -= Time.deltaTime;
        }

        Repaint();
    }

    private void OnGUI()
    {
        if (_stats == null)
        {
            EditorGUILayout.HelpBox("Please select a PlayerMovementStats asset.", MessageType.Warning);
            return;
        }

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Enter Play Mode to visualize live input.", MessageType.Info);
        }

        Vector2 center = (new Vector2(position.width, position.height) / 2f) + _centerOffset;

        DrawDial(center);
        DrawInputLine(center);
    }

    private void DrawDial(Vector2 center)
    {
        float upTol = _stats.DashUpwardAngleTolerance;
        float downTol = _stats.DashDownwardAngleTolerance;
        float horizTol = _stats.DashHorizontalAngleTolerance;

        Handles.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);
        Handles.DrawSolidDisc(center, Vector3.forward, _radius);

        Color cardinalBase = new Color(0.35f, 0.6f, 0.85f, 0.5f);
        Color diagBase = new Color(0f, 0.5f, 1f, 0.4f);
        Color flashColor = new Color(0.8f, 0.8f, 0.8f, 0.9f); // White(ish)

        Color GetColor(string dirLabel, Color baseColor)
        {
            if (_flashTimer > 0)
            {
                Vector2 checkDir = Vector2.zero;
                if (dirLabel == "UP") checkDir = Vector2.up;
                else if (dirLabel == "DOWN") checkDir = Vector2.down;
                else if (dirLabel == "RIGHT") checkDir = Vector2.right;
                else if (dirLabel == "LEFT") checkDir = Vector2.left;
                else if (dirLabel == "UP-RIGHT") checkDir = new Vector2(1, 1).normalized;
                else if (dirLabel == "UP-LEFT") checkDir = new Vector2(-1, 1).normalized;
                else if (dirLabel == "DOWN-RIGHT") checkDir = new Vector2(1, -1).normalized;
                else if (dirLabel == "DOWN-LEFT") checkDir = new Vector2(-1, -1).normalized;

                if (Vector2.Dot(_resolvedDashDir, checkDir) > 0.9f) return flashColor;
            }
            return baseColor;
        }

        DrawSector(center, -horizTol, horizTol, "RIGHT", GetColor("RIGHT", cardinalBase));
        DrawSector(center, horizTol, 90f - upTol, "UP-RIGHT", GetColor("UP-RIGHT", diagBase));
        DrawSector(center, 90f - upTol, 90f + upTol, "UP", GetColor("UP", cardinalBase));
        DrawSector(center, 90f + upTol, 180f - horizTol, "UP-LEFT", GetColor("UP-LEFT", diagBase));
        DrawSector(center, 180f - horizTol, 180f + horizTol, "LEFT", GetColor("LEFT", cardinalBase));
        DrawSector(center, 180f + horizTol, 270f - downTol, "DOWN-LEFT", GetColor("DOWN-LEFT", diagBase));
        DrawSector(center, 270f - downTol, 270f + downTol, "DOWN", GetColor("DOWN", cardinalBase));
        DrawSector(center, 270f + downTol, 360f - horizTol, "DOWN-RIGHT", GetColor("DOWN-RIGHT", diagBase));

        Handles.color = new Color(1f, 1f, 1f, 0.1f);
        Handles.DrawLine(center + Vector2.up * -_radius, center + Vector2.up * _radius);
        Handles.DrawLine(center + Vector2.right * -_radius, center + Vector2.right * _radius);
    }

    private void DrawInputLine(Vector2 center)
    {
        if (_currentInput.sqrMagnitude < 0.01f) return;

        Vector2 drawInput = new Vector2(_currentInput.x, -_currentInput.y);

        Handles.color = Color.white;
        Handles.DrawAAPolyLine(4f, center, center + (drawInput * _radius));

        Vector2 endPoint = center + (drawInput * _radius);
        Handles.DrawSolidDisc(endPoint, Vector3.forward, 3f);
    }

    private Vector2 CalculateDashDirection(Vector2 input)
    {
        if (input.sqrMagnitude < 0.01f) return Vector2.right;

        input.Normalize();
        bool isUpper = input.y >= 0;
        Vector2 vertDir = isUpper ? Vector2.up : Vector2.down;

        float vertAngle = isUpper ? _stats.DashUpwardAngleTolerance : _stats.DashDownwardAngleTolerance;
        float vertThresh = Mathf.Cos(vertAngle * Mathf.Deg2Rad);
        float horizThresh = Mathf.Cos(_stats.DashHorizontalAngleTolerance * Mathf.Deg2Rad);

        if (Vector2.Dot(input, vertDir) >= vertThresh) return vertDir;
        if (Mathf.Abs(Vector2.Dot(input, Vector2.right)) >= horizThresh) return Mathf.Sign(input.x) == 1 ? Vector2.right : Vector2.left;

        return new Vector2(Mathf.Sign(input.x), isUpper ? 1 : -1).normalized;
    }

    private void DrawSector(Vector2 center, float start, float end, string label, Color color)
    {
        float sweep = end - start;
        if (sweep <= 0.001f) return;
        Handles.color = color;
        Handles.DrawSolidArc(center, Vector3.back, AngleToVector(start), sweep, _radius);

        float midAngle = start + (sweep / 2f);
        DrawLabel(center, midAngle, label);
    }

    private void DrawLabel(Vector2 center, float angle, string text)
    {
        Vector2 dir = AngleToVector(angle);
        Vector2 pos = center + (dir * (_radius + 22f)); 

        GUIStyle style = new GUIStyle(EditorStyles.boldLabel);
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = Color.white;
        style.fontSize = 10;

        Vector2 size = style.CalcSize(new GUIContent(text));
        Rect labelRect = new Rect(pos.x - (size.x / 2), pos.y - (size.y / 2), size.x + 6, size.y + 2);

        EditorGUI.DrawRect(labelRect, new Color(0, 0, 0, 0.75f));
        GUI.Label(labelRect, text, style);
    }

    private Vector3 AngleToVector(float angleDeg)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(rad), -Mathf.Sin(rad), 0);
    }
}