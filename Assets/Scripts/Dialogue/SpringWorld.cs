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
    float paintingAspect;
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

    void BindScene(PlayerMovement source,bool restoring)
    {
        actors=new PartyActors(gm.Session,source,restoring);
        var npc=FindObjectOfType<NpcDialogueTrigger>();
        if(npc && npc.TryGetComponent<SpriteRenderer>(out var icon)) icon.enabled=false;
        encounter=FindObjectOfType<RandomEventTrigger>()?.Choose(gm.World.quests);
        if(landscape) Destroy(landscape);
        var bg=FindObjectOfType<BackgroundAutoFit>();
        paintingAspect=W/H;
        if(!bg || !bg.TryGetComponent<SpriteRenderer>(out var painting) || !painting.sprite) return;
        var size=painting.sprite.bounds.size;
        paintingAspect=size.x/size.y;
        var shader=Resources.Load<Shader>("SpringLight");
        if(shader && shader.isSupported)
        {
            landscape=new Material(shader);
            painting.sharedMaterial=landscape;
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
        actors.BeginLayout();
        PartyBar();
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
            Mark(id,"去"+PlaceName(id),pos.x,pos.y,()=>Travel(id,door.spawnPointId),MapLabel.Symbol.Road);
        }
        var npc=FindObjectOfType<NpcDialogueTrigger>();
        switch(Scene)
        {
            case "Tavern":
                Mark("red",Has("assembly")?"红袖·表决":"红袖",.29f,.48f,()=>Speak(npc),MapLabel.Symbol.Talk);
                MarkObject("cup","缺口碗",.513f,.784f,()=>Investigate("cup"));
                MarkObject("cask",Dry?"停酿的酒桶":"酒桶",.74f,.545f,()=>Investigate("cask"));break;
            case "Street":
                MarkObject("well",Goal=="well"&&Has("well")?"召集镇民":"旧井",.635f,.45f,()=>Investigate("well"));break;
            case "Wilderness":
                Mark("tree","青檀",.615f,.42f,()=>Speak(npc),MapLabel.Symbol.Talk);
                Mark("mine","北坡矿井",.26f,.37f,()=>Investigate("mine"));break;
            case "Exchange":
                Mark("dealer","墨衡",.52f,.47f,()=>Speak(npc),MapLabel.Symbol.Talk);
                MarkObject("book","水账",.25f,.619f,()=>Investigate("book"));break;
        }
        if(encounter!=null && !Has(encounter))
            Mark("event","偶遇",Scene=="Street"?.3f:.8f,.62f,()=>Encounter(encounter),MapLabel.Symbol.Encounter);
        actors.FinishLayout();
    }

    Vector2 Ground(float x,float y)
    {
        var cam=Camera.main;
        return cam.ViewportToWorldPoint(new Vector3(x,1-y,-cam.transform.position.z));
    }

    // 以原画上的物件位置为准，按 BackgroundAutoFit 的居中裁切计算屏幕坐标。
    void MarkObject(string id,string text,float u,float v,Action visit)
    {
        float ratio=paintingAspect/(W/H);
        float x=.5f+(u-.5f)*Mathf.Max(1,ratio);
        float y=.5f+(v-.5f)*Mathf.Max(1,1/ratio)-54/H;
        Mark(id,text,Mathf.Clamp(x,.1f,.9f),Mathf.Clamp(y,.23f,.775f),visit);
    }

    void Mark(string id,string text,float x,float y,Action visit,MapLabel.Symbol symbol=MapLabel.Symbol.Inspect)
    {
        var spot=new Spot {destination=Ground(x,Mathf.Min(.84f,y+.115f)),visit=visit};
        spots.Add(spot);
        actors.ReserveMarker(x,1-y);
        spot.marker=MapLabel.Create(page,id,text,new Vector2(x*W,y*H),symbol,id==NextStop,()=>{
            if(Busy) return;
            pending=spot;
            hero.WalkTo(spot.destination);
        });
    }

    void Explore()
    {
        if(Input.GetKeyDown(KeyCode.T)){Party();return;}
        if(Input.GetKeyDown(KeyCode.Tab) && gm.Session.Count>1){ Lead(gm.Session.Next());return; }
        if(Input.GetKeyDown(KeyCode.J)){Notes();return;}
        UpdateLeaderMark();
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
        var direction=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
        hero.Steer(direction);
        if(direction.sqrMagnitude>0) pending=null;
        Spot near=null;
        float closest=1.65f;
        foreach(var spot in spots)
        {
            float distance=Vector2.Distance(hero.transform.position,spot.destination);
            if(distance<closest){near=spot;closest=distance;}
            var tag=(RectTransform)spot.marker.parent;
            bool hover=RectTransformUtility.RectangleContainsScreenPoint(tag,Input.mousePosition);
            float scale=spot==pending ? 1.18f+.12f*Mathf.Sin(4*t) : distance<1.65f ? 1.14f : 1;
            spot.marker.localScale=Vector3.one*scale;
            tag.localScale=Vector3.MoveTowards(tag.localScale,Vector3.one*(hover?1.07f:1),Time.deltaTime);
        }
        if(near!=null && (Input.GetKeyDown(KeyCode.E) || (near==pending && closest<.23f)))
        {
            hero.Stop();
            pending=null;
            near.visit();
        }
    }
}
