using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Colossal;
using Game.SceneFlow;

namespace MultiCarHouseholds
{
    public static class LocaleKeys
    {
        public const string PresetActiveUS = "MultiCarHouseholds.Preset.ActiveUS";
        public const string PresetActiveEU = "MultiCarHouseholds.Preset.ActiveEU";
        public const string PresetActiveMax = "MultiCarHouseholds.Preset.ActiveMax";
        public const string PresetActiveCustom = "MultiCarHouseholds.Preset.ActiveCustom";

        public const string StatsClickRefresh = "MultiCarHouseholds.Stats.ClickRefresh";
        public const string StatsNoCity = "MultiCarHouseholds.Stats.NoCity";
        public const string StatsError = "MultiCarHouseholds.Stats.Error";

        public const string SearchIdle = "MultiCarHouseholds.Search.Idle";
        public const string SearchNoCity = "MultiCarHouseholds.Search.NoCity";
        public const string SearchNotFoundFormat = "MultiCarHouseholds.Search.NotFoundFormat";
        public const string SearchFound = "MultiCarHouseholds.Search.Found";
        public const string SearchViewHintValue = "MultiCarHouseholds.Search.ViewHintValue";
        public const string SearchError = "MultiCarHouseholds.Search.Error";

        public const string DensityLow = "MultiCarHouseholds.Density.Low";
        public const string DensityMedium = "MultiCarHouseholds.Density.Medium";
        public const string DensityHigh = "MultiCarHouseholds.Density.High";
    }

    public static class LocalizationLoader
    {
        private const string kResourcePrefix = "MultiCarHouseholds.L10n.";
        private const string kResourceSuffix = ".json";

        public static void RegisterAll(Settings setting)
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            string[] resources = assembly.GetManifestResourceNames();

            Dictionary<string, Dictionary<string, string>> loaded = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

            foreach (string resName in resources)
            {
                if (!resName.StartsWith(kResourcePrefix, StringComparison.OrdinalIgnoreCase)
                    || !resName.EndsWith(kResourceSuffix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string localeId = resName.Substring(
                    kResourcePrefix.Length,
                    resName.Length - kResourcePrefix.Length - kResourceSuffix.Length);

                try
                {
                    using Stream stream = assembly.GetManifestResourceStream(resName);
                    if (stream == null)
                    {
                        continue;
                    }

                    using StreamReader reader = new StreamReader(stream, Encoding.UTF8);
                    string json = reader.ReadToEnd();
                    loaded[localeId] = ParseFlatJsonObject(json);
                }
                catch (Exception ex)
                {
                    Mod.Log.Error(ex, $"Failed to parse embedded localization resource '{resName}'.");
                }
            }

            loaded.TryGetValue("en-US", out Dictionary<string, string> fallback);
            fallback ??= new Dictionary<string, string>();

            int count = 0;
            foreach (KeyValuePair<string, Dictionary<string, string>> kv in loaded)
            {
                GameManager.instance.localizationManager.AddSource(
                    kv.Key,
                    new JsonLocaleSource(setting, kv.Value, fallback));
                count++;
            }

            Mod.Log.Info($"MultiCarHouseholds: registered {count} embedded localization(s).");
        }

        private static Dictionary<string, string> ParseFlatJsonObject(string json)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(json))
            {
                return result;
            }

            int pos = 0;
            int len = json.Length;

            SkipWhitespace(json, ref pos, len);
            if (pos >= len || json[pos] != '{')
            {
                return result;
            }

            pos++; // skip '{'

            while (pos < len)
            {
                SkipWhitespace(json, ref pos, len);
                if (pos >= len || json[pos] == '}')
                {
                    break;
                }

                if (json[pos] == ',')
                {
                    pos++;
                    continue;
                }

                string key = ReadJsonString(json, ref pos, len);
                SkipWhitespace(json, ref pos, len);
                if (pos >= len || json[pos] != ':')
                {
                    break;
                }

                pos++; // skip ':'
                SkipWhitespace(json, ref pos, len);
                string value = ReadJsonString(json, ref pos, len);

                if (key != null && value != null)
                {
                    result[key] = value;
                }
            }

            return result;
        }

        private static void SkipWhitespace(string s, ref int pos, int len)
        {
            while (pos < len && char.IsWhiteSpace(s[pos]))
            {
                pos++;
            }
        }

        private static string ReadJsonString(string s, ref int pos, int len)
        {
            if (pos >= len || s[pos] != '"')
            {
                return null;
            }

            pos++; // skip opening '"'
            StringBuilder sb = new StringBuilder();

            while (pos < len)
            {
                char c = s[pos++];
                if (c == '"')
                {
                    return sb.ToString();
                }

                if (c == '\\' && pos < len)
                {
                    char esc = s[pos++];
                    switch (esc)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (pos + 4 <= len)
                            {
                                string hex = s.Substring(pos, 4);
                                if (int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code))
                                {
                                    sb.Append((char)code);
                                }
                                pos += 4;
                            }
                            break;
                        default:
                            sb.Append(esc);
                            break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }

            return sb.ToString();
        }
    }

    public sealed class JsonLocaleSource : IDictionarySource
    {
        private readonly Settings m_Setting;
        private readonly Dictionary<string, string> m_Data;
        private readonly Dictionary<string, string> m_Fallback;

        public JsonLocaleSource(Settings setting, Dictionary<string, string> data, Dictionary<string, string> fallback)
        {
            m_Setting = setting;
            m_Data = data;
            m_Fallback = fallback;
        }

        private string Get(string key)
        {
            if (m_Data.TryGetValue(key, out string val) && !string.IsNullOrEmpty(val))
            {
                return val;
            }

            if (m_Fallback.TryGetValue(key, out string fb) && !string.IsNullOrEmpty(fb))
            {
                return fb;
            }

            return key;
        }

        public IEnumerable<KeyValuePair<string, string>> ReadEntries(IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            return new Dictionary<string, string>
            {
                { m_Setting.GetSettingsLocaleID(), Get("SettingsTitle") },

                // Tabs
                { m_Setting.GetOptionTabLocaleID(Settings.kOwnershipTab), Get("Tab.Ownership") },
                { m_Setting.GetOptionTabLocaleID(Settings.kSimulationTab), Get("Tab.Simulation") },
                { m_Setting.GetOptionTabLocaleID(Settings.kDiagnosticsTab), Get("Tab.Diagnostics") },

                // Groups
                { m_Setting.GetOptionGroupLocaleID(Settings.kGeneralGroup), Get("Group.General") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kPresetsGroup), Get("Group.Presets") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kDriversGroup), Get("Group.Drivers") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kLowDensityGroup), Get("Group.LowDensity") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kMediumDensityGroup), Get("Group.MediumDensity") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kHighDensityGroup), Get("Group.HighDensity") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kVehicleGroup), Get("Group.Vehicle") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kEconomyGroup), Get("Group.Economy") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kPacingGroup), Get("Group.Pacing") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kCityStatsGroup), Get("Group.CityStats") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kDistributionGroup), Get("Group.Distribution") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kSessionGroup), Get("Group.Session") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kInspectorGroup), Get("Group.Inspector") },

                // Tab 1: General & Presets
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.Enabled)), Get("Option.Enabled.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.Enabled)), Get("Option.Enabled.Desc") },

                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.ActivePresetStatus)), Get("Option.ActivePresetStatus.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.ActivePresetStatus)), Get("Option.ActivePresetStatus.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.PresetUS)), Get("Option.PresetUS.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.PresetUS)), Get("Option.PresetUS.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.PresetEU)), Get("Option.PresetEU.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.PresetEU)), Get("Option.PresetEU.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.PresetMax)), Get("Option.PresetMax.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.PresetMax)), Get("Option.PresetMax.Desc") },

                // Tab 1: Drivers & Surplus
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.IncludeTeens)), Get("Option.IncludeTeens.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.IncludeTeens)), Get("Option.IncludeTeens.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.ExtraCarChance)), Get("Option.ExtraCarChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.ExtraCarChance)), Get("Option.ExtraCarChance.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SellSurplusChance)), Get("Option.SellSurplusChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SellSurplusChance)), Get("Option.SellSurplusChance.Desc") },

                // Tab 1: Low / Medium / High Density (shared clean labels & descriptions per slot)
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.FirstCarChance)), Get("Option.FirstCarChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.FirstCarChance)), Get("Option.FirstCarChance.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SecondCarChance)), Get("Option.SecondCarChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SecondCarChance)), Get("Option.SecondCarChance.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.ThirdPlusCarChance)), Get("Option.ThirdPlusCarChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.ThirdPlusCarChance)), Get("Option.ThirdPlusCarChance.Desc") },

                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.MediumFirstCarChance)), Get("Option.FirstCarChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.MediumFirstCarChance)), Get("Option.FirstCarChance.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.MediumSecondCarChance)), Get("Option.SecondCarChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.MediumSecondCarChance)), Get("Option.SecondCarChance.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.MediumThirdPlusCarChance)), Get("Option.ThirdPlusCarChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.MediumThirdPlusCarChance)), Get("Option.ThirdPlusCarChance.Desc") },

                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.HighFirstCarChance)), Get("Option.FirstCarChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.HighFirstCarChance)), Get("Option.FirstCarChance.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.HighSecondCarChance)), Get("Option.SecondCarChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.HighSecondCarChance)), Get("Option.SecondCarChance.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.HighThirdPlusCarChance)), Get("Option.ThirdPlusCarChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.HighThirdPlusCarChance)), Get("Option.ThirdPlusCarChance.Desc") },

                // Tab 2: Vehicle Models
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SelectionMode)), Get("Option.SelectionMode.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SelectionMode)), Get("Option.SelectionMode.Desc") },
                { m_Setting.GetEnumValueLocaleID(VehicleSelectionMode.RespectVehicleController), Get("Enum.RespectVehicleController") },
                { m_Setting.GetEnumValueLocaleID(VehicleSelectionMode.BuiltInProfiles), Get("Enum.BuiltInProfiles") },

                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.MinPassengersVC)), Get("Option.MinPassengersVC.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.MinPassengersVC)), Get("Option.MinPassengersVC.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.LargeVehicleChance)), Get("Option.LargeVehicleChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.LargeVehicleChance)), Get("Option.LargeVehicleChance.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.AllowTwoSeaters)), Get("Option.AllowTwoSeaters.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.AllowTwoSeaters)), Get("Option.AllowTwoSeaters.Desc") },

                // Tab 2: Economy & Pacing
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.PricePercent)), Get("Option.PricePercent.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.PricePercent)), Get("Option.PricePercent.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.MinMoneyReserve)), Get("Option.MinMoneyReserve.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.MinMoneyReserve)), Get("Option.MinMoneyReserve.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SellRefundPercent)), Get("Option.SellRefundPercent.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SellRefundPercent)), Get("Option.SellRefundPercent.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.UseLocalDealers)), Get("Option.UseLocalDealers.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.UseLocalDealers)), Get("Option.UseLocalDealers.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.AllowExternalImport)), Get("Option.AllowExternalImport.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.AllowExternalImport)), Get("Option.AllowExternalImport.Desc") },

                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.MaxSpawnsPerCycle)), Get("Option.MaxSpawnsPerCycle.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.MaxSpawnsPerCycle)), Get("Option.MaxSpawnsPerCycle.Desc") },

                // Tab 3: Statistics & Inspector
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.StatsStatus)), Get("Option.StatsStatus.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.StatsStatus)), Get("Option.StatsStatus.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.StatsHouseholds)), Get("Option.StatsHouseholds.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.StatsHouseholds)), Get("Option.StatsHouseholds.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.StatsTotalCars)), Get("Option.StatsTotalCars.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.StatsTotalCars)), Get("Option.StatsTotalCars.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.StatsAverageCars)), Get("Option.StatsAverageCars.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.StatsAverageCars)), Get("Option.StatsAverageCars.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.RefreshStats)), Get("Option.RefreshStats.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.RefreshStats)), Get("Option.RefreshStats.Desc") },

                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.StatsCars0)), Get("Option.StatsCars0.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.StatsCars0)), Get("Option.StatsCars0.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.StatsCars1)), Get("Option.StatsCars1.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.StatsCars1)), Get("Option.StatsCars1.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.StatsCars2)), Get("Option.StatsCars2.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.StatsCars2)), Get("Option.StatsCars2.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.StatsCars3Plus)), Get("Option.StatsCars3Plus.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.StatsCars3Plus)), Get("Option.StatsCars3Plus.Desc") },

                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.StatsSessionFlow)), Get("Option.StatsSessionFlow.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.StatsSessionFlow)), Get("Option.StatsSessionFlow.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.StatsMarketPrice)), Get("Option.StatsMarketPrice.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.StatsMarketPrice)), Get("Option.StatsMarketPrice.Desc") },

                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SelectFamily2Plus)), Get("Option.SelectFamily2Plus.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SelectFamily2Plus)), Get("Option.SelectFamily2Plus.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SelectFamily3Plus)), Get("Option.SelectFamily3Plus.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SelectFamily3Plus)), Get("Option.SelectFamily3Plus.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.DiagnosticsStatus)), Get("Option.DiagnosticsStatus.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.DiagnosticsStatus)), Get("Option.DiagnosticsStatus.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SearchDrivers)), Get("Option.SearchDrivers.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SearchDrivers)), Get("Option.SearchDrivers.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SearchCars)), Get("Option.SearchCars.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SearchCars)), Get("Option.SearchCars.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SearchOnRoad)), Get("Option.SearchOnRoad.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SearchOnRoad)), Get("Option.SearchOnRoad.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SearchBuildingDensity)), Get("Option.SearchBuildingDensity.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SearchBuildingDensity)), Get("Option.SearchBuildingDensity.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SearchViewHint)), Get("Option.SearchViewHint.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SearchViewHint)), Get("Option.SearchViewHint.Desc") },

                // Dynamic values
                { LocaleKeys.PresetActiveUS, Get("Option.PresetUS.Label") },
                { LocaleKeys.PresetActiveEU, Get("Option.PresetEU.Label") },
                { LocaleKeys.PresetActiveMax, Get("Option.PresetMax.Label") },
                { LocaleKeys.PresetActiveCustom, Get("Preset.Custom") },

                { LocaleKeys.StatsClickRefresh, Get("Stats.ClickRefresh") },
                { LocaleKeys.StatsNoCity, Get("Stats.NoCity") },
                { LocaleKeys.StatsError, Get("Stats.Error") },

                { LocaleKeys.SearchIdle, Get("Search.Idle") },
                { LocaleKeys.SearchNoCity, Get("Search.NoCity") },
                { LocaleKeys.SearchNotFoundFormat, Get("Search.NotFoundFormat") },
                { LocaleKeys.SearchFound, Get("Search.Found") },
                { LocaleKeys.SearchViewHintValue, Get("Search.ViewHintValue") },
                { LocaleKeys.SearchError, Get("Search.Error") },

                { LocaleKeys.DensityLow, Get("Density.Low") },
                { LocaleKeys.DensityMedium, Get("Density.Medium") },
                { LocaleKeys.DensityHigh, Get("Density.High") }
            };
        }

        public void Unload() { }
    }
}
