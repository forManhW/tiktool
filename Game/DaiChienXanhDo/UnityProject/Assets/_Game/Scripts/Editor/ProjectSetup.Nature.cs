using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DaiChienXanhDo.EditorTools
{
    public static partial class ProjectSetup
    {
        const string QuaterniusNature = Root + "/Art/Environment/Quaternius_Nature";

        [MenuItem("Dai Chien Xanh Do/Cập nhật cây và đá sân đấu")]
        public static void RefreshArenaNature()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var decor = GameObject.Find("Decor").transform;
            foreach (string name in new[] { "CrystalCorners", "OuterWorld", "QuaterniusNature" })
            {
                var old = decor.Find(name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            BuildQuaterniusNature(decor);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Không lưu được scene Main.");
            AssetDatabase.SaveAssets();
            Debug.Log("[ArenaNature] Đã cập nhật cây và đá.");
        }

        static void BuildQuaterniusNature(Transform parent)
        {
            var materials = new Dictionary<string, Material>
            {
                ["Bark_NormalTree"] = NatureMaterial("Bark", "Bark_NormalTree", Color.white),
                ["Leaves_NormalTree"] = NatureMaterial("Oak", "Leaves_NormalTree", new Color(0.31f, 0.46f, 0.15f), true),
                ["Leaves_Pine"] = NatureMaterial("Pine", "Leaf_Pine", new Color(0.22f, 0.39f, 0.19f), true),
                ["Rocks"] = NatureMaterial("Rock", "Rocks_Diffuse", new Color(0.92f, 0.92f, 0.87f)),
                ["Leaves_TwistedTree"] = NatureMaterial("Bush", "Leaves_TwistedTree", new Color(0.29f, 0.43f, 0.18f), true),
                ["Leaves"] = NatureMaterial("Fern", "Leaves", new Color(0.34f, 0.47f, 0.17f), true),
            };
            var root = new GameObject("QuaterniusNature").transform;
            root.SetParent(parent, false);
            foreach (float side in new[] { -1f, 1f })
            {
                var at = new Vector3(22.4f * side, 0f, -18f * side);
                PlaceNature("Rock_Medium_1", root, at, 30f * side, 1.9f, materials);
                PlaceNature("Rock_Medium_2", root, at + new Vector3(-1.6f, 0f, 1.1f) * side, 100f, 1.05f, materials);
                PlaceNature("Rock_Medium_3", root, at + new Vector3(0.9f, 0f, 1.5f) * side, 230f, 0.7f, materials);
                PlaceNature("CommonTree_1", root, at + new Vector3(1.6f, 0f, -1.9f) * side, 18f, 4.9f, materials);
                PlaceNature("Bush_Common", root, at + new Vector3(-1.15f, 0f, -1.2f) * side, 185f, 0.88f, materials);
                PlaceNature("Fern_1", root, at + new Vector3(-0.35f, 0f, 1.6f) * side, 72f, 0.59f, materials);
            }

            string[] trees = { "CommonTree_1", "CommonTree_3", "Pine_1", "Pine_3" };
            string[] rocks = { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3" };
            var rng = new System.Random(19);
            float edge = Arena.HalfSize + 1.6f;
            for (int i = 0, placed = 0; i < 300 && placed < 72; i++)
            {
                float x = (float)(rng.NextDouble() * 110 - 55);
                float z = (float)(rng.NextDouble() * 110 - 55);
                float distance = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
                if (distance < edge + 3.8f || distance > edge + 23f) continue;
                bool tree = rng.NextDouble() < 0.76;
                var models = tree ? trees : rocks;
                string name = models[rng.Next(models.Length)];
                float yaw = (float)(rng.NextDouble() * 360);
                float height = tree ? (float)(5 + rng.NextDouble() * 3.5) : (float)(0.9 + rng.NextDouble() * 1.4);
                PlaceNature(name, root, new Vector3(x, 0f, z), yaw, height, materials);
                placed++;
            }
        }

        static Material NatureMaterial(string name, string textureName, Color tint, bool foliage = false)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{QuaterniusNature}/{textureName}.png");
            if (texture == null) throw new InvalidOperationException($"Thiếu texture Quaternius {textureName}.");
            string path = $"{Root}/Materials/Nature_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", 0.08f);
            if (foliage)
            {
                material.SetFloat("_Cull", (float)CullMode.Off);
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", 0.32f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.SetOverrideTag("RenderType", "TransparentCutout");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        static void PlaceNature(string name, Transform parent, Vector3 position, float yaw, float height,
            Dictionary<string, Material> materials)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{QuaterniusNature}/{name}.fbx");
            if (prefab == null) throw new InvalidOperationException($"Thiếu model Quaternius {name}.");
            var instance = Place(prefab, parent, position, yaw, height: height);
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    string slot = slots[i] != null ? slots[i].name : "";
                    if (!materials.TryGetValue(slot, out var material))
                        throw new InvalidOperationException($"Chưa có vật liệu Quaternius cho {name}/{slot}.");
                    slots[i] = material;
                }
                renderer.sharedMaterials = slots;
            }
        }
    }
}
