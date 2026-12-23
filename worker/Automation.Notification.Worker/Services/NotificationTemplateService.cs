using Automation.Notification.Worker.Interfaces;
using Automation.Notification.Worker.Models;
using Microsoft.Extensions.Options;
using Shared.Data.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Notification.Worker.Services
{
    public class NotificationTemplateService
        : INotificationTemplateService
    {
        private readonly NotificationSettings _settings;

        public NotificationTemplateService(
            IOptions<NotificationSettings> options)
        {
            _settings = options.Value;
        }

        public async Task<string> RenderSubjectAsync(
            string templateName,
            Dictionary<string, string> data)
        {
            var path =
                GetTemplatePath(
                    templateName,
                    "subject");

            var template =
                await File.ReadAllTextAsync(path);

            var subject =
                ReplaceTokens(
                    template,
                    data);

            return subject
                .Replace("\r", " ")
                .Replace("\n", " ")
                .Trim();
        }

        public async Task<string> RenderBodyAsync(
            string templateName,
            Dictionary<string, string> data)
        {
            var path =
                GetTemplatePath(
                    templateName,
                    "body");

            var template =
                await File.ReadAllTextAsync(path);

            return ReplaceTokens(
                template,
                data);
        }

        private string GetTemplatePath(
            string templateName,
            string templateType)
        {
            var path = Path.Combine(
                _settings.TemplateFolder,
                $"{templateName}.{templateType}.txt");

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    $"Notification template '{templateName}.{templateType}.txt' was not found.",
                    path);
            }

            return path;
        }

        private static string ReplaceTokens(
            string template,
            Dictionary<string, string> data)
        {
            foreach (var item in data)
            {
                template =
                    template.Replace(
                        $"{{{{{item.Key}}}}}",
                        item.Value);
            }

            return template;
        }
    }
}
