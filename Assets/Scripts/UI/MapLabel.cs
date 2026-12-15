using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Ink;

// 场景标记独立于菜单按钮。底色、图案和落点都只生成一次，几处场景共用。
public static class MapLabel
{
    public enum Symbol { Inspect, Talk, Road, Encounter }
    static readonly Dictionary<Symbol,Sprite> symbols = new Dictionary<Symbol,Sprite>();
    static readonly Sprite[] washes = new Sprite[2];
    static readonly Sprite[] pins = new Sprite[2];

    public static RectTransform Create(RectTransform parent,string id,string text,Vector2 center,
        Symbol symbol,bool primary,Action visit)
    {
        int variant=primary?1:0;
        if(!washes[variant]) washes[variant]=PaintWash(primary);
        if(!pins[variant]) pins[variant]=PaintPin(primary);
        if(!symbols.TryGetValue(symbol,out var glyph) || !glyph)
            symbols[symbol]=glyph=PaintSymbol(symbol);

        // 点击区域不随笔触的透明度和落点动画变化。
        float width=28+text.Length*26;
        float hitWidth=width+42;
        var hit=Box(parent,center.x-hitWidth/2,center.y-28,hitWidth,74,Color.clear);
        hit.name="spot:"+id;
        hit.raycastTarget=true;
        var wash=Box(hit.transform,-22,-8,hitWidth+44,72,Color.white);
        wash.sprite=washes[variant];
        wash.type=Image.Type.Sliced;
        var button=hit.gameObject.AddComponent<Button>();
        button.targetGraphic=wash;
        button.navigation=new Navigation {mode=Navigation.Mode.None};
        var colors=button.colors;
        colors.normalColor=colors.selectedColor=A(Color.white,.94f);
        colors.highlightedColor=Color.white;
        colors.pressedColor=Hex("#F1D39D");
        colors.fadeDuration=.12f;
        button.colors=colors;
        button.onClick.AddListener(()=>visit());

        var icon=Box(hit.transform,20,15,26,26,primary?Hex("#8A4018"):Hex("#285D55"));
        icon.sprite=glyph;
        if(symbol==Symbol.Road)
        {
            float angle=center.y<parent.rect.height*.35f ? 90 : center.x<parent.rect.width*.35f ? 180 : 0;
            icon.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
        }
        var caption=Label(hit.transform,text,46,3,width-22,50,25,
            primary?Hex("#50240E"):Hex("#18342F"),TextAlignmentOptions.Center,2);
        caption.fontStyle=FontStyles.Bold;
        float size=primary?33:25;
        var pin=Box(hit.transform,(hitWidth-size)/2,60-size/2,size,size,Color.white);
        pin.sprite=pins[variant];
        return pin.rectTransform;
    }

    // 用两倍分辨率绘制，左右收笔在拉长标签时保持原宽。
    static Sprite Paint(int w,int h,Func<float,float,Color> color,int cap=0)
    {
        var tex=new Texture2D(w*2,h*2,TextureFormat.RGBA32,false);
        tex.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color32[tex.width*tex.height];
        for(int j=0;j<tex.height;j++)
            for(int i=0;i<tex.width;i++)
                pixels[j*tex.width+i]=color((i+.5f)*.5f-w*.5f,(j+.5f)*.5f-h*.5f);
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,200,0,
            SpriteMeshType.FullRect,new Vector4(cap*2,0,cap*2,0));
    }

    static float Soft(float a,float b,float value) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,value));

    static Sprite PaintWash(bool primary)
    {
        Color paper=Hex(primary?"#FFE198":"#FFF7DF");
        Color pigment=Hex(primary?"#DC8120":"#C3A574");
        Color shadow=Hex("#522F19");
        return Paint(200,72,(x,y)=>{
            float grain=Mathf.PerlinNoise(111+x*.61f,72+y*.96f)-.5f;
            float stroke=Mathf.PerlinNoise(32+x*.041f,91+y*.24f)-.5f;
            float tip=Soft(45,98,Mathf.Abs(x));
            float fibers=Mathf.PerlinNoise(12+x*.021f,60+y*.91f)-.5f;
            float edge=Mathf.Abs(y-1.4f*Mathf.Sin(.067f*x))-22.5f
                +tip*(19+18*fibers)+5*stroke+3*grain;
            float wash=Soft(5,-4,edge)*Soft(99,62,Mathf.Abs(x)+tip*13*fibers);
            float shade=Soft(13,-4,edge+y*.15f)*Soft(100,66,Mathf.Abs(x))*.52f;
            float alpha=wash+shade*(1-wash);
            float pool=.06f+.44f*tip+.44f*Soft(-8,1,edge)+.11f*grain+.19f*stroke;
            var ink=Color.Lerp(paper,pigment,pool);
            return A(Color.Lerp(shadow,ink,wash/Mathf.Max(.001f,alpha)),alpha);
        },63);
    }

    static float Star(float x,float y)
    {
        float r=Mathf.Sqrt(Mathf.Abs(x)) + Mathf.Sqrt(Mathf.Abs(y)*.82f);
        return r*r;
    }

    static Sprite PaintPin(bool primary)
    {
        Color rim=Hex(primary?"#854314":"#22544A");
        Color core=Hex(primary?"#FFBB39":"#9AD7B6");
        return Paint(32,32,(x,y)=>{
            float r=Star(x,y);
            var c=Color.Lerp(core,rim,Soft(4,7,r));
            return A(Color.Lerp(c,Paper,Soft(10,12,r)),Soft(15,12,r));
        });
    }

    static float Line(Vector2 p,Vector2 a,Vector2 b)
    {
        var v=b-a;
        return (p-a-v*Mathf.Clamp01(Vector2.Dot(p-a,v)/v.sqrMagnitude)).magnitude;
    }
    static Sprite PaintSymbol(Symbol symbol)
    {
        return Paint(26,26,(x,y)=>{
            Vector2 p=new Vector2(x,y);
            float d;
            switch(symbol)
            {
                case Symbol.Road:
                    d=Mathf.Min(Line(p,new Vector2(-10,0),new Vector2(10,0)),
                        Line(new Vector2(x,Mathf.Abs(y)),new Vector2(3,7),new Vector2(10,0)));
                    break;
                case Symbol.Talk:
                    float oval=new Vector2(.87f*x,y-1).magnitude;
                    d=Mathf.Min(Mathf.Abs(oval-8),Line(p,new Vector2(-7,-9),new Vector2(-3,-6)));
                    d=Mathf.Min(d,new Vector2(Mathf.Abs(x)-3,y-1).magnitude);
                    break;
                case Symbol.Encounter:
                    return A(Color.white,Soft(12,10,Star(x+2,y+1)) + Soft(5,4,Star(x-7,y-7)));
                default:
                    d=Mathf.Min(Mathf.Abs((p-new Vector2(-2,2)).magnitude-7),
                        Line(p,new Vector2(3,-3),new Vector2(9,-9)));
                    break;
            }
            return A(Color.white,Soft(1.9f,1.1f,d));
        });
    }
}
