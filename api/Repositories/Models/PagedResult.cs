namespace AutomationAPI.Repositories.Models
{
    public class PagedResult<T>
    {
        public List<T> Data { get; set; } = new();

        public int TotalRecords { get; set; }

        public int PageNumber { get; set; }

        public int PageSize { get; set; }
    }
}