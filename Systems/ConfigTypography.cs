using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.ModLoader.Config.UI;
using Terraria.ModLoader.UI;
using Terraria.UI;
using Terraria.UI.Chat;

namespace PalicoCompanion.Systems;

// Keep the native enum selector, popup, input handling and save flow. Only its
// labels differ: our settings use the same ItemStack font and .8 scale as the
// surrounding ConfigElement labels. tML does not expose a font option here.
public sealed class ConfigTypography : ModSystem {
    Hook bindHook, optionsHook, dropdownHook;
    PropertyInfo boundItem, chooserPanel, optionChoice;
    delegate void Bind(ConfigElement self);
    delegate void BindDetour(Bind original, ConfigElement self);
    delegate List<UIAutoScaleTextTextPanel<string>> Options(ConfigElement self);
    delegate List<UIAutoScaleTextTextPanel<string>> OptionsDetour(Options original, ConfigElement self);

    public override void Load() {
        if(Main.dedServ)return;
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        var type=typeof(ConfigElement).Assembly.GetType("Terraria.ModLoader.Config.UI.EnumElement2");
        var bind=type?.GetMethod("OnBind",flags);
        var options=type?.GetMethod("CreateDefinitionOptionElementList",flags);
        boundItem=typeof(ConfigElement).GetProperty("Item",flags);
        if(bind==null||options==null||boundItem==null) {
            Mod.Logger.Warn("Settings typography adapter unavailable; using native dropdown typography.");return;
        }
        bindHook=new Hook(bind,(BindDetour)OnBind);
        optionsHook=new Hook(options,(OptionsDetour)CreateOptions);
        var show=type.GetMethod("ShowDropdown",flags);
        chooserPanel=type.GetProperty("ChooserPanel",flags);
        optionChoice=type.GetProperty("OptionChoice",flags);
        if(show!=null&&chooserPanel!=null&&optionChoice!=null)
            dropdownHook=new Hook(show,(BindDetour)ShowDropdown);
    }
    public override void Unload(){bindHook?.Dispose();optionsHook?.Dispose();dropdownHook?.Dispose();boundItem=chooserPanel=optionChoice=null;}
    bool IsOurs(ConfigElement element)=>boundItem.GetValue(element) is CompanionConfig or CompanionBalanceConfig or CompanionDialogueConfig;
    void OnBind(Bind original,ConfigElement self) {
        original(self);
        if(boundItem.GetValue(self) is CompanionDialogueConfig dialogue)CompanionThinkingOptions.Bind(self,dialogue);
        if(IsOurs(self))foreach(var panel in self.Children.OfType<UIAutoScaleTextTextPanel<string>>())Apply(panel);
    }
    List<UIAutoScaleTextTextPanel<string>> CreateOptions(Options original,ConfigElement self) {
        var options=original(self);
        if(IsOurs(self))foreach(var panel in options)Apply(panel);
        return options;
    }
    void ShowDropdown(Bind original,ConfigElement self) {
        original(self);
        if(!IsOurs(self))return;
        var popup=(UIElement)chooserPanel.GetValue(self);
        var choice=(UIElement)optionChoice.GetValue(self);
        // The native popup is clipped by the settings list. Open above a row
        // near its bottom instead of putting the choices outside the viewport.
        float topLimit=float.NegativeInfinity,bottomLimit=float.PositiveInfinity;
        for(var parent=popup.Parent;parent!=null;parent=parent.Parent) {
            if(!parent.OverflowHidden)continue;
            var viewport=parent.GetInnerDimensions();
            topLimit=Math.Max(topLimit,viewport.Y);
            bottomLimit=Math.Min(bottomLimit,viewport.Y+viewport.Height);
        }
        popup.Recalculate();
        var box=popup.GetDimensions();
        if(bottomLimit-topLimit>=box.Height && box.Y+box.Height>bottomLimit) {
            float top=Math.Clamp(choice.GetDimensions().Y-box.Height-4,topLimit,bottomLimit-box.Height);
            popup.Top.Pixels+=top-box.Y;
            popup.Recalculate();
        }
    }
    internal static void Apply(UIAutoScaleTextTextPanel<string> panel,Func<Color> color=null) {
        panel.TextColor=Color.Transparent;
        panel.Append(new ConfigChoiceLabel(panel,color));
    }
}

// A noninteractive label; native parent receives all clicks, including popup dismissal.
internal sealed class ConfigChoiceLabel : UIElement {
    readonly UIAutoScaleTextTextPanel<string> choice;
    readonly Func<Color> color;
    internal const float Scale=.8f;
    internal ConfigChoiceLabel(UIAutoScaleTextTextPanel<string> choice,Func<Color> color) {
        this.choice=choice;this.color=color;IgnoresMouseInteraction=true;
        Width.Set(0,1);Height.Set(0,1);
    }
    protected override void DrawSelf(SpriteBatch batch) {
        var rect=choice.UseInnerDimensions?choice.GetInnerDimensions():choice.GetDimensions();
        var font=FontAssets.ItemStack.Value;
        float width=font.MeasureString(choice.Text).X*Scale;
        // Match the native 30-high config row, centering that same text area
        // in taller controls such as the preset buttons.
        var at=new Vector2(rect.X+(rect.Width-width)/2,rect.Y+(rect.Height-30)/2+8);
        ChatManager.DrawColorCodedStringWithShadow(batch,font,choice.Text,at,color?.Invoke()??Color.White,0,Vector2.Zero,new Vector2(Scale));
    }
}
