using Newtonsoft.Json;
using System;

namespace BTLService.Models
{
    internal class MyTabUrl
    {
        public string id { get; set; }
        public string title { get; set; }
        public string url { get; set; }
        public string status { get; set; }
        public DateTime start_time { get; set; }
        public DateTime end_time { get; set; }
    }
}
