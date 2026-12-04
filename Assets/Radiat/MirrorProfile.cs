using UnityEngine;

namespace Radiat
{
    // Cross sections are counter-clockwise as viewed along +Z.
    internal static class MirrorProfile
    {
        static readonly Vector2[] Slanted = {
            new Vector2(-.57f,-1.2f), new Vector2(-.33f,-1.2f),
            new Vector2(.57f,1.2f), new Vector2(.33f,1.2f)
        };
        static readonly Vector2[] Triangle = {
            new Vector2(-.62f,-1.2f), new Vector2(.62f,-1.2f), new Vector2(.0f,1.2f)
        };
        internal static Vector2[] Corners(int style) => style == 2 ? Slanted : Triangle;

        internal static bool Inside(Vector3 p, int style)
        {
            if (Mathf.Abs(p.z) > .35f) return false;
            Vector2[] points = Corners(style);
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 edge = points[(i + 1) % points.Length] - points[i];
                Vector2 offset = (Vector2)p - points[i];
                if (edge.x * offset.y - edge.y * offset.x < 0) return false;
            }
            return true;
        }

        internal static bool Intersect(Vector3 p, Vector3 ray, int style,
            out float enter, out float exit, out Vector3 normal)
        {
            enter = float.NegativeInfinity;
            exit = float.PositiveInfinity;
            normal = Vector3.zero;
            Vector2[] points = Corners(style);
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 edge = points[(i + 1) % points.Length] - points[i];
                Vector3 n = new Vector3(edge.y, -edge.x, 0);
                if (!Clip(p - (Vector3)points[i], ray, n, ref enter, ref exit, ref normal)) return false;
            }
            return Clip(p - Vector3.forward * .35f, ray, Vector3.forward, ref enter, ref exit, ref normal)
                && Clip(p + Vector3.forward * .35f, ray, Vector3.back, ref enter, ref exit, ref normal);
        }

        static bool Clip(Vector3 fromFace, Vector3 ray, Vector3 n, ref float enter, ref float exit, ref Vector3 normal)
        {
            float d = Vector3.Dot(n, fromFace);
            float speed = Vector3.Dot(n, ray);
            if (Mathf.Abs(speed) < .000001f) return d <= 0;
            float contact = -d / speed;
            if (speed < 0 && contact > enter) { enter = contact; normal = n; }
            if (speed > 0) exit = Mathf.Min(exit, contact);
            return enter <= exit;
        }

        static readonly Mesh[] meshes = new Mesh[2];
        internal static Mesh MeshFor(int style)
        {
            int slot = style - 2;
            if (meshes[slot]) return meshes[slot];
            var points = Corners(style);
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            void Face(params Vector3[] face)
            {
                int first = vertices.Count;
                vertices.AddRange(face);
                for (int i = 1; i < face.Length - 1; i++)
                { triangles.Add(first); triangles.Add(first + i); triangles.Add(first + i + 1); }
            }
            int count = points.Length;
            var front = new Vector3[count];
            var back = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 a = points[i], b = points[(i + 1) % count], dz = Vector3.forward * .35f;
                front[count - 1 - i] = a - dz;
                back[i] = a + dz;
                Face(a - dz, b - dz, b + dz, a + dz);
            }
            Face(front); Face(back);
            var mesh = new Mesh {name = style == 2 ? "Slanted mirror" : "Triangular mirror"};
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, vertices.ConvertAll(v => new Vector2(v.x + .65f, v.y / 2.4f + .5f)));
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            meshes[slot] = mesh;
            return mesh;
        }
    }
}
