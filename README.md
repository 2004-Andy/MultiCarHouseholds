# Multi-Car Households (Cities: Skylines II)

A lightweight, **100% save-safe** simulation mod for *Cities: Skylines II* that allows households to realistically own 2, 3, or more personal cars based on the number of drivers — without Harmony patches or custom save data.

## Why This Mod Exists

In vanilla *Cities: Skylines II*, even sprawling car-dependent suburbs stay stuck around **0.9–1.0 cars per household**, regardless of household size or wealth:

- **Vanilla demand stops at 1 car:** In `HouseholdBehaviorSystem`, a household checks whether it needs a first car, but never checks whether a 2nd or 3rd car is needed for a household with two or three driving-age cims — whether adults or teens.
- **Purchase bottlenecks:** Buying a car requires 50 units of `Resource.Vehicles` at once, which frequently gets capped or dropped when interacting with dealership stock and household budgets.
- **No rebalancing after life events:** Marriages, divorces, teens aging up, and children moving out do not naturally rebalance household car ownership.

## How It Works Under the Hood

- **Shared household car pool (vanilla behavior preserved):** This mod does **not** alter vanilla ownership assignment. Individual cims still do not own a dedicated personal vehicle — all cars belong to the household's shared pool, and any eligible household member can take whichever car is available.
- **Dealership transactions & home spawning:** When local dealerships are enabled, the mod deducts `Resource.Vehicles` from a local dealership's stock and pays it full market value (even when household discounts or free purchases are enabled). Rather than forcing cims to physically visit a dealership to pick up a second vehicle, the newly purchased car spawns directly at the household's home (`stopped: true`). The first time a household member needs a vehicle, they pull it out and drive straight from home.

## Key Features

- **Driver-Based Demand:** Independently configure chances for the 1st, 2nd, 3rd+ car, plus an optional spare car beyond driver count and a toggle for teen drivers.
- **Built-in Presets:** One-click setups for **US Suburb**, **Europe**, and **Max Cars** (100% chance per eligible driver, free purchases for households).
- **Vehicle Controller Compatible:** *Respect Vehicle Controller* mode lets Vehicle Controller manage model probabilities; *Built-in Profiles* mode balances sedans, pickups/SUVs, and optional 2-seaters on its own.
- **Local Dealership Integration:** Deducts `Resource.Vehicles` stock from local dealerships and pays them full market value, with an optional external import fallback when local stock is empty.
- **Gradual Surplus Selling:** Households can slowly sell unreserved parked cars after divorce, move-out, or death, with a configurable refund percentage.
- **Smooth Pacing:** Limits new purchases per update cycle so existing cities fill gradually without sudden traffic spikes.
- **Live City Stats & Family Finder:** View real-time car ownership distribution (`0 / 1 / 2 / 3+`) and select random 2+ or 3+ car households directly from the Options menu.
- **13 Languages Out of the Box:** Supports all 12 official game languages (Chinese Simplified & Traditional, English, French, German, Italian, Japanese, Korean, Polish, Portuguese (Brazilian), Russian, Spanish) plus Ukrainian (for community localization packs).

## Save Safety & Performance

- **100% Save-Safe:** Does **not** add custom `IComponentData`, buffers, or serialized systems to `.cok` save files. All spawned vehicles are standard vanilla `PersonalCar` entities created via `PersonalCarSelectData.CreateVehicle`. You can safely add or remove this mod at any time — previously bought cars remain and keep working in vanilla.
- **No Harmony Patches:** Runs as a standalone `GameSystemBase` alongside vanilla systems (does not disable or override vanilla Burst jobs).
- **Minimal CPU Overhead:** Runs once every 1,024 simulation frames and processes 1/16th of settled households per step via `UpdateFrame`. Note that having significantly more cars driving simultaneously in a large city will naturally increase traffic simulation and parking load.

## Transparency & Open Maintenance (MIT)

I'm not a professional C# developer. With AI assistance, I dug into `Game.dll` to find what limits vanilla car ownership, designed the rules and economy logic, built the codebase, and tested the mod extensively on an 83k-population city.

This project is released under the **MIT License**. I may update it when I play, or I may not — **anyone is completely free to fork, maintain, expand (for example, add an in-game UI panel), or publish a successor mod.** Credit for the original concept and code is appreciated per the MIT license.

## Building from Source

1. Install **.NET 8 SDK**.
2. Set `<GameDir>` in `MultiCarHouseholds.csproj` to your *Cities: Skylines II* installation folder.
3. Run:
   ```powershell
   dotnet build -c Release
   ```
4. The compiled `MultiCarHouseholds.dll` will be copied automatically to your game's local `Mods\MultiCarHouseholds\` folder.
