using BTLService.Models;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace BTLService.Networking
{
    internal class TabUrlMonitor
    {
        private readonly List<MyTabUrl> tabs = new List<MyTabUrl>();
        private readonly ChromeDriver driver;

        public TabUrlMonitor()
        {
            var options = new ChromeOptions();
            options.AddArgument("--start-maximized");
            options.AddArgument("--disable-blink-features=AutomationControlled");
            options.AddArgument("--no-sandbox");
            options.AddArgument("--disable-dev-shm-usage");

            // Dùng profile riêng
            string userDataDir = Path.Combine(Path.GetTempPath(), "selenium_profile_" + Guid.NewGuid());
            Directory.CreateDirectory(userDataDir);
            options.AddArgument($"--user-data-dir={userDataDir}");

            var service = ChromeDriverService.CreateDefaultService();
            driver = new ChromeDriver(service, options);
        }

        public void StartMonitoring(string startUrl = "https://example.com")
        {
            driver.Navigate().GoToUrl(startUrl);

            var tab = new MyTabUrl
            {
                id = Guid.NewGuid().ToString(),
                title = driver.Title,
                url = driver.Url,
                status = "active",
                start_time = DateTime.UtcNow
            };
            tabs.Add(tab);

            LogHelper.WriteLogInfo($"[Start] {tab.title} - {tab.url}");

            string lastUrl = driver.Url;
            string lastTitle = driver.Title;

            // Vòng lặp theo dõi realtime
            while (true)
            {
                Thread.Sleep(1000);

                string currentUrl = driver.Url;
                string currentTitle = driver.Title;

                if (currentUrl != lastUrl || currentTitle != lastTitle)
                {
                    tab.end_time = DateTime.UtcNow;
                    tab.status = "closed";

                    LogHelper.WriteLogInfo($"[Exited] {lastTitle} - {lastUrl}");

                    var newTab = new MyTabUrl
                    {
                        id = Guid.NewGuid().ToString(),
                        title = currentTitle,
                        url = currentUrl,
                        status = "active",
                        start_time = DateTime.UtcNow
                    };

                    tabs.Add(newTab);
                    LogHelper.WriteLogInfo($"[New] {newTab.title} - {newTab.url}");

                    lastUrl = currentUrl;
                    lastTitle = currentTitle;
                }
            }
        }

        public List<MyTabUrl> GetTabUrls()
        {
            // Trả danh sách các tab đã theo dõi
            return tabs;
        }

        public void StopMonitoring()
        {
            foreach (var tab in tabs)
            {
                if (tab.status == "active")
                {
                    tab.status = "closed";
                    tab.end_time = DateTime.UtcNow;
                }
            }

            driver.Quit();
            LogHelper.WriteLogInfo("[Monitor stopped]");
        }
    }
}
