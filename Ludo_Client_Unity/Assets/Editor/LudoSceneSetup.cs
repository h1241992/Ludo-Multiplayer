using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using Ludo.Board2D;
using Ludo.Core;
using Ludo.Networking;
using Ludo.UI;

namespace Ludo.Editor
{
    public static class LudoSceneSetup
    {
        [MenuItem("Ludo/Setup LudoMain Scene")]
        public static void SetupScene()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[LudoSceneSetup] Cannot setup scene while in Play Mode. Please exit Play Mode first.");
                return;
            }
            // 1. Camera Setup
            var camGo = GameObject.FindWithTag("MainCamera");
            if (camGo == null)
            {
                camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
            }
            camGo.transform.position = new Vector3(0, 0, -10f);

            var cam = camGo.GetComponent<Camera>();
            if (cam == null) cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.35f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.12f);

            var raycaster = camGo.GetComponent<Physics2DRaycaster>();
            if (raycaster == null) raycaster = camGo.AddComponent<Physics2DRaycaster>();

            // 2. EventSystem Setup
            var eventSystemGo = GameObject.Find("EventSystem");
            if (eventSystemGo == null)
            {
                eventSystemGo = new GameObject("EventSystem");
                eventSystemGo.AddComponent<EventSystem>();
            }
            var uiModule = eventSystemGo.GetComponent<InputSystemUIInputModule>();
            if (uiModule == null) uiModule = eventSystemGo.AddComponent<InputSystemUIInputModule>();
            uiModule.AssignDefaultActions();

            // 3. BoardRoot Setup
            var boardRoot = GameObject.Find("BoardRoot");
            if (boardRoot != null)
            {
                Object.DestroyImmediate(boardRoot);
            }
            boardRoot = new GameObject("BoardRoot");
            boardRoot.transform.position = Vector3.zero;

            var builder = boardRoot.AddComponent<ProceduralBoardBuilder>();
            builder.BuildBoard(boardRoot.transform);

            // 4. UI Canvas Setup
            var canvasGo = GameObject.Find("LudoCanvas");
            if (canvasGo != null)
            {
                Object.DestroyImmediate(canvasGo);
            }
            canvasGo = new GameObject("LudoCanvas");
            LudoUiBuilder.BuildCanvasUI(canvasGo);

            // 5. Network Client Setup
            var netClientGo = GameObject.Find("NetworkClient");
            if (netClientGo == null)
            {
                netClientGo = new GameObject("NetworkClient");
            }
            var wsClient = netClientGo.GetComponent<LudoWebSocketClient>();
            if (wsClient == null) wsClient = netClientGo.AddComponent<LudoWebSocketClient>();

            var router = netClientGo.GetComponent<ClientMessageRouter>();
            if (router == null) router = netClientGo.AddComponent<ClientMessageRouter>();

            // 6. Game Session Controller Setup
            var sessionGo = GameObject.Find("GameSessionController");
            if (sessionGo == null)
            {
                sessionGo = new GameObject("GameSessionController");
            }
            var session = sessionGo.GetComponent<GameSessionController>();
            if (session == null) session = sessionGo.AddComponent<GameSessionController>();
            session.FindReferencesIfMissing();
            EditorUtility.SetDirty(session);

            // Save Scene
            var activeScene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);

            Debug.Log("[LudoSceneSetup] Successfully configured and saved LudoMain.unity with Board & UI Canvas!");
        }
    }
}
