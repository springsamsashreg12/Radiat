using UnityEngine;

namespace Radiat
{
    internal static class DecorView
    {
        internal static readonly string[] Names = { "SupportTower", "SafetyRailing", "IndustrialRamp", "Floodlight" };

        static Mesh boxMesh;

        static Mesh BoxMesh()
        {
            if (boxMesh) return boxMesh;
            var vertices = new Vector3[24];
            var triangles = new int[36];
            var uv = new Vector2[24];
            Vector3[] normals = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left, Vector3.up, Vector3.down };
            for (int face = 0; face < normals.Length; face++)
            {
                Vector3 n = normals[face];
                Vector3 u = Vector3.Cross(Mathf.Abs(n.y) > .5f ? Vector3.forward : Vector3.up, n) * .5f;
                Vector3 v = Vector3.Cross(n, u);
                int i = 4 * face, t = 6 * face;
                vertices[i] = n * .5f - u - v;
                vertices[i + 1] = n * .5f + u - v;
                vertices[i + 2] = n * .5f + u + v;
                vertices[i + 3] = n * .5f - u + v;
                uv[i] = Vector2.zero;
                uv[i + 1] = Vector2.right;
                uv[i + 2] = Vector2.one;
                uv[i + 3] = Vector2.up;
                triangles[t] = i;
                triangles[t + 1] = i + 1;
                triangles[t + 2] = i + 2;
                triangles[t + 3] = i;
                triangles[t + 4] = i + 2;
                triangles[t + 5] = i + 3;
            }
            boxMesh = new Mesh { name = "Decor panels and braces", vertices = vertices, uv = uv, triangles = triangles };
            boxMesh.RecalculateNormals();
            return boxMesh;
        }

        internal static Vector3 Extent(int style)
        {
            switch (style)
            {
                case 0: return new Vector3(.52f, 1.1f, .42f);
                case 1: return new Vector3(1.02f, .65f, .3f);
                case 2: return new Vector3(1.02f, .53f, .75f);
                default: return new Vector3(.67f, 1.18f, .33f);
            }
        }

        internal static Light[] Build(Transform target, int style, Material metal)
        {
            var root = new GameObject(Names[style]).transform;
            root.SetParent(target, false);
            var lights = new System.Collections.Generic.List<Light>(2);
            Color dark = new Color(.25f, .31f, .29f), steel = new Color(.5f, .56f, .52f);
            Color yellow = new Color(.87f, .65f, .19f), green = new Color(.55f, .95f, .35f);
            var texture = Resources.Load<Texture2D>("Radiat/Surfaces/Metal");
            void Part(string name, Vector3 center, Vector3 size, Color color, float angle = 0, bool luminous = false)
            {
                var piece = new GameObject(name);
                piece.transform.SetParent(root, false);
                piece.transform.localPosition = center;
                piece.transform.localScale = size;
                piece.transform.localRotation = Quaternion.Euler(0, 0, angle);
                piece.AddComponent<MeshFilter>().sharedMesh = BoxMesh();
                var renderer = piece.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = metal;
                var properties = new MaterialPropertyBlock();
                properties.SetColor("_BaseColor", color);
                properties.SetColor("_Color", color);
                if (texture && !luminous)
                {
                    properties.SetTexture("_BaseMap", texture);
                    properties.SetTexture("_MainTex", texture);
                }
                if (luminous) properties.SetColor("_EmissionColor", color * .6f);
                renderer.SetPropertyBlock(properties);
            }
            void Bar(Vector2 a, Vector2 b, float depth, float thickness)
            {
                Vector2 midpoint = (a + b) / 2;
                Vector2 axis = b - a;
                Part("Metal brace", new Vector3(midpoint.x, midpoint.y, depth),
                    new Vector3(axis.magnitude + thickness, thickness, thickness), steel,
                    Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg);
            }

            switch (style)
            {
                case 0:
                    Part("Base", new Vector3(0, -1.01f), new Vector3(1, .17f, .8f), dark);
                    Part("Top", new Vector3(0, 1.02f), new Vector3(.48f, .12f, .46f), dark);
                    foreach (float depth in new[] { -.24f, .24f })
                    {
                        Bar(new Vector2(-.39f, -.94f), new Vector2(-.2f, 1), depth, .08f);
                        Bar(new Vector2(.39f, -.94f), new Vector2(.2f, 1), depth, .08f);
                        for (int i = 0; i < 3; i++)
                        {
                            float y = -.91f + i * .62f, w = .36f - i * .053f;
                            Bar(new Vector2(-w, y), new Vector2(w - .05f, y + .62f), depth, .06f);
                            Bar(new Vector2(w, y), new Vector2(-w + .05f, y + .62f), depth, .06f);
                        }
                    }
                    break;
                case 1:
                    foreach (float x in new[] { -.91f, .91f })
                    {
                        Part("Foot", new Vector3(x, -.57f), new Vector3(.24f, .15f, .58f), dark);
                        Bar(new Vector2(x, -.53f), new Vector2(x, .53f), 0, .105f);
                    }
                    foreach (float y in new[] { -.33f, .1f, .53f })
                        Bar(new Vector2(-.91f, y), new Vector2(.91f, y), 0, .085f);
                    break;
                case 2:
                    Part("Chassis", new Vector3(0, -.27f), new Vector3(2, .4f, 1.3f), dark);
                    Part("Deck", new Vector3(0, .04f), new Vector3(1.94f, .72f, 1.3f), steel, 8);
                    for (int i = 0; i < 8; i++)
                    {
                        float x = -.8f + i * .228f;
                        Part("Hazard stripe", new Vector3(x, -.24f + x * .14f, -.666f),
                            new Vector3(.11f, .16f, .025f), yellow, -29);
                    }
                    break;
                default:
                    Part("Base", new Vector3(0, -1.08f), new Vector3(.72f, .16f, .61f), dark);
                    Bar(new Vector2(0, -1), new Vector2(0, .82f), 0, .11f);
                    Bar(new Vector2(-.44f, .7f), new Vector2(.44f, .7f), 0, .09f);
                    Part("Service housing", new Vector3(0, -.37f, -.005f), new Vector3(.24f, .35f, .23f), dark);
                    foreach (float x in new[] { -.37f, .37f })
                    {
                        float tilt = x < 0 ? 9 : -9;
                        Part("Rear shell", new Vector3(x, .82f, 0), new Vector3(.61f, .47f, .47f), dark, tilt);
                        Part("Cast rim", new Vector3(x, .82f, -.247f), new Vector3(.59f, .43f, .08f), steel, tilt);
                        Part("Recess", new Vector3(x, .82f, -.294f), new Vector3(.51f, .34f, .04f), dark, tilt);
                        Part("Frosted glass", new Vector3(x, .82f, -.322f), new Vector3(.44f, .25f, .03f), green, tilt, true);
                        Part("Weather hood", new Vector3(x, 1.031f, -.293f), new Vector3(.62f, .075f, .22f), dark, tilt);
                        for (int j = -1; j <= 1; j++)
                            Part("Guard", new Vector3(x + j * .14f, .82f, -.346f), new Vector3(.026f, .26f, .03f), steel, tilt);
                        var light = new GameObject("Lens beam").AddComponent<Light>();
                        light.transform.SetParent(root, false);
                        light.transform.localPosition = new Vector3(x, .67f, -1.35f);
                        light.transform.localRotation = Quaternion.LookRotation(new Vector3(x, -.82f, .55f));
                        light.type = LightType.Spot;
                        light.color = new Color(.82f, 1f, .58f);
                        light.range = 5f;
                        lights.Add(light);
                    }
                    break;
            }
            return lights.ToArray();
        }
    }
}
