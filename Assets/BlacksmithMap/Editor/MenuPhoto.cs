using System.IO;
using UnityEditor;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Takes a real picture of the map for the main menu background. The camera is the Scene view, or the
    // object named MenuViewpoint when there is one. The PNG goes to the MenuShots folder, outside Assets.
    public static class MenuPhoto
    {
        const string ViewpointName = "MenuViewpoint";
        const int Width = 3840, Height = 2160;
        const float FieldOfView = 65f;

        [MenuItem("Blacksmith/Menu Photo/Place Viewpoint At Scene View")]
        static void Place()
        {
            var view = SceneView.lastActiveSceneView;
            if (!view) { Debug.LogError("MenuPhoto: open a Scene view first."); return; }

            var point = GameObject.Find(ViewpointName);
            if (!point) point = new GameObject(ViewpointName);
            point.transform.SetPositionAndRotation(view.camera.transform.position, view.camera.transform.rotation);
            Selection.activeGameObject = point;
            Debug.Log("MenuPhoto: MenuViewpoint is at the Scene view. Move it if you want, then take the photo.");
        }

        [MenuItem("Blacksmith/Menu Photo/Take Photo")]
        static void Take()
        {
            var point = GameObject.Find(ViewpointName);
            var view = SceneView.lastActiveSceneView;
            Transform pose = point ? point.transform : view ? view.camera.transform : null;
            if (!pose || !Camera.main) { Debug.LogError("MenuPhoto: needs a Scene view or a MenuViewpoint, and a main camera."); return; }

            // A copy of the game camera, so the picture has the same rendering and effects as the game.
            var copy = Object.Instantiate(Camera.main.gameObject);
            copy.hideFlags = HideFlags.HideAndDontSave;
            foreach (var component in copy.GetComponents<Component>())
            {
                if (component is Transform || component is Camera) continue;
                if (component.GetType().Namespace == "UnityEngine.Rendering.Universal") continue;
                Object.DestroyImmediate(component);
            }

            copy.transform.SetParent(null);
            copy.transform.SetPositionAndRotation(pose.position, pose.rotation);
            var camera = copy.GetComponent<Camera>();
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.fieldOfView = FieldOfView;
            camera.aspect = Width / (float)Height;

            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = target;
            camera.Render();

            RenderTexture.active = target;
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            picture.Apply();
            RenderTexture.active = null;

            string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "MenuShots");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, $"menu_photo_{System.DateTime.Now:HHmmss}.png");
            File.WriteAllBytes(path, picture.EncodeToPNG());

            Object.DestroyImmediate(copy);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(picture);
            Debug.Log($"MenuPhoto: saved {path}");
            EditorUtility.RevealInFinder(path);
        }
    }
}
