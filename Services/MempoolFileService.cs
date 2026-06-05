using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ConsoleApp1.Services
{
    public class MempoolFileService
    {
        private readonly string _FilePath = "mempool.json";

        public void SaveMempool(List<Models.transaction> mempool)
        {
            var json = System.Text.Json.JsonSerializer.Serialize(mempool);
            System.IO.File.WriteAllText(_FilePath, json);
        }

        public List<Models.transaction> LoadMempool()
        {
            if (System.IO.File.Exists(_FilePath))
            {
                var json = System.IO.File.ReadAllText(_FilePath);
                var mempool = System.Text.Json.JsonSerializer.Deserialize<List<Models.transaction>>(json);
                if (mempool != null)
                {
                    return mempool;
                }
            }
            return new List<Models.transaction>();
        }
    }
}
