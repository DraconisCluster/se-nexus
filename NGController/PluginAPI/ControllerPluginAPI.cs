using NGController.Services;
using System;
using Microsoft.EntityFrameworkCore;
#if !NEXUS_HEADLESS
using System.Windows.Controls;
#endif

namespace NGController.PluginAPI
{
    public abstract class ControllerPluginAPI : ControllerServiceAPI
    {
        public ControllerPluginAPI() { 
        
            //This cant go here. Needs to be in the controller itself
        }


        public virtual Version PluginVersion { get; set; }
#if !NEXUS_HEADLESS
        public virtual UserControl UserControl { get; private set; }
#endif


        protected virtual void OnSQLModelCreating(ModelBuilder modelBuilder)
        {

        }


    }
}
