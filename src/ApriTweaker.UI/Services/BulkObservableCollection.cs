using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace ApriTweaker.UI.Services;

/// <summary>
/// ObservableCollection with single-notification bulk replacement to avoid
/// firing N separate CollectionChanged layout passes when filtering large lists.
/// </summary>
public sealed class BulkObservableCollection<T> : ObservableCollection<T>
{
    public void ReplaceAll(IEnumerable<T> items)
    {
        CheckReentrancy();
        Items.Clear();
        if (items is ICollection<T> col && Items is List<T> list && list.Capacity < col.Count)
        {
            list.Capacity = col.Count;
        }
        foreach (var item in items)
        {
            Items.Add(item);
        }
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
