using System;
using UnityEngine;

namespace BanhCuoi100Tang
{
    [Serializable]
    public struct NamedAudioClip
    {
        public string key;
        public AudioClip clip;
    }

    /// <summary>
    /// Kho tài nguyên Phase 5 (Real 3D Cake Tiers + Real 3D Cake Slices + 3-Effect Studio):
    /// Toàn bộ mô hình bánh 3D thật dùng smooth normals 60° và vật liệu Candy-Gloss URP/Lit đồng nhất.
    /// Lưu tại Assets/_Game/Resources/GameAssets.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Banh Cuoi 100 Tang/Game Assets")]
    public class GameAssets : ScriptableObject
    {
        [Header("Nhạc nền (Kevin MacLeod - CC-BY 4.0)")]
        public AudioClip bgmNormal;
        public AudioClip bgmIntense;
        public AudioClip bgmSneaky;

        [Header("Âm thanh hiệu ứng (SFX)")]
        public NamedAudioClip[] sfxClips;

        [Header("Tầng bánh 3D thật xếp chồng (flat-topped, plateless, URP smooth 60°)")]
        public GameObject[] cakeTierPrefabs;

        [Header("Lát bánh 3D thật cho mảnh rơi / bị đập vỡ")]
        public GameObject[] cakeSlicePrefabs;

        [Header("Bánh sinh nhật có nến (chỉ dùng cho đỉnh thắng / trang trí đặc biệt)")]
        public GameObject[] heroCakePrefabs;

        [Header("Texture Đế & Bánh (Assets/_Game/Art/Textures)")]
        public Texture2D texCakeSponge;
        public Texture2D texCakeDaLon;
        public Texture2D texCakeBanhChung;
        public Texture2D texBasePedestal;

        [Header("8 Texture VFX (Assets/_Game/VFX/Textures)")]
        public Texture2D fxConfettiTex;
        public Texture2D fxFireTex;
        public Texture2D fxSmokeTex;
        public Texture2D fxStarTex;
        public Texture2D fxGlowTex;
        public Texture2D fxCreamSplatTex;
        public Texture2D fxImpactRingTex;
        public Texture2D fxCrackDecalTex;

        [Header("8 Material VFX URP (Additive / AlphaBlended)")]
        public Material fxFireMaterial;
        public Material fxGlowMaterial;
        public Material fxImpactRingMaterial;
        public Material fxStarMaterial;
        public Material fxConfettiMaterial;
        public Material fxSmokeMaterial;
        public Material fxCreamSplatMaterial;
        public Material fxCrackDecalMaterial;

        [Header("Vật liệu Candy-Gloss URP đồng nhất")]
        public Material cakeBaseMaterial;
        public Material cakeDalonMaterial;
        public Material cakeBanhChungMaterial;
        public Material cakeFrostingMaterial;
        public Material pedestalMaterial;
        public Material groundMaterial;
        public Material tinyTreatsMaterial;
        public Material foodKitMaterial;
        public Material skyDomeMaterial;

        // Giữ tương thích nhẹ (để trống trong Phase 5)
        [HideInInspector] public GameObject[] foodToppingPrefabs;
        [HideInInspector] public GameObject[] tinyTreatsToppingPrefabs;
        [HideInInspector] public GameObject strawberryPrefab;
        [HideInInspector] public GameObject cherriesPrefab;
        [HideInInspector] public GameObject whippedCreamPrefab;
        [HideInInspector] public GameObject chocolatePrefab;
        [HideInInspector] public GameObject cupcakePrefab;
        [HideInInspector] public GameObject chefPrefab;
        [HideInInspector] public GameObject pedestalPrefab;

        static GameAssets instance;
        public static GameAssets I
        {
            get
            {
                if (instance == null) instance = Resources.Load<GameAssets>("GameAssets");
                if (instance == null) instance = CreateInstance<GameAssets>();
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
        }

        public AudioClip FindSfx(string key)
        {
            if (string.IsNullOrEmpty(key) || sfxClips == null) return null;
            for (int i = 0; i < sfxClips.Length; i++)
            {
                if (string.Equals(sfxClips[i].key, key, StringComparison.OrdinalIgnoreCase))
                    return sfxClips[i].clip;
            }
            return null;
        }
    }
}
