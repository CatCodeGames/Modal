#nullable enable

using System;
using System.IO;
using CatCode.Modals.BusyWindows;
using CatCode.Modals.MessageWindows;
using TMPro;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CatCode.Modals.Demo.Editor
{
    /// <summary>
    /// <para>Builds demo prefabs and ModalDemo scene (Tools/Modals/Build Demo Scene &amp; Prefabs).</para>
    /// <para>Генерирует демо-префабы и сцену ModalDemo (Tools/Modals/Build Demo Scene &amp; Prefabs).</para>
    /// </summary>
    public static class ModalDemoSceneBuilder
    {
        private const string PrefabsRoot = "Assets/Demo/Prefabs";
        private const string ScenesRoot = "Assets/Demo/Scenes";
        private const string StagePrefabPath = PrefabsRoot + "/ModalStage.prefab";
        private const string WindowPrefabPath = PrefabsRoot + "/MessageWindow.prefab";
        private const string AlertPrefabPath = PrefabsRoot + "/AlertWindow.prefab";
        private const string CelebrationPrefabPath = PrefabsRoot + "/CelebrationWindow.prefab";
        private const string BusyPrefabPath = PrefabsRoot + "/BusyWindow.prefab";
        private const string ScenePath = ScenesRoot + "/ModalDemo.unity";

        private static readonly Color BgSceneColor = new(0.06f, 0.08f, 0.12f, 1f);
        private static readonly Color PanelBgColor = new(0.11f, 0.14f, 0.20f, 1f);
        private static readonly Color OverlayBgColor = new(0.08f, 0.10f, 0.15f, 0.94f);
        private static readonly Color CardBgColor = new(0.15f, 0.19f, 0.27f, 1f);
        private static readonly Color AlertCardBgColor = new(0.18f, 0.12f, 0.16f, 1f);
        private static readonly Color AlertAccentColor = new(0.96f, 0.62f, 0.04f, 1f);
        private static readonly Color AlertButtonColor = new(0.85f, 0.47f, 0.02f, 1f);
        private static readonly Color AlertDividerColor = new(0.36f, 0.24f, 0.28f, 1f);
        private static readonly Color CelebrationCardBgColor = new(0.08f, 0.17f, 0.16f, 1f);
        private static readonly Color CelebrationAccentColor = new(0.98f, 0.80f, 0.15f, 1f);
        private static readonly Color CelebrationButtonColor = new(0.06f, 0.65f, 0.48f, 1f);
        private static readonly Color CelebrationDividerColor = new(0.16f, 0.34f, 0.30f, 1f);
        private static readonly Color BusyCardBgColor = new(0.08f, 0.14f, 0.20f, 1f);
        private static readonly Color BusyAccentColor = new(0.22f, 0.74f, 0.97f, 1f);
        private static readonly Color BusyButtonColor = new(0.05f, 0.56f, 0.78f, 1f);
        private static readonly Color BusyDividerColor = new(0.16f, 0.28f, 0.36f, 1f);
        private static readonly Color BusyTrackBgColor = new(0.05f, 0.09f, 0.14f, 1f);
        private static readonly Color BusyBadgeReadyColor = new(0.16f, 0.34f, 0.42f, 1f);
        private static readonly Color DividerColor = new(0.24f, 0.29f, 0.38f, 1f);
        private static readonly Color PrimaryButtonColor = new(0.23f, 0.51f, 0.96f, 1f);
        private static readonly Color SecondaryButtonColor = new(0.24f, 0.29f, 0.38f, 1f);
        private static readonly Color DangerButtonColor = new(0.80f, 0.25f, 0.28f, 1f);
        private static readonly Color TextPrimaryColor = new(0.95f, 0.96f, 0.98f, 1f);
        private static readonly Color TextMutedColor = new(0.75f, 0.80f, 0.88f, 1f);

        [MenuItem("Tools/Modals/Build Demo Scene & Prefabs")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(PrefabsRoot);
            EnsureFolder(ScenesRoot);
            var font = LoadDefaultFont();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var stagePrefab = BuildModalStagePrefab();
            var prefabHost = CreateOverlayCanvas("TemporaryPrefabHost", sortingOrder: 0, out _);
            try
            {
                BuildMessageWindowPrefab(font, prefabHost.transform);
                BuildAlertWindowPrefab(font, prefabHost.transform);
                BuildCelebrationWindowPrefab(font, prefabHost.transform);
                BuildBusyWindowPrefab(font, prefabHost.transform);
            }
            finally
            {
                Object.DestroyImmediate(prefabHost);
            }

            string windowGuid = RegisterAddressablePrefab(WindowPrefabPath, "Modals/MessageWindow");
            string alertGuid = RegisterAddressablePrefab(AlertPrefabPath, "Modals/AlertWindow");
            string celebrationGuid = RegisterAddressablePrefab(CelebrationPrefabPath, "Modals/CelebrationWindow");
            string busyGuid = RegisterAddressablePrefab(BusyPrefabPath, "Modals/BusyWindow");

            BuildDemoScene(scene, stagePrefab, windowGuid, alertGuid, celebrationGuid, busyGuid, font);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (sceneAsset != null)
            {
                Selection.activeObject = sceneAsset;
                EditorGUIUtility.PingObject(sceneAsset);
            }

            Debug.Log(
                $"[Modals] Demo scene & prefabs built:\n" +
                $"• {StagePrefabPath}\n" +
                $"• {WindowPrefabPath}\n" +
                $"• {AlertPrefabPath}\n" +
                $"• {CelebrationPrefabPath}\n" +
                $"• {BusyPrefabPath}\n" +
                $"• {ScenePath}");
        }

        private static GameObject BuildModalStagePrefab()
        {
            var root = CreateUiObject("ModalStage", null);
            var rootRect = root.GetComponent<RectTransform>();
            StretchFull(rootRect);

            var stageView = root.AddComponent<ModalStageView>();
            var crossfade = root.AddComponent<StageDimCrossfade>();

            var passiveLayer = CreateUiObject("PassiveLayer", root.transform);
            var passiveRect = passiveLayer.GetComponent<RectTransform>();
            StretchFull(passiveRect);

            var backgroundRoot = CreateUiObject("BackgroundRoot", root.transform);
            StretchFull(backgroundRoot.GetComponent<RectTransform>());
            var backgroundGroup = backgroundRoot.AddComponent<CanvasGroup>();
            backgroundGroup.alpha = 0f;
            backgroundGroup.blocksRaycasts = false;
            backgroundGroup.interactable = false;

            var backgroundFade = backgroundRoot.AddComponent<CanvasGroupFadeShowHide>();
            SetSerializedFields(backgroundFade, so =>
            {
                FindRequiredProperty(so, "_canvasGroup").objectReferenceValue = backgroundGroup;
                FindRequiredProperty(so, "_duration").floatValue = 0.3f;
                FindRequiredProperty(so, "_shownAlpha").floatValue = 1f;
                FindRequiredProperty(so, "_controlRaycasts").boolValue = true;
            });

            var backDim = CreateUiObject("BackDim", backgroundRoot.transform);
            StretchFull(backDim.GetComponent<RectTransform>());
            var backDimGroup = backDim.AddComponent<CanvasGroup>();
            backDimGroup.alpha = 0.6f;
            var backDimImage = backDim.AddComponent<Image>();
            backDimImage.color = Color.black;
            backDimImage.raycastTarget = true;
            var backDimButton = backDim.AddComponent<Button>();
            backDimButton.transition = Selectable.Transition.None;
            backDimButton.targetGraphic = backDimImage;

            var transitionLayer = CreateUiObject("TransitionLayer", root.transform);
            var transitionRect = transitionLayer.GetComponent<RectTransform>();
            StretchFull(transitionRect);

            var frontDim = CreateUiObject("FrontDim", root.transform);
            StretchFull(frontDim.GetComponent<RectTransform>());
            var frontDimGroup = frontDim.AddComponent<CanvasGroup>();
            frontDimGroup.alpha = 0f;
            frontDimGroup.blocksRaycasts = false;
            frontDimGroup.interactable = false;
            var frontDimImage = frontDim.AddComponent<Image>();
            frontDimImage.color = Color.black;
            frontDimImage.raycastTarget = false;

            var activeLayer = CreateUiObject("ActiveLayer", root.transform);
            var activeRect = activeLayer.GetComponent<RectTransform>();
            StretchFull(activeRect);

            SetSerializedFields(crossfade, so =>
            {
                FindRequiredProperty(so, "_frontFade").objectReferenceValue = frontDimGroup;
                FindRequiredProperty(so, "_backFade").objectReferenceValue = backDimGroup;
                FindRequiredProperty(so, "_duration").floatValue = 0.3f;
                FindRequiredProperty(so, "_targetAlpha").floatValue = 0.6f;
            });

            SetSerializedFields(stageView, so =>
            {
                var layout = FindRequiredProperty(so, "_layout");
                FindRequiredRelative(layout, "_viewport").objectReferenceValue = rootRect;
                FindRequiredRelative(layout, "_passiveRoot").objectReferenceValue = passiveRect;
                FindRequiredRelative(layout, "_transitionRoot").objectReferenceValue = transitionRect;
                FindRequiredRelative(layout, "_activeRoot").objectReferenceValue = activeRect;
                FindRequiredRelative(layout, "_backgroundFade").objectReferenceValue = backgroundFade;
                FindRequiredRelative(layout, "_layerCrossfade").objectReferenceValue = crossfade;
            });

            return SaveAndDestroyTemporaryPrefab(root, StagePrefabPath);
        }

        private static MessageWindowContainer BuildMessageWindowPrefab(TMP_FontAsset font, Transform parent)
        {
            var root = CreateWindowRoot("MessageWindow", parent, out var shell, out var canvasGroup, out var raycaster);

            var slideEffect = root.AddComponent<SlideShowHide>();
            var focusEffect = root.AddComponent<FocusScaleShowHide>();
            var container = root.AddComponent<MessageWindowContainer>();

            var panel = CreateUiObject("Panel", root.transform);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(580f, 350f);
            panelRect.anchoredPosition = Vector2.zero;

            var panelImage = panel.AddComponent<Image>();
            panelImage.color = CardBgColor;

            var view = panel.AddComponent<MessageWindowView>();

            var titleText = CreateText("Title", panel.transform, font, "Window Title", 24, FontStyles.Bold, TextPrimaryColor, TextAlignmentOptions.Left);
            SetTopStretch(titleText.rectTransform, left: 28f, right: 78f, top: 22f, height: 38f);

            var closeButton = CreateCloseButton(panel.transform, font, SecondaryButtonColor, fontSize: 18);
            SetTopRight(closeButton.GetComponent<RectTransform>(), right: 24f, top: 22f, size: 38f);

            var divider = CreateStaticDivider("Divider", panel.transform, DividerColor);
            SetTopStretch(divider, left: 28f, right: 28f, top: 74f, height: 1f);

            var messageText = CreateText("Message", panel.transform, font, "Modal message text.", 17, FontStyles.Normal, TextMutedColor, TextAlignmentOptions.TopLeft);
            messageText.lineSpacing = 8f;
            SetStretchInsets(messageText.rectTransform, left: 28f, right: 28f, top: 90f, bottom: 86f);

            var buttonsRow = CreateButtonsRow(panel.transform, spacing: 12f);
            SetBottomStretch(buttonsRow.GetComponent<RectTransform>(), left: 28f, right: 28f, bottom: 24f, height: 46f);
            var actionTemplate = CreateMessageButtonTemplate(buttonsRow.transform, font, "Action", PrimaryButtonColor, 17);

            WireMessageView(view, titleText, messageText, closeButton, buttonsRow.transform, actionTemplate);

            SetSerializedFields(slideEffect, so =>
            {
                FindRequiredProperty(so, "_panel").objectReferenceValue = panelRect;
                FindRequiredProperty(so, "_showFrom").enumValueIndex = 3;
                FindRequiredProperty(so, "_hideTo").enumValueIndex = 3;
                FindRequiredProperty(so, "_slideSeconds").floatValue = 0.35f;
                FindRequiredProperty(so, "_edgePadding").floatValue = 20f;
            });

            SetSerializedFields(focusEffect, so =>
            {
                FindRequiredProperty(so, "_panel").objectReferenceValue = panelRect;
                FindRequiredProperty(so, "_focusSeconds").floatValue = 0.25f;
                FindRequiredProperty(so, "_unfocusedScale").floatValue = 0.9f;
            });

            WireShellAndContainer(shell, container, canvasGroup, raycaster, slideEffect, focusEffect, view);
            return SaveContainerPrefab(root, WindowPrefabPath);
        }

        private static MessageWindowContainer BuildAlertWindowPrefab(TMP_FontAsset font, Transform parent)
        {
            return BuildAccentPopupPrefab(
                name: "AlertWindow",
                parent: parent,
                assetPath: AlertPrefabPath,
                font: font,
                cardBg: AlertCardBgColor,
                accent: AlertAccentColor,
                dividerColor: AlertDividerColor,
                buttonColor: AlertButtonColor,
                defaultTitle: "Alert",
                defaultMessage: "Compact accent notification.",
                defaultButton: "Got it",
                width: 540f,
                addParticles: false);
        }

        private static MessageWindowContainer BuildCelebrationWindowPrefab(TMP_FontAsset font, Transform parent)
        {
            return BuildAccentPopupPrefab(
                name: "CelebrationWindow",
                parent: parent,
                assetPath: CelebrationPrefabPath,
                font: font,
                cardBg: CelebrationCardBgColor,
                accent: CelebrationAccentColor,
                dividerColor: CelebrationDividerColor,
                buttonColor: CelebrationButtonColor,
                defaultTitle: "Reward",
                defaultMessage: "Celebration window with UI particles.",
                defaultButton: "Claim",
                width: 540f,
                addParticles: true);
        }

        private static BusyWindowContainer BuildBusyWindowPrefab(TMP_FontAsset font, Transform parent)
        {
            var root = CreateWindowRoot("BusyWindow", parent, out var shell, out var canvasGroup, out var raycaster);

            var scaleFadeEffect = root.AddComponent<ScaleFadeShowHide>();
            var focusEffect = root.AddComponent<FocusScaleShowHide>();
            var container = root.AddComponent<BusyWindowContainer>();

            var focusPivot = CreateUiObject("FocusPivot", root.transform);
            var focusPivotRect = focusPivot.GetComponent<RectTransform>();
            StretchFull(focusPivotRect);

            var panel = CreateUiObject("Panel", focusPivot.transform);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(560f, 370f);
            panelRect.anchoredPosition = Vector2.zero;

            var panelImage = panel.AddComponent<Image>();
            panelImage.color = BusyCardBgColor;

            var view = panel.AddComponent<BusyWindowView>();

            var accentBar = CreateUiObject("AccentBar", panel.transform);
            var accentImage = accentBar.AddComponent<Image>();
            accentImage.color = BusyAccentColor;
            accentImage.raycastTarget = false;
            SetTopStretch(accentBar.GetComponent<RectTransform>(), left: 0f, right: 0f, top: 0f, height: 6f);

            var titleText = CreateText("Title", panel.transform, font, "Busy Task", 24, FontStyles.Bold, BusyAccentColor, TextAlignmentOptions.Left);
            SetTopStretch(titleText.rectTransform, left: 28f, right: 76f, top: 22f, height: 36f);

            var headerCloseButton = CreateCloseButton(panel.transform, font, BusyDividerColor, fontSize: 16);
            SetTopRight(headerCloseButton.GetComponent<RectTransform>(), right: 20f, top: 22f, size: 36f);

            var divider = CreateStaticDivider("Divider", panel.transform, BusyDividerColor);
            SetTopStretch(divider, left: 28f, right: 28f, top: 72f, height: 1f);

            var badgeGo = CreateUiObject("StatusBadge", panel.transform);
            var badgeBg = badgeGo.AddComponent<Image>();
            badgeBg.color = BusyBadgeReadyColor;
            badgeBg.raycastTarget = false;
            SetTopStretch(badgeGo.GetComponent<RectTransform>(), left: 28f, right: 28f, top: 88f, height: 36f);

            var statusBadgeText = CreateText("Label", badgeGo.transform, font, "READY", 16, FontStyles.Bold, TextPrimaryColor, TextAlignmentOptions.Center);
            StretchFull(statusBadgeText.rectTransform);

            var trackGo = CreateUiObject("ProgressTrack", panel.transform);
            var trackImage = trackGo.AddComponent<Image>();
            trackImage.color = BusyTrackBgColor;
            trackImage.raycastTarget = false;
            SetTopStretch(trackGo.GetComponent<RectTransform>(), left: 28f, right: 28f, top: 134f, height: 10f);

            var fillGo = CreateUiObject("ProgressFill", trackGo.transform);
            var fillImage = fillGo.AddComponent<Image>();
            fillImage.color = BusyAccentColor;
            fillImage.raycastTarget = false;
            var progressFillRect = fillGo.GetComponent<RectTransform>();
            progressFillRect.anchorMin = Vector2.zero;
            progressFillRect.anchorMax = new Vector2(0f, 1f);
            progressFillRect.offsetMin = Vector2.zero;
            progressFillRect.offsetMax = Vector2.zero;

            var messageText = CreateText(
                "Message",
                panel.transform,
                font,
                "Opened via Push (separate BusyWindow MVP).\nPress Start to run a 4s task. While busy, closing and new modals wait until done.",
                16,
                FontStyles.Normal,
                TextPrimaryColor,
                TextAlignmentOptions.TopLeft);
            messageText.lineSpacing = 8f;
            SetStretchInsets(messageText.rectTransform, left: 28f, right: 28f, top: 158f, bottom: 84f);

            var buttonsRow = CreateButtonsRow(panel.transform, spacing: 12f);
            SetBottomStretch(buttonsRow.GetComponent<RectTransform>(), left: 28f, right: 28f, bottom: 24f, height: 46f);

            var closeButton = CreateButton("CloseButton", buttonsRow.transform, font, "Close", SecondaryButtonColor, 17);
            var startButton = CreateButton("StartButton", buttonsRow.transform, font, "Start (4s)", BusyButtonColor, 17);
            var startButtonLabel = startButton.GetComponentInChildren<TMP_Text>(true);

            SetSerializedFields(view, so =>
            {
                FindRequiredProperty(so, "_title").objectReferenceValue = titleText;
                FindRequiredProperty(so, "_statusBadge").objectReferenceValue = statusBadgeText;
                FindRequiredProperty(so, "_statusBadgeBackground").objectReferenceValue = badgeBg;
                FindRequiredProperty(so, "_progressFill").objectReferenceValue = progressFillRect;
                FindRequiredProperty(so, "_message").objectReferenceValue = messageText;
                FindRequiredProperty(so, "_startButton").objectReferenceValue = startButton;
                FindRequiredProperty(so, "_startButtonLabel").objectReferenceValue = startButtonLabel;
                FindRequiredProperty(so, "_closeButton").objectReferenceValue = closeButton;
                FindRequiredProperty(so, "_headerCloseButton").objectReferenceValue = headerCloseButton;
                FindRequiredProperty(so, "_readyBadgeColor").colorValue = BusyBadgeReadyColor;
                FindRequiredProperty(so, "_busyBadgeColor").colorValue = AlertButtonColor;
                FindRequiredProperty(so, "_doneBadgeColor").colorValue = CelebrationButtonColor;
            });

            SetSerializedFields(scaleFadeEffect, so =>
            {
                FindRequiredProperty(so, "_panel").objectReferenceValue = panelRect;
                FindRequiredProperty(so, "_canvasGroup").objectReferenceValue = canvasGroup;
                FindRequiredProperty(so, "_duration").floatValue = 0.3f;
                FindRequiredProperty(so, "_hiddenScale").floatValue = 0.85f;
            });

            SetSerializedFields(focusEffect, so =>
            {
                FindRequiredProperty(so, "_panel").objectReferenceValue = focusPivotRect;
                FindRequiredProperty(so, "_focusSeconds").floatValue = 0.25f;
                FindRequiredProperty(so, "_unfocusedScale").floatValue = 0.9f;
            });

            SetSerializedFields(shell, so =>
            {
                FindRequiredProperty(so, "_canvasGroup").objectReferenceValue = canvasGroup;
                FindRequiredProperty(so, "_raycaster").objectReferenceValue = raycaster;
                FindRequiredProperty(so, "_displayEffect").objectReferenceValue = scaleFadeEffect;
                FindRequiredProperty(so, "_focusEffect").objectReferenceValue = focusEffect;
            });

            SetSerializedFields(container, so =>
            {
                FindRequiredProperty(so, "_view").objectReferenceValue = view;
                FindRequiredProperty(so, "_shell").objectReferenceValue = shell;
            });

            var savedPrefab = SaveAndDestroyTemporaryPrefab(root, BusyPrefabPath);
            var savedContainer = savedPrefab.GetComponent<BusyWindowContainer>();
            if (savedContainer == null)
                throw new InvalidOperationException($"Failed to load {nameof(BusyWindowContainer)} from '{BusyPrefabPath}'.");

            return savedContainer;
        }

        private static MessageWindowContainer BuildAccentPopupPrefab(
            string name,
            Transform parent,
            string assetPath,
            TMP_FontAsset font,
            Color cardBg,
            Color accent,
            Color dividerColor,
            Color buttonColor,
            string defaultTitle,
            string defaultMessage,
            string defaultButton,
            float width,
            bool addParticles)
        {
            var root = CreateWindowRoot(name, parent, out var shell, out var canvasGroup, out var raycaster);

            var scaleFadeEffect = root.AddComponent<ScaleFadeShowHide>();
            var focusEffect = root.AddComponent<FocusScaleShowHide>();
            var container = root.AddComponent<MessageWindowContainer>();

            var focusPivot = CreateUiObject("FocusPivot", root.transform);
            var focusPivotRect = focusPivot.GetComponent<RectTransform>();
            StretchFull(focusPivotRect);

            var panel = CreateUiObject("Panel", focusPivot.transform);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(width, 360f);
            panelRect.anchoredPosition = Vector2.zero;

            var panelImage = panel.AddComponent<Image>();
            panelImage.color = cardBg;

            var view = panel.AddComponent<MessageWindowView>();

            if (addParticles)
            {
                panel.AddComponent<RectMask2D>();
                CreateUiParticlesLayer(panel.transform);
            }

            var accentBar = CreateUiObject("AccentBar", panel.transform);
            var accentImage = accentBar.AddComponent<Image>();
            accentImage.color = accent;
            accentImage.raycastTarget = false;
            SetTopStretch(accentBar.GetComponent<RectTransform>(), left: 0f, right: 0f, top: 0f, height: 6f);

            var titleText = CreateText("Title", panel.transform, font, defaultTitle, 24, FontStyles.Bold, accent, TextAlignmentOptions.Center);
            SetTopStretch(titleText.rectTransform, left: 64f, right: 64f, top: 24f, height: 36f);

            var closeButton = CreateCloseButton(panel.transform, font, dividerColor, fontSize: 16);
            SetTopRight(closeButton.GetComponent<RectTransform>(), right: 20f, top: 24f, size: 34f);

            var divider = CreateStaticDivider("Divider", panel.transform, dividerColor);
            SetTopStretch(divider, left: 28f, right: 28f, top: 74f, height: 1f);

            var messageText = CreateText("Message", panel.transform, font, defaultMessage, 16, FontStyles.Normal, TextPrimaryColor, TextAlignmentOptions.Center);
            messageText.lineSpacing = 8f;
            SetStretchInsets(messageText.rectTransform, left: 28f, right: 28f, top: 90f, bottom: 84f);

            var buttonsRow = CreateButtonsRow(panel.transform, spacing: 12f);
            SetBottomStretch(buttonsRow.GetComponent<RectTransform>(), left: 28f, right: 28f, bottom: 24f, height: 44f);
            var actionTemplate = CreateMessageButtonTemplate(buttonsRow.transform, font, defaultButton, buttonColor, 17);

            WireMessageView(view, titleText, messageText, closeButton, buttonsRow.transform, actionTemplate);

            SetSerializedFields(scaleFadeEffect, so =>
            {
                FindRequiredProperty(so, "_panel").objectReferenceValue = panelRect;
                FindRequiredProperty(so, "_canvasGroup").objectReferenceValue = canvasGroup;
                FindRequiredProperty(so, "_duration").floatValue = 0.3f;
                FindRequiredProperty(so, "_hiddenScale").floatValue = 0.85f;
            });

            SetSerializedFields(focusEffect, so =>
            {
                FindRequiredProperty(so, "_panel").objectReferenceValue = focusPivotRect;
                FindRequiredProperty(so, "_focusSeconds").floatValue = 0.25f;
                FindRequiredProperty(so, "_unfocusedScale").floatValue = 0.9f;
            });

            WireShellAndContainer(shell, container, canvasGroup, raycaster, scaleFadeEffect, focusEffect, view);
            return SaveContainerPrefab(root, assetPath);
        }

        private static void CreateUiParticlesLayer(Transform panelParent)
        {
            var particlesGo = CreateUiObject("Particles", panelParent);
            StretchFull(particlesGo.GetComponent<RectTransform>());

            var ps = particlesGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.duration = 2.0f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(55f, 145f);
            main.startSize = new ParticleSystem.MinMaxCurve(10f, 22f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.85f, 0.25f, 1f),
                new Color(0.20f, 0.90f, 0.68f, 1f));
            main.maxParticles = 80;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 16f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 120f;
            shape.radiusThickness = 1f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.15f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f));

            var psRenderer = particlesGo.GetComponent<ParticleSystemRenderer>();
            psRenderer.enabled = false;
            psRenderer.renderMode = ParticleSystemRenderMode.Billboard;

            var uiParticles = particlesGo.AddComponent<UIParticleSystem>();
            uiParticles.raycastTarget = false;
            uiParticles.maskable = true;
            SetSerializedFields(uiParticles, so =>
            {
                FindRequiredProperty(so, "_particleSystemRenderer").objectReferenceValue = psRenderer;
            });
        }

        private static void BuildDemoScene(
            Scene scene,
            GameObject stagePrefab,
            string windowGuid,
            string alertGuid,
            string celebrationGuid,
            string busyGuid,
            TMP_FontAsset font)
        {
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BgSceneColor;
            camera.orthographic = true;
            cameraGo.AddComponent<AudioListener>();

            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<InputSystemUIInputModule>();

            var sceneCanvasGo = CreateOverlayCanvas("SceneCanvas", sortingOrder: 0, out var sceneRaycaster);

            var background = CreateUiObject("Background", sceneCanvasGo.transform);
            StretchFull(background.GetComponent<RectTransform>());
            var bgImage = background.AddComponent<Image>();
            bgImage.color = BgSceneColor;
            bgImage.raycastTarget = false;

            var sandbox = CreateUiObject("SceneInteractivePanel", sceneCanvasGo.transform);
            var sandboxRect = sandbox.GetComponent<RectTransform>();
            sandboxRect.anchorMin = new Vector2(0f, 1f);
            sandboxRect.anchorMax = new Vector2(0f, 1f);
            sandboxRect.pivot = new Vector2(0f, 1f);
            sandboxRect.sizeDelta = new Vector2(340f, 140f);
            sandboxRect.anchoredPosition = new Vector2(24f, -24f);

            var sandboxImage = sandbox.AddComponent<Image>();
            sandboxImage.color = PanelBgColor;
            sandboxImage.raycastTarget = false;

            var badgeBox = CreateStaticReadoutBox("RaycasterBadgeBox", sandbox.transform, font, "Scene Raycaster: ACTIVE", 14, out var raycasterBadge);
            SetTopStretch(badgeBox.GetComponent<RectTransform>(), left: 16f, right: 16f, top: 16f, height: 38f);
            raycasterBadge.fontStyle = FontStyles.Bold;

            var sceneClickBtn = CreateButton("SceneClickButton", sandbox.transform, font, "Scene Clicks: 0", PrimaryButtonColor, 16);
            SetTopStretch(sceneClickBtn.GetComponent<RectTransform>(), left: 16f, right: 16f, top: 68f, height: 52f);
            var sceneClickLabel = sceneClickBtn.GetComponentInChildren<TMP_Text>(true);

            CreateDemoOverviewPanel(sceneCanvasGo.transform, font);

            var stageCanvasGo = CreateOverlayCanvas("ModalStageCanvas", sortingOrder: 50, out _);
            var stageInstance = (GameObject)PrefabUtility.InstantiatePrefab(stagePrefab, stageCanvasGo.transform);
            StretchFull(stageInstance.GetComponent<RectTransform>());
            var stageView = stageInstance.GetComponent<ModalStageView>();
            var backgroundButton = stageInstance.transform.Find("BackgroundRoot/BackDim")?.GetComponent<Button>();

            var inactiveRoot = CreateUiObject("InactiveModalRoot", stageCanvasGo.transform);
            StretchFull(inactiveRoot.GetComponent<RectTransform>());
            inactiveRoot.SetActive(false);

            var overlayCanvasGo = CreateOverlayCanvas("DebugOverlayCanvas", sortingOrder: 100, out _);

            var sidebar = CreateUiObject("ControlSidebar", overlayCanvasGo.transform);
            var sidebarRect = sidebar.GetComponent<RectTransform>();
            sidebarRect.anchorMin = new Vector2(1f, 0f);
            sidebarRect.anchorMax = new Vector2(1f, 1f);
            sidebarRect.pivot = new Vector2(1f, 0.5f);
            sidebarRect.offsetMin = new Vector2(-316f, 20f);
            sidebarRect.offsetMax = new Vector2(-20f, -20f);

            sidebar.AddComponent<Image>().color = OverlayBgColor;

            var sidebarLayout = sidebar.AddComponent<VerticalLayoutGroup>();
            sidebarLayout.padding = new RectOffset(18, 18, 20, 20);
            sidebarLayout.spacing = 10f;
            sidebarLayout.childAlignment = TextAnchor.UpperLeft;
            sidebarLayout.childControlWidth = true;
            sidebarLayout.childControlHeight = true;
            sidebarLayout.childForceExpandWidth = true;
            sidebarLayout.childForceExpandHeight = false;

            var menuTitle = CreateText("Title", sidebar.transform, font, "Modals Control", 20, FontStyles.Bold, TextPrimaryColor, TextAlignmentOptions.Left);
            menuTitle.gameObject.AddComponent<LayoutElement>().minHeight = 28f;

            CreateDivider("TopDivider", sidebar.transform, DividerColor);

            var enqueueBtn = CreateActionButton("EnqueueButton", sidebar.transform, font, "Enqueue Dialog (Queue)", PrimaryButtonColor, 42f, 14);
            var lockedBtn = CreateActionButton("LockedModalButton", sidebar.transform, font, "Locked Dialog (Confirm Only)", SecondaryButtonColor, 42f, 14);
            var pushAlertBtn = CreateActionButton("PushAlertButton", sidebar.transform, font, "Push Alert (Top · Same Code)", AlertButtonColor, 42f, 14);
            var pushCelebrationBtn = CreateActionButton("PushCelebrationButton", sidebar.transform, font, "Push Reward (Top · Particles)", CelebrationButtonColor, 42f, 14);
            var pushBusyBtn = CreateActionButton("PushBusyButton", sidebar.transform, font, "Push Busy Task (Blocks Close)", BusyButtonColor, 42f, 14);

            CreateDivider("MidDivider", sidebar.transform, DividerColor);

            var closeAllBtn = CreateActionButton("CloseAllButton", sidebar.transform, font, "Close All (Soft)", SecondaryButtonColor, 40f, 14);
            var forceCloseAllBtn = CreateActionButton("ForceCloseAllButton", sidebar.transform, font, "Force Close All (Instant)", DangerButtonColor, 40f, 14);

            CreateDivider("BottomDivider", sidebar.transform, DividerColor);

            CreateReadoutBox("StatusBox", sidebar.transform, font, "IsActive: False", 14, 38f, out var statusText);
            var logBox = CreateReadoutBox("LogBox", sidebar.transform, font, "Event log...", 13, 140f, out var logText);
            logBox.GetComponent<LayoutElement>().flexibleHeight = 1f;
            logText.alignment = TextAlignmentOptions.TopLeft;
            logText.lineSpacing = 4f;

            var sceneSandbox = sceneCanvasGo.AddComponent<DemoSceneSandbox>();
            SetSerializedFields(sceneSandbox, so =>
            {
                FindRequiredProperty(so, "_raycaster").objectReferenceValue = sceneRaycaster;
                FindRequiredProperty(so, "_raycasterBadge").objectReferenceValue = raycasterBadge;
                FindRequiredProperty(so, "_clickButton").objectReferenceValue = sceneClickBtn;
                FindRequiredProperty(so, "_clickLabel").objectReferenceValue = sceneClickLabel;
            });

            var backInput = stageCanvasGo.AddComponent<ModalDemoBackInput>();
            SetSerializedFields(backInput, so =>
            {
                FindRequiredProperty(so, "_backgroundButton").objectReferenceValue = backgroundButton;
            });

            var controlPanel = overlayCanvasGo.AddComponent<ModalDemoControlPanel>();
            SetSerializedFields(controlPanel, so =>
            {
                FindRequiredProperty(so, "_enqueueButton").objectReferenceValue = enqueueBtn;
                FindRequiredProperty(so, "_pushAlertButton").objectReferenceValue = pushAlertBtn;
                FindRequiredProperty(so, "_pushCelebrationButton").objectReferenceValue = pushCelebrationBtn;
                FindRequiredProperty(so, "_pushBusyButton").objectReferenceValue = pushBusyBtn;
                FindRequiredProperty(so, "_lockedModalButton").objectReferenceValue = lockedBtn;
                FindRequiredProperty(so, "_closeAllButton").objectReferenceValue = closeAllBtn;
                FindRequiredProperty(so, "_forceCloseAllButton").objectReferenceValue = forceCloseAllBtn;
                FindRequiredProperty(so, "_statusText").objectReferenceValue = statusText;
                FindRequiredProperty(so, "_logText").objectReferenceValue = logText;
            });

            var bootstrapGo = new GameObject("ModalDemoBootstrap");
            var bootstrap = bootstrapGo.AddComponent<ModalDemoBootstrap>();
            SetSerializedFields(bootstrap, so =>
            {
                FindRequiredProperty(so, "_stageView").objectReferenceValue = stageView;
                SetAssetReferenceGuid(so, "_windowPrefabRef", windowGuid);
                SetAssetReferenceGuid(so, "_alertWindowPrefabRef", alertGuid);
                SetAssetReferenceGuid(so, "_celebrationWindowPrefabRef", celebrationGuid);
                SetAssetReferenceGuid(so, "_busyWindowPrefabRef", busyGuid);
                FindRequiredProperty(so, "_inactiveRoot").objectReferenceValue = inactiveRoot.transform;
                FindRequiredProperty(so, "_sceneSandbox").objectReferenceValue = sceneSandbox;
                FindRequiredProperty(so, "_backInput").objectReferenceValue = backInput;
                FindRequiredProperty(so, "_controlPanel").objectReferenceValue = controlPanel;
            });

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void CreateDemoOverviewPanel(Transform parent, TMP_FontAsset font)
        {
            var panel = CreateUiObject("DemoOverviewPanel", parent);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(540f, 560f);
            rect.anchoredPosition = new Vector2(24f, -184f);

            var bg = panel.AddComponent<Image>();
            bg.color = PanelBgColor;
            bg.raycastTarget = false;

            var title = CreateText(
                "Title",
                panel.transform,
                font,
                "Modals Architecture Demo",
                22,
                FontStyles.Bold,
                BusyAccentColor,
                TextAlignmentOptions.Left);
            SetTopStretch(title.rectTransform, left: 22f, right: 22f, top: 18f, height: 32f);

            var subtitle = CreateText(
                "Subtitle",
                panel.transform,
                font,
                "Modular Unity modal window system (MVP + Addressables)",
                14,
                FontStyles.Normal,
                TextMutedColor,
                TextAlignmentOptions.Left);
            SetTopStretch(subtitle.rectTransform, left: 22f, right: 22f, top: 50f, height: 24f);

            var divider = CreateStaticDivider("Divider", panel.transform, DividerColor);
            SetTopStretch(divider, left: 22f, right: 22f, top: 82f, height: 1f);

            var body = CreateText(
                "Body",
                panel.transform,
                font,
                "- Queue & Push: Enqueue waits in FIFO order; Push opens on top right away and restores the previous modal after close.\n\n" +
                "- Shared Logic, Swappable Views: Dialog, Alert, and Reward share one Model, Presenter, and Factory - only the Addressables prefab and animation change.\n\n" +
                "- Busy & Locked States: Busy windows pause closing and new modals until done; Locked windows require explicit confirmation.\n\n" +
                "- Soft vs Force Close: Close All waits for busy tasks and plays hide animations; Force Close cancels everything immediately.\n\n" +
                "- Input Isolation: Active modals lock the scene raycaster above, while Esc or dim background clicks trigger Back.",
                15,
                FontStyles.Normal,
                TextPrimaryColor,
                TextAlignmentOptions.TopLeft);
            body.lineSpacing = 8f;
            SetStretchInsets(body.rectTransform, left: 22f, right: 22f, top: 96f, bottom: 20f);
        }

        private static string RegisterAddressablePrefab(string assetPath, string address)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings
                ?? AddressableAssetSettingsDefaultObject.GetSettings(true);
            if (settings == null)
                throw new InvalidOperationException("Failed to initialize AddressableAssetSettings.");

            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(guid))
                throw new InvalidOperationException($"Failed to resolve GUID for '{assetPath}'.");

            var group = settings.DefaultGroup;
            var entry = settings.CreateOrMoveEntry(guid, group);
            entry.address = address;
            EditorUtility.SetDirty(group);
            EditorUtility.SetDirty(settings);
            return guid;
        }

        private static void SetAssetReferenceGuid(SerializedObject so, string propertyName, string guid)
        {
            var referenceProperty = FindRequiredProperty(so, propertyName);
            FindRequiredRelative(referenceProperty, "m_AssetGUID").stringValue = guid;
        }

        private static GameObject CreateWindowRoot(
            string name,
            Transform parent,
            out ModalShell shell,
            out CanvasGroup canvasGroup,
            out GraphicRaycaster raycaster)
        {
            var root = CreateUiObject(name, parent);

            shell = root.AddComponent<ModalShell>();

            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = false;

            canvasGroup = root.GetComponent<CanvasGroup>();
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            raycaster = root.GetComponent<GraphicRaycaster>();
            raycaster.enabled = false;

            StretchFull(root.GetComponent<RectTransform>());
            return root;
        }

        private static GameObject CreateOverlayCanvas(string name, int sortingOrder, out GraphicRaycaster raycaster)
        {
            var canvasGo = CreateUiObject(name, null);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            raycaster = canvasGo.AddComponent<GraphicRaycaster>();
            return canvasGo;
        }

        private static MessageWindowButtonView CreateMessageButtonTemplate(
            Transform parent,
            TMP_FontAsset font,
            string label,
            Color primaryColor,
            int fontSize)
        {
            var button = CreateButton("ActionButtonTemplate", parent, font, label, primaryColor, fontSize);
            var background = button.GetComponent<Image>();
            var text = button.GetComponentInChildren<TMP_Text>(true);
            var buttonView = button.gameObject.AddComponent<MessageWindowButtonView>();

            SetSerializedFields(buttonView, so =>
            {
                FindRequiredProperty(so, "_button").objectReferenceValue = button;
                FindRequiredProperty(so, "_label").objectReferenceValue = text;
                FindRequiredProperty(so, "_background").objectReferenceValue = background;
                FindRequiredProperty(so, "_defaultColor").colorValue = SecondaryButtonColor;
                FindRequiredProperty(so, "_primaryColor").colorValue = primaryColor;
                FindRequiredProperty(so, "_destructiveColor").colorValue = DangerButtonColor;
            });

            buttonView.gameObject.SetActive(false);
            return buttonView;
        }

        private static void WireMessageView(
            MessageWindowView view,
            TMP_Text title,
            TMP_Text message,
            Button closeButton,
            Transform buttonsRoot,
            MessageWindowButtonView buttonTemplate)
        {
            SetSerializedFields(view, so =>
            {
                FindRequiredProperty(so, "_title").objectReferenceValue = title;
                FindRequiredProperty(so, "_message").objectReferenceValue = message;
                FindRequiredProperty(so, "_closeButton").objectReferenceValue = closeButton;
                FindRequiredProperty(so, "_buttonsRoot").objectReferenceValue = buttonsRoot;
                FindRequiredProperty(so, "_buttonTemplate").objectReferenceValue = buttonTemplate;
            });
        }

        private static void WireShellAndContainer(
            ModalShell shell,
            MessageWindowContainer container,
            CanvasGroup canvasGroup,
            GraphicRaycaster raycaster,
            Object displayEffect,
            Object focusEffect,
            MessageWindowView view)
        {
            SetSerializedFields(shell, so =>
            {
                FindRequiredProperty(so, "_canvasGroup").objectReferenceValue = canvasGroup;
                FindRequiredProperty(so, "_raycaster").objectReferenceValue = raycaster;
                FindRequiredProperty(so, "_displayEffect").objectReferenceValue = displayEffect;
                FindRequiredProperty(so, "_focusEffect").objectReferenceValue = focusEffect;
            });

            SetSerializedFields(container, so =>
            {
                FindRequiredProperty(so, "_view").objectReferenceValue = view;
                FindRequiredProperty(so, "_shell").objectReferenceValue = shell;
            });
        }

        private static RectTransform CreateStaticDivider(string name, Transform parent, Color color)
        {
            var divider = CreateUiObject(name, parent);
            var image = divider.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return divider.GetComponent<RectTransform>();
        }

        private static void CreateDivider(string name, Transform parent, Color color)
        {
            var divider = CreateStaticDivider(name, parent, color);
            var element = divider.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 1f;
            element.preferredHeight = 1f;
        }

        private static MessageWindowContainer SaveContainerPrefab(GameObject root, string assetPath)
        {
            var savedPrefab = SaveAndDestroyTemporaryPrefab(root, assetPath);
            var savedContainer = savedPrefab.GetComponent<MessageWindowContainer>();
            if (savedContainer == null)
                throw new InvalidOperationException($"Не удалось получить {nameof(MessageWindowContainer)} из '{assetPath}'.");

            return savedContainer;
        }

        private static GameObject SaveAndDestroyTemporaryPrefab(GameObject root, string assetPath)
        {
            try
            {
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, assetPath);
                if (prefab == null)
                    throw new InvalidOperationException($"Не удалось сохранить префаб по пути '{assetPath}'.");

                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject CreateUiObject(string name, Transform? parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            if (parent != null)
                go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        private static void SetStretchInsets(RectTransform rect, float left, float right, float top, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void SetTopStretch(RectTransform rect, float left, float right, float top, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void SetBottomStretch(RectTransform rect, float left, float right, float bottom, float height)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, bottom + height);
        }

        private static void SetTopRight(RectTransform rect, float right, float top, float size)
        {
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-right, -top);
            rect.sizeDelta = new Vector2(size, size);
        }

        private static GameObject CreateButtonsRow(Transform parent, float spacing)
        {
            var row = CreateUiObject("ButtonsRow", parent);
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return row;
        }

        private static Button CreateActionButton(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string label,
            Color color,
            float height = 46f,
            int fontSize = 16)
        {
            var button = CreateButton(name, parent, font, label, color, fontSize);
            var element = button.gameObject.AddComponent<LayoutElement>();
            element.minHeight = height;
            element.preferredHeight = height;
            return button;
        }

        private static Button CreateCloseButton(Transform parent, TMP_FontAsset font, Color color, int fontSize)
        {
            var go = CreateUiObject("CloseButton", parent);
            var image = go.AddComponent<Image>();
            image.color = color;

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;

            var text = CreateText("Label", go.transform, font, "X", fontSize, FontStyles.Bold, TextPrimaryColor, TextAlignmentOptions.Center);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            StretchFull(text.rectTransform);

            return button;
        }

        private static Button CreateButton(string name, Transform parent, TMP_FontAsset font, string label, Color color, int fontSize)
        {
            var go = CreateUiObject(name, parent);
            var image = go.AddComponent<Image>();
            image.color = color;

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;

            var text = CreateText("Label", go.transform, font, label, fontSize, FontStyles.Bold, TextPrimaryColor, TextAlignmentOptions.Center);
            StretchFull(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(12f, 4f);
            text.rectTransform.offsetMax = new Vector2(-12f, -4f);

            return button;
        }

        private static GameObject CreateStaticReadoutBox(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string initialText,
            int fontSize,
            out TMP_Text text)
        {
            var box = CreateUiObject(name, parent);
            var image = box.AddComponent<Image>();
            image.color = CardBgColor;
            image.raycastTarget = false;

            text = CreateText("Text", box.transform, font, initialText, fontSize, FontStyles.Normal, TextPrimaryColor, TextAlignmentOptions.Left);
            SetStretchInsets(text.rectTransform, left: 14f, right: 14f, top: 10f, bottom: 10f);
            return box;
        }

        private static GameObject CreateReadoutBox(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string initialText,
            int fontSize,
            float minHeight,
            out TMP_Text text)
        {
            var box = CreateStaticReadoutBox(name, parent, font, initialText, fontSize, out text);
            var element = box.AddComponent<LayoutElement>();
            element.minHeight = minHeight;
            return box;
        }

        private static TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string value,
            float fontSize,
            FontStyles fontStyle,
            Color color,
            TextAlignmentOptions alignment)
        {
            var go = CreateUiObject(name, parent);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = fontStyle;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
            text.richText = false;
            text.raycastTarget = false;
            return text;
        }

        private static void SetSerializedFields(Object target, Action<SerializedObject> configure)
        {
            var so = new SerializedObject(target);
            configure(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty FindRequiredProperty(SerializedObject so, string name)
        {
            var property = so.FindProperty(name);
            if (property == null)
                throw new InvalidOperationException($"Не найдено сериализуемое поле '{name}' у '{so.targetObject.GetType().Name}'.");
            return property;
        }

        private static SerializedProperty FindRequiredRelative(SerializedProperty parent, string name)
        {
            var property = parent.FindPropertyRelative(name);
            if (property == null)
                throw new InvalidOperationException($"Не найдено вложенное поле '{parent.propertyPath}.{name}'.");
            return property;
        }

        private static TMP_FontAsset LoadDefaultFont()
        {
            var font = ResolveExistingTmpFont();
            if (font != null)
                return font;

            var packageInfo = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TextMeshProUGUI).Assembly);
            if (packageInfo != null && !string.IsNullOrEmpty(packageInfo.resolvedPath))
            {
                string packagePath = Path.Combine(packageInfo.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
                if (File.Exists(packagePath))
                {
                    AssetDatabase.ImportPackage(packagePath, interactive: false);
                    AssetDatabase.Refresh();
                    font = ResolveExistingTmpFont();
                    if (font != null)
                        return font;
                }
            }

            throw new InvalidOperationException(
                "Не найден TMP_FontAsset. Импортируй Window -> TextMeshPro -> Import TMP Essential Resources и запусти билдер снова.");
        }

        private static TMP_FontAsset? ResolveExistingTmpFont()
        {
            if (TMP_Settings.defaultFontAsset != null)
                return TMP_Settings.defaultFontAsset;

            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (asset != null)
                    return asset;
            }

            return null;
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            var parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
