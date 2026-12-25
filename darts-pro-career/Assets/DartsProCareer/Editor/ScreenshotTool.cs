using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DartsProCareer.Editor
{
    // Renders the procedural arena exactly as the game builds it, so visual
    // changes can be checked without a phone: batchmode -executeMethod
    // DartsProCareer.Editor.ScreenshotTool.CaptureScene
    public static class ScreenshotTool
    {
        public static void CaptureScene()
        {
            var profile = new CareerProfile();
            var session = CareerLogic.NewCareerMatch(profile);
            // Sample live match state so the LED monitors render real
            // numbers in the preview, exactly as after darts in game.
            session.playerScore = 341; session.opponentScore = 402;
            session.playerLegs = 1; session.opponentLegs = 0;
            session.playerDarts = 12; session.playerPoints = 160;
            session.opponentDarts = 9; session.opponentPoints = 99;
            var refs = SceneBuilder.Build(session, profile);
            SceneBuilder.UpdateMonitors(refs, session, "T20 S20 S5 = 85", "S20 S1 S20 = 41");

            // Dart alone (no hand), same spot the HUD uses while aiming.
            var dart = Catalog.EquippedDart(profile, out float weight);
            var hand = DartFactory.Create(dart, weight, profile, false);
            hand.transform.localScale = Vector3.one;
            Vector3 handPos = new Vector3(-0.080f, 1.62f, 0.90f);
            hand.transform.position = handPos;
            Vector3 look = new Vector3(0f, DartboardDimensions.BullHeight + 0.1034f, 0f);
            hand.transform.rotation = Quaternion.LookRotation((look - handPos).normalized, Vector3.up);
            refs.aimRing.position = new Vector3(0f, DartboardDimensions.BullHeight + 0.1034f, 0.007f);
            refs.targetRing.position = refs.aimRing.position;

            const int width = 1080, height = 2340;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            refs.camera.targetTexture = rt;
            refs.camera.aspect = (float)width / height;
            // Render twice: on the first pass the procedural textures and
            // lights are not uploaded yet and the board comes out black.
            refs.camera.Render();
            refs.camera.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            string dir = Path.Combine(Application.dataPath, "..", "Screenshots");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "scene-1080x2340.png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log("Screenshot saved: " + path);
        }

        static int playFrames;
        public static void CaptureMenu()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            playFrames = 0;
            EditorApplication.update += PlayTick;
            EditorApplication.isPlaying = true;
        }
        static void PlayTick()
        {
            if (!EditorApplication.isPlaying) return;
            if (++playFrames < 90) return;
            EditorApplication.update -= PlayTick;
            string dir = Path.Combine(Application.dataPath, "..", "Screenshots");
            Directory.CreateDirectory(dir);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "menu.png"));
            EditorApplication.delayCall += () =>
            {
                EditorApplication.isPlaying = false;
                EditorApplication.Exit(0);
            };
        }
    }
}
