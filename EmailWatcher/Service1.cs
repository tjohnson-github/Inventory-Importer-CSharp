using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;
using System.Timers;

namespace EmailWatcher
{
    public partial class Service1 : ServiceBase
    {
        private static readonly string standardMappingsSpreadsheetId = ConfigurationManager.AppSettings.Get("standardMappingsSpreadsheetId")
            ?? throw new ConfigurationErrorsException("standardMappingsSpreadsheetId");

        private static readonly string advancedMappingsSpreadsheetId = ConfigurationManager.AppSettings.Get("advancedMappingsSpreadsheetId")
            ?? throw new ConfigurationErrorsException("advancedMappingsSpreadsheetId");

        private static readonly string prePricedItemsSpreadsheetId = ConfigurationManager.AppSettings.Get("prePricedItemsSpreadsheetId")
           ?? throw new ConfigurationErrorsException("prePricedItemsSpreadsheetId");

        private static readonly string sqlConnectionString = ConfigurationManager.AppSettings.Get("sqlConnectionString")
            ?? throw new ConfigurationErrorsException("sqlConnectionString");

        Timer timer;
        SmtpClient client;

        public Service1()
        {
            InitializeComponent();
        }

        protected override void OnStart(string[] args)
        {
            client = new SmtpClient("smtp.gmail.com", 587)
            {
                Credentials = new NetworkCredential(
                    ConfigurationManager.AppSettings.Get("gmailUsername")
                    ?? throw new ConfigurationErrorsException("gmailUsername"),
                    ConfigurationManager.AppSettings.Get("gmailPassword")
                    ?? throw new ConfigurationErrorsException("gmailPassword")
                ),
                EnableSsl = true
            };

            timer = new Timer(60000);
            timer.Elapsed += new ElapsedEventHandler(CheckEmail);
        }

        protected override void OnStop()
        {
            client.Dispose();
        }

        static void CheckEmail(object sender, ElapsedEventArgs args)
        {
            using (SmtpClient smtp = new SmtpClient("smtp.gmail.com", 587))
            {
                smtp.Credentials = new NetworkCredential(username, password);
                smtp.EnableSsl = true;
                smtp.Send(mail);
            }
        }
    }
}
