using System.Collections.Generic;
using UnityEngine;

namespace ArmorRush.EditorTools
{
    /// <summary>The bosses and the zombies of the later biomes, in the order of the kinds in the enemy settings.</summary>
    public static partial class ZombieBuilder
    {
        private static readonly string[] Sides = { "Left", "Right" };

        private static IEnumerable<Look> RunLooks()
        {
            yield return new Look
            {
                Name = "Butcher", Skin = Paint.SkinRaw, Shirt = Paint.ShirtDark, Pants = Paint.PantsBrown, Bulk = 1.45f,
                Extra = (s, look) =>
                {
                    // a belly under a blood-stained apron
                    s.Ball("Spine", new Vector3(0f, 0.06f, 0.14f), new Vector3(0.42f, 0.34f, 0.32f), Paint.SkinRaw);
                    s.Box("Spine2", new Vector3(0f, 0f, 0.36f), new Vector3(0.62f, 0.5f, 0.08f), Paint.ShirtWhite);
                    s.Box("Spine", new Vector3(0f, 0f, 0.45f), new Vector3(0.7f, 0.5f, 0.08f), Paint.ShirtWhite);
                    s.Box("Spine", new Vector3(0.14f, 0.08f, 0.5f), new Vector3(0.26f, 0.2f, 0.04f), Paint.Blood, 25f);
                    s.Box("Spine2", new Vector3(-0.16f, 0.02f, 0.41f), new Vector3(0.16f, 0.24f, 0.03f), Paint.Blood, -15f);
                    // chef's cap
                    s.Ball("Head", new Vector3(0f, 0.72f, 0f), new Vector3(0.32f, 0.2f, 0.32f), Paint.Stripe);
                    s.Box("Head", new Vector3(0f, 0.62f, 0f), new Vector3(0.6f, 0.12f, 0.6f), Paint.Blood);
                    // cleaver
                    var hand = s.At("RightHand") + new Vector3(0.12f, 0f, 0f);
                    s.Limb("RightHand", hand + new Vector3(0f, 0f, -0.1f), hand + new Vector3(0f, 0f, 0.3f), 0.05f, 0.05f, Paint.Rust);
                    s.Box("RightHand", hand + new Vector3(0.1f, 0f, 0.62f), new Vector3(0.5f, 0.06f, 0.66f), Paint.Metal, 0f, true);
                    s.Box("RightHand", hand + new Vector3(0.36f, 0f, 0.62f), new Vector3(0.1f, 0.07f, 0.66f), Paint.Blood, 0f, true);
                }
            };
            yield return new Look
            {
                Name = "Runner", Skin = Paint.SkinRaw, Shirt = Paint.Orange, Pants = Paint.ShirtDark, Bulk = 0.72f,
                Extra = (s, look) =>
                {
                    s.Box("Head", new Vector3(0f, 0.52f, 0.02f), new Vector3(0.74f, 0.1f, 0.72f), Paint.Stripe);
                    s.Box("Head", new Vector3(0f, 0.72f, -0.22f), new Vector3(0.12f, 0.12f, 0.5f), Paint.Hair, 0f);
                    s.Box("Spine2", new Vector3(0f, 0.02f, 0.2f), new Vector3(0.26f, 0.26f, 0.05f), Paint.Stripe);
                }
            };
            yield return new Look
            {
                Name = "Armored", Skin = Paint.SkinPale, Shirt = Paint.PantsDenim, Pants = Paint.Iron, Bulk = 1.15f,
                Extra = (s, look) =>
                {
                    s.Ball("Head", new Vector3(0f, 0.6f, -0.02f), new Vector3(0.42f, 0.32f, 0.42f), Paint.Iron);
                    s.Box("Head", new Vector3(0f, 0.62f, 0.38f), new Vector3(0.5f, 0.12f, 0.06f), Paint.ShirtBlue);
                    s.Box("Spine2", new Vector3(0f, 0f, 0.28f), new Vector3(0.52f, 0.46f, 0.1f), Paint.Iron);
                    foreach (string side in Sides)
                        s.Ball(side + "Arm", s.At(side + "Arm") + new Vector3(0f, 0.06f, 0f), Vector3.one * 0.2f, Paint.Iron, true);
                }
            };
            yield return new Look
            {
                Name = "Screamer", Skin = Paint.SkinPale, Shirt = Paint.SkinPurple, Pants = Paint.SkinPurple, Bulk = 0.8f,
                Extra = (s, look) =>
                {
                    // a torn-open jaw and long black hair
                    s.Ball("Head", new Vector3(0f, 0.1f, 0.3f), new Vector3(0.2f, 0.26f, 0.1f), Paint.Mouth);
                    s.Box("Head", new Vector3(0f, 0.27f, 0.38f), new Vector3(0.26f, 0.05f, 0.04f), Paint.Tooth);
                    s.Box("Head", new Vector3(0f, -0.08f, 0.38f), new Vector3(0.22f, 0.05f, 0.04f), Paint.Tooth);
                    s.Ball("Head", new Vector3(0f, 0.6f, -0.08f), new Vector3(0.4f, 0.22f, 0.36f), Paint.Pupil);
                    s.Box("Head", new Vector3(0f, 0.12f, -0.32f), new Vector3(0.7f, 0.95f, 0.14f), Paint.Pupil);
                    foreach (int x in new[] { -1, 1 })
                        s.Box("Head", new Vector3(x * 0.37f, 0.12f, -0.1f), new Vector3(0.12f, 0.9f, 0.34f), Paint.Pupil, x * 6f);
                    s.Limb("Hips", s.At("Hips"), s.At("Hips") + Vector3.down * 0.6f, 0.3f, 0.46f, Paint.SkinPurple);
                }
            };
            yield return new Look
            {
                Name = "SwarmMother", Skin = Paint.SkinPurple, Shirt = Paint.SkinRaw, Pants = Paint.ShirtDark, Bulk = 1.3f,
                Extra = (s, look) =>
                {
                    // small heads push out of a huge belly
                    s.Ball("Spine", new Vector3(0f, 0.1f, 0.2f), new Vector3(0.5f, 0.42f, 0.44f), Paint.SkinRaw);
                    foreach (var at in new[] { new Vector3(-0.22f, 0.22f, 0.52f), new Vector3(0.24f, 0.12f, 0.52f), new Vector3(-0.04f, -0.08f, 0.58f) })
                    {
                        s.Ball("Spine", at, Vector3.one * 0.14f, Paint.Acid);
                        s.Box("Spine", at + new Vector3(-0.05f, 0.03f, 0.13f), new Vector3(0.05f, 0.05f, 0.03f), Paint.Pupil);
                        s.Box("Spine", at + new Vector3(0.05f, 0.03f, 0.13f), new Vector3(0.05f, 0.05f, 0.03f), Paint.Pupil);
                    }
                    for (int i = -1; i <= 1; i++)
                        s.Ball("Spine2", new Vector3(i * 0.24f, 0.14f, -0.3f), Vector3.one * 0.17f, Paint.Acid);
                }
            };
            yield return new Look
            {
                Name = "Swarmling", Skin = Paint.Acid, Shirt = Paint.SkinPurple, Pants = Paint.SkinPurple, Bulk = 0.9f,
                Extra = (s, look) =>
                {
                    s.Ball("Head", new Vector3(0f, 0.4f, 0.32f), new Vector3(0.2f, 0.2f, 0.1f), Paint.Stripe);
                    s.Ball("Head", new Vector3(0f, 0.4f, 0.41f), new Vector3(0.09f, 0.1f, 0.04f), Paint.Blood);
                }
            };
            yield return new Look
            {
                Name = "PlagueQueen", Skin = Paint.SkinTeal, Shirt = Paint.SkinPurple, Pants = Paint.SkinPurple, Bulk = 1.15f,
                Extra = (s, look) =>
                {
                    // a crown, a wide skirt and acid sacs on the back
                    s.Limb("Hips", s.At("Hips") + Vector3.up * 0.1f, s.At("Hips") + Vector3.down * 0.75f, 0.32f, 0.72f, Paint.SkinPurple);
                    s.Limb("Hips", s.At("Hips") + Vector3.down * 0.68f, s.At("Hips") + Vector3.down * 0.8f, 0.71f, 0.76f, Paint.Acid);
                    s.Box("Head", new Vector3(0f, 0.62f, 0f), new Vector3(0.66f, 0.12f, 0.64f), Paint.Helmet);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * Mathf.PI * 2f / 7f + Mathf.PI * 0.5f;
                        var foot = s.At("Head") + new Vector3(Mathf.Cos(a) * 0.29f, 0.64f, Mathf.Sin(a) * 0.28f);
                        s.Limb("Head", foot, foot + new Vector3(Mathf.Cos(a) * 0.08f, 0.34f, Mathf.Sin(a) * 0.08f), 0.07f, 0.005f, Paint.Helmet);
                    }
                    s.Box("Head", new Vector3(0f, 0.1f, -0.3f), new Vector3(0.66f, 0.9f, 0.14f), Paint.Blood);
                    s.Ball("Neck", new Vector3(0f, 0f, 0.14f), new Vector3(0.24f, 0.2f, 0.18f), Paint.Acid);
                    foreach (var at in new[] { new Vector3(-0.28f, 0.2f, -0.3f), new Vector3(0.28f, 0.2f, -0.3f), new Vector3(0f, 0.32f, -0.36f) })
                        s.Ball("Spine2", at, Vector3.one * 0.24f, Paint.Acid);
                }
            };
            yield return new Look
            {
                Name = "IronJaw", Skin = Paint.SkinGrey, Shirt = Paint.Rust, Pants = Paint.Iron, Bulk = 1.55f,
                Extra = (s, look) =>
                {
                    // a steel jaw, bull horns, a plated chest and an exhaust on the back
                    s.Box("Head", new Vector3(0f, 0.08f, 0.24f), new Vector3(0.6f, 0.26f, 0.4f), Paint.Metal);
                    for (int i = -2; i <= 2; i++)
                    {
                        var root = s.At("Head") + new Vector3(i * 0.11f, 0.18f, 0.42f);
                        s.Limb("Head", root, root + Vector3.up * 0.16f, 0.05f, 0.004f, Paint.Tooth);
                    }
                    s.Ball("Head", new Vector3(0f, 0.6f, -0.02f), new Vector3(0.41f, 0.24f, 0.4f), Paint.Iron);
                    foreach (int x in new[] { -1, 1 })
                    {
                        var root = s.At("Head") + new Vector3(x * 0.34f, 0.6f, 0f);
                        var bend = root + new Vector3(x * 0.3f, 0.08f, 0.06f);
                        s.Limb("Head", root, bend, 0.11f, 0.08f, Paint.Tooth);
                        s.Limb("Head", bend, bend + new Vector3(x * 0.06f, 0.32f, 0.16f), 0.08f, 0.005f, Paint.Tooth);
                        s.Limb("Spine2", s.At("Spine2") + new Vector3(x * 0.2f, 0f, -0.36f), s.At("Spine2") + new Vector3(x * 0.26f, 0.72f, -0.46f),
                            0.08f, 0.1f, Paint.Metal);
                    }
                    s.Box("Spine2", new Vector3(0f, 0.02f, 0.36f), new Vector3(0.76f, 0.5f, 0.12f), Paint.Iron);
                    s.Box("Spine2", new Vector3(0f, 0.02f, 0.43f), new Vector3(0.2f, 0.4f, 0.04f), Paint.Orange, 45f);
                    foreach (string side in Sides)
                    {
                        s.Ball(side + "Arm", s.At(side + "Arm") + new Vector3(0f, 0.06f, 0f), Vector3.one * 0.26f, Paint.Iron, true);
                        s.Limb(side + "ForeArm", Vector3.Lerp(s.At(side + "ForeArm"), s.At(side + "Hand"), 0.2f),
                            Vector3.Lerp(s.At(side + "ForeArm"), s.At(side + "Hand"), 0.95f), 0.18f, 0.2f, Paint.Metal);
                    }
                }
            };
        }
    }
}
