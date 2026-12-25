using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArmorRush.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// Builds low-poly zombies on the skeleton of the existing enemy, so its animations and collider stay.
    /// Every part is rigidly bound to one bone. Parts are laid out in the bind pose, in units of the
    /// hips-to-head distance: x towards the character's right, y up, z forward.
    /// </summary>
    public static partial class ZombieBuilder
    {
        private const string PrefabPath = "Assets/Game/Prefabs/Enemy.prefab";
        private const string Folder = "Assets/Game/Art/Models/Zombies";
        private const string PalettePath = "Assets/Game/Art/Textures/zombie_palette.png";
        private const string MaterialPath = "Assets/Game/Art/Materials/Zombie.mat";

        private enum Paint
        {
            SkinGreen, SkinGrey, SkinTeal, SkinViolet, ShirtBlue, ShirtRed, ShirtWhite, ShirtDark,
            PantsBrown, PantsDenim, PantsKhaki, Shoe, Hair, HairOrange, Eye, Pupil,
            Mouth, Tooth, Helmet, Armor, Metal, Wound, Claw, Stripe,
            SkinRaw, SkinPale, SkinPurple, Acid, Orange, Blood, Rust, Iron
        }

        private static readonly string[] Hex =
        {
            "8FC74F", "A9BA8C", "5FAE8E", "9B86BE", "3D74C9", "C9453F", "E4DFD2", "3A3F55",
            "7A5236", "3C4A78", "9A8C5A", "2C2630", "4A3020", "E8742A", "FFF27A", "16121C",
            "4B1420", "F3EDD8", "FFC22E", "57606F", "B9C2CF", "9E2F3C", "D9D2A8", "F2F2EA",
            "D98873", "C9DBD6", "A86FC4", "9BFF3D", "FF8A2B", "8E1B2A", "A3532C", "2F3540"
        };

        private const int Columns = 8;

        private class Look
        {
            public string Name;
            public Paint Skin, Shirt, Pants;
            public float Bulk = 1f;
            public Action<Sculpt, Look> Extra;
        }

        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            var palette = ModelBuilder.ImportPalette(WritePalette());
            var material = ModelBuilder.LitMaterial(MaterialPath, palette);
            // A little light of their own: in the tunnel and the burning city they would melt into the road.
            material.SetTexture("_EmissionMap", palette);
            material.SetColor("_EmissionColor", Color.white * 0.4f);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // URP drops _EMISSION without an emissive flag

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var body = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "stickman");
                var original = body.sharedMesh;
                var meshes = Looks().Concat(RunLooks()).Select(look => SaveMesh(Create(body, look), look.Name)).ToArray();

                // the new bodies are bulkier than the imported one; widen the culling bounds, once
                if (!AssetDatabase.GetAssetPath(original).StartsWith(Folder))
                {
                    var bounds = body.localBounds;
                    bounds.extents = Vector3.one * Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z) * 1.3f;
                    body.localBounds = bounds;
                }

                body.sharedMesh = meshes[0];
                body.sharedMaterials = new[] { material };

                var enemy = root.GetComponent<Enemy>();
                var skin = root.TryGetComponent(out EnemySkin existing) ? existing : root.AddComponent<EnemySkin>();
                UIKit.Set(skin, "body", body);
                UIKit.Set(skin, "variants", meshes.Cast<Object>().ToArray());
                UIKit.Set(enemy, "skin", skin);
                LightenHealthBar(root.GetComponentInChildren<HealthView>(true));

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // The bar is only looked at: no touches, no screen scaling, and the slider moves its fill while disabled too.
        // Enabled, each of these registers itself anew (and allocates) for every zombie that is hit or put away.
        private static void LightenHealthBar(HealthView bar)
        {
            var canvas = bar.GetComponentInParent<Canvas>(true);
            if (canvas.TryGetComponent(out GraphicRaycaster raycaster)) Object.DestroyImmediate(raycaster);
            if (canvas.TryGetComponent(out CanvasScaler scaler)) Object.DestroyImmediate(scaler);
            bar.GetComponentInChildren<Slider>(true).enabled = false;
        }

        private static IEnumerable<Look> Looks()
        {
            yield return new Look
            {
                Name = "Walker", Skin = Paint.SkinGreen, Shirt = Paint.ShirtWhite, Pants = Paint.PantsBrown,
                Extra = (s, look) =>
                {
                    s.Ball("Head", new Vector3(0f, 0.68f, -0.02f), new Vector3(0.28f, 0.12f, 0.28f), Paint.Hair);
                    s.Box("Head", new Vector3(0.1f, 0.8f, 0.04f), new Vector3(0.07f, 0.22f, 0.07f), Paint.Hair, 25f);
                    s.Box("Head", new Vector3(-0.08f, 0.78f, -0.08f), new Vector3(0.07f, 0.18f, 0.07f), Paint.Hair, -30f);
                }
            };
            yield return new Look
            {
                Name = "Worker", Skin = Paint.SkinGrey, Shirt = Paint.ShirtRed, Pants = Paint.PantsDenim,
                Extra = (s, look) =>
                {
                    s.Ball("Head", new Vector3(0f, 0.65f, 0f), new Vector3(0.38f, 0.24f, 0.38f), Paint.Helmet);
                    s.Box("Head", new Vector3(0f, 0.56f, 0.05f), new Vector3(0.82f, 0.06f, 0.86f), Paint.Helmet);
                    s.Box("Spine2", new Vector3(-0.2f, 0.02f, 0.27f), new Vector3(0.09f, 0.5f, 0.04f), Paint.Stripe);
                    s.Box("Spine2", new Vector3(0.2f, 0.02f, 0.27f), new Vector3(0.09f, 0.5f, 0.04f), Paint.Stripe);
                }
            };
            yield return new Look
            {
                Name = "Punk", Skin = Paint.SkinTeal, Shirt = Paint.ShirtBlue, Pants = Paint.PantsKhaki, Bulk = 0.9f,
                Extra = (s, look) =>
                {
                    for (int i = 0; i < 5; i++)
                    {
                        float z = 0.24f - i * 0.13f;
                        s.Box("Head", new Vector3(0f, 0.78f - Mathf.Abs(i - 1.5f) * 0.045f, z), new Vector3(0.1f, 0.3f, 0.12f),
                            Paint.HairOrange);
                    }
                    s.Box("Spine2", new Vector3(0.12f, -0.05f, 0.27f), new Vector3(0.18f, 0.2f, 0.03f), Paint.Wound, 20f);
                }
            };
            yield return new Look
            {
                Name = "Brute", Skin = Paint.SkinViolet, Shirt = Paint.ShirtDark, Pants = Paint.PantsDenim, Bulk = 1.35f,
                Extra = (s, look) =>
                {
                    s.Box("Spine2", new Vector3(0f, 0.04f, 0.31f), new Vector3(0.62f, 0.46f, 0.1f), Paint.Armor);
                    s.Box("Spine2", new Vector3(0f, 0.04f, -0.31f), new Vector3(0.62f, 0.46f, 0.1f), Paint.Armor);
                    foreach (var side in new[] { "Left", "Right" })
                    {
                        var shoulder = s.At(side + "Arm");
                        s.Ball(side + "Arm", shoulder + new Vector3(0f, 0.07f, 0f), Vector3.one * 0.22f, Paint.Armor, true);
                        s.Limb(side + "Arm", shoulder + new Vector3(0f, 0.2f, 0f), shoulder + new Vector3(0f, 0.46f, 0f),
                            0.07f, 0.005f, Paint.Metal);
                    }
                    s.Box("Head", new Vector3(0f, 0.6f, 0.26f), new Vector3(0.5f, 0.09f, 0.1f), Paint.Armor);
                }
            };
            yield return new Look
            {
                Name = "Exploder", Skin = Paint.SkinGreen, Shirt = Paint.ShirtRed, Pants = Paint.PantsKhaki, Bulk = 1.1f,
                Extra = (s, look) =>
                {
                    // a belt of dynamite across the chest, with a lit fuse
                    for (int i = -1; i <= 1; i++)
                        s.Box("Spine2", new Vector3(i * 0.15f, 0.02f, 0.34f), new Vector3(0.09f, 0.4f, 0.09f), Paint.Wound);
                    s.Box("Spine2", new Vector3(0f, 0.02f, 0.4f), new Vector3(0.52f, 0.07f, 0.04f), Paint.Metal);
                    s.Ball("Spine2", new Vector3(0f, 0.27f, 0.34f), Vector3.one * 0.07f, Paint.Eye);
                }
            };
            yield return new Look
            {
                Name = "Spitter", Skin = Paint.SkinTeal, Shirt = Paint.ShirtDark, Pants = Paint.PantsDenim, Bulk = 0.95f,
                Extra = (s, look) =>
                {
                    // a swollen acid sac on the throat and a gaping mouth
                    s.Ball("Neck", new Vector3(0f, -0.02f, 0.1f), new Vector3(0.18f, 0.16f, 0.16f), Paint.Eye);
                    s.Box("Head", new Vector3(0f, 0.1f, 0.33f), new Vector3(0.3f, 0.14f, 0.04f), Paint.Mouth);
                }
            };
        }

        private static Mesh Create(SkinnedMeshRenderer body, Look look)
        {
            var s = new Sculpt(body);
            float bulk = look.Bulk;

            // trunk
            s.Box("Hips", s.At("Hips") + new Vector3(0f, -0.02f, 0f), new Vector3(0.5f * bulk, 0.26f, 0.36f * bulk),
                look.Pants, 0f, true);
            s.Box("Hips", s.At("Hips") + new Vector3(0f, 0.11f, 0f), new Vector3(0.52f * bulk, 0.07f, 0.38f * bulk),
                Paint.Shoe, 0f, true);
            s.Limb("Spine", s.At("Spine") + Vector3.down * 0.04f, s.At("Spine1") + Vector3.up * 0.04f,
                0.23f * bulk, 0.26f * bulk, look.Shirt, 0.72f);
            s.Limb("Spine1", s.At("Spine1"), s.At("Spine2") + Vector3.up * 0.02f, 0.26f * bulk, 0.33f * bulk, look.Shirt, 0.72f);
            s.Limb("Spine2", s.At("Spine2"), s.At("Neck") + Vector3.up * 0.02f, 0.33f * bulk, 0.2f * bulk, look.Shirt, 0.72f);
            s.Limb("Neck", s.At("Neck") + Vector3.down * 0.03f, s.At("Head") + Vector3.up * 0.08f, 0.11f, 0.11f, look.Skin);

            // an oversized head reads well from the high camera
            var head = s.At("Head");
            s.Ball("Head", head + new Vector3(0f, 0.34f, 0.02f), new Vector3(0.36f, 0.35f, 0.34f), look.Skin, true);
            s.Box("Head", head + new Vector3(0f, 0.12f, 0.12f), new Vector3(0.4f, 0.16f, 0.34f), look.Skin, 0f, true);
            s.Ball("Head", head + new Vector3(-0.14f, 0.38f, 0.31f), new Vector3(0.11f, 0.11f, 0.07f), Paint.Eye, true);
            s.Ball("Head", head + new Vector3(0.15f, 0.37f, 0.31f), new Vector3(0.08f, 0.08f, 0.06f), Paint.Eye, true);
            s.Box("Head", head + new Vector3(-0.13f, 0.37f, 0.38f), new Vector3(0.04f, 0.045f, 0.03f), Paint.Pupil, 0f, true);
            s.Box("Head", head + new Vector3(0.14f, 0.37f, 0.37f), new Vector3(0.035f, 0.04f, 0.03f), Paint.Pupil, 0f, true);
            s.Box("Head", head + new Vector3(-0.14f, 0.5f, 0.31f), new Vector3(0.22f, 0.05f, 0.08f), Paint.Pupil, -18f, true);
            s.Box("Head", head + new Vector3(0.15f, 0.49f, 0.31f), new Vector3(0.2f, 0.05f, 0.08f), Paint.Pupil, 18f, true);
            s.Box("Head", head + new Vector3(0.01f, 0.15f, 0.295f), new Vector3(0.27f, 0.1f, 0.03f), Paint.Mouth, 6f, true);
            s.Box("Head", head + new Vector3(-0.07f, 0.18f, 0.31f), new Vector3(0.05f, 0.06f, 0.02f), Paint.Tooth, 0f, true);
            s.Box("Head", head + new Vector3(0.08f, 0.13f, 0.31f), new Vector3(0.045f, 0.05f, 0.02f), Paint.Tooth, 0f, true);

            foreach (var side in new[] { "Left", "Right" })
            {
                var arm = s.At(side + "Arm");
                var elbow = s.At(side + "ForeArm");
                var hand = s.At(side + "Hand");
                var outward = (hand - elbow).normalized;
                var sleeve = Vector3.Lerp(arm, elbow, side == "Left" ? 0.95f : 0.55f);

                s.Ball(side + "Arm", arm, Vector3.one * 0.14f * bulk, look.Shirt, true);
                s.Limb(side + "Arm", arm, sleeve, 0.13f * bulk, 0.11f * bulk, look.Shirt);
                s.Limb(side + "Arm", sleeve, elbow, 0.09f * bulk, 0.085f * bulk, look.Skin);
                s.Ball(side + "ForeArm", elbow, Vector3.one * 0.09f * bulk, look.Skin, true);
                s.Limb(side + "ForeArm", elbow, hand, 0.09f * bulk, 0.075f * bulk, look.Skin);
                s.Ball(side + "Hand", hand + outward * 0.09f, Vector3.one * 0.12f * bulk, look.Skin, true);
                var across = Vector3.Cross(outward, Vector3.up).normalized;
                for (int claw = -1; claw <= 1; claw++)
                {
                    var from = hand + outward * 0.15f + across * claw * 0.065f;
                    s.Limb(side + "Hand", from, from + outward * 0.14f, 0.035f, 0.004f, Paint.Claw);
                }

                var hip = s.At(side + "UpLeg");
                var knee = s.At(side + "Leg");
                var foot = s.At(side + "Foot");
                var torn = Vector3.Lerp(knee, foot, side == "Left" ? 0.25f : 0.8f);

                s.Limb(side + "UpLeg", hip, knee, 0.17f * bulk, 0.12f * bulk, look.Pants);
                s.Ball(side + "Leg", knee, Vector3.one * 0.12f * bulk, look.Pants, true);
                s.Limb(side + "Leg", knee, torn, 0.12f * bulk, 0.11f * bulk, look.Pants);
                s.Limb(side + "Leg", torn, foot, 0.075f * bulk, 0.07f * bulk, look.Skin);
                s.Box(side + "Foot", new Vector3(foot.x, foot.y - 0.04f, foot.z + 0.09f), new Vector3(0.22f, 0.16f, 0.38f),
                    Paint.Shoe, 0f, true);
            }

            look.Extra(s, look);
            return s.ToMesh();
        }

        private static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = $"{Folder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            mesh.name = name;
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, existing);
            return existing;
        }

        private static string WritePalette()
        {
            const int cell = 8;
            int rows = (Hex.Length + Columns - 1) / Columns;
            var texture = new Texture2D(Columns * cell, rows * cell, TextureFormat.RGB24, false);
            for (int y = 0; y < texture.height; y++)
            {
                for (int x = 0; x < texture.width; x++)
                {
                    int index = (rows - 1 - y / cell) * Columns + x / cell;
                    texture.SetPixel(x, y, UIKit.Hex(Hex[Mathf.Min(index, Hex.Length - 1)]));
                }
            }

            File.WriteAllBytes(PalettePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            return PalettePath;
        }

        /// <summary>Collects flat shaded solids, each bound to one bone of the skeleton.</summary>
        private class Sculpt
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Vector2> _uv = new List<Vector2>();
            private readonly List<BoneWeight> _weights = new List<BoneWeight>();
            private readonly List<int> _triangles = new List<int>();
            private readonly Transform[] _bones;
            private readonly Matrix4x4[] _bindposes;
            private readonly Vector3 _origin, _right, _up, _forward;
            private readonly float _unit;

            public Sculpt(SkinnedMeshRenderer body)
            {
                _bones = body.bones;
                var original = body.sharedMesh;
                // the generated meshes share the bind poses of the imported one, which makes a rebuild safe
                _bindposes = original.bindposes;

                _origin = Bind("Hips");
                var spine = Bind("Head") - _origin;
                _unit = spine.magnitude;
                _up = spine.normalized;
                _right = Vector3.ProjectOnPlane(Bind("RightArm") - Bind("LeftArm"), _up).normalized;
                _forward = Vector3.Cross(_up, _right).normalized;
                var toes = Bind("LeftToeBase") - Bind("LeftFoot");
                if (Vector3.Dot(_forward, toes) < 0f) _forward = -_forward;
            }

            private int Index(string bone)
            {
                for (int i = 0; i < _bones.Length; i++)
                {
                    if (_bones[i].name == "mixamorig:" + bone) return i;
                }

                throw new InvalidOperationException($"The enemy skeleton has no bone {bone}.");
            }

            private Vector3 Bind(string bone) => _bindposes[Index(bone)].inverse.MultiplyPoint3x4(Vector3.zero);

            /// <summary>Where a bone sits, relative to the hips.</summary>
            public Vector3 At(string bone)
            {
                var offset = (Bind(bone) - _origin) / _unit;
                return new Vector3(Vector3.Dot(offset, _right), Vector3.Dot(offset, _up), Vector3.Dot(offset, _forward));
            }

            // Head parts are placed relative to the head bone when they are not given in body space.
            private Vector3 Place(string bone, Vector3 point, bool bodySpace) => bodySpace ? point : At(bone) + point;

            public void Box(string bone, Vector3 center, Vector3 size, Paint paint, float roll = 0f, bool bodySpace = false)
            {
                center = Place(bone, center, bodySpace);
                var rotation = Quaternion.Euler(0f, 0f, roll);
                var points = new List<Vector3>();
                // two crossed insets give every box a bevelled, toy like edge
                foreach (var inset in new[] { new Vector3(1f, 0.78f, 0.78f), new Vector3(0.78f, 1f, 0.78f), new Vector3(0.78f, 0.78f, 1f) })
                {
                    var h = Vector3.Scale(size * 0.5f, inset);
                    for (int i = 0; i < 8; i++)
                        points.Add(center + rotation * new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z));
                }

                Hull(bone, points, paint);
            }

            public void Ball(string bone, Vector3 center, Vector3 radius, Paint paint, bool bodySpace = false)
            {
                center = Place(bone, center, bodySpace);
                const int sides = 10;
                var rings = new List<Vector3[]>();
                foreach (var latitude in new[] { -90f, -55f, -18f, 18f, 55f, 90f })
                {
                    float c = Mathf.Cos(latitude * Mathf.Deg2Rad), y = Mathf.Sin(latitude * Mathf.Deg2Rad);
                    rings.Add(Enumerable.Range(0, sides).Select(i =>
                    {
                        float a = i * Mathf.PI * 2f / sides;
                        return center + Vector3.Scale(new Vector3(Mathf.Cos(a) * c, y, Mathf.Sin(a) * c), radius);
                    }).ToArray());
                }

                Loft(bone, rings, center, paint);
            }

            /// <summary>A tapered, many sided limb between two points in body space.</summary>
            public void Limb(string bone, Vector3 from, Vector3 to, float fromRadius, float toRadius, Paint paint, float depth = 1f)
            {
                const int sides = 8;
                var axis = (to - from).normalized;
                var side = Vector3.Cross(axis, Mathf.Abs(axis.z) < 0.9f ? Vector3.forward : Vector3.up).normalized;
                var other = Vector3.Cross(axis, side);
                Vector3[] Ring(Vector3 center, float radius) => Enumerable.Range(0, sides).Select(i =>
                {
                    float a = i * Mathf.PI * 2f / sides;
                    var offset = (side * Mathf.Cos(a) + other * Mathf.Sin(a)) * radius;
                    offset.z *= depth;
                    return center + offset;
                }).ToArray();

                var rings = new List<Vector3[]>
                    { Ring(from, 0.001f), Ring(from, fromRadius), Ring(to, toRadius), Ring(to, 0.001f) };
                Loft(bone, rings, (from + to) * 0.5f, paint);
            }

            private void Loft(string bone, List<Vector3[]> rings, Vector3 inside, Paint paint)
            {
                for (int r = 0; r + 1 < rings.Count; r++)
                {
                    int n = rings[r].Length;
                    for (int i = 0; i < n; i++)
                    {
                        Triangle(bone, rings[r][i], rings[r][(i + 1) % n], rings[r + 1][(i + 1) % n], inside, paint);
                        Triangle(bone, rings[r][i], rings[r + 1][(i + 1) % n], rings[r + 1][i], inside, paint);
                    }
                }
            }

            // Convex hull by brute force: the sets are tiny (24 points).
            private void Hull(string bone, List<Vector3> points, Paint paint)
            {
                var inside = points.Aggregate(Vector3.zero, (a, b) => a + b) / points.Count;
                var done = new List<Plane>();
                for (int a = 0; a < points.Count; a++)
                for (int b = a + 1; b < points.Count; b++)
                for (int c = b + 1; c < points.Count; c++)
                {
                    var normal = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
                    if (normal.sqrMagnitude < 1e-10f) continue;
                    normal.Normalize();
                    if (Vector3.Dot(normal, points[a] - inside) < 0f) normal = -normal;
                    var plane = new Plane(normal, points[a]);
                    if (points.Any(p => plane.GetDistanceToPoint(p) > 1e-4f)) continue;
                    if (done.Any(p => Vector3.Dot(p.normal, normal) > 0.9999f)) continue;
                    done.Add(plane);

                    var face = points.Where(p => Mathf.Abs(plane.GetDistanceToPoint(p)) <= 1e-4f).ToList();
                    var middle = face.Aggregate(Vector3.zero, (x, y) => x + y) / face.Count;
                    var u = (face[0] - middle).normalized;
                    var v = Vector3.Cross(normal, u);
                    var ordered = face.OrderBy(p => Mathf.Atan2(Vector3.Dot(p - middle, v), Vector3.Dot(p - middle, u))).ToList();
                    for (int i = 1; i + 1 < ordered.Count; i++)
                        Triangle(bone, ordered[0], ordered[i], ordered[i + 1], inside, paint);
                }
            }

            private void Triangle(string bone, Vector3 a, Vector3 b, Vector3 c, Vector3 inside, Paint paint)
            {
                Vector3 pa = ToMeshSpace(a), pb = ToMeshSpace(b), pc = ToMeshSpace(c), center = ToMeshSpace(inside);
                var normal = Vector3.Cross(pb - pa, pc - pa);
                if (normal.sqrMagnitude < 1e-16f) return;
                if (Vector3.Dot(normal, (pa + pb + pc) / 3f - center) < 0f) (pb, pc) = (pc, pb);

                int index = (int)paint;
                int rows = (Hex.Length + Columns - 1) / Columns;
                var uv = new Vector2((index % Columns + 0.5f) / Columns, 1f - (index / Columns + 0.5f) / rows);
                var weight = new BoneWeight { boneIndex0 = Index(bone), weight0 = 1f };
                foreach (var point in new[] { pa, pb, pc })
                {
                    _triangles.Add(_vertices.Count);
                    _vertices.Add(point);
                    _uv.Add(uv);
                    _weights.Add(weight);
                }
            }

            private Vector3 ToMeshSpace(Vector3 p) => _origin + (_right * p.x + _up * p.y + _forward * p.z) * _unit;

            public Mesh ToMesh()
            {
                var mesh = new Mesh();
                mesh.SetVertices(_vertices);
                mesh.SetUVs(0, _uv);
                mesh.SetTriangles(_triangles, 0);
                mesh.boneWeights = _weights.ToArray();
                mesh.bindposes = _bindposes;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
