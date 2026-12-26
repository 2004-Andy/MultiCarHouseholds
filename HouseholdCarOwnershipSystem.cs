using System;
using System.Collections.Generic;
using System.Globalization;
using Colossal.Serialization.Entities;
using Game;
using Game.Agents;
using Game.Buildings;
using Game.Citizens;
using Game.City;
using Game.Common;
using Game.Companies;
using Game.Economy;
using Game.Objects;
using Game.Prefabs;
using Game.SceneFlow;
using Game.Simulation;
using Game.Tools;
using Game.Vehicles;
using Game.Zones;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using PersonalCar = Game.Vehicles.PersonalCar;
using StorageCompany = Game.Companies.StorageCompany;

namespace MultiCarHouseholds
{
    public sealed class HouseholdCarOwnershipSystem : GameSystemBase
    {
        public const int kUpdatesPerDay = 16;

        private readonly struct DriverKey : IComparable<DriverKey>
        {
            public readonly short BirthDay;
            public readonly ushort PseudoRandom;

            public DriverKey(short birthDay, ushort pseudoRandom)
            {
                BirthDay = birthDay;
                PseudoRandom = pseudoRandom;
            }

            public int CompareTo(DriverKey other)
            {
                int cmp = BirthDay.CompareTo(other.BirthDay);
                return cmp != 0 ? cmp : PseudoRandom.CompareTo(other.PseudoRandom);
            }
        }

        private enum StatsState
        {
            NotLoaded,
            NoCity,
            Ready,
            Error
        }

        private enum SearchState
        {
            Idle,
            NoCity,
            NotFound,
            Found,
            Error
        }

        private static StatsState s_StatsState = StatsState.NotLoaded;
        private static int s_Settled;
        private static int s_TotalCars;
        private static int s_C0;
        private static int s_C1;
        private static int s_C2;
        private static int s_C3Plus;
        private static int s_TotalSessionBought;
        private static int s_TotalSessionSold;
        private static int s_LastBaseCarPrice;

        private static SearchState s_SearchState = SearchState.Idle;
        private static int s_SearchMinCars;
        private static int s_SearchDrivers;
        private static int s_SearchCars;
        private static int s_SearchOnRoad;
        private static ZoneDensity s_SearchDensity = ZoneDensity.Low;

        public static bool IsStatsReady => s_StatsState == StatsState.Ready;
        public static bool HasSelectedHousehold => s_SearchState == SearchState.Found;

        public static string StatsStatus
        {
            get
            {
                switch (s_StatsState)
                {
                    case StatsState.NoCity:
                        return Loc(LocaleKeys.StatsNoCity, "No city loaded");
                    case StatsState.Error:
                        return Loc(LocaleKeys.StatsError, "Stats error (see log)");
                    case StatsState.Ready:
                        return string.Empty;
                    default:
                        return Loc(LocaleKeys.StatsClickRefresh, "Click \"Refresh Statistics\"");
                }
            }
        }

        public static string StatsHouseholds
        {
            get
            {
                if (s_StatsState != StatsState.Ready)
                {
                    return "—";
                }

                CultureInfo culture = GetActiveCulture();
                return s_Settled.ToString("N0", culture);
            }
        }

        public static string StatsTotalCars
        {
            get
            {
                if (s_StatsState != StatsState.Ready)
                {
                    return "—";
                }

                CultureInfo culture = GetActiveCulture();
                return s_TotalCars.ToString("N0", culture);
            }
        }

        public static string StatsAverageCars
        {
            get
            {
                if (s_StatsState != StatsState.Ready)
                {
                    return "—";
                }

                CultureInfo culture = GetActiveCulture();
                float avg = s_Settled > 0 ? (float)s_TotalCars / s_Settled : 0f;
                return avg.ToString("0.00", culture);
            }
        }

        public static string StatsCars0 => FormatDistributionRow(s_C0);
        public static string StatsCars1 => FormatDistributionRow(s_C1);
        public static string StatsCars2 => FormatDistributionRow(s_C2);
        public static string StatsCars3Plus => FormatDistributionRow(s_C3Plus);

        public static string StatsSessionFlow
        {
            get
            {
                CultureInfo culture = GetActiveCulture();
                return string.Format(
                    culture,
                    "+{0} / -{1}",
                    s_TotalSessionBought.ToString("N0", culture),
                    s_TotalSessionSold.ToString("N0", culture));
            }
        }

        public static string StatsMarketPrice
        {
            get
            {
                if (s_LastBaseCarPrice <= 0)
                {
                    return "—";
                }

                CultureInfo culture = GetActiveCulture();
                return string.Format(culture, "${0}", s_LastBaseCarPrice.ToString("N0", culture));
            }
        }

        public static string DiagnosticsStatus
        {
            get
            {
                CultureInfo culture = GetActiveCulture();
                switch (s_SearchState)
                {
                    case SearchState.NoCity:
                        return Loc(LocaleKeys.SearchNoCity, "Load a city first");
                    case SearchState.NotFound:
                        return string.Format(
                            culture,
                            Loc(LocaleKeys.SearchNotFoundFormat, "No households with {0}+ cars found yet"),
                            s_SearchMinCars);
                    case SearchState.Found:
                        return Loc(LocaleKeys.SearchFound, "Household selected");
                    case SearchState.Error:
                        return Loc(LocaleKeys.SearchError, "Search error (see log)");
                    default:
                        return Loc(LocaleKeys.SearchIdle, "Click a search button above");
                }
            }
        }

        public static string SearchDrivers => s_SearchDrivers.ToString("N0", GetActiveCulture());
        public static string SearchCars => s_SearchCars.ToString("N0", GetActiveCulture());
        public static string SearchOnRoad => s_SearchOnRoad.ToString("N0", GetActiveCulture());

        public static string SearchBuildingDensity
        {
            get
            {
                switch (s_SearchDensity)
                {
                    case ZoneDensity.Medium:
                        return Loc(LocaleKeys.DensityMedium, "Medium");
                    case ZoneDensity.High:
                        return Loc(LocaleKeys.DensityHigh, "High");
                    default:
                        return Loc(LocaleKeys.DensityLow, "Low");
                }
            }
        }

        public static string SearchViewHint => Loc(LocaleKeys.SearchViewHintValue, "Click \"Resume Game\"");

        private SimulationSystem m_SimulationSystem;
        private EndFrameBarrier m_EndFrameBarrier;
        private ResourceSystem m_ResourceSystem;
        private CityConfigurationSystem m_CityConfigurationSystem;
        private PersonalCarSelectData m_PersonalCarSelectData;

        private EntityQuery m_HouseholdQuery;
        private EntityQuery m_VehiclePrefabQuery;
        private EntityQuery m_DealerQuery;

        private readonly List<DriverKey> m_DriverKeysScratch = new List<DriverKey>(8);

        private int m_CycleCounter;
        private int m_LoggedBought;
        private int m_LoggedSold;
        private Entity m_LastSelectedHousehold;

        public override int GetUpdateInterval(SystemUpdatePhase phase)
        {
            return 262144 / (kUpdatesPerDay * 16);
        }

        protected override void OnCreate()
        {
            base.OnCreate();

            m_SimulationSystem = World.GetOrCreateSystemManaged<SimulationSystem>();
            m_EndFrameBarrier = World.GetOrCreateSystemManaged<EndFrameBarrier>();
            m_ResourceSystem = World.GetOrCreateSystemManaged<ResourceSystem>();
            m_CityConfigurationSystem = World.GetOrCreateSystemManaged<CityConfigurationSystem>();
            m_PersonalCarSelectData = new PersonalCarSelectData(this);

            m_HouseholdQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Household>(),
                    ComponentType.ReadOnly<PropertyRenter>(),
                    ComponentType.ReadOnly<HouseholdCitizen>(),
                    ComponentType.ReadWrite<Resources>(),
                    ComponentType.ReadOnly<UpdateFrame>()
                },
                None = new[]
                {
                    ComponentType.ReadOnly<TouristHousehold>(),
                    ComponentType.ReadOnly<CommuterHousehold>(),
                    ComponentType.ReadOnly<HomelessHousehold>(),
                    ComponentType.ReadOnly<MovingAway>(),
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Temp>()
                }
            });

            m_VehiclePrefabQuery = GetEntityQuery(PersonalCarSelectData.GetEntityQueryDesc());

            m_DealerQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<ServiceAvailable>(),
                    ComponentType.ReadOnly<PropertyRenter>(),
                    ComponentType.ReadWrite<Resources>()
                },
                None = new[]
                {
                    ComponentType.ReadOnly<StorageCompany>(),
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Temp>()
                }
            });

            RequireForUpdate(m_HouseholdQuery);
            RequireForUpdate(m_VehiclePrefabQuery);
        }

        protected override void OnGameLoadingComplete(Colossal.Serialization.Entities.Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);

            m_CycleCounter = 0;
            m_LoggedBought = 0;
            m_LoggedSold = 0;
            m_LastSelectedHousehold = Entity.Null;

            s_TotalSessionBought = 0;
            s_TotalSessionSold = 0;
            s_LastBaseCarPrice = 0;
            s_SearchState = SearchState.Idle;

            if (mode == GameMode.Game)
            {
                RefreshCityStatsInternal();
            }
            else
            {
                s_StatsState = StatsState.NoCity;
            }
        }

        public static void TriggerRefreshStats()
        {
            HouseholdCarOwnershipSystem sys = World.DefaultGameObjectInjectionWorld?.GetExistingSystemManaged<HouseholdCarOwnershipSystem>();
            if (sys == null)
            {
                s_StatsState = StatsState.NoCity;
                return;
            }
            sys.RefreshCityStatsInternal();
        }

        public static void TriggerSelectHousehold(int minCars)
        {
            HouseholdCarOwnershipSystem sys = World.DefaultGameObjectInjectionWorld?.GetExistingSystemManaged<HouseholdCarOwnershipSystem>();
            if (sys == null)
            {
                s_SearchState = SearchState.NoCity;
                return;
            }
            sys.SelectRandomHouseholdInternal(minCars);
        }

        protected override void OnUpdate()
        {
            Settings settings = Mod.Settings;
            if (settings == null || !settings.Enabled)
            {
                return;
            }

            CompleteDependency();

            int baseCarPrice = GetCurrentBaseCarPrice(out float unitPrice);
            if (baseCarPrice <= 0)
            {
                return;
            }

            s_LastBaseCarPrice = baseCarPrice;
            bool isFreeSandbox = settings.PricePercent <= 0;
            int finalPrice = isFreeSandbox ? 0 : (int)math.round(baseCarPrice * (settings.PricePercent / 100f));
            int refundAmount = (int)math.round(baseCarPrice * (settings.SellRefundPercent / 100f));

            uint updateFrame = SimulationUtils.GetUpdateFrame(m_SimulationSystem.frameIndex, kUpdatesPerDay, 16);
            Unity.Mathematics.Random random = RandomSeed.Next().GetRandom((int)(m_SimulationSystem.frameIndex & 0x7FFFFFFF) + 1);
            EntityCommandBuffer ecb = m_EndFrameBarrier.CreateCommandBuffer();

            ComponentLookup<HealthProblem> healthProblems = GetComponentLookup<HealthProblem>(true);

            m_PersonalCarSelectData.PreUpdate(this, m_CityConfigurationSystem, m_VehiclePrefabQuery, Allocator.TempJob, out JobHandle prefabHandle);
            prefabHandle.Complete();

            NativeArray<Entity> households = default;
            NativeList<Entity> dealers = default;
            bool dealersLoaded = false;

            int spawnedThisCycle = 0;
            int soldThisCycle = 0;

            try
            {
                m_HouseholdQuery.ResetFilter();
                m_HouseholdQuery.SetSharedComponentFilter(new UpdateFrame(updateFrame));
                households = m_HouseholdQuery.ToEntityArray(Allocator.Temp);

                for (int i = 0; i < households.Length; i++)
                {
                    Entity household = households[i];
                    Household householdData = EntityManager.GetComponentData<Household>(household);
                    if ((householdData.m_Flags & HouseholdFlags.MovedIn) == 0)
                    {
                        continue;
                    }

                    PropertyRenter renter = EntityManager.GetComponentData<PropertyRenter>(household);
                    Entity homeProperty = renter.m_Property;
                    if (homeProperty == Entity.Null || !EntityManager.HasComponent<Transform>(homeProperty))
                    {
                        continue;
                    }

                    DynamicBuffer<HouseholdCitizen> citizens = EntityManager.GetBuffer<HouseholdCitizen>(household);
                    CollectDrivers(citizens, settings.IncludeTeens, ref healthProblems, m_DriverKeysScratch);
                    if (m_DriverKeysScratch.Count <= 0)
                    {
                        continue;
                    }

                    int carsCount = CountPersonalCars(household, out _);
                    ZoneDensity density = GetBuildingDensity(homeProperty);
                    int targetCars = CalculateTargetCars(m_DriverKeysScratch, carsCount, density, settings);

                    // 1) Buy a needed car
                    if (carsCount < targetCars && spawnedThisCycle < settings.MaxSpawnsPerCycle)
                    {
                        if (random.NextInt(100) >= 15)
                        {
                            continue;
                        }

                        DynamicBuffer<Resources> hhResources = EntityManager.GetBuffer<Resources>(household);
                        if (!isFreeSandbox)
                        {
                            int currentMoney = EconomyUtils.GetResources(Resource.Money, hhResources);
                            if (currentMoney - finalPrice < settings.MinMoneyReserve)
                            {
                                continue;
                            }
                        }

                        Entity chosenDealer = Entity.Null;
                        if (settings.UseLocalDealers)
                        {
                            if (!dealersLoaded)
                            {
                                dealers = CollectVehicleDealers(Allocator.Temp);
                                dealersLoaded = true;
                            }

                            chosenDealer = PickAndConsumeDealer(ref dealers, ref random, unitPrice);
                            if (chosenDealer == Entity.Null && !settings.AllowExternalImport)
                            {
                                continue;
                            }
                        }

                        GetVehicleRequestParams(settings, ref random, out int passengers, out int baggage);
                        Transform homeTransform = EntityManager.GetComponentData<Transform>(homeProperty);

                        Entity car = m_PersonalCarSelectData.CreateVehicle(
                            ecb,
                            ref random,
                            passengers,
                            baggage,
                            avoidTrailers: true,
                            noSlowVehicles: true,
                            bicycle: false,
                            homeTransform,
                            homeProperty,
                            Entity.Null,
                            (PersonalCarFlags)0u,
                            stopped: true);

                        if (car != Entity.Null)
                        {
                            ecb.AddComponent(car, new Owner(household));
                            if (!EntityManager.HasBuffer<OwnedVehicle>(household))
                            {
                                ecb.AddBuffer<OwnedVehicle>(household);
                            }

                            if (finalPrice > 0)
                            {
                                EconomyUtils.AddResources(Resource.Money, -finalPrice, hhResources);
                            }

                            spawnedThisCycle++;
                            m_LoggedBought++;
                            s_TotalSessionBought++;
                        }

                        continue;
                    }

                    // 2) Gradually sell a surplus parked car (never sells a household's sole 1st car)
                    int sellFloor = math.max(1, targetCars);
                    if (settings.SellSurplusChance > 0 && carsCount > sellFloor && soldThisCycle < settings.MaxSpawnsPerCycle)
                    {
                        if (GetDeterministicPercent(m_DriverKeysScratch[0], 100 + carsCount) >= settings.SellSurplusChance)
                        {
                            continue;
                        }

                        if (random.NextInt(100) >= 10)
                        {
                            continue;
                        }

                        if (TrySellOneSurplusCar(household, ecb, refundAmount))
                        {
                            soldThisCycle++;
                            m_LoggedSold++;
                            s_TotalSessionSold++;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Mod.Log.Error(ex, "Error in HouseholdCarOwnershipSystem.OnUpdate");
            }
            finally
            {
                if (households.IsCreated)
                {
                    households.Dispose();
                }

                if (dealers.IsCreated)
                {
                    dealers.Dispose();
                }

                m_HouseholdQuery.ResetFilter();
                m_PersonalCarSelectData.PostUpdate(default);
            }

            m_CycleCounter++;
            if (m_CycleCounter >= 16)
            {
                if (m_LoggedBought > 0 || m_LoggedSold > 0)
                {
                    Mod.Log.Info($"MultiCarHouseholds: city pass complete — bought {m_LoggedBought}, sold {m_LoggedSold} (market base: ${baseCarPrice}).");
                }

                RefreshCityStatsInternal();

                m_CycleCounter = 0;
                m_LoggedBought = 0;
                m_LoggedSold = 0;
            }
        }

        private int GetCurrentBaseCarPrice(out float unitPrice)
        {
            unitPrice = 0f;
            ResourcePrefabs resourcePrefabs = m_ResourceSystem.GetPrefabs();
            Entity vehicleResPrefab = resourcePrefabs[Resource.Vehicles];
            if (vehicleResPrefab == Entity.Null || !EntityManager.HasComponent<ResourceData>(vehicleResPrefab))
            {
                return 0;
            }

            unitPrice = EconomyUtils.GetMarketPrice(EntityManager.GetComponentData<ResourceData>(vehicleResPrefab));
            return math.max(1, (int)math.round(unitPrice * HouseholdBehaviorSystem.kCarAmount));
        }

        private void RefreshCityStatsInternal()
        {
            try
            {
                CompleteDependency();
                m_HouseholdQuery.ResetFilter();

                if (m_HouseholdQuery.IsEmptyIgnoreFilter)
                {
                    s_StatsState = StatsState.NoCity;
                    return;
                }

                int basePrice = GetCurrentBaseCarPrice(out _);
                if (basePrice > 0)
                {
                    s_LastBaseCarPrice = basePrice;
                }

                int settled = 0;
                int c0 = 0;
                int c1 = 0;
                int c2 = 0;
                int c3Plus = 0;
                int totalCars = 0;

                using NativeArray<Entity> allHouseholds = m_HouseholdQuery.ToEntityArray(Allocator.Temp);
                for (int i = 0; i < allHouseholds.Length; i++)
                {
                    Entity hh = allHouseholds[i];
                    if ((EntityManager.GetComponentData<Household>(hh).m_Flags & HouseholdFlags.MovedIn) == 0)
                    {
                        continue;
                    }

                    Entity home = EntityManager.GetComponentData<PropertyRenter>(hh).m_Property;
                    if (home == Entity.Null)
                    {
                        continue;
                    }

                    settled++;
                    int cars = CountPersonalCars(hh, out _);
                    totalCars += cars;

                    if (cars == 0) c0++;
                    else if (cars == 1) c1++;
                    else if (cars == 2) c2++;
                    else c3Plus++;
                }

                s_Settled = settled;
                s_TotalCars = totalCars;
                s_C0 = c0;
                s_C1 = c1;
                s_C2 = c2;
                s_C3Plus = c3Plus;
                s_StatsState = StatsState.Ready;
            }
            catch (Exception ex)
            {
                Mod.Log.Error(ex, "Error in RefreshCityStatsInternal");
                s_StatsState = StatsState.Error;
            }
            finally
            {
                m_HouseholdQuery.ResetFilter();
            }
        }

        private void SelectRandomHouseholdInternal(int minCars)
        {
            try
            {
                CompleteDependency();
                m_HouseholdQuery.ResetFilter();

                if (m_HouseholdQuery.IsEmptyIgnoreFilter)
                {
                    s_SearchState = SearchState.NoCity;
                    return;
                }

                Settings settings = Mod.Settings;
                bool includeTeens = settings != null && settings.IncludeTeens;
                ComponentLookup<HealthProblem> healthProblems = GetComponentLookup<HealthProblem>(true);

                List<(Entity Household, Entity Home, int Cars, int OnRoad, int Drivers)> candidates = new List<(Entity, Entity, int, int, int)>();

                using NativeArray<Entity> allHouseholds = m_HouseholdQuery.ToEntityArray(Allocator.Temp);
                for (int i = 0; i < allHouseholds.Length; i++)
                {
                    Entity hh = allHouseholds[i];
                    if ((EntityManager.GetComponentData<Household>(hh).m_Flags & HouseholdFlags.MovedIn) == 0)
                    {
                        continue;
                    }

                    Entity home = EntityManager.GetComponentData<PropertyRenter>(hh).m_Property;
                    if (home == Entity.Null || !EntityManager.Exists(home))
                    {
                        continue;
                    }

                    int cars = CountPersonalCars(hh, out int onRoad);
                    if (cars < minCars)
                    {
                        continue;
                    }

                    DynamicBuffer<HouseholdCitizen> citizens = EntityManager.GetBuffer<HouseholdCitizen>(hh);
                    int drivers = CountDrivers(citizens, includeTeens, ref healthProblems);
                    candidates.Add((hh, home, cars, onRoad, drivers));
                }

                if (candidates.Count == 0)
                {
                    s_SearchMinCars = minCars;
                    s_SearchState = SearchState.NotFound;
                    return;
                }

                System.Random rng = new System.Random();
                int idx = rng.Next(candidates.Count);
                if (candidates.Count > 1 && candidates[idx].Household == m_LastSelectedHousehold)
                {
                    idx = (idx + 1) % candidates.Count;
                }

                (Entity household, Entity homeBuilding, int carsCount, int onRoadCount, int driversCount) = candidates[idx];
                m_LastSelectedHousehold = household;

                ToolSystem toolSystem = World.GetExistingSystemManaged<ToolSystem>();
                DefaultToolSystem defaultTool = World.GetExistingSystemManaged<DefaultToolSystem>();
                if (toolSystem != null)
                {
                    if (defaultTool != null && toolSystem.activeTool != defaultTool)
                    {
                        toolSystem.activeTool = defaultTool;
                    }
                    toolSystem.selected = household;
                }

                s_SearchDrivers = driversCount;
                s_SearchCars = carsCount;
                s_SearchOnRoad = onRoadCount;
                s_SearchDensity = GetBuildingDensity(homeBuilding);
                s_SearchState = SearchState.Found;

                RefreshCityStatsInternal();
            }
            catch (Exception ex)
            {
                Mod.Log.Error(ex, "Error in SelectRandomHouseholdInternal");
                s_SearchState = SearchState.Error;
            }
            finally
            {
                m_HouseholdQuery.ResetFilter();
            }
        }

        private ZoneDensity GetBuildingDensity(Entity homeProperty)
        {
            if (homeProperty == Entity.Null || !EntityManager.Exists(homeProperty) || !EntityManager.HasComponent<PrefabRef>(homeProperty))
            {
                return ZoneDensity.Low;
            }

            Entity prefab = EntityManager.GetComponentData<PrefabRef>(homeProperty).m_Prefab;
            if (prefab == Entity.Null || !EntityManager.Exists(prefab))
            {
                return ZoneDensity.Low;
            }

            if (EntityManager.HasComponent<SpawnableBuildingData>(prefab))
            {
                Entity zonePrefab = EntityManager.GetComponentData<SpawnableBuildingData>(prefab).m_ZonePrefab;
                if (zonePrefab != Entity.Null
                    && EntityManager.Exists(zonePrefab)
                    && EntityManager.HasComponent<ZoneData>(zonePrefab)
                    && EntityManager.HasComponent<ZonePropertiesData>(zonePrefab))
                {
                    ZoneData zoneData = EntityManager.GetComponentData<ZoneData>(zonePrefab);
                    if (zoneData.m_AreaType == Game.Zones.AreaType.Residential)
                    {
                        ZonePropertiesData zoneProperties = EntityManager.GetComponentData<ZonePropertiesData>(zonePrefab);
                        return PropertyUtils.GetZoneDensity(zoneData, zoneProperties);
                    }
                }
            }

            if (EntityManager.HasComponent<BuildingPropertyData>(prefab))
            {
                int residentialProps = EntityManager.GetComponentData<BuildingPropertyData>(prefab).m_ResidentialProperties;
                if (residentialProps <= 1)
                {
                    return ZoneDensity.Low;
                }
                if (residentialProps <= 20)
                {
                    return ZoneDensity.Medium;
                }
                return ZoneDensity.High;
            }

            return ZoneDensity.Low;
        }

        private void CollectDrivers(
            DynamicBuffer<HouseholdCitizen> citizens,
            bool includeTeens,
            ref ComponentLookup<HealthProblem> healthProblems,
            List<DriverKey> output)
        {
            output.Clear();
            for (int i = 0; i < citizens.Length; i++)
            {
                Entity citizenEntity = citizens[i].m_Citizen;
                if (!EntityManager.HasComponent<Citizen>(citizenEntity))
                {
                    continue;
                }

                if (CitizenUtils.IsDead(citizenEntity, ref healthProblems))
                {
                    continue;
                }

                Citizen citizen = EntityManager.GetComponentData<Citizen>(citizenEntity);
                CitizenAge age = citizen.GetAge();
                if (age == CitizenAge.Adult || age == CitizenAge.Elderly || (includeTeens && age == CitizenAge.Teen))
                {
                    output.Add(new DriverKey(citizen.m_BirthDay, citizen.m_PseudoRandom));
                }
            }

            if (output.Count > 1)
            {
                output.Sort();
            }
        }

        private int CountDrivers(DynamicBuffer<HouseholdCitizen> citizens, bool includeTeens, ref ComponentLookup<HealthProblem> healthProblems)
        {
            int count = 0;
            for (int i = 0; i < citizens.Length; i++)
            {
                Entity citizenEntity = citizens[i].m_Citizen;
                if (!EntityManager.HasComponent<Citizen>(citizenEntity))
                {
                    continue;
                }

                if (CitizenUtils.IsDead(citizenEntity, ref healthProblems))
                {
                    continue;
                }

                CitizenAge age = EntityManager.GetComponentData<Citizen>(citizenEntity).GetAge();
                if (age == CitizenAge.Adult || age == CitizenAge.Elderly || (includeTeens && age == CitizenAge.Teen))
                {
                    count++;
                }
            }
            return count;
        }

        private int CountPersonalCars(Entity household, out int onRoadCount)
        {
            onRoadCount = 0;
            if (!EntityManager.HasBuffer<OwnedVehicle>(household))
            {
                return 0;
            }

            DynamicBuffer<OwnedVehicle> vehicles = EntityManager.GetBuffer<OwnedVehicle>(household);
            int count = 0;
            for (int i = 0; i < vehicles.Length; i++)
            {
                Entity v = vehicles[i].m_Vehicle;
                if (v == Entity.Null || !EntityManager.Exists(v))
                {
                    continue;
                }

                if (EntityManager.HasComponent<PersonalCar>(v)
                    && !EntityManager.HasComponent<Bicycle>(v)
                    && !EntityManager.HasComponent<CarTrailer>(v)
                    && !EntityManager.HasComponent<Deleted>(v))
                {
                    count++;
                    if (EntityManager.HasComponent<CarCurrentLane>(v))
                    {
                        onRoadCount++;
                    }
                }
            }
            return count;
        }

        private static int CalculateTargetCars(List<DriverKey> drivers, int currentCarsCount, ZoneDensity density, Settings settings)
        {
            int firstChance;
            int secondChance;
            int thirdPlusChance;

            switch (density)
            {
                case ZoneDensity.Medium:
                    firstChance = settings.MediumFirstCarChance;
                    secondChance = settings.MediumSecondCarChance;
                    thirdPlusChance = settings.MediumThirdPlusCarChance;
                    break;
                case ZoneDensity.High:
                    firstChance = settings.HighFirstCarChance;
                    secondChance = settings.HighSecondCarChance;
                    thirdPlusChance = settings.HighThirdPlusCarChance;
                    break;
                default:
                    firstChance = settings.FirstCarChance;
                    secondChance = settings.SecondCarChance;
                    thirdPlusChance = settings.ThirdPlusCarChance;
                    break;
            }

            int target;
            if (currentCarsCount >= 1)
            {
                // Household already owns at least 1 car; 1st slot is satisfied automatically
                target = 1;
            }
            else if (firstChance > 0 && GetDeterministicPercent(drivers[0], 0) < firstChance)
            {
                target = 1;
            }
            else
            {
                return 0;
            }

            for (int slot = 1; slot < drivers.Count; slot++)
            {
                int chance = slot == 1 ? secondChance : thirdPlusChance;
                if (chance > 0 && GetDeterministicPercent(drivers[slot], slot) < chance)
                {
                    target++;
                }
            }

            if (target == drivers.Count && settings.ExtraCarChance > 0)
            {
                int extraCap = drivers.Count == 1 ? secondChance : thirdPlusChance;
                int effectiveExtraChance = math.min(settings.ExtraCarChance, extraCap);
                if (effectiveExtraChance > 0 && GetDeterministicPercent(drivers[0], 50) < effectiveExtraChance)
                {
                    target++;
                }
            }

            return target;
        }

        private static int GetDeterministicPercent(DriverKey driver, int salt)
        {
            uint seed = ((uint)(ushort)driver.BirthDay << 16) | driver.PseudoRandom;
            uint h = math.hash(new uint2(seed + 1u, unchecked(((uint)salt) * 2654435761u + 17u)));
            return (int)(h % 100u);
        }

        private static void GetVehicleRequestParams(Settings settings, ref Unity.Mathematics.Random random, out int passengers, out int baggage)
        {
            if (settings.SelectionMode == VehicleSelectionMode.RespectVehicleController)
            {
                passengers = settings.MinPassengersVC;
                baggage = 2;
                return;
            }

            if (random.NextInt(100) < settings.LargeVehicleChance)
            {
                passengers = random.NextInt(4, 6);
                baggage = random.NextInt(5, 9);
            }
            else
            {
                passengers = settings.AllowTwoSeaters ? 2 : random.NextInt(4, 6);
                baggage = random.NextInt(2, 5);
            }
        }

        private NativeList<Entity> CollectVehicleDealers(Allocator allocator)
        {
            NativeList<Entity> result = new NativeList<Entity>(allocator);
            using NativeArray<Entity> candidates = m_DealerQuery.ToEntityArray(Allocator.Temp);

            for (int i = 0; i < candidates.Length; i++)
            {
                Entity dealer = candidates[i];
                DynamicBuffer<Resources> res = EntityManager.GetBuffer<Resources>(dealer);
                if (EconomyUtils.GetResources(Resource.Vehicles, res) > 0)
                {
                    result.Add(dealer);
                }
            }
            return result;
        }

        private Entity PickAndConsumeDealer(ref NativeList<Entity> dealers, ref Unity.Mathematics.Random random, float unitPrice)
        {
            while (dealers.Length > 0)
            {
                int idx = random.NextInt(dealers.Length);
                Entity dealer = dealers[idx];
                DynamicBuffer<Resources> res = EntityManager.GetBuffer<Resources>(dealer);
                int stock = EconomyUtils.GetResources(Resource.Vehicles, res);

                if (stock <= 0)
                {
                    dealers.RemoveAtSwapBack(idx);
                    continue;
                }

                int take = math.min(stock, HouseholdBehaviorSystem.kCarAmount);
                EconomyUtils.AddResources(Resource.Vehicles, -take, res);

                int dealerRevenue = math.max(1, (int)math.round(unitPrice * take));
                EconomyUtils.AddResources(Resource.Money, dealerRevenue, res);

                if (EntityManager.HasComponent<CompanyStatisticData>(dealer))
                {
                    CompanyStatisticData stats = EntityManager.GetComponentData<CompanyStatisticData>(dealer);
                    stats.m_CurrentNumberOfCustomers++;
                    EntityManager.SetComponentData(dealer, stats);
                }

                if (stock - take <= 0)
                {
                    dealers.RemoveAtSwapBack(idx);
                }

                return dealer;
            }

            return Entity.Null;
        }

        private bool TrySellOneSurplusCar(Entity household, EntityCommandBuffer ecb, int refundAmount)
        {
            if (!EntityManager.HasBuffer<OwnedVehicle>(household))
            {
                return false;
            }

            DynamicBuffer<OwnedVehicle> vehicles = EntityManager.GetBuffer<OwnedVehicle>(household);
            for (int i = vehicles.Length - 1; i >= 0; i--)
            {
                Entity v = vehicles[i].m_Vehicle;
                if (v == Entity.Null || !EntityManager.Exists(v))
                {
                    continue;
                }

                if (!EntityManager.HasComponent<PersonalCar>(v)
                    || EntityManager.HasComponent<Bicycle>(v)
                    || EntityManager.HasComponent<CarTrailer>(v)
                    || EntityManager.HasComponent<Deleted>(v)
                    || EntityManager.HasComponent<CarCurrentLane>(v))
                {
                    continue;
                }

                PersonalCar pc = EntityManager.GetComponentData<PersonalCar>(v);
                if (pc.m_Keeper != Entity.Null)
                {
                    continue;
                }

                DynamicBuffer<LayoutElement> layout = EntityManager.HasBuffer<LayoutElement>(v)
                    ? EntityManager.GetBuffer<LayoutElement>(v)
                    : default;

                vehicles.RemoveAt(i);
                VehicleUtils.DeleteVehicle(ecb, v, layout);

                if (refundAmount > 0)
                {
                    DynamicBuffer<Resources> hhResources = EntityManager.GetBuffer<Resources>(household);
                    EconomyUtils.AddResources(Resource.Money, refundAmount, hhResources);
                }

                return true;
            }

            return false;
        }

        private static string FormatDistributionRow(int count)
        {
            if (s_StatsState != StatsState.Ready)
            {
                return "—";
            }

            CultureInfo culture = GetActiveCulture();
            float pct = s_Settled > 0 ? (count * 100f) / s_Settled : 0f;
            return string.Format(
                culture,
                "{0} ({1}%)",
                count.ToString("N0", culture),
                pct.ToString("0.0", culture));
        }

        internal static string Loc(string key, string fallback)
        {
            var dict = GameManager.instance?.localizationManager?.activeDictionary;
            if (dict != null && dict.TryGetValue(key, out string value) && !string.IsNullOrEmpty(value))
            {
                return value;
            }
            return fallback;
        }

        private static CultureInfo GetActiveCulture()
        {
            string localeId = GameManager.instance?.localizationManager?.activeLocaleId;
            if (string.IsNullOrEmpty(localeId))
            {
                return CultureInfo.GetCultureInfo("en-US");
            }

            string cultureName = localeId switch
            {
                "zh-HANS" => "zh-CN",
                "zh-HANT" => "zh-TW",
                _ => localeId
            };

            try
            {
                return CultureInfo.GetCultureInfo(cultureName);
            }
            catch
            {
                return CultureInfo.GetCultureInfo("en-US");
            }
        }
    }
}
