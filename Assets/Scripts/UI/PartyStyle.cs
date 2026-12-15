using UnityEngine;

// 共用行走帧，仅替换发色与衣料的调色板。材质在队伍卡片和地图之间共享。
public static class PartyStyle
{
    static readonly Material[] materials = new Material[Journey.Capacity];
    static readonly string[] tones = { "#FFD58C", "#81DDC3", "#9CC8FF", "#FAA696" };
    public static Color Accent(int profile) => Ink.Hex(tones[profile]);

    public static Material MaterialFor(int profile)
    {
        if (!materials[profile])
        {
            var shader=Resources.Load<Shader>("TravelerPalette");
            var material=new Material(shader);
            material.SetColor("_Accent",Accent(profile));
            material.SetFloat("_Tint",profile==0 ? 0 : 1);
            materials[profile]=material;
        }
        return materials[profile];
    }
}
