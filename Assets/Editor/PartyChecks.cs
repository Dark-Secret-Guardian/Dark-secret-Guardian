using System;
using UnityEditor;
using UnityEngine;

/// <summary>从工具菜单或 -executeMethod PartyChecks.Run 执行，不接触玩家的本地槽位。</summary>
public static class PartyChecks
{
    static void Check(bool value,string label)
    {
        if (!value) throw new InvalidOperationException("队伍测试未通过 / "+label);
    }

    [MenuItem("Tools/艾瑟瑞亚/验证队伍与存档")]
    public static void Run()
    {
        var party = Journey.Begin();
        var first = party.Active;
        var second = party.Recruit(1);
        Check(!party.Rest(first.Id) && party.Count==2,"不能让当前角色离队");
        Check(party.Recruit(2)!=null && party.Recruit(3)!=null && party.Count==4,"四人队伍");
        Check(party.Recruit(1)==null && party.Recruit(4)==null && party.Recruit(-1)==null,"拒绝重复和越界");
        Check(!party.Select("unknown") && party.Active==first,"拒绝错误 ID");
        Check(party.Transfer(first.Id,second.Id,3) && !party.Transfer(second.Id,first.Id,4) &&
            !party.Transfer(second.Id,first.Id,-1) && !party.Transfer(first.Id,first.Id,2),"转账条件");
        Check(party.Select(second.Id) && party.Next()==party.At(2),"切换领队");
        Check(party.Apply(first.Id,3,-5,12,4,2) && first.awakening==22 && first.crystals==19 &&
            second.awakening==10 && second.crystals==3,"异步结算仍归行动者");
        Check(!party.Apply(second.Id,5,-5,3,1,-4) && party.world.prosperity==53 &&
            party.world.ecology==70 && second.crystals==3,"余额不足不改变世界");
        Check(party.world.quests.SetFlag("cup") && !party.world.quests.SetFlag("cup") &&
            !Journey.Begin().world.quests.HasFlag("cup"),"证据不重复且不跨旅程");
        Check(party.Rest(first.Id) && !party.Select(first.Id) &&
            !party.Apply(first.Id,1,1,1,1) && !party.Transfer(second.Id,first.Id,1),"休整隔离");
        Check(party.TeamAwakening==22 && party.TeamGuardianship==14,"休整保留净贡献");
        second.combatant.TakeDamage(2);
        second.position=new Vector2(1.25f,-2.5f);
        party.At(3).position=new Vector2(-4,1);
        party.world.journal.Add("井壁调查");
        var saved=SaveData.Encode(party,"Street");
        var loaded=SaveData.Decode(saved).journey;
        Check(loaded.Count==3 && loaded.Active.Id==second.Id && loaded.Active.position==second.position &&
            loaded.At(3).position==party.At(3).position && loaded.Active.combatant.currentHp==8 &&
            loaded.Active.attributes.wisdom==13 && loaded.world.journal[0]=="井壁调查" &&
            loaded.world.quests.HasFlag("cup"),"跨场景队伍快照");
        Check(loaded.Recruit(0).Id==first.Id && loaded.At(0).crystals==19 &&
            loaded.TeamAwakening==22 && loaded.Count==4,"归队不重置");
        Check(SaveData.Decode(saved.Replace(second.Id,first.Id))==null &&
            SaveData.Decode(saved.Replace("Street","InvalidScene"))==null &&
            SaveData.Decode("{")==null,"拒绝无效存档");

        const string solo=@"{""version"":2,""scene"":""Exchange"",""x"":1.5,""y"":-2,""crystals"":37,
            ""strength"":10,""dexterity"":11,""constitution"":12,""intelligence"":13,""wisdom"":14,""charisma"":15,
            ""prosperity"":63,""ecology"":90,""awakening"":34,""guardianship"":20,
            ""flags"":[""request"",""paid""],""journal"":[""酒馆酬劳""]}";
        var old=SaveData.Decode(solo);
        Check(old.version==3 && old.scene=="Exchange" && old.journey.Count==1 &&
            old.journey.Active.attributes.wisdom==14 && old.journey.Active.position==new Vector2(1.5f,-2) &&
            old.journey.TeamAwakening==34 && old.journey.Active.crystals==37 &&
            old.journey.world.quests.HasFlag("paid") && old.journey.world.journal.Count==1,"旧单人档升级");
        Debug.Log("PARTY CHECKS OK");
    }
}
