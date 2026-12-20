using System.Xml.Serialization;
using System.Xml;
using System.IO;

namespace NGController.Utils
{
    public class XMLSerializers
    {
        public static void SerializeXML<T>(T Data, string file)
        {
            var xmlWriterSettings = new XmlWriterSettings() { Indent = true };
            var serializer = new XmlSerializer(typeof(T));
            using (var writer = XmlWriter.Create(file, xmlWriterSettings))
            {
                serializer.Serialize(writer, Data);
            }
        }

        public static T DeserializeXML<T>(string file)
        {
            if (!File.Exists(file) || !Path.HasExtension(file))
                return default(T);


            var serializer = new XmlSerializer(typeof(T));
            using (var reader = XmlReader.Create(file))
            {
                return (T)serializer.Deserialize(reader);
            }
        }

        public static T DeserializeXML<T>(Stream stream)
        {
            var serializer = new XmlSerializer(typeof(T));
            using (var reader = XmlReader.Create(stream))
            {
                return (T)serializer.Deserialize(reader);
            }
        }
    }
}
