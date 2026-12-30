using System.Collections.Generic;

public class DelayedList<T>
{
    private struct Entry
    {
        public float Left;
        public T Item;
    }

    private readonly List<Entry> entries;

    public DelayedList(int capacity)
    {
        entries = new List<Entry>(capacity);
    }

    public int Count { get { return entries.Count; } }

    public T this[int index] { get { return entries[index].Item; } }

    public void Add(T item, float delay)
    {
        entries.Add(new Entry { Left = delay, Item = item });
    }

    // 프레임마다 한 번 부르고, 그 뒤에 TryTakeDue로 때가 된 것을 꺼낸다.
    public void Advance(float deltaTime)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            Entry entry = entries[i];
            entry.Left -= deltaTime;
            entries[i] = entry;
        }
    }

    // 같은 순간에 끝난 것이 여럿이면 나중에 넣은 것부터 꺼낸다.
    public bool TryTakeDue(out T item)
    {
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            if (entries[i].Left <= 0f)
            {
                item = entries[i].Item;
                entries.RemoveAt(i);
                return true;
            }
        }

        item = default;
        return false;
    }

    public void Clear()
    {
        entries.Clear();
    }
}
