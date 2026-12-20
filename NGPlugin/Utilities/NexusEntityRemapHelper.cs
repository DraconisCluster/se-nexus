using System.Collections.Generic;
using VRage.Library.Utils;
using VRage;
using VRage.ModAPI;
using NGPlugin.SyncComponents.Gameplay;

namespace NGPlugin.Utilities
{
    internal class NexusEntityRemapHelper : IMyRemapHelper
    {
        private static int DEFAULT_REMAPPER_SIZE = 512;
        public uint totalEntitiesRemaped = 0;

        private Dictionary<long, long> m_oldToNewMap = new Dictionary<long, long>(DEFAULT_REMAPPER_SIZE);

        private Dictionary<string, Dictionary<int, int>> m_groupMap = new Dictionary<string, Dictionary<int, int>>();

        public long RemapEntityId(long oldEntityId)
        {
            if (!m_oldToNewMap.TryGetValue(oldEntityId, out var value))
            {
                value = oldEntityId;
                if (!EntityIDSync.IsMappedCorrectly(oldEntityId))
                {
                    value = MyEntityIdentifier.AllocateId();
                    totalEntitiesRemaped++;
                }

                m_oldToNewMap.Add(oldEntityId, value);
            }
            return value;
        }

        public string RemapEntityName(long newEntityId)
        {
            return newEntityId.ToString();
        }

        public int RemapGroupId(string group, int oldValue)
        {
            if (!m_groupMap.TryGetValue(group, out var value))
            {
                value = new Dictionary<int, int>();
                m_groupMap.Add(group, value);
            }
            if (!value.TryGetValue(oldValue, out var value2))
            {
                value2 = MyRandom.Instance.Next();
                value.Add(oldValue, value2);
            }
            return value2;
        }

        public void Clear()
        {
            m_oldToNewMap.Clear();
            m_groupMap.Clear();
        }

        public Dictionary<long, long> GetRemapInfo()
        {
            return m_oldToNewMap;
        }
    }
}
