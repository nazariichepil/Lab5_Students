using System;
using System.Collections.Generic;
using System.Linq;

namespace Lab5_Students
{
    public class Repository<T> where T : class
    {
        private readonly List<T> _items = new List<T>();

        public void Add(T item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            _items.Add(item);
        }

        public bool Remove(T item)
        {
            if (item == null)
                return false;

            return _items.Remove(item);
        }

        public bool Update(Predicate<T> match, T updatedItem)
        {
            if (match == null || updatedItem == null)
                return false;

            int index = _items.FindIndex(match);
            if (index == -1)
                return false;

            _items[index] = updatedItem;
            return true;
        }

        public T? Find(Predicate<T> match)
        {
            if (match == null)
                return null;

            return _items.Find(match);
        }

        public List<T> FindAll(Predicate<T> match)
        {
            if (match == null)
                return new List<T>();

            return _items.FindAll(match);
        }

        public List<T> GetAll()
        {
            return new List<T>(_items);
        }

        public void Clear()
        {
            _items.Clear();
        }
    }
}
