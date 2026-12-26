using UnrealSharp.AIModule;
using UnrealSharp.Attributes;
using UnrealSharp.Engine;

namespace ManagedCropoutSampleProject.AI.Tasks;

[UClass]
public partial class UReturnToIdleTask : UCropoutBaseTask
{
    public override void ReceiveExecuteAI(AAIController ownerController, APawn controlledPawn)
    {
        if (controlledPawn is not ACropoutVillager villager)
        {
            FinishExecute(false);
            return;
        }

        FinishExecute(true);
        villager.ReturnToDefaultBT();
    }
}
