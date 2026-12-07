using OpenQA.Selenium;

namespace Selenium.BaseComponents.Services
{
    public interface IBrowserVideoRecorder : IAsyncDisposable
    {
        Task StartAsync(
            IWebDriver driver,
            string outputPath,
            CancellationToken cancellationToken = default);

        Task<string?> StopAsync(
            CancellationToken cancellationToken = default);
    }
}