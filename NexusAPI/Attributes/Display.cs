using System;

namespace NexusAPI.Attributes
{
    public class Display : Attribute
    {
        public string Name { get; set; }
        public string Description { get; set; }

        public Display(string Name, string Description)
        {
            this.Name = Name;
            this.Description = Description;
        }

        public Display() { }
    }


}
