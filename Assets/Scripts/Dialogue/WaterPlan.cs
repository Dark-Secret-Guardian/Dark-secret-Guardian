using TMPro;
using UnityEngine;
using static Ink;

public partial class DialogueUI
{
    // 已分配和待分配的水合计十桶。确认前不扣除灵晶，也不覆盖表决前的存档。
    void WaterPlan(int mill,int well,int grove)
    {
        Begin(Mode.Story,()=>WaterPlan(mill,well,grove),Council);
        Box(page,0,0,W,H,A(Dark,.62f));
        var r=Frame(page,(W-1100)/2,(H-710)/2,1100,710);
        Label(r,"回水轮   /   分水图",54,32,675,70,41,Gold);
        int left=10-mill-well-grove;
        int needed=Dry&&!Has("relief")?4:3;
        Label(r,"待分配    "+left+" / 10 桶",700,40,340,52,25,Jade,TextAlignmentOptions.MidlineRight);
        Label(r,"水轮每天能收回十桶水。先用减号腾出水，再用加号分给缺水的地方。",55,110,990,48,23,Paper);
        Box(r,55,175,990,1,A(Gold,.5f));

        void Row(int index,string title,string note,int count,int min,System.Action<int> edit)
        {
            float y=199+index*100;
            var c=count>=min?Jade:Red;
            Label(r,title,55,y,153,44,26,Paper);
            Label(r,note,55,y+42,400,40,19,Muted);
            for(int i=0;i<10;i++)Box(r,436+29*i,y+31,23,20,i<count?c:A(Paper,.16f));
            ButtonAt(r,"less"+index,"−",763,y+12,63,57,()=>edit(count-1),false,29).interactable=count>0;
            Label(r,count+" 桶",826,y+12,145,57,24,c,TextAlignmentOptions.Center);
            ButtonAt(r,"more"+index,"+",971,y+12,63,57,()=>edit(count+1),false,29).interactable=left>0;
        }
        Row(0,"矿场","水账要求每班至少回用三桶水。",mill,3,n=>WaterPlan(n,well,grove));
        Row(1,"街道旧井",needed==4?"限水期间，镇民至少需要四桶水。":"每户分一碗，至少需要三桶水。",well,needed,n=>WaterPlan(mill,n,grove));
        Row(2,"青檀林","保住泉眼，每天至少回灌三桶水。",grove,3,n=>WaterPlan(mill,well,n));
        bool valid=left==0 && mill>=3 && well>=needed && grove>=3;
        string status=left!=0?"还有水未分配":!valid?"红色的水渠还缺水。":mill>3?"多给矿场一桶，保住工钱。":well>3?"多给旧井一桶，保障民生。":"多回灌一桶，让树林休养。";
        Label(r,status,55,510,990,58,24,valid?Jade:Gold);
        ButtonAt(r,"return","重新商议",55,595,235,64,Council);
        ButtonAt(r,"build","出资修建    /    10 灵晶",629,595,410,64,()=>{
            Flag(mill>3?"share_mill":well>3?"share_well":"share_grove");
            Verdict("wheel",mill>3?12:3,grove>3?22:12,10,well>3?24:14);
        },true).interactable=valid;
    }
}
