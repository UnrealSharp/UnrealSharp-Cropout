using ManagedCropoutSampleProject.Interactable;
using UnrealSharp.AIModule;
using UnrealSharp.Attributes;
using UnrealSharp.CoreUObject;
using UnrealSharp.Engine;

namespace ManagedCropoutSampleProject.AI.Tasks;

[UClass]
public partial class UProgressConstructionTask : UCropoutBaseTask
{
    [UProperty(PropertyFlags.EditInstanceOnly)]
    public partial FBlackboardKeySelector TargetBuild { get; set; }
    
    public override void ReceiveExecuteAI(AAIController ownerController, APawn controlledPawn)
    {
        ACropoutVillager villager = (ACropoutVillager) controlledPawn;
        villager.PlayWorkAnim(1.0f);
        
        WaitForWork(1.0f, CompleteConstructionStep);
    }

    private void CompleteConstructionStep()
    {
        AActor foundTarget = UBTFunctionLibrary.GetBlackboardValueAsActor(this, TargetBuild);

        if (!foundTarget.IsValid() || foundTarget is not AInteractable interactable)
        {
            FinishExecute(false);
            return;
        }

        float workTime = interactable.Interact();
        if (workTime <= 0.0f)
        {
            UBTFunctionLibrary.ClearBlackboardValue(this, TargetBuild);
        }

        FinishExecute(true);
    }
}
