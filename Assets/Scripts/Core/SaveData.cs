using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>整个旅程的快照。旧版只读，新版写入单独的槽位。</summary>
[Serializable]
public sealed class SaveData
{
    public const string Auto = "Spring.v3.auto";
    public const string Manual = "Spring.v3.manual";
    public int version;
    public string scene, stamp;
    public Journey journey;

    public static SaveData Read(string slot)
    {
        var result = Decode(PlayerPrefs.GetString(slot,""));
        if (result != null || PlayerPrefs.HasKey(slot)) return result;
        if (slot == Auto) return Decode(PlayerPrefs.GetString("Spring.v2.auto",""));
        if (slot == Manual) return Decode(PlayerPrefs.GetString("Spring.v2.manual",""));
        return null;
    }

    public static SaveData Decode(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            var data = JsonUtility.FromJson<SaveData>(json);
            if (data == null || !KnownMap(data.scene)) return null;
            if (data.version == 2)
            {
                data.journey = JsonUtility.FromJson<SoloSave>(json).Upgrade();
                data.version = 3;
            }
            return data.version == 3 && data.journey != null && data.journey.Valid() ? data : null;
        }
        catch (ArgumentException) { return null; }
    }

    static bool KnownMap(string name) =>
        name == "Tavern" || name == "Street" || name == "Wilderness" || name == "Exchange";

    public static string Encode(Journey state,string map)
    {
        if (!KnownMap(map) || state == null || !state.Valid())
            throw new ArgumentException("无法保存无效的场景或队伍");
        return JsonUtility.ToJson(new SaveData {
            version=3, scene=map, stamp=DateTime.Now.ToString("MM/dd HH:mm"), journey=state
        });
    }

    public static void Write(string slot,Journey state,string map)
    {
        PlayerPrefs.SetString(slot,Encode(state,map));
        PlayerPrefs.Save();
    }

    [Serializable]
    sealed class SoloSave
    {
#pragma warning disable 0649 // 字段由 JsonUtility 按旧版本键名填充
        public int prosperity, ecology, awakening, guardianship, crystals;
        public int strength, dexterity, constitution, intelligence, wisdom, charisma;
        public float x,y;
        public string[] flags,journal;
#pragma warning restore 0649

        public Journey Upgrade()
        {
            if (flags == null || journal == null) return null;
            var state = Journey.Begin();
            state.world.prosperity = prosperity;
            state.world.ecology = ecology;
            state.world.journal = new List<string>(journal);
            foreach (var key in flags) state.world.quests.SetFlag(key);
            var first = state.Active;
            first.position = new Vector2(x,y);
            first.crystals = crystals;
            first.awakening = awakening;
            first.guardianship = guardianship;
            first.SetAttributes(new CharacterAttributes(strength,dexterity,constitution,intelligence,wisdom,charisma));
            return state;
        }
    }
}
