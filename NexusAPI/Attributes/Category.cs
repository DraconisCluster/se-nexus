using System;

namespace NexusAPI.Attributes
{
    public class Category : Attribute
    {
        public string category { get; set; }

        public Category(string Category)
        {
            this.category = Category;
        }

        public Category() { }
    }


}
