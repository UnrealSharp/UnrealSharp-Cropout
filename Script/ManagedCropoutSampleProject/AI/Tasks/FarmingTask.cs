using ManagedCropoutSampleProject.Interactable;
using UnrealSharp.AIModule;
using UnrealSharp.Attributes;
using UnrealSharp.Core;
using UnrealSharp.Engine;

namespace ManagedCropoutSampleProject.AI.Tasks;

[UClass]
public partial class UFarmingTask : UCropoutBaseTask
{
    [UProperty(PropertyFlags.EditInstanceOnly)]
    public partial FBlackboardKeySelector Crop { get; set; }

    private FName _tagState;

    public override void ReceiveExecuteAI(AAIController ownerController, APawn controlledPawn)
    {
        AActor cropActor = UBTFunctionLibrary.GetBlackboardValueAsActor(this, Crop);
        
        if (cropActor == null)
        {
            FinishExecute(false);
            return;
        }

        if (!cropActor.ActorHasTag("Ready") && !cropActor.ActorHasTag("Harvest"))
        {
            UBTFunctionLibrary.ClearBlackboardValue(this, Crop);
            FinishExecute(true);
            return;
        }
        
        if (cropActor is not AInteractable interactable) 
        {
            FinishExecute(false);
            return;
        }

        _tagState = cropActor.Tags[1];
        float duration = interactable.Interact();

        if (controlledPawn is not IVillager villager)
        {
            FinishExecute(false);
            return;
        }
        
        villager.PlayWorkAnim(duration);
        WaitForWork(duration, CompleteFarmingStep);
    }

    private void CompleteFarmingStep()
    {
        if (_tagState == "Harvest")
        {
            FinishExecute(false);
        }
        else
        {
            UBTFunctionLibrary.ClearBlackboardValue(this, Crop);
            FinishExecute(true);
        }
    }
}
