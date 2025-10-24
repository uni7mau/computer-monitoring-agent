using System;
using System.Data;
using System.Diagnostics;

namespace BTLService
{
    internal class MyProcess
    {
        public int id { get; set; }
        public string name { get; set; }
        public string status { get; set; }
        public int parent_id { get; set; }
        public DateTimeOffset? start_time { get; set; }
        public DateTimeOffset? end_time { get; set; }
    }
}
