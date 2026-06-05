using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ConsoleApp1.Models
{
    public class PeerInfo
    {
        public string Host { get; set; }
        public int Port { get; set; }
        public PeerInfo(string host, int port)
        {
            this.Host = host;
            this.Port = port;
        }
    }
}
