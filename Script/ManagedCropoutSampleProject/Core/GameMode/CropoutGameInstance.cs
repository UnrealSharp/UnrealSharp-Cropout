using ManagedCropoutSampleProject.AI;
using ManagedCropoutSampleProject.Core.Save;
using ManagedCropoutSampleProject.Interactable;
using ManagedCropoutSampleProject.UI;
using UnrealSharp;
using UnrealSharp.Attributes;
using UnrealSharp.AudioModulation;
using UnrealSharp.CommonUI;
using UnrealSharp.Core;
using UnrealSharp.CoreUObject;
using UnrealSharp.Engine;

namespace ManagedCropoutSampleProject.Core.GameMode;

[UEnum]
public enum ETransitionType : byte
{
    In,
    Out
}

[UClass]
public partial class UCropoutGameInstance : UGameInstance, IGameInstance, IPlayer
{
    [UProperty(PropertyFlags.EditDefaultsOnly)]
    partial TSubclassOf<UTransitionWidget> TransitionWidget { get; set; }
    
    [UProperty(PropertyFlags.BlueprintReadOnly)]
    public partial UCropoutSaveObject SaveObject { get; set; }
    
    [UProperty(PropertyFlags.EditDefaultsOnly)]
    protected partial USoundControlBus WinLoseBus { get; set; }
    
    [UProperty(PropertyFlags.EditDefaultsOnly)]
    protected partial USoundControlBus MusicStopBus { get; set; }
    
    [UProperty(PropertyFlags.EditDefaultsOnly)]
    protected partial USoundControlBus PianoBus { get; set; }
    
    [UProperty]
    private partial UAudioComponent Audio { get; set; }
    
    [UProperty]
    private partial UTransitionWidget TransitionWidgetInstance { get; set; }
    
    public bool HasSave { get; private set; }
    private bool _musicPlaying;
    private bool _saveInFlight;
    private bool _savePending;
    public float[] SoundMixes { get; } = [1.0f, 1.0f];

    public override void Init()
    {
        TransitionWidgetInstance = CreateWidget(TransitionWidget);
        LoadGame();
    }

    void LoadGame()
    {
        if (UGameplayStatics.DoesSaveGameExist("SAVE", 0) &&
            UGameplayStatics.LoadGameFromSlot("SAVE", 0) is UCropoutSaveObject saved && IsComplete(saved))
        {
            SaveObject = saved;
            HasSave = true;
        }
        else
        {
            SaveObject = UGameplayStatics.CreateSaveGameObject<UCropoutSaveObject>();
            SaveObject.RandomStream = new FRandomStream(MathLibrary.RandomInteger(2147483647));
            _musicPlaying = false;
        }
    }

    [UFunction(FunctionFlags.BlueprintCallable)]
    public void Transition(ETransitionType transitionType)
    {
        if (!TransitionWidgetInstance.IsInViewport())
        {
            TransitionWidgetInstance.AddToViewport();
        }

        if (transitionType == ETransitionType.In)
        {
            TransitionWidgetInstance.TransitionIn();
        }
        else
        {
            TransitionWidgetInstance.TransitionOut();
        }
    }
    
    public async void OpenLevel(TSoftObjectPtr<UWorld> level)
    {
        try
        {
            Transition(ETransitionType.In);
            await Task.Delay(TimeSpan.FromSeconds(1.1)).ConfigureWithUnrealContext();
            UGameplayStatics.OpenLevelBySoftObjectPtr(level);
        }
        catch (Exception e)
        {
            LogCropout.Log(e.Message);
        }
    }

    public void UpdateAllVillagers()
    {
        SaveObject.Villagers.Clear();
        
        UGameplayStatics.GetAllActorsOfClass<ACropoutVillager>(out IList<ACropoutVillager> pawns);
        foreach (ACropoutVillager pawn in pawns)
        {
            FVillagerSaveData entry = new FVillagerSaveData
            {
                Transform = pawn.ActorLocation,
                Task = pawn.Tags[0],
            };
            
            SaveObject.Villagers.Add(entry);
        }
        
        SaveGame();
    }

    public void UpdateAllInteractables()
    {
        CaptureInteractables();
        SaveGame();
    }

    private void CaptureInteractables()
    {
        SaveObject.Interactables.Clear();

        UGameplayStatics.GetAllActorsOfClass<AInteractable>(out IList<AInteractable> interactables);

        foreach (AInteractable interactable in interactables)
        {
            if (interactable.ActorHasTag("PlacementMode"))
            {
                continue;
            }

            FInteractableSaveData entry;
            entry.Transform = interactable.ActorTransform;
            entry.Type = interactable.Class;
            entry.Health = interactable.ProgressionState;
            entry.Tag = interactable.Tags.Count > 0 ? interactable.Tags[0] : FName.None;
            
            SaveObject.Interactables.Add(entry);
        }
    }

    public void UpdateAllResources(TMap<EResourceType, int> resources, bool includeInteractables = false)
    {
        SaveObject.Resources.Clear();
        
        foreach (KeyValuePair<EResourceType, int> resource in resources)
        {
            SaveObject.Resources.Add(resource.Key, resource.Value);
        }

        if (includeInteractables)
        {
            CaptureInteractables();
        }

        SaveGame();
    }

    private static bool IsComplete(UCropoutSaveObject save) =>
        save.Villagers.Count > 0 && save.Interactables.Count > 0 && save.Resources.Count > 0;

    public void SaveGame()
    {
        // Resources, villagers and buildings are populated in separate spawning callbacks.
        if (!IsComplete(SaveObject))
        {
            return;
        }

        // Coalesce changes to SaveObject while the previous snapshot is being written.
        if (_saveInFlight)
        {
            _savePending = true;
            return;
        }

        UAsyncActionHandleSaveGame saveGameAction =
            UAsyncActionHandleSaveGame.AsyncSaveGameToSlot(SaveObject, "SAVE", 0);
        saveGameAction.Completed += OnSaved;
        _saveInFlight = true;
        saveGameAction.Activate();
    }

    [UFunction]
    public void OnSaved(USaveGame saveGame, bool success)
    {
        _saveInFlight = false;
        if (_savePending)
        {
            _savePending = false;
            SaveGame();
            return;
        }

        if (success && saveGame == SaveObject && IsComplete(SaveObject))
        {
            HasSave = true;
        }
    }

    [UFunction(FunctionFlags.BlueprintCallable)]
    public void PlayMusic(USoundBase sound, float volume, bool persist)
    {
        if (_musicPlaying)
        {
            return;
        }
        
        UAudioModulationStatics.SetGlobalControlBusMixValue(WinLoseBus, 0.5f, 0.0f);
        UAudioModulationStatics.SetGlobalControlBusMixValue(MusicStopBus, 0.0f, 0.0f);

        Audio = UGameplayStatics.CreateSound2D(sound, volume, 1.0f, 0.0f, null, persist);
        if (Audio == null)
        {
            return;
        }

        Audio.Play(0.0f);
        _musicPlaying = true;
    }

    public void StopMusic()
    {
        _musicPlaying = false;
        UAudioModulationStatics.SetGlobalControlBusMixValue(PianoBus, 1.0f, 0.0f);
    }

    public void ClearSave(bool clearSeed)
    {
        _savePending = false;
        SaveObject.ClearSave();

        if (clearSeed)
        {
            int randomInt = MathLibrary.RandomInteger(2147483647);
            SaveObject.RandomStream = new FRandomStream(randomInt);
        }

        HasSave = false;
    }

    public void LoadLevel()
    {
        HasSave = true;
    }

    public void BeginBuild(TSubclassOf<AInteractable> targetClass, IDictionary<EResourceType, int> resourceCost)
    {
    }

    public void SwitchBuildMode(bool switchBuildMode)
    {
        throw new NotImplementedException();
    }

    public void AddUI(TSubclassOf<UCommonActivatableWidget> widget)
    {
        throw new NotImplementedException();
    }

    public void RemoveCurrentUILayer()
    {
        throw new NotImplementedException();
    }
}
