using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StarboundHorizons.Core.Interfaces;
using StarboundHorizons.Infrastructure.Data;
using StarboundHorizons.Infrastructure.Seeds;

namespace StarboundHorizons.Api.Services;

public class GameTickService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<GameTickService> _logger;
    private readonly TimeSpan _tickInterval = TimeSpan.FromMinutes(1); // Process every minute

    public GameTickService(IServiceProvider serviceProvider, ILogger<GameTickService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Seed database on startup
        using (var scope = _serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();
            await DatabaseSeeder.SeedAsync(context);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessGameTick();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing game tick");
            }

            await Task.Delay(_tickInterval, stoppingToken);
        }
    }

    private async Task ProcessGameTick()
    {
        using var scope = _serviceProvider.CreateScope();
        var planetRepository = scope.ServiceProvider.GetRequiredService<IPlanetRepository>();
        var fleetRepository = scope.ServiceProvider.GetRequiredService<IFleetRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        // Process resource production
        await ProcessResourceProduction(planetRepository, unitOfWork);
        
        // Process building completions
        await ProcessBuildingCompletions(planetRepository, unitOfWork);
        
        // Process fleet arrivals
        await ProcessFleetArrivals(fleetRepository, unitOfWork);
    }

    private async Task ProcessResourceProduction(IPlanetRepository planetRepository, IUnitOfWork unitOfWork)
    {
        var allPlanets = await planetRepository.GetAllAsync();
        var currentTime = DateTime.UtcNow;

        foreach (var planet in allPlanets.Where(p => p.IsColonized))
        {
            // Calculate time since last update (simplified to 1 minute for this example)
            var productionMultiplier = 1.0 / 60.0; // 1 minute worth of production

            // Update resources based on production rates
            planet.Metal += (long)(planet.MetalProduction * productionMultiplier);
            planet.Crystal += (long)(planet.CrystalProduction * productionMultiplier);
            planet.Deuterium += (long)(planet.DeuteriumProduction * productionMultiplier);
            planet.Energy += (long)(planet.EnergyProduction * productionMultiplier);

            await planetRepository.UpdateAsync(planet);
        }

        await unitOfWork.SaveChangesAsync();
    }

    private async Task ProcessBuildingCompletions(IPlanetRepository planetRepository, IUnitOfWork unitOfWork)
    {
        var allPlanets = await planetRepository.GetAllAsync();
        var currentTime = DateTime.UtcNow;

        foreach (var planet in allPlanets.Where(p => p.IsColonized))
        {
            var planetWithConstructions = await planetRepository.GetWithConstructionsAsync(planet.Id);
            if (planetWithConstructions == null) continue;

            var completedConstructions = planetWithConstructions.BuildingConstructions
                .Where(bc => !bc.IsCompleted && bc.CompletionTime <= currentTime)
                .ToList();

            foreach (var construction in completedConstructions)
            {
                // Update building level
                switch (construction.BuildingType)
                {
                    case Core.Enums.BuildingType.MetalMine:
                        planetWithConstructions.MetalMineLevel = construction.TargetLevel;
                        planetWithConstructions.MetalProduction = CalculateMetalProduction(construction.TargetLevel);
                        break;
                    case Core.Enums.BuildingType.CrystalMine:
                        planetWithConstructions.CrystalMineLevel = construction.TargetLevel;
                        planetWithConstructions.CrystalProduction = CalculateCrystalProduction(construction.TargetLevel);
                        break;
                    case Core.Enums.BuildingType.DeuteriumSynthesizer:
                        planetWithConstructions.DeuteriumSynthesizerLevel = construction.TargetLevel;
                        planetWithConstructions.DeuteriumProduction = CalculateDeuteriumProduction(construction.TargetLevel);
                        break;
                    case Core.Enums.BuildingType.SolarPlant:
                        planetWithConstructions.SolarPlantLevel = construction.TargetLevel;
                        planetWithConstructions.EnergyProduction = CalculateEnergyProduction(
                            planetWithConstructions.SolarPlantLevel, planetWithConstructions.FusionReactorLevel);
                        break;
                    case Core.Enums.BuildingType.FusionReactor:
                        planetWithConstructions.FusionReactorLevel = construction.TargetLevel;
                        planetWithConstructions.EnergyProduction = CalculateEnergyProduction(
                            planetWithConstructions.SolarPlantLevel, planetWithConstructions.FusionReactorLevel);
                        break;
                    case Core.Enums.BuildingType.RoboticsFactory:
                        planetWithConstructions.RoboticsFactoryLevel = construction.TargetLevel;
                        break;
                    case Core.Enums.BuildingType.Shipyard:
                        planetWithConstructions.ShipyardLevel = construction.TargetLevel;
                        break;
                    case Core.Enums.BuildingType.ResearchLab:
                        planetWithConstructions.ResearchLabLevel = construction.TargetLevel;
                        break;
                    case Core.Enums.BuildingType.AllianceDepot:
                        planetWithConstructions.AllianceDepotLevel = construction.TargetLevel;
                        break;
                    case Core.Enums.BuildingType.MissileSilo:
                        planetWithConstructions.MissileSiloLevel = construction.TargetLevel;
                        break;
                }

                construction.IsCompleted = true;
                _logger.LogInformation($"Building {construction.BuildingType} completed on planet {planetWithConstructions.Name}");
            }

            if (completedConstructions.Any())
            {
                await planetRepository.UpdateAsync(planetWithConstructions);
            }
        }

        await unitOfWork.SaveChangesAsync();
    }

    private async Task ProcessFleetArrivals(IFleetRepository fleetRepository, IUnitOfWork unitOfWork)
    {
        var currentTime = DateTime.UtcNow;
        var arrivingFleets = await fleetRepository.GetArrivingFleetsAsync(currentTime);

        foreach (var fleet in arrivingFleets)
        {
            fleet.HasArrived = true;
            
            // Handle different mission types
            switch (fleet.Mission)
            {
                case Core.Enums.FleetMissionType.Transport:
                    // Add resources to destination planet
                    // This would need the planet repository
                    break;
                case Core.Enums.FleetMissionType.Attack:
                    // Process battle
                    break;
                case Core.Enums.FleetMissionType.Espionage:
                    // Generate espionage report
                    break;
            }

            await fleetRepository.UpdateAsync(fleet);
            _logger.LogInformation($"Fleet {fleet.Name} arrived at destination");
        }

        await unitOfWork.SaveChangesAsync();
    }

    private static int CalculateMetalProduction(int mineLevel)
    {
        return (int)(30 * mineLevel * Math.Pow(1.1, mineLevel));
    }

    private static int CalculateCrystalProduction(int mineLevel)
    {
        return (int)(20 * mineLevel * Math.Pow(1.1, mineLevel));
    }

    private static int CalculateDeuteriumProduction(int synthesizerLevel)
    {
        return (int)(10 * synthesizerLevel * Math.Pow(1.1, synthesizerLevel));
    }

    private static int CalculateEnergyProduction(int solarPlantLevel, int fusionReactorLevel)
    {
        var solarProduction = 20 * solarPlantLevel * Math.Pow(1.1, solarPlantLevel);
        var fusionProduction = 30 * fusionReactorLevel * Math.Pow(1.05 + 0.01 * 1, fusionReactorLevel); // 1 = energy tech level
        return (int)(solarProduction + fusionProduction);
    }
}
