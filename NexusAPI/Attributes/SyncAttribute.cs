using System;

namespace NexusAPI.Attributes
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class SyncAttribute : Attribute
    {
        public enum RunType
        {
            Sectored,
            Synced
        }


        public string Note { get; }

        public SyncAttribute(string note)
        {
            Note = note;
        }
    }


}
