using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BTLService.Utilities
{
    internal class JsonHelper
    {
        public static string ToJson(MyProcess pc)
        {
            return JsonConvert.SerializeObject(pc, Formatting.Indented);
        }
    }
}
