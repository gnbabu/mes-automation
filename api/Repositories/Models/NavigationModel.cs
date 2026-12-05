namespace AutomationAPI.Repositories.Models
{
    public class NavigationModel
    {
        public int NavigationId { get; set; }

        public string NavigationCode { get; set; } = string.Empty;

        public string NavigationName { get; set; } = string.Empty;

        public string? NavigationDescription { get; set; }

        public string Route { get; set; } = string.Empty;

        public string? Icon { get; set; }

        public int DisplayOrder { get; set; }

        public int? ParentNavigationId { get; set; }

        public bool CanView { get; set; }

        public bool CanCreate { get; set; }

        public bool CanEdit { get; set; }

        public bool CanDelete { get; set; }

        public bool CanExecute { get; set; }

        public bool CanApprove { get; set; }
    }
}
