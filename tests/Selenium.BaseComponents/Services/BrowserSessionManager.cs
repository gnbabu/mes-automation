using OpenQA.Selenium;

namespace Selenium.BaseComponents.Services
{
    public sealed class BrowserSessionManager : IDisposable
    {
        private readonly Dictionary<int, IWebDriver> _sessions = new();

        private readonly object _sync = new();

        private int? _activeLoginUserId;

        public int? ActiveLoginUserId
        {
            get
            {
                lock (_sync)
                {
                    return _activeLoginUserId;
                }
            }
        }

        public IWebDriver? ActiveDriver
        {
            get
            {
                lock (_sync)
                {
                    if (!_activeLoginUserId.HasValue)
                        return null;

                    return _sessions.TryGetValue(
                        _activeLoginUserId.Value,
                        out var driver)
                        ? driver
                        : null;
                }
            }
        }

        public bool TryActivate(
            int loginUserId,
            out IWebDriver? driver)
        {
            lock (_sync)
            {
                if (_sessions.TryGetValue(
                    loginUserId,
                    out driver))
                {
                    _activeLoginUserId = loginUserId;
                    return true;
                }

                return false;
            }
        }

        public void RegisterAndActivate(
            int loginUserId,
            IWebDriver driver)
        {
            ArgumentNullException.ThrowIfNull(driver);

            lock (_sync)
            {
                if (_sessions.ContainsKey(loginUserId))
                {
                    throw new InvalidOperationException(
                        $"A browser session already exists for " +
                        $"LoginUserId={loginUserId}.");
                }

                _sessions.Add(loginUserId, driver);

                _activeLoginUserId = loginUserId;
            }
        }

        public void Dispose()
        {
            List<IWebDriver> drivers;

            lock (_sync)
            {
                drivers = _sessions.Values.ToList();

                _sessions.Clear();

                _activeLoginUserId = null;
            }

            foreach (var driver in drivers)
            {
                try
                {
                    driver.Quit();
                }
                catch
                {
                    // Continue disposing remaining sessions.
                }

                try
                {
                    driver.Dispose();
                }
                catch
                {
                    // Continue disposing remaining sessions.
                }
            }
        }
    }
}