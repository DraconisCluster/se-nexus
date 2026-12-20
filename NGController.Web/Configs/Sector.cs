
using NexusAPI.Structures;
using ProtoBuf;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Xml.Serialization;
using NexusAPI.Attributes;
using NexusAPI.ConfigAPI;
using ColorPicker.Models;
using System.Windows.Media;
using System.Windows.Navigation;

namespace NGController.Web.Configs
{
    [System.Reflection.Obfuscation()]
    public class Sector : ConfigModelBase, IDataErrorInfo
    {
        private SectorData _data = new SectorData();

        public Sector()
        {

        }

        public SectorData Serializable => _data;

        public string SectorName
        {
            get => _data.SectorName; 
            set => SetValue(x => _data.SectorName = x, value);
        }

        public string SectorDescription
        {
            get => _data.SectorDescription; 
            set => SetValue(x => _data.SectorDescription = x, value);
        }

        public byte OnServerID
        {
            get => _data.OnServerID; 
            set => SetValue(x => _data.OnServerID = x, value);
        }

        public SectorShapeEnum SectorShape
        {
            get => _data.SectorShape; 
            set => SetValue(x => _data.SectorShape = x, value);
        }



        //Position Vector OR Position 1
        public double X
        {
            get => _data.X; 
            set => SetValue(x => _data.X = x, value);
        }

        public double Y
        {
            get => _data.Y; 
            set => SetValue(x => _data.Y = x, value);
        }

        public double Z
        {
            get => _data.Z; 
            set => SetValue(x => _data.Z = x, value);
        }


        //DirectionVector OR Position 2
        public double DX
        {
            get => _data.DX; 
            set => SetValue(x => _data.DX = x, value);
        }

        public double DY
        {
            get => _data.DY; 
            set => SetValue(x => _data.DY = x, value);
        }

        public double DZ
        {
            get => _data.DZ; 
            set => SetValue(x => _data.DZ = x, value);
        }


        public float RadiusKM
        {
            get => _data.RadiusKM; 
            set => SetValue(x => _data.RadiusKM = x, value);
        }

        public float RingRadiusKM
        {
            get => _data.RingRadiusKM; 
            set => SetValue(x => _data.RingRadiusKM = x, value);
        }


        public ushort SectorID
        {
            get => _data.SectorID; 
            set => SetValue(x => _data.SectorID = x, value);
        }

        public string SectorBoundaryScript
        {
            get => _data.SectorBoundaryScript; 
            set => SetValue(x => _data.SectorBoundaryScript = x, value);
        }

        public SectorBorderTexture SectorBoundaryTexture
        {
            get => _data.BorderTexture;
            set => SetValue(x => _data.BorderTexture = x, value);
        }

        public SerializableColor SectorBoundaryColor 
        {
            get => _data.BorderColor;
            set => SetValue(x => _data.BorderColor = x, value);
        }

        public bool HiddenSector
        {
            get => _data.HiddenSector;
            set => SetValue(x => _data.HiddenSector = x, value);
        }

        public bool EnableSectorInfoProvider
        {
            get => _data.EnableSectorInfoProvider;
            set => SetValue(x => _data.EnableSectorInfoProvider = x, value);
        }






        [XmlIgnore]
        public ObservableCollection<Server> servers { get { return Root.ConfiguredServers; } }


        public string Error { get; set; }



        public string this[string columnName]
        {
            get
            {
                string result = null;

                if (columnName == "SectorID")
                {
                    if (SectorID <= 0)
                        result = "Please enter a valid positive sectorID!";
                }

                if (columnName == "RadiusKM")
                {
                    if (RadiusKM < 0)
                        result = "Please enter a valid positive Radius!";
                }

                if (columnName == "OnServerID")
                {
                    if (OnServerID == 0)
                        result = "Please enter a valid OnServer ID!";
                }

                if(columnName == "RingRadiusKM")
                {
                    if (RingRadiusKM >= RadiusKM && SectorShape == SectorShapeEnum.Torus)
                        result = "Ring Radius cannot be bigger then Radius";
                    else if (RingRadiusKM <= 0)
                        result = "Ring Radius Needs to Be a Positive Non-Zero Number";
                }

                //Console.WriteLine(result);
                return result;
            }


        }
    }
}
