using Automation.Cleanup.Worker.Interfaces;
using Automation.Cleanup.Worker.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Cleanup.Worker.Services
{
    public class CleanupCacheService
    {
        private readonly ICleanupRepository _repository;

        private List<CleanupRuleModel> _cache =
            new();

        private DateTime _lastRefresh =
            DateTime.MinValue;

        public CleanupCacheService(
            ICleanupRepository repository)
        {
            _repository = repository;
        }

        public async Task<List<CleanupRuleModel>>
            GetRulesAsync()
        {
            if (_cache.Any() &&
                DateTime.Now <
                _lastRefresh.AddMinutes(5))
            {
                return _cache;
            }

            _cache =
                (await _repository
                    .GetActiveRulesAsync())
                .ToList();

            _lastRefresh =
                DateTime.Now;

            return _cache;
        }
    }
}
