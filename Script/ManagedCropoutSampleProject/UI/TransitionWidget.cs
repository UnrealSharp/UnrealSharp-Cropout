using UnrealSharp.Attributes;
using UnrealSharp.Core.Attributes;
using UnrealSharp.UMG;

namespace ManagedCropoutSampleProject.UI;

[UClass]
public partial class UTransitionWidget : UUserWidget
{
    [UProperty(PropertyFlags.Transient), BindWidgetAnim]
    public partial UWidgetAnimation FadeAnimation { get; set; }

    private bool _fadingOut;

    public void TransitionIn()
    {
        _fadingOut = false;
        PlayAnimation(FadeAnimation);
    }
    
    public void TransitionOut()
    {
        _fadingOut = true;
        PlayAnimation(FadeAnimation, 0.0f, 1, EUMGSequencePlayMode.Reverse);
    }

    public override void OnAnimationFinished(UWidgetAnimation animation)
    {
        base.OnAnimationFinished(animation);
        if (_fadingOut && animation == FadeAnimation)
        {
            RemoveFromParent();
        }
    }
}
