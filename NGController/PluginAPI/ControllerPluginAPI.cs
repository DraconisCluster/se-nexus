using NGController.Services;
using System;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;

namespace NGController.PluginAPI
{
    public abstract class ControllerPluginAPI : ControllerServiceAPI
    {
        public ControllerPluginAPI() { 
        
            //This cant go here. Needs to be in the controller itself
        }


        public virtual Version PluginVersion { get; set; }
        public virtual UserControl UserControl { get; private set; }


        protected virtual void OnSQLModelCreating(ModelBuilder modelBuilder)
        {

        }


    }
}
