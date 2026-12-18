using Colossal.IO.AssetDatabase;
using Game.Modding;
using Game.Settings;

namespace MultiCarHouseholds
{
    public enum VehicleSelectionMode
    {
        RespectVehicleController = 0,
        BuiltInProfiles = 1
    }

    [FileLocation("ModsSettings/MultiCarHouseholds/MultiCarHouseholds")]
    [SettingsUIGroupOrder(
        kGeneralGroup,
        kPresetsGroup,
        kDiagnosticsGroup,
        kDemandGroup,
        kVehicleGroup,
        kEconomyGroup,
        kSellingGroup,
        kPacingGroup)]
    [SettingsUIShowGroupName(
        kGeneralGroup,
        kPresetsGroup,
        kDiagnosticsGroup,
        kDemandGroup,
        kVehicleGroup,
        kEconomyGroup,
        kSellingGroup,
        kPacingGroup)]
    public sealed class Settings : ModSetting
    {
        public const string kGeneralGroup = "General";
        public const string kPresetsGroup = "Presets";
        public const string kDiagnosticsGroup = "Diagnostics";
        public const string kDemandGroup = "Demand";
        public const string kVehicleGroup = "Vehicle";
        public const string kEconomyGroup = "Economy";
        public const string kSellingGroup = "Selling";
        public const string kPacingGroup = "Pacing";

        public Settings(IMod mod) : base(mod)
        {
            SetDefaults();
        }

        // --- General ---

        [SettingsUISection(kGeneralGroup)]
        public bool Enabled { get; set; }

        // --- Presets ---

        [SettingsUIButton]
        [SettingsUIButtonGroup("Presets")]
        [SettingsUISection(kPresetsGroup)]
        public bool PresetUS
        {
            set
            {
                IncludeTeens = true;
                FirstCarChance = 98;
                SecondCarChance = 90;
                ThirdPlusCarChance = 75;
                ExtraCarChance = 0;
                LargeVehicleChance = 35;
                PricePercent = 50;
                MinMoneyReserve = 1500;
                UseLocalDealers = true;
                AllowExternalImport = true;
                SellSurplusChance = 25;
                SellRefundPercent = 50;
                MaxSpawnsPerCycle = 25;
                ApplyAndSave();
            }
        }

        [SettingsUIButton]
        [SettingsUIButtonGroup("Presets")]
        [SettingsUISection(kPresetsGroup)]
        public bool PresetEU
        {
            set
            {
                IncludeTeens = false;
                FirstCarChance = 75;
                SecondCarChance = 40;
                ThirdPlusCarChance = 15;
                ExtraCarChance = 0;
                LargeVehicleChance = 15;
                PricePercent = 100;
                MinMoneyReserve = 2500;
                UseLocalDealers = true;
                AllowExternalImport = true;
                SellSurplusChance = 50;
                SellRefundPercent = 50;
                MaxSpawnsPerCycle = 20;
                ApplyAndSave();
            }
        }

        [SettingsUIButton]
        [SettingsUIButtonGroup("Presets")]
        [SettingsUISection(kPresetsGroup)]
        public bool PresetMax
        {
            set
            {
                IncludeTeens = true;
                FirstCarChance = 100;
                SecondCarChance = 100;
                ThirdPlusCarChance = 100;
                ExtraCarChance = 0;
                LargeVehicleChance = 40;
                PricePercent = 0;
                MinMoneyReserve = 500;
                UseLocalDealers = true;
                AllowExternalImport = true;
                SellSurplusChance = 0;
                SellRefundPercent = 50;
                MaxSpawnsPerCycle = 30;
                ApplyAndSave();
            }
        }

        // --- Diagnostics & Live Stats ---

        [SettingsUISection(kDiagnosticsGroup)]
        public string StatsSummary => HouseholdCarOwnershipSystem.StatsSummary;

        [SettingsUISection(kDiagnosticsGroup)]
        public string StatsDistribution => HouseholdCarOwnershipSystem.StatsDistribution;

        [SettingsUISection(kDiagnosticsGroup)]
        public string StatsSession => HouseholdCarOwnershipSystem.StatsSession;

        [SettingsUISection(kDiagnosticsGroup)]
        public string DiagnosticsStatus => HouseholdCarOwnershipSystem.DiagnosticsStatus;

        [SettingsUISection(kDiagnosticsGroup)]
        [SettingsUIHideByCondition(typeof(Settings), nameof(IsSearchHintHidden))]
        public string SearchViewHint => HouseholdCarOwnershipSystem.SearchViewHint;

        public bool IsSearchHintHidden() => !HouseholdCarOwnershipSystem.HasSelectedHousehold;

        [SettingsUIButton]
        [SettingsUISection(kDiagnosticsGroup)]
        public bool RefreshStats
        {
            set => HouseholdCarOwnershipSystem.TriggerRefreshStats();
        }

        [SettingsUIButton]
        [SettingsUIButtonGroup("InspectFamilies")]
        [SettingsUISection(kDiagnosticsGroup)]
        public bool SelectFamily2Plus
        {
            set => HouseholdCarOwnershipSystem.TriggerSelectHousehold(2);
        }

        [SettingsUIButton]
        [SettingsUIButtonGroup("InspectFamilies")]
        [SettingsUISection(kDiagnosticsGroup)]
        public bool SelectFamily3Plus
        {
            set => HouseholdCarOwnershipSystem.TriggerSelectHousehold(3);
        }

        // --- Demand ---

        [SettingsUISection(kDemandGroup)]
        public bool IncludeTeens { get; set; }

        [SettingsUISection(kDemandGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int FirstCarChance { get; set; }

        [SettingsUISection(kDemandGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int SecondCarChance { get; set; }

        [SettingsUISection(kDemandGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int ThirdPlusCarChance { get; set; }

        [SettingsUISection(kDemandGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int ExtraCarChance { get; set; }

        // --- Vehicle Selection ---

        [SettingsUISection(kVehicleGroup)]
        public VehicleSelectionMode SelectionMode { get; set; }

        [SettingsUISection(kVehicleGroup)]
        [SettingsUIDisableByCondition(typeof(Settings), nameof(IsBuiltInMode))]
        [SettingsUISlider(min = 1, max = 5, step = 1, scalarMultiplier = 1, unit = "integer")]
        public int MinPassengersVC { get; set; }

        [SettingsUISection(kVehicleGroup)]
        [SettingsUIDisableByCondition(typeof(Settings), nameof(IsVCMode))]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int LargeVehicleChance { get; set; }

        [SettingsUISection(kVehicleGroup)]
        [SettingsUIDisableByCondition(typeof(Settings), nameof(IsVCMode))]
        public bool AllowTwoSeaters { get; set; }

        public bool IsBuiltInMode() => SelectionMode == VehicleSelectionMode.BuiltInProfiles;
        public bool IsVCMode() => SelectionMode == VehicleSelectionMode.RespectVehicleController;

        // --- Economy ---

        [SettingsUISection(kEconomyGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int PricePercent { get; set; }

        [SettingsUISection(kEconomyGroup)]
        [SettingsUIDisableByCondition(typeof(Settings), nameof(IsFreeMode))]
        [SettingsUISlider(min = 0, max = 10000, step = 250, scalarMultiplier = 1, unit = "integer")]
        public int MinMoneyReserve { get; set; }

        [SettingsUISection(kEconomyGroup)]
        public bool UseLocalDealers { get; set; }

        [SettingsUISection(kEconomyGroup)]
        [SettingsUIDisableByCondition(typeof(Settings), nameof(IsDealersDisabled))]
        public bool AllowExternalImport { get; set; }

        public bool IsFreeMode() => PricePercent <= 0;
        public bool IsDealersDisabled() => !UseLocalDealers;

        // --- Selling ---

        [SettingsUISection(kSellingGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 5, scalarMultiplier = 1, unit = "percentage")]
        public int SellSurplusChance { get; set; }

        [SettingsUISection(kSellingGroup)]
        [SettingsUIDisableByCondition(typeof(Settings), nameof(IsSellingDisabled))]
        [SettingsUISlider(min = 0, max = 100, step = 5, scalarMultiplier = 1, unit = "percentage")]
        public int SellRefundPercent { get; set; }

        public bool IsSellingDisabled() => SellSurplusChance <= 0;

        // --- Pacing ---

        [SettingsUISection(kPacingGroup)]
        [SettingsUISlider(min = 5, max = 100, step = 5, scalarMultiplier = 1, unit = "integer")]
        public int MaxSpawnsPerCycle { get; set; }

        public override void SetDefaults()
        {
            Enabled = true;
            IncludeTeens = true;
            FirstCarChance = 98;
            SecondCarChance = 90;
            ThirdPlusCarChance = 75;
            ExtraCarChance = 0;
            SelectionMode = VehicleSelectionMode.RespectVehicleController;
            MinPassengersVC = 4;
            LargeVehicleChance = 35;
            AllowTwoSeaters = false;
            PricePercent = 50;
            MinMoneyReserve = 1500;
            UseLocalDealers = true;
            AllowExternalImport = true;
            SellSurplusChance = 25;
            SellRefundPercent = 50;
            MaxSpawnsPerCycle = 25;
        }
    }
}
