using System.Collections.Generic;
using UnityEngine;

namespace BanhCuoi100Tang
{
    /// <summary>
    /// Procedural 3D mesh generator for plump, appetizing wedding cake tiers and backgrounds:
    /// 1. Rounded-corner beveled cake body with clean wrap-around UVs for sponge/dalon/banhchung textures.
    /// 2. Plump overlapping frosting cap with wavy melted icing drips hanging down all 4 sides.
    /// 3. Lathed ornate tiered wedding cake stand pedestal mesh.
    /// 4. Vertex-colored vertical gradient sky dome (horizon -> mid -> zenith) for smooth 6-stage skies.
    /// All meshes are cached by quantized key to avoid leaks or allocations over multi-hour streams.
    /// </summary>
    public static class CakeMeshBuilder
    {
        static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>(64);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            meshCache.Clear();
        }

        /// <summary>
        /// Generates a unit-scale ([-0.5..0.5] in X/Y/Z) rounded-corner beveled cake body mesh
        /// with soft chamfered top/bottom edges and seamless side/top UVs.
        /// Scales cleanly to any (widthX, height, widthZ) while keeping plump rounded corners!
        /// </summary>
        public static Mesh GetRoundedCakeBodyMesh(float cornerRadiusFrac = 0.14f, int cornerSegments = 4, float bevelHeight = 0.08f)
        {
            string key = $"CakeBody_{Mathf.RoundToInt(cornerRadiusFrac * 100)}_{cornerSegments}_{Mathf.RoundToInt(bevelHeight * 100)}";
            if (meshCache.TryGetValue(key, out Mesh cached) && cached != null) return cached;

            List<Vector2> ring = BuildRoundedRectRing(0.5f, 0.5f, Mathf.Clamp(cornerRadiusFrac, 0.05f, 0.35f), Mathf.Clamp(cornerSegments, 2, 8));
            int n = ring.Count;

            // Compute cumulative perimeter for clean seamless U coordinates
            float[] uCoord = new float[n + 1];
            float totalPerim = 0f;
            for (int i = 0; i < n; i++)
            {
                uCoord[i] = totalPerim;
                Vector2 a = ring[i];
                Vector2 b = ring[(i + 1) % n];
                totalPerim += Vector2.Distance(a, b);
            }
            uCoord[n] = totalPerim;
            for (int i = 0; i <= n; i++) uCoord[i] /= Mathf.Max(0.001f, totalPerim);

            // 5 vertical profile rings: bottom-in, bottom-edge, mid-bulge, top-edge, top-in
            float bInset = 1f - bevelHeight * 0.55f;
            float[] ringY = { -0.5f, -0.5f + bevelHeight, 0f, 0.5f - bevelHeight, 0.5f };
            float[] ringScale = { bInset, 1.0f, 1.015f, 1.0f, bInset };
            float[] ringV = { 0f, 0.14f, 0.5f, 0.86f, 1f };

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int ringStride = n + 1;
            int sideBase = verts.Count;
            for (int r = 0; r < ringY.Length; r++)
            {
                for (int i = 0; i <= n; i++)
                {
                    Vector2 p = ring[i % n] * ringScale[r];
                    verts.Add(new Vector3(p.x, ringY[r], p.y));
                    uvs.Add(new Vector2(uCoord[i] * 2f, ringV[r]));
                }
            }

            for (int r = 0; r < ringY.Length - 1; r++)
            {
                int rowA = sideBase + r * ringStride;
                int rowB = sideBase + (r + 1) * ringStride;
                for (int i = 0; i < n; i++)
                {
                    int a0 = rowA + i;
                    int a1 = rowA + i + 1;
                    int b0 = rowB + i;
                    int b1 = rowB + i + 1;
                    tris.Add(a0); tris.Add(b0); tris.Add(a1);
                    tris.Add(a1); tris.Add(b0); tris.Add(b1);
                }
            }

            // Top cap
            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, 0.5f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            int topRingStart = verts.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = ring[i] * bInset;
                verts.Add(new Vector3(p.x, 0.5f, p.y));
                uvs.Add(new Vector2(p.x + 0.5f, p.y + 0.5f));
            }
            for (int i = 0; i < n; i++)
            {
                tris.Add(topCenter);
                tris.Add(topRingStart + (i + 1) % n);
                tris.Add(topRingStart + i);
            }

            // Bottom cap
            int botCenter = verts.Count;
            verts.Add(new Vector3(0f, -0.5f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            int botRingStart = verts.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = ring[i] * bInset;
                verts.Add(new Vector3(p.x, -0.5f, p.y));
                uvs.Add(new Vector2(p.x + 0.5f, p.y + 0.5f));
            }
            for (int i = 0; i < n; i++)
            {
                tris.Add(botCenter);
                tris.Add(botRingStart + i);
                tris.Add(botRingStart + (i + 1) % n);
            }

            var mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshCache[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// Generates a plump rounded frosting cap with wavy melted icing drips hanging down all 4 sides!
        /// Top sits at y = +0.50, main frosting body spans y = +0.16..+0.50, and organic drips extend down to y = -0.32.
        /// Designed to overlay the unit cake body at scale (widthX * 1.035, height, widthZ * 1.035).
        /// </summary>
        public static Mesh GetWavyFrostingCapMesh(int dripWavesPerSide = 4, float seedPhase = 0f)
        {
            string key = $"FrostingCap_{dripWavesPerSide}_{Mathf.RoundToInt(seedPhase * 10)}";
            if (meshCache.TryGetValue(key, out Mesh cached) && cached != null) return cached;

            // High-resolution rounded rect perimeter so the wavy icing drips curve smoothly
            List<Vector2> ring = BuildSubdividedRoundedRectRing(0.5f, 0.5f, 0.14f, 4, 10);
            int n = ring.Count;

            float[] uCoord = new float[n + 1];
            float totalPerim = 0f;
            for (int i = 0; i < n; i++)
            {
                uCoord[i] = totalPerim;
                totalPerim += Vector2.Distance(ring[i], ring[(i + 1) % n]);
            }
            uCoord[n] = totalPerim;
            for (int i = 0; i <= n; i++) uCoord[i] /= Mathf.Max(0.001f, totalPerim);

            float totalWaves = dripWavesPerSide * 4f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // 5 rings from wavy drip bottom tip -> drip bulb -> frosting waist -> frosting shoulder -> frosting top
            int stride = n + 1;
            int baseIdx = verts.Count;
            for (int r = 0; r < 5; r++)
            {
                for (int i = 0; i <= n; i++)
                {
                    float u = uCoord[i];
                    float wave1 = Mathf.Sin(u * totalWaves * Mathf.PI * 2f + seedPhase);
                    float wave2 = Mathf.Sin(u * (totalWaves * 0.5f) * Mathf.PI * 2f + seedPhase * 1.7f + 0.9f);
                    float dripFactor = Mathf.Clamp01(0.5f + 0.36f * wave1 + 0.22f * wave2);
                    // On 2x-tall cake tiers, drips cascade cleanly down the upper ~42% (+0.28..+0.04)
                    // leaving the middle cream filling stripe & lower sponge richly visible!
                    float bottomY = Mathf.Lerp(0.28f, 0.04f, dripFactor * dripFactor);

                    float y;
                    float scale;
                    switch (r)
                    {
                        case 0: // inner bottom tuck against cake body
                            y = bottomY + 0.015f;
                            scale = 0.985f;
                            break;
                        case 1: // plump rounded drip bead
                            y = bottomY + 0.04f;
                            scale = 1.028f;
                            break;
                        case 2: // upper frosting waist
                            y = Mathf.Lerp(bottomY + 0.07f, 0.38f, 0.65f);
                            scale = 1.018f;
                            break;
                        case 3: // plush shoulder
                            y = 0.46f;
                            scale = 1.008f;
                            break;
                        default: // smooth domed top edge
                            y = 0.50f;
                            scale = 0.94f;
                            break;
                    }

                    Vector2 p = ring[i % n] * scale;
                    verts.Add(new Vector3(p.x, y, p.y));
                    uvs.Add(new Vector2(u * 2f, r / 4f));
                }
            }

            for (int r = 0; r < 4; r++)
            {
                int rowA = baseIdx + r * stride;
                int rowB = baseIdx + (r + 1) * stride;
                for (int i = 0; i < n; i++)
                {
                    int a0 = rowA + i;
                    int a1 = rowA + i + 1;
                    int b0 = rowB + i;
                    int b1 = rowB + i + 1;
                    tris.Add(a0); tris.Add(b0); tris.Add(a1);
                    tris.Add(a1); tris.Add(b0); tris.Add(b1);
                }
            }

            // Softly domed top frosting surface
            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, 0.525f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            int topStart = verts.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = ring[i] * 0.94f;
                verts.Add(new Vector3(p.x, 0.50f, p.y));
                uvs.Add(new Vector2(p.x + 0.5f, p.y + 0.5f));
            }
            for (int i = 0; i < n; i++)
            {
                tris.Add(topCenter);
                tris.Add(topStart + (i + 1) % n);
                tris.Add(topStart + i);
            }

            var mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshCache[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// Generates a smooth lathed wedding cake stand silhouette from y = 0 to y = height.
        /// </summary>
        public static Mesh GetOrnatePedestalMesh(float radius, float height, int radialSegments = 28)
        {
            string key = $"OrnatePedestal_{Mathf.RoundToInt(radius * 100)}_{Mathf.RoundToInt(height * 100)}_{radialSegments}";
            if (meshCache.TryGetValue(key, out Mesh cached) && cached != null) return cached;

            // (yFraction, radiusFraction) classic ornate bakery cake-stand profile
            Vector2[] profile =
            {
                new Vector2(0.00f, 0.90f),
                new Vector2(0.08f, 0.94f),
                new Vector2(0.16f, 0.84f),
                new Vector2(0.24f, 0.62f),
                new Vector2(0.42f, 0.54f),
                new Vector2(0.58f, 0.60f),
                new Vector2(0.68f, 0.56f),
                new Vector2(0.76f, 0.78f),
                new Vector2(0.84f, 1.02f),
                new Vector2(0.95f, 1.04f),
                new Vector2(1.00f, 1.00f)
            };

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int stride = radialSegments + 1;
            for (int p = 0; p < profile.Length; p++)
            {
                float y = profile[p].x * height;
                float r = profile[p].y * radius;
                for (int s = 0; s <= radialSegments; s++)
                {
                    float u = s / (float)radialSegments;
                    float ang = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r));
                    uvs.Add(new Vector2(u * 2f, profile[p].x));
                }
            }

            for (int p = 0; p < profile.Length - 1; p++)
            {
                int rowA = p * stride;
                int rowB = (p + 1) * stride;
                for (int s = 0; s < radialSegments; s++)
                {
                    int a0 = rowA + s;
                    int a1 = rowA + s + 1;
                    int b0 = rowB + s;
                    int b1 = rowB + s + 1;
                    tris.Add(a0); tris.Add(b0); tris.Add(a1);
                    tris.Add(a1); tris.Add(b0); tris.Add(b1);
                }
            }

            // Top platter cap
            int tc = verts.Count;
            verts.Add(new Vector3(0f, height, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            int tStart = verts.Count;
            for (int s = 0; s < radialSegments; s++)
            {
                float ang = (s / (float)radialSegments) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(ang) * radius, height, Mathf.Sin(ang) * radius));
                uvs.Add(new Vector2(0.5f + Mathf.Cos(ang) * 0.5f, 0.5f + Mathf.Sin(ang) * 0.5f));
            }
            for (int s = 0; s < radialSegments; s++)
            {
                tris.Add(tc);
                tris.Add(tStart + (s + 1) % radialSegments);
                tris.Add(tStart + s);
            }

            var mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshCache[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// Generates an inward-facing sphere mesh for a smooth vertical gradient sky dome
        /// (vertex colors updated dynamically from bottom horizon -> mid -> zenith).
        /// </summary>
        public static Mesh CreateGradientSkyDomeMesh(float radius = 140f, int lonSegments = 24, int latSegments = 16)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int lat = 0; lat <= latSegments; lat++)
            {
                float v = lat / (float)latSegments; // 0 = nadir (-Y), 0.5 = horizon, 1 = zenith (+Y)
                float phi = (v - 0.5f) * Mathf.PI;
                float cosP = Mathf.Cos(phi);
                float sinP = Mathf.Sin(phi);

                for (int lon = 0; lon <= lonSegments; lon++)
                {
                    float u = lon / (float)lonSegments;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Cos(theta) * cosP, sinP, Mathf.Sin(theta) * cosP);
                    verts.Add(dir * radius);
                    colors.Add(Color.white);
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = lonSegments + 1;
            for (int lat = 0; lat < latSegments; lat++)
            {
                for (int lon = 0; lon < lonSegments; lon++)
                {
                    int a0 = lat * stride + lon;
                    int a1 = a0 + 1;
                    int b0 = (lat + 1) * stride + lon;
                    int b1 = b0 + 1;
                    // Inward-facing winding so camera inside dome sees the gradient sky
                    tris.Add(a0); tris.Add(a1); tris.Add(b0);
                    tris.Add(a1); tris.Add(b1); tris.Add(b0);
                }
            }

            var mesh = new Mesh { name = "GradientSkyDome" };
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static List<Vector2> BuildRoundedRectRing(float halfX, float halfZ, float cornerRadius, int cornerSegs)
        {
            float r = Mathf.Min(cornerRadius, Mathf.Min(halfX, halfZ) * 0.9f);
            float ix = halfX - r;
            float iz = halfZ - r;
            var pts = new List<Vector2>(cornerSegs * 4 + 4);

            Vector2[] centers =
            {
                new Vector2(ix, iz),
                new Vector2(-ix, iz),
                new Vector2(-ix, -iz),
                new Vector2(ix, -iz)
            };
            float[] startDeg = { 0f, 90f, 180f, 270f };

            for (int c = 0; c < 4; c++)
            {
                for (int s = 0; s <= cornerSegs; s++)
                {
                    float ang = (startDeg[c] + 90f * (s / (float)cornerSegs)) * Mathf.Deg2Rad;
                    pts.Add(centers[c] + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r));
                }
            }
            return pts;
        }

        static List<Vector2> BuildSubdividedRoundedRectRing(float halfX, float halfZ, float cornerRadius, int cornerSegs, int edgeSubdivs)
        {
            float r = Mathf.Min(cornerRadius, Mathf.Min(halfX, halfZ) * 0.9f);
            float ix = halfX - r;
            float iz = halfZ - r;
            var pts = new List<Vector2>((cornerSegs + edgeSubdivs) * 4 + 8);

            Vector2[] centers =
            {
                new Vector2(ix, iz),
                new Vector2(-ix, iz),
                new Vector2(-ix, -iz),
                new Vector2(ix, -iz)
            };
            float[] startDeg = { 0f, 90f, 180f, 270f };

            for (int c = 0; c < 4; c++)
            {
                // Corner arc
                for (int s = 0; s <= cornerSegs; s++)
                {
                    float ang = (startDeg[c] + 90f * (s / (float)cornerSegs)) * Mathf.Deg2Rad;
                    pts.Add(centers[c] + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r));
                }

                // Subdivided straight side connecting end of corner c to start of corner (c+1)%4
                Vector2 from = pts[pts.Count - 1];
                int nextC = (c + 1) % 4;
                float nextStart = startDeg[nextC] * Mathf.Deg2Rad;
                Vector2 to = centers[nextC] + new Vector2(Mathf.Cos(nextStart) * r, Mathf.Sin(nextStart) * r);
                for (int k = 1; k < edgeSubdivs; k++)
                {
                    pts.Add(Vector2.Lerp(from, to, k / (float)edgeSubdivs));
                }
            }
            return pts;
        }
    }
}
