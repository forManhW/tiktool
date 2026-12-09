using System;
using TMPro;
using UnityEngine;

namespace DauTruong
{
    [Serializable]
    public struct NamedPrefab
    {
        public string name;
        public GameObject prefab;
    }

    [Serializable]
    public struct SpriteFxAsset
    {
        public string name;
        public Material material;
        public int cols, rows, frames;
        public float fps, aspect;
    }

    /// <summary>Mọi tài nguyên game dùng lúc chạy. Do Editor/ProjectSetup điền, nằm ở Resources/GameAssets.asset.</summary>
    public class GameAssets : ScriptableObject
    {
        [Header("Nhân vật")]
        public GameObject[] fighters;
        public GameObject[] robots;
        public Material[] robotMats;
        public GameObject sword;
        public GameObject bomber;
        public GameObject stormCloud;   // mây phồng (jeremy, CC-BY 3.0), tô xám thành mây giông lúc chạy
        public GameObject lightningBolt; // tia sét vàng (Jarlan Perez, CC-BY 3.0)

        [Header("Âm thanh hiệu ứng (tách từ video intro cũ)")]
        public AudioClip sfxBomb;
        public AudioClip sfxLightning;
        public AudioClip sfxRobot;
        public GameObject iceCrystal;
        public GameObject snowflake;
        public GameObject iceWizard;      // nữ pháp sư băng (Quaternius "Hooded Adventurer", CC0)
        public GameObject iceStaff;
        public GameObject earthOrc;       // quái Orc cầm chùy (Quaternius "Ultimate Monsters", CC0)       // quyền trượng (Quaternius "Staff", CC0)    // máy bay 2 tầng thả bom (Poly by Google, CC-BY 3.0)

        [Header("Đảo")]
        public NamedPrefab[] props;

        [Header("Chữ")]
        public TMP_FontAsset font;
        public Material fontOutline;

        [Header("Vật liệu hiệu ứng")]
        public Material fx;          // hạt, tia, vòng: Particles/Unlit, nhân màu đỉnh
        public Material smoke;       // vệt khói máy bay: Particles/Unlit trong suốt, mờ dần theo màu đỉnh
        public Material shield;      // khiên bất tử & hào quang: trong suốt cộng sáng
        public Material ice;         // khối băng
        public Material bomb;
        public Material fuse;

        [Header("Sprite VFX (patch-gg/pixelfx)")]
        public SpriteFxAsset[] pixelFx;

        [Header("Shader Video Intro Overlay")]
        public Shader introOverlayShader;

        static GameAssets instance;
        public static GameAssets I => instance != null ? instance : (instance = Resources.Load<GameAssets>("GameAssets"));

        public GameObject Prop(string name)
        {
            if (props == null) return null;
            foreach (var p in props) if (p.name == name) return p.prefab;
            return null;
        }

        public bool TryPixelFx(string name, out SpriteFxAsset fxAsset)
        {
            if (pixelFx != null)
            {
                foreach (var p in pixelFx)
                    if (p.name == name && p.material != null) { fxAsset = p; return true; }
            }
            fxAsset = default;
            return false;
        }
    }
}
