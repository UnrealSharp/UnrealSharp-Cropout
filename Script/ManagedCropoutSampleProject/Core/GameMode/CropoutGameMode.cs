using IslandGen;
using ManagedCropoutSampleProject.AI;
using ManagedCropoutSampleProject.Core.Save;
using ManagedCropoutSampleProject.Interactable;
using ManagedCropoutSampleProject.Interactable.Buildings;
using ManagedCropoutSampleProject.UI;
using UnrealSharp;
using UnrealSharp.AIModule;
using UnrealSharp.Attributes;
using UnrealSharp.AudioModulation;
using UnrealSharp.CommonUI;
using UnrealSharp.CoreUObject;
using UnrealSharp.Engine;
using UnrealSharp.NavigationSystem;

namespace ManagedCropoutSampleProject.Core.GameMode;

[UMultiDelegate]
public delegate void FOnResourceChanged(EResourceType resourceType, int amount);

[UMultiDelegate]
public delegate void FOnUpdateVillagers(int villagerCount);

[UClass]
public partial class ACropoutGameMode : AGameModeBase, IResourceInterface
{
    [UProperty(PropertyFlags.BlueprintAssignable)]
    public partial TMulticastDelegate<FOnResourceChanged> OnResourceChanged { get; set; }
    
    [UProperty(PropertyFlags.BlueprintAssignable)]
    public partial TMulticastDelegate<FOnUpdateVillagers> OnUpdateVillagers { get; set; }
    
    [UProperty(PropertyFlags.EditDefaultsOnly)]
    protected partial TMap<EResourceType, int> Resources { get; set; }
    
    [UProperty(PropertyFlags.EditDefaultsOnly)]
    protected partial TSubclassOf<ULayerGameWidget> LayerGameWidgetClass { get; set; }
    
    [UProperty(PropertyFlags.BlueprintReadOnly)]
    public partial ULayerGameWidget GameWidget { get; set; }
    
    [UProperty(PropertyFlags.EditDefaultsOnly)]
    public partial USoundControlBus CropoutPianoBus { get; set; }
    
    [UProperty(PropertyFlags.EditDefaultsOnly)]
    public partial TSubclassOf<ACropoutVillager> VillagerClass { get; set; }
    
    [UProperty(PropertyFlags.EditDefaultsOnly)]
    public partial int VillagerCount { get; set; }
    
    [UProperty(PropertyFlags.EditDefaultsOnly)]
    public partial TSubclassOf<ATownHall> TownHallClass { get; set; }
    
    [UProperty(PropertyFlags.EditDefaultsOnly)]
    protected partial USoundControlBus CropoutMusicBus { get; set; }
    
    private bool _hasEndGame;
    private ATownHall? _townHall;
    private ASpawner? _spawner;
    
    public override void BeginPlay()
    {
        base.BeginPlay();
        UCropoutGameInstance gameInstance = World.GameInstanceAs<UCropoutGameInstance>();
        if (gameInstance.HasSave)
        {
            Resources.Clear();
            foreach (KeyValuePair<EResourceType, int> resource in gameInstance.SaveObject.Resources)
            {
                Resources.Add(resource.Key, resource.Value);
            }
        }

        CreateGameHud();
        InitializeSpawnerReference();

        AIslandGenActor genActor = UGameplayStatics.GetActorOfClass<AIslandGenActor>();
        genActor.InitializeFromSeed(gameInstance.SaveObject.RandomStream);
        genActor.BindOrExecute(OnGenIslandCompleted);
    }

    private void OnGenIslandCompleted()
    {
        if (_spawner == null)
        {
            LogCropout.LogError("Spawner is null, cannot continue game start");
            return;
        }
        
        UCropoutGameInstance gameInstance = World.GameInstanceAs<UCropoutGameInstance>();

        if (gameInstance.HasSave)
        {
            SpawnLoadedInteractables(gameInstance);
            
            _spawner.SpawnMeshOnly();
            SpawnLoadedVillagers(gameInstance);
            
            UAudioModulationStatics.SetGlobalControlBusMixValue(CropoutMusicBus, 0.0f, 0.0f);
        }
        else
        {
            gameInstance.UpdateAllResources(Resources);
            _spawner.spawningCompleted += gameInstance.UpdateAllInteractables;
            BeginSpawning();
            UAudioModulationStatics.SetGlobalControlBusMixValue(CropoutMusicBus, 1.0f, 0.0f);
        }
    }

    private void SpawnLoadedInteractables(UCropoutGameInstance gameInstance)
    {
        List<FInteractableSaveData> interactables = gameInstance.SaveObject.Interactables.ToList();
        foreach (FInteractableSaveData savedInteractable in interactables)
        {
            AInteractable interactable = SpawnActor(savedInteractable.Type, savedInteractable.Transform);
            interactable.RequireBuild = savedInteractable.Tag == "Build";
            interactable.SetProgressionState(savedInteractable.Health);

            if (savedInteractable.Type.IsChildOf(typeof(ATownHall)))
            {
                _townHall = (interactable as ATownHall)!;
            }
        }
    }

    private void SpawnLoadedVillagers(UCropoutGameInstance gameInstance)
    {
        List<FVillagerSaveData> interactables = gameInstance.SaveObject.Villagers.ToList();
        foreach (FVillagerSaveData savedVillager in interactables)
        {
            FVector spawnLocation = savedVillager.Transform;
            spawnLocation.Z = 42.0f;
            
            ACropoutVillager villager = SpawnVillagerAt(spawnLocation);
            villager.ChangeJob(savedVillager.Task);
        }
        
        VillagerCount = gameInstance.SaveObject.Villagers.Count;
        OnUpdateVillagers.Invoke(VillagerCount);
        gameInstance.UpdateAllResources(Resources);
    }

    private void InitializeSpawnerReference()
    {
        _spawner = UGameplayStatics.GetActorOfClass<ASpawner>();
    }

    private void BeginSpawning()
    {
        UGameplayStatics.GetAllActorsOfClass<ASpawnMarker>(out var spawnMarkers);

        int randomSpawnMarkerIndex = MathLibrary.RandomIntegerInRange(0, spawnMarkers.Count - 1);
        ASpawnMarker randomSpawnMarker = spawnMarkers[randomSpawnMarkerIndex];
        
        _townHall = SpawnActor(TownHallClass, randomSpawnMarker.ActorTransform, ESpawnActorCollisionHandlingMethod.AlwaysSpawn);
        
        for (int i = 0; i <= 2; i++)
        {
            SpawnVillager();
        }

        OnUpdateVillagers.Invoke(VillagerCount);
        
        UCropoutGameInstance gameInstance = World.GameInstanceAs<UCropoutGameInstance>();
        gameInstance.UpdateAllVillagers();
        
        if (_spawner == null)
        {
            LogCropout.LogError("Spawner is null, cannot spawn resources");
            return;
        }
        
        _spawner.SpawnRandom(UGameplayStatics.GetActorOfClass<ACropoutVillager>());
    }

    private void CreateGameHud()
    {
        GameWidget = CreateWidget(LayerGameWidgetClass);
        GameWidget.AddToViewport();
        GameWidget.ActivateWidget();
    }

    public void EndGame(bool win)
    {
        if (_hasEndGame)
        {
            return;
        }
        
        _hasEndGame = true;
        GameWidget.EndGame(win);
    }

    public void SpawnVillagers(int amount)
    {
        for (int i = 0; i < amount; i++)
        {
            SpawnVillager();
        }
        
        OnUpdateVillagers.Invoke(VillagerCount);
        
        UCropoutGameInstance gameInstance = World.GameInstanceAs<UCropoutGameInstance>();
        gameInstance.UpdateAllVillagers();
    }

    public void SpawnVillager()
    {
        if (_townHall == null)
        {
            LogCropout.LogError("Town Hall is null, cannot spawn villager");
            return;
        }
        
        _townHall.GetActorBounds(false, out FVector origin, out FVector extent);
        FVector offset = MathLibrary.RandomUnitVector() * double.Min(extent.X, extent.Y) * 2.0f;
        
        FVector spawnLocation = origin + offset;
        spawnLocation.Z = 0.0f;

        UNavigationSystemV1.GetRandomReachablePointInRadius(spawnLocation, out FVector vector, 500.0f);
        SpawnVillagerAt(vector);
        VillagerCount++;
    }

    private ACropoutVillager SpawnVillagerAt(FVector location)
    {
        // UE accepts an optional behavior tree. ChangeJob selects it after spawning.
        return (ACropoutVillager) AIHelperLibrary.SpawnAIFromClass(VillagerClass.As<APawn>(), null!,
            location, FRotator.ZeroRotator);
    }
    
    public void StopMusic()
    {
        UAudioModulationStatics.SetGlobalControlBusMixValue(CropoutPianoBus, 1.0f);
    }

    public void RemoveTargetResource(KeyValuePair<EResourceType, int> resource)
    {
        if (DeductResource(resource))
        {
            World.GameInstanceAs<UCropoutGameInstance>().UpdateAllResources(Resources);
        }
        CheckFoodSupply();
    }

    public void PayForBuilding(IDictionary<EResourceType, int> costs)
    {
        foreach (var cost in costs)
        {
            DeductResource(cost);
        }

        World.GameInstanceAs<UCropoutGameInstance>().UpdateAllResources(Resources, includeInteractables: true);
        CheckFoodSupply();
    }

    private bool DeductResource(KeyValuePair<EResourceType, int> resource)
    {
        if (Resources.TryGetValue(resource.Key, out int currentAmount))
        {
            Resources[resource.Key] = Math.Max(0, currentAmount - resource.Value);
            OnResourceChanged.Invoke(resource.Key, Resources[resource.Key]);
            return true;
        }
        return false;
    }

    private void CheckFoodSupply()
    {
        if (Resources.TryGetValue(EResourceType.Food, out int foodAmount) && foodAmount == 0)
        {
            EndGame(false);
        }
    }
    
    public void RemoveResource(out KeyValuePair<EResourceType, int> resource)
    {
        throw new NotImplementedException();
    }

    public void AddResource(KeyValuePair<EResourceType, int> resource)
    {
        Resources.TryGetValue(resource.Key, out int currentAmount);
        Resources[resource.Key] = currentAmount + resource.Value;
        OnResourceChanged.Invoke(resource.Key, Resources[resource.Key]);
        World.GameInstanceAs<UCropoutGameInstance>().UpdateAllResources(Resources);
    }

    public void RemoveCurrentActiveWidget()
    {
        if (GameWidget.IsValid())
        {
            GameWidget.PullCurrentStackItem();
        }
    }

    public IDictionary<EResourceType, int> GetCurrentResources()
    {
        return Resources;
    }
    
    public void AddUI(TSubclassOf<UCommonActivatableWidget> widget)
    {
        GameWidget.AddStackItem(widget);
    }

    public bool CanAfford(IDictionary<EResourceType, int> costs, int quantity = 1)
    {
        foreach (var cost in costs)
        {
            CheckResource(cost.Key, out int amount);
            if (amount < (long)cost.Value * quantity)
            {
                return false;
            }
        }
        return true;
    }

    public bool CheckResource(EResourceType resourceType, out int amount)
    {
        if (Resources.TryGetValue(resourceType, out amount))
        {
            return true;
        }
        
        amount = 0;
        return false;
    }
}
