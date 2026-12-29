using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OCRMaster
{
    
    public class DataWatcher<T>
    {
        private T _lastValue;

        public event EventHandler ValueChanged;

        public T Value
        {
            get { return _lastValue; }
            set
            {
                if (!AreValuesEqual(_lastValue, value))
                {
                    _lastValue = CloneValue(value); // copy tránh reference
                    Task.Run(() => ValueChanged?.Invoke(this, EventArgs.Empty));
                }
            }
        }

        private bool AreValuesEqual(T a, T b)
        {
            // Cả hai null => bằng nhau
            if (a == null && b == null) return true;
            // Một null, một không => khác nhau
            if (a == null || b == null) return false;

            // Nếu là mảng
            if (a is Array arrA && b is Array arrB)
            {
                if (arrA.Length != arrB.Length) return false;
                return arrA.Cast<object>().SequenceEqual(arrB.Cast<object>());
            }

            // Với kiểu còn lại, dùng Equals
            return a.Equals(b);
        }

        private T CloneValue(T value)
        {
            if (value == null) return value;

            // Nếu là mảng => clone để tránh tham chiếu
            if (value is Array arr)
            {
                var elemType = typeof(T).GetElementType();
                var newArr = Array.CreateInstance(elemType, arr.Length);
                Array.Copy(arr, newArr, arr.Length);
                return (T)(object)newArr;
            }

            // Kiểu đơn trị thì cứ trả về
            return value;
        }
    }

}
