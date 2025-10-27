using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WpfApp4_datagrid_big_data.Models
{
    public class TradeData
    {
        public DateTime Time { get; set; }
        public string Code { get; set; }
        public decimal Price { get; set; }
        public long Volume { get; set; }
        public string Direction { get; set; }
        public long Index { get; set; }
    }
}
