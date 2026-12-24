using System;
using System.IO;
using System.Linq;
using ArmorRush.Gameplay;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// Renders the car and zombie pictures of the menus from the game's own models. A PNG that is already
    /// in the folder wins, so the Figma art can simply be dropped in under the same name.
    /// </summary>
    internal static class ArtRenderer
    {
        private const string Folder = "Assets/Game/Art/UI/Art";
        private const string CarPath = "Assets/Game/Prefabs/Car.prefab";
        private static readonly Vector3 FromLeft = new Vector3(-0.7f, 0.45f, 0.75f);

        public static void RenderMissing()
        {
            Directory.CreateDirectory(Folder);
            Render("car", CarPath, FromLeft, null);
            Render("zombie", "Assets/Game/Prefabs/Enemy.prefab", new Vector3(-0.3f, 0.2f, -1f),
                "Assets/Game/Art/Models/Mixamo/stickman@Zombie Idle (1).fbx");
            foreach (string car in new[] { LoadoutBuilder.Jeep, LoadoutBuilder.Truck })
                Render("car_" + car, CarPath, FromLeft, null, model => Dress(model, LoadoutBuilder.MachineGun, car));
            foreach (string weapon in new[] { LoadoutBuilder.MachineGun, LoadoutBuilder.Shotgun, LoadoutBuilder.Rocket })
                Render("weapon_" + weapon, CarPath, FromLeft, null, model => LeaveGun(Dress(model, weapon, LoadoutBuilder.Pickup)));
            AssetDatabase.Refresh();
        }

        private static CarKit Dress(GameObject model, string weapon, string car)
        {
            var kit = model.GetComponentInChildren<CarKit>(true);
            kit.Wear(weapon, car, null);
            kit.Apply(_ => 4);
            return kit;
        }

        private static void LeaveGun(CarKit kit)
        {
            foreach (var renderer in kit.transform.root.GetComponentsInChildren<Renderer>(true))
            {
                bool gun = false;
                for (var at = renderer.transform; at != null; at = at.parent) gun |= at.name == "TurretKit";
                renderer.enabled &= gun;
            }
        }

        // Renders in the open scene, far above the road, so the scene's own light and pipeline are used.
        private static void Render(string name, string prefabPath, Vector3 viewFrom, string poseClipPath,
            Action<GameObject> prepare = null)
        {
            string path = $"{Folder}/{name}.png";
            if (File.Exists(path)) return;

            var model = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath),
                new Vector3(0, 500, 0), Quaternion.identity);
            var cameraObject = new GameObject("ArtCamera", typeof(Camera));
            var target = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            try
            {
                foreach (var canvas in model.GetComponentsInChildren<Canvas>(true)) canvas.gameObject.SetActive(false);
                foreach (var particles in model.GetComponentsInChildren<ParticleSystem>(true)) particles.gameObject.SetActive(false);

                // The hero picture shows a half upgraded car.
                foreach (var kit in model.GetComponentsInChildren<CarKit>(true)) kit.Apply(_ => 3);
                prepare?.Invoke(model);

                if (poseClipPath != null)
                {
                    var clip = AssetDatabase.LoadAllAssetsAtPath(poseClipPath).OfType<AnimationClip>()
                        .FirstOrDefault(c => !c.name.StartsWith("__preview"));
                    if (clip != null) clip.SampleAnimation(model, clip.length * 0.3f);
                }

                var bounds = MeshBounds(model);
                var camera = cameraObject.GetComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.magnitude * 0.75f);
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 100f;
                camera.transform.position = bounds.center + viewFrom.normalized * 40f;
                camera.transform.LookAt(bounds.center);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.targetTexture = target;

                // Alpha from two renders on black and on white: independent of what the pipeline writes into it.
                var onBlack = Capture(camera, target, Color.black);
                var onWhite = Capture(camera, target, Color.white);
                for (int i = 0; i < onBlack.Length; i++)
                {
                    float alpha = Mathf.Clamp01(1f - (onWhite[i].r - onBlack[i].r + onWhite[i].g - onBlack[i].g + onWhite[i].b - onBlack[i].b) / 3f);
                    var c = alpha > 0.01f ? onBlack[i] / alpha : Color.clear;
                    c.a = alpha;
                    onBlack[i] = c;
                }

                var picture = new Texture2D(1024, 1024, TextureFormat.RGBA32, false);
                picture.SetPixels(onBlack);
                File.WriteAllBytes(path, picture.EncodeToPNG());
                Object.DestroyImmediate(picture);
            }
            finally
            {
                RenderTexture.active = null;
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(model);
                target.Release();
            }
        }

        private static Color[] Capture(Camera camera, RenderTexture target, Color background)
        {
            camera.backgroundColor = background;
            camera.Render();
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            var pixels = texture.GetPixels();
            Object.DestroyImmediate(texture);
            return pixels;
        }

        // Skinned meshes report loose bounds, so the posed vertices are measured instead.
        private static Bounds MeshBounds(GameObject model)
        {
            Bounds? total = null;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled) continue;

                var bounds = renderer.bounds;
                if (renderer is SkinnedMeshRenderer skinned)
                {
                    var mesh = new Mesh();
                    skinned.BakeMesh(mesh, true);
                    var vertices = mesh.vertices;
                    if (vertices.Length > 0)
                    {
                        bounds = new Bounds(skinned.transform.TransformPoint(vertices[0]), Vector3.zero);
                        foreach (var v in vertices) bounds.Encapsulate(skinned.transform.TransformPoint(v));
                    }
                    Object.DestroyImmediate(mesh);
                }

                if (total == null) total = bounds;
                else { var t = total.Value; t.Encapsulate(bounds); total = t; }
            }

            return total ?? new Bounds(model.transform.position, Vector3.one);
        }
    }
}
