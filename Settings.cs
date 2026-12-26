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
    [SettingsUITabOrder(
        kOwnershipTab,
        kSimulationTab,
        kDiagnosticsTab)]
    [SettingsUIGroupOrder(
        kGeneralGroup,
        kPresetsGroup,
        kDriversGroup,
        kLowDensityGroup,
        kMediumDensityGroup,
        kHighDensityGroup,
        kVehicleGroup,
        kEconomyGroup,
        kPacingGroup,
        kCityStatsGroup,
        kDistributionGroup,
        kSessionGroup,
        kInspectorGroup)]
    [SettingsUIShowGroupName(
        kGeneralGroup,
        kPresetsGroup,
        kDriversGroup,
        kLowDensityGroup,
        kMediumDensityGroup,
        kHighDensityGroup,
        kVehicleGroup,
        kEconomyGroup,
        kPacingGroup,
        kCityStatsGroup,
        kDistributionGroup,
        kSessionGroup,
        kInspectorGroup)]
    public sealed class Settings : ModSetting
    {
        // Tabs
        public const string kOwnershipTab = "Ownership";
        public const string kSimulationTab = "Simulation";
        public const string kDiagnosticsTab = "Diagnostics";

        // Tab 1: Ownership groups
        public const string kGeneralGroup = "General";
        public const string kPresetsGroup = "Presets";
        public const string kDriversGroup = "Drivers";
        public const string kLowDensityGroup = "LowDensity";
        public const string kMediumDensityGroup = "MediumDensity";
        public const string kHighDensityGroup = "HighDensity";

        // Tab 2: Simulation groups
        public const string kVehicleGroup = "Vehicle";
        public const string kEconomyGroup = "Economy";
        public const string kPacingGroup = "Pacing";

        // Tab 3: Diagnostics groups
        public const string kCityStatsGroup = "CityStats";
        public const string kDistributionGroup = "Distribution";
        public const string kSessionGroup = "Session";
        public const string kInspectorGroup = "Inspector";

        public Settings(IMod mod) : base(mod)
        {
            SetDefaults();
        }

        // ============================================================
        // TAB 1: CAR OWNERSHIP
        // ============================================================

        // --- General ---

        [SettingsUISection(kOwnershipTab, kGeneralGroup)]
        public bool Enabled { get; set; }

        // --- Presets ---

        [SettingsUISection(kOwnershipTab, kPresetsGroup)]
        public string ActivePresetStatus
        {
            get
            {
                if (MatchesPresetUS())
                {
                    return HouseholdCarOwnershipSystem.Loc(LocaleKeys.PresetActiveUS, "US Suburb");
                }
                if (MatchesPresetEU())
                {
                    return HouseholdCarOwnershipSystem.Loc(LocaleKeys.PresetActiveEU, "Europe");
                }
                if (MatchesPresetMax())
                {
                    return HouseholdCarOwnershipSystem.Loc(LocaleKeys.PresetActiveMax, "Max Cars");
                }
                return HouseholdCarOwnershipSystem.Loc(LocaleKeys.PresetActiveCustom, "Custom");
            }
        }

        [SettingsUIButton]
        [SettingsUIButtonGroup("Presets")]
        [SettingsUISection(kOwnershipTab, kPresetsGroup)]
        public bool PresetUS
        {
            set
            {
                IncludeTeens = true;
                FirstCarChance = 97;
                SecondCarChance = 92;
                ThirdPlusCarChance = 75;
                MediumFirstCarChance = 85;
                MediumSecondCarChance = 50;
                MediumThirdPlusCarChance = 35;
                HighFirstCarChance = 75;
                HighSecondCarChance = 30;
                HighThirdPlusCarChance = 20;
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
        [SettingsUISection(kOwnershipTab, kPresetsGroup)]
        public bool PresetEU
        {
            set
            {
                IncludeTeens = false;
                FirstCarChance = 82;
                SecondCarChance = 75;
                ThirdPlusCarChance = 25;
                MediumFirstCarChance = 80;
                MediumSecondCarChance = 60;
                MediumThirdPlusCarChance = 20;
                HighFirstCarChance = 65;
                HighSecondCarChance = 38;
                HighThirdPlusCarChance = 12;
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
        [SettingsUISection(kOwnershipTab, kPresetsGroup)]
        public bool PresetMax
        {
            set
            {
                IncludeTeens = true;
                FirstCarChance = 100;
                SecondCarChance = 100;
                ThirdPlusCarChance = 100;
                MediumFirstCarChance = 100;
                MediumSecondCarChance = 100;
                MediumThirdPlusCarChance = 100;
                HighFirstCarChance = 100;
                HighSecondCarChance = 100;
                HighThirdPlusCarChance = 100;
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

        // --- Drivers & Surplus ---

        [SettingsUISection(kOwnershipTab, kDriversGroup)]
        public bool IncludeTeens { get; set; }

        [SettingsUISection(kOwnershipTab, kDriversGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int ExtraCarChance { get; set; }

        [SettingsUISection(kOwnershipTab, kDriversGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 5, scalarMultiplier = 1, unit = "percentage")]
        public int SellSurplusChance { get; set; }

        // --- Low Density (property names preserved from v1.0.0 for seamless settings migration) ---

        [SettingsUISection(kOwnershipTab, kLowDensityGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int FirstCarChance { get; set; }

        [SettingsUISection(kOwnershipTab, kLowDensityGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int SecondCarChance { get; set; }

        [SettingsUISection(kOwnershipTab, kLowDensityGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int ThirdPlusCarChance { get; set; }

        // --- Medium Density ---

        [SettingsUISection(kOwnershipTab, kMediumDensityGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int MediumFirstCarChance { get; set; }

        [SettingsUISection(kOwnershipTab, kMediumDensityGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int MediumSecondCarChance { get; set; }

        [SettingsUISection(kOwnershipTab, kMediumDensityGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int MediumThirdPlusCarChance { get; set; }

        // --- High Density ---

        [SettingsUISection(kOwnershipTab, kHighDensityGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int HighFirstCarChance { get; set; }

        [SettingsUISection(kOwnershipTab, kHighDensityGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int HighSecondCarChance { get; set; }

        [SettingsUISection(kOwnershipTab, kHighDensityGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int HighThirdPlusCarChance { get; set; }

        // ============================================================
        // TAB 2: MODELS & ECONOMY
        // ============================================================

        // --- Vehicle Selection ---

        [SettingsUISection(kSimulationTab, kVehicleGroup)]
        public VehicleSelectionMode SelectionMode { get; set; }

        [SettingsUISection(kSimulationTab, kVehicleGroup)]
        [SettingsUIDisableByCondition(typeof(Settings), nameof(IsBuiltInMode))]
        [SettingsUISlider(min = 1, max = 5, step = 1, scalarMultiplier = 1, unit = "integer")]
        public int MinPassengersVC { get; set; }

        [SettingsUISection(kSimulationTab, kVehicleGroup)]
        [SettingsUIDisableByCondition(typeof(Settings), nameof(IsVCMode))]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int LargeVehicleChance { get; set; }

        [SettingsUISection(kSimulationTab, kVehicleGroup)]
        [SettingsUIDisableByCondition(typeof(Settings), nameof(IsVCMode))]
        public bool AllowTwoSeaters { get; set; }

        public bool IsBuiltInMode() => SelectionMode == VehicleSelectionMode.BuiltInProfiles;
        public bool IsVCMode() => SelectionMode == VehicleSelectionMode.RespectVehicleController;

        // --- Economy & Dealerships ---

        [SettingsUISection(kSimulationTab, kEconomyGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 1, scalarMultiplier = 1, unit = "percentage")]
        public int PricePercent { get; set; }

        [SettingsUISection(kSimulationTab, kEconomyGroup)]
        [SettingsUIDisableByCondition(typeof(Settings), nameof(IsFreeMode))]
        [SettingsUISlider(min = 0, max = 10000, step = 250, scalarMultiplier = 1, unit = "integer")]
        public int MinMoneyReserve { get; set; }

        [SettingsUISection(kSimulationTab, kEconomyGroup)]
        [SettingsUISlider(min = 0, max = 100, step = 5, scalarMultiplier = 1, unit = "percentage")]
        public int SellRefundPercent { get; set; }

        [SettingsUISection(kSimulationTab, kEconomyGroup)]
        public bool UseLocalDealers { get; set; }

        [SettingsUISection(kSimulationTab, kEconomyGroup)]
        [SettingsUIDisableByCondition(typeof(Settings), nameof(IsDealersDisabled))]
        public bool AllowExternalImport { get; set; }

        public bool IsFreeMode() => PricePercent <= 0;
        public bool IsDealersDisabled() => !UseLocalDealers;

        // --- Pacing ---

        [SettingsUISection(kSimulationTab, kPacingGroup)]
        [SettingsUISlider(min = 5, max = 100, step = 5, scalarMultiplier = 1, unit = "integer")]
        public int MaxSpawnsPerCycle { get; set; }

        // ============================================================
        // TAB 3: STATISTICS & SEARCH
        // ============================================================

        // --- City Overview ---

        [SettingsUISection(kDiagnosticsTab, kCityStatsGroup)]
        [SettingsUIHideByCondition(typeof(Settings), nameof(IsStatsReady))]
        public string StatsStatus => HouseholdCarOwnershipSystem.StatsStatus;

        [SettingsUISection(kDiagnosticsTab, kCityStatsGroup)]
        public string StatsHouseholds => HouseholdCarOwnershipSystem.StatsHouseholds;

        [SettingsUISection(kDiagnosticsTab, kCityStatsGroup)]
        public string StatsTotalCars => HouseholdCarOwnershipSystem.StatsTotalCars;

        [SettingsUISection(kDiagnosticsTab, kCityStatsGroup)]
        public string StatsAverageCars => HouseholdCarOwnershipSystem.StatsAverageCars;

        [SettingsUIButton]
        [SettingsUISection(kDiagnosticsTab, kCityStatsGroup)]
        public bool RefreshStats
        {
            set => HouseholdCarOwnershipSystem.TriggerRefreshStats();
        }

        public bool IsStatsReady() => HouseholdCarOwnershipSystem.IsStatsReady;

        // --- Distribution by Car Count ---

        [SettingsUISection(kDiagnosticsTab, kDistributionGroup)]
        public string StatsCars0 => HouseholdCarOwnershipSystem.StatsCars0;

        [SettingsUISection(kDiagnosticsTab, kDistributionGroup)]
        public string StatsCars1 => HouseholdCarOwnershipSystem.StatsCars1;

        [SettingsUISection(kDiagnosticsTab, kDistributionGroup)]
        public string StatsCars2 => HouseholdCarOwnershipSystem.StatsCars2;

        [SettingsUISection(kDiagnosticsTab, kDistributionGroup)]
        public string StatsCars3Plus => HouseholdCarOwnershipSystem.StatsCars3Plus;

        // --- Current Session ---

        [SettingsUISection(kDiagnosticsTab, kSessionGroup)]
        public string StatsSessionFlow => HouseholdCarOwnershipSystem.StatsSessionFlow;

        [SettingsUISection(kDiagnosticsTab, kSessionGroup)]
        public string StatsMarketPrice => HouseholdCarOwnershipSystem.StatsMarketPrice;

        // --- Household Inspector ---

        [SettingsUIButton]
        [SettingsUIButtonGroup("InspectFamilies")]
        [SettingsUISection(kDiagnosticsTab, kInspectorGroup)]
        public bool SelectFamily2Plus
        {
            set => HouseholdCarOwnershipSystem.TriggerSelectHousehold(2);
        }

        [SettingsUIButton]
        [SettingsUIButtonGroup("InspectFamilies")]
        [SettingsUISection(kDiagnosticsTab, kInspectorGroup)]
        public bool SelectFamily3Plus
        {
            set => HouseholdCarOwnershipSystem.TriggerSelectHousehold(3);
        }

        [SettingsUISection(kDiagnosticsTab, kInspectorGroup)]
        public string DiagnosticsStatus => HouseholdCarOwnershipSystem.DiagnosticsStatus;

        [SettingsUISection(kDiagnosticsTab, kInspectorGroup)]
        [SettingsUIHideByCondition(typeof(Settings), nameof(IsSearchHintHidden))]
        public string SearchDrivers => HouseholdCarOwnershipSystem.SearchDrivers;

        [SettingsUISection(kDiagnosticsTab, kInspectorGroup)]
        [SettingsUIHideByCondition(typeof(Settings), nameof(IsSearchHintHidden))]
        public string SearchCars => HouseholdCarOwnershipSystem.SearchCars;

        [SettingsUISection(kDiagnosticsTab, kInspectorGroup)]
        [SettingsUIHideByCondition(typeof(Settings), nameof(IsSearchHintHidden))]
        public string SearchOnRoad => HouseholdCarOwnershipSystem.SearchOnRoad;

        [SettingsUISection(kDiagnosticsTab, kInspectorGroup)]
        [SettingsUIHideByCondition(typeof(Settings), nameof(IsSearchHintHidden))]
        public string SearchBuildingDensity => HouseholdCarOwnershipSystem.SearchBuildingDensity;

        [SettingsUISection(kDiagnosticsTab, kInspectorGroup)]
        [SettingsUIHideByCondition(typeof(Settings), nameof(IsSearchHintHidden))]
        public string SearchViewHint => HouseholdCarOwnershipSystem.SearchViewHint;

        public bool IsSearchHintHidden() => !HouseholdCarOwnershipSystem.HasSelectedHousehold;

        // --- Preset Matching Helpers ---

        private bool MatchesPresetUS()
        {
            return IncludeTeens
                && FirstCarChance == 97
                && SecondCarChance == 92
                && ThirdPlusCarChance == 75
                && MediumFirstCarChance == 85
                && MediumSecondCarChance == 50
                && MediumThirdPlusCarChance == 35
                && HighFirstCarChance == 75
                && HighSecondCarChance == 30
                && HighThirdPlusCarChance == 20
                && ExtraCarChance == 0
                && LargeVehicleChance == 35
                && PricePercent == 50
                && MinMoneyReserve == 1500
                && UseLocalDealers
                && AllowExternalImport
                && SellSurplusChance == 25
                && SellRefundPercent == 50
                && MaxSpawnsPerCycle == 25;
        }

        private bool MatchesPresetEU()
        {
            return !IncludeTeens
                && FirstCarChance == 82
                && SecondCarChance == 75
                && ThirdPlusCarChance == 25
                && MediumFirstCarChance == 80
                && MediumSecondCarChance == 60
                && MediumThirdPlusCarChance == 20
                && HighFirstCarChance == 65
                && HighSecondCarChance == 38
                && HighThirdPlusCarChance == 12
                && ExtraCarChance == 0
                && LargeVehicleChance == 15
                && PricePercent == 100
                && MinMoneyReserve == 2500
                && UseLocalDealers
                && AllowExternalImport
                && SellSurplusChance == 50
                && SellRefundPercent == 50
                && MaxSpawnsPerCycle == 20;
        }

        private bool MatchesPresetMax()
        {
            return IncludeTeens
                && FirstCarChance == 100
                && SecondCarChance == 100
                && ThirdPlusCarChance == 100
                && MediumFirstCarChance == 100
                && MediumSecondCarChance == 100
                && MediumThirdPlusCarChance == 100
                && HighFirstCarChance == 100
                && HighSecondCarChance == 100
                && HighThirdPlusCarChance == 100
                && ExtraCarChance == 0
                && LargeVehicleChance == 40
                && PricePercent == 0
                && MinMoneyReserve == 500
                && UseLocalDealers
                && AllowExternalImport
                && SellSurplusChance == 0
                && SellRefundPercent == 50
                && MaxSpawnsPerCycle == 30;
        }

        public override void SetDefaults()
        {
            Enabled = true;
            IncludeTeens = true;
            FirstCarChance = 97;
            SecondCarChance = 92;
            ThirdPlusCarChance = 75;
            MediumFirstCarChance = 85;
            MediumSecondCarChance = 50;
            MediumThirdPlusCarChance = 35;
            HighFirstCarChance = 75;
            HighSecondCarChance = 30;
            HighThirdPlusCarChance = 20;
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
