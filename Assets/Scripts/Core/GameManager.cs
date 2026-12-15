using System;
using UnityEngine;
using Aesheria.Core;       // 核心系统命名空间
using Aesheria.AI;         // AI 旁白命名空间
using Aesheria.Combat;     // 战斗系统命名空间
using Aesheria.UI;         // UI 系统命名空间

/// <summary>
/// 游戏主控制器 —— 管理四维数值、角色属性、战斗、存档、AI旁白和结局触发
/// 使用 DontDestroyOnLoad 确保跨场景持久化
/// </summary>
public class GameManager : MonoBehaviour
{
    public Journey Session { get; private set; }
    public WorldState World => Session.world;
    public Traveler Actor => Session.Active;
    // 供当前章节和旧 UI 读取。角色数据只保存在成员上。
    public int prosperity => World.prosperity;
    public int ecology => World.ecology;
    public int awakening => Actor.awakening;
    public int guardianship => Actor.guardianship;
    public int spiritCrystals => Actor.crystals;
    public CharacterAttributes characterAttributes => Actor.attributes;
    public Combatant playerCombatant => Actor.combatant;
    public CombatUI combatUI;

    // ========== 事件系统 ==========
    public event Action OnValuesChanged;            // 数值变化时触发，供 UI 刷新监听
    public event Action<int> OnEcologyThresholdCrossed; // 生态值跨越阈值时触发，供 NPC 反应监听

    public static GameManager Instance { get; private set; }
    public bool Collapsed => Session.Collapsed;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        ResetJourney();
    }

    void Start()
    {
        if (Instance == this) gameObject.AddComponent<DialogueUI>();
    }

    public void ResetJourney() => Restore(Journey.Begin());

    public void Restore(Journey session)
    {
        if (session == null || !session.Valid()) throw new ArgumentException("无效的队伍状态");
        Session = session;
        RefreshUI();
    }

    public void TakeAction(PlayerAction action) =>
        UpdateValues(action.deltaProsperity,action.deltaEcology,action.deltaAwakening,action.deltaGuardianship);

    public void UpdateValues(int deltaP, int deltaE, int deltaA, int deltaG) =>
        Apply(Actor.Id,deltaP,deltaE,deltaA,deltaG);

    public bool Apply(string actorId,int p,int e,int a,int g,int crystals=0)
    {
        int previous = GetEcologyLevel(ecology);
        if (!Session.Apply(actorId,p,e,a,g,crystals)) return false;
        if (previous != GetEcologyLevel(ecology)) OnEcologyThresholdCrossed?.Invoke(ecology);
        RefreshUI();
        if (Collapsed) TriggerEnding();
        return true;
    }

    /// <summary>
    /// 4=繁荣期, 3=警示期, 2=危机期, 1=崩塌期, 0=死寂期
    /// </summary>
    private int GetEcologyLevel(int value)
    {
        if (value >= 81) return 4;  // 繁荣期（健康）
        if (value >= 61) return 3;  // 警示期
        if (value >= 41) return 2;  // 危机期
        if (value >= 21) return 1;  // 崩塌期
        return 0;                   // 死寂期
    }

    /// <summary>
    /// 初始化角色属性，并重建战斗属性
    /// 由 AttributeAllocator（角色创建面板）在确认属性后调用
    /// </summary>
    public void InitializeCharacterAttributes(CharacterAttributes attrs)
    {
        Actor.SetAttributes(attrs);
        RefreshUI();
    }

    /// <summary>
    /// 供外部调用的 UI 刷新方法（因为事件无法从外部直接触发）
    /// </summary>
    public void RefreshUI()
    {
        OnValuesChanged?.Invoke();
    }

    /// <summary>
    /// 请求 AI 旁白描述
    /// 构建包含当前四维数值的提示词，通过 AIDMClient 发送给 DeepSeek API
    /// 如果 API 请求失败，返回默认的模拟文本
    /// </summary>
    public void RequestAIDescription(Action<string> onResult)
    {
        // 构建提示词：包含当前四维数值
        string prompt = $"当前繁荣度{prosperity}，生态值{ecology}，觉醒值{awakening}，守护值{guardianship}。请用一句富有哲理和诗意的话描述这个世界此刻的状态，呼应繁荣与生态的矛盾。";

        // 获取或添加 AIDMClient 组件
        AIDMClient aiClient = GetComponent<AIDMClient>();
        if (aiClient == null)
        {
            aiClient = gameObject.AddComponent<AIDMClient>();
        }

        // 发送请求，提供成功和失败回调
        aiClient.RequestNarrative(prompt, onResult, (error) => {
            Debug.LogWarning($"AI 请求失败: {error}");
            onResult?.Invoke("[灵脉沉默] 艾瑟瑞亚的意志暂时无法触及。");
        });
    }

    // ========== 战斗系统 ==========

    /// <summary>
    /// 开始一场战斗
    /// 1. 确保玩家战斗属性已初始化
    /// 2. 创建 CombatManager 并初始化战斗
    /// 3. 注册战斗结束回调（销毁 CombatManager 并发放奖励）
    /// 4. 显示战斗 UI
    /// </summary>
    public void StartBattleWith(EnemyData enemy)
    {
        var actorId = Actor.Id;
        var session = Session;

        // 动态创建 CombatManager GameObject（战斗结束后自动销毁）
        GameObject cmObj = new GameObject("CombatManager");
        CombatManager cm = cmObj.AddComponent<CombatManager>();
        cm.StartCombat(playerCombatant, enemy);

        // 注册战斗结束回调：发放奖励并销毁 CombatManager
        cm.OnCombatEnd.AddListener(() => {
            if (session == Session && cm.player.IsAlive) Apply(actorId,0,5,10,15);
            Destroy(cmObj); // 防止内存泄漏
        });

        // 显示战斗 UI（优先使用缓存的引用，否则动态查找）
        if (combatUI != null)
        {
            combatUI.ShowCombat(cm);
        }
        else
        {
            combatUI = FindObjectOfType<CombatUI>();
            if (combatUI != null)
                combatUI.ShowCombat(cm);
            else
                Debug.LogWarning("CombatUI not found - battle running without UI");
        }
    }

    /// <summary>
    /// 进行察觉检定（D&D 5e 技能检定）
    /// d20 + 感知调整值 vs 难度等级(DC)
    /// </summary>
    public bool MakePerceptionCheck(int dc)
    {
        if (characterAttributes == null) return false;
        int total = DiceRoller.SkillCheck(characterAttributes.WisMod, 0);
        return total >= dc;
    }

    /// <summary>
    /// 触发结局
    /// 根据当前四维数值由 EndingManager 判定结局类型
    /// 显示结局 UI 面板
    /// </summary>
    public void TriggerEnding()
    {
        DialogueUI.Instance?.End(EndingManager.DetermineEnding(this));
    }
}
