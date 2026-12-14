using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace FFMpegDownloader.Collections;

public sealed class ObservableDictionary<TKey, TValue>
    : IDictionary<TKey, TValue>,
      IList<KeyValuePair<TKey, TValue>>,
      INotifyCollectionChanged,
      INotifyPropertyChanged
    where TKey : notnull
{

    public ObservableDictionary(IEqualityComparer<TKey>? comparer)
    {
        Dictionary = new(comparer);
    }

    public ObservableDictionary(IDictionary<TKey, TValue> dictionary, IEqualityComparer<TKey>? comparer)
    {
        Dictionary = new(dictionary, comparer);
    }

    #region Champs

    private readonly OrderedDictionary<TKey, TValue> Dictionary;

    #endregion

    #region Propriétés

    public TValue this[TKey key]
    {
        get => Dictionary[key];
        set
        {
            if (Dictionary.TryGetValue(key, out TValue? oldValue))
            {
                int index = Dictionary.IndexOf(key);
                TKey existingKey = Dictionary.GetAt(index).Key;

                Dictionary[key] = value;

                OnCollectionChanged(
                    new NotifyCollectionChangedEventArgs(
                        NotifyCollectionChangedAction.Replace,
                        new KeyValuePair<TKey, TValue>(existingKey, value),
                        new KeyValuePair<TKey, TValue>(existingKey, oldValue),
                        index));
            }
            else
            {
                Add(key, value);
            }
        }
    }

    public KeyValuePair<TKey, TValue> this[int index]
    {
        get => Dictionary.GetAt(index);
        set
        {
            KeyValuePair<TKey, TValue> oldItem = Dictionary.GetAt(index);

            Dictionary.SetAt(index, value.Key, value.Value);

            OnCollectionChanged(
                new NotifyCollectionChangedEventArgs(
                    NotifyCollectionChangedAction.Replace,
                    value,
                    oldItem,
                    index));
        }
    }

    public ICollection<TKey> Keys => Dictionary.Keys;

    public ICollection<TValue> Values => Dictionary.Values;

    #endregion

    #region Propriétés calculées

    public int Count => Dictionary.Count;

    public bool IsReadOnly => false;

    private ICollection<KeyValuePair<TKey, TValue>> Items => Dictionary;

    #endregion

    #region Événements

    public event NotifyCollectionChangedEventHandler? CollectionChanged;
    public event PropertyChangedEventHandler? PropertyChanged;

    #endregion

    #region Notifieurs

    private void OnCollectionChanged(NotifyCollectionChangedEventArgs args)
    {
        CollectionChanged?.Invoke(this, args);

        OnPropertyChanged(nameof(Count));
        OnPropertyChanged(nameof(Keys));
        OnPropertyChanged(nameof(Values));
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    #endregion

    #region Méthodes

    public void Add(TKey key, TValue value)
    {
        int index = Dictionary.Count;

        Dictionary.Add(key, value);

        OnCollectionChanged(
            new NotifyCollectionChangedEventArgs(
                NotifyCollectionChangedAction.Add,
                new KeyValuePair<TKey, TValue>(key, value),
                index));
    }

    public void Add(KeyValuePair<TKey, TValue> item) => Add(item.Key, item.Value);

    public void Clear()
    {
        if (Count == 0)
            return;

        Dictionary.Clear();

        OnCollectionChanged(
            new NotifyCollectionChangedEventArgs(
                NotifyCollectionChangedAction.Reset));
    }

    public bool Contains(KeyValuePair<TKey, TValue> item) => Dictionary.Contains(item);

    public bool ContainsKey(TKey key) => Dictionary.ContainsKey(key);

    public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex) => Items.CopyTo(array, arrayIndex);

    public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => Dictionary.GetEnumerator();

    public int IndexOf(KeyValuePair<TKey, TValue> item) => Dictionary.IndexOf(item.Key);

    public void Insert(int index, KeyValuePair<TKey, TValue> item)
    {
        Dictionary.Insert(index, item.Key, item.Value);

        OnCollectionChanged(
            new NotifyCollectionChangedEventArgs(
                NotifyCollectionChangedAction.Add,
                item,
                index));
    }

    public bool Remove(TKey key)
    {
        int index = Dictionary.IndexOf(key);
        if (index < 0)
            return false;

        KeyValuePair<TKey, TValue> existingItem = Dictionary.GetAt(index);

        if (!Dictionary.Remove(key))
            return false;

        OnCollectionChanged(
            new NotifyCollectionChangedEventArgs(
                NotifyCollectionChangedAction.Remove,
                existingItem,
                index));

        return true;
    }

    public bool Remove(KeyValuePair<TKey, TValue> item)
    {
        if (!Dictionary.TryGetValue(item.Key, out TValue? value))
            return false;

        if (!EqualityComparer<TValue>.Default.Equals(value, item.Value))
            return false;

        return Remove(item.Key);
    }

    public void RemoveAt(int index)
    {
        KeyValuePair<TKey, TValue> item = Dictionary.GetAt(index);

        Dictionary.RemoveAt(index);

        OnCollectionChanged(
            new NotifyCollectionChangedEventArgs(
                NotifyCollectionChangedAction.Remove,
                item,
                index));
    }

    public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value) => Dictionary.TryGetValue(key, out value);

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    #endregion

}
