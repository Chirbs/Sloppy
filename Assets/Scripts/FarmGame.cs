using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace OrchardShift
{
    [Serializable]
    public sealed class FarmSave
    {
        public long coins;
        public long wheatRemaining = GameBalance.StarterUnits;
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
        // v2 fields
        public long[] bandStock;
        public long totalSold;
        public long totalEarned;
        public float playSeconds;
        public bool victoryReached;
    }

    public sealed class FarmGame : MonoBehaviour
    {
        private const string SaveKeyV1 = "WheatHarvest.Save.v1";
        private const string SaveKey = "WheatHarvest.Save.v2";
        private const string VolumeKey = "GoldenField.Volume";
        private const string SensitivityKey = "GoldenField.Sensitivity";

        public bool TitleOpen => titleOpen;
        public bool PauseOpen => pauseOpen;
        public bool VictoryOpen => victoryOpen;
        public bool WorkshopOpen => workshopOpen;
        public bool InputLocked => titleOpen || pauseOpen || workshopOpen || victoryOpen;
        public bool PlayerInVehicle => player != null && player.IsInVehicle;
        public float Sensitivity => sensitivity;
        public FarmSave Save => save;
        public long WheatRemaining => save.wheatRemaining;
        public int ExpansionLevel => save.fieldLevel;
        public int CombineLevel => save.tractorLevel;
        public int Deliveries => save.deliveries;
        public int SpeedUpgrade => save.tractorLevel * 2;

        public long ToolYieldNow => GameBalance.ToolYield[Mathf.Clamp(save.toolLevel, 0, GameBalance.ToolMax)];
        public long CartCapacityNow => GameBalance.CartCapacity[Mathf.Clamp(save.cartLevel, 0, GameBalance.CartMax)];
        public long ThreshPerSecond => GameBalance.ThreshRate[Mathf.Clamp(save.thresherLevel, 0, GameBalance.ThreshMax)];
        public long CleanPerSecond => GameBalance.CleanRate[Mathf.Clamp(save.cleanerLevel, 0, GameBalance.CleanMax)];
        public long CombineRateNow => GameBalance.CombineHarvestRate(save.tractorLevel);
        public long CombineBunkerNow => GameBalance.CombineBunker(save.tractorLevel);
        public long QualityNow => GameBalance.QualityFor(save.cleanerLevel);

        public long FieldMissingUnits
        {
            get
            {
                long total = GameBalance.StarterUnits * (1L + save.fieldLevel);
                return Math.Max(0L, total - save.wheatRemaining);
            }
        }

        public long SowPrice => GameBalance.SowCost(FieldMissingUnits);

        private FarmSave save = new FarmSave();
        private WheatWorldBuilder world;
        private WheatPatch wheat;
        private GameObject combineMachine;
        private FirstPersonController player;
        private AudioBank audio;
        private FarmUi ui;
        private AtmosphereSystem atmosphere;
        private Volume gradeVolume;
        private bool arEnabled;
        private int filterBeforeAr = -1;

        private bool started;
        private bool titleOpen = true;
        private bool pauseOpen;
        private bool victoryOpen;
        private bool workshopOpen;
        private float threshAccum;
        private float cleanAccum;
        private float cleanOutAccum;
        private float unloadAccum;
        private float unloadSoundTimer;
        private float hudTimer;
        private float messageTimer;
        private string currentMessage = "";
        private float volume = 1f;
        private float sensitivity = 1.8f;
        private float saveTimer = 30f;
        private float nextVehicleCounter;
        private static readonly Color FloatGold = new Color(1f, .85f, .48f);
        private static readonly Color ReticleIdle = new Color(1f, .92f, .72f, .9f);
        private static readonly Color ReticleWheat = new Color(.55f, .95f, .45f, .95f);
        private static readonly Color ReticleFull = new Color(1f, .62f, .30f, .95f);
        private static readonly Color ReticleStation = new Color(.50f, .82f, 1f, .95f);
        private static readonly Color ReticleCombine = new Color(1f, .85f, .30f, .95f);
        private static readonly Color ReticleLocked = new Color(.62f, .64f, .60f, .85f);

        public void StartGame()
        {
            if (started) return;
            started = true;
            Time.timeScale = 1f;
            LoadSettings();
            LoadSave();
            world = new WheatWorldBuilder(this, save.fieldLevel);
            world.Build();
            CreateAtmosphere();
            wheat = world.Wheat;
            CreatePlayer();
            audio = new AudioBank(gameObject, volume);
            ui = new FarmUi(transform, this);
            CreateAtmosphereSystem();
            ApplyCursor();
            ui.ShowTitle(save.harvestedHeads > 0 || save.coins > 0 || save.contractIndex > 0);
            RefreshHud();
        }

        private void Update()
        {
            if (!started) return;
            float dt = Time.deltaTime;

            // Let the wheat part around whoever is walking (or riding) through it.
            if (player != null && player.ViewCamera != null)
            {
                Vector3 listener = player.ViewCamera.transform.position;
                Shader.SetGlobalVector("_GoldenFieldPlayerPos", listener);
                float fieldLength = 20f * (1 + save.fieldLevel) * 4.5f;
                bool insideCrop = listener.x > -23.5f && listener.x < 23.5f
                                  && listener.z > 3.5f && listener.z < 4f + fieldLength;
                audio?.SetRustle(insideCrop ? (player.IsInVehicle ? .35f : .8f) : 0f);
                audio?.SetWind(AtmosphereSystem.CurrentWindStrength);
            }

            if (!titleOpen && !pauseOpen && !victoryOpen)
            {
                save.playSeconds += dt;
                AutoProcess(dt);
            }
            RefreshReticle();
            saveTimer -= dt;
            if (saveTimer <= 0f && !titleOpen) SaveGame();
            if (audio != null) audio.Tick(dt, !InputLocked);
            if (atmosphere != null && audio != null)
            {
                float thunder = atmosphere.ConsumeThunder();
                if (thunder > .01f) audio.Play("thunder", .35f + thunder * .65f);
            }

            hudTimer -= dt;
            if (hudTimer <= 0f && !titleOpen)
            {
                hudTimer = .5f;
                RefreshHud();
            }

            if (messageTimer > 0f)
            {
                messageTimer -= dt;
                if (messageTimer <= 0f && !workshopOpen && !titleOpen)
                    SetPrompt(IdleHint());
            }

            if (Input.GetKeyDown(KeyCode.F5) && !titleOpen) SaveGame();
            if (!InputLocked && Input.GetKeyDown(KeyCode.T)) CycleAtmospherePreset();
            if (!InputLocked && Input.GetKeyDown(KeyCode.V)) CycleCameraFilter();
            if (!InputLocked && Input.GetKeyDown(KeyCode.H)) ToggleAgrotech();
            if (!InputLocked && Input.GetKeyDown(KeyCode.B)) CycleWeather();
            if (!InputLocked && Input.GetKeyDown(KeyCode.N)) ToggleTimeFlow();
            if (!InputLocked && Input.GetKeyDown(KeyCode.O)) CycleTimeSpeed();
            if (!InputLocked && Input.GetKeyDown(KeyCode.Comma)) ScrubTime(-1f);
            if (!InputLocked && Input.GetKeyDown(KeyCode.Period)) ScrubTime(1f);
            if (Input.GetKeyDown(KeyCode.U) && !titleOpen && !pauseOpen && !victoryOpen) ToggleWorkshop();
            if (Input.GetKeyDown(KeyCode.Escape) && !titleOpen && !victoryOpen)
            {
                if (workshopOpen) ToggleWorkshop();
                else TogglePause();
            }
        }

        /// <summary>Colours the aim dot: wheat, full sack, station, combine, locked combine.</summary>
        private void RefreshReticle()
        {
            if (ui == null) return;
            Color color = ReticleIdle;
            var cam = player != null ? player.ViewCamera : null;
            if (!titleOpen && cam != null
                && Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 6f, ~0, QueryTriggerInteraction.Collide))
            {
                if (hit.collider.GetComponentInParent<WheatPatch>() != null)
                    color = save.headsInSack >= CartCapacityNow ? ReticleFull : ReticleWheat;
                else if (hit.collider.GetComponentInParent<FarmStation>() != null)
                    color = ReticleStation;
                else if (hit.collider.GetComponentInParent<FarmVehicle>() != null)
                    color = save.tractorLevel > 0 ? ReticleCombine : ReticleLocked;
            }
            ui.SetReticleColor(color);
        }

        private void AutoProcess(float dt)
        {
            if (save.unthreshedHeads > 0 && ThreshPerSecond > 0)
            {
                threshAccum += ThreshPerSecond * dt;
                long take = (long)threshAccum;
                if (take > save.unthreshedHeads) take = save.unthreshedHeads;
                if (take > 0)
                {
                    threshAccum -= take;
                    save.unthreshedHeads -= take;
                    save.dirtyGrain += take;
                }
                else threshAccum = Math.Min(threshAccum, 1000f);
            }
            else threshAccum = 0f;

            if (save.dirtyGrain > 0 && CleanPerSecond > 0)
            {
                save.grainQuality = GameBalance.QualityFor(save.cleanerLevel);
                cleanAccum += CleanPerSecond * dt;
                long take = (long)cleanAccum;
                if (take > save.dirtyGrain) take = save.dirtyGrain;
                if (take > 0)
                {
                    cleanAccum -= take;
                    save.dirtyGrain -= take;
                    cleanOutAccum += take * save.grainQuality / 100.0f;
                    long cleaned = (long)cleanOutAccum;
                    cleanOutAccum -= cleaned;
                    if (cleaned > 0) save.cleanGrain += cleaned;
                }
                else cleanAccum = Math.Min(cleanAccum, 1000f);
            }
            else cleanAccum = 0f;
        }

        // ---------------- Player / world interaction ----------------

        public void Interact(Camera camera) => Interact(camera, false);

        public void Interact(Camera camera, bool held)
        {
            if (camera == null || player == null || InputLocked) return;
            if (!Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 6f, ~0, QueryTriggerInteraction.Collide))
            {
                if (!held) SetMessage("Наведите прицел на колосья или зерновоз.");
                return;
            }
            var patch = hit.collider.GetComponentInParent<WheatPatch>();
            if (patch != null)
            {
                // The field collider is a big box, so aim with the ray itself:
                // intersect the stalk-height plane to learn which strip is under
                // the crosshair (clamped for near-horizontal looks).
                Vector3 origin = camera.transform.position;
                Vector3 direction = camera.transform.forward;
                float aimDistance = direction.y < -.015f ? (.8f - origin.y) / direction.y : 14f;
                aimDistance = Mathf.Clamp(aimDistance, 2f, 50f);
                HarvestField(patch, origin + direction * aimDistance, held);
                return;
            }
            if (held) return; // holding E only cuts wheat; stations and the combine act on the press
            var station = hit.collider.GetComponentInParent<FarmStation>();
            if (station != null) { UseStation(station.Kind); return; }
            var vehicle = hit.collider.GetComponentInParent<FarmVehicle>();
            if (vehicle != null)
            {
                if (save.tractorLevel <= 0)
                {
                    SetMessage("Сначала купите комбайн в магазине хозяйства [U].");
                    return;
                }
                vehicle.Enter(player);
                audio?.Play("click");
                return;
            }
            SetMessage("Наведитесь на поле, приёмный бункер или комбайн.");
        }

        private void HarvestField(WheatPatch patch, Vector3 point, bool held)
        {
            long capacity = CartCapacityNow;
            long available = capacity - save.headsInSack;
            if (available <= 0)
            {
                string full = $"Мешок полон ({capacity:N0}). Отнесите колосья к зерновозу [E].";
                if (!string.Equals(currentMessage, full, StringComparison.Ordinal)) SetMessage(full);
                return;
            }
            long harvested = patch.Harvest(Math.Min(available, ToolYieldNow), point);
            if (harvested <= 0)
            {
                if (!held)
                    SetMessage(patch.Harvested ? "Поле убрано. Засейте новое в магазине [U]." : "Не удалось срезать колосья.");
                return;
            }
            save.wheatRemaining = patch.Remaining;
            save.headsInSack += harvested;
            save.harvestedHeads += harvested;
            audio?.Play("harvest");
            player?.SwingTool();
            FarmFx.FloatText(point + Vector3.up * .5f, $"+{harvested:N0}", FloatGold);
            RefreshHud();
            saveTimer = Mathf.Min(saveTimer, 5f);
        }

        public void HarvestFromVehicle(WheatPatch patch, long requested, Vector3 point)
        {
            if (patch == null || save.tractorLevel <= 0) return;
            long capacity = CombineBunkerNow;
            long available = capacity - save.headsInSack;
            if (available <= 0)
            {
                if (!string.Equals(currentMessage, "Бункер полон — разгрузитесь у зерновоза.", StringComparison.Ordinal))
                    SetMessage("Бункер полон — разгрузитесь у зерновоза.");
                return;
            }
            long harvested = patch.Harvest(Math.Min(available, requested), point);
            if (harvested <= 0) return;
            save.wheatRemaining = patch.Remaining;
            save.headsInSack += harvested;
            save.harvestedHeads += harvested;
            hudTimer = 0f;
            saveTimer = Mathf.Min(saveTimer, 5f);
            if (Time.time >= nextVehicleCounter)
            {
                nextVehicleCounter = Time.time + .5f;
                FarmFx.FloatText(point + Vector3.up * 1.2f, $"+{harvested:N0}", FloatGold);
            }
        }

        /// <summary>Called from the vehicle while it sits in the intake unload zone.</summary>
        public void UnloadFromVehicle(float dt)
        {
            if (save.headsInSack <= 0) return;
            long rate = Math.Max(200000L, CombineBunkerNow);
            unloadAccum += rate * dt;
            long take = (long)unloadAccum;
            if (take > save.headsInSack) take = save.headsInSack;
            if (take <= 0) return;
            unloadAccum -= take;
            save.headsInSack -= take;
            save.unthreshedHeads += take;
            unloadSoundTimer -= dt;
            if (unloadSoundTimer <= 0f)
            {
                unloadSoundTimer = .35f;
                audio?.Play("deposit", .8f);
            }
            hudTimer = 0f;
        }

        private void UseStation(FarmStationKind kind)
        {
            // The parked cart is the single service point. Repeated interactions
            // deposit, sell ready grain, or advance processing while the existing
            // automatic processing and save data continue to work unchanged.
            if (kind == FarmStationKind.Intake && save.headsInSack <= 0)
            {
                if (save.cleanGrain > 0) kind = FarmStationKind.Market;
                else if (save.dirtyGrain > 0) kind = FarmStationKind.Cleaner;
                else if (save.unthreshedHeads > 0) kind = FarmStationKind.Thresher;
            }
            switch (kind)
            {
                case FarmStationKind.Intake:
                    if (save.headsInSack <= 0) { SetMessage("Мешок пуст. Сначала соберите пшеницу."); return; }
                    save.unthreshedHeads += save.headsInSack;
                    audio?.Play("deposit");
                    SetMessage($"Загружено в зерновоз: {save.headsInSack:N0} колосьев. Обработка партии идёт автоматически.");
                    save.headsInSack = 0;
                    break;
                case FarmStationKind.Thresher:
                {
                    if (save.unthreshedHeads <= 0) { SetMessage("В зерновозе нет колосьев для обмолота."); return; }
                    long burst = Math.Min(save.unthreshedHeads, ThreshPerSecond * 10L);
                    save.unthreshedHeads -= burst;
                    save.dirtyGrain += burst;
                    audio?.Play("thresh");
                    SetMessage($"Обмолочено {burst:N0} разово (+{ThreshPerSecond:N0}/с автоматически). Зерно идёт на очистку.");
                    break;
                }
                case FarmStationKind.Cleaner:
                {
                    if (save.dirtyGrain <= 0) { SetMessage("Сначала загрузите и обмолотите колосья."); return; }
                    long burst = Math.Min(save.dirtyGrain, CleanPerSecond * 10L);
                    save.dirtyGrain -= burst;
                    save.grainQuality = GameBalance.QualityFor(save.cleanerLevel);
                    long cleaned = Math.Max(1L, burst * save.grainQuality / 100L);
                    save.cleanGrain += cleaned;
                    long chaff = burst - cleaned;
                    audio?.Play("clean");
                    SetMessage($"Очищено {cleaned:N0} зерна, шелуха {chaff:N0}. Класс партии: {save.grainQuality}%.");
                    break;
                }
                case FarmStationKind.Market:
                {
                    if (save.cleanGrain <= 0) { SetMessage("Покупатель принимает только очищенное зерно."); return; }
                    long quantity = save.cleanGrain;
                    long payment = GameBalance.Payment(quantity, save.grainQuality);
                    save.cleanGrain = 0;
                    AddCoins(payment);
                    save.totalSold += quantity;
                    save.deliveries++;
                    audio?.Play("coin");
                    long contractBonus = AdvanceContract(quantity);
                    SetMessage(contractBonus > 0
                        ? $"Продано {quantity:N0} зерна. Контракт выполнен! {payment:N0} + бонус {contractBonus:N0} ₽."
                        : $"Продано {quantity:N0} зерна, класс {save.grainQuality}%. Выручка: {payment:N0} ₽.");
                    break;
                }
            }
            RefreshHud();
            SaveGame();
        }

        private long AdvanceContract(long quantity)
        {
            int index = save.contractIndex;
            if (GameBalance.ContractGrade(index) > save.grainQuality) return 0;
            save.contractProgress += quantity;
            long bonus = 0;
            while (save.contractIndex < GameBalance.MainContracts + 64 &&
                   save.contractProgress >= GameBalance.ContractTarget(save.contractIndex))
            {
                save.contractProgress -= GameBalance.ContractTarget(save.contractIndex);
                bonus += GameBalance.ContractBonus(save.contractIndex);
                save.contractIndex++;
            }
            if (bonus > 0)
            {
                AddCoins(bonus);
                audio?.Play("upgrade", .9f);
                bool finalContract = save.contractIndex >= GameBalance.MainContracts && !save.victoryReached;
                if (!finalContract) Celebrate(18);
                if (finalContract)
                {
                    save.victoryReached = true;
                    OpenVictory();
                }
            }
            return bonus;
        }

        /// <summary>Golden burst in front of the player (contract delivered).</summary>
        private void Celebrate(int count)
        {
            if (player == null || player.ViewCamera == null) return;
            var view = player.ViewCamera;
            FarmFx.Burst(view.transform.position + view.transform.forward * 1.8f, FloatGold, count, 2.6f, .06f, .85f, Vector3.up * 2.4f);
        }

        /// <summary>Called by the controller on each footfall.</summary>
        public void PlayFootstep() => audio?.PlayStep(.5f);

        private void OpenVictory()
        {
            victoryOpen = true;
            Time.timeScale = 0f;
            ApplyCursor();
            ui?.ShowVictory();
            audio?.Play("victory");
            SaveGame();
        }

        private void AddCoins(long amount)
        {
            if (amount <= 0) return;
            long before = save.coins;
            save.coins = save.coins >= GameBalance.CoinCap - amount ? GameBalance.CoinCap : save.coins + amount;
            save.totalEarned += save.coins - before;
        }

        // ---------------- Shop ----------------

        public int LevelOf(int index) => index switch
        {
            0 => save.toolLevel,
            1 => save.cartLevel,
            2 => save.thresherLevel,
            3 => save.cleanerLevel,
            4 => save.tractorLevel,
            5 => save.fieldLevel,
            _ => 0
        };

        public int MaxOf(int index) => index switch
        {
            0 => GameBalance.ToolMax,
            1 => GameBalance.CartMax,
            2 => GameBalance.ThreshMax,
            3 => GameBalance.CleanMax,
            4 => GameBalance.CombineMax,
            5 => GameBalance.FieldMax,
            _ => 0
        };

        /// <summary>Cost of the next level, or -1 at maximum.</summary>
        public long CostOf(int index)
        {
            int level = LevelOf(index);
            if (level >= MaxOf(index)) return -1;
            return index switch
            {
                0 => GameBalance.ToolCost[level],
                1 => GameBalance.CartCost[level],
                2 => GameBalance.ThreshCost[level],
                3 => GameBalance.CleanCost[level],
                4 => GameBalance.CombineBuyCost[level],
                5 => GameBalance.FieldCost[level],
                _ => -1
            };
        }

        public string EffectOf(int index)
        {
            int level = LevelOf(index);
            switch (index)
            {
                case 0: return $"за действие: {GameBalance.ToolYield[Mathf.Clamp(level, 0, GameBalance.ToolMax)]:N0} колосьев";
                case 1: return $"вмещение мешка: {GameBalance.CartCapacity[Mathf.Clamp(level, 0, GameBalance.CartMax)]:N0}";
                case 2: return $"молотилка: {GameBalance.ThreshRate[Mathf.Clamp(level, 0, GameBalance.ThreshMax)]:N0}/с";
                case 3: return $"очистка: {GameBalance.CleanRate[Mathf.Clamp(level, 0, GameBalance.CleanMax)]:N0}/с · класс {GameBalance.QualityFor(level)}%";
                case 4: return save.tractorLevel <= 0
                    ? $"открывает комбайн: {GameBalance.CombineHarvestRate(1):N0}/с · бункер {GameBalance.CombineBunker(1):N0}"
                    : $"комбайн: {GameBalance.CombineHarvestRate(level):N0}/с · бункер {GameBalance.CombineBunker(level):N0}";
                default: return $"+1 000 000 колосьев · поле длиннее";
            }
        }

        public void BuyUpgrade(int index)
        {
            if (InputLocked || index < 0 || index > 5) return;
            long cost = CostOf(index);
            if (cost < 0)
            {
                SetMessage("Достигнут максимальный уровень.");
                return;
            }
            if (save.coins < cost)
            {
                SetMessage($"Не хватает: нужно {cost:N0} ₽, есть {save.coins:N0} ₽.");
                audio?.Play("click", .6f);
                return;
            }
            save.coins -= cost;
            switch (index)
            {
                case 0:
                    save.toolLevel++;
                    player?.SetToolLevel(save.toolLevel);
                    break;
                case 1: save.cartLevel++; break;
                case 2: save.thresherLevel++; break;
                case 3: save.cleanerLevel++; break;
                case 4:
                    save.tractorLevel++;
                    if (combineMachine != null) combineMachine.SetActive(true);
                    break;
                case 5:
                    save.fieldLevel++;
                    RebuildField();
                    break;
            }
            audio?.Play("upgrade");
            string news = index == 4 && save.tractorLevel == 1
                ? "КОМБАЙН КУПЛЕН! Сядьте за руль [E] и убирайте поля сотнями тысяч."
                : $"Куплено: {UpgradeName(index)} ур. {LevelOf(index)}.";
            SetMessage(news);
            RefreshHud();
            SaveGame();
        }

        public static string UpgradeName(int index) => index switch
        {
            0 => "Ручной инструмент",
            1 => "Мешок и тележка",
            2 => "Молотилка",
            3 => "Очиститель зерна",
            4 => "Комбайн",
            _ => "Расширение поля"
        };

        private void RebuildField()
        {
            long total = GameBalance.StarterUnits * (1L + save.fieldLevel);
            world.RebuildField(save.fieldLevel, total, save.wheatRemaining);
            wheat = world.Wheat;
        }

        public void SowField()
        {
            if (InputLocked) return;
            long missing = FieldMissingUnits;
            if (missing <= 0) { SetMessage("Поле и так засеяно."); return; }
            long cost = SowPrice;
            if (save.coins < cost)
            {
                SetMessage($"Семена стоят {cost:N0} ₽, у вас {save.coins:N0} ₽.");
                return;
            }
            save.coins -= cost;
            if (wheat != null) wheat.Restore(missing);
            save.wheatRemaining = Math.Min(GameBalance.StarterUnits * (1L + save.fieldLevel), save.wheatRemaining + missing);
            audio?.Play("sow");
            float fieldLength = 20f * (1 + save.fieldLevel) * 4.5f;
            for (int i = 0; i < 3; i++)
                FarmFx.Burst(
                    new Vector3(UnityEngine.Random.Range(-20f, 20f), 1.1f, UnityEngine.Random.Range(6f, 4f + fieldLength)),
                    new Color(.62f, .50f, .30f), 9, 2.6f, .045f, .7f, Vector3.up * 2.2f);
            SetMessage($"Посеяно {missing:N0} колосьев за {cost:N0} ₽. Жатва ждёт!");
            RefreshHud();
            SaveGame();
        }

        // ---------------- Menus / state ----------------

        public void ToggleWorkshop()
        {
            if (titleOpen || pauseOpen || victoryOpen) return;
            workshopOpen = !workshopOpen;
            ui?.SetWorkshopVisible(workshopOpen);
            ApplyCursor();
            if (workshopOpen) RefreshHud();
        }

        public void TogglePause()
        {
            if (titleOpen || victoryOpen) return;
            pauseOpen = !pauseOpen;
            if (pauseOpen && workshopOpen)
            {
                workshopOpen = false;
                ui?.SetWorkshopVisible(false);
            }
            Time.timeScale = pauseOpen ? 0f : 1f;
            ui?.SetPauseVisible(pauseOpen);
            ApplyCursor();
            if (pauseOpen) SaveGame();
        }

        public void StartOrContinue()
        {
            titleOpen = false;
            ui?.HideTitle();
            ApplyCursor();
            audio?.Play("click");
            SetMessage("Наведите прицел на пшеницу и жмите E. Магазин — U, пауза — Esc.");
        }

        public void StartNewGame()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.DeleteKey(SaveKeyV1);
            PlayerPrefs.Save();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void QuitGame()
        {
            SaveGame();
            Application.Quit();
        }

        public void ContinueAfterVictory()
        {
            victoryOpen = false;
            ui?.HideVictory();
            Time.timeScale = 1f;
            ApplyCursor();
            SetMessage("Режим песочницы: свободный рынок принимает партии без ограничений.");
            SaveGame();
        }

        public void ApplyCursor()
        {
            bool locked = !InputLocked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        // ---------------- Photo-reference atmosphere / filters ----------------

        public void CycleAtmospherePreset()
        {
            if (atmosphere == null || InputLocked) return;
            atmosphere.CyclePreset();
            audio?.Play("click");
            RefreshAtmosphereUi();
        }

        public void CycleCameraFilter()
        {
            if (atmosphere == null || InputLocked) return;
            atmosphere.CycleFilter();
            if (arEnabled && atmosphere.FilterIndex != (int)AtmosphereSystem.Filter.ArTint)
            {
                arEnabled = false;
                filterBeforeAr = -1;
                ui?.SetArVisible(false);
            }
            audio?.Play("click");
            RefreshAtmosphereUi();
        }

        public void CycleWeather()
        {
            if (atmosphere == null || InputLocked) return;
            atmosphere.CycleWeather();
            audio?.Play("click");
            RefreshAtmosphereUi();
        }

        public void ToggleTimeFlow()
        {
            if (atmosphere == null || InputLocked) return;
            atmosphere.ToggleAutoTime();
            audio?.Play("click");
            RefreshAtmosphereUi();
        }

        public void CycleTimeSpeed()
        {
            if (atmosphere == null || InputLocked) return;
            atmosphere.CycleTimeSpeed();
            audio?.Play("click");
            RefreshAtmosphereUi();
        }

        public void ScrubTime(float hours)
        {
            if (atmosphere == null || InputLocked) return;
            atmosphere.ScrubTime(hours);
            audio?.Play("click");
            RefreshAtmosphereUi();
        }

        public void ToggleAgrotech()
        {
            if (atmosphere == null || InputLocked) return;
            arEnabled = !arEnabled;
            if (arEnabled)
            {
                if (atmosphere.FilterIndex != (int)AtmosphereSystem.Filter.ArTint)
                    filterBeforeAr = atmosphere.FilterIndex;
                atmosphere.SetFilter((int)AtmosphereSystem.Filter.ArTint);
            }
            else
            {
                int restore = filterBeforeAr >= 0 ? filterBeforeAr : (int)AtmosphereSystem.Filter.Normal;
                filterBeforeAr = -1;
                atmosphere.SetFilter(restore);
            }
            ui?.SetArVisible(arEnabled);
            audio?.Play("click");
            RefreshAtmosphereUi();
        }

        private void CreateAtmosphereSystem()
        {
            if (world == null || player == null || player.ViewCamera == null) return;
            atmosphere = gameObject.AddComponent<AtmosphereSystem>();
            atmosphere.Initialize(world.SunLight, world.SkyMaterial, gradeVolume, player.ViewCamera,
                world.Headlights, world.GroundMaterials, world.SkyFillLight,
                world.CloudMaterial, world.CloudDrift, world.PuddleMaterial,
                world.PuddleTransforms, world.WaterMaterial);
            RefreshAtmosphereUi();
        }

        private void RefreshAtmosphereUi()
        {
            if (atmosphere == null || ui == null) return;
            ui.SetAtmosphereLabel($"{atmosphere.TimeLabel} {(atmosphere.AutoTime ? atmosphere.TimeSpeedName : "ПАУЗА")} · СВЕТ: {atmosphere.PresetName} [T] · ПОГОДА: {atmosphere.WeatherName} [B]\nКАМЕРА: {atmosphere.FilterName} [V] · АГРОТЕХ: {(arEnabled ? "ВКЛ" : "ВЫКЛ")} [H]");
            ui.SetArVisible(arEnabled);
            ui.SetArStatus(ArStatusText());
        }

        private string ArStatusText()
        {
            long total = GameBalance.StarterUnits * (1L + save.fieldLevel);
            long harvested = Math.Max(0L, total - save.wheatRemaining);
            float percent = total > 0 ? harvested * 100f / total : 0f;
            return $"TARGET LOCK: {percent:0.0}% · {save.wheatRemaining:N0} LEFT · CARRY {save.headsInSack:N0}";
        }

        // ---------------- Settings ----------------

        public float Volume => volume;

        public void AdjustVolume(float delta)
        {
            volume = Mathf.Clamp01(Mathf.Round((volume + delta) * 10f) / 10f);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat(VolumeKey, volume);
            PlayerPrefs.Save();
            ui?.RefreshSettings();
        }

        public void AdjustSensitivity(float delta)
        {
            sensitivity = Mathf.Clamp(Mathf.Round((sensitivity + delta) * 10f) / 10f, .6f, 4f);
            PlayerPrefs.SetFloat(SensitivityKey, sensitivity);
            PlayerPrefs.Save();
            ui?.RefreshSettings();
        }

        private void LoadSettings()
        {
            volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
            sensitivity = PlayerPrefs.GetFloat(SensitivityKey, 1.8f);
            AudioListener.volume = volume;
        }

        // ---------------- Plumbing ----------------

        public void RegisterCombine(GameObject machine) => combineMachine = machine;

        private string IdleHint()
        {
            if (wheat != null && wheat.Harvested) return "Поле убрано. Откройте магазин [U] и засейте — новый урожай даёт деньги.";
            if (save.headsInSack > 0 && save.headsInSack >= CartCapacityNow) return "Мешок полон — отнесите к зерновозу [E].";
            if (save.unthreshedHeads > 0 && save.dirtyGrain > 0) return "Партия обрабатывается — используйте зерновоз [E].";
            if (save.cleanGrain > 0) return "Чистое зерно готово к продаже через зерновоз [E].";
            return "Наведите прицел на пшеницу и нажмите E.";
        }

        public void SetMessage(string text)
        {
            currentMessage = text;
            messageTimer = 6f;
            SetPrompt(text);
        }

        private void SetPrompt(string text) => ui?.SetPrompt(text);

        private void RefreshHud()
        {
            ui?.Refresh();
            RefreshAtmosphereUi();
        }

        public void SaveGame()
        {
            if (wheat != null) save.bandStock = wheat.GetBandStock();
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(save));
            PlayerPrefs.Save();
            saveTimer = 30f;
        }

        private void OnApplicationQuit() => SaveGame();

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveGame();
        }

        private void LoadSave()
        {
            string json = PlayerPrefs.GetString(SaveKey, string.Empty);
            if (string.IsNullOrEmpty(json)) json = PlayerPrefs.GetString(SaveKeyV1, string.Empty);
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var loaded = JsonUtility.FromJson<FarmSave>(json);
                if (loaded != null) save = loaded;
                save.contractIndex = Mathf.Clamp(save.contractIndex, 0, GameBalance.MainContracts + 64);
                save.fieldLevel = Mathf.Clamp(save.fieldLevel, 0, GameBalance.FieldMax);
                save.toolLevel = Mathf.Clamp(save.toolLevel, 0, GameBalance.ToolMax);
                save.cartLevel = Mathf.Clamp(save.cartLevel, 0, GameBalance.CartMax);
                save.thresherLevel = Mathf.Clamp(save.thresherLevel, 0, GameBalance.ThreshMax);
                save.cleanerLevel = Mathf.Clamp(save.cleanerLevel, 0, GameBalance.CleanMax);
                save.tractorLevel = Mathf.Clamp(save.tractorLevel, 0, GameBalance.CombineMax);
                save.wheatRemaining = Math.Max(0L, save.wheatRemaining);
                long total = GameBalance.StarterUnits * (1L + save.fieldLevel);
                if (save.wheatRemaining <= 0 && save.harvestedHeads == 0) save.wheatRemaining = total;
                save.wheatRemaining = Math.Min(save.wheatRemaining, total);
                if (save.grainQuality <= 0) save.grainQuality = 65;
            }
            catch { save = new FarmSave(); }
        }

        private void CreateAtmosphere()
        {
            var volumeObject = new GameObject("Warm daylight color grade");
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            gradeVolume = volume;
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
            var grain = volume.profile.Add<FilmGrain>();
            grain.intensity.Override(.06f);
            grain.thickness.Override(.8f);
            var chromatic = volume.profile.Add<ChromaticAberration>();
            chromatic.intensity.Override(0f);
            var panini = volume.profile.Add<PaniniProjection>();
            panini.distance.Override(.12f);
            panini.cropToFit.Override(true);
            var whiteBalance = volume.profile.Add<WhiteBalance>();
            whiteBalance.temperature.Override(0f);
            whiteBalance.tint.Override(0f);
            QualitySettings.antiAliasing = 4;
            var motesObject = new GameObject("Golden dust motes");
            motesObject.AddComponent<AmbientMotes>().Initialize(55);
        }

        private void CreatePlayer()
        {
            var go = new GameObject("Player — wheat farm first person");
            go.transform.position = new Vector3(0f, 0f, -7.5f);
            // Frame the nearby barn on the left while still facing the open field.
            go.transform.rotation = Quaternion.Euler(0f, -12f, 0f);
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
            camera.farClipPlane = 600f; // hills ring out to ~550 m and clouds to ~430 m
            camera.allowHDR = true;
            camera.allowMSAA = true;
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            player = go.AddComponent<FirstPersonController>();
            player.Initialize(this, camera);
            player.SetToolLevel(save.toolLevel);
            cameraObject.AddComponent<AudioListener>();
        }
    }
}
