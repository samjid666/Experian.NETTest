using System.Collections;
using System.Collections.Generic;

namespace NftApi.Core.Models
{
    public class SearchResponse<T> : IEnumerable<T>
    {
        public string? SearchQuery { get; set; }
        public int RecordCount { get; set; }
        public IEnumerable<T> Records { get; set; } = new List<T>();

        public IEnumerator<T> GetEnumerator() => Records.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => Records.GetEnumerator();
    }
}
