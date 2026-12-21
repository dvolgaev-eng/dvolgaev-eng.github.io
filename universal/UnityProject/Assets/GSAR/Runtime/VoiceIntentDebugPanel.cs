using UnityEngine;

namespace Salesforce.GSAR.Unity
{
    /// <summary>
    /// Development-only transcript panel used to validate the voice intent path before
    /// iOS and Android speech adapters are connected. It is hidden automatically in a
    /// non-development player build.
    /// </summary>
    public sealed class VoiceIntentDebugPanel : MonoBehaviour
    {
        [SerializeField] private VoiceIntentBridge voiceBridge;
        [SerializeField] private ARPatrolController controller;
        [SerializeField] private bool visible = true;
        [SerializeField] private string sampleTranscript = "I assess the scene";

        private string _transcript = string.Empty;
        private GUIStyle _panelStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _buttonStyle;
        private Texture2D _panelTexture;

        private void Awake()
        {
            ResolveReferences();
            _transcript = sampleTranscript ?? string.Empty;
        }

        private void OnGUI()
        {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            return;
#else
            if (!visible)
                return;

            ResolveReferences();
            if (voiceBridge == null || controller == null || controller.Phase != PatrolPhase.ActiveIncident)
                return;

            EnsureStyles();

            const float width = 360f;
            var height = voiceBridge.HasPendingConfirmation ? 210f : 174f;
            var rect = new Rect(14f, 58f, Mathf.Min(width, Screen.width - 28f), height);
            GUI.Box(rect, GUIContent.none, _panelStyle);

            GUI.Label(
                new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, 22f),
                "VOICE INTENT TEST — transcript only",
                _labelStyle);

            _transcript = GUI.TextField(
                new Rect(rect.x + 12f, rect.y + 36f, rect.width - 24f, 32f),
                _transcript ?? string.Empty);

            if (GUI.Button(
                    new Rect(rect.x + 12f, rect.y + 74f, rect.width - 24f, 32f),
                    "Submit final transcript",
                    _buttonStyle))
            {
                voiceBridge.SubmitTranscript(_transcript);
            }

            GUI.Label(
                new Rect(rect.x + 12f, rect.y + 112f, rect.width - 24f, 48f),
                string.IsNullOrWhiteSpace(voiceBridge.LastPrompt)
                    ? "No voice command submitted."
                    : voiceBridge.LastPrompt,
                _labelStyle);

            if (!voiceBridge.HasPendingConfirmation)
                return;

            var buttonWidth = (rect.width - 30f) / 2f;
            if (GUI.Button(
                    new Rect(rect.x + 12f, rect.yMax - 40f, buttonWidth, 30f),
                    "Confirm",
                    _buttonStyle))
            {
                voiceBridge.ConfirmPendingAction();
            }

            if (GUI.Button(
                    new Rect(rect.x + 18f + buttonWidth, rect.yMax - 40f, buttonWidth, 30f),
                    "Cancel",
                    _buttonStyle))
            {
                voiceBridge.CancelPendingAction();
            }
#endif
        }

        private void ResolveReferences()
        {
            if (voiceBridge == null)
                voiceBridge = FindFirstObjectByType<VoiceIntentBridge>();
            if (controller == null)
                controller = FindFirstObjectByType<ARPatrolController>();
        }

        private void EnsureStyles()
        {
            if (_panelStyle != null)
                return;

            _panelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            _panelTexture.SetPixel(0, 0, new Color(0.02f, 0.04f, 0.07f, 0.94f));
            _panelTexture.Apply();

            _panelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _panelTexture },
                border = new RectOffset(10, 10, 10, 10)
            };
            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                normal = { textColor = Color.white },
                wordWrap = true
            };
            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold
            };
        }

        private void OnDestroy()
        {
            if (_panelTexture != null)
                Destroy(_panelTexture);
        }
    }
}
