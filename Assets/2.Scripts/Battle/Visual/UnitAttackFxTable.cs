using System;
using UnityEngine;

public class UnitAttackFxTable : ScriptableObject
{
    [Serializable]
    private struct Entry
    {
        [Tooltip("코어 직업 ID (예: warrior)")]
        public string unitTypeId;
        [Tooltip("비우면 효과 없이 바로 맞음")]
        public ActionFx attackFx;
    }

    [SerializeField] private Entry[] entries;

    public bool TryGetFx(string unitTypeId, out ActionFx fx)
    {
        for (int i = 0; i < entries.Length; i++)
        {
            if (entries[i].unitTypeId == unitTypeId)
            {
                fx = entries[i].attackFx;
                return true;
            }
        }

        Debug.LogError($"공격 연출표에 없는 직업: {unitTypeId}", this);
        fx = null;
        return false;
    }
}
