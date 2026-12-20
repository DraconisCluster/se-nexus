using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static NexusScriptAPI.NexusScript;

namespace NexusScriptAPI
{
    public class ScriptTypeAttribute : Attribute
    {

        public ScriptType scriptType { get; set; }


        public ScriptTypeAttribute(ScriptType type)
        {
            this.scriptType = type;
        }

    }
}
