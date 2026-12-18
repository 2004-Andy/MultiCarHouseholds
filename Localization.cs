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
        public const string StatsClickRefresh = "MultiCarHouseholds.Stats.ClickRefresh";
        public const string StatsNoCity = "MultiCarHouseholds.Stats.NoCity";
        public const string StatsError = "MultiCarHouseholds.Stats.Error";
        public const string StatsSummaryFormat = "MultiCarHouseholds.Stats.SummaryFormat";
        public const string StatsDistributionFormat = "MultiCarHouseholds.Stats.DistributionFormat";
        public const string StatsSessionWithPriceFormat = "MultiCarHouseholds.Stats.SessionWithPriceFormat";
        public const string StatsSessionNoPriceFormat = "MultiCarHouseholds.Stats.SessionNoPriceFormat";

        public const string SearchIdle = "MultiCarHouseholds.Search.Idle";
        public const string SearchNoCity = "MultiCarHouseholds.Search.NoCity";
        public const string SearchNotFoundFormat = "MultiCarHouseholds.Search.NotFoundFormat";
        public const string SearchFoundFormat = "MultiCarHouseholds.Search.FoundFormat";
        public const string SearchViewHintValue = "MultiCarHouseholds.Search.ViewHintValue";
        public const string SearchError = "MultiCarHouseholds.Search.Error";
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

                { m_Setting.GetOptionGroupLocaleID(Settings.kGeneralGroup), Get("Group.General") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kPresetsGroup), Get("Group.Presets") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kDiagnosticsGroup), Get("Group.Diagnostics") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kDemandGroup), Get("Group.Demand") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kVehicleGroup), Get("Group.Vehicle") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kEconomyGroup), Get("Group.Economy") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kSellingGroup), Get("Group.Selling") },
                { m_Setting.GetOptionGroupLocaleID(Settings.kPacingGroup), Get("Group.Pacing") },

                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.Enabled)), Get("Option.Enabled.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.Enabled)), Get("Option.Enabled.Desc") },

                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.PresetUS)), Get("Option.PresetUS.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.PresetUS)), Get("Option.PresetUS.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.PresetEU)), Get("Option.PresetEU.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.PresetEU)), Get("Option.PresetEU.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.PresetMax)), Get("Option.PresetMax.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.PresetMax)), Get("Option.PresetMax.Desc") },

                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.StatsSummary)), Get("Option.StatsSummary.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.StatsSummary)), Get("Option.StatsSummary.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.StatsDistribution)), Get("Option.StatsDistribution.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.StatsDistribution)), Get("Option.StatsDistribution.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.StatsSession)), Get("Option.StatsSession.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.StatsSession)), Get("Option.StatsSession.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.DiagnosticsStatus)), Get("Option.DiagnosticsStatus.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.DiagnosticsStatus)), Get("Option.DiagnosticsStatus.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SearchViewHint)), Get("Option.SearchViewHint.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SearchViewHint)), Get("Option.SearchViewHint.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.RefreshStats)), Get("Option.RefreshStats.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.RefreshStats)), Get("Option.RefreshStats.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SelectFamily2Plus)), Get("Option.SelectFamily2Plus.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SelectFamily2Plus)), Get("Option.SelectFamily2Plus.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SelectFamily3Plus)), Get("Option.SelectFamily3Plus.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SelectFamily3Plus)), Get("Option.SelectFamily3Plus.Desc") },

                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.IncludeTeens)), Get("Option.IncludeTeens.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.IncludeTeens)), Get("Option.IncludeTeens.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.FirstCarChance)), Get("Option.FirstCarChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.FirstCarChance)), Get("Option.FirstCarChance.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SecondCarChance)), Get("Option.SecondCarChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SecondCarChance)), Get("Option.SecondCarChance.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.ThirdPlusCarChance)), Get("Option.ThirdPlusCarChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.ThirdPlusCarChance)), Get("Option.ThirdPlusCarChance.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.ExtraCarChance)), Get("Option.ExtraCarChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.ExtraCarChance)), Get("Option.ExtraCarChance.Desc") },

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

                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.PricePercent)), Get("Option.PricePercent.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.PricePercent)), Get("Option.PricePercent.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.MinMoneyReserve)), Get("Option.MinMoneyReserve.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.MinMoneyReserve)), Get("Option.MinMoneyReserve.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.UseLocalDealers)), Get("Option.UseLocalDealers.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.UseLocalDealers)), Get("Option.UseLocalDealers.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.AllowExternalImport)), Get("Option.AllowExternalImport.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.AllowExternalImport)), Get("Option.AllowExternalImport.Desc") },

                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SellSurplusChance)), Get("Option.SellSurplusChance.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SellSurplusChance)), Get("Option.SellSurplusChance.Desc") },
                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.SellRefundPercent)), Get("Option.SellRefundPercent.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.SellRefundPercent)), Get("Option.SellRefundPercent.Desc") },

                { m_Setting.GetOptionLabelLocaleID(nameof(Settings.MaxSpawnsPerCycle)), Get("Option.MaxSpawnsPerCycle.Label") },
                { m_Setting.GetOptionDescLocaleID(nameof(Settings.MaxSpawnsPerCycle)), Get("Option.MaxSpawnsPerCycle.Desc") },

                { LocaleKeys.StatsClickRefresh, Get("Stats.ClickRefresh") },
                { LocaleKeys.StatsNoCity, Get("Stats.NoCity") },
                { LocaleKeys.StatsError, Get("Stats.Error") },
                { LocaleKeys.StatsSummaryFormat, Get("Stats.SummaryFormat") },
                { LocaleKeys.StatsDistributionFormat, Get("Stats.DistributionFormat") },
                { LocaleKeys.StatsSessionWithPriceFormat, Get("Stats.SessionWithPriceFormat") },
                { LocaleKeys.StatsSessionNoPriceFormat, Get("Stats.SessionNoPriceFormat") },

                { LocaleKeys.SearchIdle, Get("Search.Idle") },
                { LocaleKeys.SearchNoCity, Get("Search.NoCity") },
                { LocaleKeys.SearchNotFoundFormat, Get("Search.NotFoundFormat") },
                { LocaleKeys.SearchFoundFormat, Get("Search.FoundFormat") },
                { LocaleKeys.SearchViewHintValue, Get("Search.ViewHintValue") },
                { LocaleKeys.SearchError, Get("Search.Error") }
            };
        }

        public void Unload() { }
    }
}
