using System.Collections;
using UnityEngine;

/// <summary>
/// 场景切换触发区 —— 挂在场景边缘的触发区域上
/// 出口位置和交互由章节地图统一管理
/// 同一个出口支持点击寻路和靠近交互
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class SceneTransitionTrigger : MonoBehaviour
{
    /// <summary>
    /// 触发区贴边方式
    /// </summary>
    public enum Edge
    {
        None,       // 使用固定位置，不自动贴边
        Left,       // 贴左边
        Right,      // 贴右边
        Top,        // 贴上边
        Bottom,     // 贴下边
        CenterTop,  // 上方居中（如大门）
        BottomLeft  // 左下角
    }

    [Header("目标场景设置")]
    [Tooltip("要切换到的场景名称")]
    public string targetSceneName;

    [Tooltip("目标场景中的出生点ID")]
    public string spawnPointId;

    [Tooltip("按钮上显示的文字")]
    public string buttonText = "进入";

    [Header("触发区位置")]
    [Tooltip("贴边方式：自动定位到画面边缘")]
    public Edge edge = Edge.None;

    [Tooltip("触发区大小")]
    public Vector2 triggerSize = new Vector2(2f, 4f);

}
