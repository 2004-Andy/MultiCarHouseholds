**Multi-Car Households** is a lightweight, **save-safe** simulation mod that lets households own 2, 3, or more personal cars based on their actual number of drivers and housing density — without Harmony patches or custom save data.

**Why This Mod Exists**

In vanilla *Cities: Skylines II*, even wealthy, car-dependent suburbs stay stuck around **0.9–1.0 cars per household**. Vanilla probabilities and budget limits make buying even a 1st car unusually difficult — most cars in your city arrive with move-ins from outside rather than being bought locally. Buying a 2nd or 3rd car for a household is practically nonexistent.

**How It Works**

* **Shared household car pool (vanilla behavior preserved):** This mod does **not** change how *Cities: Skylines II* assigns vehicles to cims. Individual cims still do not own a dedicated personal car — all vehicles belong to the household's shared pool, and any driving-age member can take any available car. Having 2–3 cars simply means family members can finally drive separately at the same time.
* **Buying &; spawning:** When a household buys a car, the mod can process the transaction through local dealerships — deducting Vehicles from their stock and paying them full market value. To avoid forcing cims into waves of unnecessary simultaneous trips to dealerships and adding extra CPU load, the mod does not spawn cars at dealerships. Instead, the car spawns assigned directly to the household, and on their first trip a family member drives it straight out from home.

**Key Features**

* **Driver-Based Demand:** Separate 1st, 2nd, and 3rd+ car ownership chances for Low, Medium, and High residential densities (using the game's native zone density classification), an optional spare car beyond driver count, and a toggle for teen drivers.
* **One-Click Presets:** **US Suburb**, **Europe**, and **Max Cars** — all tuned for housing density, with an *Active Profile* indicator in the settings menu.
* **Vehicle Controller Compatible:** Choose *Respect Vehicle Controller* to let Vehicle Controller manage model probabilities, or *Built-in Profiles* to balance sedans, pickups/SUVs, and optional 2-seaters.
* **Economy &; Local Dealerships:** Adjustable household purchase price (from free up to 100% of market value) and cash reserve protection. Local dealerships always receive full market value for sold stock, with an optional external import fallback when dealerships are empty.
* **Gradual Surplus Selling:** Households can gradually sell unused parked cars after divorce, move-out, death, moving to denser housing, or lowering settings, with a configurable refund percentage. A household's sole 1st car is never sold.
* **Smooth Pacing:** Caps car updates per cycle so existing cities adjust gradually without sudden traffic spikes.
* **Live Stats &; Family Finder:** Clean 3-tab Options menu with city-wide car distribution (0 / 1 / 2 / 3+ with percentages) and a Household Inspector (including building density) to jump straight to 2+ or 3+ car families.
* **13 Languages Included:** Supports all 12 official game languages (Chinese Simplified &amp; Traditional, English, French, German, Italian, Japanese, Korean, Polish, Portuguese (Brazilian), Russian, Spanish) plus Ukrainian (for community localization packs).

**Save Safety, Performance &; Transparency**

* **100% Save-Safe:** Writes zero custom components or serialized data to .cok saves. All vehicles are standard vanilla cars created via PersonalCarSelectData.CreateVehicle. Safe to add or remove at any time — previously bought cars stay and keep working in vanilla.
* **No Harmony Patches:** Standalone GameSystemBase that runs once every 1,024 simulation frames and checks 1/16th of settled households per step. *(Note: more cars on the road will naturally increase traffic and parking demand.)*
* **Open Source (MIT) &; AI Transparency:** I'm not a professional C# developer. With AI assistance, I dug into Game.dll to find what limits vanilla car ownership, designed the rules and economy logic, built the codebase, and tested the mod extensively on an 83k-population city. Released under the **MIT License** on GitHub — any modder is welcome to fork, maintain, or expand it (for example, by adding an in-game UI panel).

*If you enjoy Multi-Car Households, leaving a like on its Paradox Mods page really helps more players discover it — and feedback is always welcome!*

## Building from Source

1. Install **.NET 8 SDK**.
2. Set `<GameDir>` in `MultiCarHouseholds.csproj` to your *Cities: Skylines II* installation folder.
3. Run:
   ```powershell
   dotnet build -c Release
   ```
4. The compiled `MultiCarHouseholds.dll` will be copied automatically to your game's local `Mods\MultiCarHouseholds\` folder.
