using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static Ink;
using Ending = EndingManager.EndingType;

public partial class DialogueUI
{
    struct Choice
    {
        public string text;
        public Action action;
    }
    Choice Pick(string title,Action action) => new Choice { text=title,action=action };

    void Story(string speaker,string text,string portrait,params Choice[] choices)
    {
        Begin(Mode.Story,()=>Story(speaker,text,portrait,choices));
        Box(page,0,0,W,H,A(Dark,.38f));
        float h=284+choices.Length*68, w=portrait==null?1020:1280;
        var r=Frame(page,(W-w)/2,H-h-44,w,h);
        float x=50, width=w-100;
        if(portrait!=null)
        {
            float pw=395;
            var pic=Art(r,"Characters/Portraits/"+portrait,10,10,pw,h-20);
            pic.color=Hex("#FFF1D8");
            Box(r,pw+17,36,1,h-72,A(Gold,.45f));
            x=pw+52;
            width=w-x-50;
        }
        Diamond(r,x+9,55,13,Gold);
        Label(r,speaker,x+33,22,width-33,66,31,Gold);
        var body=Label(r,text,x,93,width,137,25,Paper);
        body.lineSpacing=10;
        for(int i=0;i<choices.Length;i++)
        {
            var option=choices[i];
            shortcuts.Add(option.action);
            var b=ButtonAt(r,"choice"+i,option.text,x,246+i*68,width,58,option.action,choices.Length==1,23);
            var label=b.GetComponentInChildren<TextMeshProUGUI>();
            label.alignment=TextAlignmentOptions.MidlineLeft;
            label.margin=new Vector4(54,0,10,0);
            Label(b.transform,(i+1).ToString("00"),15,0,45,58,18,choices.Length==1?Pine:Gold);
        }
    }

    int Evidence => (Has("cup")?1:0)+(Has("well")?1:0)+(Has("book")?1:0);
    bool Watered => Has("tavern_quest_complete");
    string Goal => !Has("request")?"red":!Watered?"tree":!Has("paid")?"red":!Has("contract")?"dealer":
        !Has("mine")?"mine":!Has("assembly")?"well":"red";
    string GoalScene => Goal=="red"?"Tavern":Goal=="dealer"?"Exchange":Goal=="well"?"Street":"Wilderness";
    string Objective()
    {
        switch(Goal)
        {
            case "tree":return "前往野外，帮青檀疏通灵脉";
            case "dealer":return "到交易所，向墨衡追问矿契";
            case "mine":return "返回野外，决定矿井的去留";
            case "well":return "在街道旧井旁召集镇民";
            default:return !Has("request")?"与吧台边的红袖交谈":!Has("paid")?"回酒馆向红袖复命，领取酬劳":"回酒馆，找红袖主持表决";
        }
    }

    void Note(string line)
    {
        gm.Actor.lastAction=line;
        log.Add(gm.Session.Travelers.Count>1 ? gm.Actor.Name+"  /  "+line : line);
        if(log.Count>100) log.RemoveAt(0);
    }
    void Result(string name,string text,int p,int e,int a,int g,int crystals=0)
    {
        string delta=Change(p,e,a,g,crystals);
        if(!gm.Apply(gm.Actor.Id,p,e,a,g,crystals)) return;
        if(gm.Collapsed)return;
        if(delta.Length==0) delta="数值已达上限";
        Note(name+"  ·  "+delta);
        Weather();
        Chime(e>0?1.25f:e<0?.75f:1);
        Save(Auto);
        Story(name,text+"\n\n<color=#98E4C1>"+delta+"</color>",null,Pick("收起手记",World));
    }
    string Change(int p,int e,int a,int g,int crystals)
    {
        int[] values={p,e,a,g,crystals};
        int[] start={gm.prosperity,gm.ecology,gm.awakening,gm.guardianship};
        for(int i=0;i<start.Length;i++)
            values[i]=Mathf.Clamp(start[i]+values[i],0,100)-start[i];
        string[] labels={"繁荣","生态","觉醒","守护","灵晶"};
        var parts=new List<string>();
        for(int i=0;i<values.Length;i++)
            if(values[i]!=0)parts.Add(labels[i]+" "+values[i].ToString("+#;-#"));
        return string.Join("     ",parts);
    }

    void Investigate(string id)
    {
        switch(id)
        {
            case "cup":
                if(Has(id)){ Read("缺口碗",gm.ecology<=55?"碗底落了一层红沙。红袖把最后一壶水藏到了柜台底下。":"红袖用这只碗量水。靠近缺口的那圈水渍，已经有些年头了。");return; }
                Flag(id);
                Result("证据  /  缺口碗","把碗凑近炉火，三道矿红色的水印显了出来。最浅的一道在今晨，恰好是矿井换班的时辰。",0,0,12,4);return;
            case "book":
                if(Has(id)){ Read("水账","每开一口井要三十桶水，洗出的泥浆却从来没有回到上游。账本里还夹着一张旧水车的图纸。");return; }
                Flag(id);
                Result("证据  /  被撕掉的水账","墨迹透过纸背。每班采灵三十桶，回水一栏却是空白。你拿铅笔拓下被撕走的那一页，上面画着一轮旧水车。",0,0,14,5);return;
            case "well":
                if(!Has(id)){
                    Flag(id);
                    Result("证据  /  井壁的刻痕","放下系了铃铛的绳子。第九个绳结滑过指尖，才听到水声。孩子们说，去年只要三个。",0,0,12,6);return;
                }
                if(Has("mine")&&!Has("assembly")) { Assembly();return; }
                Read("旧井",gm.ecology<=55?"井台边排起了水桶。有人用粉笔写下：每家只许半桶。":"井绳是湿的。几个孩子正在用空桶打鼓。");return;
            case "cask":
                if(Dry && !Has("relief"))
                {
                    string stock=Has("cask")?"空桶里只剩一把木勺。红袖正在凑钱，请邻村送一车水来。":"红袖熄了炉火。最后一桶清水，还够巷尾三家人撑到明天。";
                    int cost=Has("cask")?4:0;
                    Story("停酿的酒馆",stock+"\n\n今天的酒钱没了，先让大家喝上水吧。","tavern",
                        Pick(cost>0?"雇车送水    ·    4 灵晶":"把存水送给镇民",()=>{
                            if(gm.spiritCrystals<cost){Read("空空的钱袋","还差几枚灵晶。去交易所看看有没有别的办法。");return;}
                            Flag("relief"); Flag("cask");
                            Result("雪中送水","水车在每户门前都停了一会儿。今晚，镇民不用再去井边排队。",-4,6,0,8,-cost);
                        }),Pick("离开",World));
                    return;
                }
                if(Has(id)){Read("酒桶",gm.ecology<=55?"桶上挂了块木牌：今日停酿。":"木塞刚拔开，一股麦香便漫了出来。");return;}
                Story("最后一桶清泉","这桶水够酿十坛酒，也够巷尾三户人家喝一天。炉火已经点着了。",null,
                    Pick("照常酿酒，给伙计发工钱",()=>{Flag(id);Flag("brew");Result("开坛","小工领到了钱。挑水的老妇看了一眼门口的价牌，转身走了。",10,-8,0,0,4);}),
                    Pick("送去巷尾，今晚停酿",()=>{Flag(id);Result("挨家送水","红袖在账簿上划去十坛酒的收入。傍晚，空桶里多了一束野薄荷。",-5,4,4,10);}),
                    Pick("暂时不动",World));return;
            case "mine":
                if(!Has("contract")){Read("北坡矿井","井口上了两把锁。铜牌上写着矿契编号和墨衡的名字。\n\n"+Objective());return;}
                if(Has(id)){Read("北坡矿井",Has("cut")?"矿车一辆接一辆，林间浮着细细的红尘。":"闸门内传出水声。井架上晾着矿工换下的旧布衫。");return;}
                Story("北坡矿井  /  第一班","井下还有人等着开工。工头把钥匙塞到你手里：“不开井，我们靠什么吃饭？”\n青檀的细根从闸门的缝隙里探了出来。",null,
                    Pick("开足水闸，赶完这批订单    ·    繁荣 +24   生态 -38",()=>{Flag(id);Flag("cut");Result("满负荷开采","换班钟响了三次。矿工把工钱寄回家时，河床已经露出了石头。",24,-38,0,0,12);}),
                    Pick("停井清淤，让矿工修复河床    ·    繁荣 -16   生态 +18",()=>{Flag(id);Result("停井清淤","这一周没有灵晶出货。到了第四天，井口第一次有蜻蜓停下来。",-16,18,6,15);}),
                    Pick("先去别处看看",World));return;
        }
    }

    void Read(string title,string text) => Story(title,text,null,Pick("离开",World));

    void Assembly()
    {
        Story("井边夜议","面包师举起一块硬得像石头的面包：“我儿子在矿上。我既要他有工钱，也得有水和面。”\n人群把位置让给了你。",null,
            Pick("请矿工、居民轮流发言，公开用水记录",()=>{Flag("assembly");Flag("public");Result("井边夜议","矿工提出了轮班的办法。要说服商会修回水轮，记得带上水碗、井壁和账本上的三处证据。",-3,0,12,10);}),
            Pick("接受商会垫付的过冬款",()=>{Flag("assembly");Result("井边夜议","一袋灵晶放上了井台。墨衡压低声音：“去酒馆签字之前，你还有时间反悔。”",12,-9,0,0,7);}));
    }

    void Council()
    {
        var options=new List<Choice>();
        options.Add(Pick("签下长约，优先保住矿场的工作",()=>Verdict("lease",28,-38,0,0)));
        options.Add(Pick("封井一年，用库存熬过冬天",()=>Verdict("close",-32,32,5,12)));
        if(Evidence==3 && gm.spiritCrystals>=10)
            options.Add(Pick("出示三件证据，试算回水轮的分水方案    ·    造价 10 灵晶",()=>WaterPlan(4,2,4)));
        options.Add(Pick("先不表决，继续调查",World));
        Save(Auto);
        Story("红袖  /  最后一杯水","“我把这碗水放在这里。明年这个时候，谁还能喝到它？”\n\n回水轮需要三件证据和 10 灵晶。证据 "+Evidence+"/3，"+gm.Actor.Name+" 持有 "+gm.spiritCrystals+" 灵晶。表决前已自动存档。","tavern",options.ToArray());
    }
    void Verdict(string plan,int p,int e,int a,int g)
    {
        Flag(plan);
        gm.Apply(gm.Actor.Id,p,e,a,g,plan=="wheel" ? -10 : 0);
        if(!gm.Collapsed)gm.TriggerEnding();
    }

    string Epilogue(Ending e)
    {
        if(e==Ending.ZeroCollapse)
        {
            if(gm.ecology==0)return "青檀最后一片叶子落下时，矿井里也没了水声。矿车还在运转，可再也洗不出一粒灵晶。\n\n红袖摘下招牌，带着那只缺口碗离开了镇子。";
            if(gm.prosperity==0)return "这一季的工钱没能发下来。人们走后，井水一点点涨了回来。\n\n镇上最后一盏熄灭的灯，在红袖的吧台上。";
            if(gm.guardianship==0)return "青檀不再向人开口。巡山的人说，山里的灵兽一夜之间都走了。\n\n你再去打水时，井绳尽头只挂着一把干泥。";
            return "账本上的回水一栏空了整整一年。最后一个记得这件事的人也放下了笔。\n\n等到镇民再想追问水去了哪里，连通往泉眼的路都已被封死。";
        }
        string memory=Has("share_well")?"水轮第一次转动的时候，井台前排队的人把空桶敲得像过节一样。":
            Has("share_grove")?"青檀在水渠边发了芽。矿工的孩子用落叶折了一只小船。":
            Has("share_mill")?"矿工们保住了白班的工钱，还在水车旁给红袖搭了一间茶棚。":
            Has("cut")?"当初你开闸留下的红泥，至今还粘在井绳上。": "当初和你一起清淤的矿工，成了第一批守井人。";
        switch(e)
        {
            case Ending.BalancedSymbiosis:return memory+"\n\n水轮只在白天转。矿场少了一班夜工，多了一队修渠的人。红袖递给你一碗清水，这回水面刚好挨着那道缺口。";
            case Ending.RebirthFromZero:return "封井后的第一个冬天，半条街的铺子都关了门。红袖卖掉铜酒缸，换了三车粮食。\n\n开春有人捎来一封信。里面只有一片新叶，和一张重开酒馆的请帖。";
            case Ending.ProsperityPrison:return "长约给镇子换来了第二座交易所。孩子们不再需要帮家里做工，却每天要走两里路去挑水。\n\n酒馆还开着。墙上挂着你用过的那只碗，下面标着一杯清水的价钱。";
            default:return memory+"\n\n镇民只肯照这份契约试行一季。等到下一次开井，他们还要听一听矿工和下游人家的意见。";
        }
    }

    void Speak(NpcDialogueTrigger npc)
    {
        var tree=DialogueTreeData.LoadFromJSON(npc.dialogueFile);
        if(tree==null){ World();return; }
        if(Scene=="Tavern")
        {
            if(Has("assembly")){ Council();return; }
            if(Has("paid") || Has("request")&&!Watered)
            { Story("红袖", (gm.ecology<=55?"“酒桶见底了。今天只供水，不卖酒。”":"“泉水又有一点甜味了。坐下喝一碗吧。”")+"\n\n"+Objective(),"tavern",Pick("我记下了",World));return; }
        }
        if(Scene=="Wilderness" && (!Has("request")||Watered)){
            Story("青檀",!Has("request")?"“山泉往下游流。去酒馆问问红袖，她知道水是从哪一天开始变味的。”":(gm.ecology<=55?"“你听见的不是风，是树在掉叶子。”":"“新芽已经出来了。谢谢你。”")+"\n\n"+Objective(),"wildness",Pick("告别",World));return;
        }
        if(Scene=="Exchange" && Has("paid") && !Has("contract"))
        {
            Story("墨衡  /  遗失的矿契","“三十户人家靠这座矿井吃饭。你只要让我停产，就请替我想想，谁来付他们的工钱？”\n\n他把矿井钥匙推到桌子中央。","exchange",
                Pick("拿走钥匙，先去北坡看看",()=>{Flag("contract"); Result("矿井钥匙","钥匙背面刻着一个小小的水轮。明早的第一班由你决定。",0,0,8,6);}),
                Pick("先做一笔交易",Trade),Pick("再想想",World));return;
        }
        Node(tree,Has(npc.questCompleteFlag)?npc.postQuestStartNodeId:tree.startNodeId,npc.dialogueFile);
    }

    void Encounter(string path)
    {
        var tree=DialogueTreeData.LoadFromJSON(path);
        if(tree!=null) Node(tree,tree.nodes[0].nodeId,path);
    }
    void Node(DialogueTreeData tree,string id,string path)
    {
        var node=tree.FindNode(id);
        if(node==null){World();return;}
        var choices=new List<Choice>();
        bool random=path.StartsWith("Dialogues/Events/");
        string who=string.IsNullOrEmpty(node.speaker)?tree.npcName:node.speaker;
        foreach(var opt in node.options)
        {
            int p=0,e=0,a=0,g=0;
            foreach(var act in opt.actions)
            {
                switch(act.type)
                {
                    case QuestAction.ActionType.AddProsperity:p+=act.intValue;break;
                    case QuestAction.ActionType.AddEcology:e+=act.intValue;break;
                    case QuestAction.ActionType.AddAwakening:a+=act.intValue;break;
                    case QuestAction.ActionType.AddGuardianship:g+=act.intValue;break;
                }
            }
            string target=opt.targetNodeId;
            string once=path+"#"+id+"-"+target;
            bool used=Has(once);
            int crystals=target=="t3" && !Has("paid")?10:0;
            string effects=used?"":Change(p,e,a,g,crystals);
            if(!used && (p<=-gm.prosperity || e<=-gm.ecology || a<=-gm.awakening || g<=-gm.guardianship))
                effects+="    /    将崩塌";
            string caption=opt.optionText;
            if(caption.StartsWith("【") && caption.Contains("】")) caption=caption.Substring(1,caption.IndexOf("】")-1);
            if(effects.Length>0)caption+="     ·     "+effects;
            choices.Add(Pick(caption,()=>{
                if(target=="trade_panel"){Save(Auto);Trade();return;}
                if(!used)
                {
                    Flag(once);
                    foreach(var act in opt.actions)
                        if(act.type==QuestAction.ActionType.SetQuestFlag)Flag(act.stringValue);
                    if(path=="Dialogues/tavern_keeper" && (target=="n4"||target=="n2b"))
                    { Flag("request");Note("红袖托我去野外疏通泉眼。穿过街道中央的城门就是后山。"); }
                    if(target=="t3"){ Flag("paid");Note("领了酒馆的酬劳。矿井的契约在交易所，去找墨衡。"); }
                    if(target=="n7" && Watered)Note("青檀的根须重新蓄起了水。回酒馆告诉红袖。");
                    if(effects.Length>0)Note(who+"  ·  "+opt.optionText+"   "+effects);
                    gm.Apply(gm.Actor.Id,p,e,a,g,crystals);
                    if(gm.Collapsed)return;
                    Weather();
                }
                Node(tree,target,path);
            }));
        }
        if(choices.Count==0) choices.Add(Pick("结束交谈",()=>{
            if(random) Flag(path);
            World(); Save(Auto);
        }));
        if(id=="t0") choices.Add(Pick("稍后再来",()=>{World();Save(Auto);}));
        if(id=="t1"||id=="t2") choices.Insert(0,Pick("回到酬劳话题",()=>Node(tree,"t0",path)));
        string portrait=string.IsNullOrEmpty(tree.portraitPath)?null:tree.portraitPath.Substring(tree.portraitPath.LastIndexOf('/')+1);
        Story(who,node.description,portrait,choices.ToArray());
    }

    void Trade()
    {
        var list=new List<Choice>();
        foreach(var item in TradeUI.TradeItems)
        {
            int price=item.cost+(Dry && item.deltaE<0?3:0);
            list.Add(Pick(item.name+"    /    "+price+" 灵晶     ·     "+item.desc,()=>{
                if(gm.spiritCrystals<price){ Story("墨衡","口袋里的灵晶不够。","exchange",Pick("换一项",Trade));return; }
                Result(item.name,"墨衡在账页上盖下印章。",item.deltaP,item.deltaE,item.deltaA,item.deltaG,-price);
            }));
        }
        list.Add(Pick("离开柜台",World));
        Story("墨衡  /  交易所",(Dry?"“水车得从邻村来。每次兑换加收三枚灵晶的水钱，修复灵脉照旧。”":"“水也有价。要是打算修水轮，记得留十枚灵晶。”")+"\n\n持有 "+gm.spiritCrystals+" 灵晶","exchange",list.ToArray());
    }
}
