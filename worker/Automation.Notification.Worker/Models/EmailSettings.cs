using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Notification.Worker.Models
{
    public class EmailSettings
    {
        public string Host { get; set; }
            = string.Empty;

        public int Port { get; set; }

        public string Username { get; set; }
            = string.Empty;

        public string Password { get; set; }
            = string.Empty;

        public bool EnableSsl { get; set; }

        public bool UseDefaultCredentials { get; set; }

        public string FromAddress { get; set; }
            = string.Empty;

        public string FromName { get; set; }
            = string.Empty;
    }

}
