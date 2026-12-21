using System.Collections.Generic;
using Salesforce.GSAR.Core;
using UnityEngine;

namespace Salesforce.GSAR.Unity
{
    /// <summary>
    /// Temporary on-device HUD for the first playable AR build.
    /// It intentionally uses immediate-mode GUI so the vertical slice can be tested
    /// before the production one-handed UI and localization system are implemented.
    /// </summary>
    public sealed class TrainingPrototypeHUD : MonoBehaviour
    {
        [SerializeField] private ARPatrolController controller;
        [SerializeField] private bool showDebugMetrics = true;
        [SerializeField] private float referenceWidth = 430f;

        private Vector2 _actionScroll;
        private Vector2 _debriefScroll;
        private GUIStyle _panelStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _dangerButtonStyle;
        private GUIStyle _metricValueStyle;
        private Texture2D _panelTexture;
        private Texture2D _buttonTexture;
        private Texture2D _dangerTexture;
        private Texture2D _trainingTexture;

        private void Awake()
        {
            if (controller == null)
                controller = FindFirstObjectByType<ARPatrolController>();
        }

        private void OnGUI()
        {
            if (controller == null)
            {
                controller = FindFirstObjectByType<ARPatrolController>();
                if (controller == null)
                    return;
            }

            EnsureStyles();

            var scale = Mathf.Max(0.75f, Screen.width / referenceWidth);
            var previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            var width = Screen.width / scale;
            var height = Screen.height / scale;

            DrawTrainingBanner(width);
            DrawEmergencyStop(width);

            switch (controller.Phase)
            {
                case PatrolPhase.Idle:
                case PatrolPhase.Stopped:
                case PatrolPhase.Unsupported:
                case PatrolPhase.Error:
                    DrawStartPanel(width, height);
                    break;
                case PatrolPhase.Scanning:
                case PatrolPhase.WaitingForSafeStop:
                    DrawScanningPanel(width, height);
                    break;
                case PatrolPhase.ActiveIncident:
                    DrawIncidentPanel(width, height);
                    break;
                case PatrolPhase.Debrief:
                    DrawDebriefPanel(width, height);
                    break;
            }

            GUI.matrix = previousMatrix;
        }

        private void DrawTrainingBanner(float width)
        {
            var rect = new Rect(14f, 12f, 128f, 34f);
            GUI.DrawTexture(rect, _trainingTexture, ScaleMode.StretchToFill);
            GUI.Label(new Rect(27f, 18f, 110f, 22f), "● TRAINING", _smallStyle);
        }

        private void DrawEmergencyStop(float width)
        {
            if (controller.Phase == PatrolPhase.Idle || controller.Phase == PatrolPhase.Debrief)
                return;

            if (GUI.Button(new Rect(width - 116f, 12f, 102f, 38f), "עצור מיד", _dangerButtonStyle))
                controller.EmergencyStop();
        }

        private void DrawStartPanel(float width, float height)
        {
            var panel = new Rect(16f, height - 260f, width - 32f, 238f);
            GUI.Box(panel, GUIContent.none, _panelStyle);

            GUI.Label(new Rect(panel.x + 18f, panel.y + 17f, panel.width - 36f, 36f), "GS&S AR Patrol", _titleStyle);
            GUI.Label(new Rect(panel.x + 18f, panel.y + 57f, panel.width - 36f, 64f), controller.StatusMessage, _bodyStyle);

            if (controller.Phase == PatrolPhase.Unsupported)
                GUI.Label(new Rect(panel.x + 18f, panel.y + 118f, panel.width - 36f, 40f), "המכשיר יעבור בעתיד למצב אימון מוגבל ללא AR מרחבי.", _smallStyle);

            var startText = controller.Phase == PatrolPhase.Stopped ? "התחל סיור חדש" : "התחל סיור אקראי";
            if (GUI.Button(new Rect(panel.x + 18f, panel.yMax - 66f, panel.width - 36f, 50f), startText, _buttonStyle))
                controller.StartRandomPatrol();
        }

        private void DrawScanningPanel(float width, float height)
        {
            var panelHeight = controller.Phase == PatrolPhase.WaitingForSafeStop ? 190f : 164f;
            var panel = new Rect(16f, height - panelHeight - 18f, width - 32f, panelHeight);
            GUI.Box(panel, GUIContent.none, _panelStyle);

            var heading = controller.Phase == PatrolPhase.WaitingForSafeStop
                ? "אירוע אימון זוהה"
                : "הסיור פעיל";
            GUI.Label(new Rect(panel.x + 18f, panel.y + 14f, panel.width - 36f, 34f), heading, _titleStyle);
            GUI.Label(new Rect(panel.x + 18f, panel.y + 52f, panel.width - 36f, 58f), controller.StatusMessage, _bodyStyle);

            var progress = controller.Phase == PatrolPhase.Scanning
                ? controller.TriggerProgress
                : 1f;
            DrawProgressBar(new Rect(panel.x + 18f, panel.yMax - 44f, panel.width - 36f, 15f), progress);

            var surfaceText = controller.HasCandidateSurface
                ? "משטח מתאים זוהה"
                : "מחפש רצפה או שולחן";
            GUI.Label(new Rect(panel.x + 18f, panel.yMax - 27f, panel.width - 36f, 20f), surfaceText, _smallStyle);
        }

        private void DrawIncidentPanel(float width, float height)
        {
            var panel = new Rect(12f, height * 0.49f, width - 24f, height * 0.49f - 12f);
            GUI.Box(panel, GUIContent.none, _panelStyle);

            var state = controller.CurrentState;
            GUI.Label(new Rect(panel.x + 16f, panel.y + 12f, panel.width - 32f, 32f), "תרחיש שריפה", _titleStyle);

            DrawMetrics(panel, state);

            var actionTop = panel.y + 112f;
            var actionHeight = panel.yMax - actionTop - 74f;
            _actionScroll = GUI.BeginScrollView(
                new Rect(panel.x + 12f, actionTop, panel.width - 24f, actionHeight),
                _actionScroll,
                new Rect(0f, 0f, panel.width - 48f, CalculateActionContentHeight()));

            var y = 0f;
            var actions = controller.AvailableActions;
            if (actions != null)
            {
                foreach (var action in actions)
                {
                    var label = LocalizeAction(action.Id, action.Title);
                    var style = action.Id == "openDoor" ? _dangerButtonStyle : _buttonStyle;
                    if (GUI.Button(new Rect(0f, y, panel.width - 48f, 47f), label, style))
                        controller.PerformAction(action.Id, "touch");
                    y += 55f;
                }
            }

            GUI.EndScrollView();

            if (GUI.Button(new Rect(panel.x + 16f, panel.yMax - 58f, panel.width - 32f, 44f), "סיים וקבל תחקיר", _buttonStyle))
                controller.FinishIncident();
        }

        private void DrawMetrics(Rect panel, SimulationState state)
        {
            var fire = Read(state, "fireIntensity");
            var smoke = Read(state, "smokeDensity");
            var risk = Read(state, "victimRisk");
            var metricWidth = (panel.width - 44f) / 3f;
            var top = panel.y + 48f;

            DrawMetric(new Rect(panel.x + 12f, top, metricWidth, 58f), "אש", fire);
            DrawMetric(new Rect(panel.x + 16f + metricWidth, top, metricWidth, 58f), "עשן", smoke);
            DrawMetric(new Rect(panel.x + 20f + metricWidth * 2f, top, metricWidth, 58f), "סיכון", risk);
        }

        private void DrawMetric(Rect rect, string label, float value)
        {
            GUI.Box(rect, GUIContent.none, _panelStyle);
            GUI.Label(new Rect(rect.x, rect.y + 5f, rect.width, 25f), Mathf.RoundToInt(value).ToString(), _metricValueStyle);
            GUI.Label(new Rect(rect.x, rect.y + 32f, rect.width, 18f), label, _smallStyle);
        }

        private void DrawDebriefPanel(float width, float height)
        {
            var debrief = controller.LastDebrief;
            var panel = new Rect(12f, 62f, width - 24f, height - 78f);
            GUI.Box(panel, GUIContent.none, _panelStyle);

            if (debrief == null)
            {
                GUI.Label(new Rect(panel.x + 18f, panel.y + 18f, panel.width - 36f, 60f), "אין עדיין נתוני תחקיר.", _bodyStyle);
                return;
            }

            GUI.Label(new Rect(panel.x + 18f, panel.y + 14f, panel.width - 36f, 46f), debrief.Score + "/100", _titleStyle);
            var summary = debrief.CriticalFailureApplied
                ? "הוחמצה פעולה קריטית ולכן הופעלה תקרת ציון."
                : "הציון חושב לפי זמן, סדר פעולות ותוצאת האירוע.";
            GUI.Label(new Rect(panel.x + 18f, panel.y + 62f, panel.width - 36f, 48f), summary, _bodyStyle);

            _debriefScroll = GUI.BeginScrollView(
                new Rect(panel.x + 12f, panel.y + 112f, panel.width - 24f, panel.height - 184f),
                _debriefScroll,
                new Rect(0f, 0f, panel.width - 48f, CalculateDebriefContentHeight(debrief)));

            var y = 0f;
            foreach (var criterion in debrief.Criteria)
            {
                var mark = criterion.Passed ? "✓" : "✕";
                var title = mark + " " + criterion.Title;
                GUI.Label(new Rect(0f, y, panel.width - 48f, 24f), title, _bodyStyle);
                GUI.Label(new Rect(0f, y + 25f, panel.width - 48f, 38f), criterion.Explanation, _smallStyle);
                y += 70f;
            }

            if (showDebugMetrics && debrief.FinalState != null)
            {
                GUI.Label(new Rect(0f, y + 4f, panel.width - 48f, 24f), "ציר זמן: " + debrief.FinalState.Timeline.Count + " אירועים", _smallStyle);
                y += 34f;
            }

            GUI.EndScrollView();

            if (GUI.Button(new Rect(panel.x + 18f, panel.yMax - 58f, panel.width - 36f, 44f), "התחל תרגיל חדש", _buttonStyle))
            {
                controller.ReturnToIdle();
                controller.StartRandomPatrol();
            }
        }

        private float CalculateActionContentHeight()
        {
            var count = controller.AvailableActions == null ? 0 : controller.AvailableActions.Count;
            return Mathf.Max(1, count) * 55f;
        }

        private static float CalculateDebriefContentHeight(DebriefResult result)
        {
            return Mathf.Max(120f, result.Criteria.Count * 70f + 50f);
        }

        private void DrawProgressBar(Rect rect, float progress)
        {
            GUI.DrawTexture(rect, _buttonTexture, ScaleMode.StretchToFill);
            var fill = new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(progress), rect.height);
            GUI.DrawTexture(fill, _trainingTexture, ScaleMode.StretchToFill);
        }

        private void EnsureStyles()
        {
            if (_panelStyle != null)
                return;

            _panelTexture = CreateTexture(new Color(0.025f, 0.075f, 0.11f, 0.92f));
            _buttonTexture = CreateTexture(new Color(0.07f, 0.20f, 0.29f, 0.96f));
            _dangerTexture = CreateTexture(new Color(0.55f, 0.12f, 0.10f, 0.96f));
            _trainingTexture = CreateTexture(new Color(0.05f, 0.58f, 0.42f, 0.96f));

            _panelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _panelTexture },
                border = new RectOffset(16, 16, 16, 16)
            };
            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = Color.white },
                wordWrap = true
            };
            _bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                alignment = TextAnchor.UpperRight,
                normal = { textColor = new Color(0.9f, 0.94f, 0.97f) },
                wordWrap = true
            };
            _smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = new Color(0.67f, 0.78f, 0.84f) },
                wordWrap = true
            };
            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = _buttonTexture, textColor = Color.white },
                active = { background = _trainingTexture, textColor = Color.white },
                border = new RectOffset(14, 14, 14, 14)
            };
            _dangerButtonStyle = new GUIStyle(_buttonStyle)
            {
                normal = { background = _dangerTexture, textColor = Color.white }
            };
            _metricValueStyle = new GUIStyle(_titleStyle)
            {
                fontSize = 20,
                alignment = TextAnchor.MiddleCenter
            };
        }

        private static Texture2D CreateTexture(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private static string LocalizeAction(string id, string fallback)
        {
            switch (id)
            {
                case "observe": return "הערכת מצב";
                case "raiseAlarm": return "הפעלת התרעה ודיווח";
                case "isolateArea": return "בידוד האזור";
                case "startEvacuation": return "התחלת פינוי";
                case "callResponders": return "הזעקת סיוע";
                case "useExtinguisher": return "שימוש מדומה במטף";
                case "openDoor": return "פתיחת הדלת — פעולה מסוכנת";
                default: return fallback;
            }
        }

        private static float Read(SimulationState state, string key)
        {
            if (state == null) return 0f;
            double value;
            return state.Variables.TryGetValue(key, out value) ? (float)value : 0f;
        }

        private void OnDestroy()
        {
            DestroyTexture(_panelTexture);
            DestroyTexture(_buttonTexture);
            DestroyTexture(_dangerTexture);
            DestroyTexture(_trainingTexture);
        }

        private static void DestroyTexture(Texture2D texture)
        {
            if (texture != null)
                Destroy(texture);
        }
    }
}
