using UnityEngine;

/// <summary>
/// NPC 对话触发器 —— 挂在 NPC 物体上
/// 章节地图读取对话文件并统一处理交互
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class NpcDialogueTrigger : MonoBehaviour
{
    [Header("对话设置")]
    [Tooltip("Resources 下的 JSON 对话文件路径（不含扩展名），如 Dialogues/tavern_keeper")]
    public string dialogueFile = "";

    [Tooltip("NPC 显示名称")]
    public string npcDisplayName = "NPC";

    [Header("任务完成后对话")]
    [Tooltip("任务完成标志（PlayerPrefs key），留空则不检测")]
    public string questCompleteFlag = "";

    [Tooltip("任务完成后从哪个节点开始对话，如 t0")]
    public string postQuestStartNodeId = "";

}
