using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo.UI
{
    public class LudoUiBuilder : MonoBehaviour
    {
        public static void BuildCanvasUI(GameObject rootGo)
        {
            // 0. Canvas & Scaler setup
            var canvas = rootGo.GetComponent<Canvas>();
            if (canvas == null) canvas = rootGo.AddComponent<Canvas>();
            var cam = Camera.main ?? GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 100;

            var scaler = rootGo.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = rootGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var raycaster = rootGo.GetComponent<GraphicRaycaster>();
            if (raycaster == null) raycaster = rootGo.AddComponent<GraphicRaycaster>();

            // 1. Build 4 High-Fidelity Corner HUD Cards in side gutters
            var hudMgr = rootGo.GetComponent<HudManagerView>();
            if (hudMgr == null) hudMgr = rootGo.AddComponent<HudManagerView>();
            hudMgr.CornerCards = new PlayerHudCardView[4];

            Vector2[] cornerAnchors = new Vector2[]
            {
                new Vector2(0f, 0f), // Bottom-Left (Local)
                new Vector2(0f, 1f), // Top-Left
                new Vector2(1f, 1f), // Top-Right
                new Vector2(1f, 0f)  // Bottom-Right
            };

            Vector2[] cornerPositions = new Vector2[]
            {
                new Vector2(40f, 40f),
                new Vector2(40f, -40f),
                new Vector2(-40f, -40f),
                new Vector2(-40f, 40f)
            };

            Vector2[] cornerPivots = new Vector2[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0f)
            };

            Color[] defaultSeatColors = new Color[]
            {
                new Color(0.92f, 0.22f, 0.22f), // Red
                new Color(0.18f, 0.75f, 0.32f), // Green
                new Color(0.98f, 0.78f, 0.12f), // Yellow
                new Color(0.15f, 0.52f, 0.95f)  // Blue
            };

            for (int i = 0; i < 4; i++)
            {
                hudMgr.CornerCards[i] = CreateHudCard(
                    rootGo.transform,
                    $"HUDCard_Corner{i}",
                    cornerAnchors[i],
                    cornerPositions[i],
                    cornerPivots[i],
                    defaultSeatColors[i]
                );
            }

            // 2. Build High-Fidelity Dice Roller & Turn Timer Widget
            var diceView = rootGo.GetComponent<DiceRollerView>();
            if (diceView == null) diceView = rootGo.AddComponent<DiceRollerView>();

            var timerView = rootGo.GetComponent<TurnTimerRingView>();
            if (timerView == null) timerView = rootGo.AddComponent<TurnTimerRingView>();
            CreateDiceAndTimerWidget(rootGo.transform, diceView, timerView);

            // 3. Build Turn Announcement & Action Banner
            var bannerView = rootGo.GetComponent<TurnAnnouncementBannerView>();
            if (bannerView == null) bannerView = rootGo.AddComponent<TurnAnnouncementBannerView>();
            CreateAnnouncementBanner(rootGo.transform, bannerView);

            // 4. Build Matchmaking Modal Overlay
            CreateMatchmakingPanel(rootGo.transform);

            // 5. Build Celebratory Game Over Popup
            CreateGameOverPopup(rootGo.transform);
        }

        private static void CreateAnnouncementBanner(Transform parent, TurnAnnouncementBannerView bannerView)
        {
            var bannerGo = new GameObject("TurnAnnouncementBanner");
            bannerGo.transform.SetParent(parent, false);

            var rt = bannerGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -14f);
            rt.sizeDelta = new Vector2(640f, 108f);

            var bgImg = bannerGo.AddComponent<Image>();
            bgImg.sprite = UiSpriteGenerator.CreatePanelSprite(
                640, 108, 24,
                new Color(0.08f, 0.10f, 0.15f, 0.96f),
                new Color(0.35f, 0.45f, 0.60f, 0.90f),
                2, true
            );
            bgImg.raycastTarget = false;

            // Accent bottom glowing strip
            var borderGo = new GameObject("AccentBorder");
            borderGo.transform.SetParent(bannerGo.transform, false);
            var borderRt = borderGo.AddComponent<RectTransform>();
            borderRt.anchorMin = new Vector2(0.08f, 0f);
            borderRt.anchorMax = new Vector2(0.92f, 0f);
            borderRt.pivot = new Vector2(0.5f, 0f);
            borderRt.anchoredPosition = Vector2.zero;
            borderRt.sizeDelta = new Vector2(0f, 4.5f);
            var borderImg = borderGo.AddComponent<Image>();
            borderImg.color = new Color(1.0f, 0.85f, 0.20f);
            borderImg.raycastTarget = false;

            // Player Avatar / Color Badge Disk
            var badgeGo = new GameObject("PlayerBadge");
            badgeGo.transform.SetParent(bannerGo.transform, false);
            var badgeRt = badgeGo.AddComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0f, 0.5f);
            badgeRt.anchorMax = new Vector2(0f, 0.5f);
            badgeRt.pivot = new Vector2(0f, 0.5f);
            badgeRt.anchoredPosition = new Vector2(22f, 0f);
            badgeRt.sizeDelta = new Vector2(58f, 58f);
            var badgeImg = badgeGo.AddComponent<Image>();
            badgeImg.sprite = UiSpriteGenerator.CreateAvatarPlateSprite(64, Color.white);
            badgeImg.raycastTarget = false;

            // Headline Text
            var headGo = new GameObject("HeadlineText");
            headGo.transform.SetParent(bannerGo.transform, false);
            var headRt = headGo.AddComponent<RectTransform>();
            headRt.anchorMin = new Vector2(0f, 0.5f);
            headRt.anchorMax = new Vector2(1f, 1f);
            headRt.anchoredPosition = new Vector2(96f, -8f);
            headRt.sizeDelta = new Vector2(-116f, 48f);
            var headText = headGo.AddComponent<TextMeshProUGUI>();
            headText.text = "LUDO ROYALE";
            headText.fontSize = 32;
            headText.fontStyle = FontStyles.Bold;
            headText.characterSpacing = 1.5f;
            headText.color = Color.white;
            headText.alignment = TextAlignmentOptions.MidlineLeft;
            headText.raycastTarget = false;

            // Detail / Guidance Subtext
            var detailGo = new GameObject("DetailText");
            detailGo.transform.SetParent(bannerGo.transform, false);
            var detailRt = detailGo.AddComponent<RectTransform>();
            detailRt.anchorMin = new Vector2(0f, 0f);
            detailRt.anchorMax = new Vector2(1f, 0.5f);
            detailRt.anchoredPosition = new Vector2(96f, 8f);
            detailRt.sizeDelta = new Vector2(-116f, 36f);
            var detailText = detailGo.AddComponent<TextMeshProUGUI>();
            detailText.text = "Waiting for game to begin...";
            detailText.fontSize = 20;
            detailText.fontStyle = FontStyles.Italic;
            detailText.color = new Color(0.80f, 0.84f, 0.92f);
            detailText.alignment = TextAlignmentOptions.MidlineLeft;
            detailText.raycastTarget = false;

            bannerView.BindComponents(bgImg, borderImg, badgeImg, headText, detailText);
        }

        private static PlayerHudCardView CreateHudCard(
            Transform parent,
            string name,
            Vector2 anchor,
            Vector2 pos,
            Vector2 pivot,
            Color teamColor)
        {
            var cardGo = new GameObject(name);
            cardGo.transform.SetParent(parent, false);

            var rt = cardGo.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(360f, 118f);

            // Card Panel Background
            var bg = cardGo.AddComponent<Image>();
            bg.sprite = UiSpriteGenerator.CreatePanelSprite(
                360, 118, 22,
                new Color(0.10f, 0.13f, 0.18f, 0.94f),
                new Color(0.25f, 0.32f, 0.44f, 0.85f),
                2, true
            );

            // Turn Active Glowing Outline
            var glowGo = new GameObject("TurnGlow");
            glowGo.transform.SetParent(cardGo.transform, false);
            var glowRt = glowGo.AddComponent<RectTransform>();
            glowRt.anchorMin = Vector2.zero;
            glowRt.anchorMax = Vector2.one;
            glowRt.sizeDelta = new Vector2(8f, 8f);
            var glowImg = glowGo.AddComponent<Image>();
            glowImg.sprite = UiSpriteGenerator.CreatePanelSprite(
                368, 126, 24,
                new Color(1f, 0.85f, 0.2f, 0.15f),
                new Color(1f, 0.85f, 0.2f, 0.95f),
                3, false
            );
            glowImg.raycastTarget = false;
            glowGo.SetActive(false);

            // Vertical Team Accent Strip
            var stripGo = new GameObject("TeamAccentStrip");
            stripGo.transform.SetParent(cardGo.transform, false);
            var stripRt = stripGo.AddComponent<RectTransform>();
            bool isRightSide = (anchor.x > 0.5f);
            stripRt.anchorMin = isRightSide ? new Vector2(1f, 0.15f) : new Vector2(0f, 0.15f);
            stripRt.anchorMax = isRightSide ? new Vector2(1f, 0.85f) : new Vector2(0f, 0.85f);
            stripRt.pivot = isRightSide ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f);
            stripRt.anchoredPosition = isRightSide ? new Vector2(-4f, 0f) : new Vector2(4f, 0f);
            stripRt.sizeDelta = new Vector2(5f, 0f);
            var stripImg = stripGo.AddComponent<Image>();
            stripImg.color = teamColor;
            stripImg.raycastTarget = false;

            // Avatar Container
            var avatarGo = new GameObject("AvatarPlate");
            avatarGo.transform.SetParent(cardGo.transform, false);
            var avatarRt = avatarGo.AddComponent<RectTransform>();
            avatarRt.anchorMin = new Vector2(0f, 0.5f);
            avatarRt.anchorMax = new Vector2(0f, 0.5f);
            avatarRt.pivot = new Vector2(0f, 0.5f);
            avatarRt.anchoredPosition = new Vector2(16f, 0f);
            avatarRt.sizeDelta = new Vector2(68f, 68f);
            var borderImg = avatarGo.AddComponent<Image>();
            borderImg.sprite = UiSpriteGenerator.CreateAvatarPlateSprite(64, teamColor);
            borderImg.raycastTarget = false;

            // Floating Golden Crown Icon above avatar (active on player turn)
            var crownGo = new GameObject("TurnCrown");
            crownGo.transform.SetParent(avatarGo.transform, false);
            var crownRt = crownGo.AddComponent<RectTransform>();
            crownRt.anchorMin = new Vector2(0.5f, 1f);
            crownRt.anchorMax = new Vector2(0.5f, 1f);
            crownRt.pivot = new Vector2(0.5f, 0f);
            crownRt.anchoredPosition = new Vector2(0f, 2f);
            crownRt.sizeDelta = new Vector2(28f, 22f);
            var crownImg = crownGo.AddComponent<Image>();
            crownImg.sprite = UiSpriteGenerator.CreateCrownSprite(32);
            crownImg.raycastTarget = false;
            crownGo.SetActive(false);

            // Player Name Text
            var nameGo = new GameObject("NameText");
            nameGo.transform.SetParent(cardGo.transform, false);
            var nameRt = nameGo.AddComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0f, 0.5f);
            nameRt.anchorMax = new Vector2(1f, 1f);
            nameRt.anchoredPosition = new Vector2(98f, -14f);
            nameRt.sizeDelta = new Vector2(-110f, 44f);
            var nameText = nameGo.AddComponent<TextMeshProUGUI>();
            nameText.text = "Player";
            nameText.fontSize = 32;
            nameText.fontStyle = FontStyles.Bold;
            nameText.color = Color.white;
            nameText.alignment = TextAlignmentOptions.MidlineLeft;
            nameText.raycastTarget = false;

            // Player Role Subtitle Text
            var roleGo = new GameObject("RoleText");
            roleGo.transform.SetParent(cardGo.transform, false);
            var roleRt = roleGo.AddComponent<RectTransform>();
            roleRt.anchorMin = new Vector2(0f, 0f);
            roleRt.anchorMax = new Vector2(1f, 0.5f);
            roleRt.anchoredPosition = new Vector2(98f, 10f);
            roleRt.sizeDelta = new Vector2(-110f, 30f);
            var roleText = roleGo.AddComponent<TextMeshProUGUI>();
            roleText.text = "PLAYER";
            roleText.fontSize = 20;
            roleText.fontStyle = FontStyles.Bold;
            roleText.characterSpacing = 1f;
            roleText.color = new Color(0.65f, 0.72f, 0.85f);
            roleText.alignment = TextAlignmentOptions.MidlineLeft;
            roleText.raycastTarget = false;

            // 3 Faceted Jewel Streak Pips (Consecutive 6s)
            var pips = new Image[3];
            for (int p = 0; p < 3; p++)
            {
                var pipGo = new GameObject($"StreakJewel_{p}");
                pipGo.transform.SetParent(cardGo.transform, false);
                var prt = pipGo.AddComponent<RectTransform>();
                prt.anchorMin = new Vector2(1f, 0.5f);
                prt.anchorMax = new Vector2(1f, 0.5f);
                prt.pivot = new Vector2(1f, 0.5f);
                prt.anchoredPosition = new Vector2(-18f - ((2 - p) * 20f), -14f);
                prt.sizeDelta = new Vector2(16f, 16f);
                var pimg = pipGo.AddComponent<Image>();
                pimg.sprite = UiSpriteGenerator.CreateJewelPipSprite(24, new Color(1.0f, 0.85f, 0.20f));
                pimg.color = new Color(0.25f, 0.28f, 0.35f, 0.45f);
                pimg.raycastTarget = false;
                pips[p] = pimg;
            }

            // Offline / Auto-Play Pill Badge
            var badgeGo = new GameObject("OfflineBadge");
            badgeGo.transform.SetParent(cardGo.transform, false);
            var badgeRt = badgeGo.AddComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(1f, 1f);
            badgeRt.anchorMax = new Vector2(1f, 1f);
            badgeRt.pivot = new Vector2(1f, 1f);
            badgeRt.anchoredPosition = new Vector2(-12f, -8f);
            badgeRt.sizeDelta = new Vector2(96f, 26f);
            var badgeImg = badgeGo.AddComponent<Image>();
            badgeImg.sprite = UiSpriteGenerator.CreatePanelSprite(76, 20, 8, new Color(0.85f, 0.20f, 0.20f, 0.95f), new Color(1f, 0.4f, 0.4f), 1, false);
            badgeImg.raycastTarget = false;

            var badgeTextGo = new GameObject("Text");
            badgeTextGo.transform.SetParent(badgeGo.transform, false);
            var btr = badgeTextGo.AddComponent<RectTransform>();
            btr.anchorMin = Vector2.zero;
            btr.anchorMax = Vector2.one;
            btr.sizeDelta = Vector2.zero;
            var bt = badgeTextGo.AddComponent<TextMeshProUGUI>();
            bt.text = "AUTO";
            bt.fontSize = 18;
            bt.fontStyle = FontStyles.Bold;
            bt.color = Color.white;
            bt.alignment = TextAlignmentOptions.Center;
            bt.raycastTarget = false;
            badgeGo.SetActive(false);

            var cardView = cardGo.AddComponent<PlayerHudCardView>();
            cardView.BindComponents(nameText, roleText, borderImg, borderImg, glowImg, crownGo, stripImg, badgeGo, pips);
            return cardView;
        }

        private static void CreateDiceAndTimerWidget(Transform parent, DiceRollerView diceView, TurnTimerRingView timerView)
        {
            var widgetGo = new GameObject("DiceWidgetContainer");
            widgetGo.transform.SetParent(parent, false);

            var rt = widgetGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 28f);
            rt.sizeDelta = new Vector2(150f, 150f);

            // Floating guidance pill directly above dice pedestal
            var hintGo = new GameObject("DiceHintPill");
            hintGo.transform.SetParent(widgetGo.transform, false);
            var hintRt = hintGo.AddComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0.5f, 1f);
            hintRt.anchorMax = new Vector2(0.5f, 1f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.anchoredPosition = new Vector2(0f, 8f);
            hintRt.sizeDelta = new Vector2(640f, 52f);

            var hintBg = hintGo.AddComponent<Image>();
            hintBg.sprite = UiSpriteGenerator.CreatePanelSprite(
                640, 52, 20,
                new Color(0.10f, 0.13f, 0.18f, 0.94f),
                new Color(0.95f, 0.80f, 0.25f, 0.80f),
                2, true
            );
            hintBg.raycastTarget = false;

            var hintTextGo = new GameObject("Text");
            hintTextGo.transform.SetParent(hintGo.transform, false);
            var htrt = hintTextGo.AddComponent<RectTransform>();
            htrt.anchorMin = Vector2.zero;
            htrt.anchorMax = Vector2.one;
            htrt.sizeDelta = Vector2.zero;
            var hintText = hintTextGo.AddComponent<TextMeshProUGUI>();
            hintText.text = "WAITING...";
            hintText.fontSize = 22;
            hintText.fontStyle = FontStyles.Bold;
            hintText.characterSpacing = 1f;
            hintText.enableWordWrapping = false;
            hintText.color = new Color(1.0f, 0.88f, 0.25f);
            hintText.alignment = TextAlignmentOptions.Center;
            hintText.raycastTarget = false;

            // Luxury Dice Pedestal Base (Gold beveled rim + velvet center)
            var pedestalGo = new GameObject("DicePedestal");
            pedestalGo.transform.SetParent(widgetGo.transform, false);
            var pedRt = pedestalGo.AddComponent<RectTransform>();
            pedRt.anchorMin = Vector2.zero;
            pedRt.anchorMax = Vector2.one;
            pedRt.sizeDelta = Vector2.zero;
            var pedImg = pedestalGo.AddComponent<Image>();
            pedImg.sprite = UiSpriteGenerator.CreateDicePedestalSprite(150);
            pedImg.raycastTarget = false;

            // Glowing aura behind roll button when active
            var glowGo = new GameObject("DiceGlow");
            glowGo.transform.SetParent(widgetGo.transform, false);
            var glowRt = glowGo.AddComponent<RectTransform>();
            glowRt.anchorMin = Vector2.zero;
            glowRt.anchorMax = Vector2.one;
            glowRt.sizeDelta = new Vector2(24f, 24f);
            var glowImg = glowGo.AddComponent<Image>();
            glowImg.sprite = Board2D.BoardSpriteGenerator.CreateCircleSprite(128, false);
            glowImg.color = new Color(1.0f, 0.85f, 0.2f, 0.6f);
            glowImg.raycastTarget = false;
            glowGo.SetActive(false);

            // Timer Ring Background Track
            var ringBgGo = new GameObject("TimerRingBg");
            ringBgGo.transform.SetParent(widgetGo.transform, false);
            var rbgRt = ringBgGo.AddComponent<RectTransform>();
            rbgRt.anchorMin = Vector2.zero;
            rbgRt.anchorMax = Vector2.one;
            rbgRt.sizeDelta = new Vector2(-10f, -10f);
            var rbgImg = ringBgGo.AddComponent<Image>();
            rbgImg.sprite = Board2D.BoardSpriteGenerator.CreateCircleSprite(128, true);
            rbgImg.color = new Color(0.20f, 0.22f, 0.28f, 0.45f);
            rbgImg.raycastTarget = false;

            // Timer Ring Filled Progress
            var ringGo = new GameObject("TimerRingFilled");
            ringGo.transform.SetParent(widgetGo.transform, false);
            var ringRt = ringGo.AddComponent<RectTransform>();
            ringRt.anchorMin = Vector2.zero;
            ringRt.anchorMax = Vector2.one;
            ringRt.sizeDelta = new Vector2(-10f, -10f);
            var ringImg = ringGo.AddComponent<Image>();
            ringImg.sprite = Board2D.BoardSpriteGenerator.CreateCircleSprite(128, true);
            ringImg.type = Image.Type.Filled;
            ringImg.fillMethod = Image.FillMethod.Radial360;
            ringImg.fillOrigin = (int)Image.Origin360.Top;
            ringImg.fillAmount = 1f;
            ringImg.color = new Color(0.18f, 0.88f, 0.40f);
            ringImg.raycastTarget = false;

            timerView.BindComponents(ringImg);

            // 3D Embossed Dice Roll Button in center of pedestal
            var btnGo = new GameObject("RollDiceButton");
            btnGo.transform.SetParent(widgetGo.transform, false);
            var btnRt = btnGo.AddComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0.5f);
            btnRt.anchorMax = new Vector2(0.5f, 0.5f);
            btnRt.pivot = new Vector2(0.5f, 0.5f);
            btnRt.anchoredPosition = Vector2.zero;
            btnRt.sizeDelta = new Vector2(104f, 104f);

            var btnImg = btnGo.AddComponent<Image>();
            btnImg.sprite = Board2D.BoardSpriteGenerator.CreateDiceFaceSprite(6, 128);
            var btn = btnGo.AddComponent<Button>();
            btnGo.transform.SetAsLastSibling();

            diceView.BindComponents(btn, btnImg, glowImg, hintText);
        }

        private static void CreateMatchmakingPanel(Transform parent)
        {
            var panelGo = new GameObject("MatchmakingPanel");
            panelGo.transform.SetParent(parent, false);

            var mmView = panelGo.AddComponent<MatchmakingView>();

            var rt = panelGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            // Fullscreen backdrop dimming
            var bg = panelGo.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.06f, 0.08f, 0.80f);

            // Centered Modal Dialog Card
            var modalGo = new GameObject("ModalDialog");
            modalGo.transform.SetParent(panelGo.transform, false);
            var modalRt = modalGo.AddComponent<RectTransform>();
            modalRt.anchorMin = new Vector2(0.5f, 0.5f);
            modalRt.anchorMax = new Vector2(0.5f, 0.5f);
            modalRt.pivot = new Vector2(0.5f, 0.5f);
            modalRt.anchoredPosition = Vector2.zero;
            modalRt.sizeDelta = new Vector2(640f, 580f);

            var modalImg = modalGo.AddComponent<Image>();
            modalImg.sprite = UiSpriteGenerator.CreatePanelSprite(
                640, 580, 28,
                new Color(0.10f, 0.13f, 0.19f, 0.98f),
                new Color(0.95f, 0.80f, 0.25f, 0.92f),
                3, true
            );

            // Trophy / Game Emblem at top of modal
            var trophyGo = new GameObject("EmblemIcon");
            trophyGo.transform.SetParent(modalGo.transform, false);
            var trRt = trophyGo.AddComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0.5f, 1f);
            trRt.anchorMax = new Vector2(0.5f, 1f);
            trRt.pivot = new Vector2(0.5f, 1f);
            trRt.anchoredPosition = new Vector2(0f, -24f);
            trRt.sizeDelta = new Vector2(56f, 56f);
            var trophyImg = trophyGo.AddComponent<Image>();
            trophyImg.sprite = UiSpriteGenerator.CreateTrophySprite(64);
            trophyImg.raycastTarget = false;

            // Title
            var titleGo = new GameObject("Title");
            titleGo.transform.SetParent(modalGo.transform, false);
            var trt = titleGo.AddComponent<RectTransform>();
            trt.anchoredPosition = new Vector2(0f, 150f);
            trt.sizeDelta = new Vector2(580f, 66f);
            var tt = titleGo.AddComponent<TextMeshProUGUI>();
            tt.text = "LUDO ROYALE";
            tt.fontSize = 56;
            tt.fontStyle = FontStyles.Bold;
            tt.characterSpacing = 2f;
            tt.color = new Color(1.0f, 0.88f, 0.30f);
            tt.alignment = TextAlignmentOptions.Center;

            // Subtitle
            var subGo = new GameObject("Subtitle");
            subGo.transform.SetParent(modalGo.transform, false);
            var subRt = subGo.AddComponent<RectTransform>();
            subRt.anchoredPosition = new Vector2(0f, 100f);
            subRt.sizeDelta = new Vector2(580f, 32f);
            var subt = subGo.AddComponent<TextMeshProUGUI>();
            subt.text = "MULTIPLAYER MATCHMAKING";
            subt.fontSize = 24;
            subt.fontStyle = FontStyles.Bold;
            subt.characterSpacing = 2f;
            subt.color = new Color(0.65f, 0.75f, 0.90f);
            subt.alignment = TextAlignmentOptions.Center;

            // Name Input Container
            var inputGo = new GameObject("NameInputField");
            inputGo.transform.SetParent(modalGo.transform, false);
            var irt = inputGo.AddComponent<RectTransform>();
            irt.anchoredPosition = new Vector2(0f, 26f);
            irt.sizeDelta = new Vector2(460f, 64f);
            var inputBg = inputGo.AddComponent<Image>();
            inputBg.sprite = UiSpriteGenerator.CreatePanelSprite(
                460, 64, 16,
                new Color(0.16f, 0.20f, 0.28f, 0.95f),
                new Color(0.35f, 0.44f, 0.60f, 0.90f),
                2, false
            );

            var inputField = inputGo.AddComponent<TMP_InputField>();

            // Viewport & Text
            var textAreaGo = new GameObject("Text Area");
            textAreaGo.transform.SetParent(inputGo.transform, false);
            var tart = textAreaGo.AddComponent<RectTransform>();
            tart.anchorMin = Vector2.zero;
            tart.anchorMax = Vector2.one;
            tart.sizeDelta = Vector2.zero;
            tart.offsetMin = new Vector2(16f, 4f);
            tart.offsetMax = new Vector2(-16f, -4f);
            var rectMask = textAreaGo.AddComponent<RectMask2D>();
            rectMask.padding = new Vector4(-4f, -4f, -4f, -4f);

            var placeholderGo = new GameObject("Placeholder");
            placeholderGo.transform.SetParent(textAreaGo.transform, false);
            var prt = placeholderGo.AddComponent<RectTransform>();
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.one;
            prt.sizeDelta = Vector2.zero;
            var placeholder = placeholderGo.AddComponent<TextMeshProUGUI>();
            placeholder.text = "Enter your display name...";
            placeholder.fontSize = 28;
            placeholder.fontStyle = FontStyles.Italic;
            placeholder.color = new Color(0.60f, 0.68f, 0.80f, 0.6f);
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            var layoutElement = placeholderGo.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(textAreaGo.transform, false);
            var tr = textGo.AddComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.sizeDelta = Vector2.zero;
            var text = textGo.AddComponent<TextMeshProUGUI>();
            text.text = "";
            text.fontSize = 28;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.richText = true;

            inputField.textViewport = tart;
            inputField.textComponent = text;
            inputField.placeholder = placeholder;
            inputField.fontAsset = text.font;
            inputField.text = $"Player_{UnityEngine.Random.Range(100, 999)}";

            // 2P / 4P Mode Selector Buttons
            var btn2Go = new GameObject("TwoPlayerBtn");
            btn2Go.transform.SetParent(modalGo.transform, false);
            var b2rt = btn2Go.AddComponent<RectTransform>();
            b2rt.anchoredPosition = new Vector2(-125f, -62f);
            b2rt.sizeDelta = new Vector2(230f, 68f);
            var b2Img = btn2Go.AddComponent<Image>();
            b2Img.sprite = UiSpriteGenerator.CreateButtonSprite(
                230, 68, 16,
                new Color(0.18f, 0.75f, 0.38f),
                new Color(0.10f, 0.50f, 0.22f),
                new Color(0.35f, 0.90f, 0.50f), 2
            );
            var b2Btn = btn2Go.AddComponent<Button>();

            var b2tGo = new GameObject("Text");
            b2tGo.transform.SetParent(btn2Go.transform, false);
            var b2trt = b2tGo.AddComponent<RectTransform>();
            b2trt.sizeDelta = new Vector2(230f, 68f);
            var b2t = b2tGo.AddComponent<TextMeshProUGUI>();
            b2t.text = "2 PLAYERS\n<size=18><color=#E0E7FF>1v1 Duel</color></size>";
            b2t.fontSize = 26;
            b2t.fontStyle = FontStyles.Bold;
            b2t.color = Color.white;
            b2t.alignment = TextAlignmentOptions.Center;
            b2t.raycastTarget = false;

            var btn4Go = new GameObject("FourPlayerBtn");
            btn4Go.transform.SetParent(modalGo.transform, false);
            var b4rt = btn4Go.AddComponent<RectTransform>();
            b4rt.anchoredPosition = new Vector2(125f, -62f);
            b4rt.sizeDelta = new Vector2(230f, 68f);
            var b4Img = btn4Go.AddComponent<Image>();
            b4Img.sprite = UiSpriteGenerator.CreateButtonSprite(
                230, 68, 16,
                new Color(0.20f, 0.24f, 0.34f),
                new Color(0.12f, 0.15f, 0.22f),
                new Color(0.32f, 0.38f, 0.52f), 2
            );
            var b4Btn = btn4Go.AddComponent<Button>();

            var b4tGo = new GameObject("Text");
            b4tGo.transform.SetParent(btn4Go.transform, false);
            var b4trt = b4tGo.AddComponent<RectTransform>();
            b4trt.sizeDelta = new Vector2(230f, 68f);
            var b4t = b4tGo.AddComponent<TextMeshProUGUI>();
            b4t.text = "4 PLAYERS\n<size=18><color=#A0AEC0>Classic FFA</color></size>";
            b4t.fontSize = 26;
            b4t.fontStyle = FontStyles.Bold;
            b4t.color = Color.white;
            b4t.alignment = TextAlignmentOptions.Center;
            b4t.raycastTarget = false;

            // Big Juicy Action Button ("PLAY NOW")
            var qpGo = new GameObject("QuickPlayBtn");
            qpGo.transform.SetParent(modalGo.transform, false);
            var qprt = qpGo.AddComponent<RectTransform>();
            qprt.anchoredPosition = new Vector2(0f, -160f);
            qprt.sizeDelta = new Vector2(460f, 74f);
            var qpImg = qpGo.AddComponent<Image>();
            qpImg.sprite = UiSpriteGenerator.CreateButtonSprite(
                460, 74, 20,
                new Color(0.22f, 0.82f, 0.42f),
                new Color(0.10f, 0.56f, 0.26f),
                new Color(0.45f, 0.95f, 0.60f), 2
            );
            var qpBtn = qpGo.AddComponent<Button>();

            var qptGo = new GameObject("Text");
            qptGo.transform.SetParent(qpGo.transform, false);
            var qptrt = qptGo.AddComponent<RectTransform>();
            qptrt.sizeDelta = new Vector2(460f, 74f);
            var qpt = qptGo.AddComponent<TextMeshProUGUI>();
            qpt.text = "PLAY NOW";
            qpt.raycastTarget = false;
            qpt.fontSize = 38;
            qpt.fontStyle = FontStyles.Bold;
            qpt.characterSpacing = 1.5f;
            qpt.color = Color.white;
            qpt.alignment = TextAlignmentOptions.Center;

            // Status Text
            var statusGo = new GameObject("StatusText");
            statusGo.transform.SetParent(modalGo.transform, false);
            var srt = statusGo.AddComponent<RectTransform>();
            srt.anchoredPosition = new Vector2(0f, -236f);
            srt.sizeDelta = new Vector2(520f, 38f);
            var st = statusGo.AddComponent<TextMeshProUGUI>();
            st.text = "Ready to Play";
            st.fontSize = 24;
            st.fontStyle = FontStyles.Italic;
            st.color = new Color(0.70f, 0.78f, 0.90f);
            st.alignment = TextAlignmentOptions.Center;

            mmView.BindComponents(inputField, b2Btn, b4Btn, qpBtn, st);
        }

        private static void CreateGameOverPopup(Transform parent)
        {
            var popupGo = new GameObject("GameOverPopup");
            popupGo.transform.SetParent(parent, false);

            var goView = popupGo.AddComponent<GameOverPopupView>();

            var rt = popupGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            // Fullscreen backdrop dimming
            var bg = popupGo.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.06f, 0.08f, 0.85f);

            // Centered Modal Dialog Card
            var modalGo = new GameObject("GameOverCard");
            modalGo.transform.SetParent(popupGo.transform, false);
            var modalRt = modalGo.AddComponent<RectTransform>();
            modalRt.anchorMin = new Vector2(0.5f, 0.5f);
            modalRt.anchorMax = new Vector2(0.5f, 0.5f);
            modalRt.pivot = new Vector2(0.5f, 0.5f);
            modalRt.anchoredPosition = Vector2.zero;
            modalRt.sizeDelta = new Vector2(640f, 500f);

            var modalImg = modalGo.AddComponent<Image>();
            modalImg.sprite = UiSpriteGenerator.CreatePanelSprite(
                640, 500, 28,
                new Color(0.09f, 0.12f, 0.18f, 0.98f),
                new Color(0.95f, 0.80f, 0.25f, 0.95f),
                3, true
            );

            // Giant Golden Trophy Icon
            var trophyGo = new GameObject("VictoryTrophy");
            trophyGo.transform.SetParent(modalGo.transform, false);
            var trRt = trophyGo.AddComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0.5f, 1f);
            trRt.anchorMax = new Vector2(0.5f, 1f);
            trRt.pivot = new Vector2(0.5f, 1f);
            trRt.anchoredPosition = new Vector2(0f, -22f);
            trRt.sizeDelta = new Vector2(76f, 76f);
            var trImg = trophyGo.AddComponent<Image>();
            trImg.sprite = UiSpriteGenerator.CreateTrophySprite(80);
            trImg.raycastTarget = false;

            // Winner Headline
            var bannerGo = new GameObject("WinnerBanner");
            bannerGo.transform.SetParent(modalGo.transform, false);
            var brt = bannerGo.AddComponent<RectTransform>();
            brt.anchoredPosition = new Vector2(0f, 76f);
            brt.sizeDelta = new Vector2(580f, 68f);
            var bt = bannerGo.AddComponent<TextMeshProUGUI>();
            bt.text = "PLAYER 1 WINS!";
            bt.fontSize = 54;
            bt.fontStyle = FontStyles.Bold;
            bt.characterSpacing = 1.5f;
            bt.color = new Color(1.0f, 0.88f, 0.25f);
            bt.alignment = TextAlignmentOptions.Center;

            // Win Reason Pill Container
            var reasonPillGo = new GameObject("ReasonPill");
            reasonPillGo.transform.SetParent(modalGo.transform, false);
            var rpRt = reasonPillGo.AddComponent<RectTransform>();
            rpRt.anchoredPosition = new Vector2(0f, 4f);
            rpRt.sizeDelta = new Vector2(520f, 54f);
            var rpImg = reasonPillGo.AddComponent<Image>();
            rpImg.sprite = UiSpriteGenerator.CreatePanelSprite(
                520, 54, 18,
                new Color(0.14f, 0.18f, 0.26f, 0.90f),
                new Color(0.30f, 0.38f, 0.50f, 0.70f),
                1, false
            );

            var reasonTextGo = new GameObject("Text");
            reasonTextGo.transform.SetParent(reasonPillGo.transform, false);
            var rtrt = reasonTextGo.AddComponent<RectTransform>();
            rtrt.anchorMin = Vector2.zero;
            rtrt.anchorMax = Vector2.one;
            rtrt.sizeDelta = Vector2.zero;
            var rtText = reasonTextGo.AddComponent<TextMeshProUGUI>();
            rtText.text = "All tokens reached the home finish!";
            rtText.fontSize = 26;
            rtText.fontStyle = FontStyles.Italic;
            rtText.color = new Color(0.85f, 0.90f, 0.98f);
            rtText.alignment = TextAlignmentOptions.Center;

            // Return to Lobby Button
            var retGo = new GameObject("ReturnToLobbyBtn");
            retGo.transform.SetParent(modalGo.transform, false);
            var retrt = retGo.AddComponent<RectTransform>();
            retrt.anchoredPosition = new Vector2(0f, -126f);
            retrt.sizeDelta = new Vector2(400f, 72f);
            var retImg = retGo.AddComponent<Image>();
            retImg.sprite = UiSpriteGenerator.CreateButtonSprite(
                400, 72, 20,
                new Color(0.98f, 0.78f, 0.20f),
                new Color(0.85f, 0.55f, 0.10f),
                new Color(1.0f, 0.90f, 0.40f), 2
            );
            var retBtn = retGo.AddComponent<Button>();

            var retTextGo = new GameObject("Text");
            retTextGo.transform.SetParent(retGo.transform, false);
            var rbtnRt = retTextGo.AddComponent<RectTransform>();
            rbtnRt.sizeDelta = new Vector2(400f, 72f);
            // sizeDelta set
            var rtt = retTextGo.AddComponent<TextMeshProUGUI>();
            rtt.text = "PLAY AGAIN";
            rtt.fontSize = 38;
            rtt.fontStyle = FontStyles.Bold;
            rtt.characterSpacing = 1.5f;
            rtt.color = Color.white;
            rtt.alignment = TextAlignmentOptions.Center;
            rtt.raycastTarget = false;

            goView.BindComponents(bt, rtText, retBtn, trImg);
            popupGo.SetActive(false);
        }
    }
}
