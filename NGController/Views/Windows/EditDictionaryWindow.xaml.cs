using NexusAPI.Structures;
using System;
using System.Collections;
using System.Collections.ObjectModel;
using System.Windows;
using Wpf.Ui.Controls;

namespace NGController.Views.Windows
{
    /// <summary>
    /// Interaction logic for EditDictionaryWindow.xaml
    /// </summary>
    public partial class EditDictionaryWindow : FluentWindow
    {
        public EditDictionaryWindow(IDictionary dictionary)
        {
            InitializeComponent();
            DataContext = dataGridItems;
            this.dictionary = dictionary;

            dataGridItems.Clear();
            Type dictType = dictionary.GetType();
            _itemType = typeof(DictionaryItem<,>).MakeGenericType(dictType.GenericTypeArguments[0], dictType.GenericTypeArguments[1]);

            foreach (var key in dictionary.Keys)
                dataGridItems.Add((IDictionaryItem)Activator.CreateInstance(_itemType, key, dictionary[key]));

            ItemGrid.ItemsSource = dataGridItems;
        }

        public event Action<IDictionary> OnDataUpdated;
        private ObservableCollection<IDictionaryItem> dataGridItems = new ObservableCollection<IDictionaryItem>();
        private Type _itemType;
        private readonly IDictionary dictionary;

        private void AddNew_OnClick(object sender, RoutedEventArgs e)
        {
            dataGridItems.Add((IDictionaryItem)Activator.CreateInstance(_itemType));
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            dictionary.Clear();
            foreach (IDictionaryItem item in dataGridItems)
                dictionary[item.Key] = item.Value;
            OnDataUpdated?.Invoke(dictionary);
            Close();
        }

        private interface IDictionaryItem
        {
            object Key { get; set; }
            object Value { get; set; }
        }

        private class DictionaryItem<TKey, TValue> : SharedViewModel, IDictionaryItem
        {
            private TKey _key;
            private TValue _value;

            object IDictionaryItem.Key { get => _key; set => SetValue(ref _key, (TKey)value); }
            object IDictionaryItem.Value { get => _value; set => SetValue(ref _value, (TValue)value); }

            public TKey Key { get => _key; set => SetValue(ref _key, value); }
            public TValue Value { get => _value; set => SetValue(ref _value, value); }

            public DictionaryItem()
            {
                _key = default;
                _value = default;
            }

            public DictionaryItem(TKey key, TValue value)
            {
                _key = key;
                _value = value;
            }
        }

    }
}
