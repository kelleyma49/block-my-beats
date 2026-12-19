using UnityEngine;
using Lumines.Audio;
using Lumines.UI;
using Lumines.Visualizer;

namespace Lumines.Gameplay
{
    /// <summary>
    /// Safeguard bootstrapper: if a user opens the template SampleScene and presses Play
    /// before running Lumines/Setup Complete Project, this spawns the full Lumines scene automatically.
    /// </summary>
    public static class LuminesRuntimeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureLuminesSceneReady()
        {
            if (Object.FindFirstObjectByType<LuminesGameManager>() != null)
                return;

            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.transform.position = new Vector3(0.55f, 0.25f, -16.8f);
            cam.transform.rotation = Quaternion.Euler(2.5f, 0f, 0f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.025f, 0.035f, 0.085f, 1f);
            cam.fieldOfView = 47f;

            var vizGo = new GameObject("BackgroundVisualizer3D");
            var vizHub = vizGo.AddComponent<VisualizerInputHub>();
            var vizStage = vizGo.AddComponent<BackgroundVisualizerStage>();
            vizStage.InputHub = vizHub;
            vizStage.MainCamera = cam;

            var boardGo = new GameObject("BoardViewController");
            var boardView = boardGo.AddComponent<BoardViewController>();

            var audioGo = new GameObject("ProceduralSynthAudio");
            var synthAudio = audioGo.AddComponent<ProceduralSynthAudio>();

            var gmGo = new GameObject("LuminesGameManager");
            var gm = gmGo.AddComponent<LuminesGameManager>();
            var hud = gmGo.AddComponent<LuminesHUD>();
            gm.BoardView = boardView;
            gm.VisualizerStage = vizStage;
            gm.VisualizerHub = vizHub;
            gm.SynthAudio = synthAudio;
            gm.Hud = hud;
        }
    }
}
