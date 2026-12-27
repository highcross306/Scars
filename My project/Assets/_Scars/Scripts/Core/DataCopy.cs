using System.Collections.Generic;

namespace Scars.Core
{
    // 데이터 속성의 internal 쓰기용: 넘겨받은 목록을 복사해 저장한다 (바깥에서 고친 배열이 데이터를 바꾸지 않게)
    internal static class DataCopy
    {
        public static T[] ToArray<T>(IReadOnlyList<T> values)
        {
            if (values == null) return new T[0];
            var copy = new T[values.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = values[i];
            return copy;
        }

        public static List<T> ToList<T>(IReadOnlyList<T> values)
        {
            return values == null ? new List<T>() : new List<T>(values);
        }
    }
}
