using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.ServiceProcess;
using System.Text;

namespace BTLService
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        static void Main(string[] args)
        {
            if (Environment.UserInteractive)
            {
                var service = new StealProcessService(); 
                System.Diagnostics.Debug.WriteLine("Service is running in debug mode..."); 
                System.Threading.Thread.Sleep(System.Threading.Timeout.Infinite); 
                service.Stop();
            }
            else
            {
                ServiceBase.Run(new ServiceBase[] { new StealProcessService() });
            }
        }
    }
}
