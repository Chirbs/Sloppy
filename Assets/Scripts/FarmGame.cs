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
        public long coins;
        public long wheatRemaining = 1000000;
        public long harvestedHeads;
        public long headsInSack;
        public long unthreshedHeads;
        public long dirtyGrain;
        public long cleanGrain;
        public int grainQuality = 65;
        public int contractIndex;
        public long contractProgress;
        public int toolLevel;
        public int cartLevel;
        public int thresherLevel;
        public int cleanerLevel;
        public int tractorLevel;
        public int fieldLevel;
        public int deliveries;
    }

    public sealed class FarmGame : MonoBehaviour
    {
        private const long StarterFieldSize = 1000000;
        private const string SaveKey = "WheatHarvest.Save.v1";
        private static readonly string[] UpgradeIds = { "tool", "cart", "thresher", "cleaner", "tractor", "field" };
        private static readonly string[] UpgradeNames = { "Ручной инструмент", "Ручная тележка", "Молотилка", "Очиститель зерна", "Трактор и жатка", "Расширение поля" };
        private static readonly string[] UpgradeDetails =
        {
            "Больше колосьев за одно действие",
            "Больше урожая переносится за рейс",
            "Больше сырья обмолачивается за раз",
            "Выше чистота и цена партии",
            "Резко повышает скорость уборки",
            "Открывает новые участки поля"
        };
        private static readonly string[] ContractNames = { "Пробная поставка", "Заказ мельницы", "Пекарский контракт", "Мельничный кооператив", "Региональный элеватор", "Экспортная партия" };
        private static readonly long[] ContractTargets = { 25, 250, 2500, 25000, 250000, 1000000 };
        private static readonly int[] ContractGrades = { 65, 70, 76, 82, 88, 94 };
        private static readonly long[] ContractBonuses = { 100, 750, 6000, 50000, 400000, 3500000 };

        public int SpeedUpgrade => save.tractorLevel * 2;
        public bool WorkshopOpen => workshopOpen;
        public long WheatRemaining => save.wheatRemaining;
        public int ExpansionLevel => save.fieldLevel;
        public int CombineLevel => save.tractorLevel;
        public int Deliveries => save.deliveries;

        private FarmSave save = new FarmSave();
        private WheatPatch wheat;
        private GameObject combineMachine;
        private FirstPersonController player;
        private Text hudText;
        private Text promptText;
        private Text moneyText;
        private Text contractText;
        private readonly List<Text> upgradeRows = new List<Text>(6);
        private readonly List<Action> buyActions = new List<Action>(6);
        private GameObject workshopPanel;
        private bool workshopOpen;
        private bool started;
        private string currentMessage = "Идите к полю, наведите прицел на пшеницу и нажмите E.";
        private float messageTimer;

        public void StartGame()
        {
            if (started) return;
            started = true;
            LoadSave();
            var world = new WheatWorldBuilder(this, save.fieldLevel);
            world.Build();
            CreateAtmosphere();
            wheat = world.Wheat;
            if (wheat != null) wheat.Configure(wheat.Bands, StarterFieldSize * (1L + save.fieldLevel), save.wheatRemaining);
            CreatePlayer();
            CreateInterface();
            RefreshHud();
        }

        private void Update()
        {
            if (messageTimer > 0f)
            {
                messageTimer -= Time.deltaTime;
                if (messageTimer <= 0f && !workshopOpen)
                {
                    currentMessage = "Идите к полю, наведите прицел на пшеницу и нажмите E.";
                    if (promptText != null) promptText.text = currentMessage;
                }
            }
            if (Input.GetKeyDown(KeyCode.F5)) SaveGame();
        }

        private void CreateAtmosphere()
        {
            var volumeObject = new GameObject("Warm daylight color grade");
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = volume.profile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);
            var color = volume.profile.Add<ColorAdjustments>();
            color.postExposure.Override(.05f);
            color.contrast.Override(7f);
            color.saturation.Override(5f);
            var bloom = volume.profile.Add<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(.12f);
            bloom.scatter.Override(.35f);
            var vignette = volume.profile.Add<Vignette>();
            vignette.intensity.Override(.08f);
            vignette.smoothness.Override(.5f);
            QualitySettings.antiAliasing = 4;
        }

        private void CreatePlayer()
        {
            var go = new GameObject("Player — wheat farm first person");
            go.transform.position = new Vector3(0f, 0f, -7.5f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            var controller = go.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = .34f;
            controller.center = new Vector3(0f, .9f, 0f);
            controller.slopeLimit = 48f;
            controller.stepOffset = .32f;
            var cameraObject = new GameObject("First-person camera");
            cameraObject.transform.SetParent(go.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 72f;
            camera.nearClipPlane = .06f;
            camera.farClipPlane = 220f;
            camera.allowHDR = true;
            camera.allowMSAA = true;
            cameraObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            player = go.AddComponent<FirstPersonController>();
            player.Initialize(this, camera);
            cameraObject.AddComponent<AudioListener>();
        }

        private void CreateInterface()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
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
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;

            var header = Panel(canvas.transform, "Farm status", new Vector2(24, -24), new Vector2(550, 142), new Color(.06f, .075f, .055f, .88f), TextAnchor.UpperLeft);
            Label(header.transform, "Game title", "ЗОЛОТОЕ ПОЛЕ  /  СБОР И ПЕРЕРАБОТКА", 19, new Vector2(18, -12), new Vector2(510, 32), new Color(1f, .85f, .48f), FontStyle.Bold, TextAnchor.MiddleLeft);
            hudText = Label(header.transform, "Harvest statistics", "", 16, new Vector2(18, -48), new Vector2(510, 84), Color.white, FontStyle.Normal, TextAnchor.UpperLeft);
            var controls = Label(canvas.transform, "Controls", "WASD — движение     Shift — бег     E — действие     U — техника и улучшения     F5 — сохранить", 15, new Vector2(28, -164), new Vector2(1080, 32), Color.white, FontStyle.Normal, TextAnchor.MiddleLeft);
            var objective = Panel(canvas.transform, "Objective", new Vector2(-24, -24), new Vector2(430, 104), new Color(.06f, .075f, .055f, .88f), TextAnchor.UpperRight);
            contractText = Label(objective.transform, "Current grain contract", "", 16, new Vector2(12, -12), new Vector2(396, 30), new Color(1f, .85f, .48f), FontStyle.Bold, TextAnchor.MiddleRight);
            Label(objective.transform, "Process objective", "Срезать → отвезти → обмолотить → очистить → продать", 14, new Vector2(12, -47), new Vector2(396, 48), Color.white, FontStyle.Normal, TextAnchor.MiddleRight);
            var promptPanel = Panel(canvas.transform, "Action prompt", new Vector2(0, -42), new Vector2(800, 58), new Color(.06f, .075f, .055f, .82f), TextAnchor.MiddleCenter);
            promptText = Label(promptPanel.transform, "Action text", currentMessage, 16, new Vector2(16, -5), new Vector2(768, 48), Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            var reticle = new GameObject("Warm wheat reticle", typeof(RectTransform), typeof(Image));
            reticle.transform.SetParent(canvas.transform, false);
            var reticleRect = reticle.GetComponent<RectTransform>();
            reticleRect.anchorMin = reticleRect.anchorMax = new Vector2(.5f, .5f);
            reticleRect.sizeDelta = new Vector2(5f, 5f);
            reticle.GetComponent<Image>().color = new Color(1f, .92f, .72f, .9f);
            reticle.GetComponent<Image>().raycastTarget = false;
            Button(canvas.transform, "Workshop button", "ХОЗЯЙСТВО И ТЕХНИКА  [U]", new Vector2(-720, -470), new Vector2(340, 50), ToggleWorkshop);
            CreateWorkshop(canvas.transform);
        }

        private void CreateWorkshop(Transform parent)
        {
            workshopPanel = Panel(parent, "Workshop panel", Vector2.zero, new Vector2(760, 670), new Color(.045f, .055f, .042f, .98f), TextAnchor.UpperCenter);
            var rect = workshopPanel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(760f, 700f);
            Label(workshopPanel.transform, "Workshop heading", "РАЗВИТИЕ ХОЗЯЙСТВА", 26, new Vector2(18, -18), new Vector2(720, 44), new Color(1f, .85f, .48f), FontStyle.Bold, TextAnchor.MiddleCenter);
            moneyText = Label(workshopPanel.transform, "Workshop balance", "", 18, new Vector2(18, -65), new Vector2(720, 34), Color.white, FontStyle.Normal, TextAnchor.MiddleCenter);
            for (int i = 0; i < UpgradeIds.Length; i++)
            {
                int index = i;
                var button = Button(workshopPanel.transform, "Upgrade " + UpgradeIds[index], "", new Vector2(0f, 168f - index * 76f), new Vector2(700f, 64f), () => BuyUpgrade(index));
                var label = Label(button.transform, "Upgrade details", "", 16, new Vector2(12f, -4f), new Vector2(676f, 56f), Color.white, FontStyle.Normal, TextAnchor.MiddleLeft);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, .5f);
                label.rectTransform.pivot = new Vector2(.5f, .5f);
                label.rectTransform.anchoredPosition = Vector2.zero;
                upgradeRows.Add(label);
            }
            Button(workshopPanel.transform, "Close workshop", "ЗАКРЫТЬ  [U / Esc]", new Vector2(0, -292), new Vector2(520, 52), ToggleWorkshop);
            workshopPanel.SetActive(false);
        }

        public void Interact(Camera camera)
        {
            if (camera == null || player == null) return;
            if (!Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 6f, ~0, QueryTriggerInteraction.Collide))
            {
                SetMessage("Наведите прицел на колосья или рабочую станцию.");
                return;
            }
            var patch = hit.collider.GetComponentInParent<WheatPatch>();
            if (patch != null)
            {
                HarvestField(patch);
                return;
            }
            var station = hit.collider.GetComponentInParent<FarmStation>();
            if (station != null)
            {
                UseStation(station.Kind);
                return;
            }
            var vehicle = hit.collider.GetComponentInParent<FarmVehicle>();
            if (vehicle != null)
            {
                if (save.tractorLevel <= 0) SetMessage("Сначала купите тракторную жатку в меню хозяйства.");
                else vehicle.Enter(player);
                return;
            }
            SetMessage("Наведитесь на поле, приёмный бункер или оборудование.");
        }

        private void HarvestField(WheatPatch patch)
        {
            long carryCapacity = 12L * Pow(4, save.cartLevel);
            long available = carryCapacity - save.headsInSack;
            if (available <= 0)
            {
                SetMessage("Мешок полон. Отнесите колосья к приёмному бункеру у базы.");
                return;
            }
            long baseYield = save.toolLevel == 0 ? 1 : 4L * Pow(3, save.toolLevel - 1);
            long harvested = patch.Harvest(Math.Min(available, baseYield));
            if (harvested <= 0)
            {
                SetMessage("Этот участок убран. Откройте новое поле в мастерской.");
                return;
            }
            save.wheatRemaining = patch.Remaining;
            save.headsInSack += harvested;
            save.harvestedHeads += harvested;
            SetMessage($"Срезано {harvested:N0} колосьев. В мешке {save.headsInSack:N0}/{carryCapacity:N0}.");
            RefreshHud();
            SaveGame();
        }

        public void HarvestFromVehicle(WheatPatch patch, long requested)
        {
            if (patch == null || save.tractorLevel <= 0) return;
            long capacity = 250000L * save.tractorLevel;
            long available = capacity - save.headsInSack;
            if (available <= 0) return;
            long harvested = patch.Harvest(Math.Min(available, requested));
            if (harvested <= 0) return;
            save.wheatRemaining = patch.Remaining;
            save.headsInSack += harvested;
            save.harvestedHeads += harvested;
            currentMessage = $"Жатка убрала {harvested:N0}. Бункер комбайна: {save.headsInSack:N0}/{capacity:N0}. Подъедьте к приёмке.";
            if (promptText != null) promptText.text = currentMessage;
            RefreshHud();
            SaveGame();
        }

        private void UseStation(FarmStationKind kind)
        {
            switch (kind)
            {
                case FarmStationKind.Intake:
                    if (save.headsInSack <= 0) { SetMessage("Мешок пуст. Сначала соберите пшеницу."); return; }
                    save.unthreshedHeads += save.headsInSack;
                    SetMessage($"Сдано в приёмный бункер: {save.headsInSack:N0} колосьев.");
                    save.headsInSack = 0;
                    break;
                case FarmStationKind.Thresher:
                {
                    if (save.unthreshedHeads <= 0) { SetMessage("В бункере нет колосьев для обмолота."); return; }
                    long rate = save.thresherLevel == 0 ? 1 : 50L * Pow(5, save.thresherLevel - 1);
                    long amount = Math.Min(save.unthreshedHeads, rate);
                    save.unthreshedHeads -= amount;
                    save.dirtyGrain += amount;
                    SetMessage($"Обмолочено {amount:N0}. Зерно ждёт очистки.");
                    break;
                }
                case FarmStationKind.Cleaner:
                {
                    if (save.dirtyGrain <= 0) { SetMessage("Сначала обмолотите колосья на молотилке."); return; }
                    long rate = save.cleanerLevel == 0 ? 1 : 100L * Pow(6, save.cleanerLevel - 1);
                    long amount = Math.Min(save.dirtyGrain, rate);
                    save.dirtyGrain -= amount;
                    save.grainQuality = Math.Min(99, 72 + save.cleanerLevel * 6);
                    long cleaned = Math.Max(1L, amount * save.grainQuality / 100L);
                    long chaff = amount - cleaned;
                    save.cleanGrain += cleaned;
                    SetMessage($"Отсортировано {cleaned:N0} зерна, отделено {chaff:N0} шелухи. Класс партии: {save.grainQuality}%.");
                    break;
                }
                case FarmStationKind.Market:
                {
                    if (save.cleanGrain <= 0) { SetMessage("Покупатель принимает только очищенное зерно."); return; }
                    long quantity = save.cleanGrain;
                    long payment = quantity * (1 + save.grainQuality / 25);
                    save.cleanGrain = 0;
                    AddCoins(payment);
                    save.deliveries++;
                    long contractBonus = AdvanceContract(quantity);
                    SetMessage(contractBonus > 0
                        ? $"Продано {quantity:N0} зерна. Поставка по контракту! Выручка {payment:N0} + бонус {contractBonus:N0}."
                        : $"Продано {quantity:N0} зерна, качество {save.grainQuality}%. Выручка: {payment:N0} монет.");
                    break;
                }
            }
            RefreshHud();
            SaveGame();
        }

        private long AdvanceContract(long quantity)
        {
            if (save.contractIndex >= ContractTargets.Length) return 0;
            if (save.grainQuality < ContractGrades[save.contractIndex]) return 0;
            save.contractProgress += quantity;
            long bonus = 0;
            while (save.contractIndex < ContractTargets.Length && save.contractProgress >= ContractTargets[save.contractIndex])
            {
                save.contractProgress -= ContractTargets[save.contractIndex];
                bonus += ContractBonuses[save.contractIndex];
                save.contractIndex++;
            }
            if (save.contractIndex >= ContractTargets.Length) save.contractProgress = 0;
            AddCoins(bonus);
            return bonus;
        }

        private void AddCoins(long amount)
        {
            const long cap = long.MaxValue / 2;
            if (amount <= 0) return;
            save.coins = save.coins >= cap - amount ? cap : save.coins + amount;
        }

        private void BuyUpgrade(int index)
        {
            int level = GetUpgradeLevel(index);
            int maxLevel = index == 5 ? 100 : 50;
            if (level >= maxLevel) { SetMessage("Для этого улучшения достигнут максимальный уровень."); return; }
            long cost = GetUpgradeCost(index, level);
            if (save.coins < cost)
            {
                SetMessage($"Не хватает средств: нужно {cost:N0}, есть {save.coins:N0}.");
                return;
            }
            save.coins -= cost;
            switch (index)
            {
                case 0: save.toolLevel++; break;
                case 1: save.cartLevel++; break;
                case 2: save.thresherLevel++; break;
                case 3: save.cleanerLevel++; break;
                case 4:
                    save.tractorLevel++;
                    if (combineMachine != null) combineMachine.SetActive(true);
                    break;
                case 5:
                    save.fieldLevel++;
                    save.wheatRemaining += StarterFieldSize;
                    if (wheat != null) wheat.AddUnits(StarterFieldSize);
                    break;
            }
            SetMessage($"Установлено: {UpgradeNames[index]}. Улучшение действует сразу.");
            RefreshHud();
            SaveGame();
        }

        private int GetUpgradeLevel(int index) => index switch
        {
            0 => save.toolLevel, 1 => save.cartLevel, 2 => save.thresherLevel,
            3 => save.cleanerLevel, 4 => save.tractorLevel, 5 => save.fieldLevel,
            _ => 0
        };

        private long GetUpgradeCost(int index, int level)
        {
            long start = index switch { 0 => 12, 1 => 40, 2 => 60, 3 => 100, 4 => 1500, _ => 500 };
            int growth = index switch { 0 => 4, 1 => 5, 2 => 6, 3 => 7, 4 => 12, _ => 10 };
            return start * Pow(growth, level);
        }

        private void RefreshHud()
        {
            if (hudText != null)
            {
                hudText.text = $"Монеты: {save.coins:N0}\n" +
                               $"Поле: {save.wheatRemaining:N0} колосьев осталось  ·  собрано {save.harvestedHeads:N0}\n" +
                               $"Мешок: {save.headsInSack:N0}  ·  бункер: {save.unthreshedHeads:N0}\n" +
                               $"Сырое зерно: {save.dirtyGrain:N0}  ·  чистое: {save.cleanGrain:N0} ({save.grainQuality}%)";
            }
            if (moneyText != null) moneyText.text = $"Баланс хозяйства: {save.coins:N0} монет";
            if (contractText != null)
            {
                if (save.contractIndex >= ContractTargets.Length)
                    contractText.text = "ЭКСПОРТНЫЕ ЗАКАЗЫ  ·  СВОБОДНЫЙ РЫНОК";
                else
                    contractText.text = $"КОНТРАКТ: {ContractNames[save.contractIndex]}  ·  {save.contractProgress:N0}/{ContractTargets[save.contractIndex]:N0}  ·  класс от {ContractGrades[save.contractIndex]}%";
            }
            for (int i = 0; i < upgradeRows.Count; i++)
            {
                int level = GetUpgradeLevel(i);
                upgradeRows[i].text = $"{UpgradeNames[i]}  ·  ур. {level}  ·  {UpgradeDetails[i]}  ·  {GetUpgradeCost(i, level):N0} монет";
            }
        }

        private void SetMessage(string text)
        {
            currentMessage = text;
            messageTimer = 5f;
            if (promptText != null) promptText.text = text;
        }

        public void ToggleWorkshop()
        {
            if (workshopPanel == null) return;
            workshopOpen = !workshopOpen;
            workshopPanel.SetActive(workshopOpen);
            Cursor.lockState = workshopOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = workshopOpen;
            if (workshopOpen) RefreshHud();
        }

        public void RegisterCombine(GameObject machine) => combineMachine = machine;

        private void SaveGame()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }

        private void LoadSave()
        {
            string json = PlayerPrefs.GetString(SaveKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var loaded = JsonUtility.FromJson<FarmSave>(json);
                if (loaded != null) save = loaded;
                save.contractIndex = Mathf.Clamp(save.contractIndex, 0, ContractTargets.Length);
                save.fieldLevel = Mathf.Clamp(save.fieldLevel, 0, 100);
                save.toolLevel = Mathf.Clamp(save.toolLevel, 0, 50);
                save.cartLevel = Mathf.Clamp(save.cartLevel, 0, 50);
                save.thresherLevel = Mathf.Clamp(save.thresherLevel, 0, 50);
                save.cleanerLevel = Mathf.Clamp(save.cleanerLevel, 0, 50);
                save.tractorLevel = Mathf.Clamp(save.tractorLevel, 0, 50);
                save.wheatRemaining = Math.Max(0L, save.wheatRemaining);
                if (save.wheatRemaining <= 0 && save.harvestedHeads == 0) save.wheatRemaining = StarterFieldSize;
                if (save.grainQuality <= 0) save.grainQuality = 65;
            }
            catch { save = new FarmSave(); }
        }

        private static long Pow(int value, int exponent)
        {
            long result = 1;
            for (int i = 0; i < exponent; i++) result = Math.Min(result * value, 1_000_000_000_000L);
            return result;
        }

        private static GameObject Panel(Transform parent, string name, Vector2 position, Vector2 size, Color color, TextAnchor anchor)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = anchor == TextAnchor.UpperRight ? new Vector2(1f, 1f) : anchor == TextAnchor.UpperLeft ? new Vector2(0f, 1f) : new Vector2(.5f, .5f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = anchor == TextAnchor.UpperRight ? new Vector2(1f, 1f) : anchor == TextAnchor.UpperLeft ? new Vector2(0f, 1f) : new Vector2(.5f, .5f);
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
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            var text = go.GetComponent<Text>();
            text.text = value;
            var uiFont = Resources.Load<Font>("Fonts/FiraSans-Medium");
            text.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
            image.color = new Color(.18f, .24f, .16f, .98f);
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => action?.Invoke());
            if (!string.IsNullOrEmpty(title))
            {
                var label = Label(go.transform, "Button label", title, 15, Vector2.zero, size - new Vector2(18, 10), Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, .5f);
                label.rectTransform.pivot = new Vector2(.5f, .5f);
                label.rectTransform.anchoredPosition = Vector2.zero;
            }
            return go;
        }
    }
}
