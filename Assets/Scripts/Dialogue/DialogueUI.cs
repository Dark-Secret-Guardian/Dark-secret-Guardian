using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Ink;

// 章节只在酒馆启动。四张地图各自提供角色、出生点和出口，章节状态随 GameManager 保留。
public partial class DialogueUI : MonoBehaviour
{
    public static DialogueUI Instance { get; private set; }
    const string Auto = SaveData.Auto, Manual = SaveData.Manual;
    enum Mode { Title, World, Story, Notes, Party, Ending, Transit }
    Mode mode;
    GameManager gm;
    Canvas canvas;
    RectTransform page;
    PartyActors actors;
    PlayerMovement hero => actors?.Controlled;
    float W,H;
    List<string> log => gm.World.journal;
    readonly List<Action> shortcuts = new List<Action>();
    Action redraw;
    Action escape;
    int lastClick = -1;
    string Scene => SceneManager.GetActiveScene().name;
    bool Busy => SceneTransitionManager.Instance != null && SceneTransitionManager.Instance.Busy;
    public bool IsDialogueActive() => mode!=Mode.World;
    bool Has(string id) => gm.World.quests.HasFlag(id);
    void Flag(string id) => gm.World.quests.SetFlag(id);

    AudioSource bell;
    bool sound;

    // 两段错开的泛音模拟水滴落在陶碗上的轻响。
    void PrepareSound()
    {
        sound=PlayerPrefs.GetInt("Spring.sound",1)!=0;
        bell=gameObject.AddComponent<AudioSource>();
        bell.playOnAwake=false;
        const int hz=24000;
        var wave=new float[hz];
        for(int i=0;i<wave.Length;i++)
        {
            float t=(float)i/hz;
            float phi=2*Mathf.PI*523.25f*t;
            float onset=Mathf.Clamp01(t*180);
            wave[i]=onset*Mathf.Exp(-7*t)*(.16f*Mathf.Sin(phi)+.04f*Mathf.Sin(phi*2.7f));
            if(t>.13f)wave[i]+=.09f*Mathf.Sin((t-.13f)*2*Mathf.PI*784)*Mathf.Exp(-8*(t-.13f));
        }
        bell.clip=AudioClip.Create("陶碗",wave.Length,1,hz,false);
        bell.clip.SetData(wave,0);
    }
    void Chime(float pitch)
    {
        if(!sound)return;
        bell.pitch=pitch;
        bell.Play();
    }
    void SoundButton(Transform root,float x,float y)
    {
        ButtonAt(root,"sound",sound?"音效  开":"音效  关",x,y,126,46,()=>{
            sound=!sound;
            PlayerPrefs.SetInt("Spring.sound",sound?1:0);
            PlayerPrefs.Save();
            if(sound)Chime(1);else bell.Stop();
            redraw();
        },false,19);
    }

    void Awake()
    {
        Instance=this;
        PrepareSound();
        gm=GetComponent<GameManager>();
        var root=new GameObject("Spring",typeof(Canvas),typeof(GraphicRaycaster));
        root.transform.SetParent(transform,false);
        canvas=root.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=900;
    }
    void Start()
    {
        Resize();
        BindScene(GameObject.FindWithTag("Player").GetComponent<PlayerMovement>(),false);
        Title();
    }
    void Resize()
    {
        canvas.scaleFactor=Mathf.Min(Screen.width/1440f,Screen.height/900f);
        W=Screen.width/canvas.scaleFactor;
        H=Screen.height/canvas.scaleFactor;
    }
    void Begin(Mode next, Action repaint,Action back=null)
    {
        if(page!=null) { page.gameObject.SetActive(false); Destroy(page.gameObject); }
        page=Place(canvas.transform,next.ToString(),0,0,W,H);
        mode=next;
        redraw=repaint;
        escape=back;
        shortcuts.Clear();
        spots.Clear();
        pending=null;
        actors?.SetInput(next==Mode.World);
        lastClick=Time.frameCount;
    }

    void Update()
    {
        if (Busy || mode==Mode.Transit || actors==null || hero==null) return;
        if (Mathf.Abs(Screen.width/canvas.scaleFactor-W)>.5f || Mathf.Abs(Screen.height/canvas.scaleFactor-H)>.5f)
        {
            Resize();
            redraw?.Invoke();
            return;
        }
        if (lastClick==Time.frameCount) return;
        if (Input.GetKeyDown(KeyCode.Escape) || (mode==Mode.Party && Input.GetKeyDown(KeyCode.T)) || (mode==Mode.Notes && Input.GetKeyDown(KeyCode.J))) {escape?.Invoke();return;}
        if(mode==Mode.World) { Explore();return; }
        for(int i=0;i<shortcuts.Count;i++)
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)) ||
                (i==0 && (Input.GetKeyDown(KeyCode.Return) || (shortcuts.Count==1 && Input.GetKeyDown(KeyCode.Space)))))
            { shortcuts[i]();return; }
    }

    void Title()
    {
        Begin(Mode.Title,Title);
        Art(page,"Backgrounds/wilderness",0,0,W,H,false);
        Shade(page,W*.86f,H,A(Dark,.99f));
        Shade(page,W*.52f,H,A(Dark,.65f));
        float x=W*.092f,y=H*.22f;
        Diamond(page,x+10,y+14,15,Gold);
        Box(page,x+33,y+13,64,1,Gold);
        Label(page,"A E S H E R I A",x+118,y-5,400,38,21,Gold,TextAlignmentOptions.MidlineLeft,6);
        Label(page,"繁荣悖论",x-6,y+42,650,132,104,Paper,TextAlignmentOptions.MidlineLeft,6);
        Label(page,"第一章    /    泉水的价钱",x+4,y+192,620,54,31,Gold,TextAlignmentOptions.MidlineLeft,5);
        var saved=SaveData.Read(Auto);
        float top=y+301;
        if(saved!=null)
        {
            ButtonAt(page,"resume","继续旅程     ›",x,top,335,70,()=>Load(saved),true,26);
            shortcuts.Add(()=>Load(saved));
            Label(page,PlaceName(saved.scene)+"   "+saved.journey.Count+" 人   "+saved.stamp,x+355,top,310,70,20,Paper);
            top+=84;
        }
        ButtonAt(page,"new","开始新旅程",x,top,335,70,()=>NewGame(saved!=null),saved==null,25);
        shortcuts.Add(()=>NewGame(saved!=null));
        var manual=SaveData.Read(Manual);
        if(manual!=null) ButtonAt(page,"manual","读取手动存档   "+manual.stamp,x,top+83,335,54,()=>Load(manual),false,20);
        Label(page,"艾瑟瑞亚     /     旅人手记                                             "+Application.version,x,H-86,590,44,18,Muted);
        SoundButton(page,W-265,H-74);
        ButtonAt(page,"quit","退出",W-126,H-74,98,46,Quit,false,19);
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }

    void NewGame(bool confirm)
    {
        if(confirm)
        {
            Story("新旅程","新的旅程将覆盖自动存档，手动存档仍会保留。",null,
                Pick("确定重新开始",()=>NewGame(false)),Pick("返回",Title));
            return;
        }
        Chime(1);
        gm.ResetJourney();
        log.Add("红袖在酒馆里等我。她说，今天的第一桶水有股铁锈味。");
        Travel("Tavern","Tavern_Start",false,()=>{
            Save(Auto);
            Story("红袖的口信","昨夜，山上的采灵井又多开了一口。今早，酒馆只接到了半桶泉水。\n\n“你来一趟吧。带上那只缺口的碗，我有样东西想给你看。”","tavern",Pick("去吧台见红袖",World));
        });
    }

    void Travel(string scene,string spawn,bool restoring=false,Action ready=null)
    {
        Begin(Mode.Transit,null);
        SceneTransitionManager.Instance.Travel(scene,spawn,source=>{
            BindScene(source,restoring);
            if(ready!=null) ready();
            else {World();Save(Auto);}
        });
    }
    void Save(string slot)
    {
        if(gm.Collapsed || hero==null) return;
        actors.Capture();
        SaveData.Write(slot,gm.Session,Scene);
    }
    void Load(SaveData save)
    {
        gm.Restore(save.journey);
        Travel(save.scene,null,true);
    }

    void Notes(int offset=0,string message=null)
    {
        Begin(Mode.Notes,()=>Notes(offset,message),World);
        Box(page,0,0,W,H,A(Dark,.68f));
        var r=Frame(page,(W-1170)/2,(H-724)/2,1170,724);
        Label(r,"旅 人 手 记",49,36,530,66,42,Paper);
        SoundButton(r,321,47);
        Label(r,message??("第 "+(offset/5+1)+" 页"),480,47,230,50,21,Jade,TextAlignmentOptions.MidlineRight);
        Box(r,49,121,660,1,A(Gold,.55f));
        Label(r,Objective(),49,137,665,66,24,Gold);
        for(int i=0;i<5 && offset+i<log.Count;i++)
        {
            int idx=log.Count-1-offset-i;
            Label(r,(idx+1).ToString("00"),48,212+76*i,58,66,19,Gold);
            Label(r,log[idx],101,212+76*i,605,66,21,Paper);
        }
        if(offset>0) ButtonAt(r,"newer","前一页",48,614,130,54,()=>Notes(offset-5));
        if(offset+5<log.Count) ButtonAt(r,"older","后一页",190,614,130,54,()=>Notes(offset+5));
        Box(r,751,48,1,620,A(Gold,.4f));
        Label(r,"水脉证据    "+Evidence+" / 3",790,46,338,50,25,Gold);
        Label(r,(Has("cup")?"已记录":"待调查")+"    酒馆的缺口碗\n"+(Has("well")?"已记录":"待调查")+"    街道的旧井\n"+(Has("book")?"已记录":"待调查")+"    交易所的水账",790,105,335,124,23,Paper);
        Label(r,"移动  WASD     交互  E\n选择  1 – 5       手记  J",790,244,342,88,20,Muted);
        ButtonAt(r,"back","继续探索",790,354,328,60,World,true);
        ButtonAt(r,"save","手动存档",790,428,328,60,()=>{ Save(Manual);Notes(offset,"已保存"); });
        var m=SaveData.Read(Manual);
        ButtonAt(r,"load",m==null?"暂无手动存档":"读取  "+m.stamp,790,502,328,60,()=>Load(m)).interactable=m!=null;
        ButtonAt(r,"home","回到标题",790,576,328,60,()=>{Save(Auto);Title();});
    }

    public void End(EndingManager.EndingType ending)
    {
        Begin(Mode.Ending,()=>End(ending),Title);
        bool good=ending==EndingManager.EndingType.BalancedSymbiosis;
        Chime(good?1.5f:.65f);
        Art(page,"Backgrounds/"+(good?"wilderness":"street"),0,0,W,H,false);
        Box(page,0,0,W,H,A(Dark,.55f));
        var r=Frame(page,(W-990)/2,(H-670)/2,990,670);
        Label(r,"泉水的价钱    /    终章",64,42,810,46,21,Gold);
        Label(r,EndingManager.GetEndingTitle(ending),60,93,870,90,62,Paper);
        Box(r,63,201,858,1,Gold);
        Label(r,Epilogue(ending),64,214,850,202,27,Paper);
        Label(r,$"繁荣  {gm.prosperity}     生态  {gm.ecology}     全队觉醒  {gm.Session.TeamAwakening}     全队守护  {gm.Session.TeamGuardianship}     证据  {Evidence}/3",64,445,850,52,23,Jade);
        var before=SaveData.Read(Auto);
        ButtonAt(r,"rewind","回到上次存档",64,539,268,64,()=>Load(before),true).interactable=before!=null;
        ButtonAt(r,"restart","再走一次",357,539,268,64,()=>NewGame(true));
        ButtonAt(r,"home","回到标题",650,539,268,64,Title);
    }
}
