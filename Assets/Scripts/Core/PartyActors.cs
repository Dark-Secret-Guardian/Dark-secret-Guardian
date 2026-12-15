using System.Collections.Generic;
using UnityEngine;

/// <summary>把旅途中成员的 ID 映射到本地图上的角色。换场景后重新建立，存档不引用场景对象。</summary>
public sealed class PartyActors
{
    readonly Dictionary<string,PlayerMovement> actors = new Dictionary<string,PlayerMovement>();
    readonly List<Vector2> markers = new List<Vector2>();
    bool arrange;
    readonly PlayerMovement template;
    readonly Journey journey;
    public PlayerMovement Controlled => actors[journey.Active.Id];
    public Sprite Portrait => template.spriteFront;

    public PartyActors(Journey state, PlayerMovement source, bool restoring)
    {
        journey = state;
        template = source;
        template.enabled = false;
        template.gameObject.SetActive(false);
        var start = (Vector2)source.transform.position;
        arrange = !restoring;
        if (arrange) state.Active.position = start;
        Spawn(state.Active);
        foreach (var member in state.Travelers)
            if (member.inParty && member != state.Active) Spawn(member);
    }

    void Spawn(Traveler member)
    {
        var avatar = Object.Instantiate(template,template.transform.parent);
        avatar.name = member.Name;
        avatar.tag = "Untagged";
        avatar.transform.position = member.position;
        avatar.transform.localScale = Vector3.one*.15f;
        avatar.gameObject.SetActive(true);
        avatar.AttachShadow();
        var sr = avatar.GetComponent<SpriteRenderer>();
        sr.sharedMaterial = PartyStyle.MaterialFor(member.Profile);
        sr.sprite = avatar.spriteFront;
        avatar.GetComponent<Rigidbody2D>().simulated=false;
        actors.Add(member.Id,avatar);
    }

    public void Join(Traveler member)
    {
        member.position = OpenPosition(member.Id);
        Spawn(member);
    }

    public void BeginLayout() => markers.Clear();
    public void ReserveMarker(float x, float y) => markers.Add(new Vector2(x,y));

    public void FinishLayout()
    {
        var camera=Camera.main;
        foreach (var pair in actors)
        {
            var avatar=pair.Value;
            if (arrange && pair.Key!=journey.Active.Id)
                avatar.transform.position=OpenPosition(pair.Key);
            var position=camera.WorldToViewportPoint(avatar.transform.position);
            float x=Mathf.Clamp(position.x,.05f,.95f);
            float y=Mathf.Clamp(position.y,.135f,.78f);
            if(x!=position.x || y!=position.y)
                avatar.transform.position=camera.ViewportToWorldPoint(new Vector3(x,y,position.z));
        }
        arrange=false;
        Physics2D.SyncTransforms();
        Capture();
    }

    public void Hide(Traveler member)
    {
        var avatar=actors[member.Id];
        avatar.gameObject.SetActive(false);
        Object.Destroy(avatar.gameObject);
        actors.Remove(member.Id);
    }

    // 在出生点周围找一个空位，避免队伍从边缘入场时挤在一起。
    Vector2 OpenPosition(string id)
    {
        var camera=Camera.main;
        var origin=camera.WorldToViewportPoint(Controlled.transform.position);
        var best=Controlled.transform.position;
        float bestCost=float.MaxValue;
        for(int row=-2;row<=2;row++)
        for(int col=-3;col<=3;col++)
        {
            if(row==0 && col==0) continue;
            float x=origin.x+col*.134f/camera.aspect;
            float y=origin.y+row*.16f+((col&1)!=0 ? .025f : 0);
            if(x<.06f || x>.94f || y<.15f || y>.76f) continue;
            var target=camera.ViewportToWorldPoint(new Vector3(x,y,origin.z));
            float cost=Mathf.Abs(row)*3.25f+Mathf.Abs(col);
            foreach(var marker in markers)
                if(Mathf.Abs(marker.x-x)*camera.aspect<.16f && Mathf.Abs(marker.y-y)<.105f) cost+=20;
            foreach(var pair in actors)
                if(pair.Key!=id && Vector2.Distance(target,pair.Value.transform.position)<camera.orthographicSize*.23f)
                    cost+=100;
            if(cost>=bestCost) continue;
            bestCost=cost;
            best=target;
        }
        return best;
    }

    public void SetInput(bool exploring)
    {
        foreach(var pair in actors)
        {
            var actor=pair.Value;
            bool selected=exploring && pair.Key==journey.Active.Id;
            actor.Stop();
            actor.GetComponent<Rigidbody2D>().simulated=selected;
            actor.enabled=selected;
            actor.GetComponent<SpriteRenderer>().sortingOrder=pair.Key==journey.Active.Id ? 12 : 10;
        }
    }

    public void Capture()
    {
        foreach(var pair in actors)
            journey.Find(pair.Key).position=pair.Value.transform.position;
    }
}
