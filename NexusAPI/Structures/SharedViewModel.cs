using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
#if !NEXUS_HEADLESS
using System.Windows.Threading;
#endif
using System.Xml.Serialization;

namespace NexusAPI.Structures
{
    [Serializable]
    public abstract class SharedViewModel : INotifyPropertyChanged, INotifyCollectionChanged
    {
        //public static Action SaveConfigs;

        [XmlIgnore]
        public SharedViewModel ParentModel { get; set; }

        public SharedViewModel()
        {
            attachCollectionsChanged();
        }


        /// <inheritdoc />
        public event PropertyChangedEventHandler PropertyChanged;

        /// <inheritdoc />
        public event NotifyCollectionChangedEventHandler CollectionChanged;

        public virtual void OnPropertyChanged([CallerMemberName] string propName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
            ParentModel?.ParentModelPropertyChanged(this, new PropertyChangedEventArgs(propName));


        }

        public void ParentModelPropertyChanged(object ChildSender, PropertyChangedEventArgs args)
        {
            OnPropertyChanged();
        }


        protected virtual void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
        {
            NotifyCollectionChangedEventHandler collectionChanged = CollectionChanged;
            if (collectionChanged != null)
                foreach (NotifyCollectionChangedEventHandler nh in collectionChanged.GetInvocationList())
                {
#if !NEXUS_HEADLESS
                    var dispObj = nh.Target as DispatcherObject;

                    var dispatcher = dispObj?.Dispatcher;
                    if (dispatcher != null && !dispatcher.CheckAccess())
                    {
                        dispatcher.BeginInvoke(
                            (Action)(() => nh.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset))),
                            DispatcherPriority.DataBind);
                        continue;
                    }
#endif

                    nh.Invoke(this, e);
                }
        }


        /// <summary>
        /// Assign a value to the given field and raise PropertyChanged for the caller.
        /// </summary>
        protected virtual void SetValue<T>(ref T field, T value, [CallerMemberName] string propName = "")
        {

            bool val = EqualityComparer<T>.Default.Equals(field, value);
            if (val)
                return;

            field = value;
            OnPropertyChanged(propName);
        }

        /// <summary>
        /// Assign a value using the given setter and raise PropertyChanged for the caller.
        /// </summary>
        protected virtual void SetValue<T>(Action<T> setter, T value, [CallerMemberName] string propName = "")
        {
            if (setter == null)
                throw new ArgumentNullException(nameof(setter));

            setter.Invoke(value);
            OnPropertyChanged(propName);
        }

        /// <summary>
        /// Fires PropertyChanged for all properties.
        /// </summary>
        public void RefreshModel()
        {
            foreach (var property in GetType().GetProperties())
                OnPropertyChanged(property.Name);
        }

        public virtual void attachCollectionsChanged()
        {

        }



        public void Items_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged();



            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:

                    foreach(var item in e.NewItems)
                    {
                        if(item is SharedViewModel model)
                        {
                            model.ParentModel = this;
                        }
                    }

                    break;

                case NotifyCollectionChangedAction.Remove:
                    break;
                case NotifyCollectionChangedAction.Replace:

                    break;
                case NotifyCollectionChangedAction.Reset:
                    break;

                default:
                    break;
            }
        }
    }


}
