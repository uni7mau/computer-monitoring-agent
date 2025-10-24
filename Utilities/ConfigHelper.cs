using System;
using System.Configuration;

namespace BTLService.Utilities
{
    internal class ConfigHelper
    {
        private static string serverUrl = ConfigurationManager.AppSettings["WEBSOCKETURL"];
        private static string destination = ConfigurationManager.AppSettings["DESTINATION"];
        private static string username = ConfigurationManager.AppSettings["USERNAME"];
        private static string password = ConfigurationManager.AppSettings["PASSWORD"];

        public static string GetConnectionUrl() { return serverUrl; }
        public static Uri GetConnectionUri() { return new Uri(serverUrl); }
        public static string getDestination() { return destination; }
        public static string getUsername() { return username; }
        public static string getPassword() { return password; }
    }
}
