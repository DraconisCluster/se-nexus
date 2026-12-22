using NGController.Services;
using NexusAPI.Messages;
using System;
using System.Collections.Generic;
using static NexusAPI.Messages.SunRotationMessage;
using System.Threading.Tasks;

namespace NGController.SyncComponents
{
    public class SunRotationSync : ControllerServiceAPI
    {
        private IDisposable Timer;
        private static TimeSpan TickClockSpan = new TimeSpan(0, 0, 0, 1, 0);
        private static int GamesTimeSpawn = 0;
        private readonly ControllerConfigService _configs;
        private readonly IControllerPlatform _platform;

        public SunRotationSync(ControllerConfigService configs, IControllerPlatform platform)
        {
            _platform = platform;
            _configs = configs;
        }


        public override void StartNetworking()
        {
            //GamesTimeSpawn = 60 * 
            Timer = _platform.StartTimer(TickClockSpan, Timer_Tick);
        }

        public override Task StopService()
        {
            Timer?.Dispose();
            return base.StopService();
        }
        private void Timer_Tick()
        {
            List<SunTime> times = new List<SunTime>();
            foreach(var group in _configs.MainConfigs.ConfiguredSettings)
            {

                if(group.CurrentSunTick >= group.GameSettings.SunRotationIntervalMinutes*60)
                {
                    group.CurrentSunTick = 0;
                }
                else
                {
                    group.CurrentSunTick++;
                }


                times.Add(new SunTime(group.CurrentSunTick, group.GameSettings.SunRotationIntervalMinutes, group.ID));
            }

            SunRotationMessage msg = new SunRotationMessage(times);
            msg.Publish(NexusAPI.Structures.MessageType.SunRotationSync);
        }
    }
}
