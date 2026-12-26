using ManagedCropoutSampleProject.Core.GameMode;
using ManagedCropoutSampleProject.Interactable;
using UnrealSharp.AIModule;
using UnrealSharp.Attributes;
using UnrealSharp.CoreUObject;
using UnrealSharp.Engine;

namespace ManagedCropoutSampleProject.AI.Tasks;

[UClass]
public partial class UDeliverResourceTask : UCropoutBaseTask
{
    [UProperty(PropertyFlags.EditInstanceOnly)]
    public partial FBlackboardKeySelector GiveTo { get; set; }
    
    [UProperty(PropertyFlags.EditInstanceOnly)]
    public partial FBlackboardKeySelector TakeFrom { get; set; }
    
    public override void ReceiveExecuteAI(AAIController ownerController, APawn controlledPawn)
    {
        AActor takeFromActor = UBTFunctionLibrary.GetBlackboardValueAsActor(this, TakeFrom);
        AActor giveToActor = UBTFunctionLibrary.GetBlackboardValueAsActor(this, GiveTo);
        
        if (takeFromActor == null || giveToActor == null)
        {
            FinishExecute(false);
            return;
        }
        
        if (controlledPawn is not IVillager villager)
        {
            FinishExecute(false);
            return;
        }

        float delay = villager.PlayDeliverAnim();

        WaitForWork(delay, () => CompleteDelivery(takeFromActor, giveToActor));
    }

    private void CompleteDelivery(AActor takeFromActor, AActor giveToActor)
    {
        if (!giveToActor.IsValid() || World.GameMode is not IResourceInterface giveToInterface)
        {
            FinishExecute(false);
            return;
        }
        
        if (!takeFromActor.IsValid() || takeFromActor is not IResourceInterface takeFromInterface)
        {
            FinishExecute(false);
            return;
        }
        
        takeFromInterface.RemoveResource(out KeyValuePair<EResourceType, int> pair);
        giveToInterface.AddResource(pair);
        FinishExecute(true);
    }
}
