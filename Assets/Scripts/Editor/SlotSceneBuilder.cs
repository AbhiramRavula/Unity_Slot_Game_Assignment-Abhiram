#if UNITY_EDITOR
using System.Collections.Generic;
using SlotGame.Audio;
using SlotGame.Config;
using SlotGame.Machine;
using SlotGame.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SlotGame.Editor
{
    /// <summary>
    /// Builds the complete playable SampleScene hierarchy, wires all serialized references
    /// for the slot machine, HUD, popups, and audio, and saves SlotMachineRig.prefab.
    /// </summary>
    public static class SlotSceneBuilder
    {
        [MenuItem("Tools/Slot Machine/3. Build SampleScene & Prefab")]
        public static void BuildScene()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);

            // Clean up any previous SlotGameCanvas / EventSystem / AudioController to make this idempotent.
            DestroyIfExists("SlotGameCanvas");
            DestroyIfExists("EventSystem");
            DestroyIfExists("AudioController");

            // Ensure Main Camera is configured for crisp 2D UI + ParticleSystem rendering.
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.orthographic = true;
                mainCam.orthographicSize = 540f;
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0.06f, 0.04f, 0.14f, 1f);
            }

            // 1. EventSystem with InputSystemUIInputModule (Unity 6 Input System).
            GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // 2. Canvas (1920x1080 Reference Resolution, ScreenSpaceCamera so ParticleSystem renders over UI).
            GameObject canvasGo = new GameObject("SlotGameCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = mainCam != null ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay;
            if (mainCam != null)
            {
                canvas.worldCamera = mainCam;
                canvas.planeDistance = 100f;
            }

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // 3. Fullscreen Background.
            GameObject bgGo = CreateUIObject("Background", canvasGo.transform);
            StretchFull(bgGo.GetComponent<RectTransform>());
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = LoadSprite("Assets/Sprites/bg_gradient.png");
            bgImg.preserveAspect = false;
            bgImg.raycastTarget = false;

            // 4. AudioController.
            GameObject audioGo = new GameObject("AudioController", typeof(AudioSource), typeof(AudioFeedbackController));
            AudioFeedbackController audioCtrl = audioGo.GetComponent<AudioFeedbackController>();
            WireAudioController(audioCtrl);

            // 5. SlotMachineRig (816x624 native cabinet size, scaled 1.25x for 1080p).
            GameObject rigGo = CreateUIObject("SlotMachineRig", canvasGo.transform);
            RectTransform rigRt = rigGo.GetComponent<RectTransform>();
            rigRt.anchorMin = new Vector2(0.5f, 0.5f);
            rigRt.anchorMax = new Vector2(0.5f, 0.5f);
            rigRt.pivot = new Vector2(0.5f, 0.5f);
            rigRt.sizeDelta = new Vector2(816f, 624f);
            rigRt.anchoredPosition = new Vector2(0f, 70f);
            rigRt.localScale = new Vector3(1.22f, 1.22f, 1f);

            // 5a. Reel Backing (slot-machine5).
            GameObject backingGo = CreateUIObject("ReelBacking", rigGo.transform);
            StretchFull(backingGo.GetComponent<RectTransform>());
            Image backingImg = backingGo.AddComponent<Image>();
            backingImg.sprite = LoadSprite("Assets/Sprites/slot-machine5.png");
            backingImg.raycastTarget = false;

            // 5b. ReelsContainer + 3 Masked Reels aligned to exact cutout coordinates in slot-machine4.png.
            GameObject reelsContainer = CreateUIObject("ReelsContainer", rigGo.transform);
            StretchFull(reelsContainer.GetComponent<RectTransform>());

            float[] reelCenterX = { -125.5f, 4.5f, 134.5f };
            float reelCenterY = -38.5f;
            Vector2 reelWindowSize = new Vector2(108f, 210f);

            ReelView[] reels = new ReelView[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject reelGo = CreateUIObject($"Reel_{i}", reelsContainer.transform);
                RectTransform reelRt = reelGo.GetComponent<RectTransform>();
                reelRt.anchorMin = new Vector2(0.5f, 0.5f);
                reelRt.anchorMax = new Vector2(0.5f, 0.5f);
                reelRt.pivot = new Vector2(0.5f, 0.5f);
                reelRt.sizeDelta = reelWindowSize;
                reelRt.anchoredPosition = new Vector2(reelCenterX[i], reelCenterY);

                reelGo.AddComponent<RectMask2D>();
                ReelView rv = reelGo.AddComponent<ReelView>();
                SetField(rv, "symbolSpacing", 120f);
                SetField(rv, "symbolSize", new Vector2(90f, 90f));
                reels[i] = rv;
            }

            // 5c. Machine Frame (slot-machine4) layered IN FRONT of reels.
            GameObject frameGo = CreateUIObject("MachineFrame", rigGo.transform);
            StretchFull(frameGo.GetComponent<RectTransform>());
            Image frameImg = frameGo.AddComponent<Image>();
            frameImg.sprite = LoadSprite("Assets/Sprites/slot-machine4.png");
            frameImg.raycastTarget = false;

            // 5d. Lever (slot-machine2 up, slot-machine3 down) aligned to 816x624 rig.
            GameObject leverGo = CreateUIObject("Lever", rigGo.transform);
            StretchFull(leverGo.GetComponent<RectTransform>());
            Image leverImg = leverGo.AddComponent<Image>();
            Sprite leverUp = LoadSprite("Assets/Sprites/slot-machine2.png");
            Sprite leverDown = LoadSprite("Assets/Sprites/slot-machine3.png");
            leverImg.sprite = leverUp;
            // Only the lever area on the right side needs clicks, or keep simple button.
            Button leverBtn = leverGo.AddComponent<Button>();
            leverBtn.transition = Selectable.Transition.None;
            LeverController leverCtrl = leverGo.AddComponent<LeverController>();
            SetField(leverCtrl, "leverUpSprite", leverUp);
            SetField(leverCtrl, "leverDownSprite", leverDown);

            // 6. HUD Panel (bottom bar + top status).
            GameObject hudGo = CreateUIObject("SlotHUD", canvasGo.transform);
            StretchFull(hudGo.GetComponent<RectTransform>());
            SlotHUDView hudView = hudGo.AddComponent<SlotHUDView>();

            Sprite boxSprite = LoadSprite("Assets/Sprites/slot_machine_Middle_box.png");
            var plusSprites = LoadSubSprites("Assets/Sprites/slot_machine_buttons-03.png");
            var minusSprites = LoadSubSprites("Assets/Sprites/slot_machine_buttons-04.png");
            var closeSprites = LoadSubSprites("Assets/Sprites/slot_machine_buttons-02.png");
            var yesNoSprites = LoadSubSprites("Assets/Sprites/Yes_No_Btn.png");

            // Credits Box (Bottom Left)
            TMP_Text creditsTxt = CreateReadoutBox(hudGo.transform, "CreditsBox", boxSprite, new Vector2(-560f, -405f), new Vector2(320f, 115f), "CREDITS", "500");

            // Bet Box + Minus/Plus Buttons (Bottom Center-Left)
            TMP_Text betTxt = CreateReadoutBox(hudGo.transform, "BetBox", boxSprite, new Vector2(-170f, -405f), new Vector2(260f, 115f), "BET", "10");
            Button decBetBtn = CreateSpriteButton(hudGo.transform, "DecreaseBetButton", minusSprites, "slot_machine_buttons-04", new Vector2(-335f, -405f), new Vector2(72f, 72f));
            Button incBetBtn = CreateSpriteButton(hudGo.transform, "IncreaseBetButton", plusSprites, "slot_machine_buttons-03", new Vector2(-5f, -405f), new Vector2(72f, 72f));

            // Win Box (Bottom Center-Right)
            TMP_Text winTxt = CreateReadoutBox(hudGo.transform, "WinBox", boxSprite, new Vector2(220f, -405f), new Vector2(300f, 115f), "WIN", "0");

            // Spin Button (Bottom Right)
            Button spinBtn = CreateLabeledButton(hudGo.transform, "SpinButton", boxSprite, new Vector2(580f, -405f), new Vector2(260f, 115f), "SPIN", 38, out TMP_Text spinLabel);

            // Top-Right Utility Buttons: Paytable & Sound Toggle
            Button paytableBtn = CreateLabeledButton(hudGo.transform, "PaytableButton", boxSprite, new Vector2(740f, 460f), new Vector2(220f, 75f), "PAYTABLE", 24, out _);
            Button muteBtn = CreateLabeledButton(hudGo.transform, "MuteButton", boxSprite, new Vector2(740f, 375f), new Vector2(220f, 75f), "SOUND: ON", 24, out TMP_Text muteLabel);

            // Status Banner & Streak Badge
            TMP_Text statusBanner = CreateText(hudGo.transform, "StatusBanner", new Vector2(0f, -315f), new Vector2(900f, 55f), "PULL LEVER OR SPIN!", 30, Color.white);
            TMP_Text streakBadge = CreateText(hudGo.transform, "StreakBadge", new Vector2(-740f, 460f), new Vector2(260f, 60f), "STREAK: 1x", 28, new Color(1f, 0.85f, 0.2f));
            streakBadge.gameObject.SetActive(false);

            // 7. Win Celebration View.
            GameObject celebGo = CreateUIObject("WinCelebration", canvasGo.transform);
            StretchFull(celebGo.GetComponent<RectTransform>());
            WinCelebrationView winCelebView = celebGo.AddComponent<WinCelebrationView>();
            GameObject celebBanner = CreateUIObject("CelebrationBanner", celebGo.transform);
            RectTransform cbRt = celebBanner.GetComponent<RectTransform>();
            cbRt.anchoredPosition = new Vector2(0f, 440f);
            cbRt.sizeDelta = new Vector2(650f, 95f);
            Image cbBg = celebBanner.AddComponent<Image>();
            cbBg.sprite = boxSprite;
            cbBg.raycastTarget = false;
            TMP_Text celebTxt = CreateText(celebBanner.transform, "CelebrationText", Vector2.zero, new Vector2(600f, 80f), "BIG WIN! +500", 42, new Color(1f, 0.9f, 0.2f));
            GameObject particleHost = CreateUIObject("UiParticles", celebGo.transform);
            StretchFull(particleHost.GetComponent<RectTransform>());
            SetField(winCelebView, "bannerRoot", celebBanner);
            SetField(winCelebView, "celebrationText", celebTxt);
            SetField(winCelebView, "particleContainer", particleHost.GetComponent<RectTransform>());
            celebBanner.SetActive(false);

            // 8. Paytable Popup.
            Sprite popupSprite = LoadSprite("Assets/Sprites/popup.png");
            GameObject ptPopupGo = CreateUIObject("PaytablePopup", canvasGo.transform);
            StretchFull(ptPopupGo.GetComponent<RectTransform>());
            PaytablePopupView paytablePopup = ptPopupGo.AddComponent<PaytablePopupView>();
            GameObject ptRoot = CreateModalPanel(ptPopupGo.transform, "PaytableModal", popupSprite, new Vector2(960f, 540f));
            Button ptCloseBtn = CreateSpriteButton(ptRoot.transform, "CloseButton", closeSprites, "slot_machine_buttons-02", new Vector2(430f, 225f), new Vector2(72f, 72f));
            TMP_Text ptTitle = CreateText(ptRoot.transform, "Title", new Vector2(0f, 210f), new Vector2(600f, 60f), "PAYTABLE & BONUS RULES", 36, new Color(1f, 0.85f, 0.2f));

            Image[] ptIcons = new Image[4];
            TMP_Text[] ptLabels = new TMP_Text[4];
            for (int i = 0; i < 4; i++)
            {
                float y = 120f - i * 68f;
                GameObject iconGo = CreateUIObject($"SymbolIcon_{i}", ptRoot.transform);
                RectTransform iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchoredPosition = new Vector2(-240f, y);
                iconRt.sizeDelta = new Vector2(56f, 56f);
                ptIcons[i] = iconGo.AddComponent<Image>();
                ptIcons[i].preserveAspect = true;

                ptLabels[i] = CreateText(ptRoot.transform, $"SymbolLabel_{i}", new Vector2(40f, y), new Vector2(460f, 50f), "", 26, Color.white);
                ptLabels[i].alignment = TextAlignmentOptions.Left;
            }

            TMP_Text ptBody = CreateText(ptRoot.transform, "RulesBody", new Vector2(0f, -180f), new Vector2(820f, 120f), "", 21, new Color(0.88f, 0.92f, 1f));
            SetField(paytablePopup, "rootPanel", ptRoot);
            SetField(paytablePopup, "closeButton", ptCloseBtn);
            SetField(paytablePopup, "paytableBodyText", ptBody);
            SetField(paytablePopup, "symbolIcons", ptIcons);
            SetField(paytablePopup, "symbolLabels", ptLabels);
            ptRoot.SetActive(false);

            // 9. Refill Confirm Popup (Yes/No).
            GameObject refillGo = CreateUIObject("RefillPopup", canvasGo.transform);
            StretchFull(refillGo.GetComponent<RectTransform>());
            ConfirmPopupView refillPopup = refillGo.AddComponent<ConfirmPopupView>();
            GameObject refillRoot = CreateModalPanel(refillGo.transform, "RefillModal", popupSprite, new Vector2(760f, 380f));
            TMP_Text refillMsg = CreateText(refillRoot.transform, "MessageText", new Vector2(0f, 65f), new Vector2(660f, 130f), "OUT OF CREDITS!", 32, Color.white);
            Button yesBtn = CreateYesNoButton(refillRoot.transform, "YesButton", yesNoSprites, "Yes", new Vector2(-150f, -85f));
            Button noBtn = CreateYesNoButton(refillRoot.transform, "NoButton", yesNoSprites, "No", new Vector2(150f, -85f));
            SetField(refillPopup, "rootPanel", refillRoot);
            SetField(refillPopup, "messageText", refillMsg);
            SetField(refillPopup, "yesButton", yesBtn);
            SetField(refillPopup, "noButton", noBtn);
            refillRoot.SetActive(false);

            // 10. Wire SlotMachineController on SlotMachineRig.
            SlotMachineController machineCtrl = rigGo.AddComponent<SlotMachineController>();
            SetField(machineCtrl, "paytableConfig", AssetDatabase.LoadAssetAtPath<PaytableConfig>("Assets/UI/PaytableConfig.asset"));
            SetField(machineCtrl, "machineConfig", AssetDatabase.LoadAssetAtPath<SlotMachineConfig>("Assets/UI/SlotMachineConfig.asset"));
            SetField(machineCtrl, "reels", reels);
            SetField(machineCtrl, "leverController", leverCtrl);
            SetField(machineCtrl, "hudView", hudView);
            SetField(machineCtrl, "paytablePopup", paytablePopup);
            SetField(machineCtrl, "refillPopup", refillPopup);
            SetField(machineCtrl, "winCelebration", winCelebView);
            SetField(machineCtrl, "audioController", audioCtrl);

            // Wire SlotHUDView references.
            SetField(hudView, "machineController", machineCtrl);
            SetField(hudView, "audioController", audioCtrl);
            SetField(hudView, "creditsText", creditsTxt);
            SetField(hudView, "betText", betTxt);
            SetField(hudView, "winAmountText", winTxt);
            SetField(hudView, "statusBannerText", statusBanner);
            SetField(hudView, "streakBadgeText", streakBadge);
            SetField(hudView, "spinButtonLabel", spinLabel);
            SetField(hudView, "muteButtonLabel", muteLabel);
            SetField(hudView, "spinButton", spinBtn);
            SetField(hudView, "decreaseBetButton", decBetBtn);
            SetField(hudView, "increaseBetButton", incBetBtn);
            SetField(hudView, "paytableButton", paytableBtn);
            SetField(hudView, "muteButton", muteBtn);

            // 11. Save SlotMachineRig Prefab & SampleScene.
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");

            PrefabUtility.SaveAsPrefabAssetAndConnect(rigGo, "Assets/Prefabs/SlotMachineRig.prefab", InteractionMode.AutomatedAction);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[SlotSceneBuilder] SampleScene & SlotMachineRig.prefab built and wired successfully!");
        }

        private static void WireAudioController(AudioFeedbackController ctrl)
        {
            SetField(ctrl, "leverPullClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/lever_pull.wav"));
            SetField(ctrl, "reelTickClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/reel_tick.wav"));
            SetField(ctrl, "reelStopClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/reel_stop.wav"));
            SetField(ctrl, "winFanfareClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/win_fanfare.wav"));
            SetField(ctrl, "respinChimeClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/respin_chime.wav"));
        }

        private static TMP_Text CreateReadoutBox(Transform parent, string name, Sprite bg, Vector2 pos, Vector2 size, string title, string initialVal)
        {
            GameObject box = CreateUIObject(name, parent);
            RectTransform rt = box.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = box.AddComponent<Image>();
            img.sprite = bg;
            img.raycastTarget = false;

            CreateText(box.transform, "Title", new Vector2(0f, 26f), new Vector2(size.x - 20f, 34f), title, 20, new Color(1f, 0.85f, 0.35f));
            return CreateText(box.transform, "Value", new Vector2(0f, -14f), new Vector2(size.x - 20f, 52f), initialVal, 34, Color.white);
        }

        private static Button CreateLabeledButton(Transform parent, string name, Sprite bg, Vector2 pos, Vector2 size, string label, int fontSize, out TMP_Text labelTxt)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = bg;
            Button btn = go.AddComponent<Button>();
            labelTxt = CreateText(go.transform, "Label", Vector2.zero, size - new Vector2(20f, 16f), label, fontSize, Color.white);
            return btn;
        }

        private static Button CreateSpriteButton(Transform parent, string name, Dictionary<string, Sprite> sprites, string prefix, Vector2 pos, Vector2 size)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.preserveAspect = true;
            if (sprites.TryGetValue($"{prefix}_Normal", out Sprite normal)) img.sprite = normal;

            Button btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.SpriteSwap;
            SpriteState ss = new SpriteState();
            if (sprites.TryGetValue($"{prefix}_Highlighted", out Sprite hl)) ss.highlightedSprite = hl;
            if (sprites.TryGetValue($"{prefix}_Pressed", out Sprite pr)) ss.pressedSprite = pr;
            if (sprites.TryGetValue($"{prefix}_Disabled", out Sprite dis)) ss.disabledSprite = dis;
            btn.spriteState = ss;
            return btn;
        }

        private static Button CreateYesNoButton(Transform parent, string name, Dictionary<string, Sprite> sprites, string prefix, Vector2 pos)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(210f, 96f);
            Image img = go.AddComponent<Image>();
            img.preserveAspect = true;
            if (sprites.TryGetValue($"{prefix}_Normal", out Sprite normal)) img.sprite = normal;

            Button btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.SpriteSwap;
            SpriteState ss = new SpriteState();
            if (sprites.TryGetValue($"{prefix}_Highlighted", out Sprite hl)) ss.highlightedSprite = hl;
            if (sprites.TryGetValue($"{prefix}_Pressed", out Sprite pr)) ss.pressedSprite = pr;
            btn.spriteState = ss;
            return btn;
        }

        private static GameObject CreateModalPanel(Transform parent, string name, Sprite bgSprite, Vector2 size)
        {
            GameObject dimmer = CreateUIObject(name, parent);
            StretchFull(dimmer.GetComponent<RectTransform>());
            Image dimImg = dimmer.AddComponent<Image>();
            dimImg.color = new Color(0f, 0f, 0f, 0.72f);

            GameObject panel = CreateUIObject("Panel", dimmer.transform);
            RectTransform rt = panel.GetComponent<RectTransform>();
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            Image pImg = panel.AddComponent<Image>();
            pImg.sprite = bgSprite;
            return dimmer;
        }

        private static TMP_Text CreateText(Transform parent, string name, Vector2 pos, Vector2 size, string text, int fontSize, Color color)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static ParticleSystem CreateWinParticleSystem(Transform parent)
        {
            GameObject psGo = CreateUIObject("WinParticles", parent);
            RectTransform rt = psGo.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0f, 30f);

            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(320f, 760f);
            main.startSize = new ParticleSystem.MinMaxCurve(32f, 68f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.94f, 0.35f), new Color(1f, 0.55f, 0.12f));
            main.gravityModifier = 0.7f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, 70),
                new ParticleSystem.Burst(0.20f, 55),
                new ParticleSystem.Burst(0.45f, 45)
            });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 220f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.95f, 0.5f), 0f), new GradientColorKey(new Color(1f, 0.65f, 0.1f), 0.7f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 0f));

            var renderer = psGo.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 10;
            Material defaultParticleMat = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
            if (defaultParticleMat != null)
            {
                renderer.sharedMaterial = defaultParticleMat;
            }

            return ps;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static Dictionary<string, Sprite> LoadSubSprites(string path)
        {
            var dict = new Dictionary<string, Sprite>();
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (Object obj in assets)
            {
                if (obj is Sprite sp) dict[sp.name] = sp;
            }
            return dict;
        }

        private static void SetField(Object target, string fieldName, object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                Debug.LogWarning($"[SlotSceneBuilder] Property '{fieldName}' not found on {target.GetType().Name}");
                return;
            }

            if (value is float f) prop.floatValue = f;
            else if (value is Vector2 v2) prop.vector2Value = v2;
            else if (value is Object obj) prop.objectReferenceValue = obj;
            else if (value is System.Array arr)
            {
                prop.arraySize = arr.Length;
                for (int i = 0; i < arr.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = arr.GetValue(i) as Object;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void DestroyIfExists(string objectName)
        {
            GameObject existing = GameObject.Find(objectName);
            if (existing != null) Object.DestroyImmediate(existing);
        }
    }
}
#endif
