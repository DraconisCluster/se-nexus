using NexusAPI.Attributes;
using NexusAPI.Structures;
using System;
using System.Xml.Serialization;

namespace NGController.Web.Configs
{
    /// Base for web config models. Derives from the shared SharedViewModel so models can be parented to
    /// shared types such as GameSessionSettings. Adds a Root lookup so models no longer reach for statics.
    [Serializable]
    public abstract class ConfigModelBase : SharedViewModel
    {
        /// The root BaseConfig this model belongs to. Null until the tree is attached.
        [XmlIgnore]
        public BaseConfig Root => this as BaseConfig ?? (ParentModel as ConfigModelBase)?.Root;
    }
}
