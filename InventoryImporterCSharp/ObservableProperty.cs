using System.ComponentModel;

namespace InventoryImporterCSharp
{
    public class ObservableProperty<T>(T value) : INotifyPropertyChanged
    {
        private T internalValue = value;

        public T Value
        {
            get => internalValue;
            set
            {
                internalValue = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
