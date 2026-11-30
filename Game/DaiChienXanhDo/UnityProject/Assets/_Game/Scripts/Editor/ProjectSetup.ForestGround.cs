using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DaiChienXanhDo.EditorTools
{
    public static partial class ProjectSetup
    {
        static void ApplyForestGround(Transform markings)
        {
            foreach (string name in new[] { "DirtRoad", "DirtCenter", "DirtBlueYard", "DirtRedYard", "ForestRoad" })
            {
                var mark = markings.Find(name);
                if (mark != null) Object.DestroyImmediate(mark.gameObject);
            }

            var dirt = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/Ground_Dirt.mat");
            var road = ForestMaterial("Road", "Universal Render Pipeline/Particles/Lit", new Color(0.88f, 0.82f, 0.69f));
            road.SetTexture("_BaseMap", dirt.GetTexture("_BaseMap"));
            SetForestTransparency(road, (int)RenderQueue.Transparent - 2);
            MeshObject("ForestRoad", FeatheredForestRoad(), road, 0.013f, markings);

            var wash = ForestMaterial("Territory", "Universal Render Pipeline/Particles/Unlit", new Color(1f, 1f, 1f, 0.30f));
            SetForestTransparency(wash, (int)RenderQueue.Transparent);
            SetMarkings(markings, wash, "TerritoryWash_Blue", "TerritoryWash_Red");

            var stone = ForestMaterial("Stone", "Universal Render Pipeline/Lit", new Color(0.40f, 0.37f, 0.30f));
            var trim = ForestMaterial("Trim", "Universal Render Pipeline/Lit", new Color(0.51f, 0.45f, 0.32f));
            var blue = ForestMaterial("Blue", "Universal Render Pipeline/Lit", new Color(0.23f, 0.36f, 0.47f));
            var red = ForestMaterial("Red", "Universal Render Pipeline/Lit", new Color(0.50f, 0.30f, 0.25f));
            SetMarkings(markings, stone, "CenterStonePad", "CenterSlateRing", "YardOuterSlate_Blue", "YardOuterSlate_Red");
            SetMarkings(markings, trim, "CenterGoldOuterRing", "CenterGoldInnerRing", "CenterGoldStar",
                "ClashLineGold", "YardGoldRim_Blue", "YardGoldRim_Red", "RoadTrimStones");
            SetMarkings(markings, blue, "ClashLineBlue", "YardTeamRing_Blue");
            SetMarkings(markings, red, "ClashLineRed", "YardTeamRing_Red");
        }

        static void SetMarkings(Transform root, Material material, params string[] names)
        {
            foreach (string name in names)
            {
                var mark = root.Find(name);
                if (mark != null) mark.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
        }

        static Material ForestMaterial(string name, string shaderName, Color color)
        {
            string path = $"{Root}/Materials/Arena_Forest{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shaderName));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.04f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void SetForestTransparency(Material material, int queue)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = queue;
        }

        static Mesh FeatheredForestRoad()
        {
            Vector3 a = Arena.CorePosition(Team.Blue), b = Arena.CorePosition(Team.Red);
            Vector3 across = Vector3.Cross(Vector3.up, (b - a).normalized);
            const int rows = 64;
            const int columns = 4;
            var vertices = new Vector3[(rows + 1) * columns];
            var uv = new Vector2[vertices.Length];
            var colors = new Color[vertices.Length];
            var triangles = new int[rows * (columns - 1) * 6];
            int ti = 0;
            for (int i = 0; i <= rows; i++)
            {
                float t = i / (float)rows;
                Vector3 center = Vector3.Lerp(a, b, t) + across * (0.45f * Mathf.Sin(t * 14f));
                float width = 6.5f + 2.15f * Mathf.Sin(Mathf.PI * t);
                float left = width + 0.43f * Mathf.Sin(t * 29f);
                float right = width + 0.49f * Mathf.Sin(t * 23f + 0.8f);
                int row = i * columns;
                vertices[row] = center - across * left;
                vertices[row + 1] = center - across * (left - 2.35f);
                vertices[row + 2] = center + across * (right - 2.35f);
                vertices[row + 3] = center + across * right;
                for (int col = 0; col < columns; col++)
                {
                    int v = row + col;
                    uv[v] = DirtUv(vertices[v]);
                    colors[v] = new Color(1f, 1f, 1f, col == 0 || col == columns - 1 ? 0f : 1f);
                    if (i == rows || col == columns - 1) continue;
                    triangles[ti++] = v;
                    triangles[ti++] = v + columns;
                    triangles[ti++] = v + 1;
                    triangles[ti++] = v + 1;
                    triangles[ti++] = v + columns;
                    triangles[ti++] = v + columns + 1;
                }
            }
            var mesh = new Mesh { vertices = vertices, uv = uv, colors = colors, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
