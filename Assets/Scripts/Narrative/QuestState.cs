using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>每段旅程独立持有一份共享进度，队员轮换不会重置证据、报酬或偶遇。</summary>
[Serializable]
public sealed class QuestState
{
    [SerializeField] List<string> flags = new List<string>();

    public bool HasFlag(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);

    public bool SetFlag(string flag)
    {
        if (string.IsNullOrEmpty(flag) || HasFlag(flag)) return false;
        flags.Add(flag);
        return true;
    }

    internal bool Valid => flags != null && !flags.Exists(string.IsNullOrEmpty);
}
