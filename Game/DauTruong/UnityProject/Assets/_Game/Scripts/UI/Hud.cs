using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DauTruong
{
    public enum PopStyle { Normal, Crit, Ko, Heal }

    /// <summary>
    /// Giao diện phủ màn hình, dựng bằng code:
    /// tên + máu trên đầu, chữ hồi máu, dòng log bên trái, banner nổi bật giữa (chỉ robot & hiệu ứng toàn sàn),
    /// Bảng Vinh Danh top 3 đóng khung kèm icon Vương miện / Đầu lâu xương chéo bên phải.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static Hud I { get; private set; }

        RectTransform canvasRt, tagLayer, popLayer;
        TMP_FontAsset font;
        Material outline;
        Camera cam;

        // Sprite UI tạo bằng code
        Sprite round18, round16, round12, round8, border18, border16, border12;
        Sprite bannerRibbon, bannerFlare;
        Sprite crownSprite, skullSprite;

        sealed class Tag
        {
            public RectTransform rt, frameRt, pillRt, hpBgRt, timerBgRt;
            public CanvasGroup group;
            public Image frameGlow, frameBg, frameBorder, pillBg, pillBorder, fill, timerFill;
            public TextMeshProUGUI name, buffs;
            public string shownName, shownBuffs;
            public bool wasBuffed;
        }
        readonly Dictionary<Fighter, Tag> tags = new Dictionary<Fighter, Tag>();
        readonly Stack<Tag> tagPool = new Stack<Tag>();

        sealed class PopItem
        {
            public TextMeshProUGUI text;
            public Vector3 world;
            public float t;
        }
        readonly List<PopItem> pops = new List<PopItem>();
        readonly Stack<TextMeshProUGUI> popPool = new Stack<TextMeshProUGUI>();

        sealed class FeedLine
        {
            public TextMeshProUGUI text;
            public float until;
        }
        readonly List<FeedLine> feed = new List<FeedLine>();
        RectTransform feedBox;

        // Banner điện ảnh không viền hộp (dải mờ dần hai đầu + tia sáng mảnh trên/dưới)
        RectTransform bannerRoot;
        CanvasGroup bannerGroup;
        Image bannerBackdrop, bannerColorWash, bannerTopFlare, bannerBotFlare, bannerTopCore, bannerBotCore;
        TextMeshProUGUI bannerSub, bannerBig;
        Color bannerAccent = new Color(1f, 0.84f, 0.29f, 1f);
        float bannerUntil, bannerT;

        // Bảng Vinh Danh Top 3 bên góc phải
        sealed class BoardRow
        {
            public GameObject go;
            public TextMeshProUGUI name, wins, deaths;
        }
        RectTransform boardPanel;
        readonly BoardRow[] boardRows = new BoardRow[3];
        TextMeshProUGUI boardEmpty;
        readonly List<Fighter> topBuf = new List<Fighter>(3);


        void Awake()
        {
            I = this;
            font = GameAssets.I.font;
            outline = GameAssets.I.fontOutline;
            BuildSprites();
            BuildCanvas();
        }

        void Start() { cam = CameraRig.I != null ? CameraRig.I.Cam : Camera.main; RefreshBoard(); }

        void BuildSprites()
        {
            round18 = UiArt.RoundedRect(64, 18);
            round16 = UiArt.RoundedRect(64, 16);
            round12 = UiArt.RoundedRect(48, 12);
            round8 = UiArt.RoundedRect(32, 8);
            border18 = UiArt.RoundedBorder(64, 18, 4);
            border16 = UiArt.RoundedBorder(64, 16, 4);
            border12 = UiArt.RoundedBorder(48, 12, 2);
            bannerRibbon = UiArt.HorizontalRibbon(256, 64);
            bannerFlare = UiArt.TaperedFlare(256, 16);
            crownSprite = UiArt.CrownIcon(64);
            skullSprite = UiArt.SkullCrossbonesIcon(64);
        }

        // ---------------------------------------------------------------- dựng khung
        void BuildCanvas()
        {
            var go = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRt = (RectTransform)go.transform;

            tagLayer = Layer("Ten_Tren_Dau");
            popLayer = Layer("Chu_No");

            feedBox = Layer("Thong_Bao");
            Anchor(feedBox, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -18f), new Vector2(440f, 180f));

            BuildBanner();
            BuildBoard();

        }

        void BuildBanner()
        {
            bannerRoot = new GameObject("Banner_Khung", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            bannerRoot.SetParent(canvasRt, false);
            Anchor(bannerRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -210f), new Vector2(720f, 66f));   // thấp gọn để ít che model hiệu ứng lớn
            bannerGroup = bannerRoot.GetComponent<CanvasGroup>();

            // Dải nền tối mờ dần mượt hai đầu (không khung hộp, không đường viền bo góc)
            bannerBackdrop = PlainImg(bannerRoot, "Dai_Nen", bannerRibbon, new Color(0.03f, 0.05f, 0.11f, 0.84f));
            Stretch(bannerBackdrop.rectTransform, 0f, 2f, 0f, -2f);

            // Lớp ánh màu hiệu ứng lan mềm ở trung tâm dải
            bannerColorWash = PlainImg(bannerRoot, "Anh_Mau", bannerRibbon, new Color(1f, 0.84f, 0.29f, 0.26f));
            Stretch(bannerColorWash.rectTransform, 48f, 5f, -48f, -5f);

            // Tia sáng ngang sắc mảnh nhọn hai đầu phía trên & phía dưới
            bannerTopFlare = PlainImg(bannerRoot, "Tia_Tren", bannerFlare, bannerAccent);
            Anchor(bannerTopFlare.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(640f, 8f));
            bannerTopCore = PlainImg(bannerRoot, "Loi_Tia_Tren", bannerFlare, Color.white);
            Anchor(bannerTopCore.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(360f, 3f));

            bannerBotFlare = PlainImg(bannerRoot, "Tia_Duoi", bannerFlare, bannerAccent);
            Anchor(bannerBotFlare.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(520f, 7f));
            bannerBotCore = PlainImg(bannerRoot, "Loi_Tia_Duoi", bannerFlare, Color.white);
            Anchor(bannerBotCore.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(280f, 2.5f));

            // Dòng tên hiệu ứng nổi trực tiếp không đóng khung pill, giãn chữ thoáng kiểu điện ảnh
            bannerSub = Text(bannerRoot, "Ten_Hieu_Ung", 14f, TextAlignmentOptions.Center, true);
            bannerSub.fontStyle = FontStyles.Bold;
            bannerSub.characterSpacing = 7f;
            Anchor(bannerSub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -5f), new Vector2(600f, 20f));

            // Tên người tặng lớn, sắc nét nổi bật phía dưới
            bannerBig = Text(bannerRoot, "Ten_Nguoi_Tang", 28f, TextAlignmentOptions.Center, true);
            bannerBig.fontStyle = FontStyles.Bold;
            bannerBig.overflowMode = TextOverflowModes.Ellipsis;
            Anchor(bannerBig.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(600f, 38f));

            bannerRoot.gameObject.SetActive(false);
        }

        void BuildBoard()
        {
            const float width = 346f;
            boardPanel = new GameObject("Bang_Vinh_Danh", typeof(RectTransform)).GetComponent<RectTransform>();
            boardPanel.SetParent(canvasRt, false);
            Anchor(boardPanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -18f), new Vector2(width, 186f));

            // Bóng đổ + viền phát sáng vàng hoàng gia
            var shadow = SlicedImg(boardPanel, "Bong", round16, new Color(0f, 0f, 0f, 0.48f));
            Stretch(shadow.rectTransform, -3f, -8f, -3f, 2f);

            var glow = SlicedImg(boardPanel, "Hao_Quang", round16, new Color(0.98f, 0.78f, 0.22f, 0.22f));
            Stretch(glow.rectTransform, -5f, -5f, -5f, -5f);

            // Nền bảng xanh đêm bóng mờ
            var body = SlicedImg(boardPanel, "Nen", round16, new Color(0.06f, 0.09f, 0.165f, 0.92f));
            Stretch(body.rectTransform, 0f, 0f, 0f, 0f);

            // Thanh tiêu đề màu vàng nâu hoàng gia
            var header = new GameObject("Tieu_De", typeof(RectTransform)).GetComponent<RectTransform>();
            header.SetParent(boardPanel, false);
            Anchor(header, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(width - 8f, 44f));

            var headerBg = SlicedImg(header, "Nen_TD", round12, new Color(0.22f, 0.16f, 0.06f, 0.96f));
            Stretch(headerBg.rectTransform, 0f, 0f, 0f, 0f);

            var divider = PlainImg(boardPanel, "Vach_Vang", null, new Color(0.98f, 0.78f, 0.25f, 0.90f));
            Anchor(divider.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(width - 14f, 2.5f));

            // Icon vương miện 2 bên tiêu đề BẢNG VINH DANH
            var crownL = PlainImg(header, "Vuong_Mien_L", crownSprite, Color.white);
            Anchor(crownL.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(28f, 0f), new Vector2(24f, 24f));
            var crownR = PlainImg(header, "Vuong_Mien_R", crownSprite, Color.white);
            Anchor(crownR.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-28f, 0f), new Vector2(24f, 24f));

            var title = Text(header, "Chu_TD", 20f, TextAlignmentOptions.Center, true);
            title.fontStyle = FontStyles.Bold;
            title.color = new Color(1f, 0.87f, 0.36f, 1f);
            title.text = "BẢNG VINH DANH";
            Stretch(title.rectTransform, 44f, 0f, -44f, 0f);

            // Viền vàng kim bọc toàn bộ bảng
            var border = SlicedImg(boardPanel, "Vien_Vang", border16, new Color(0.97f, 0.77f, 0.25f, 0.95f));
            Stretch(border.rectTransform, 0f, 0f, 0f, 0f);

            // 3 dòng Top 3 (hạng 1 vàng, hạng 2 bạc, hạng 3 đồng)
            Color[] badgeCols =
            {
                new Color(1f, 0.84f, 0.26f, 1f),
                new Color(0.82f, 0.87f, 0.94f, 1f),
                new Color(0.88f, 0.56f, 0.32f, 1f),
            };
            Color[] rowTints =
            {
                new Color(0.20f, 0.18f, 0.12f, 0.92f),
                new Color(0.11f, 0.15f, 0.25f, 0.88f),
                new Color(0.11f, 0.15f, 0.25f, 0.84f),
            };

            for (int i = 0; i < 3; i++)
            {
                var rowRt = new GameObject("Hang_" + (i + 1), typeof(RectTransform)).GetComponent<RectTransform>();
                rowRt.SetParent(boardPanel, false);
                Anchor(rowRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -56f - i * 41f), new Vector2(width - 20f, 36f));

                var rowBg = SlicedImg(rowRt, "Nen_Hang", round12, rowTints[i]);
                Stretch(rowBg.rectTransform, 0f, 0f, 0f, 0f);

                // Thanh màu nhấn hạng bên trái
                var bar = SlicedImg(rowRt, "Thanh_Hang", round8, badgeCols[i]);
                Anchor(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(4.5f, 30f));

                // Huy hiệu số hạng 1 / 2 / 3
                var badge = SlicedImg(rowRt, "Huy_Hieu", round8, badgeCols[i]);
                Anchor(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(22f, 0f), new Vector2(24f, 24f));
                var rankTxt = Text(badge.rectTransform, "So", 16f, TextAlignmentOptions.Center, false);
                rankTxt.fontStyle = FontStyles.Bold;
                rankTxt.color = new Color(0.12f, 0.09f, 0.04f, 1f);
                rankTxt.text = (i + 1).ToString();
                Stretch(rankTxt.rectTransform, 0f, 0f, 0f, 0f);

                // Tên người chơi (tự cắt dấu ... nếu quá dài)
                var nameTxt = Text(rowRt, "Ten", 17.5f, TextAlignmentOptions.MidlineLeft, true);
                nameTxt.overflowMode = TextOverflowModes.Ellipsis;
                nameTxt.color = i == 0 ? new Color(1f, 0.96f, 0.82f, 1f) : Color.white;
                Anchor(nameTxt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(42f, 0f), new Vector2(158f, 30f));

                // Icon Vương miện + số điểm Sống
                var crownImg = PlainImg(rowRt, "Icon_Song", crownSprite, Color.white);
                Anchor(crownImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(216f, 0f), new Vector2(20f, 20f));
                var winsTxt = Text(rowRt, "Diem_Song", 18f, TextAlignmentOptions.MidlineLeft, true);
                winsTxt.fontStyle = FontStyles.Bold;
                winsTxt.color = new Color(0.49f, 1f, 0.60f, 1f);
                Anchor(winsTxt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(229f, 0f), new Vector2(36f, 30f));

                // Icon Đầu lâu xương chéo + số lần Chết
                var skullImg = PlainImg(rowRt, "Icon_Chet", skullSprite, Color.white);
                Anchor(skullImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(276f, 0f), new Vector2(20f, 20f));
                var deathsTxt = Text(rowRt, "Diem_Chet", 18f, TextAlignmentOptions.MidlineLeft, true);
                deathsTxt.fontStyle = FontStyles.Bold;
                deathsTxt.color = new Color(1f, 0.52f, 0.56f, 1f);
                Anchor(deathsTxt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(289f, 0f), new Vector2(36f, 30f));

                rowRt.gameObject.SetActive(false);
                boardRows[i] = new BoardRow { go = rowRt.gameObject, name = nameTxt, wins = winsTxt, deaths = deathsTxt };
            }

            boardEmpty = Text(boardPanel, "Trong", 16f, TextAlignmentOptions.Center, false);
            boardEmpty.color = new Color(0.62f, 0.70f, 0.82f, 0.9f);
            boardEmpty.text = "Chờ võ sĩ vào đảo...";
            Anchor(boardEmpty.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(width - 24f, 30f));
        }

        RectTransform Layer(string name)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(canvasRt, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(right, top);
        }

        static Image SlicedImg(Transform parent, string name, Sprite sp, Color color)
        {
            var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Image PlainImg(Transform parent, string name, Sprite sp, Color color)
        {
            var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = sp;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        TextMeshProUGUI Text(Transform parent, string name, float size, TextAlignmentOptions align, bool withOutline)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = font;
            if (withOutline && outline != null) t.fontSharedMaterial = outline;
            t.fontSize = size;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.richText = true;
            t.color = Color.white;
            return t;
        }

        // ---------------------------------------------------------------- tên trên đầu
        public void Attach(Fighter f)
        {
            if (tags.ContainsKey(f)) return;
            var tag = tagPool.Count > 0 ? tagPool.Pop() : MakeTag();
            tag.rt.gameObject.SetActive(true);
            tags[f] = tag;
            tag.shownName = null;
            tag.shownBuffs = null;
        }

        public void Detach(Fighter f)
        {
            if (!tags.TryGetValue(f, out var tag)) return;
            tag.rt.gameObject.SetActive(false);
            tagPool.Push(tag);
            tags.Remove(f);
        }

        Tag MakeTag()
        {
            var rt = new GameObject("Ten", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            rt.SetParent(tagLayer, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(240f, 76f);
            var group = rt.GetComponent<CanvasGroup>();

            // Khung bọc nổi bật cho người đang có hiệu ứng (ẩn khi không có buff)
            var frameRt = new GameObject("Khung_Buff", typeof(RectTransform)).GetComponent<RectTransform>();
            frameRt.SetParent(rt, false);
            Anchor(frameRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(168f, 52f));

            var frameGlow = SlicedImg(frameRt, "Hao_Quang", round12, new Color(1f, 0.84f, 0.29f, 0.28f));
            Stretch(frameGlow.rectTransform, -4f, -4f, -4f, -4f);
            var frameBg = SlicedImg(frameRt, "Nen", round12, new Color(0.055f, 0.085f, 0.165f, 0.90f));
            Stretch(frameBg.rectTransform, 0f, 0f, 0f, 0f);
            var frameBorder = SlicedImg(frameRt, "Vien", border12, new Color(1f, 0.84f, 0.29f, 0.95f));
            Stretch(frameBorder.rectTransform, 0f, 0f, 0f, 0f);

            // Nhãn tag hiệu ứng đóng khung pill ôm ngay viền trên bảng tên (thay mũi tên)
            var pillRt = new GameObject("Tag_Hieu_Ung", typeof(RectTransform)).GetComponent<RectTransform>();
            pillRt.SetParent(rt, false);
            Anchor(pillRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(116f, 22f));
            var pillBg = SlicedImg(pillRt, "Nen_Tag", round8, new Color(0.10f, 0.14f, 0.26f, 0.95f));
            Stretch(pillBg.rectTransform, 0f, 0f, 0f, 0f);
            var pillBorder = SlicedImg(pillRt, "Vien_Tag", border12, new Color(1f, 0.84f, 0.29f, 0.92f));
            Stretch(pillBorder.rectTransform, 0f, 0f, 0f, 0f);

            var buffs = Text(pillRt, "Hieu_Ung", 13.5f, TextAlignmentOptions.Center, true);
            buffs.fontStyle = FontStyles.Bold;
            Stretch(buffs.rectTransform, 6f, 0f, -6f, 0f);

            // Tên nhân vật (đủ chiều cao 34px cho dấu tiếng Việt cỡ chữ 21px, không bị Ellipsis cắt mất dòng)
            var name = Text(rt, "Ten", 19f, TextAlignmentOptions.Center, true);
            name.fontStyle = FontStyles.Bold;
            name.overflowMode = TextOverflowModes.Ellipsis;
            Anchor(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(216f, 34f));

            // Thanh máu
            var hpBg = new GameObject("Mau_Nen", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            hpBg.transform.SetParent(rt, false);
            hpBg.color = new Color(0f, 0f, 0f, 0.62f);
            hpBg.raycastTarget = false;
            Anchor(hpBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(76f, 8f));
            var fill = new GameObject("Mau", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fill.transform.SetParent(hpBg.transform, false);
            fill.raycastTarget = false;
            var frt = fill.rectTransform;
            frt.anchorMin = new Vector2(0f, 0f); frt.anchorMax = new Vector2(1f, 1f);
            frt.pivot = new Vector2(0f, 0.5f);
            frt.offsetMin = new Vector2(1.5f, 1.5f); frt.offsetMax = new Vector2(-1.5f, -1.5f);

            // Thanh đếm ngược thời lượng buff mảnh ngay dưới thanh máu
            var timerBg = new GameObject("Dem_Nguoc_Nen", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            timerBg.transform.SetParent(rt, false);
            timerBg.color = new Color(0f, 0f, 0f, 0.65f);
            timerBg.raycastTarget = false;
            Anchor(timerBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(110f, 4f));
            var timerFill = new GameObject("Dem_Nguoc", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            timerFill.transform.SetParent(timerBg.transform, false);
            timerFill.raycastTarget = false;
            var trt = timerFill.rectTransform;
            trt.anchorMin = new Vector2(0f, 0f); trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0f, 0.5f);
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;

            frameRt.gameObject.SetActive(false);
            pillRt.gameObject.SetActive(false);
            timerBg.gameObject.SetActive(false);

            return new Tag
            {
                rt = rt, group = group,
                frameRt = frameRt, frameGlow = frameGlow, frameBg = frameBg, frameBorder = frameBorder,
                pillRt = pillRt, pillBg = pillBg, pillBorder = pillBorder,
                hpBgRt = hpBg.rectTransform, fill = fill,
                timerBgRt = timerBg.rectTransform, timerFill = timerFill,
                name = name, buffs = buffs,
            };
        }

        readonly StringBuilder sb = new StringBuilder();

        void UpdateTags()
        {
            if (cam == null) return;
            float pulse = 0.24f + Mathf.Sin(Time.time * 7f) * 0.08f;

            foreach (var kv in tags)
            {
                var f = kv.Key; var tag = kv.Value;
                var sp = cam.WorldToScreenPoint(f.Pos + Vector3.up * (f.Height + 0.25f));
                bool vis = sp.z > 0f && f.State != "ko";
                if (tag.rt.gameObject.activeSelf != vis) tag.rt.gameObject.SetActive(vis);
                if (!vis) continue;
                tag.rt.position = new Vector3(sp.x, sp.y, 0f);

                if (tag.shownName != f.Name) { tag.name.text = f.Name; tag.shownName = f.Name; }

                string primary = f.PrimaryBuffKey;
                bool hasBuff = primary != null;

                // Đẩy toàn bộ bảng tên có hiệu ứng lên lớp trên cùng để không bao giờ bị đè khuất
                if (hasBuff) tag.rt.SetAsLastSibling();

                float pct = f.MaxHp > 0f ? Mathf.Clamp01(f.Hp / f.MaxHp) : 0f;
                tag.fill.rectTransform.anchorMax = new Vector2(pct, 1f);
                tag.fill.color = pct < 0.3f ? new Color(1f, 0.3f, 0.35f) : new Color(0.3f, 0.9f, 0.45f);

                // Tạo chuỗi tag hiệu ứng (chỉ gắn lên người chủ động tạo hiệu ứng; người gọi Đóng băng nhận tag BĂNG trong lúc đối thủ đang bị băng)
                sb.Clear();
                int buffCount = 0;
                foreach (var k in Cfg.BuffKeys)
                {
                    if (k == "frozen" || f.Buffs[k] <= 0f) continue;
                    if (buffCount > 0) sb.Append(" <color=#ffffffaa>•</color> ");
                    sb.Append(Cfg.BuffTag[k]);
                    int waiting = f.BuffQueue[k].Count;
                    if (waiting > 0) sb.Append($"<color=#ffffff> x{waiting + 1}</color>");   // số lượt còn lại kể cả lượt đang chạy
                    buffCount++;
                }
                if (ArenaGame.I != null && ArenaGame.I.IsActiveFreezeCaster(f))
                {
                    if (buffCount > 0) sb.Append(" <color=#ffffffaa>•</color> ");
                    sb.Append(Cfg.BuffTag["frozen"]);
                    buffCount++;
                }
                string b = sb.ToString();
                if (tag.shownBuffs != b)
                {
                    tag.buffs.text = b;
                    tag.shownBuffs = b;
                }

                if (hasBuff)
                {
                    var accent = Rnd.Hex(Fighter.BuffColorHex(primary));
                    tag.group.alpha = 1f;
                    tag.name.fontSize = 20.5f;
                    tag.name.color = new Color(1f, 0.97f, 0.86f, 1f);

                    float nameW = Mathf.Clamp(tag.name.preferredWidth + 28f, 132f, 226f);
                    float pillW = Mathf.Clamp(tag.buffs.preferredWidth + 24f, 76f, 212f);
                    float cardW = Mathf.Max(nameW, pillW + 10f);

                    tag.name.rectTransform.anchoredPosition = new Vector2(0f, 18f);
                    tag.name.rectTransform.sizeDelta = new Vector2(cardW - 14f, 34f);

                    if (!tag.frameRt.gameObject.activeSelf) tag.frameRt.gameObject.SetActive(true);
                    tag.frameRt.sizeDelta = new Vector2(cardW, 56f);
                    tag.frameBorder.color = new Color(accent.r, accent.g, accent.b, 0.96f);
                    tag.frameGlow.color = new Color(accent.r, accent.g, accent.b, pulse);

                    if (!tag.pillRt.gameObject.activeSelf) tag.pillRt.gameObject.SetActive(true);
                    tag.pillRt.anchoredPosition = new Vector2(0f, 50f);
                    tag.pillRt.sizeDelta = new Vector2(pillW, 22f);
                    tag.pillBg.color = Color.Lerp(new Color(0.06f, 0.09f, 0.18f, 0.96f), accent, 0.24f);
                    tag.pillBorder.color = new Color(accent.r, accent.g, accent.b, 0.95f);

                    float barW = cardW - 22f;
                    if (!tag.hpBgRt.gameObject.activeSelf) tag.hpBgRt.gameObject.SetActive(true);
                    tag.hpBgRt.anchoredPosition = new Vector2(0f, 11f);
                    tag.hpBgRt.sizeDelta = new Vector2(barW, 7.5f);

                    if (!tag.timerBgRt.gameObject.activeSelf) tag.timerBgRt.gameObject.SetActive(true);
                    tag.timerBgRt.anchoredPosition = new Vector2(0f, 4.5f);
                    tag.timerBgRt.sizeDelta = new Vector2(barW, 4f);
                    tag.timerFill.rectTransform.anchorMax = new Vector2(f.PrimaryBuffFraction, 1f);
                    tag.timerFill.color = accent;
                }
                else
                {
                    if (tag.frameRt.gameObject.activeSelf) tag.frameRt.gameObject.SetActive(false);
                    if (tag.timerBgRt.gameObject.activeSelf) tag.timerBgRt.gameObject.SetActive(false);
                    if (tag.pillRt.gameObject.activeSelf) tag.pillRt.gameObject.SetActive(false);

                    // Giữ rõ nét tên của mọi người (không làm mờ), vẫn nổi bật người có buff nhờ khung VIP + lớp trên cùng + vòng chân
                    tag.group.alpha = 1f;
                    tag.name.fontSize = 19f;
                    tag.name.color = Color.white;
                    tag.name.rectTransform.anchoredPosition = new Vector2(0f, 13f);
                    tag.name.rectTransform.sizeDelta = new Vector2(216f, 34f);

                    if (!tag.hpBgRt.gameObject.activeSelf) tag.hpBgRt.gameObject.SetActive(true);
                    tag.hpBgRt.anchoredPosition = new Vector2(0f, 5f);
                    tag.hpBgRt.sizeDelta = new Vector2(72f, 8f);
                }
                tag.wasBuffed = hasBuff;
            }
        }

        // ---------------------------------------------------------------- chữ nổi (chỉ dùng cho số hồi máu)
        public void Pop(Vector3 world, string text, PopStyle style)
        {
            if (cam == null) return;
            var sp = cam.WorldToScreenPoint(world);
            if (sp.z <= 0f) return;
            var t = popPool.Count > 0 ? popPool.Pop() : Text(popLayer, "Chu", 28f, TextAlignmentOptions.Center, true);
            t.gameObject.SetActive(true);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = Vector2.zero;
            t.rectTransform.sizeDelta = new Vector2(300f, 60f);
            t.text = text;
            switch (style)
            {
                case PopStyle.Crit: t.fontSize = 40f; t.color = new Color(1f, 0.85f, 0.2f); break;
                case PopStyle.Ko: t.fontSize = 52f; t.color = new Color(1f, 0.3f, 0.35f); break;
                case PopStyle.Heal: t.fontSize = 30f; t.color = new Color(0.4f, 1f, 0.55f); break;
                default: t.fontSize = 28f; t.color = Color.white; break;
            }
            pops.Add(new PopItem { text = t, world = world, t = 0f });
        }

        void UpdatePops(float dt)
        {
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i];
                p.t += dt / 0.8f;
                if (p.t >= 1f || cam == null)
                {
                    p.text.gameObject.SetActive(false);
                    popPool.Push(p.text);
                    pops.RemoveAt(i);
                    continue;
                }
                var sp = cam.WorldToScreenPoint(p.world);
                float rise = Mathf.Sqrt(p.t) * 60f * canvasRt.localScale.y;
                float pop = p.t < 0.15f ? Mathf.Lerp(0.6f, 1.15f, p.t / 0.15f) : Mathf.Lerp(1.15f, 1f, (p.t - 0.15f) / 0.85f);
                p.text.rectTransform.position = new Vector3(sp.x, sp.y + rise, 0f);
                p.text.rectTransform.localScale = Vector3.one * pop;
                var c = p.text.color; c.a = p.t < 0.6f ? 1f : 1f - (p.t - 0.6f) / 0.4f;
                p.text.color = c;
            }
        }

        // ---------------------------------------------------------------- thông báo góc trái, banner lớn giữa, Bảng Vinh Danh
        public void Feed(string text, bool gift = false)
        {
            var t = Text(feedBox, "Dong", 19f, TextAlignmentOptions.TopLeft, true);
            t.text = text;
            t.color = gift ? new Color(1f, 0.86f, 0.34f) : Color.white;
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0f, 1f);
            t.rectTransform.pivot = new Vector2(0f, 1f);
            t.rectTransform.sizeDelta = new Vector2(440f, 26f);
            feed.Insert(0, new FeedLine { text = t, until = Time.time + 7f });
            while (feed.Count > 6) { Destroy(feed[feed.Count - 1].text.gameObject); feed.RemoveAt(feed.Count - 1); }
            LayoutFeed();
        }

        void LayoutFeed()
        {
            for (int i = 0; i < feed.Count; i++) feed[i].text.rectTransform.anchoredPosition = new Vector2(0f, -i * 27f);
        }

        void UpdateFeed()
        {
            bool changed = false;
            for (int i = feed.Count - 1; i >= 0; i--)
            {
                if (Time.time < feed[i].until) continue;
                Destroy(feed[i].text.gameObject);
                feed.RemoveAt(i);
                changed = true;
            }
            if (changed) LayoutFeed();
        }

        public void ShowBanner(string big, string small, uint accentHex = 0xffd54fu)
        {
            bannerAccent = Rnd.Hex(accentHex);
            bannerSub.text = small;
            bannerSub.color = Color.Lerp(bannerAccent, Color.white, 0.32f);
            bannerBig.text = big;

            bannerColorWash.color = new Color(bannerAccent.r, bannerAccent.g, bannerAccent.b, 0.28f);
            bannerTopFlare.color = new Color(bannerAccent.r, bannerAccent.g, bannerAccent.b, 0.96f);
            bannerBotFlare.color = new Color(bannerAccent.r, bannerAccent.g, bannerAccent.b, 0.88f);
            bannerTopCore.color = new Color(1f, 1f, 1f, 0.95f);
            bannerBotCore.color = new Color(1f, 1f, 1f, 0.82f);

            bannerRoot.gameObject.SetActive(true);
            bannerGroup.alpha = 0f;
            bannerUntil = Time.time + 2.3f;
            bannerT = 0f;
        }

        void UpdateBanner(float dt)
        {
            if (bannerRoot == null || !bannerRoot.gameObject.activeSelf) return;
            bannerT += dt;
            float remain = bannerUntil - Time.time;
            if (remain <= 0f) { bannerRoot.gameObject.SetActive(false); return; }

            // Lướt ngang sắc gọn vào giữa + bung vệt sáng rồi tan mượt
            float slideIn = 1f - Mathf.Pow(1f - Mathf.Clamp01(bannerT / 0.20f), 3f);
            float xOff = Mathf.Lerp(-90f, 0f, slideIn);
            bannerRoot.anchoredPosition = new Vector2(xOff, -210f);

            float sx = bannerT < 0.18f ? Mathf.Lerp(0.86f, 1.03f, bannerT / 0.18f) : Mathf.Lerp(1.03f, 1f, Mathf.Clamp01((bannerT - 0.18f) / 0.16f));
            bannerRoot.localScale = new Vector3(sx, 1f, 1f);

            float alphaIn = Mathf.Clamp01(bannerT / 0.14f);
            float alphaOut = Mathf.Clamp01(remain / 0.28f);
            bannerGroup.alpha = Mathf.Min(alphaIn, alphaOut);

            float pulse = 0.22f + Mathf.Sin(bannerT * 9f) * 0.08f;
            bannerColorWash.color = new Color(bannerAccent.r, bannerAccent.g, bannerAccent.b, pulse);
            float flareScale = 1f + Mathf.Sin(bannerT * 10f) * 0.06f;
            bannerTopFlare.rectTransform.localScale = new Vector3(flareScale, 1f, 1f);
            bannerBotFlare.rectTransform.localScale = new Vector3(flareScale, 1f, 1f);
        }

        public void RefreshBoard()
        {
            if (boardPanel == null || ArenaGame.I == null) return;
            topBuf.Clear();
            foreach (var f in ArenaGame.I.Top(3)) topBuf.Add(f);

            for (int i = 0; i < 3; i++)
            {
                if (i < topBuf.Count)
                {
                    var f = topBuf[i];
                    boardRows[i].go.SetActive(true);
                    boardRows[i].name.text = f.Name;
                    boardRows[i].wins.text = f.Wins.ToString();
                    boardRows[i].deaths.text = f.Deaths.ToString();
                }
                else
                {
                    boardRows[i].go.SetActive(false);
                }
            }

            bool empty = topBuf.Count == 0;
            boardEmpty.gameObject.SetActive(empty);
            float height = empty ? 98f : 58f + topBuf.Count * 41f;
            boardPanel.sizeDelta = new Vector2(boardPanel.sizeDelta.x, height);
            ArenaGame.I.StateDirty = true;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            UpdateTags();
            UpdatePops(dt);
            UpdateFeed();
            UpdateBanner(dt);
        }
    }
}
