using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>按当前场景的配置，从尚未经历的事件中随机选择一个。</summary>
[RequireComponent(typeof(BoxCollider2D))]
public class RandomEventTrigger : MonoBehaviour
{
    [SerializeField] private string[] eventPaths;

    public string Choose(QuestState progress)
    {
        var pool = new List<string>();
        if (eventPaths != null)
            foreach (var path in eventPaths)
                if (!progress.HasFlag(path)) pool.Add(path);
        return pool.Count == 0 ? null : pool[Random.Range(0, pool.Count)];
    }
}
