using ProtoBuf;
using System.Xml.Serialization;

namespace NexusAPI.Structures
{
    [ProtoContract]
    public class SerializableColor
    {
        public SerializableColor() { }

        public SerializableColor(byte r, byte g, byte b, byte a = 255)
        {
            PackedValue = (uint)(r | g << 8 | b << 16 | a << 24);
        }

        [XmlIgnore]
        [ProtoMember(1)]
        public uint PackedValue { get; set; }

        public byte R
        {
            get => (byte)PackedValue;
            set => PackedValue = (PackedValue & 0xFFFFFF00) | value;
        }

        public byte G 
        {
            get => (byte)(PackedValue >> 8);
            set => PackedValue = (PackedValue & 0xFFFF00FF) | (uint)(value << 8);
        }

        public byte B
        {
            get => (byte)(PackedValue >> 16);
            set => PackedValue = (PackedValue & 0xFF00FFFF) | (uint)(value << 16);
        }

        public byte A
        {
            get => (byte)(PackedValue >> 24);
            set => PackedValue = (PackedValue & 0x00FFFFFF) | (uint)(value << 24);
        }

        public static SerializableColor White => new SerializableColor(255, 255, 255, 255);
    }
}
