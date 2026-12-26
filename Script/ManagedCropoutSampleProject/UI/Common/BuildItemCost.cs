using ManagedCropoutSampleProject.Interactable;
using UnrealSharp;
using UnrealSharp.Attributes;
using UnrealSharp.CommonUI;
using UnrealSharp.Core.Attributes;
using UnrealSharp.Engine;
using UnrealSharp.UMG;

namespace ManagedCropoutSampleProject.UI.Common;

[UClass]
public partial class UBuildItemCostWidget : UUserWidget
{
    [UProperty, BindWidget]
    protected partial UCommonTextBlock C_Cost { get; set; }
    
    [UProperty, BindWidget]
    protected partial UCommonLazyImage C_Icon { get; set; }
    
    [UProperty(PropertyFlags.EditDefaultsOnly)]
    protected partial TMap<EResourceType, TSoftObjectPtr<UTexture2D>> ResourceIcons { get; set; }
    
    public void InitializeFromResourceCost(KeyValuePair<EResourceType, int> resourceCost)
    {
        if (ResourceIcons.TryGetValue(resourceCost.Key, out var icon) && icon.LoadSynchronous() is UTexture2D texture)
        {
            C_Icon.SetBrushFromTexture(texture);
        }
        
        C_Cost.Text = resourceCost.Value.ToString();
    }
}
