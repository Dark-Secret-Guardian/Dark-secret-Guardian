using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 所有坐标用画布左上角为原点。统一采用纸白、松墨和黄铜色。
public static class Ink
{
    public static readonly Color Pine = Hex("#122D2B"), Dark = Hex("#0C2423"), Paper = Hex("#FFF2D5"),
        Gold = Hex("#F5CD84"), Muted = Hex("#B4CCC0"), Jade = Hex("#86D8B5"), Red = Hex("#FFAA85");

    public static Color Hex(string code) { ColorUtility.TryParseHtmlString(code, out var c); return c; }
    public static Color A(Color c, float a) { c.a = a; return c; }
    public static RectTransform Place(Transform parent, string name, float x, float y, float w, float h)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        var r = (RectTransform)obj.transform;
        r.SetParent(parent,false);
        r.anchorMin = r.anchorMax = new Vector2(0,1);
        r.pivot = new Vector2(.5f,.5f);
        r.anchoredPosition = new Vector2(x+w*.5f,-y-h*.5f);
        r.sizeDelta = new Vector2(w,h);
        return r;
    }

    public static Image Box(Transform parent, float x, float y, float w, float h, Color color)
    {
        var i = Place(parent,"Ink",x,y,w,h).gameObject.AddComponent<Image>();
        i.color=color;
        i.raycastTarget=false;
        return i;
    }

    public static Image Art(Transform parent,string path,float x,float y,float w,float h,bool fit=true)
    {
        Image image=Box(parent,x,y,w,h,Color.white);
        image.sprite=Resources.Load<Sprite>(path);
        image.preserveAspect=fit;
        return image;
    }

    public static TextMeshProUGUI Label(Transform parent,string value,float x,float y,float w,float h,
        float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, float spacing=0)
    {
        var t=Place(parent,"Text",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=TMPFontHelper.GetFont();
        t.fontSize=size;
        t.characterSpacing=spacing;
        t.text=value;
        t.color=color;
        t.raycastTarget=false;
        t.alignment=align;
        t.enableWordWrapping=true;
        t.enableAutoSizing=true;
        t.fontSizeMin=size*.69f;
        t.fontSizeMax=size;
        return t;
    }

    public static Image Diamond(Transform p,float x,float y,float size,Color c)
    {
        var img=Box(p,x-size/2,y-size/2,size,size,c);
        img.transform.localRotation=Quaternion.Euler(0,0,45);
        return img;
    }

    public static RectTransform Frame(Transform p,float x,float y,float w,float h)
    {
        var r=Box(p,x,y,w,h,A(Dark,.955f)).rectTransform;
        var line=A(Gold,.52f);
        Box(r,5,5,w-10,1,line); Box(r,5,h-6,w-10,1,line);
        Box(r,5,5,1,h-10,line); Box(r,w-6,5,1,h-10,line);
        foreach (float u in new[]{5f,w-5}) foreach(float v in new[]{5f,h-5}) Diamond(r,u,v,5,Gold);
        return r;
    }

    public static Button ButtonAt(Transform p,string name,string label,float x,float y,float w,float h,
        Action action,bool primary=false,float size=22)
    {
        Color bg=primary?Gold:Hex("#21433F");
        var img=Box(p,x,y,w,h,Color.white);
        img.name=name;
        img.raycastTarget=true;
        var b=img.gameObject.AddComponent<Button>();
        b.targetGraphic=img;
        var colors=b.colors;
        colors.normalColor=bg;
        colors.highlightedColor=primary?Paper:Hex("#37645A");
        colors.pressedColor=primary?Hex("#E7AE5A"):Hex("#44796B");
        colors.selectedColor=bg;
        colors.disabledColor=A(bg,.48f);
        colors.fadeDuration=.09f;
        b.colors=colors;
        b.navigation=new Navigation {mode=Navigation.Mode.None};
        Box(img.transform,0,h-2,w,2,A(primary?Dark:Gold,.38f));
        Label(img.transform,label,10,0,w-20,h,size,primary?Dark:Paper,TextAlignmentOptions.Center);
        b.onClick.AddListener(()=>action());
        return b;
    }

    static Sprite ramp;
    public static void Shade(Transform parent,float w,float h,Color c,bool reverse=false)
    {
        if (ramp == null)
        {
            var tex=new Texture2D(128,1,TextureFormat.RGBA32,false);
            tex.wrapMode=TextureWrapMode.Clamp;
            for (int i=0;i<128;i++) tex.SetPixel(i,0,A(Color.white,1-Mathf.SmoothStep(0,1,i/127f)));
            tex.Apply();
            ramp=Sprite.Create(tex,new Rect(0,0,128,1),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
        }
        var img=Box(parent,reverse?parent.GetComponent<RectTransform>().rect.width-w:0,0,w,h,c);
        img.sprite=ramp;
        if(reverse) img.rectTransform.localRotation=Quaternion.Euler(0,0,180);
    }
}
