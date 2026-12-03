using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader.Config.UI;
using Terraria.ModLoader.UI;

namespace PalicoCompanion.Systems;

public sealed class CompanionDialogueClearElement : ConfigElement<bool> {
    bool confirming,cleared;
    static bool Available=>!Main.gameMenu&&!Main.dedServ&&Main.LocalPlayer.active;
    static string Text(string key)=>Language.GetTextValue("Mods.PalicoCompanion.Configs.CompanionDialogueConfig.ClearConversations."+key);
    public override void OnBind() {
        base.OnBind();
        Height.Set(40,0);DrawLabel=false;
        var button=new UIAutoScaleTextTextPanel<string>(Label,.8f);
        button.SetPadding(4);
        button.Left.Set(8,0);button.Top.Set(4,0);
        button.Width.Set(-16,1);button.Height.Set(32,0);
        ConfigTypography.Apply(button,()=>Available?Color.White:Color.Gray);
        button.OnLeftClick+=(_,_)=>{
            if(!Available||cleared)return;
            if(!confirming)confirming=true;
            else {
                CompanionLlmDialogue.Forget(Main.LocalPlayer.GetModPlayer<CompanionPlayer>());
                confirming=false;cleared=true;
            }
            SoundEngine.PlaySound(SoundID.MenuTick);
        };
        button.OnUpdate+=_=>{
            if(!button.IsMouseHovering){confirming=false;cleared=false;}
            button.SetText(!Available?Text("EnterWorld"):cleared?Text("Done"):confirming?Text("Confirm"):Label);
            button.BackgroundColor=Available&&button.IsMouseHovering?UICommon.DefaultUIBlueMouseOver:UICommon.DefaultUIBlue;
        };
        Append(button);
    }
}
