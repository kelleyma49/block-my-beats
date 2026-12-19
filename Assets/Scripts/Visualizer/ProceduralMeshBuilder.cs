using System.Collections.Generic;
using UnityEngine;

namespace Lumines.Visualizer
{
    /// <summary>
    /// Procedural 3D mesh generator for distinctive per-level block silhouettes,
    /// special block emblems, and 3D background visualization primitives.
    /// </summary>
    public static class ProceduralMeshBuilder
    {
        public enum BlockShapeStyle
        {
            BeveledCube = 0,     // Level 1: Neon Pulse - sleek chamfered arcade block
            CrystalFaceted = 1,  // Level 2: Crystal Drift - faceted gem block
            OctagonalPlate = 2,  // Level 3: Cyber Forge - industrial chamfered hex/octa plate
            SteppedMonolith = 3  // Level 4: Solaris Void - architectural tiered block
        }

        public static Mesh BuildBlockMesh(BlockShapeStyle style, string meshName = null)
        {
            return style switch
            {
                BlockShapeStyle.BeveledCube => BuildBeveledBox(0.90f, 0.90f, 0.65f, 0.11f, meshName ?? "Block_BeveledCube"),
                BlockShapeStyle.CrystalFaceted => BuildBeveledBox(0.92f, 0.92f, 0.72f, 0.24f, meshName ?? "Block_CrystalFaceted"),
                BlockShapeStyle.OctagonalPlate => BuildExtrudedOctagon(0.47f, 0.58f, meshName ?? "Block_OctagonalPlate"),
                BlockShapeStyle.SteppedMonolith => BuildSteppedBlock(0.92f, 0.66f, meshName ?? "Block_SteppedMonolith"),
                _ => BuildBeveledBox(0.90f, 0.90f, 0.65f, 0.11f, "Block_Default")
            };
        }

        /// <summary>
        /// Builds a crisp chamfered / beveled 3D box with flat-shaded facets for sharp specular highlights.
        /// </summary>
        public static Mesh BuildBeveledBox(float width, float height, float depth, float bevel, string name = "BeveledBox")
        {
            float hx = width * 0.5f;
            float hy = height * 0.5f;
            float hz = depth * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(hx, Mathf.Min(hy, hz)) * 0.65f);

            // Create a 3-layer extruded chamfered profile along Z: front face (smaller), mid ring (full), back face (smaller)
            Vector2[] outerRing = BuildChamferedRect2D(hx, hy, b);
            Vector2[] innerRing = BuildChamferedRect2D(hx - b * 0.85f, hy - b * 0.85f, b * 0.5f);

            var verts = new List<Vector3>();
            var tris = new List<int>();
            int n = outerRing.Length;

            // Front cap (-Z faces camera in Unity when camera is at -Z looking +Z)
            AddPolygonCap(verts, tris, innerRing, -hz, flipWinding: false);
            // Back cap (+Z)
            AddPolygonCap(verts, tris, innerRing, +hz, flipWinding: true);

            // Front bevel ring: inner(-hz) -> outer(-hz + b)
            AddLoftStrip(verts, tris, innerRing, -hz, outerRing, -hz + b);
            // Middle body ring: outer(-hz + b) -> outer(+hz - b)
            AddLoftStrip(verts, tris, outerRing, -hz + b, outerRing, +hz - b);
            // Back bevel ring: outer(+hz - b) -> inner(+hz)
            AddLoftStrip(verts, tris, outerRing, +hz - b, innerRing, +hz);

            return FinalizeFlatMesh(verts, tris, name);
        }

        /// <summary>
        /// Builds a chunky industrial octagonal block with beveled front/back rims.
        /// </summary>
        public static Mesh BuildExtrudedOctagon(float radius, float depth, string name = "OctagonalPlate")
        {
            float hz = depth * 0.5f;
            Vector2[] outer = BuildRegularPolygon2D(8, radius, Mathf.PI / 8f);
            Vector2[] inner = BuildRegularPolygon2D(8, radius * 0.78f, Mathf.PI / 8f);

            var verts = new List<Vector3>();
            var tris = new List<int>();

            AddPolygonCap(verts, tris, inner, -hz, flipWinding: false);
            AddPolygonCap(verts, tris, inner, +hz, flipWinding: true);
            AddLoftStrip(verts, tris, inner, -hz, outer, -hz + depth * 0.22f);
            AddLoftStrip(verts, tris, outer, -hz + depth * 0.22f, outer, +hz - depth * 0.22f);
            AddLoftStrip(verts, tris, outer, +hz - depth * 0.22f, inner, +hz);

            return FinalizeFlatMesh(verts, tris, name);
        }

        /// <summary>
        /// Builds a layered architectural monolith block with an inset glowing face step.
        /// </summary>
        public static Mesh BuildSteppedBlock(float size, float depth, string name = "SteppedMonolith")
        {
            float hs = size * 0.5f;
            float hz = depth * 0.5f;
            Vector2[] outer = BuildChamferedRect2D(hs, hs, size * 0.08f);
            Vector2[] mid = BuildChamferedRect2D(hs * 0.76f, hs * 0.76f, size * 0.06f);
            Vector2[] core = BuildChamferedRect2D(hs * 0.62f, hs * 0.62f, size * 0.05f);

            var verts = new List<Vector3>();
            var tris = new List<int>();

            // Front raised step
            AddPolygonCap(verts, tris, core, -hz, flipWinding: false);
            AddLoftStrip(verts, tris, core, -hz, mid, -hz * 0.65f);
            AddLoftStrip(verts, tris, mid, -hz * 0.65f, outer, -hz * 0.45f);
            AddLoftStrip(verts, tris, outer, -hz * 0.45f, outer, +hz * 0.65f);
            AddLoftStrip(verts, tris, outer, +hz * 0.65f, mid, +hz);
            AddPolygonCap(verts, tris, mid, +hz, flipWinding: true);

            return FinalizeFlatMesh(verts, tris, name);
        }

        /// <summary>
        /// Builds a faceted 3D diamond / octahedron (used for Chain gems, Chameleon cores, Crystal shards).
        /// </summary>
        public static Mesh BuildOctahedron(float radiusX = 0.26f, float radiusY = 0.26f, float radiusZ = 0.26f, string name = "Octahedron")
        {
            Vector3 top = new Vector3(0, radiusY, 0);
            Vector3 bot = new Vector3(0, -radiusY, 0);
            Vector3 right = new Vector3(radiusX, 0, 0);
            Vector3 left = new Vector3(-radiusX, 0, 0);
            Vector3 front = new Vector3(0, 0, -radiusZ);
            Vector3 back = new Vector3(0, 0, radiusZ);

            var verts = new List<Vector3>();
            var tris = new List<int>();

            AddFlatTri(verts, tris, top, right, front);
            AddFlatTri(verts, tris, top, front, left);
            AddFlatTri(verts, tris, top, left, back);
            AddFlatTri(verts, tris, top, back, right);

            AddFlatTri(verts, tris, bot, front, right);
            AddFlatTri(verts, tris, bot, left, front);
            AddFlatTri(verts, tris, bot, back, left);
            AddFlatTri(verts, tris, bot, right, back);

            return FinalizeFlatMesh(verts, tris, name);
        }

        /// <summary>
        /// Builds a 3D Torus ring (used for 3D orbital rings, EMP emblems, Ghost halos).
        /// </summary>
        public static Mesh BuildTorus(float majorRadius, float minorRadius, int majorSegments = 48, int minorSegments = 16, string name = "Torus")
        {
            var mesh = new Mesh { name = name };
            int vertCount = (majorSegments + 1) * (minorSegments + 1);
            var verts = new Vector3[vertCount];
            var norms = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new int[majorSegments * minorSegments * 6];

            int vi = 0;
            for (int i = 0; i <= majorSegments; i++)
            {
                float u = i / (float)majorSegments;
                float theta = u * Mathf.PI * 2f;
                float cosT = Mathf.Cos(theta);
                float sinT = Mathf.Sin(theta);
                Vector3 ringCenter = new Vector3(cosT * majorRadius, sinT * majorRadius, 0f);

                for (int j = 0; j <= minorSegments; j++)
                {
                    float v = j / (float)minorSegments;
                    float phi = v * Mathf.PI * 2f;
                    float cosP = Mathf.Cos(phi);
                    float sinP = Mathf.Sin(phi);

                    Vector3 normal = new Vector3(cosT * cosP, sinT * cosP, sinP);
                    verts[vi] = ringCenter + normal * minorRadius;
                    norms[vi] = normal.normalized;
                    uvs[vi] = new Vector2(u, v);
                    vi++;
                }
            }

            int ti = 0;
            int stride = minorSegments + 1;
            for (int i = 0; i < majorSegments; i++)
            {
                for (int j = 0; j < minorSegments; j++)
                {
                    int a = i * stride + j;
                    int b = (i + 1) * stride + j;
                    int c = (i + 1) * stride + (j + 1);
                    int d = i * stride + (j + 1);

                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
                }
            }

            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Builds a faceted geodesic icosphere for the beat-reactive 3D background sphere!
        /// </summary>
        public static Mesh BuildIcosphere(float radius = 1f, int subdivisions = 2, bool flatShaded = true, string name = "GeodesicIcosphere")
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var baseVerts = new List<Vector3>
            {
                new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized,
                new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
                new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized,
                new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
                new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized,
                new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized
            };

            var faces = new List<Vector3Int>
            {
                new Vector3Int(0,11,5), new Vector3Int(0,5,1), new Vector3Int(0,1,7), new Vector3Int(0,7,10), new Vector3Int(0,10,11),
                new Vector3Int(1,5,9), new Vector3Int(5,11,4), new Vector3Int(11,10,2), new Vector3Int(10,7,6), new Vector3Int(7,1,8),
                new Vector3Int(3,9,4), new Vector3Int(3,4,2), new Vector3Int(3,2,6), new Vector3Int(3,6,8), new Vector3Int(3,8,9),
                new Vector3Int(4,9,5), new Vector3Int(2,4,11), new Vector3Int(6,2,10), new Vector3Int(8,6,7), new Vector3Int(9,8,1)
            };

            var midCache = new Dictionary<long, int>();
            int GetMid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                if (midCache.TryGetValue(key, out int idx)) return idx;
                Vector3 mid = ((baseVerts[a] + baseVerts[b]) * 0.5f).normalized;
                idx = baseVerts.Count;
                baseVerts.Add(mid);
                midCache[key] = idx;
                return idx;
            }

            for (int s = 0; s < subdivisions; s++)
            {
                var nextFaces = new List<Vector3Int>(faces.Count * 4);
                foreach (var f in faces)
                {
                    int ab = GetMid(f.x, f.y);
                    int bc = GetMid(f.y, f.z);
                    int ca = GetMid(f.z, f.x);
                    nextFaces.Add(new Vector3Int(f.x, ab, ca));
                    nextFaces.Add(new Vector3Int(f.y, bc, ab));
                    nextFaces.Add(new Vector3Int(f.z, ca, bc));
                    nextFaces.Add(new Vector3Int(ab, bc, ca));
                }
                faces = nextFaces;
            }

            if (flatShaded)
            {
                var verts = new List<Vector3>(faces.Count * 3);
                var tris = new List<int>(faces.Count * 3);
                foreach (var f in faces)
                {
                    AddFlatTri(verts, tris, baseVerts[f.x] * radius, baseVerts[f.y] * radius, baseVerts[f.z] * radius);
                }
                return FinalizeFlatMesh(verts, tris, name);
            }
            else
            {
                var mesh = new Mesh { name = name };
                var scaled = new Vector3[baseVerts.Count];
                for (int i = 0; i < baseVerts.Count; i++) scaled[i] = baseVerts[i] * radius;
                var tris = new int[faces.Count * 3];
                for (int i = 0; i < faces.Count; i++)
                {
                    tris[i * 3] = faces[i].x;
                    tris[i * 3 + 1] = faces[i].y;
                    tris[i * 3 + 2] = faces[i].z;
                }
                mesh.vertices = scaled;
                mesh.triangles = tris;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        /// <summary>
        /// Builds a downward-pointing 3D Drill cone emblem.
        /// </summary>
        public static Mesh BuildCone(float radius = 0.26f, float height = 0.52f, int segments = 12, bool pointDown = true, string name = "DrillCone")
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float dir = pointDown ? -1f : 1f;
            Vector3 tip = new Vector3(0f, dir * height * 0.5f, 0f);
            float baseY = -dir * height * 0.5f;

            for (int i = 0; i < segments; i++)
            {
                float a0 = (i / (float)segments) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segments) * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, baseY, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, baseY, Mathf.Sin(a1) * radius);

                if (pointDown)
                {
                    AddFlatTri(verts, tris, tip, p0, p1);
                    AddFlatTri(verts, tris, new Vector3(0, baseY, 0), p1, p0);
                }
                else
                {
                    AddFlatTri(verts, tris, tip, p1, p0);
                    AddFlatTri(verts, tris, new Vector3(0, baseY, 0), p0, p1);
                }
            }

            return FinalizeFlatMesh(verts, tris, name);
        }

        /// <summary>
        /// Builds a 3D multi-point star emblem (used for Freeze snowflake, Overdrive starburst, Chameleon).
        /// </summary>
        public static Mesh BuildStarEmblem(int points = 6, float outerRadius = 0.28f, float innerRadius = 0.12f, float depth = 0.14f, string name = "StarEmblem")
        {
            int count = points * 2;
            var ring = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f + Mathf.PI * 0.5f;
                float r = (i % 2 == 0) ? outerRadius : innerRadius;
                ring[i] = new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);
            }

            var verts = new List<Vector3>();
            var tris = new List<int>();
            float hz = depth * 0.5f;
            AddPolygonCap(verts, tris, ring, -hz, flipWinding: false);
            AddPolygonCap(verts, tris, ring, +hz, flipWinding: true);
            AddLoftStrip(verts, tris, ring, -hz, ring, +hz);

            return FinalizeFlatMesh(verts, tris, name);
        }

        /// <summary>
        /// Builds a directional chevron/arrow emblem (Overdrive & Reverse blocks).
        /// </summary>
        public static Mesh BuildArrowEmblem(float scale = 0.28f, float depth = 0.14f, string name = "ArrowEmblem")
        {
            var poly = new[]
            {
                new Vector2( 1.0f * scale,  0.0f * scale),
                new Vector2( 0.0f * scale,  0.85f * scale),
                new Vector2( 0.0f * scale,  0.35f * scale),
                new Vector2(-0.9f * scale,  0.35f * scale),
                new Vector2(-0.9f * scale, -0.35f * scale),
                new Vector2( 0.0f * scale, -0.35f * scale),
                new Vector2( 0.0f * scale, -0.85f * scale)
            };

            var verts = new List<Vector3>();
            var tris = new List<int>();
            float hz = depth * 0.5f;
            AddPolygonCap(verts, tris, poly, -hz, flipWinding: false);
            AddPolygonCap(verts, tris, poly, +hz, flipWinding: true);
            AddLoftStrip(verts, tris, poly, -hz, poly, +hz);
            return FinalizeFlatMesh(verts, tris, name);
        }

        // ==================== GEOMETRY HELPERS ====================

        private static Vector2[] BuildChamferedRect2D(float hx, float hy, float b)
        {
            return new[]
            {
                new Vector2(-hx + b,  hy),
                new Vector2( hx - b,  hy),
                new Vector2( hx,      hy - b),
                new Vector2( hx,     -hy + b),
                new Vector2( hx - b, -hy),
                new Vector2(-hx + b, -hy),
                new Vector2(-hx,     -hy + b),
                new Vector2(-hx,      hy - b)
            };
        }

        private static Vector2[] BuildRegularPolygon2D(int sides, float radius, float angleOffset)
        {
            var pts = new Vector2[sides];
            for (int i = 0; i < sides; i++)
            {
                // Clockwise in XY so front cap (-Z) faces -Z outward
                float a = angleOffset - (i / (float)sides) * Mathf.PI * 2f;
                pts[i] = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
            }
            return pts;
        }

        private static void AddPolygonCap(List<Vector3> verts, List<int> tris, Vector2[] ring, float z, bool flipWinding)
        {
            Vector3 center = new Vector3(0f, 0f, z);
            int n = ring.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = ring[i];
                Vector2 b = ring[(i + 1) % n];
                Vector3 pa = new Vector3(a.x, a.y, z);
                Vector3 pb = new Vector3(b.x, b.y, z);
                if (flipWinding)
                    AddFlatTri(verts, tris, center, pb, pa);
                else
                    AddFlatTri(verts, tris, center, pa, pb);
            }
        }

        private static void AddLoftStrip(List<Vector3> verts, List<int> tris, Vector2[] ringA, float zA, Vector2[] ringB, float zB)
        {
            int n = ringA.Length;
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Vector3 a0 = new Vector3(ringA[i].x, ringA[i].y, zA);
                Vector3 a1 = new Vector3(ringA[next].x, ringA[next].y, zA);
                Vector3 b0 = new Vector3(ringB[i].x, ringB[i].y, zB);
                Vector3 b1 = new Vector3(ringB[next].x, ringB[next].y, zB);

                AddFlatTri(verts, tris, a0, b0, b1);
                AddFlatTri(verts, tris, a0, b1, a1);
            }
        }

        private static void AddFlatTri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
        {
            int start = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            tris.Add(start);
            tris.Add(start + 1);
            tris.Add(start + 2);
        }

        private static Mesh FinalizeFlatMesh(List<Vector3> verts, List<int> tris, string name)
        {
            var mesh = new Mesh { name = name };
            var uvs = new Vector2[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                uvs[i] = new Vector2(verts[i].x + 0.5f, verts[i].y + 0.5f);
            }
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
