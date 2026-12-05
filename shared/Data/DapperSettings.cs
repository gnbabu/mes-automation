using Dapper;

namespace Shared.Data
{
    public static class DapperSettings
    {
        private static bool _initialized;

        public static void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            DefaultTypeMap.MatchNamesWithUnderscores = true;
            _initialized = true;
        }
    }
}
