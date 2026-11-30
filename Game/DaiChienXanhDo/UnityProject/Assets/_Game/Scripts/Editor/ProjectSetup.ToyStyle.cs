using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DaiChienXanhDo.EditorTools
{
    /// <summary>
    /// Phong cách đã chốt: "Đồ chơi nhựa low-poly" (xem Game/DaiChienXanhDo/PHONG_CACH_DO_HOA.md).
    /// Chạy SAU khi sân đã dựng xong: chỉnh màu/vật liệu theo bảng màu, bỏ đồ trang trí lệch phong cách, chỉnh ánh sáng.
    /// Không dựng lại sân, nên giữ nguyên bố cục của các bước trước.
    /// </summary>
    public static partial class ProjectSetup
    {
        // Bảng màu (khớp PHONG_CACH_DO_HOA.md)
        static readonly Color ToyGrass = Hex("#8DBF5A");
        static readonly Color ToyDirt = Hex("#D9B77E");
        static readonly Color ToyCream = Hex("#EADBBE");
        static readonly Color ToyCreamShade = Hex("#C9B48E");
        static readonly Color ToyRock = Hex("#9AA3AD");
        static readonly Color ToyLeaf = Hex("#4FA35B");
        static readonly Color ToyPine = Hex("#3F8A4E");
        static readonly Color ToyBark = Hex("#8A5A3B");
        static readonly Color ToyBlue = Hex("#2D7DFF");
        static readonly Color ToyRed = Hex("#FF3B3B");

        [MenuItem("Dai Chien Xanh Do/Áp phong cách đồ chơi nhựa")]
        public static void ApplyToyStyle()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            ApplyToyStyleInScene();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Không lưu được scene Main.");
            AssetDatabase.SaveAssets();
            Debug.Log("[ToyStyle] Đã áp phong cách đồ chơi nhựa cho sân đấu.");
        }

        static void ApplyToyStyleInScene()
        {
            var markings = GameObject.Find("ArenaMarkings")?.transform;
            if (markings != null)
            {
                // Bỏ ngôi sao / vòng vàng / vạch màu chéo sân: đồ trang trí không được dùng xanh-đỏ-vàng
                foreach (string name in new[] { "CenterGoldStar", "CenterGoldOuterRing", "CenterGoldInnerRing", "CenterSlateRing",
                                                "ClashLineGold", "ClashLineBlue", "ClashLineRed" })
                {
                    var t = markings.Find(name);
                    if (t != null) Object.DestroyImmediate(t.gameObject);
                }
                // Quảng trường giữa sân + sân trước lâu đài: đá xây màu kem
                var cream = ToyMat("Toy_StoneCream", ToyCream, 0.25f);
                var creamShade = ToyMat("Toy_StoneCreamShade", ToyCreamShade, 0.25f);
                SetMarkings(markings, cream, "CenterStonePad", "YardPad_Blue", "YardPad_Red");
                SetMarkings(markings, creamShade, "YardOuterSlate_Blue", "YardOuterSlate_Red", "YardGoldRim_Blue", "YardGoldRim_Red", "RoadTrimStones");
                // Vòng quanh lâu đài thuộc phe: giữ màu phe chuẩn
                SetMarkings(markings, ToyMat("Toy_TeamBlue", ToyBlue, 0.35f), "YardTeamRing_Blue");
                SetMarkings(markings, ToyMat("Toy_TeamRed", ToyRed, 0.35f), "YardTeamRing_Red");
            }

            // Cỏ + đường đất: màu phẳng, bỏ texture ảnh chụp
            FlattenMaterial("Ground_Grass", ToyGrass, 0.1f);
            FlattenMaterial("Arena_ForestRoad", ToyDirt, 0.1f, keepAlpha: true);
            FlattenMaterial("Ground_Dirt", ToyDirt, 0.1f);

            // Tường, đồ xây Avramania (dùng chung 1 ảnh màu): ngả ấm về tông kem
            TintMaterial("Arena_Avramania", new Color(1f, 0.95f, 0.86f), 0.3f);

            // Lâu đài: thân màu kem (như đồ xếp hình), mái mang màu phe
            TintMaterial("Castle_Blue_Stone", ToyCream, 0.3f);
            TintMaterial("Castle_Red_Stone", ToyCream, 0.3f);
            TintMaterial("Castle_Neutral", ToyCream, 0.3f);
            TintMaterial("Castle_Blue_Roof", ToyBlue, 0.35f);
            TintMaterial("Castle_Red_Roof", ToyRed, 0.35f);

            // Cây, đá, bụi: bảng màu chung
            TintMaterial("Nature_Oak", ToyLeaf, 0.3f);
            TintMaterial("Nature_Bush", ToyLeaf, 0.3f);
            TintMaterial("Nature_Fern", ToyLeaf, 0.3f);
            TintMaterial("Nature_Pine", ToyPine, 0.3f);
            TintMaterial("Nature_Bark", ToyBark, 0.25f);
            TintMaterial("Nature_Rock", ToyRock, 0.25f);

            // Bụi cây Kenney sát chân tường đang mang màu lạ (xanh ngọc): sơn lại xanh lá
            var rim = GameObject.Find("FieldRimDecor");
            if (rim != null)
            {
                var leaf = ToyMat("Toy_Leaf", ToyLeaf, 0.3f);
                foreach (var r in rim.GetComponentsInChildren<Renderer>(true))
                {
                    var arr = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < arr.Length; i++) arr[i] = leaf;
                    r.sharedMaterials = arr;
                }
            }

            // Ánh sáng: nắng ấm, bóng mềm, không sương ngả xanh
            var sun = Object.FindFirstObjectByType<Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.color = Hex("#FFF1DC");
                sun.intensity = 1.0f; // 1.35 + bỏ texture + ánh sáng tuyến tính làm sân chói trắng
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.75f;
                RenderSettings.sun = sun;
            }
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#8FA3BA");
            RenderSettings.ambientEquatorColor = Hex("#8C8778");
            RenderSettings.ambientGroundColor = Hex("#574F42");

            // Hậu kỳ: màu tươi nhưng không gắt (đồ chơi chứ không phải neon)
            var volume = Object.FindFirstObjectByType<Volume>();
            if (volume != null && volume.sharedProfile != null)
            {
                if (volume.sharedProfile.TryGet<ColorAdjustments>(out var color))
                {
                    color.saturation.Override(12f);
                    color.contrast.Override(10f);
                    color.postExposure.Override(-0.2f); // trước +0.12: cộng nắng mạnh làm cỏ/đất cháy trắng
                }
                if (volume.sharedProfile.TryGet<Bloom>(out var bloom))
                {
                    bloom.threshold.Override(1.15f); // chỉ lửa, điện, pha lê lõi mới phát sáng
                    bloom.intensity.Override(0.6f);
                }
                if (volume.sharedProfile.TryGet<Vignette>(out var vignette)) vignette.intensity.Override(0.12f);
                EditorUtility.SetDirty(volume.sharedProfile);
            }
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        /// <summary>Vật liệu nhựa mờ màu phẳng (tạo mới hoặc cập nhật).</summary>
        static Material ToyMat(string name, Color color, float smoothness)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Bỏ texture ảnh chụp (màu + normal), chỉ giữ màu phẳng.</summary>
        static void FlattenMaterial(string name, Color color, float smoothness, bool keepAlpha = false)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/{name}.mat");
            if (m == null) return;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
            if (m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
            if (keepAlpha && m.HasProperty("_BaseColor")) color.a = m.GetColor("_BaseColor").a;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
        }

        /// <summary>Đổi màu nền (giữ texture nếu có, vd. ảnh màu dùng chung của bộ low-poly) + độ bóng nhựa.</summary>
        static void TintMaterial(string name, Color color, float smoothness)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/{name}.mat");
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
        }
    }
}
