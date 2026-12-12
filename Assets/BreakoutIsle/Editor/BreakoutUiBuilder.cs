using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using BreakoutIsle.Audio;
using BreakoutIsle.Gameplay;
using BreakoutIsle.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BreakoutIsle.Editor
{
    [Serializable]
    public sealed class LevelMapRegion
    {
        public string name;
        public Rect worldRect;
        public Color color;
        public string label;

        public LevelMapRegion(string regionName, Rect rect, Color tint, string regionLabel = "")
        {
            name = regionName;
            worldRect = rect;
            color = tint;
            label = regionLabel;
        }
    }

    [Serializable]
    public sealed class LevelMapMarker
    {
        public string name;
        public Vector2 worldPosition;
        public Color color;
        public string label;
        public float size;

        public LevelMapMarker(string markerName, Vector2 position, Color tint, string markerLabel = "", float markerSize = 8f)
        {
            name = markerName;
            worldPosition = position;
            color = tint;
            label = markerLabel;
            size = markerSize;
        }
    }

    [Serializable]
    public sealed class LevelMapLayout
    {
        public string levelTitle = "NHÀ TÙ · MÀN 01/10";
        public string miniMapTitle = "SƠ ĐỒ KHU VỰC";
        public string mapTitle = "SƠ ĐỒ NHÀ TÙ";
        public Rect worldBounds = new Rect(2f, 2f, 36f, 20f);
        public Vector2 miniMapContentPosition = new Vector2(8f, 14f);
        public Vector2 miniMapContentSize = new Vector2(121f, 61f);
        public Vector2 fullMapContentPosition = new Vector2(10f, 13f);
        public Vector2 fullMapContentSize = new Vector2(154f, 130f);
        public bool useReadableFloorplan;
        public bool showDiscoveredHidingSpots = true;
        public float miniHidingMarkerSize = 4f;
        public float fullHidingMarkerSize = 6f;
        public LevelMapRegion[] regions = Array.Empty<LevelMapRegion>();
        public LevelMapMarker[] markers = Array.Empty<LevelMapMarker>();
    }

    public static class BreakoutUiBuilder
    {
        private const string Root = "Assets/BreakoutIsle";
        private const string CatalogPath = Root + "/Audio/AudioCatalog.asset";
        private const string ManifestPath = Root + "/Audio/AudioManifest.json";
        private const string SkinPath = Root + "/Art/UI/Skins/";
        private const string IconPath = Root + "/Art/UI/Icons/";
        private const string MenuPath = Root + "/Art/UI/Menu/menu_background.png";

        public static LevelMapLayout CreateLevel02MapLayout(Vector2 exitPosition)
        {
            var corridor = new Color(0.52f, 0.61f, 0.69f);
            return new LevelMapLayout
            {
                useReadableFloorplan = true,
                levelTitle = "NHÀ TÙ · MÀN 02/10",
                miniMapTitle = "SƠ ĐỒ KHU VỰC",
                mapTitle = "SƠ ĐỒ NHÀ TÙ · MÀN 02/10",
                worldBounds = new Rect(2f, 2f, 42f, 26f),
                miniMapContentPosition = new Vector2(22.5f, 10f),
                miniMapContentSize = new Vector2(92f, 57f),
                fullMapContentPosition = new Vector2(10f, 31.5f),
                fullMapContentSize = new Vector2(154f, 95.3f),
                regions = new[]
                {
                    new LevelMapRegion("Engineering hall", new Rect(8f, 14f, 5f, 2f), corridor),
                    new LevelMapRegion("Laundry passage", new Rect(19f, 6f, 3f, 4f), corridor),
                    new LevelMapRegion("Yard gate passage", new Rect(37f, 12f, 1f, 3f), corridor),
                    new LevelMapRegion("Cafeteria", new Rect(2f, 2f, 17f, 12f), new Color(0.88f, 0.58f, 0.28f), "NHÀ ĂN"),
                    new LevelMapRegion("Laundry", new Rect(22f, 2f, 15f, 12f), new Color(0.46f, 0.64f, 0.69f), "GIẶT"),
                    new LevelMapRegion("Engineering", new Rect(2f, 16f, 11f, 12f), new Color(0.54f, 0.63f, 0.48f), "KỸ THUẬT"),
                    new LevelMapRegion("Yard approach", new Rect(38f, 12f, 6f, 3f), new Color(0.78f, 0.70f, 0.45f))
                },
                markers = new[]
                {
                    new LevelMapMarker("Exit marker", exitPosition, new Color(1f, 0.48f, 0.27f), "RA", 8f),
                    new LevelMapMarker("Main power marker", new Vector2(5f, 21f), new Color(0.89f, 0.97f, 1f), "", 5f),
                    new LevelMapMarker("Chest marker", new Vector2(10.5f, 5.5f), new Color(0.89f, 0.97f, 1f), "", 5f)
                }
            };
        }

        [MenuItem("Breakout Isle/Audio/Build Audio Catalog")]
        public static AudioCatalog BuildAudioCatalog()
        {
            var sourcePath = Path.GetFullPath(ManifestPath);
            if (!File.Exists(sourcePath)) throw new FileNotFoundException("Audio event manifest is missing.", sourcePath);
            var json = File.ReadAllText(sourcePath);
            var eventsMatch = Regex.Match(json, "\\\"events\\\"\\s*:\\s*\\{(?<body>[\\s\\S]*?)\\}\\s*,\\s*\\\"assets\\\"", RegexOptions.CultureInvariant);
            if (!eventsMatch.Success) throw new InvalidDataException("AudioManifest.json does not contain the expected events object followed by assets.");

            var definitions = new List<AudioEventDefinition>();
            var missing = new List<string>();
            var eventPattern = new Regex("\\\"(?<id>[^\\\"]+)\\\"\\s*:\\s*\\[(?<clips>[^\\]]*)\\]", RegexOptions.CultureInvariant);
            var clipPattern = new Regex("\\\"(?<path>[^\\\"]+)\\\"", RegexOptions.CultureInvariant);
            foreach (Match eventMatch in eventPattern.Matches(eventsMatch.Groups["body"].Value))
            {
                var clips = new List<AudioClip>();
                foreach (Match clipMatch in clipPattern.Matches(eventMatch.Groups["clips"].Value))
                {
                    var relative = clipMatch.Groups["path"].Value.Replace('\\', '/');
                    var assetPath = Root + "/Audio/" + relative;
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
                    if (clip == null) missing.Add(eventMatch.Groups["id"].Value + " -> " + assetPath);
                    else clips.Add(clip);
                }
                definitions.Add(new AudioEventDefinition { id = eventMatch.Groups["id"].Value, clips = clips.ToArray() });
            }
            if (definitions.Count == 0) throw new InvalidDataException("Audio event manifest contains no event mappings.");
            if (missing.Count > 0) throw new InvalidDataException("Missing AudioClip references:\n" + string.Join("\n", missing));

            var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<AudioCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.SetEvents(definitions.ToArray());
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("Built AudioCatalog from " + definitions.Count + " manifest events.", catalog);
            return catalog;
        }

        public static GameObject BuildLevelHud(GameObject player, LevelSession session,
            CheckpointSaveCoordinator checkpointCoordinator = null, LevelMapLayout mapLayout = null)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (session == null) throw new ArgumentNullException(nameof(session));
            mapLayout = ValidateMapLayout(mapLayout ?? CreateLevel01MapLayout());
            EnsureEventSystem();
            var canvasRoot = new GameObject("Game HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasRoot.SetActive(false);
            var canvas = canvasRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640, 360);
            scaler.referencePixelsPerUnit = 32f;
            scaler.matchWidthOrHeight = 0.5f;
            canvasRoot.AddComponent<VietnameseFontBinder>();

            var panelSprite = LoadSprite(SkinPath + "panel.png");
            var buttonSprite = LoadSprite(SkinPath + "button.png");
            var selectedSprite = LoadSprite(SkinPath + "slot_selected.png");
            var warningSprite = LoadSprite(SkinPath + "warning.png");
            var controller = canvasRoot.AddComponent<GameHudController>();

            // Rows sit inside the panel's 8 px sliced border: title, stamina caption + bar (shared centre line), state.
            var top = CreateImage(canvasRoot.transform, "HUD Panel", panelSprite, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -10), new Vector2(218, 64), Image.Type.Sliced);
            top.raycastTarget = true;
            var heading = CreateText(top.transform, "Level Heading", mapLayout.levelTitle, 14, new Vector2(0, 1), new Vector2(12, -9), new Vector2(194, 16));
            if (mapLayout.levelTitle.Length > 16) heading.fontSize = 12;
            heading.color = new Color(1f, 0.78f, 0.36f);
            var staminaCaption = CreateText(top.transform, "Stamina Caption", "THỂ LỰC", 10, new Vector2(0, 1), new Vector2(12, -28), new Vector2(50, 12));
            var staminaTrack = CreateImage(top.transform, "Stamina Track", buttonSprite, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -29), new Vector2(142, 10), Image.Type.Sliced);
            staminaTrack.color = new Color(0.14f, 0.18f, 0.20f, 1f);
            var staminaMeter = CreateImage(top.transform, "Stamina Fill", null, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(67, -34), new Vector2(136, 6), Image.Type.Simple);
            staminaMeter.color = new Color(0.27f, 0.78f, 0.56f, 1f);
            var alert = CreateText(top.transform, "Stealth State", "ĐI NHẸ", 10, new Vector2(0, 1), new Vector2(12, -42), new Vector2(194, 12));
            alert.color = new Color(0.58f, 0.9f, 0.75f);

            var mini = CreateImage(canvasRoot.transform, "Minimap Panel", panelSprite, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -10), new Vector2(137, 95), Image.Type.Sliced);
            mini.raycastTarget = true;
            CreateText(mini.transform, "Minimap Heading", mapLayout.miniMapTitle, 11, new Vector2(0.5f, 1), new Vector2(0, -7), new Vector2(128, 16)).alignment = TextAnchor.MiddleCenter;
            var miniContent = BuildMapContent(mini.transform, player.transform, mapLayout, true);
            var miniMarker = CreateMapMarker(miniContent, "Rook marker", new Color(1f, 0.82f, 0.25f));
            if (mapLayout.useReadableFloorplan) AddMapOutline(miniMarker.gameObject);
            var miniTracker = canvasRoot.AddComponent<MinimapPlayerMarker>();
            miniTracker.Bind(miniContent, miniMarker, player.transform, mapLayout.worldBounds);
            EditorUtility.SetDirty(miniTracker);

            var objectivePanel = CreateImage(canvasRoot.transform, "Tab Map and Objectives", panelSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(490, 260), Image.Type.Sliced).gameObject;
            objectivePanel.GetComponent<Image>().raycastTarget = true;
            var objectiveText = CreateText(objectivePanel.transform, "Objective Checklist", "", 15, new Vector2(0, 1), new Vector2(24, -38), new Vector2(275, 150));
            objectiveText.alignment = TextAnchor.UpperLeft;
            // Long objective lines (with "— cần: …") wrap and shrink to fit beside the map.
            objectiveText.horizontalOverflow = HorizontalWrapMode.Wrap;
            objectiveText.resizeTextForBestFit = true;
            objectiveText.resizeTextMinSize = 9;
            objectiveText.resizeTextMaxSize = 15;
            var inventoryText = CreateText(objectivePanel.transform, "Quest and Support Items", "", 10, new Vector2(0, 0), new Vector2(20, 16), new Vector2(270, 40));
            inventoryText.alignment = TextAnchor.LowerLeft;
            var mapTitle = CreateText(objectivePanel.transform, "Map Title", mapLayout.mapTitle, 16, new Vector2(1, 1), new Vector2(-100, -34), new Vector2(170, 24));
            if (mapLayout.mapTitle.Length > 18) mapTitle.fontSize = 13;
            mapTitle.alignment = TextAnchor.MiddleCenter;
            var mapArea = CreateImage(objectivePanel.transform, "Map Area", panelSprite, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, -3), new Vector2(174, 158), Image.Type.Sliced);
            var fullMapContent = BuildMapContent(mapArea.transform, player.transform, mapLayout, false);
            var fullMapMarker = CreateMapMarker(fullMapContent, "Rook map marker", new Color(1f, 0.82f, 0.25f));
            if (mapLayout.useReadableFloorplan) AddMapOutline(fullMapMarker.gameObject);
            var fullMapTracker = canvasRoot.AddComponent<MinimapPlayerMarker>();
            fullMapTracker.Bind(fullMapContent, fullMapMarker, player.transform, mapLayout.worldBounds);
            EditorUtility.SetDirty(fullMapTracker);
            var mapClose = CreateButton(objectivePanel.transform, "ĐÓNG · TAB", buttonSprite, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 15), new Vector2(135, 30));
            objectivePanel.SetActive(false);

            var slotsPanel = CreateImage(canvasRoot.transform, "Support Inventory", panelSprite, new Vector2(0, 0), new Vector2(0, 0), new Vector2(12, 10), new Vector2(180, 52), Image.Type.Sliced);
            slotsPanel.raycastTarget = true;
            var slotImages = new Image[3];
            var slotTexts = new Text[3];
            var icons = LoadSupportIcons();
            for (var index = 0; index < 3; index++)
            {
                var slot = CreateImage(slotsPanel.transform, "Support Slot " + (index + 1), selectedSprite, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(6 + index * 58, 0), new Vector2(54, 38), Image.Type.Sliced);
                var icon = CreateImage(slot.transform, "Item Icon", null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(20, 20), Image.Type.Simple);
                icon.raycastTarget = false;
                icon.enabled = false;
                slotImages[index] = slot;
                slotTexts[index] = CreateText(slot.transform, "Slot Label", (index + 1).ToString(), 10, new Vector2(1, 0), new Vector2(-5, 3), new Vector2(14, 12));
                slotTexts[index].alignment = TextAnchor.LowerRight;
                var button = slot.gameObject.AddComponent<Button>();
                button.targetGraphic = slot;
                button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
                slot.gameObject.AddComponent<UIButtonAudio>();
                var slotButton = slot.gameObject.AddComponent<SupportSlotButton>();
                slotButton.Configure(controller, index);
                EditorUtility.SetDirty(slotButton);
            }
            var promptPanel = CreateImage(canvasRoot.transform, "Interaction Prompt", buttonSprite, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(230, 34), Image.Type.Sliced);
            promptPanel.raycastTarget = true;
            var promptText = CreateText(promptPanel.transform, "Prompt Text", "", 15, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(212, 28));
            var status = CreateText(canvasRoot.transform, "Feedback Message", "", 13, new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(430, 24));
            status.alignment = TextAnchor.MiddleCenter;
            var promptBinding = player.GetComponent<InteractionPromptHud>() ?? player.AddComponent<InteractionPromptHud>();
            SetObjectReference(promptBinding, "interactor", player.GetComponent<PlayerInteractor>());
            SetObjectReference(promptBinding, "promptText", promptText);
            SetObjectReference(promptBinding, "promptPanel", promptPanel.gameObject);
            promptBinding.Bind(player.GetComponent<PlayerInteractor>(), promptText, promptPanel.gameObject);
            EditorUtility.SetDirty(promptBinding);
            var staminaBinding = player.GetComponent<StaminaHud>() ?? player.AddComponent<StaminaHud>();
            SetObjectReference(staminaBinding, "meter", staminaMeter);
            staminaBinding.Bind(staminaMeter, player.GetComponent<PlayerMotor>());
            EditorUtility.SetDirty(staminaBinding);
            var messageBinding = session.GetComponent<LevelMessageHud>() ?? session.gameObject.AddComponent<LevelMessageHud>();
            SetObjectReference(messageBinding, "session", session);
            SetObjectReference(messageBinding, "messageText", status);
            messageBinding.Bind(session, status);
            EditorUtility.SetDirty(messageBinding);

            var pause = BuildOverlay(canvasRoot.transform, "Pause Menu", "TẠM DỪNG", panelSprite, buttonSprite,
                new[] { "TIẾP TỤC", "CÀI ĐẶT", "VỀ MENU" }, new Vector2(350, 250));
            var settings = BuildSettings(canvasRoot.transform, panelSprite, buttonSprite);
            var captured = BuildOverlay(canvasRoot.transform, "Caught Screen", "BẠN ĐÃ BỊ BẮT", panelSprite, buttonSprite,
                new[] { "THỬ LẠI ĐIỂM LƯU", "VỀ MENU" }, new Vector2(390, 220));
            var victory = BuildOverlay(canvasRoot.transform, "Victory Screen", "VƯỢT NGỤC THÀNH CÔNG", panelSprite, buttonSprite,
                new[] { "VỀ MENU" }, new Vector2(390, 190));
            var restart = BuildOverlay(canvasRoot.transform, "Restart Confirmation", "KHÔNG ĐỌC ĐƯỢC TỆP LƯU", panelSprite, buttonSprite,
                new[] { "BẮT ĐẦU LẠI", "HỦY" }, new Vector2(420, 205));
            pause.root.SetActive(false);
            settings.root.SetActive(false);
            captured.root.SetActive(false);
            victory.root.SetActive(false);
            restart.root.SetActive(false);

            var settingsController = settings.root.AddComponent<AudioSettingsPanel>();
            settingsController.Bind(settings.slider, settings.muteToggle);
            EditorUtility.SetDirty(settingsController);
            controller.ConfigureView(objectiveText, inventoryText, status, alert, objectivePanel, pause.root, settings.root,
                captured.root, victory.root, captured.buttons[0], pause.buttons[0], pause.buttons[1], settings.buttons[0],
                pause.buttons[2], slotImages, slotTexts, icons, selectedSprite, buttonSprite, settingsController,
                restart.root, restart.buttons[0], restart.buttons[1], mapClose,
                captured.buttons[1], victory.buttons[0]);
            controller.Bind(player.GetComponent<PlayerInputReader>(), player.GetComponent<PlayerMotor>(),
                player.GetComponent<PlayerInteractor>(), player.GetComponent<PlayerStealthState>(), session, checkpointCoordinator);
            EditorUtility.SetDirty(controller);
            var statusButton = CreateText(canvasRoot.transform, "Map Hint", "WASD di chuyển   ·   E tương tác   ·   TAB nhiệm vụ   ·   ESC tạm dừng", 10,
                new Vector2(1, 0), new Vector2(-12, 11), new Vector2(350, 18));
            statusButton.alignment = TextAnchor.LowerRight;

            BuildAudioRuntime(player);
            canvasRoot.SetActive(true);
            EditorUtility.SetDirty(canvasRoot);
            return canvasRoot;
        }

        public static GameObject BuildMainMenuUi(CheckpointSaveCoordinator coordinator = null)
        {
            EnsureEventSystem();
            var root = new GameObject("Main Menu UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.SetActive(false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640, 360);
            scaler.referencePixelsPerUnit = 32;
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<VietnameseFontBinder>();
            var background = CreateImage(root.transform, "Menu Background", LoadSprite(MenuPath), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640, 360), Image.Type.Simple);
            background.preserveAspect = false;
            background.raycastTarget = false;
            var titlePanel = CreateImage(root.transform, "Title Panel", LoadSprite(SkinPath + "panel.png"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-150, 4), new Vector2(270, 120), Image.Type.Sliced);
            CreateText(titlePanel.transform, "Title", "VƯỢT NGỤC", 34, new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(240, 50)).alignment = TextAnchor.MiddleCenter;
            CreateText(titlePanel.transform, "Tagline", "Một lối thoát. Nhiều lựa chọn.", 14, new Vector2(0.5f, 0.28f), Vector2.zero, new Vector2(240, 28)).alignment = TextAnchor.MiddleCenter;
            var buttons = new List<Button>();
            var labels = new[] { "CHƠI MỚI", "TIẾP TỤC", "CÀI ĐẶT", "THOÁT" };
            for (var i = 0; i < labels.Length; i++)
                buttons.Add(CreateButton(root.transform, labels[i], LoadSprite(SkinPath + "button.png"), new Vector2(0.77f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 65 - i * 48), new Vector2(205, 38)));
            var settings = BuildSettings(root.transform, LoadSprite(SkinPath + "panel.png"), LoadSprite(SkinPath + "button.png"));
            var confirm = BuildOverlay(root.transform, "Restart Confirmation", "KHÔNG ĐỌC ĐƯỢC TỆP LƯU", LoadSprite(SkinPath + "panel.png"), LoadSprite(SkinPath + "button.png"), new[] { "BẮT ĐẦU LẠI", "HỦY" }, new Vector2(420, 205));
            var saveStatus = CreateText(root.transform, "Save Availability", "", 11, new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(510, 22));
            saveStatus.alignment = TextAnchor.MiddleCenter;
            settings.root.SetActive(false);
            confirm.root.SetActive(false);
            var settingsController = settings.root.AddComponent<AudioSettingsPanel>();
            settingsController.Bind(settings.slider, settings.muteToggle);
            EditorUtility.SetDirty(settingsController);
            var menuCoordinator = coordinator != null ? coordinator : root.AddComponent<CheckpointSaveCoordinator>();
            var controller = root.AddComponent<MainMenuController>();
            controller.Configure(buttons[0], buttons[1], buttons[2], buttons[3], settings.buttons[0], settings.root,
                confirm.root, confirm.buttons[0], confirm.buttons[1], "Level01_Prison", "cell-start", menuCoordinator, saveStatus);
            BuildAudioRuntime(null);
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(menuCoordinator);
            root.SetActive(true);
            EditorUtility.SetDirty(root);
            return root;
        }

        private static void BuildAudioRuntime(GameObject player)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(CatalogPath);
            if (catalog == null) catalog = BuildAudioCatalog();
            var serviceObject = GameObject.Find("Breakout Audio Service");
            if (serviceObject == null) serviceObject = new GameObject("Breakout Audio Service");
            var service = serviceObject.GetComponent<AudioService>() ?? serviceObject.AddComponent<AudioService>();
            service.Configure(catalog);
            EditorUtility.SetDirty(serviceObject);
            EditorUtility.SetDirty(service);
            if (player != null && player.GetComponent<PlayerFootstepAudio>() == null) player.AddComponent<PlayerFootstepAudio>();
            if (player != null && player.GetComponent<PlayerInteractionAudio>() == null) player.AddComponent<PlayerInteractionAudio>();
            foreach (var guard in UnityEngine.Object.FindObjectsOfType<GuardBrain>(true))
                if (guard.GetComponent<GuardAudioEvents>() == null) guard.gameObject.AddComponent<GuardAudioEvents>();
            service.PlayLoop("ambience.prison", true);
            service.CrossfadeMusic("music.stealth");
        }

        private static void EnsureEventSystem()
        {
            var current = UnityEngine.Object.FindObjectOfType<EventSystem>();
            if (current != null)
            {
                var oldModule = current.GetComponent<StandaloneInputModule>();
                if (oldModule != null) UnityEngine.Object.DestroyImmediate(oldModule);
                if (current.GetComponent<InputSystemUIInputModule>() == null)
                {
                    var module = current.gameObject.AddComponent<InputSystemUIInputModule>();
                    module.AssignDefaultActions();
                }
                return;
            }
            var system = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            system.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        public static LevelMapLayout CreateLevel01MapLayout(Vector2? exitPosition = null)
        {
            var layout = new LevelMapLayout
            {
                useReadableFloorplan = true,
                levelTitle = "NHÀ TÙ · MÀN 01/10",
                miniMapTitle = "SƠ ĐỒ KHU VỰC",
                mapTitle = "SƠ ĐỒ NHÀ TÙ",
                worldBounds = Rect.MinMaxRect(2f, 2f, Level01SceneBuilder.ExitTunnelEndX, 22f),
                regions = new[]
                {
                    new LevelMapRegion("Cell block", new Rect(2, 2, 7, 8), new Color(0.95f, 0.63f, 0.25f), "BUỒNG"),
                    new LevelMapRegion("Vent entry", new Rect(7, 10, 2, 1), new Color(0.62f, 0.78f, 0.83f)),
                    new LevelMapRegion("Vent duct", new Rect(7, 11, 13, 1), new Color(0.62f, 0.78f, 0.83f)),
                    new LevelMapRegion("Vent outlet", new Rect(18, 10, 2, 1), new Color(0.62f, 0.78f, 0.83f)),
                    new LevelMapRegion("Dark route", new Rect(10, 2, 9, 5), new Color(0.42f, 0.57f, 0.67f), "LỐI TỐI"),
                    new LevelMapRegion("Main corridor", new Rect(10, 7, 17, 3), new Color(0.63f, 0.70f, 0.72f), "HÀNH LANG"),
                    new LevelMapRegion("West corridor", new Rect(20, 6, 4, 1), new Color(0.63f, 0.70f, 0.72f)),
                    new LevelMapRegion("Guard office", new Rect(23, 10, 12, 8), new Color(0.48f, 0.58f, 0.63f), "VĂN PHÒNG"),
                    new LevelMapRegion("Exit wing", Rect.MinMaxRect(35, 12, Level01SceneBuilder.ExitTunnelEndX, 15),
                        new Color(0.84f, 0.68f, 0.37f))
                },
                markers = new[]
                {
                    new LevelMapMarker("Exit marker", exitPosition ?? Level01SceneBuilder.ExitTriggerPosition, new Color(1f, 0.48f, 0.27f), "RA", 8f),
                    new LevelMapMarker("Vent entry marker", new Vector2(8f, 10.5f), new Color(0.89f, 0.97f, 1f), "", 4f),
                    new LevelMapMarker("Vent outlet marker", new Vector2(19f, 10.5f), new Color(0.89f, 0.97f, 1f), "", 4f)
                }
            };
            return layout;
        }

        private static LevelMapLayout ValidateMapLayout(LevelMapLayout layout)
        {
            if (layout.worldBounds.width <= 0f || layout.worldBounds.height <= 0f)
                throw new ArgumentException("Level map worldBounds must have positive width and height.", nameof(layout));
            if (layout.regions == null) layout.regions = Array.Empty<LevelMapRegion>();
            if (layout.markers == null) layout.markers = Array.Empty<LevelMapMarker>();
            if (string.IsNullOrWhiteSpace(layout.levelTitle)) layout.levelTitle = "BREAKOUT ISLE";
            if (string.IsNullOrWhiteSpace(layout.miniMapTitle)) layout.miniMapTitle = "SƠ ĐỒ KHU VỰC";
            if (string.IsNullOrWhiteSpace(layout.mapTitle)) layout.mapTitle = layout.levelTitle;
            if (layout.miniMapContentSize.x <= 0f || layout.miniMapContentSize.y <= 0f ||
                layout.fullMapContentSize.x <= 0f || layout.fullMapContentSize.y <= 0f)
                throw new ArgumentException("Level map content sizes must be positive.", nameof(layout));
            return layout;
        }

        public static Vector2 NormalizeMapPosition(Rect worldBounds, Vector2 worldPosition)
        {
            if (worldBounds.width <= 0f || worldBounds.height <= 0f)
                throw new ArgumentException("Map bounds must have positive width and height.", nameof(worldBounds));
            return new Vector2(
                (worldPosition.x - worldBounds.xMin) / worldBounds.width,
                (worldPosition.y - worldBounds.yMin) / worldBounds.height);
        }

        private static RectTransform BuildMapContent(Transform parent, Transform player, LevelMapLayout layout, bool minimap)
        {
            var content = minimap
                ? CreateMapContent(parent, "Minimap floorplan", layout.miniMapContentPosition, layout.miniMapContentSize)
                : CreateMapContent(parent, "Level Map Content", layout.fullMapContentPosition, layout.fullMapContentSize);
            PopulateMapContent(content, player, layout, minimap);
            return content;
        }

        private static void PopulateMapContent(RectTransform content, Transform player, LevelMapLayout layout, bool minimap)
        {
            foreach (var region in layout.regions)
            {
                if (region == null) continue;
                AddMapRegion(content, region, layout.worldBounds, minimap ? string.Empty : region.label,
                    layout.useReadableFloorplan);
            }
            foreach (var marker in layout.markers)
            {
                if (marker == null) continue;
                AddMapMarker(content, marker, layout.worldBounds, minimap, layout.useReadableFloorplan);
            }
            if (layout.showDiscoveredHidingSpots)
                AddDiscoveredHidingPoints(content, player, layout.worldBounds,
                    minimap ? layout.miniHidingMarkerSize : layout.fullHidingMarkerSize);
        }

        private static RectTransform CreateMapContent(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static void AddMapRegion(RectTransform parent, LevelMapRegion region, Rect bounds, string label, bool readable)
        {
            var clippedMin = new Vector2(
                Mathf.Clamp(region.worldRect.xMin, bounds.xMin, bounds.xMax),
                Mathf.Clamp(region.worldRect.yMin, bounds.yMin, bounds.yMax));
            var clippedMax = new Vector2(
                Mathf.Clamp(region.worldRect.xMax, bounds.xMin, bounds.xMax),
                Mathf.Clamp(region.worldRect.yMax, bounds.yMin, bounds.yMax));
            if (clippedMax.x <= clippedMin.x || clippedMax.y <= clippedMin.y) return;
            var width = parent.sizeDelta.x;
            var height = parent.sizeDelta.y;
            var min = new Vector2((clippedMin.x - bounds.xMin) / bounds.width, (clippedMin.y - bounds.yMin) / bounds.height);
            var size = new Vector2((clippedMax.x - clippedMin.x) / bounds.width * width, (clippedMax.y - clippedMin.y) / bounds.height * height);
            var sprite = readable ? null : LoadSprite(SkinPath + "button.png");
            var regionImage = CreateImage(parent, region.name, sprite, min, Vector2.zero,
                Vector2.zero, size, Image.Type.Simple);
            regionImage.color = readable
                ? Color.Lerp(region.color, new Color(0.08f, 0.12f, 0.19f), 0.36f)
                : region.color;
            regionImage.raycastTarget = false;
            if (!string.IsNullOrEmpty(label))
            {
                var labelSize = size - new Vector2(2f, 2f);
                if (readable) labelSize.x = Mathf.Max(22f, labelSize.x);
                var text = CreateText(regionImage.transform, region.name + " Label", label, 7,
                    new Vector2(0.5f, 0.5f), Vector2.zero, labelSize);
                text.alignment = TextAnchor.MiddleCenter;
                if (readable)
                {
                    text.horizontalOverflow = HorizontalWrapMode.Wrap;
                    text.resizeTextForBestFit = true;
                    text.resizeTextMinSize = 5;
                    text.resizeTextMaxSize = 7;
                    AddMapOutline(text.gameObject);
                }
            }
        }

        private static void AddMapMarker(RectTransform parent, LevelMapMarker markerDefinition, Rect bounds, bool minimap, bool readable)
        {
            if (!bounds.Contains(markerDefinition.worldPosition)) return;
            var normalized = NormalizeMapPosition(bounds, markerDefinition.worldPosition);
            var marker = CreateMapMarker(parent, markerDefinition.name, markerDefinition.color);
            marker.anchorMin = marker.anchorMax = normalized;
            var markerSize = markerDefinition.size * (minimap ? 0.8f : 1f);
            marker.sizeDelta = new Vector2(markerSize, markerSize);
            if (readable) AddMapOutline(marker.gameObject);
            if (minimap || string.IsNullOrWhiteSpace(markerDefinition.label)) return;
            var showLeft = readable && normalized.x > 0.8f;
            var label = CreateText(marker, markerDefinition.name + " Label", markerDefinition.label, readable ? 7 : 8,
                new Vector2(readable && !showLeft ? 1f : 0f, 0.5f),
                new Vector2(readable ? (showLeft ? -2f : 2f) : markerDefinition.size * 0.5f + 2f, 0f),
                new Vector2(23, 12));
            if (showLeft) label.rectTransform.pivot = new Vector2(1f, 0.5f);
            label.alignment = showLeft ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            label.color = readable ? markerDefinition.color : new Color(1f, 0.82f, 0.55f);
            if (readable) AddMapOutline(label.gameObject);
        }

        private static void AddMapOutline(GameObject target)
        {
            var outline = target.AddComponent<Outline>();
            outline.effectColor = new Color(0.04f, 0.07f, 0.11f, 0.95f);
            outline.effectDistance = new Vector2(1f, -1f);
        }

        private static RectTransform CreateMapMarker(RectTransform parent, string name, Color color)
        {
            var marker = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            marker.transform.SetParent(parent, false);
            var rect = marker.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(7, 7);
            var image = marker.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static void AddDiscoveredHidingPoints(RectTransform parent, Transform player, Rect bounds, float size)
        {
            var spots = UnityEngine.Object.FindObjectsOfType<HidingSpot>(true);
            foreach (var spot in spots)
            {
                if (spot == null) continue;
                var world = (Vector2)spot.transform.position;
                if (!bounds.Contains(world)) continue;
                var normalized = NormalizeMapPosition(bounds, world);
                var point = new GameObject("Discovered " + spot.name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HidingSpotMapReveal));
                point.transform.SetParent(parent, false);
                var rect = point.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = normalized;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(size, size);
                var image = point.GetComponent<Image>();
                image.color = new Color(0.55f, 0.9f, 0.86f);
                image.raycastTarget = false;
                var reveal = point.GetComponent<HidingSpotMapReveal>();
                reveal.Bind(spot, player);
                EditorUtility.SetDirty(reveal);
            }
        }

        private static (GameObject root, Button[] buttons) BuildOverlay(Transform parent, string name, string title, Sprite panelSprite, Sprite buttonSprite, string[] labels, Vector2 size)
        {
            var overlay = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlay.transform.SetParent(parent, false);
            var overlayRect = overlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = overlayRect.offsetMax = Vector2.zero;
            var blocker = overlay.GetComponent<Image>();
            blocker.color = new Color(0f, 0f, 0f, 0.72f);
            blocker.raycastTarget = true;
            var panel = CreateImage(overlay.transform, name + " Frame", panelSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, Image.Type.Sliced).gameObject;
            CreateText(panel.transform, name + " Heading", title, 21, new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(size.x - 30, 34)).alignment = TextAnchor.MiddleCenter;
            var buttons = new Button[labels.Length];
            for (var i = 0; i < labels.Length; i++)
                buttons[i] = CreateButton(panel.transform, labels[i], buttonSprite, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -66 - i * 46), new Vector2(Mathf.Min(300, size.x - 50), 36));
            return (overlay, buttons);
        }

        private static (GameObject root, Button[] buttons, Slider slider, Toggle muteToggle) BuildSettings(Transform parent, Sprite panelSprite, Sprite buttonSprite)
        {
            var overlay = new GameObject("Settings Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlay.transform.SetParent(parent, false);
            var overlayRect = overlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = overlayRect.offsetMax = Vector2.zero;
            var blocker = overlay.GetComponent<Image>();
            blocker.color = new Color(0f, 0f, 0f, 0.72f);
            blocker.raycastTarget = true;
            var panel = CreateImage(overlay.transform, "Settings Panel", panelSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(370, 228), Image.Type.Sliced).gameObject;
            CreateText(panel.transform, "Settings Heading", "CÀI ĐẶT ÂM THANH", 20, new Vector2(0.5f, 1), new Vector2(0, -27), new Vector2(330, 30)).alignment = TextAnchor.MiddleCenter;
            CreateText(panel.transform, "Volume Label", "ÂM LƯỢNG CHUNG", 13, new Vector2(0, 0.68f), new Vector2(26, 0), new Vector2(150, 24));
            var slider = CreateSlider(panel.transform, new Vector2(0, 0.55f), new Vector2(26, 0), new Vector2(315, 18));
            var mute = CreateToggle(panel.transform, "Tắt âm", new Vector2(0, 0.35f), new Vector2(31, 0));
            var back = CreateButton(panel.transform, "QUAY LẠI", buttonSprite, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(150, 34));
            return (overlay, new[] { back }, slider, mute);
        }

        private static Slider CreateSlider(Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var root = new GameObject("Master Volume", typeof(RectTransform), typeof(Slider));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var background = CreateImage(root.transform, "Background", LoadSprite(SkinPath + "button.png"), Vector2.zero, Vector2.zero, Vector2.zero, size, Image.Type.Sliced);
            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(root.transform, false);
            var fillRect = fillArea.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0, 0.2f); fillRect.anchorMax = new Vector2(1, 0.8f); fillRect.offsetMin = new Vector2(5, 0); fillRect.offsetMax = new Vector2(-5, 0);
            var fill = CreateImage(fillArea.transform, "Fill", LoadSprite(SkinPath + "warning.png"), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Image.Type.Sliced);
            var handle = CreateImage(root.transform, "Handle", LoadSprite(SkinPath + "slot_selected.png"), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 22), Image.Type.Sliced);
            handle.raycastTarget = true;
            var slider = root.GetComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = 1f;
            background.raycastTarget = false;
            return slider;
        }

        private static Toggle CreateToggle(Transform parent, string label, Vector2 anchor, Vector2 position)
        {
            var root = new GameObject("Mute Toggle", typeof(RectTransform), typeof(Toggle));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = anchor; rect.anchoredPosition = position; rect.sizeDelta = new Vector2(220, 30);
            var box = CreateImage(root.transform, "Toggle Box", LoadSprite(SkinPath + "button.png"), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(15, 0), new Vector2(20, 20), Image.Type.Sliced);
            box.raycastTarget = true;
            var check = CreateImage(box.transform, "Checkmark", LoadSprite(SkinPath + "warning.png"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12, 12), Image.Type.Sliced);
            CreateText(root.transform, "Toggle Label", label, 13, new Vector2(0, 0.5f), new Vector2(44, 0), new Vector2(150, 24));
            var toggle = root.GetComponent<Toggle>();
            toggle.targetGraphic = box; toggle.graphic = check;
            return toggle;
        }

        private static Button CreateButton(Transform parent, string label, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var image = CreateImage(parent, label, sprite, anchor, pivot, position, size, Image.Type.Sliced);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            var text = CreateText(image.transform, "Label", label, 14, new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(14, 6));
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            image.gameObject.AddComponent<UIButtonAudio>();
            return button;
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Image.Type type)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = type;
            image.raycastTarget = false;
            return image;
        }

        private static Text CreateText(Transform parent, string name, string value, int size, Vector2 anchor, Vector2 position, Vector2 dimensions)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            var text = go.GetComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static Sprite[] LoadSupportIcons()
        {
            var ids = new[] { "spoon", "keycard", "brass_key", "wire_cutters", "shovel", "map_fragment", "cipher_note", "civilian_clothes", "stone", "tin_can", "glass_bottle", "firecracker", "meat", "energy_drink", "boat_key", "port_pass", "pickaxe" };
            var result = new List<Sprite>();
            foreach (var id in ids)
            {
                var sprite = LoadSprite(IconPath + id + ".png");
                if (sprite != null) result.Add(sprite);
            }
            return result.ToArray();
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            foreach (var item in AssetDatabase.LoadAllAssetsAtPath(path))
                if (item is Sprite loaded) return loaded;
            if (File.Exists(Path.GetFullPath(path))) Debug.LogWarning("UI image is not imported as a Sprite: " + path);
            return null;
        }

        private static void SetObjectReference(UnityEngine.Object target, string property, UnityEngine.Object reference)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property);
            if (field == null) throw new InvalidOperationException("Serialized field not found: " + target.GetType().Name + "." + property);
            field.objectReferenceValue = reference;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
