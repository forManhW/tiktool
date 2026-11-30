using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DaiChienXanhDo.EditorTools
{
    public static partial class ProjectSetup
    {
        const string Medieval = Root + "/Art/Environment/Avramania_Medieval";

        [MenuItem("Dai Chien Xanh Do/Cập nhật cảnh làng trung cổ")]
        public static void RefreshMedievalDecor()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var decor = GameObject.Find("Decor").transform;
            foreach (string name in new[] { "Walls", "Camps", "SiegeCamps", "AvramaniaMedieval" })
            {
                var old = decor.Find(name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            BuildMedievalDecor(decor, Arena.HalfSize + 1.6f);
            ApplyForestGround(GameObject.Find("ArenaMarkings").transform);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Không lưu được sân trung cổ.");
            AssetDatabase.SaveAssets();
            Debug.Log("[ArenaMedieval] Đã cập nhật tường và cảnh làng.");
        }

        static void BuildMedievalDecor(Transform parent, float edge)
        {
            var root = new GameObject("AvramaniaMedieval").transform;
            root.SetParent(parent, false);
            string palettePath = $"{Medieval}/mdvl_palette.png";
            if (AssetImporter.GetAtPath(palettePath) is TextureImporter importer &&
                (importer.filterMode != FilterMode.Point || importer.mipmapEnabled ||
                 importer.textureCompression != TextureImporterCompression.Uncompressed))
            {
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(palettePath);
            if (palette == null) throw new InvalidOperationException("Thiếu bảng màu Avramania.");
            const string path = Root + "/Materials/Arena_Avramania.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", palette);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.06f);
            EditorUtility.SetDirty(material);

            var walls = new GameObject("CurtainWalls").transform;
            walls.SetParent(root, false);
            const int sections = 18;
            float width = 2f * edge / sections;
            for (int side = 0; side < 4; side++)
            {
                float yaw = side * 90f;
                Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
                Vector3 center = facing * Vector3.back * edge;
                Vector3 along = facing * Vector3.right;
                bool distant = side >= 2;
                for (int i = 0; i < sections; i++)
                {
                    string model = distant
                        ? (i % 4 == 1 ? "castle_curtain_slit" : "castle_curtain")
                        : "props_wall_stone";
                    var at = center + along * (-edge + width * (i + 0.5f));
                    var wall = PlaceMedieval(model, walls, at, yaw, material, width: width + 0.018f);
                    var scale = wall.transform.localScale;
                    scale.z *= distant ? 0.70f : 0.98f;
                    wall.transform.localScale = scale;
                    FitHeight(wall, distant ? 5.05f : 1.9f);
                    var bounds = WorldBounds(wall);
                    wall.transform.position += new Vector3(at.x - bounds.center.x, 0f, at.z - bounds.center.z);
                }
                if (distant)
                {
                    foreach (float offset in new[] { -13.5f, 13.5f })
                        BuildMedievalTower(walls, center + along * offset - facing * Vector3.forward * 0.47f,
                            material, 3.45f, 4.55f);
                }
            }

            foreach (var at in new[] { new Vector3(-edge, 0f, edge), new Vector3(edge, 0f, edge), new Vector3(edge, 0f, -edge) })
                BuildMedievalTower(walls, at, material, 4.4f, 5.35f);

            var hamlet = new GameObject("OuterHamlet").transform;
            hamlet.SetParent(root, false);
            var hamletCenter = new Vector3(0f, 0f, edge + 5.65f);
            var yardMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/Ground_Dirt.mat");
            if (yardMaterial != null)
                MeshObject("HamletYardNorth", BlobMesh(hamletCenter, 6.7f), yardMaterial, 0.009f, hamlet);

            PlaceMedieval("village_cottage", hamlet, hamletCenter + new Vector3(-2.95f, 0f, 0.55f), 153f, material, height: 4.7f);
            PlaceMedieval("farm_chicken_coop", hamlet, hamletCenter + new Vector3(0.75f, 0f, 2f), 184f, material, height: 1.65f);
            PlaceMedieval("village_stall", hamlet, hamletCenter + new Vector3(3.25f, 0f, -1.95f), 169f, material, height: 2.55f);
            PlaceMedieval("village_well", hamlet, hamletCenter + new Vector3(0.1f, 0f, -2.4f), 26f, material, height: 1.95f);
            PlaceMedieval("farm_haystack_02", hamlet, hamletCenter + new Vector3(3.7f, 0f, 1.2f), 64f, material, height: 1.95f);
            PlaceMedieval("farm_hay_bale", hamlet, hamletCenter + new Vector3(2.35f, 0f, 0.9f), 85f, material, height: 0.8f);
            PlaceMedieval("props_wheelbarrow", hamlet, hamletCenter + new Vector3(1.6f, 0f, -3.05f), 113f, material, height: 1.15f);
            PlaceMedieval("props_cart_wheel", hamlet, hamletCenter + new Vector3(-1.05f, 0f, -0.35f), 155f, material, height: 0.97f);
            PlaceMedieval("props_crate", hamlet, hamletCenter + new Vector3(3.8f, 0f, -2.95f), 33f, material, height: 0.74f);
            PlaceMedieval("props_barrel", hamlet, hamletCenter + new Vector3(4.7f, 0f, -2.3f), 42f, material, height: 0.86f);
            PlaceMedieval("props_fence_wood", hamlet, hamletCenter + new Vector3(4.7f, 0f, 3.15f), 63f, material, width: 3.2f);
            PlaceMedieval("nature_oak", hamlet, hamletCenter + new Vector3(-7.35f, 0f, 0.85f), 123f, material, height: 5.7f);
            PlaceMedieval("nature_pine", hamlet, hamletCenter + new Vector3(8.1f, 0f, 0.65f), 77f, material, height: 6.3f);
            PlaceMedieval("nature_birch", hamlet, hamletCenter + new Vector3(6.95f, 0f, 2.55f), 36f, material, height: 5.2f);
            foreach (float side in new[] { -1f, 1f })
            {
                var rock = new Vector3(24f * side, 0f, -19f * side);
                PlaceMedieval("nature_rock_mossy", root, rock, 41f * side, material, height: 0.88f);
                PlaceMedieval("nature_bush", root, rock + new Vector3(0.65f, 0f, -0.85f) * side, 93f, material, height: 0.72f);
            }
            var forest = parent.Find("QuaterniusNature");
            if (forest != null)
            {
                foreach (Transform tree in forest)
                {
                    var pos = tree.position;
                    if (Mathf.Abs(pos.x) < 8.5f && pos.z > edge && pos.z < edge + 9.8f)
                        tree.gameObject.SetActive(false);
                }
            }
        }

        static void BuildMedievalTower(Transform parent, Vector3 position, Material material, float width, float height)
        {
            var tower = PlaceMedieval("castle_tower_round_base", parent, position, 0f, material, width: width);
            FitHeight(tower, height);
            PlaceMedieval("castle_tower_round_top", parent, position + Vector3.up * height, 0f, material, width: width * 1.09f);
        }

        static GameObject PlaceMedieval(string name, Transform parent, Vector3 position, float yaw, Material material,
            float height = 0f, float width = 0f)
        {
            string suffix = name == "farm_haystack_02" ? "" : "_01";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Medieval}/mdvl_{name}{suffix}.fbx");
            if (prefab == null) throw new InvalidOperationException($"Thiếu model Avramania {name}.");
            var instance = Place(prefab, parent, position, yaw, height, width);
            SetAllMats(instance, material);
            return instance;
        }
    }
}
