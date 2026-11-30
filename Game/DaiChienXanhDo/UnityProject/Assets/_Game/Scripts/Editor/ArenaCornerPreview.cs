using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DaiChienXanhDo.EditorTools
{
    public static class ArenaCornerPreview
    {
        const string Main = "Assets/_Game/Scenes/Main.unity";
        const string Preview = "Assets/_Game/ArenaPreview";
        const string Nature = "Assets/_Game/Art/Environment/Kenney_NatureKit";

        public static void Build()
        {
            string output = Environment.GetEnvironmentVariable("TIKTOOL_ARENA_PREVIEW_PLAYER");
            if (string.IsNullOrWhiteSpace(output))
                throw new InvalidOperationException("Thiếu đường dẫn bản chạy thử.");

            if (!AssetDatabase.IsValidFolder(Preview))
                AssetDatabase.CreateFolder("Assets/_Game", "ArenaPreview");

            var scene = EditorSceneManager.OpenScene(Main);
            var oldCorner = GameObject.Find("CrystalCluster_TL");
            var dirt = GameObject.Find("DirtCenter");
            var sun = GameObject.Find("Directional Light").GetComponent<Light>();
            oldCorner.SetActive(false);
            MakeGrove(oldCorner.transform.position + new Vector3(0.9f, 0f, -6.1f));
            SoftenDirt(dirt);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.77f;
            sun.color = new Color(1f, 0.96f, 0.87f);
            sun.intensity = 1.22f;

            string scenePath = Preview + "/ArenaCorner.unity";
            if (!EditorSceneManager.SaveScene(scene, scenePath, true))
                throw new InvalidOperationException("Không lưu được scene thử.");
            AssetDatabase.SaveAssets();

            string company = PlayerSettings.companyName;
            try
            {
                PlayerSettings.companyName = "TikToolArenaCornerPreview";
                var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { scenePath },
                    locationPathName = output,
                    target = BuildTarget.StandaloneWindows64,
                }).summary;
                Debug.Log($"[ArenaCornerPreview] {result.result}, {result.totalErrors} errors");
                if (result.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("Build bản thử thất bại.");
            }
            finally
            {
                PlayerSettings.companyName = company;
                AssetDatabase.SaveAssets();
            }
        }

        static void MakeGrove(Vector3 center)
        {
            var grove = new GameObject("GrovePreview").transform;
            grove.position = center;
            var slate = Lit("GroveSlate", new Color(0.40f, 0.43f, 0.38f));
            var gray = Lit("GroveGray", new Color(0.52f, 0.51f, 0.43f));
            var moss = Lit("GroveMoss", new Color(0.33f, 0.40f, 0.16f));
            var leaves = Lit("GroveOlive", new Color(0.31f, 0.43f, 0.18f));
            var shade = Lit("GroveForest", new Color(0.16f, 0.28f, 0.13f));
            var tip = Lit("GroveTips", new Color(0.43f, 0.54f, 0.25f));
            var wood = Lit("GroveBark", new Color(0.29f, 0.20f, 0.13f));

            Place("rock_largeA", grove, new Vector3(1.1f, 0f, -1.2f), 28f, 1.75f, slate);
            Place("rock_largeB", grove, new Vector3(2.35f, 0f, -2.65f), 103f, 1.02f, gray);
            Place("rock_largeB", grove, new Vector3(-0.5f, 0f, -2.6f), 238f, 0.92f, gray);
            Place("rock_smallA", grove, new Vector3(0.2f, 0f, -3.7f), 25f, 0.45f, slate);
            Place("rock_smallA", grove, new Vector3(3.5f, 0f, -2.05f), 59f, 0.39f, gray);

            Place("plant_bush", grove, new Vector3(0.75f, 1.6f, -1.35f), 82f, 0.21f, moss);
            Place("plant_bush", grove, new Vector3(1.32f, 1.45f, -1.1f), 30f, 0.22f, moss);
            Place("plant_bushLarge", grove, new Vector3(-1.35f, 0f, -2.4f), 51f, 0.69f, shade);
            Place("plant_bush", grove, new Vector3(2.7f, 0f, -3.3f), 23f, 0.65f, leaves);
            Place("plant_bush", grove, new Vector3(-0.9f, 0f, -3.75f), 125f, 0.4f, tip);
            Place("plant_bush", grove, new Vector3(3.6f, 0f, -1.5f), 245f, 0.45f, moss);

            GrowTree(grove, new Vector3(-1.55f, 0f, 0.45f), 1f, 37f, wood, shade, leaves, tip);
            GrowTree(grove, new Vector3(1.45f, 0f, 1.54f), 0.78f, 124f, wood, shade, leaves, tip);
        }

        static void GrowTree(Transform parent, Vector3 position, float scale, float yaw,
            Material wood, Material shade, Material leaves, Material tip)
        {
            var tree = new GameObject("LayeredOak").transform;
            tree.SetParent(parent, false);
            tree.localPosition = position;
            tree.localRotation = Quaternion.Euler(0f, yaw, 0f);
            tree.localScale = Vector3.one * scale;

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(tree, false);
            trunk.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            trunk.transform.localScale = new Vector3(0.46f, 1.55f, 0.46f);
            trunk.GetComponent<Renderer>().sharedMaterial = wood;
            UnityEngine.Object.DestroyImmediate(trunk.GetComponent<Collider>());

            Place("plant_bushLarge", tree, new Vector3(-0.8f, 2.08f, 0.35f), 50f, 1.72f, shade);
            Place("plant_bushLarge", tree, new Vector3(0.78f, 2.38f, -0.2f), 144f, 1.74f, leaves);
            Place("plant_bushLarge", tree, new Vector3(0.15f, 2.81f, 0.52f), 233f, 1.4f, leaves);
            Place("plant_bushLarge", tree, new Vector3(-0.21f, 3.15f, -0.14f), 12f, 1.7f, tip);
        }

        static void Place(string asset, Transform parent, Vector3 position, float yaw, float height, Material material)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Nature}/{asset}.fbx");
            if (prefab == null)
                throw new InvalidOperationException($"Không tìm thấy mẫu {asset}.");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(parent, false);
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * instance.transform.localRotation;
            var renderers = instance.GetComponentsInChildren<Renderer>();
            Bounds bounds = BoundsOf(renderers);
            instance.transform.localScale *= height * parent.lossyScale.y / bounds.size.y;
            bounds = BoundsOf(renderers);
            instance.transform.position += parent.TransformPoint(position) - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (var renderer in renderers)
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    materials[i] = material;
                renderer.sharedMaterials = materials;
            }
            foreach (var collider in instance.GetComponentsInChildren<Collider>())
                UnityEngine.Object.DestroyImmediate(collider);
        }

        static Bounds BoundsOf(Renderer[] renderers)
        {
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        static void SoftenDirt(GameObject dirt)
        {
            var filter = dirt.GetComponent<MeshFilter>();
            var renderer = dirt.GetComponent<MeshRenderer>();
            var source = filter.sharedMesh.vertices;
            int count = source.Length - 1;
            var verts = new Vector3[1 + 2 * count];
            var uv = new Vector2[verts.Length];
            var colors = new Color[verts.Length];
            var triangles = new int[count * 9];
            verts[0] = source[0];
            colors[0] = Color.white;
            for (int i = 0; i < count; i++)
            {
                int inner = 1 + i;
                int outer = 1 + count + i;
                int next = 1 + (i + 1) % count;
                int nextOuter = next + count;
                Vector3 edge = source[inner];
                float quadrant = Mathf.Clamp01((edge.z - edge.x) / 10f);
                float width = 0.04f + 2.3f * quadrant;
                verts[inner] = edge - (edge - source[0]).normalized * width;
                verts[outer] = edge;
                colors[inner] = Color.white;
                colors[outer] = new Color(1f, 1f, 1f, 1f - quadrant);
                int t = i * 9;
                triangles[t] = 0;
                triangles[t + 1] = next;
                triangles[t + 2] = inner;
                triangles[t + 3] = inner;
                triangles[t + 4] = next;
                triangles[t + 5] = outer;
                triangles[t + 6] = outer;
                triangles[t + 7] = next;
                triangles[t + 8] = nextOuter;
            }
            for (int i = 0; i < verts.Length; i++)
                uv[i] = new Vector2(verts[i].x, verts[i].z) / 7f;

            var mesh = new Mesh { name = "FeatheredDirt", vertices = verts, uv = uv, colors = colors, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            filter.sharedMesh = Persist(mesh);

            var material = new Material(Shader.Find("Universal Render Pipeline/Particles/Lit")) { name = "FeatheredDirt" };
            material.SetTexture("_BaseMap", renderer.sharedMaterial.GetTexture("_BaseMap"));
            material.SetColor("_BaseColor", renderer.sharedMaterial.GetColor("_BaseColor"));
            material.SetFloat("_Smoothness", 0.04f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent - 2;
            renderer.sharedMaterial = Persist(material);
        }

        static Material Lit(string name, Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.1f);
            return Persist(material);
        }

        static T Persist<T>(T asset) where T : UnityEngine.Object
        {
            string extension = asset is Material ? "mat" : "asset";
            string path = $"{Preview}/{asset.name}.{extension}";
            var previous = AssetDatabase.LoadAssetAtPath<T>(path);
            if (previous == null)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }

            EditorUtility.CopySerialized(asset, previous);
            UnityEngine.Object.DestroyImmediate(asset);
            return previous;
        }
    }
}