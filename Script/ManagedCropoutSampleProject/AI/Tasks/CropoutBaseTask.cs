using UnrealSharp.AIModule;
using UnrealSharp.Attributes;
using UnrealSharp.Engine;

namespace ManagedCropoutSampleProject.AI.Tasks;

[UClass]
public partial class UCropoutBaseTask : UBTTask_BlueprintBase
{
    private Action? _pendingWork;

    protected void WaitForWork(float seconds, Action onComplete)
    {
        if (seconds <= 0)
        {
            onComplete();
            return;
        }

        // UE clears timers bound to this task on abort, completion and instance destruction.
        _pendingWork = onComplete;
        if (!SystemLibrary.SetTimer(OnWorkTimerElapsed, seconds, false).IsValid())
        {
            _pendingWork = null;
            FinishExecute(false);
        }
    }

    [UFunction]
    private void OnWorkTimerElapsed()
    {
        Action? work = _pendingWork;
        _pendingWork = null;
        if (IsTaskExecuting() && !IsTaskAborting())
        {
            work?.Invoke();
        }
    }

    public override void ReceiveAbortAI(AAIController ownerController, APawn controlledPawn)
    {
        _pendingWork = null;
        FinishAbort();
    }
}
