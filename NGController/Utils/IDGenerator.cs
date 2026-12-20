using System;

namespace NGController.Utils
{
    public static class IDGenerator
    {
        private static Random random = new Random((int)DateTime.UtcNow.Ticks);


        public static ushort GetRandomID()
        {
            ushort randomNumber = (ushort)random.Next(ushort.MinValue, ushort.MaxValue);
            return randomNumber;
        }





    }
}
