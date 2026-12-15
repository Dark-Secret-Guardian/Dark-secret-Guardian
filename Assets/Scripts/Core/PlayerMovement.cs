using UnityEngine;

/// <summary>
/// 玩家移动 —— WASD/方向键移动，根据方向自动切换角色 Sprite
/// 需要在 Inspector 中绑定 6 张方向图
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerMovement : MonoBehaviour
{
    [Header("移动设置")]
    public float moveSpeed = 5f;  // 移动速度

    [Header("方向 Sprite")]
    public Sprite spriteFront;   // 正面（朝下）
    public Sprite spriteBack;    // 背面（朝上）
    public Sprite spriteLeft;    // 左立
    public Sprite spriteRight;   // 右立
    public Sprite spriteLeftWalk; // 左走
    public Sprite spriteRightWalk;// 右走

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Vector2 moveInput;
    private Vector2 steering;

    // 走路动画参数
    private float walkTimer = 0f;
    private float walkInterval = 0.15f;  // 切换间隔（秒）

    private Vector2? destination;
    public bool Walking => destination.HasValue;
    public void WalkTo(Vector2 point) { steering = Vector2.zero; destination = point; }
    public void Steer(Vector2 direction)
    {
        steering = direction;
        if (direction.sqrMagnitude > 0) destination = null;
    }
    public void Stop()
    {
        destination = null;
        steering = moveInput = Vector2.zero;
        if (rb != null) rb.velocity = Vector2.zero;
    }
    void OnDisable() { Stop(); }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    static Sprite shadow;
    public void AttachShadow()
    {
        if(!shadow)
        {
            var tex=new Texture2D(64,64,TextureFormat.RGBA32,false);
            for(int y=0;y<64;y++)
                for(int x=0;x<64;x++)
                {
                    float d=new Vector2(x-31.5f,y-31.5f).magnitude/32f;
                    tex.SetPixel(x,y,new Color(.16f,.095f,.04f,.52f*(1-Mathf.SmoothStep(0,1,d))));
                }
            tex.Apply();
            shadow=Sprite.Create(tex,new Rect(0,0,64,64),Vector2.one*.5f,64,0,SpriteMeshType.FullRect);
        }
        var shade=new GameObject("Footing").AddComponent<SpriteRenderer>();
        shade.transform.SetParent(transform,false);
        shade.sprite=shadow;
        shade.sortingLayerID=sr.sortingLayerID;
        shade.sortingOrder=sr.sortingOrder-1;
        var bounds=spriteFront.bounds;
        shade.transform.localPosition=new Vector3(0,bounds.min.y+.05f*bounds.size.y,0);
        shade.transform.localScale=new Vector3(bounds.size.x,bounds.size.y*.23f,1);
    }

    void Update()
    {
        // 本组件只执行移动指令，不直接轮询共享键盘。
        moveInput = steering;
        if (destination.HasValue)
        {
            moveInput = destination.Value - rb.position;
            if (moveInput.magnitude < 0.12f) Stop();
        }
        moveInput = moveInput.normalized;

        // 更新方向图
        UpdateSprite();
    }

    void FixedUpdate()
    {
        rb.velocity = moveInput * moveSpeed;
        var cam = Camera.main;
        if (cam == null) return;
        var pos = cam.WorldToViewportPoint(transform.position);
        float x = Mathf.Clamp(pos.x, .05f, .95f);
        float y = Mathf.Clamp(pos.y, .135f, .78f);
        if (x != pos.x || y != pos.y) rb.position = cam.ViewportToWorldPoint(new Vector3(x,y,pos.z));
    }

    /// <summary>
    /// 根据移动方向切换 Sprite
    /// 左右方向：站立/走路交替（模拟步行动画）
    /// 上下方向：切换正/背面图
    /// </summary>
    void UpdateSprite()
    {
        if (sr == null) return;

        bool moving = moveInput.magnitude > 0.1f;

        // 左右移动优先
        if (Mathf.Abs(moveInput.x) > 0.1f)
        {
            if (moveInput.x < 0)
            {
                // 向左
                if (moving)
                {
                    // 走路动画：左立 ↔ 左走
                    walkTimer += Time.deltaTime;
                    if (walkTimer >= walkInterval)
                    {
                        sr.sprite = sr.sprite == spriteLeft ? spriteLeftWalk : spriteLeft;
                        walkTimer = 0f;
                    }
                }
                else
                {
                    sr.sprite = spriteLeft;
                }
            }
            else
            {
                // 向右
                if (moving)
                {
                    walkTimer += Time.deltaTime;
                    if (walkTimer >= walkInterval)
                    {
                        sr.sprite = sr.sprite == spriteRight ? spriteRightWalk : spriteRight;
                        walkTimer = 0f;
                    }
                }
                else
                {
                    sr.sprite = spriteRight;
                }
            }
        }
        else if (moveInput.y > 0.1f)
        {
            // 向上：背面
            sr.sprite = spriteBack;
        }
        else if (moveInput.y < -0.1f)
        {
            // 向下：正面
            sr.sprite = spriteFront;
        }
        // 停止时保持当前图
    }
}
