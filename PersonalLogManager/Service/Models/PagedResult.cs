using System.Collections.Generic;

namespace PersonalLogManager.Service.Models
{
    public sealed class PagedResult<T>
    {
        public List<T> Items { get; set; } = [];

        public int Page { get; set; }

        public int PageSize { get; set; }

        public int TotalCount { get; set; }

        public int TotalPages { get; set; }

        public bool HasMore { get; set; }

        public int? NextPage { get; set; }

        public PagedResult()
        {
        }

        public PagedResult(List<T> items, int page, int pageSize, int totalCount, int totalPages)
        {
            Items = items;
            Page = page;
            PageSize = pageSize;
            TotalCount = totalCount;
            TotalPages = totalPages;
            HasMore = page < totalPages;

            if (HasMore)
            {
                NextPage = page + 1;
            }
            else
            {
                NextPage = null;
            }
        }
    }
}
