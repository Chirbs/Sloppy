using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OrchardShift
{
    /// <summary>All runtime UI: HUD, shop, title screen, pause menu, victory screen.</summary>
    public sealed class FarmUi
    {
        private static readonly Color Gold = new Color(1f, .85f, .48f);
        private static readonly Color PanelBg = new Color(.045f, .055f, .042f, .97f);
        private static readonly Color DimBg = new Color(.03f, .038f, .03f, .96f);
        private static readonly Color ButtonBg = new Color(.18f, .24f, .16f, .98f);
        private static readonly Color ButtonDisabled = new Color(.16f, .17f, .15f, .9f);

        private readonly FarmGame game;
        private readonly Text hudText;
        private readonly Text promptText;
        private readonly Text contractText;
        private readonly Text workshopBalance;
        private readonly Text titleStats;
        private readonly Text pauseStats;
        private readonly Text victoryStats;
        private readonly Text volumeText;
        private readonly Text sensitivityText;
        private readonly Text primaryTitle;
        private readonly GameObject workshopPanel;
        private readonly GameObject titlePanel;
        private readonly GameObject pausePanel;
        private readonly GameObject victoryPanel;
        private readonly GameObject newGameButton;
        private readonly Image reticleImage;
        private readonly List<Text> shopRows = new List<Text>(6);
        private readonly List<GameObject> shopButtons = new List<GameObject>(6);
        private readonly Text sowText;
        private readonly GameObject sowButton;
        private readonly Text wheatBarText;
        private readonly Image wheatBarFill;
        private readonly Text atmosphereText;
        private readonly GameObject arOverlay;
        private readonly Text arStatusText;

        public FarmUi(Transform parent, FarmGame owner)
        {
            game = owner;

            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var eventObject = new GameObject("EventSystem");
                eventObject.AddComponent<EventSystem>();
                eventObject.AddComponent<StandaloneInputModule>();
            }

            var canvasObject = new GameObject("Farm HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;
            var root = canvasObject.transform;

            // ---- HUD ----
            var header = Panel(root, "Farm status", new Vector2(24, -24), new Vector2(560, 168), new Color(.06f, .075f, .055f, .88f), TextAnchor.UpperLeft);
            Label(header.transform, "Game title", "ЗОЛОТОЕ ПОЛЕ  ·  СБОР И ПЕРЕРАБОТКА", 19, new Vector2(18, -12), new Vector2(520, 30), Gold, FontStyle.Bold, TextAnchor.UpperLeft);
            hudText = Label(header.transform, "Harvest statistics", "", 16, new Vector2(18, -48), new Vector2(524, 110), Color.white, FontStyle.Normal, TextAnchor.UpperLeft);
            Label(root, "Controls", "WASD — движение    Shift — бег    E — действие    U — магазин    T — свет    B — погода    N — время    O — скорость    ,/. — час    V — камера    H — агротех    Esc — пауза    F5 — сохранить", 14, new Vector2(28, -216), new Vector2(1500, 30), new Color(1f, 1f, 1f, .85f), FontStyle.Normal, TextAnchor.MiddleLeft);

            var objective = Panel(root, "Objective", new Vector2(-24, -24), new Vector2(440, 118), new Color(.06f, .075f, .055f, .88f), TextAnchor.UpperRight);
            contractText = Label(objective.transform, "Current grain contract", "", 16, new Vector2(-12, -14), new Vector2(410, 34), Gold, FontStyle.Bold, TextAnchor.UpperRight);
            Label(objective.transform, "Process objective", "Срезать → зерновоз → обработка → продажа", 14, new Vector2(-12, -54), new Vector2(410, 50), Color.white, FontStyle.Normal, TextAnchor.UpperRight);

            var promptPanel = Panel(root, "Action prompt", new Vector2(0, -60), new Vector2(860, 56), new Color(.06f, .075f, .055f, .84f), TextAnchor.MiddleCenter);
            promptText = Label(promptPanel.transform, "Action text", "", 16, new Vector2(0, -4), new Vector2(820, 46), Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);

            var reticle = new GameObject("Warm wheat reticle", typeof(RectTransform), typeof(Image));
            reticle.transform.SetParent(root, false);
            var reticleRect = reticle.GetComponent<RectTransform>();
            reticleRect.anchorMin = reticleRect.anchorMax = new Vector2(.5f, .5f);
            reticleRect.sizeDelta = new Vector2(6f, 6f);
            reticleImage = reticle.GetComponent<Image>();
            reticleImage.color = new Color(1f, .92f, .72f, .9f);
            reticleImage.raycastTarget = false;

            // Signature bottom wheat bar from the reference panels:
            // WHEAT: harvested / total (percent) · left · goal.
            var wheatBar = Panel(root, "Wheat progress", new Vector2(0, 34), new Vector2(760, 46), new Color(.05f, .06f, .045f, .82f), TextAnchor.LowerCenter);
            var barBackground = new GameObject("Wheat bar track", typeof(RectTransform), typeof(Image));
            barBackground.transform.SetParent(wheatBar.transform, false);
            var trackRect = barBackground.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(0f, 0f);
            trackRect.anchorMax = new Vector2(1f, 0f);
            trackRect.pivot = new Vector2(.5f, 0f);
            trackRect.anchoredPosition = new Vector2(0f, 4f);
            trackRect.sizeDelta = new Vector2(-16f, 7f);
            barBackground.GetComponent<Image>().color = new Color(.22f, .20f, .14f, .9f);
            barBackground.GetComponent<Image>().raycastTarget = false;
            var barFillObject = new GameObject("Wheat bar fill", typeof(RectTransform), typeof(Image));
            barFillObject.transform.SetParent(wheatBar.transform, false);
            var fillRect = barFillObject.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 0f);
            fillRect.pivot = new Vector2(0f, 0f);
            fillRect.anchoredPosition = new Vector2(8f, 4f);
            fillRect.sizeDelta = new Vector2(-16f, 7f);
            wheatBarFill = barFillObject.GetComponent<Image>();
            wheatBarFill.type = Image.Type.Filled;
            wheatBarFill.fillMethod = Image.FillMethod.Horizontal;
            wheatBarFill.fillOrigin = 0;
            wheatBarFill.fillAmount = 0f;
            wheatBarFill.color = new Color(.96f, .76f, .30f, .95f);
            wheatBarFill.raycastTarget = false;
            wheatBarText = Label(wheatBar.transform, "Wheat progress text", "", 15, new Vector2(0, 6), new Vector2(730, 26), Gold, FontStyle.Bold, TextAnchor.MiddleCenter);

            atmosphereText = Label(root, "Atmosphere label", "", 13, new Vector2(-28, -150), new Vector2(680, 48), new Color(1f, 1f, 1f, .8f), FontStyle.Normal, TextAnchor.UpperRight);

            // Agrotech overlay (panel 04): green brackets, radar readout and a
            // target-lock line. Hidden until [H] is pressed.
            arOverlay = new GameObject("Agrotech overlay", typeof(RectTransform));
            arOverlay.transform.SetParent(root, false);
            var arRect = arOverlay.GetComponent<RectTransform>();
            arRect.anchorMin = new Vector2(0f, 0f);
            arRect.anchorMax = new Vector2(1f, 1f);
            arRect.pivot = new Vector2(.5f, .5f);
            arRect.anchoredPosition = Vector2.zero;
            arRect.sizeDelta = Vector2.zero;
            var arGreen = new Color(.35f, 1f, .55f, .9f);
            Label(arOverlay.transform, "AR header", "AGROTECH // FIELD SCAN", 16, new Vector2(28, -28), new Vector2(520, 28), arGreen, FontStyle.Bold, TextAnchor.UpperLeft);
            arStatusText = Label(arOverlay.transform, "AR status", "TARGET LOCK: —", 15, new Vector2(28, -58), new Vector2(520, 28), arGreen, FontStyle.Normal, TextAnchor.UpperLeft);
            Label(arOverlay.transform, "AR radar", "◎  RADAR  ·  WHEAT DENSITY  ·  MOISTURE", 14, new Vector2(-28, -28), new Vector2(520, 28), arGreen, FontStyle.Normal, TextAnchor.UpperRight);
            Label(arOverlay.transform, "AR footer", "SCAN GRID ACTIVE  ·  HEADER 6.2 M  ·  BUNKER SYNC", 13, new Vector2(0, 92), new Vector2(760, 26), arGreen, FontStyle.Normal, TextAnchor.MiddleCenter);
            foreach (Vector2 corner in new[] { new Vector2(110f, -70f), new Vector2(-110f, -70f), new Vector2(110f, 70f), new Vector2(-110f, 70f) })
            {
                float inwardX = corner.x > 0f ? -17f : 17f;
                float inwardY = corner.y > 0f ? -17f : 17f;
                var horizontal = new GameObject("AR bracket horizontal", typeof(RectTransform), typeof(Image));
                horizontal.transform.SetParent(arOverlay.transform, false);
                var horizontalRect = horizontal.GetComponent<RectTransform>();
                horizontalRect.anchorMin = horizontalRect.anchorMax = new Vector2(.5f, .5f);
                horizontalRect.pivot = new Vector2(.5f, .5f);
                horizontalRect.anchoredPosition = corner + new Vector2(inwardX, 0f);
                horizontalRect.sizeDelta = new Vector2(38f, 4f);
                horizontal.GetComponent<Image>().color = new Color(.35f, 1f, .55f, .65f);
                horizontal.GetComponent<Image>().raycastTarget = false;
                var vertical = new GameObject("AR bracket vertical", typeof(RectTransform), typeof(Image));
                vertical.transform.SetParent(arOverlay.transform, false);
                var verticalRect = vertical.GetComponent<RectTransform>();
                verticalRect.anchorMin = verticalRect.anchorMax = new Vector2(.5f, .5f);
                verticalRect.pivot = new Vector2(.5f, .5f);
                verticalRect.anchoredPosition = corner + new Vector2(0f, inwardY);
                verticalRect.sizeDelta = new Vector2(4f, 38f);
                vertical.GetComponent<Image>().color = new Color(.35f, 1f, .55f, .65f);
                vertical.GetComponent<Image>().raycastTarget = false;
            }
            arOverlay.SetActive(false);

            Button(root, "Workshop button", "МАГАЗИН ХОЗЯЙСТВА  [U]", new Vector2(-740, -478), new Vector2(340, 50), game.ToggleWorkshop);

            // ---- Workshop ----
            workshopPanel = Panel(root, "Workshop panel", Vector2.zero, new Vector2(780, 760), PanelBg, TextAnchor.MiddleCenter);
            var wRect = workshopPanel.GetComponent<RectTransform>();
            wRect.anchorMin = wRect.anchorMax = new Vector2(.5f, .5f);
            wRect.pivot = new Vector2(.5f, .5f);
            wRect.sizeDelta = new Vector2(780f, 780f);
            Label(workshopPanel.transform, "Workshop heading", "МАГАЗИН ХОЗЯЙСТВА", 26, new Vector2(0, 330), new Vector2(720, 44), Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            workshopBalance = Label(workshopPanel.transform, "Workshop balance", "", 19, new Vector2(0, 288), new Vector2(720, 34), Color.white, FontStyle.Normal, TextAnchor.MiddleCenter);
            for (int i = 0; i < 6; i++)
            {
                int index = i;
                var button = Button(workshopPanel.transform, "Upgrade " + index, "", new Vector2(0f, 226f - index * 74f), new Vector2(720f, 64f), () => game.BuyUpgrade(index));
                shopButtons.Add(button);
                var label = Label(button.transform, "Upgrade details", "", 16, Vector2.zero, new Vector2(696f, 56f), Color.white, FontStyle.Normal, TextAnchor.MiddleLeft);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, .5f);
                label.rectTransform.pivot = new Vector2(.5f, .5f);
                label.rectTransform.anchoredPosition = Vector2.zero;
                shopRows.Add(label);
            }
            sowButton = Button(workshopPanel.transform, "Sow button", "", new Vector2(0f, -238f), new Vector2(720f, 60f), game.SowField);
            sowText = sowButton.GetComponentInChildren<Text>();
            Button(workshopPanel.transform, "Close workshop", "ЗАКРЫТЬ  [U / Esc]", new Vector2(0, -320), new Vector2(520, 52), game.ToggleWorkshop);
            workshopPanel.SetActive(false);

            // ---- Title screen ----
            titlePanel = Panel(root, "Title screen", Vector2.zero, new Vector2(1920, 1080), DimBg, TextAnchor.MiddleCenter);
            var tRect = titlePanel.GetComponent<RectTransform>();
            // Stretch to the screen instead of a fixed 1920x1080 box that
            // overflowed on any other aspect ratio.
            tRect.anchorMin = new Vector2(0f, 0f);
            tRect.anchorMax = new Vector2(1f, 1f);
            tRect.pivot = new Vector2(.5f, .5f);
            tRect.anchoredPosition = Vector2.zero;
            tRect.sizeDelta = Vector2.zero;
            Label(titlePanel.transform, "Big title", "ЗОЛОТОЕ ПОЛЕ", 72, new Vector2(0, 300), new Vector2(1400, 100), Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            Label(titlePanel.transform, "Subtitle", "Симулятор фермы, зернопереработки и экспорта", 24, new Vector2(0, 218), new Vector2(1400, 44), Color.white, FontStyle.Normal, TextAnchor.MiddleCenter);
            titleStats = Label(titlePanel.transform, "Save stats", "", 18, new Vector2(0, 150), new Vector2(1400, 40), new Color(1f, 1f, 1f, .8f), FontStyle.Normal, TextAnchor.MiddleCenter);
            primaryTitle = MakeTitleButton(titlePanel.transform, "Primary", "ПРОДОЛЖИТЬ", new Vector2(0, 60), game.StartOrContinue).GetComponentInChildren<Text>();
            newGameButton = MakeTitleButton(titlePanel.transform, "New game", "НОВАЯ ИГРА  (сброс прогресса)", new Vector2(0, -20), game.StartNewGame);
            MakeTitleButton(titlePanel.transform, "Quit", "ВЫХОД", new Vector2(0, -100), game.QuitGame);
            Label(titlePanel.transform, "Title controls", "WASD — движение · E — действие · U — магазин · T — свет · B — погода · N — время · O — скорость · ,/. — час · V — камера · H — агротех · Esc — пауза · F5 — сохранить", 16, new Vector2(0, -460), new Vector2(1700, 40), new Color(1f, 1f, 1f, .7f), FontStyle.Normal, TextAnchor.MiddleCenter);

            // ---- Pause menu ----
            pausePanel = Panel(root, "Pause menu", Vector2.zero, new Vector2(560, 560), PanelBg, TextAnchor.MiddleCenter);
            var pRect = pausePanel.GetComponent<RectTransform>();
            pRect.anchorMin = pRect.anchorMax = new Vector2(.5f, .5f);
            pRect.pivot = new Vector2(.5f, .5f);
            pRect.sizeDelta = new Vector2(560f, 580f);
            Label(pausePanel.transform, "Pause heading", "ПАУЗА", 32, new Vector2(0, 232), new Vector2(500, 50), Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            pauseStats = Label(pausePanel.transform, "Pause stats", "", 16, new Vector2(0, 158), new Vector2(500, 74), Color.white, FontStyle.Normal, TextAnchor.MiddleCenter);
            volumeText = Label(pausePanel.transform, "Volume setting", "", 18, new Vector2(0, 96), new Vector2(500, 34), Color.white, FontStyle.Normal, TextAnchor.MiddleCenter);
            Button(pausePanel.transform, "Volume minus", "−", new Vector2(-160, 96), new Vector2(54, 44), () => game.AdjustVolume(-.1f));
            Button(pausePanel.transform, "Volume plus", "+", new Vector2(160, 96), new Vector2(54, 44), () => game.AdjustVolume(.1f));
            sensitivityText = Label(pausePanel.transform, "Sensitivity setting", "", 18, new Vector2(0, 36), new Vector2(500, 34), Color.white, FontStyle.Normal, TextAnchor.MiddleCenter);
            Button(pausePanel.transform, "Sensitivity minus", "−", new Vector2(-160, 36), new Vector2(54, 44), () => game.AdjustSensitivity(-.2f));
            Button(pausePanel.transform, "Sensitivity plus", "+", new Vector2(160, 36), new Vector2(54, 44), () => game.AdjustSensitivity(.2f));
            Button(pausePanel.transform, "Resume", "ПРОДОЛЖИТЬ ИГРУ", new Vector2(0, -44), new Vector2(440, 54), game.TogglePause);
            Button(pausePanel.transform, "Save", "СОХРАНИТЬ", new Vector2(0, -114), new Vector2(440, 54), () => { game.SaveGame(); game.SetMessage("Игра сохранена."); });
            Button(pausePanel.transform, "Quit", "СОХРАНИТЬ И ВЫЙТИ", new Vector2(0, -184), new Vector2(440, 54), game.QuitGame);
            pausePanel.SetActive(false);

            // ---- Victory screen ----
            victoryPanel = Panel(root, "Victory screen", Vector2.zero, new Vector2(760, 540), PanelBg, TextAnchor.MiddleCenter);
            var vRect = victoryPanel.GetComponent<RectTransform>();
            vRect.anchorMin = vRect.anchorMax = new Vector2(.5f, .5f);
            vRect.pivot = new Vector2(.5f, .5f);
            vRect.sizeDelta = new Vector2(760f, 560f);
            Label(victoryPanel.transform, "Victory heading", "ЭКСПОРТ ПОКОРЁН!", 40, new Vector2(0, 200), new Vector2(700, 64), Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            Label(victoryPanel.transform, "Victory text", "Хозяйство стало крупнейшим поставщиком зерна.\nОсновная линия контрактов завершена.", 19, new Vector2(0, 124), new Vector2(680, 76), Color.white, FontStyle.Normal, TextAnchor.MiddleCenter);
            victoryStats = Label(victoryPanel.transform, "Victory stats", "", 17, new Vector2(0, 24), new Vector2(680, 110), new Color(1f, .95f, .8f), FontStyle.Normal, TextAnchor.MiddleCenter);
            Button(victoryPanel.transform, "Sandbox", "ПРОДОЛЖИТЬ — РЕЖИМ ПЕСОЧНИЦЫ", new Vector2(0, -84), new Vector2(560, 56), game.ContinueAfterVictory);
            Button(victoryPanel.transform, "Save and quit", "СОХРАНИТЬ И ВЫЙТИ", new Vector2(0, -158), new Vector2(560, 56), game.QuitGame);
            victoryPanel.SetActive(false);

            Refresh();
        }

        // ---------------- Public API ----------------

        /// <summary>Tints the aim dot so the player can read what is under the crosshair.</summary>
        public void SetReticleColor(Color color)
        {
            if (reticleImage != null) reticleImage.color = color;
        }

        public void SetPrompt(string text)
        {
            if (promptText != null) promptText.text = text ?? string.Empty;
        }

        public void SetAtmosphereLabel(string text)
        {
            if (atmosphereText != null) atmosphereText.text = text ?? string.Empty;
        }

        public void SetArVisible(bool visible)
        {
            if (arOverlay != null) arOverlay.SetActive(visible);
        }

        public void SetArStatus(string text)
        {
            if (arStatusText != null) arStatusText.text = text ?? string.Empty;
        }

        public void HideTitle() => titlePanel.SetActive(false);

        public void HideVictory() => victoryPanel.SetActive(false);

        public void ShowTitle(bool hasSave)
        {
            titlePanel.SetActive(true);
            primaryTitle.text = hasSave ? "ПРОДОЛЖИТЬ ИГРУ" : "НАЧАТЬ ИГРУ";
            newGameButton.SetActive(hasSave);
            Refresh();
        }

        public void SetWorkshopVisible(bool visible)
        {
            workshopPanel.SetActive(visible);
            if (visible) Refresh();
        }

        public void SetPauseVisible(bool visible)
        {
            pausePanel.SetActive(visible);
            if (visible) RefreshSettings();
        }

        public void ShowVictory()
        {
            Refresh();
            victoryPanel.SetActive(true);
        }

        public void RefreshSettings()
        {
            if (volumeText != null) volumeText.text = $"Громкость: {Mathf.RoundToInt(game.Volume * 100f)}%";
            if (sensitivityText != null) sensitivityText.text = $"Чувствительность мыши: {game.Sensitivity:0.0}";
        }

        public void Refresh()
        {
            var save = game.Save;
            if (hudText != null)
            {
                string carryLine = game.PlayerInVehicle
                    ? $"Бункер комбайна: {save.headsInSack:N0}/{game.CombineBunkerNow:N0}"
                    : $"Мешок: {save.headsInSack:N0}/{game.CartCapacityNow:N0}";
                hudText.text =
                    $"Монеты: {save.coins:N0} ₽   ·   время: {FormatTime(save.playSeconds)}\n" +
                    $"Поле: {game.WheatRemaining:N0} колосьев   ·   собрано всего: {save.harvestedHeads:N0}\n" +
                    $"{carryLine}   ·   в зерновозе: {save.unthreshedHeads:N0}\n" +
                    $"Сырое: {save.dirtyGrain:N0}   ·   чистое: {save.cleanGrain:N0} (класс {save.grainQuality}%)   ·   молотилка {game.ThreshPerSecond:N0}/с · очистка {game.CleanPerSecond:N0}/с";
            }
            if (contractText != null)
            {
                if (save.victoryReached && !GameBalance.IsMainContract(save.contractIndex))
                    contractText.text = $"СВОБОДНЫЙ РЫНОК  ·  {GameBalance.ContractName(save.contractIndex)}  ·  {save.contractProgress:N0}/{GameBalance.ContractTarget(save.contractIndex):N0}";
                else if (GameBalance.IsMainContract(save.contractIndex))
                    contractText.text = $"КОНТРАКТ: {GameBalance.ContractName(save.contractIndex)}  ·  {save.contractProgress:N0}/{GameBalance.ContractTarget(save.contractIndex):N0}  ·  класс от {GameBalance.ContractGrade(save.contractIndex)}%";
                else
                    contractText.text = "ЭКСПОРТНЫЕ ЗАКАЗЫ  ·  СВОБОДНЫЙ РЫНОК";
            }
            if (workshopBalance != null) workshopBalance.text = $"Баланс: {save.coins:N0} ₽";
            for (int i = 0; i < shopRows.Count; i++)
            {
                int level = game.LevelOf(i);
                int max = game.MaxOf(i);
                long cost = game.CostOf(i);
                string costText = cost < 0 ? "МАКСИМУМ" : $"{cost:N0} ₽";
                shopRows[i].text = $"{FarmGame.UpgradeName(i)} · ур. {level}/{max}   ·   {game.EffectOf(i)}   ·   {costText}";
                bool affordable = cost >= 0 && save.coins >= cost;
                shopRows[i].color = cost < 0 ? new Color(.6f, .75f, .55f) : affordable ? Gold : new Color(.75f, .75f, .75f);
                if (i < shopButtons.Count)
                    shopButtons[i].GetComponent<Image>().color = affordable ? ButtonBg : ButtonDisabled;
            }
            if (sowText != null)
            {
                long missing = game.FieldMissingUnits;
                if (missing <= 0)
                {
                    sowText.text = "ПОЛЕ ЗАСЕЯНО — УРОЖАЙ ЖДЁТ";
                    sowText.color = new Color(.6f, .75f, .55f);
                    sowButton.GetComponent<Image>().color = ButtonDisabled;
                }
                else
                {
                    sowText.text = $"ЗАСЕЯТЬ ПОЛЕ: {missing:N0} колосьев за {game.SowPrice:N0} ₽";
                    bool affordable = save.coins >= game.SowPrice;
                    sowText.color = affordable ? Gold : new Color(.75f, .75f, .75f);
                    sowButton.GetComponent<Image>().color = affordable ? ButtonBg : ButtonDisabled;
                }
            }
            if (wheatBarText != null && wheatBarFill != null)
            {
                long fieldTotal = GameBalance.StarterUnits * (1L + save.fieldLevel);
                long harvested = Math.Max(0L, fieldTotal - game.WheatRemaining);
                float percent = fieldTotal > 0 ? (float)harvested / fieldTotal * 100f : 0f;
                wheatBarText.text = $"WHEAT: {harvested:N0} / {fieldTotal:N0} ({percent:0.0}%) · {game.WheatRemaining:N0} LEFT · GOAL: 100%";
                wheatBarFill.fillAmount = Mathf.Clamp01(fieldTotal > 0 ? (float)harvested / fieldTotal : 0f);
            }
            if (titlePanel != null && titlePanel.activeSelf)
                titleStats.text = save.harvestedHeads > 0
                    ? $"Прогресс: контракт {Mathf.Min(save.contractIndex + 1, GameBalance.MainContracts)}/{GameBalance.MainContracts} · монеты {save.coins:N0} ₽ · время {FormatTime(save.playSeconds)}"
                    : "Новая игра — ручной сбор с одного колоска до комбайна на сотни тысяч.";
            if (pauseStats != null)
                pauseStats.text = $"Монеты: {save.coins:N0} ₽ · контракт {Mathf.Min(save.contractIndex + 1, GameBalance.MainContracts)}/{GameBalance.MainContracts}\nВремя в игре: {FormatTime(save.playSeconds)} · продано {save.totalSold:N0}";
            if (victoryStats != null)
                victoryStats.text =
                    $"Время: {FormatTime(save.playSeconds)}\n" +
                    $"Продано зерна: {save.totalSold:N0}\n" +
                    $"Заработано: {save.totalEarned:N0} ₽ · доставок: {save.deliveries}\n" +
                    $"Собрано колосьев: {save.harvestedHeads:N0}";
            RefreshSettings();
        }

        // ---------------- Helpers ----------------

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
            int hours = total / 3600;
            int minutes = total % 3600 / 60;
            return hours > 0 ? $"{hours} ч {minutes} мин" : $"{minutes} мин";
        }

        private static GameObject MakeTitleButton(Transform parent, string name, string title, Vector2 position, Action action)
        {
            var button = Button(parent, name, title, position, new Vector2(520, 62), action);
            var rect = button.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(520f, 62f);
            var label = button.GetComponentInChildren<Text>();
            if (label != null) label.fontSize = 20;
            return button;
        }

        private static GameObject Panel(Transform parent, string name, Vector2 position, Vector2 size, Color color, TextAnchor anchor)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = AnchorOf(anchor);
            rect.pivot = AnchorOf(anchor);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            panel.GetComponent<Image>().color = color;
            return panel;
        }

        private static Vector2 AnchorOf(TextAnchor anchor)
        {
            switch (anchor)
            {
                case TextAnchor.UpperLeft: return new Vector2(0f, 1f);
                case TextAnchor.UpperCenter: return new Vector2(.5f, 1f);
                case TextAnchor.UpperRight: return new Vector2(1f, 1f);
                case TextAnchor.MiddleLeft: return new Vector2(0f, .5f);
                case TextAnchor.MiddleRight: return new Vector2(1f, .5f);
                case TextAnchor.LowerLeft: return new Vector2(0f, 0f);
                case TextAnchor.LowerCenter: return new Vector2(.5f, 0f);
                case TextAnchor.LowerRight: return new Vector2(1f, 0f);
                default: return new Vector2(.5f, .5f);
            }
        }

        private static Text Label(Transform parent, string name, string value, int size, Vector2 position, Vector2 dimensions, Color color, FontStyle style, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = AnchorOf(anchor);
            rect.pivot = AnchorOf(anchor);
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
            image.color = ButtonBg;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => action?.Invoke());
            if (!string.IsNullOrEmpty(title))
            {
                var label = Label(go.transform, "Button label", title, 16, Vector2.zero, size - new Vector2(18, 10), Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, .5f);
                label.rectTransform.pivot = new Vector2(.5f, .5f);
                label.rectTransform.anchoredPosition = Vector2.zero;
            }
            return go;
        }
    }
}
