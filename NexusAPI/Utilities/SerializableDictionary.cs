using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using NexusAPI.Structures;
using ProtoBuf;

[ProtoContract]
[XmlRoot("Dictionary")]
public class SerializableDictionary<T, U> : SharedViewModel
{
    public struct Entry
    {
        public T Key;

        public U Value;
    }

    private Dictionary<T, U> dictionary = new Dictionary<T, U>();

    /// <summary>
    /// Public stuff dictionary.
    /// </summary>
    /// <remarks>
    /// Note the XmlIgnore attribute.
    /// </remarks>
    [ProtoMember(1, OverwriteList = true)]
    [XmlIgnore]
    public Dictionary<T, U> Dictionary {
        get {
            return dictionary;
        }
        set {
            dictionary = value;
            OnPropertyChanged();
        }
    }

    public SerializableDictionary() { }

    public SerializableDictionary(Dictionary<T, U> dict)
    {
        Dictionary = dict;
    }

    /// <summary>
    /// Property created expressly for the XmlSerializer
    /// </summary>
    /// <remarks>
    /// Note the XML Serialiazation attributes; they control what elements are named when this object is serialized.
    /// </remarks>
    [XmlArray("dictionary")]
    [XmlArrayItem("item")]
    [ProtoIgnore]
    public Entry[] DictionaryEntryProp {
        get {
            Entry[] array = new Entry[Dictionary.Count];
            int num = 0;
            foreach (KeyValuePair<T, U> item in Dictionary)
            {
                Entry entry = default(Entry);
                entry.Key = item.Key;
                entry.Value = item.Value;
                array[num] = entry;
                num++;
            }
            return array;
        }
        set {
            Dictionary.Clear();
            for (int i = 0; i < value.Length; i++)
            {
                try
                {
                    Dictionary.Add(value[i].Key, value[i].Value);
                }
                catch (Exception)
                {
                }
            }
        }
    }
}
