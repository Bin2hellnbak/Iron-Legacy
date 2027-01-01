using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace Titanium.Harbor
{
    // Only the multiplayer browser sends queries. Hosts reply directly to the
    // sender, without sending player names, machine names or other addresses.
    sealed class CityFinder : IDisposable
    {
        const int DiscoveryPort = 47638;
        internal const ushort GamePort = 47639;
        const string Protocol = "IL1";
        internal sealed class Room
        {
            internal string Code, Address;
            internal bool Compatible, Full;
            internal float Seen;
            internal string Label => !Compatible ? "Different version" : Full ? "Full" : "Join";
        }
        readonly List<(uint ip,uint mask)> routes=new();
        readonly List<IPEndPoint> targets=new();
        readonly byte[] buffer=new byte[128];
        readonly string build, query;
        readonly bool hosting;
        readonly Socket socket;
        readonly List<Room> games=new();
        float next;
        internal string Code {get;} = Guid.NewGuid().ToString("N").Substring(0,6).ToUpperInvariant();
        internal string Address {get;private set;}
        internal IReadOnlyList<Room> Games => games;
        internal bool Available => socket!=null && routes.Count>0;

        internal CityFinder(string version, bool host)
        {
            build=version;
            hosting=host;
            query=Protocol+"?"+Code;
            try
            {
                foreach(var adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if(adapter.OperationalStatus!=OperationalStatus.Up) continue;
                    foreach(var info in adapter.GetIPProperties().UnicastAddresses)
                    {
                        if(info.Address.AddressFamily!=AddressFamily.InterNetwork || info.IPv4Mask==null) continue;
                        uint ip=Number(info.Address), mask=Number(info.IPv4Mask);
                        // Radmin assigns 26.x addresses. Only accept them on that adapter.
                        bool vpn=(ip>>24)==26 && (adapter.Description+" "+adapter.Name)
                            .IndexOf("Radmin",StringComparison.OrdinalIgnoreCase)>=0;
                        if(!vpn && ip>>24!=10 && ip>>20!=0xac1 && ip>>16!=0xc0a8 && ip>>16!=0xa9fe) continue;
                        if(mask==0) continue;
                        routes.Add((ip,mask));
                        if(Address==null || vpn) Address=info.Address.ToString();
                        if(mask<0xfffffffe)
                        {
                            uint end=ip | ~mask;
                            targets.Add(new IPEndPoint(new IPAddress(new[]{(byte)(end>>24),(byte)(end>>16),
                                (byte)(end>>8),(byte)end}),DiscoveryPort));
                        }
                    }
                }
                socket=new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp);
                socket.EnableBroadcast=!host;
                socket.Bind(new IPEndPoint(IPAddress.Any,host?DiscoveryPort:0));
                socket.Blocking=false;
            }
            catch(Exception e) when(e is SocketException or NetworkInformationException or NotSupportedException)
            {
                socket?.Dispose();
                socket=null;
            }
        }

        static uint Number(IPAddress a)
        {
            var b=a.GetAddressBytes();
            return ((uint)b[0]<<24)|((uint)b[1]<<16)|((uint)b[2]<<8)|b[3];
        }

        internal bool Local(string address)
        {
            if(!IPAddress.TryParse(address,out var a) || a.AddressFamily!=AddressFamily.InterNetwork ||
                a.ToString()!=address) return false;
            uint ip=Number(a);
            foreach(var route in routes)
                if((ip & route.mask)==(route.ip & route.mask) && (ip & ~route.mask)!=0 &&
                    (ip | route.mask)!=uint.MaxValue) return true;
            return false;
        }

        void Send(string message, EndPoint to)
        {
            try { socket.SendTo(Encoding.ASCII.GetBytes(message),to); }
            catch(SocketException) { } // Keep other interfaces usable.
        }

        internal void Poll(bool full=false)
        {
            if(!Available) return;
            float now=Time.realtimeSinceStartup;
            if(!hosting && now>=next)
            {
                next=now+1;
                games.RemoveAll(room=>now-room.Seen>3.5f);
                foreach(var to in targets) Send(query,to);
            }
            // Bound main thread work even on a noisy shared LAN.
            EndPoint source=new IPEndPoint(IPAddress.Any,0);
            try
            {
                for(int i=0;i<8 && socket.Poll(0,SelectMode.SelectRead);i++)
                {
                    int count=socket.ReceiveFrom(buffer,ref source);
                    var peer=(IPEndPoint)source;
                    string address=peer.Address.ToString();
                    if(!Local(address)) continue;
                    string packet=Encoding.ASCII.GetString(buffer,0,count);
                    if(hosting)
                    {
                        if(count==query.Length && packet.StartsWith(Protocol+"?",StringComparison.Ordinal)
                            && ValidCode(packet.Substring(4)))
                            Send(packet+"|"+Code+"|"+(full?"1":"0")+"|"+build,source);
                        continue;
                    }
                    if(peer.Port!=DiscoveryPort || !packet.StartsWith(query+"|",StringComparison.Ordinal)) continue;
                    var fields=packet.Split('|');
                    if(fields.Length!=4 || !ValidCode(fields[1])) continue;
                    var room=games.Find(x=>x.Code==fields[1]);
                    if(room==null)
                    {
                        if(games.Count>=3) continue;
                        room=new Room{Code=fields[1]};
                        games.Add(room);
                    }
                    room.Address=address;
                    room.Seen=now;
                    room.Compatible=fields[3]==build;
                    room.Full=fields[2]!="0";
                }
            }
            catch(SocketException) { }
        }

        static bool ValidCode(string code) => code.Length==6 && int.TryParse(code,
            System.Globalization.NumberStyles.AllowHexSpecifier,null,out _);
        public void Dispose() => socket?.Dispose();
    }
}
