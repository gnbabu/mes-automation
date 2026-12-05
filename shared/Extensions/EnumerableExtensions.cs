using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Extensions
{
    public static class EnumerableExtensions
    {
        /// <summary>
        /// Lazily yields lists of up to <paramref name="batchSize"/> items.
        /// Prevents loading the entire sequence into memory.
        /// </summary>
        public static IEnumerable<List<T>> Batch<T>(this IEnumerable<T> source, int batchSize)
        {
            if (source is null) throw new ArgumentNullException(nameof(source));
            if (batchSize <= 0) throw new ArgumentOutOfRangeException(nameof(batchSize));

            var bucket = new List<T>(batchSize);

            foreach (var item in source)
            {
                bucket.Add(item);
                if (bucket.Count == batchSize)
                {
                    yield return bucket;
                    bucket = new List<T>(batchSize);
                }
            }

            if (bucket.Count > 0)
                yield return bucket;
        }
    }

}
