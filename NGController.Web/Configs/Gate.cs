using NexusAPI.Attributes;
using NexusAPI.ConfigAPI;
using NexusAPI.Structures;
using ProtoBuf;
using System;
using System.Xml.Serialization;

namespace NGController.Web.Configs
{
    [System.Reflection.Obfuscation()]
    public class Gate : ConfigModelBase
    {
        private GateData _data = new GateData();

        public Gate()
        {

        }

        public GateData Serializable => _data;


        private bool _ShowNameEditor = false;
        [XmlIgnore]
        public bool ShowNameEditor
        {
            get => _ShowNameEditor; set => SetValue(ref _ShowNameEditor, value);
        }



        public string Name
        {
            get => _data.Name; 
            set => SetValue(x => _data.Name = x, value);
        }

        public bool isEnabled
        {
            get => _data.isEnabled; 
            set => SetValue(x => _data.isEnabled = x, value);
        }

        public bool OneWay
        {
            get => _data.OneWay; 
            set => SetValue(x => _data.OneWay = x, value);
        }

        public string GateScript
        {
            get => _data.GateScript; 
            set => SetValue(x => _data.GateScript = x, value);
        }



        /* Gate Descriptions 1 & 2 */
        public string Description1
        {
            get => _data.Description1; 
            set => SetValue(x => _data.Description1 = x, value);
        }

        public string Description2
        {
            get => _data.Description2; 
            set => SetValue(x => _data.Description2 = x, value);
        }



        /* Gate Servers 1 & 2 */
        public byte Gate1ServerID
        {
            get => _data.Gate1ServerID; 
            set => SetValue(x => _data.Gate1ServerID = x, value);
        }

        public byte Gate2ServerID
        {
            get => _data.Gate2ServerID; 
            set => SetValue(x => _data.Gate2ServerID = x, value);
        }



        /* Position Vectors 1 & 2 */
        public double VP1x
        {
            get => _data.VP1x; 
            set => SetValue(x => _data.VP1x = x, value);
        }

        public double VP1y
        {
            get => _data.VP1y; 
            set => SetValue(x => _data.VP1y = x, value);
        }

        public double VP1z
        {
            get => _data.VP1z; 
            set => SetValue(x => _data.VP1z = x, value);
        }


        public double VP2x
        {
            get => _data.VP2x; 
            set => SetValue(x => _data.VP2x = x, value);
        }

        public double VP2y
        {
            get => _data.VP2y; 
            set => SetValue(x => _data.VP2y = x, value);
        }

        public double VP2z
        {
            get => _data.VP2z; 
            set => SetValue(x => _data.VP2z = x, value);
        }



        /* Direction Vectors 1 & 2 */

        public double VD1x
        {
            get => _data.VD1x; 
            set => SetValue(x => _data.VD1x = x, value);
        }

        public double VD1y
        {
            get => _data.VD1y; 
            set => SetValue(x => _data.VD1y = x, value);
        }

        public double VD1z
        {
            get => _data.VD1z; 
            set => SetValue(x => _data.VD1z = x, value);
        }


        public double VD2x
        {
            get => _data.VD2x; 
            set => SetValue(x => _data.VD2x = x, value);
        }


        public double VD2y
        {
            get => _data.VD2y; 
            set => SetValue(x => _data.VD2y = x, value);
        }


        public double VD2z
        {
            get => _data.VD2z; 
            set => SetValue(x => _data.VD2z = x, value);
        }



        /* Radius 1 & 2 */

        public double DetectionRadius1
        {
            get => _data.DetectionRadius1; 
            set => SetValue(x => _data.DetectionRadius1 = x, value);
        }

        public double DetectionRadius2
        {
            get => _data.DetectionRadius2; 
            set => SetValue(x => _data.DetectionRadius2 = x, value);
        }


        /* Particle Effect Name 1 & 2 */

        public string ParticleEffect1
        {
            get => _data.ParticleEffect1; 
            set => SetValue(x => _data.ParticleEffect1 = x, value);
        }

        public string ParticleEffect2
        {
            get => _data.ParticleEffect2; 
            set => SetValue(x => _data.ParticleEffect2 = x, value);
        }


        public string this[string columnName] => throw new NotImplementedException();

        public string Error => throw new NotImplementedException();
    }
}
