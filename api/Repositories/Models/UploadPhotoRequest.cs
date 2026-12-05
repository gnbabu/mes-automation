namespace AutomationAPI.Repositories.Models
{
    public sealed class UploadPhotoRequest
    {
        public IFormFile File { get; set; } = null!;
    }
}
