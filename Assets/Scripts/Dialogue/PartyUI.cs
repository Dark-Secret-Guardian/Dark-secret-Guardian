using TMPro;
using UnityEngine;
using static Ink;

public partial class DialogueUI
{
    RectTransform leaderMark;
    static readonly string[] roles = { "行旅者", "采药人", "守路人", "信使" };
    static readonly string[] stories = {
        "带着一只缺口碗，沿着山泉找到了红袖的酒馆。",
        "记得每种药草开花的日子，也记得山泉原来的味道。",
        "修了七年山路。他知道，停井的第一夜谁家会断炊。",
        "往来于矿区和城镇之间。她的邮袋里藏着两封请愿书。"
    };

    void PartyBar()
    {
        int count=gm.Session.Count;
        ButtonAt(page,"party","同行者   "+count+" / 4     T",W-590,H-83,211,54,()=>Party(),false,21);
        var nameplate=Box(page,27,137, count>1 ? 360 : 213,43,A(Dark,.92f));
        Diamond(nameplate.transform,22,21,10,PartyStyle.Accent(gm.Actor.Profile));
        Label(nameplate.transform,gm.Actor.Name+"   /   "+roles[gm.Actor.Profile],41,0,170,43,20,Paper);
        if(count>1)
        {
            Label(nameplate.transform,"Tab  切换领队",212,0,144,43,18,Gold);
            leaderMark=Diamond(page,0,0,15,Pine).rectTransform;
            Diamond(leaderMark,7.5f,7.5f,9,Gold);
            UpdateLeaderMark();
        }
        else leaderMark=null;
    }

    void UpdateLeaderMark()
    {
        if(!leaderMark) return;
        var head=hero.GetComponent<SpriteRenderer>().bounds;
        var viewport=Camera.main.WorldToViewportPoint(new Vector3(head.center.x,head.max.y,0));
        leaderMark.anchoredPosition=new Vector2(viewport.x*W,(viewport.y-1)*H+12);
    }

    void Lead(Traveler next)
    {
        if(Busy || (mode!=Mode.Party && mode!=Mode.World)) return;
        actors.Capture();
        if(!gm.Session.Select(next.Id)) return;
        gm.RefreshUI();
        Chime(1.15f);
        World();
        Save(Auto);
    }

    void Party(string message=null)
    {
        Begin(Mode.Party,()=>Party(message),World);
        actors.Capture();
        Box(page,0,0,W,H,A(Dark,.57f));
        var r=Frame(page,(W-1336)/2,(H-808)/2,1336,808);
        Label(r,"同 行 者",48,30,275,64,42,Paper);
        Label(r,"本地队伍    "+gm.Session.Count+" / 4",290,42,258,48,22,Gold);
        Label(r,"全队贡献      觉醒  "+gm.Session.TeamAwakening+"      守护  "+gm.Session.TeamGuardianship,
            755,42,529,48,22,Jade,TextAlignmentOptions.MidlineRight);
        Label(r,"繁荣、生态与任务进度全队共享。觉醒、守护和灵晶归行动者，表决时合计全队贡献。",49,100,1240,38,21,Muted);
        for(int i=0;i<Journey.Capacity;i++) MemberCard(r,i);
        Label(r,message??"探索时按 Tab 切换领队。队员原地等候，进入下一张地图时一起出发。",
            49,713,989,60,21,message==null?Muted:Jade);
        ButtonAt(r,"partyBack","返回探索   T",1057,710,231,60,World,true,22);
    }

    void MemberCard(Transform root,int slot)
    {
        var member=gm.Session.At(slot);
        bool enlisted=member!=null && member.inParty;
        bool leader=member==gm.Actor;
        var tone=PartyStyle.Accent(slot);
        var card=Box(root,48+314*slot,159,298,523,leader?Hex("#21413D"):Hex("#183532")).rectTransform;
        Box(card,0,0,298,3,leader?Gold:A(tone,.44f));
        Label(card,"0"+(slot+1),20,12,64,40,18,tone);
        Label(card,leader?"领 队":enlisted?"同 行":member==null?"可招募":"休 整",155,12,122,40,18,
            leader?Gold:enlisted?Jade:Muted,TextAlignmentOptions.MidlineRight);
        var image=Box(card,79,22,140,140,Color.white);
        image.sprite=actors.Portrait;
        image.material=PartyStyle.MaterialFor(slot);
        image.preserveAspect=true;
        Label(card,Traveler.NameOf(slot)+"   ·   "+roles[slot],10,165,278,46,26,tone,TextAlignmentOptions.Center);
        var attrs=member?.attributes??Traveler.BaseAttributes(slot);
        Label(card,$"力 {attrs.strength}     敏 {attrs.dexterity}     体 {attrs.constitution}\n智 {attrs.intelligence}     感 {attrs.wisdom}     魅 {attrs.charisma}",
            8,220,282,65,20,Paper,TextAlignmentOptions.Center);
        Box(card,21,295,256,1,A(tone,.35f));
        if(member!=null)
        {
            Label(card,$"觉醒 {member.awakening}    守护 {member.guardianship}    灵晶 {member.crystals}",
                12,306,274,42,19,Paper,TextAlignmentOptions.Center);
            Label(card,"体力    "+member.combatant.currentHp+" / "+member.combatant.maxHp,18,349,262,38,19,Muted,TextAlignmentOptions.Center);
        }
        else Label(card,stories[slot],25,306,248,84,19,Muted,TextAlignmentOptions.Center);

        if(leader)
        {
            Label(card,"当前操控",19,400,260,49,22,Gold,TextAlignmentOptions.Center);
            string recent=string.IsNullOrEmpty(member.lastAction) ? "切换领队后可休整" : member.lastAction;
            Label(card,recent,18,444,262,64,17,Muted,TextAlignmentOptions.Center);
        }
        else if(enlisted)
        {
            ButtonAt(card,"lead"+slot,"切换为领队",19,400,260,49,()=>Lead(member),true,21);
            ButtonAt(card,"give"+slot,"赠予 1 灵晶",19,458,159,46,()=>{
                if(gm.Session.Transfer(gm.Actor.Id,member.Id,1))
                    PartyChanged(gm.Actor.Name+" 给了 "+member.Name+" 一枚灵晶。");
            },false,18).interactable=gm.Actor.crystals>0;
            ButtonAt(card,"rest"+slot,"休整",186,458,93,46,()=>{
                if(!gm.Session.Rest(member.Id)) return;
                actors.Hide(member);
                PartyChanged(member.Name+" 暂时休整，随时可以归队。");
            },false,19);
        }
        else
        {
            ButtonAt(card,"join"+slot,member==null?"邀请同行":"重新归队",19,400,260,49,()=>{
                var traveler=gm.Session.Recruit(slot);
                if(traveler==null)return;
                actors.Join(traveler);
                PartyChanged(traveler.Name+" 加入了队伍。");
            },false,21);
            Label(card,member==null?"加入后可切换操控":"保留个人进度",16,458,266,42,18,Muted,TextAlignmentOptions.Center);
        }
    }

    void PartyChanged(string message)
    {
        gm.RefreshUI();
        Save(Auto);
        Party(message+"   已自动存档");
    }
}
