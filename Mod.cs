using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Modding;

namespace MultiCarHouseholds
{
    public sealed class Mod : IMod
    {
        public static ILog Log { get; } = LogManager.GetLogger(nameof(MultiCarHouseholds)).SetShowsErrorsInUI(false);
        public static Settings Settings { get; private set; }

        public void OnLoad(UpdateSystem updateSystem)
        {
            Log.Info("MultiCarHouseholds: OnLoad started.");

            Settings = new Settings(this);
            Settings.RegisterInOptionsUI();

            LocalizationLoader.RegisterAll(Settings);

            AssetDatabase.global.LoadSettings(nameof(MultiCarHouseholds), Settings, new Settings(this));

            updateSystem.UpdateAt<HouseholdCarOwnershipSystem>(SystemUpdatePhase.GameSimulation);

            Log.Info("MultiCarHouseholds: loaded and system registered.");
        }

        public void OnDispose()
        {
            Log.Info("MultiCarHouseholds: OnDispose.");

            if (Settings != null)
            {
                Settings.UnregisterInOptionsUI();
                Settings = null;
            }
        }
    }
}
