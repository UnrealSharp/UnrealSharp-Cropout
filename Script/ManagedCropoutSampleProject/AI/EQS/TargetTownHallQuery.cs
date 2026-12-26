using ManagedCropoutSampleProject.Interactable.Buildings;
using UnrealSharp.AIModule;
using UnrealSharp.Attributes;
using UnrealSharp.CoreUObject;
using UnrealSharp.Engine;
using UnrealSharp.NavigationSystem;

namespace ManagedCropoutSampleProject.AI.EQS;

[UClass]
public partial class UTargetTownHallQuery : UEnvQueryContext_BlueprintBase
{
    public override void ProvideSingleLocation(UObject querierObject, AActor querierActor, out FVector resultingLocation)
    {
        ATownHall townHall = UGameplayStatics.GetActorOfClass<ATownHall>();
        
        if (townHall == null)
        {
            resultingLocation = FVector.Zero;
            return;
        }

        // The town hall blocks navigation. Its footprint can cover the entire EQS grid.
        townHall.GetActorBounds(true, out _, out FVector extent);
        FVector location = townHall.ActorLocation;
        if (!UNavigationSystemV1.ProjectPointToNavigation(location, out resultingLocation,
                null!, default, extent * 2))
        {
            resultingLocation = location;
        }
    }
}
