using System;

namespace NexusAPI.Attributes
{
    public class Range : Attribute
    {
        public double Minimum { get; set; }
        public double Maximum { get; set; }

        public Range(double min, double max)
        {
            this.Minimum = min;
            this.Maximum = max;
        }

        public Range() { }
    }


}
