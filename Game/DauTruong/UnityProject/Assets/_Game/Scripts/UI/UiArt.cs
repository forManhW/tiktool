using UnityEngine;

namespace DauTruong
{
    /// <summary>
    /// Tạo sprite UI sắc nét bằng code (bo góc 9-slice, viền phát sáng, icon Vương miện, icon Đầu lâu xương chéo)
    /// để không phụ thuộc ký tự emoji trong font TMP và đảm bảo khung giao diện mượt, nổi bật.
    /// </summary>
    public static class UiArt
    {
        public static Sprite RoundedRect(int size, int radius)
        {
            var tex = MakeTex(size, size);
            float half = (size - 1) * 0.5f;
            float r = Mathf.Min(radius, half - 1f);
            float bx = half - r, by = half - r;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = Mathf.Abs(y - half) - by;
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) - bx;
                    float dist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                                 + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
                    float a = Mathf.Clamp01(0.5f - dist);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        public static Sprite RoundedBorder(int size, int radius, int thickness)
        {
            var tex = MakeTex(size, size);
            float half = (size - 1) * 0.5f;
            float r = Mathf.Min(radius, half - 1f);
            float bx = half - r, by = half - r;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = Mathf.Abs(y - half) - by;
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) - bx;
                    float dist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                                 + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
                    float outer = Mathf.Clamp01(0.5f - dist);
                    float inner = Mathf.Clamp01(0.5f - (dist + thickness));
                    float a = Mathf.Clamp01(outer - inner);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            int b = Mathf.Max(radius, thickness + 2);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        /// <summary>Vẽ icon Vương miện vàng 3 đỉnh sắc nét (64x64, có viền tối và hạt ngọc).</summary>
        public static Sprite CrownIcon(int size = 64)
        {
            var tex = MakeTex(size, size);
            var px = new Color[size * size];

            // 7 đỉnh đa giác thân vương miện (hệ tọa độ chuẩn hóa 0..1, y=0 ở đáy)
            Vector2[] poly =
            {
                new Vector2(0.15f, 0.24f),
                new Vector2(0.85f, 0.24f),
                new Vector2(0.91f, 0.67f),
                new Vector2(0.68f, 0.48f),
                new Vector2(0.50f, 0.78f),
                new Vector2(0.32f, 0.48f),
                new Vector2(0.09f, 0.67f),
            };
            Vector2[] tips = { new Vector2(0.09f, 0.69f), new Vector2(0.50f, 0.81f), new Vector2(0.91f, 0.69f) };

            Color outlineCol = new Color(0.24f, 0.13f, 0.02f, 1f);
            Color goldTop = new Color(1f, 0.94f, 0.46f, 1f);
            Color goldBot = new Color(0.96f, 0.64f, 0.10f, 1f);
            Color bandCol = new Color(0.86f, 0.46f, 0.06f, 1f);
            Color gemCol = new Color(1f, 0.30f, 0.36f, 1f);

            float aa = 1.6f / size;
            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    var p = new Vector2(u, v);

                    float dBody = SdPolygon(p, poly);
                    float dBase = SdRoundBox(p - new Vector2(0.50f, 0.19f), new Vector2(0.37f, 0.055f), 0.03f);
                    float dTips = 1e9f;
                    foreach (var tip in tips) dTips = Mathf.Min(dTips, Vector2.Distance(p, tip) - 0.058f);
                    float dAll = Mathf.Min(dBody, Mathf.Min(dBase, dTips));

                    float alphaOut = SmoothStep(0.042f + aa, 0.042f - aa, dAll);
                    if (alphaOut <= 0.001f) { px[y * size + x] = Color.clear; continue; }

                    float fillMask = SmoothStep(aa, -aa, dAll);
                    Color fill = Color.Lerp(goldBot, goldTop, Mathf.Clamp01((v - 0.22f) / 0.58f));
                    if (v < 0.27f) fill = Color.Lerp(bandCol, fill, SmoothStep(0.23f, 0.27f, v));

                    // Viên ngọc nhỏ giữa thân vương miện
                    float dGem = Vector2.Distance(p, new Vector2(0.50f, 0.37f)) - 0.055f;
                    float gemMask = SmoothStep(aa, -aa, dGem);
                    fill = Color.Lerp(fill, gemCol, gemMask);

                    Color col = Color.Lerp(outlineCol, fill, fillMask);
                    col.a = alphaOut;
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Vẽ icon Đầu lâu xương chéo sắc nét (64x64, có viền tối và hốc mắt/mũi rõ ràng).</summary>
        public static Sprite SkullCrossbonesIcon(int size = 64)
        {
            var tex = MakeTex(size, size);
            var px = new Color[size * size];

            Color outlineCol = new Color(0.14f, 0.08f, 0.14f, 1f);
            Color boneTop = new Color(0.98f, 0.98f, 1f, 1f);
            Color boneBot = new Color(0.84f, 0.86f, 0.92f, 1f);
            Color eyeCol = new Color(0.16f, 0.09f, 0.16f, 1f);

            float aa = 1.6f / size;
            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    var p = new Vector2(u, v);

                    // Hai xương bắt chéo chữ X phía sau/dưới đầu lâu
                    float dBone1 = SdSegment(p, new Vector2(0.16f, 0.16f), new Vector2(0.84f, 0.50f)) - 0.045f;
                    float dBone2 = SdSegment(p, new Vector2(0.84f, 0.16f), new Vector2(0.16f, 0.50f)) - 0.045f;
                    float dKnobs = 1e9f;
                    Vector2[] ends =
                    {
                        new Vector2(0.14f, 0.19f), new Vector2(0.19f, 0.13f),
                        new Vector2(0.86f, 0.19f), new Vector2(0.81f, 0.13f),
                        new Vector2(0.14f, 0.47f), new Vector2(0.19f, 0.53f),
                        new Vector2(0.86f, 0.47f), new Vector2(0.81f, 0.53f),
                    };
                    foreach (var e in ends) dKnobs = Mathf.Min(dKnobs, Vector2.Distance(p, e) - 0.046f);
                    float dBones = Mathf.Min(Mathf.Min(dBone1, dBone2), dKnobs);

                    // Hộp sọ + hàm
                    float dCranium = Vector2.Distance(new Vector2((u - 0.50f) * 0.94f, v - 0.63f), Vector2.zero) - 0.255f;
                    float dJaw = SdRoundBox(p - new Vector2(0.50f, 0.37f), new Vector2(0.155f, 0.115f), 0.05f);
                    float dSkull = Mathf.Min(dCranium, dJaw);

                    float dAll = Mathf.Min(dBones, dSkull);
                    float alphaOut = SmoothStep(0.040f + aa, 0.040f - aa, dAll);
                    if (alphaOut <= 0.001f) { px[y * size + x] = Color.clear; continue; }

                    // Tô xương chéo trước, sau đó đè đầu lâu (có viền ngăn cách rõ với xương)
                    Color boneFill = Color.Lerp(boneBot, boneTop, Mathf.Clamp01(v));
                    float boneFillMask = SmoothStep(aa, -aa, dBones);
                    Color col = Color.Lerp(outlineCol, boneFill * 0.92f, boneFillMask);

                    float skullOutMask = SmoothStep(0.036f + aa, 0.036f - aa, dSkull);
                    float skullFillMask = SmoothStep(aa, -aa, dSkull);
                    Color skullCol = Color.Lerp(outlineCol, boneFill, skullFillMask);
                    col = Color.Lerp(col, skullCol, skullOutMask);

                    // Hốc mắt trái/phải + mũi + 2 rãnh răng
                    float dEyeL = Vector2.Distance(p, new Vector2(0.39f, 0.60f)) - 0.070f;
                    float dEyeR = Vector2.Distance(p, new Vector2(0.61f, 0.60f)) - 0.070f;
                    float dNose = Vector2.Distance(new Vector2((u - 0.50f) * 1.25f, v - 0.48f), Vector2.zero) - 0.044f;
                    float dTooth1 = SdSegment(p, new Vector2(0.45f, 0.28f), new Vector2(0.45f, 0.36f)) - 0.015f;
                    float dTooth2 = SdSegment(p, new Vector2(0.55f, 0.28f), new Vector2(0.55f, 0.36f)) - 0.015f;
                    float dDark = Mathf.Min(Mathf.Min(dEyeL, dEyeR), Mathf.Min(dNose, Mathf.Min(dTooth1, dTooth2)));
                    float darkMask = SmoothStep(aa, -aa, dDark) * skullFillMask;
                    col = Color.Lerp(col, eyeCol, darkMask);

                    col.a = alphaOut;
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Texture2D cachedKiWisp;

        /// <summary>Texture vệt khí cho hào quang "vận khí": các vệt sáng dài dựng đứng, lặp liền theo cả hai chiều để cuộn lên liên tục.</summary>
        public static Texture2D KiWispTexture(int w = 64, int h = 128)
        {
            if (cachedKiWisp != null) return cachedKiWisp;
            var tex = MakeTex(w, h);
            tex.wrapMode = TextureWrapMode.Repeat;
            var rng = new System.Random(7);
            var blobs = new (float u, float v, float wu, float hv, float k)[34];
            for (int i = 0; i < blobs.Length; i++)
                blobs[i] = ((float)rng.NextDouble(), (float)rng.NextDouble(), 0.035f + (float)rng.NextDouble() * 0.05f, 0.14f + (float)rng.NextDouble() * 0.22f, 0.55f + (float)rng.NextDouble() * 0.45f);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = y / (float)h, a = 0.22f;   // nền mờ để cả vỏ đọc được thành một khối sáng
                    foreach (var b in blobs)
                    {
                        float du = Mathf.Abs(u - b.u); du = Mathf.Min(du, 1f - du);
                        float dv = Mathf.Abs(v - b.v); dv = Mathf.Min(dv, 1f - dv);
                        a += b.k * Mathf.Exp(-(du * du) / (b.wu * b.wu) - (dv * dv) / (b.hv * b.hv));
                    }
                    px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            tex.SetPixels(px);
            tex.Apply(false, true);
            cachedKiWisp = tex;
            return tex;
        }

        static Texture2D cachedAuraRing;

        /// <summary>Texture vòng hào quang phát sáng đặt dưới chân nhân vật đang có hiệu ứng (có 6 vạch xoay nhẹ để nhìn rõ chuyển động).</summary>
        public static Texture2D AuraRingTexture(int size = 128)
        {
            if (cachedAuraRing != null) return cachedAuraRing;
            var tex = MakeTex(size, size);
            var px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r >= 1f) { px[y * size + x] = Color.clear; continue; }

                    float ang = Mathf.Atan2(dy, dx);
                    // Vòng sáng chính sắc nét ở r ≈ 0.78
                    float mainRing = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.075f, 2f));
                    // Vòng mảnh phụ bên trong ở r ≈ 0.56
                    float innerRing = Mathf.Exp(-Mathf.Pow((r - 0.56f) / 0.045f, 2f)) * 0.42f;
                    // 6 nhịp rãnh sáng ở vành ngoài để thấy rõ vòng đang xoay
                    float notch = 0.55f + 0.45f * Mathf.Cos(ang * 6f);
                    float outerGlow = Mathf.Exp(-Mathf.Pow((r - 0.88f) / 0.08f, 2f)) * notch * 0.65f;
                    // Ánh lan mềm ở lòng vòng
                    float fillGlow = SmoothStep(0.84f, 0.10f, r) * 0.16f;

                    float a = Mathf.Clamp01(mainRing * 0.95f + innerRing + outerGlow + fillGlow);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            cachedAuraRing = tex;
            return tex;
        }

        static Texture2D cachedCraterDecal;

        /// <summary>Texture miệng hố địa chấn + mạng vết nứt đá vỡ hướng tâm & vòng đồng tâm phát sáng dung nham (256x256).</summary>
        public static Texture2D CraterDecalTexture(int size = 256)
        {
            if (cachedCraterDecal != null) return cachedCraterDecal;
            var tex = MakeTex(size, size);
            var px = new Color[size * size];
            float half = (size - 1) * 0.5f;

            // 11 góc nứt chính bất đối xứng để tự nhiên như mặt đá vỡ thật
            float[] crackAng = { 0.08f, 0.62f, 1.18f, 1.79f, 2.34f, 2.92f, 3.48f, 4.09f, 4.66f, 5.21f, 5.78f };
            float[] crackLen = { 0.88f, 0.72f, 0.94f, 0.68f, 0.86f, 0.92f, 0.74f, 0.90f, 0.66f, 0.84f, 0.76f };

            Color dirtCol = new Color(0.24f, 0.19f, 0.14f, 1f);
            Color darkCrack = new Color(0.11f, 0.08f, 0.06f, 1f);
            // không còn dung nham: lòng khe chỉ sẫm màu đất cho hợp mặt sân
            Color magmaEdge = new Color(0.16f, 0.12f, 0.09f, 1f);
            Color magmaCore = new Color(0.09f, 0.07f, 0.05f, 1f);

            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r >= 0.99f) { px[y * size + x] = Color.clear; continue; }

                    float ang = Mathf.Atan2(dy, dx);
                    if (ang < 0f) ang += Mathf.PI * 2f;

                    // Nhiễu góc răng cưa nhẹ cho vết nứt đỡ thẳng đơ
                    float jag = Mathf.Sin(r * 22f + ang * 3f) * 0.055f + Mathf.Sin(r * 41f - ang * 5f) * 0.025f;

                    // 1) Lòng hố cháy sém ở tâm (biến dạng đa giác vỡ)
                    float polyR = 0.25f + 0.045f * Mathf.Cos(ang * 7f + 0.4f) + 0.025f * Mathf.Sin(ang * 13f);
                    float basin = SmoothStep(polyR + 0.14f, polyR * 0.35f, r);
                    float scorch = SmoothStep(0.92f, 0.18f, r) * 0.34f;

                    // 2) Các khe nứt hướng tâm thuôn nhọn dần từ tâm ra ngoài
                    float crackMask = 0f;
                    float glowMask = 0f;
                    for (int i = 0; i < crackAng.Length; i++)
                    {
                        float len = crackLen[i];
                        if (r > len) continue;
                        float dAng = Mathf.Abs(Mathf.DeltaAngle(ang * Mathf.Rad2Deg, (crackAng[i] + jag * r) * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                        float arcDist = dAng * Mathf.Max(r, 0.04f);
                        float taper = Mathf.Pow(1f - r / len, 1.35f);
                        float halfW = 0.008f + 0.028f * taper;
                        float cm = SmoothStep(halfW + 0.009f, halfW * 0.35f, arcDist);
                        crackMask = Mathf.Max(crackMask, cm);

                        // Rãnh dung nham phát sáng mạnh gần tâm, tắt dần ở ngọn
                        float lavaFade = Mathf.Clamp01(1.15f - r / (len * 0.72f));
                        float gm = SmoothStep(halfW * 0.62f + 0.005f, 0f, arcDist) * lavaFade;
                        glowMask = Mathf.Max(glowMask, gm);
                    }

                    // 3) Hai vòng nứt vỡ gạch đá đồng tâm mờ (r ≈ 0.33 và 0.52)
                    float rJit = r + 0.032f * Mathf.Sin(ang * 9f) + 0.018f * Mathf.Cos(ang * 15f + 1.1f);
                    float ring1 = SmoothStep(0.019f, 0.005f, Mathf.Abs(rJit - 0.33f)) * (0.55f + 0.45f * Mathf.Sin(ang * 5f + 0.7f));
                    float ring2 = SmoothStep(0.015f, 0.004f, Mathf.Abs(rJit - 0.52f)) * Mathf.Clamp01(0.35f + 0.65f * Mathf.Cos(ang * 4f - 0.5f));
                    crackMask = Mathf.Max(crackMask, Mathf.Max(ring1 * 0.85f, ring2 * 0.65f));
                    glowMask = Mathf.Max(glowMask, ring1 * 0.48f);

                    // Tâm miệng hố rực sáng dung nham
                    float centerLava = SmoothStep(0.24f, 0.02f, r) * 0.88f;
                    glowMask = Mathf.Max(glowMask, centerLava);

                    float alpha = Mathf.Clamp01(scorch + basin * 0.68f + crackMask * 0.95f + glowMask * 0.75f);
                    // Làm mềm mép ngoài hoàn toàn
                    alpha *= SmoothStep(0.98f, 0.78f, r);
                    if (alpha <= 0.002f) { px[y * size + x] = Color.clear; continue; }

                    Color col = Color.Lerp(dirtCol, darkCrack, Mathf.Clamp01(basin * 0.7f + crackMask));
                    Color lava = Color.Lerp(magmaEdge, magmaCore, Mathf.Clamp01(glowMask * 1.15f));
                    col = Color.Lerp(col, lava, Mathf.Clamp01(glowMask));
                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            cachedCraterDecal = tex;
            return tex;
        }

        /// <summary>Dải nền banner mờ dần mượt hai đầu (không khung hộp, không bo viền).</summary>
        public static Sprite HorizontalRibbon(int w = 256, int h = 64)
        {
            var tex = MakeTex(w, h);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                // Mềm nhẹ 2 mép trên/dưới để dải màu hòa mượt vào không gian
                float vFade = SmoothStep(0f, 0.14f, v) * SmoothStep(1f, 0.86f, v);
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float hFade = SmoothStep(0f, 0.24f, u) * SmoothStep(1f, 0.76f, u);
                    float a = hFade * vFade;
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Vệt tia sáng ngang nhọn dần về hai đầu dùng làm đường nhấn sắc nét cho banner không viền.</summary>
        public static Sprite TaperedFlare(int w = 256, int h = 16)
        {
            var tex = MakeTex(w, h);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float dy = Mathf.Abs((y + 0.5f) / h - 0.5f) * 2f;
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) / w - 0.5f) * 2f;
                    float horiz = Mathf.Pow(Mathf.Clamp01(1f - dx), 1.6f);
                    float vert = Mathf.Exp(-Mathf.Pow(dy / Mathf.Max(0.08f, horiz * 0.85f), 2f));
                    float a = Mathf.Clamp01(horiz * vert);
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        static Texture2D MakeTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        static float SmoothStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float SdRoundBox(Vector2 p, Vector2 b, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b + Vector2.one * r;
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        static float SdPolygon(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i];
                Vector2 w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y;
                bool c2 = p.y < v[j].y;
                bool c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }
    }
}
