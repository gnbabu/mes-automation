namespace Shared.Data.Interfaces
{
    public interface ILocalStorage
    {
        Task<string> UploadStreamAsync(
            Stream stream,
            string key,
            CancellationToken cancellationToken);

        Task<byte[]> DownloadBytesAsync(
            string storagePath,
            CancellationToken cancellationToken);

        Task DeleteAsync(
            string storagePath,
            CancellationToken cancellationToken);

        Task<string> MoveAsync(
            string sourceKey,
            string destinationKey,
            CancellationToken cancellationToken);

    }
}