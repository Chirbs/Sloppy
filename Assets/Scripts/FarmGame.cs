using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OrchardShift
{
    [Serializable]
    public sealed class FarmSave
    {
        public int coins = 50;
        public int score;
        public int basket;
        public int basketUpgrade;
        public int speedUpgrade;
        public int reachUpgrade;
        public int irrigationUpgrade;
        public int combineUpgrade;
        public int expansionUpgrade;
        public int harvested;
        public int fieldCollected;
        public int deliveries;
        public bool wheatHarvested;
    }

    public sealed class FarmGame : MonoBehaviour
    {
        private const int OrderSize = 24;
        private static readonly string[] Regions = { "Старый яблоневый сад", "Стеклянная теплица", "Долина цитрусов", "Высокогорные террасы", "Осенние сады", "Ночное цветение" };
        public int SpeedUpgrade => save.speedUpgrade;
        public int Coins => save.coins;
        public int BasketCount => save.basket;
        public int Capacity => 6 + save.basketUpgrade * 4;
        public bool WorkshopOpen => workshopOpen;

        private FarmSave save = new FarmSave();
        private readonly List<FruitCrop> crops = new List<FruitCrop>(300);
        private FirstPersonController player;
        private WheatPatch wheat;
        private GameObject combineMachine;
        private Text hudText;
        private Text promptText;
        private Text seasonText;
        private Text performanceText;
        private GameObject workshopPanel;
        private Text shopMoney;
        private readonly List<Text> upgradeLabels = new List<Text>(6);
        private readonly List<Func<string>> upgradeDescriptions = new List<Func<string>>(6);
        private bool workshopOpen;
        private bool performanceVisible;
        private float performanceTimer;
        private float smoothedFrameTime;
        private float messageTime;
        private string message = "WASD — идти   ·   мышь — осмотреться   ·   E — собрать / сдать";

        public void StartGame()
        {
            LoadSave();
            CreateAtmosphere();
            var world = new OrchardWorldBuilder(this, save.expansionUpgrade);
            world.Build();
            wheat = world.Wheat;
            RestoreHarvestedCrops();
            CreatePlayer();
            CreateInterface();
            RefreshHud();
        }

        private void Update()
        {
            if (messageTime > 0f)
            {
                messageTime -= Time.deltaTime;
                if (messageTime <= 0f) SetMessage("WASD — идти   ·   мышь — осмотреться   ·   E — собрать / сдать");
            }
            if (Input.GetKeyDown(KeyCode.F5)) SaveGame();
            if (Input.GetKeyDown(KeyCode.F3))
            {
                performanceVisible = !performanceVisible;
                if (performanceText != null) performanceText.transform.parent.gameObject.SetActive(performanceVisible);
            }
            if (performanceVisible)
            {
                smoothedFrameTime = Mathf.Lerp(smoothedFrameTime <= 0f ? Time.unscaledDeltaTime : smoothedFrameTime, Time.unscaledDeltaTime, .12f);
                performanceTimer -= Time.unscaledDeltaTime;
                if (performanceTimer <= 0f && performanceText != null)
                {
                    performanceTimer = .35f;
                    long memoryMb = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
                    performanceText.text = $"{1f / Mathf.Max(smoothedFrameTime, .001f):0} FPS  ·  {smoothedFrameTime * 1000f:0.0} ms\nUnity memory: {memoryMb} MiB";
                }
            }
            if (messageTime <= 0f && !workshopOpen) UpdateInteractionPrompt();
        }

        private void UpdateInteractionPrompt()
        {
            if (player == null || player.ViewCamera == null || promptText == null) return;
            if (Vector3.Distance(player.transform.position, new Vector3(0, 0, 1)) < 4f)
            {
                promptText.text = save.basket > 0 ? "E  ·  сдать собранный урожай" : "Амбар  ·  корзина пока пуста";
                return;
            }
            if (Physics.Raycast(player.ViewCamera.transform.position, player.ViewCamera.transform.forward, out var hit, 5f, ~0, QueryTriggerInteraction.Collide))
            {
                var crop = hit.collider.GetComponentInParent<FruitCrop>();
                if (crop != null) { promptText.text = save.basket >= Capacity ? "Корзина заполнена  ·  вернитесь к амбару" : $"E  ·  сорвать {crop.CropName}"; return; }
                if (hit.collider.GetComponentInParent<WheatPatch>() != null)
                {
                    promptText.text = save.combineUpgrade > 0 ? "E  ·  убрать пшеницу комбайном" : "Пшеница  ·  нужен комбайн";
                    return;
                }
            }
            promptText.text = "WASD  ·  идти     Shift  ·  бежать     E  ·  собрать";
        }

        private void CreateAtmosphere()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.49f, .66f, .78f);
            RenderSettings.ambientEquatorColor = new Color(.44f, .47f, .38f);
            RenderSettings.ambientGroundColor = new Color(.23f, .25f, .18f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.57f, .68f, .71f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .0017f;
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadowResolution = UnityEngine.ShadowResolution.VeryHigh;
            QualitySettings.shadowDistance = 90f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 90;
            var volumeObject = new GameObject("Subtle cinematic color grade");
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = volume.profile.Add<Bloom>();
            bloom.threshold.Override(.92f);
            bloom.intensity.Override(.18f);
            bloom.scatter.Override(.45f);
            var grading = volume.profile.Add<ColorAdjustments>();
            grading.postExposure.Override(.05f);
            grading.contrast.Override(8f);
            grading.saturation.Override(10f);
            var tonemapping = volume.profile.Add<Tonemapping>();
            tonemapping.mode.Override(TonemappingMode.ACES);
            var vignette = volume.profile.Add<Vignette>();
            vignette.intensity.Override(.16f);
            vignette.smoothness.Override(.48f);
        }

        private void CreatePlayer()
        {
            var go = new GameObject("Player — first person");
            go.transform.position = new Vector3(0, .2f, -7.5f);
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var controller = go.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = .34f;
            controller.center = new Vector3(0, .9f, 0);
            controller.slopeLimit = 48f;
            controller.stepOffset = .32f;
            var cameraObject = new GameObject("First-person camera");
            cameraObject.transform.SetParent(go.transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 1.62f, 0);
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 78f;
            camera.nearClipPlane = .06f;
            camera.farClipPlane = 180f;
            camera.allowHDR = true;
            camera.allowMSAA = true;
            cameraObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            player = go.AddComponent<FirstPersonController>();
            player.Initialize(this, camera);
            var audio = cameraObject.AddComponent<AudioListener>();
            audio.enabled = true;
        }

        private void CreateInterface()
        {
            var eventSystem = FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                var eventObject = new GameObject("EventSystem");
                eventObject.AddComponent<EventSystem>();
                eventObject.AddComponent<StandaloneInputModule>();
            }
            var canvasObject = new GameObject("Farm HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            var header = Panel(canvas.transform, "Header", new Vector2(26, -24), new Vector2(510, 122), new Color(.035f, .055f, .045f, .88f), TextAnchor.UpperLeft);
            var title = Label(header.transform, "Title", "ORCHARD SHIFT  /  ПОЛЕ И УРОЖАЙ", 19, new Vector2(18, -12), new Vector2(480, 31), new Color(1f, .86f, .61f), FontStyle.Bold, TextAnchor.MiddleLeft);
            hudText = Label(header.transform, "Farm status", "", 15, new Vector2(18, -50), new Vector2(480, 58), new Color(.88f, .93f, .86f), FontStyle.Normal, TextAnchor.UpperLeft);
            var controls = Label(canvas.transform, "Controls", "WASD — ходьба     Shift — бег     E — действие     U — мастерская     F3 — производительность     F5 — сохранить", 15, new Vector2(28, -151), new Vector2(930, 30), Color.white, FontStyle.Normal, TextAnchor.MiddleLeft);
            var objective = Panel(canvas.transform, "Objective", new Vector2(-28, -24), new Vector2(365, 115), new Color(.035f, .055f, .045f, .88f), TextAnchor.UpperRight);
            seasonText = Label(objective.transform, "Season", "", 15, new Vector2(10, -12), new Vector2(340, 28), new Color(1f, .86f, .61f), FontStyle.Bold, TextAnchor.MiddleRight);
            Label(objective.transform, "Goal", "Соберите фрукты в саду.\nОтнесите корзину к амбару.", 14, new Vector2(10, -45), new Vector2(340, 54), new Color(.88f, .93f, .86f), FontStyle.Normal, TextAnchor.UpperRight);
            var performancePanel = Panel(canvas.transform, "Performance monitor", new Vector2(-28, -151), new Vector2(290, 68), new Color(.035f, .055f, .045f, .88f), TextAnchor.UpperRight);
            performanceText = Label(performancePanel.transform, "Performance stats", "", 14, new Vector2(12, -8), new Vector2(265, 54), new Color(.86f, .94f, .84f), FontStyle.Normal, TextAnchor.MiddleRight);
            performancePanel.SetActive(false);
            var crosshair = new GameObject("Crosshair", typeof(RectTransform), typeof(Image));
            crosshair.transform.SetParent(canvas.transform, false);
            var cross = crosshair.GetComponent<RectTransform>();
            cross.anchorMin = cross.anchorMax = new Vector2(.5f, .5f);
            cross.sizeDelta = new Vector2(7, 7);
            crosshair.GetComponent<Image>().color = new Color(1f, .9f, .68f, .9f);
            var prompt = Panel(canvas.transform, "Prompt", new Vector2(0, -420), new Vector2(620, 52), new Color(.035f, .055f, .045f, .72f), TextAnchor.MiddleCenter);
            promptText = Label(prompt.transform, "Prompt text", message, 17, new Vector2(12, -4), new Vector2(590, 42), Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Button(canvas.transform, "Workshop button", "МАСТЕРСКАЯ  [U]", new Vector2(-812, 324), new Vector2(240, 46), ToggleWorkshop);
            CreateWorkshop(canvas.transform);
        }

        private void CreateWorkshop(Transform parent)
        {
            workshopPanel = Panel(parent, "Workshop panel", Vector2.zero, new Vector2(650, 700), new Color(.035f, .055f, .05f, .97f), TextAnchor.UpperCenter);
            var rect = workshopPanel.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(650, 720);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            Label(workshopPanel.transform, "Shop title", "МАСТЕРСКАЯ САДОВОДА", 25, new Vector2(18, -15), new Vector2(610, 44), new Color(1f, .84f, .56f), FontStyle.Bold, TextAnchor.MiddleCenter);
            shopMoney = Label(workshopPanel.transform, "Shop money", "", 17, new Vector2(18, -58), new Vector2(610, 32), Color.white, FontStyle.Normal, TextAnchor.MiddleCenter);
            var rows = new (string title, string description, Func<int> level, Func<int> price, Action buy)[]
            {
                ("Корзина", "+4 продукта за рейс", () => save.basketUpgrade, () => 90 + save.basketUpgrade * 120, () => Buy("basket")),
                ("Ботинки", "+0,7 м/с к скорости", () => save.speedUpgrade, () => 130 + save.speedUpgrade * 180, () => Buy("speed")),
                ("Садовые ножницы", "+0,5 м к радиусу сбора", () => save.reachUpgrade, () => 100 + save.reachUpgrade * 150, () => Buy("reach")),
                ("Капельный полив", "+1 монета за фрукт", () => save.irrigationUpgrade, () => 180 + save.irrigationUpgrade * 260, () => Buy("irrigation")),
                ("Комбайн", "+30 пучков пшеницы за рейс", () => save.combineUpgrade, () => 550 + save.combineUpgrade * 850, () => Buy("combine")),
                ("Новые посадки", "+6 плодовых деревьев", () => save.expansionUpgrade, () => 400 + save.expansionUpgrade * 600, () => Buy("expansion"))
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                int y = 150 - i * 76;
                string id = row.title;
                var upgradeButton = Button(workshopPanel.transform, "Upgrade " + id, "", new Vector2(0, y), new Vector2(590, 66), row.buy);
                var label = Label(upgradeButton.transform, "Upgrade label", "", 15, new Vector2(14, -4), new Vector2(562, 56), Color.white, FontStyle.Normal, TextAnchor.MiddleLeft);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, .5f);
                label.rectTransform.pivot = new Vector2(.5f, .5f);
                label.rectTransform.anchoredPosition = Vector2.zero;
                upgradeLabels.Add(label);
                upgradeDescriptions.Add(() => $"{row.title}  ·  ур. {row.level()}    |    {row.description}    |    {row.price()} ◈");
            }
            Button(workshopPanel.transform, "Close workshop", "ЗАКРЫТЬ  [U / Esc]", new Vector2(80, -305), new Vector2(490, 56), ToggleWorkshop);
            workshopPanel.SetActive(false);
        }

        public void ToggleWorkshop()
        {
            if (workshopPanel == null) return;
            workshopOpen = !workshopOpen;
            workshopPanel.SetActive(workshopOpen);
            if (workshopOpen)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                RefreshHud();
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        public void Interact(Camera camera)
        {
            if (Vector3.Distance(player.transform.position, new Vector3(0, 0, 1)) < 4f)
            {
                Deliver();
                return;
            }
            if (Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 4.3f + save.reachUpgrade * .5f, ~0, QueryTriggerInteraction.Collide))
            {
                var crop = hit.collider.GetComponentInParent<FruitCrop>();
                if (crop != null)
                {
                    if (save.fieldCollected >= OrderSize) { SetMessage("Заказ собран. Отнесите всю корзину в амбар."); return; }
                    if (save.basket >= Capacity) { SetMessage("Корзина полна! Вернитесь к амбару и сдайте урожай."); return; }
                    if (crop.Harvest())
                    {
                        save.basket++;
                        save.harvested++;
                        save.fieldCollected++;
                        SetMessage($"Сорвано: {crop.CropName}   ·   корзина {save.basket}/{Capacity}");
                        RefreshHud();
                        SaveGame();
                    }
                    return;
                }
                var patch = hit.collider.GetComponentInParent<WheatPatch>();
                if (patch != null)
                {
                    if (save.combineUpgrade == 0) { SetMessage("Для уборки этой делянки купите комбайн в мастерской."); return; }
                    if (patch.Harvest())
                    {
                        save.basket += 30 * save.combineUpgrade;
                        save.wheatHarvested = true;
                        SetMessage($"Комбайн убрал пшеницу: +{30 * save.combineUpgrade} пучков");
                        RefreshHud();
                        SaveGame();
                    }
                    return;
                }
            }
            if (save.basket > 0) SetMessage("Наведитесь на спелый плод или вернитесь к отметке АМБАРА.");
            else SetMessage("Наведитесь на фрукт и нажмите E, чтобы сорвать его.");
        }

        private void Deliver()
        {
            if (save.basket <= 0) { SetMessage("Корзина пуста — соберите плоды в саду."); return; }
            int quantity = save.basket;
            int reward = quantity * (3 + save.irrigationUpgrade);
            save.basket = 0;
            save.coins += reward;
            save.score += quantity * 10;
            if (save.fieldCollected >= OrderSize)
            {
                save.deliveries++;
                save.fieldCollected = 0;
                foreach (var crop in crops) crop.Regrow();
                save.wheatHarvested = false;
                if (wheat != null) wheat.SetVisible(true);
                save.coins += 40 + (save.deliveries % 30 == 0 ? 250 : 0);
                OrchardWorldBuilder.ApplyRegion(save.deliveries);
                SetMessage($"Поставка {save.deliveries} завершена! У каждой корзины новый урожай.");
            }
            else SetMessage($"Урожай принят в амбар: {quantity} шт.   ·   +{reward} ◈");
            RefreshHud();
            SaveGame();
        }

        private void Buy(string id)
        {
            int cost = id switch
            {
                "basket" => 90 + save.basketUpgrade * 120,
                "speed" => 130 + save.speedUpgrade * 180,
                "reach" => 100 + save.reachUpgrade * 150,
                "irrigation" => 180 + save.irrigationUpgrade * 260,
                "combine" => 550 + save.combineUpgrade * 850,
                "expansion" => 400 + save.expansionUpgrade * 600,
                _ => int.MaxValue
            };
            if (save.coins < cost) { SetMessage($"Нужно {cost} монет. Отнесите собранный урожай в амбар."); return; }
            save.coins -= cost;
            switch (id)
            {
                case "basket": save.basketUpgrade++; break;
                case "speed": save.speedUpgrade++; break;
                case "reach": save.reachUpgrade++; break;
                case "irrigation": save.irrigationUpgrade++; break;
                case "combine":
                    save.combineUpgrade++;
                    if (combineMachine != null) combineMachine.SetActive(true);
                    break;
                case "expansion": save.expansionUpgrade++; break;
            }
            SetMessage("Улучшение установлено. Изменение уже действует в поле.");
            RefreshHud();
            SaveGame();
        }

        private void RefreshHud()
        {
            int region = Mathf.Min(save.deliveries / 30, Regions.Length - 1);
            if (hudText != null) hudText.text = $"{Regions[region]}  ·  {save.score:N0} очков\n◈ {save.coins:N0} монет    ·    урожай {save.harvested:N0}\nЗаказ {save.fieldCollected}/{OrderSize}    ·    корзина {save.basket}/{Capacity}";
            if (seasonText != null) seasonText.text = save.deliveries >= 180 ? "БЕСКОНЕЧНЫЙ САД  ·  СЕЗОН ПРОЙДЕН" : $"СМЕНА {save.deliveries + 1}/180  ·  {Regions[region]}";
            if (shopMoney != null) shopMoney.text = $"Баланс: ◈ {save.coins:N0}   ·   корзина: {save.basket}/{Capacity}";
            for (int i = 0; i < upgradeLabels.Count; i++) upgradeLabels[i].text = upgradeDescriptions[i]();
        }

        private void SetMessage(string text)
        {
            message = text;
            if (promptText != null) promptText.text = text;
            messageTime = 5f;
        }

        private void RestoreHarvestedCrops()
        {
            int count = Mathf.Min(save.fieldCollected, crops.Count);
            for (int i = 0; i < count; i++) crops[i].gameObject.SetActive(false);
            if (save.wheatHarvested && wheat != null) wheat.SetVisible(false);
        }

        public void RegisterCrop(FruitCrop crop) => crops.Add(crop);
        public void RegisterCombine(GameObject machine) => combineMachine = machine;
        public int ExpansionLevel => save.expansionUpgrade;
        public int CombineLevel => save.combineUpgrade;
        public int Deliveries => save.deliveries;

        private void SaveGame()
        {
            PlayerPrefs.SetString("OrchardShift.Save", JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }

        private void LoadSave()
        {
            string json = PlayerPrefs.GetString("OrchardShift.Save", string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try { save = JsonUtility.FromJson<FarmSave>(json) ?? new FarmSave(); }
                catch { save = new FarmSave(); }
            }
        }

        private static GameObject Panel(Transform parent, string name, Vector2 position, Vector2 size, Color color, TextAnchor anchor)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = anchor == TextAnchor.UpperRight ? new Vector2(1, 1) : anchor == TextAnchor.UpperLeft ? new Vector2(0, 1) : new Vector2(.5f, .5f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = anchor == TextAnchor.UpperRight ? new Vector2(1, 1) : anchor == TextAnchor.UpperLeft ? new Vector2(0, 1) : new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            panel.GetComponent<Image>().color = color;
            return panel;
        }

        private static Text Label(Transform parent, string name, string value, int size, Vector2 position, Vector2 dimensions, Color color, FontStyle style, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            var text = go.GetComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = size;
            text.color = color;
            text.fontStyle = style;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static GameObject Button(Transform parent, string name, string title, Vector2 position, Vector2 size, Action action)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = new Color(.14f, .25f, .19f, .98f);
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => action?.Invoke());
            if (!string.IsNullOrEmpty(title))
            {
                var text = Label(go.transform, "Button label", title, 15, new Vector2(12, -4), new Vector2(size.x - 24, size.y - 8), Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
                text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(.5f, .5f);
                text.rectTransform.pivot = new Vector2(.5f, .5f);
                text.rectTransform.anchoredPosition = Vector2.zero;
            }
            return go;
        }
    }
}
