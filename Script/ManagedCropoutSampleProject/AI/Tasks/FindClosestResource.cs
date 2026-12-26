using UnrealSharp;
using UnrealSharp.AIModule;
using UnrealSharp.Attributes;
using UnrealSharp.Core;
using UnrealSharp.Core.Attributes;
using UnrealSharp.CoreUObject;
using UnrealSharp.Engine;
using UnrealSharp.NavigationSystem;

namespace ManagedCropoutSampleProject.AI.Tasks;

[UClass]
public partial class UFindClosestResource : UCropoutBaseTask
{
    public UFindClosestResource()
    {
        UseBlackBoardClass = true;
        UseBlackBoardTag = true;
    }
    
    [UProperty(PropertyFlags.EditInstanceOnly)]
    public partial FBlackboardKeySelector Target { get; set; }

    [UProperty(PropertyFlags.EditInstanceOnly)]
    public partial FBlackboardKeySelector NearestTo { get; set; }
    
    [UProperty(PropertyFlags.EditInstanceOnly)]
    public partial FBlackboardKeySelector TargetClass { get; set; }
    
    [UProperty(PropertyFlags.EditInstanceOnly), Category("Search Settings")]
    public partial bool UseBlackBoardClass { get; set; }
    
    [UProperty(PropertyFlags.EditInstanceOnly), Category("Search Settings"), UMetaData("EditCondition", "UseBlackBoardClass")]
    public partial TSubclassOf<AActor> ManualClass { get; set; }
    
    [UProperty(PropertyFlags.EditInstanceOnly), Category("Tag")]
    public partial FName TagFiler { get; set; }
    
    [UProperty(PropertyFlags.EditInstanceOnly), Category("Tag")]
    public partial FBlackboardKeySelector BlackBoardTag { get; set; }
    
    [UProperty(PropertyFlags.EditInstanceOnly), Category("Tag")]
    partial bool UseBlackBoardTag { get; set; }
    
    public override void ReceiveExecute(AActor ownerActor)
    {
        AActor foundActor = UBTFunctionLibrary.GetBlackboardValueAsActor(this, Target);

        if (foundActor != null && foundActor.IsValid())
        {
            FinishExecute(true);
            return;
        }

        TSubclassOf<AActor> classToSearchFor;
        if (UseBlackBoardClass)
        {
            TSubclassOf<UObject> foundClass = UBTFunctionLibrary.GetBlackboardValueAsClass(this, TargetClass);

            if (!foundClass.IsValid)
            {
                FinishExecute(false);
                return;
            }
            
            classToSearchFor = foundClass.As<AActor>();
        }
        else
        {
            classToSearchFor = ManualClass;
        }

        FName tag;
        if (UseBlackBoardTag)
        {
            tag = UBTFunctionLibrary.GetBlackboardValueAsName(this, BlackBoardTag);
        }
        else
        {
            tag = TagFiler;
        }

        IList<AActor> foundActors;
        if (tag.IsNone)
        {
            UGameplayStatics.GetAllActorsOfClass(classToSearchFor, out foundActors);
        }
        else
        {
            UGameplayStatics.GetAllActorsOfClassWithTag(classToSearchFor, tag, out foundActors);
        }
        
        if (foundActors.Count == 0)
        {
            FinishExecute(false);
            return;
        }
        
        AActor nearestActor = UBTFunctionLibrary.GetBlackboardValueAsActor(this, NearestTo);
        if (nearestActor == null)
        {
            FinishExecute(false);
            return;
        }
        FVector nearestLocation = nearestActor.ActorLocation;
        FVector pathStart = ownerActor is AAIController { ControlledPawn: { } pawn }
            ? pawn.ActorLocation : ownerActor.ActorLocation;
        
        while (foundActors.Count > 0)
        {
            AActor nearestActorItr = UGameplayStatics.FindNearestActor(nearestLocation, foundActors, out _);
            if (nearestActorItr == null)
            {
                break;
            }
            // Rank by distance to the town, but test the route from the villager to the edge of the obstacle.
            nearestActorItr.GetActorBounds(true, out _, out FVector extent);
            if (UNavigationSystemV1.ProjectPointToNavigation(nearestActorItr.ActorLocation,
                    out FVector end, null!, default, extent * 2))
            {
                UNavigationPath path = UNavigationSystemV1.FindPathToLocationSynchronously(pathStart, end);
                if (path != null && path.IsValid() && !path.IsPartial())
                {
                    UBTFunctionLibrary.SetBlackboardValueAsObject(this, Target, nearestActorItr);
                    FinishExecute(true);
                    return;
                }
            }
            foundActors.Remove(nearestActorItr);
        }
        
        FinishExecute(false);
    }
}
