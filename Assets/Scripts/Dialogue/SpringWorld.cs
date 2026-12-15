using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using static Ink;

public partial class DialogueUI
{
    class Spot
    {
        public Vector2 destination;
        public Action visit;
        public RectTransform marker;
    }
    readonly List<Spot> spots = new List<Spot>();
    Spot pending;
    string encounter;
    Material landscape;
    readonly List<RectTransform> drift = new List<RectTransform>();
    bool Dry => gm.ecology <= 55;
    string NextStop => Scene==GoalScene ? Goal : Scene=="Street" ? GoalScene : "Street";

    static string PlaceName(string scene)
    {
        switch(scene)
        {
            case "Exchange":return "交易所";
            case "Wilderness":return "野外";
            case "Street":return "街道";
            default:return "酒馆";
        }
    }

    void BindScene()
    {
        hero=FindObjectOfType<PlayerMovement>();
        hero.transform.localScale=Vector3.one*.15f;
        hero.AttachShadow();
        hero.GetComponent<SpriteRenderer>().color=Hex("#FFF0D8");
        var npc=FindObjectOfType<NpcDialogueTrigger>();
        if(npc && npc.TryGetComponent<SpriteRenderer>(out var icon)) icon.enabled=false;
        encounter=FindObjectOfType<RandomEventTrigger>()?.Choose();
        if(landscape) Destroy(landscape);
        var bg=FindObjectOfType<BackgroundAutoFit>();
        var shader=Resources.Load<Shader>("SpringLight");
        if(bg && shader && shader.isSupported)
        {
            landscape=new Material(shader);
            bg.GetComponent<SpriteRenderer>().sharedMaterial=landscape;
        }
        Weather();
    }

    void Weather()
    {
        if(landscape) landscape.SetFloat("_Drought",Dry?Mathf.Lerp(.68f,1,Mathf.InverseLerp(55,20,gm.ecology)):0);
    }
    string LocalNews()
    {
        switch(Scene)
        {
            case "Street":return Dry?"井水限领":"井绳湿润";
            case "Wilderness":return Dry?"草木枯黄":Watered?"泉眼复涌":"泉眼淤塞";
            case "Exchange":return Dry?"水价高涨":Has("cut")?"灵晶满仓":"商队云集";
            default:return Dry&&Has("relief")?"分水济民":Dry||Has("cask")&&!Has("brew")?"今日停酿":"炉火正旺";
        }
    }

    void World()
    {
        Begin(Mode.World,World,()=>Notes());
        Weather();
        drift.Clear();
        if(Scene=="Wilderness" || Scene=="Street")
            for(int i=0;i<(Dry?34:17);i++)
                drift.Add(Box(page,0,0,Dry?13:4,Dry?5:4,A(Dry?Hex("#B96525"):Paper,.72f)).rectTransform);

        var stats=Frame(page,26,25,504,106);
        string[] names={"繁荣","生态","觉醒","守护"};
        int[] values={gm.prosperity,gm.ecology,gm.awakening,gm.guardianship};
        for(int i=0;i<4;i++)
        {
            float x=25+117*i;
            var tint=values[i]<=5 || (i==1 && Dry)?Red:i==0?Gold:i==1?Jade:Paper;
            Label(stats,names[i],x,17,55,45,20,Muted);
            Label(stats,values[i].ToString(),x+49,17,48,45,24,tint,TextAlignmentOptions.MidlineRight);
            Box(stats,x,69,97,6,A(Paper,.2f));
            Box(stats,x,69,.97f*values[i],6,tint);
        }
        var area=Frame(page,W/2-133,25,266,66);
        Label(area,PlaceName(Scene)+"   /   "+LocalNews(),10,0,246,66,22,Dry?Red:Paper,TextAlignmentOptions.Center);
        var goal=Frame(page,W-468,25,442,106);
        Diamond(goal,31,33,11,Gold);
        Label(goal,"泉水的价钱     /     证据  "+Evidence+" / 3",51,14,362,38,19,Gold);
        Label(goal,Objective(),24,49,396,43,23,Paper);
        var help=Box(page,27,H-81,524,52,A(Dark,.91f));
        Label(help.transform,"点击标记自动前往     /     WASD 移动     E 交互",20,0,490,52,20,Paper);
        var wallet=Box(page,W-369,H-83,144,54,A(Dark,.95f));
        Label(wallet.transform,"灵晶   "+gm.spiritCrystals,5,0,134,54,21,Gold,TextAlignmentOptions.Center);
        ButtonAt(page,"notes","旅人手记   J",W-215,H-83,188,54,()=>Notes());

        foreach(var door in FindObjectsOfType<SceneTransitionTrigger>())
        {
            string id=door.targetSceneName;
            Vector2 pos=Scene=="Tavern"? new Vector2(.915f,.60f):
                Scene=="Wilderness"? new Vector2(.11f,.76f):
                id=="Tavern"?new Vector2(.09f,.49f):
                id=="Exchange"?new Vector2(.91f,.49f):new Vector2(.5f,.252f);
            Mark(id,"去"+PlaceName(id),pos.x,pos.y,()=>Travel(id,door.spawnPointId));
        }
        var npc=FindObjectOfType<NpcDialogueTrigger>();
        switch(Scene)
        {
            case "Tavern":
                Mark("red",Has("assembly")?"红袖 · 表决":"红袖",.29f,.48f,()=>Speak(npc));
                Mark("cup","缺口碗",.51f,.74f,()=>Investigate("cup"));
                Mark("cask",Dry?"停酿的酒桶":"酒桶",.763f,.478f,()=>Investigate("cask"));break;
            case "Street":
                Mark("well",Goal=="well"&&Has("well")?"召集镇民":"旧井",.56f,.69f,()=>Investigate("well"));break;
            case "Wilderness":
                Mark("tree","青檀",.615f,.42f,()=>Speak(npc));
                Mark("mine","北坡矿井",.26f,.37f,()=>Investigate("mine"));break;
            case "Exchange":
                Mark("dealer","墨衡",.52f,.47f,()=>Speak(npc));
                Mark("book","水账",.235f,.59f,()=>Investigate("book"));break;
        }
        if(encounter!=null && !Has(encounter))
            Mark("event","偶遇",Scene=="Street"?.3f:.8f,.62f,()=>Encounter(encounter));
    }

    Vector2 Ground(float x,float y)
    {
        var cam=Camera.main;
        return cam.ViewportToWorldPoint(new Vector3(x,1-y,-cam.transform.position.z));
    }

    void Mark(string id,string text,float x,float y,Action visit)
    {
        bool main=id==NextStop;
        float w=66+text.Length*23;
        var spot=new Spot {destination=Ground(x,Mathf.Min(.84f,y+.115f)),visit=visit};
        spots.Add(spot);
        var b=ButtonAt(page,"spot:"+id,text,x*W-w/2,y*H-24,w,48,()=>{
            if(Busy) return;
            pending=spot;
            hero.WalkTo(spot.destination);
        },main,22);
        spot.marker=Diamond(b.transform,w/2,57,main?15:10,main?Gold:Pine).rectTransform;
        Diamond(spot.marker,main?7.5f:5,main?7.5f:5,main?6:4,main?Pine:Paper);
    }

    void Explore()
    {
        if(Input.GetKeyDown(KeyCode.J)){Notes();return;}
        float t=Time.time;
        for(int i=0;i<drift.Count;i++)
        {
            float u=Mathf.Repeat(i*.619f+t*.031f,1);
            float v=Mathf.Repeat(i*.371f+t*(Dry?.095f:-.027f),1);
            drift[i].anchoredPosition=new Vector2(u*W+24*Mathf.Sin(i+t),-v*H);
            drift[i].localRotation=Quaternion.Euler(0,0,50*Mathf.Sin(t+i));
        }
        if(Input.GetMouseButtonDown(0) && EventSystem.current && !EventSystem.current.IsPointerOverGameObject())
        {
            pending=null;
            hero.WalkTo(Ground(Mathf.Clamp(Input.mousePosition.x/Screen.width,.06f,.94f),
                Mathf.Clamp(1-Input.mousePosition.y/Screen.height,.23f,.85f)));
        }
        if(Input.GetAxisRaw("Horizontal")!=0 || Input.GetAxisRaw("Vertical")!=0) pending=null;
        Spot near=null;
        float closest=1.65f;
        foreach(var spot in spots)
        {
            float distance=Vector2.Distance(hero.transform.position,spot.destination);
            if(distance<closest){near=spot;closest=distance;}
            spot.marker.localScale=Vector3.one*(spot==pending?1.5f+.3f*Mathf.Sin(6*t):distance<1.65f?1.5f:1);
        }
        if(near!=null && (Input.GetKeyDown(KeyCode.E) || (near==pending && closest<.23f)))
        {
            hero.Stop();
            pending=null;
            near.visit();
        }
    }
}
