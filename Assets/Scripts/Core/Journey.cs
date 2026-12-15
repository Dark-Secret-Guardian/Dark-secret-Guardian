using System;
using System.Collections.Generic;
using Aesheria.Combat;
using UnityEngine;

/// <summary>与画布、键盘和场景对象无关的冒险状态。成员 ID 在同一旅程内不随换人、休整和读档改变。</summary>
[Serializable]
public sealed class Journey
{
    public const int Capacity = 4;
    public WorldState world = new WorldState();
    [SerializeField] List<Traveler> travelers = new List<Traveler>();
    [SerializeField] string activeId;
    public IReadOnlyList<Traveler> Travelers => travelers;
    public Traveler Active => Find(activeId);
    public int Count
    {
        get { int count=0; foreach (var t in travelers) if (t.inParty) count++; return count; }
    }

    public static Journey Begin()
    {
        var journey = new Journey();
        var first = journey.Recruit(0);
        journey.activeId = first.Id;
        return journey;
    }

    public Traveler Find(string id)
    {
        foreach (var member in travelers) if (member.Id == id) return member;
        return null;
    }

    public Traveler At(int profile)
    {
        foreach (var member in travelers) if (member.Profile == profile) return member;
        return null;
    }

    public Traveler Recruit(int profile)
    {
        if (profile < 0 || profile >= Capacity || Count >= Capacity) return null;
        var member = At(profile);
        if (member == null)
        {
            member = new Traveler(profile);
            travelers.Add(member);
        }
        else if (member.inParty) return null;
        member.inParty = true;
        return member;
    }

    public bool Rest(string id)
    {
        var member = Find(id);
        if (member == null || !member.inParty || id == activeId) return false;
        member.inParty = false;
        return true;
    }

    public bool Select(string id)
    {
        var member = Find(id);
        if (member == null || !member.inParty) return false;
        activeId = id;
        return true;
    }

    public Traveler Next()
    {
        int profile = Active.Profile;
        for (int i=1; i<Capacity; i++)
        {
            var member = At((profile+i)%Capacity);
            if (member != null && member.inParty) return member;
        }
        return Active;
    }

    // 所有数值按行动者 ID 结算。延迟完成的操作也不能把奖励记给刚切换的队员。
    public bool Apply(string actorId, int prosperity, int ecology, int awakening, int guardianship, int crystals=0)
    {
        var actor = Find(actorId);
        if (actor == null || !actor.inParty || Collapsed) return false;
        long balance = (long)actor.crystals + crystals;
        if (balance < 0 || balance > int.MaxValue) return false;
        actor.crystals = (int)balance;
        world.prosperity = Mathf.Clamp(world.prosperity+prosperity,0,100);
        world.ecology = Mathf.Clamp(world.ecology+ecology,0,100);
        actor.awakening = Mathf.Clamp(actor.awakening+awakening,0,100);
        actor.guardianship = Mathf.Clamp(actor.guardianship+guardianship,0,100);
        return true;
    }

    public bool Transfer(string fromId, string toId, int amount)
    {
        var from = Find(fromId);
        var to = Find(toId);
        if (from == null || to == null || from == to || !from.inParty || !to.inParty ||
            amount <= 0 || amount > from.crystals || to.crystals > int.MaxValue-amount) return false;
        from.crystals -= amount;
        to.crystals += amount;
        return true;
    }

    public bool Collapsed => world.prosperity <= 0 || world.ecology <= 0 ||
        travelers.Exists(t => t.awakening <= 0 || t.guardianship <= 0);

    // 证据只能收集一次。表决汇总所有人实际的净变化，初始分只计一次，休整也保留贡献。
    public int TeamAwakening => TeamScore(t => t.awakening);
    public int TeamGuardianship => TeamScore(t => t.guardianship);
    int TeamScore(Func<Traveler,int> score)
    {
        int sum = Traveler.InitialScore;
        foreach (var member in travelers) sum += score(member) - Traveler.InitialScore;
        return Mathf.Clamp(sum,0,100);
    }

    public bool Valid()
    {
        if (world == null || !world.Valid || travelers == null || travelers.Count < 1 ||
            travelers.Count > Capacity) return false;
        var ids = new HashSet<string>();
        var slots = new HashSet<int>();
        foreach (var t in travelers)
            if (t == null || !t.Valid || !ids.Add(t.Id) || !slots.Add(t.Profile)) return false;
        return slots.Contains(0) && Active != null && Active.inParty;
    }
}

[Serializable]
public sealed class WorldState
{
    public int prosperity = 50, ecology = 75;
    public QuestState quests = new QuestState();
    public List<string> journal = new List<string>();
    internal bool Valid => prosperity > 0 && prosperity <= 100 && ecology > 0 && ecology <= 100 &&
        quests != null && quests.Valid && journal != null && journal.Count <= 100;
}

[Serializable]
public sealed class Traveler
{
    public const int InitialScore = 10;
    [SerializeField] string id;
    [SerializeField] int profile;
    public string Id => id;
    public int Profile => profile;
    public string Name => Names[profile];
    public bool inParty;
    public int crystals, awakening = InitialScore, guardianship = InitialScore;
    public Vector2 position;
    public CharacterAttributes attributes;
    public Combatant combatant;
    public string lastAction;

    static readonly string[] Names = { "星禾", "青岚", "砚川", "绯羽" };
    public static string NameOf(int slot) => Names[slot];

    internal Traveler(int slot)
    {
        profile = slot;
        id = Guid.NewGuid().ToString("N");
        crystals = slot == 0 ? 20 : 0;
        SetAttributes(BaseAttributes(slot));
    }

    public static CharacterAttributes BaseAttributes(int slot)
    {
        switch (slot)
        {
            case 0: return new CharacterAttributes(10,10,10,10,10,10);
            case 1: return new CharacterAttributes(8,11,10,10,13,8);
            case 2: return new CharacterAttributes(12,8,12,10,10,8);
            case 3: return new CharacterAttributes(8,12,8,10,9,13);
            default: throw new ArgumentOutOfRangeException(nameof(slot));
        }
    }

    public void SetAttributes(CharacterAttributes values)
    {
        attributes = new CharacterAttributes(values.strength, values.dexterity, values.constitution,
            values.intelligence, values.wisdom, values.charisma);
        int hp = Mathf.Max(10,10 + attributes.ConMod*2);
        combatant = new Combatant {
            name = Name, maxHp = hp, currentHp = hp, armorClass = Mathf.Max(10,10+attributes.DexMod),
            attackBonus = Mathf.Max(2,attributes.StrMod+2), damageDice = "1d8+2"
        };
    }

    internal bool Valid => !string.IsNullOrEmpty(id) && profile >= 0 && profile < Journey.Capacity &&
        crystals >= 0 && awakening > 0 && awakening <= 100 && guardianship > 0 && guardianship <= 100 &&
        Mathf.Abs(position.x) < 100 && Mathf.Abs(position.y) < 100 && attributes != null &&
        combatant != null && combatant.maxHp > 0 && combatant.currentHp >= 0 && combatant.currentHp <= combatant.maxHp;
}
