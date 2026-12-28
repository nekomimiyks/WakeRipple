using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

internal class Television {
 public string Name,Address;
 public override string ToString(){return Name+"    "+Address;}
}
internal static class Discovery {
 const string Service="_androidtvremote2._tcp.local";
 static byte[] Query(){
 var q=new List<byte>{0x57,0x52,0,0,0,1,0,0,0,0,0,0};
 foreach(string part in Service.Split('.')){
 q.Add((byte)part.Length);q.AddRange(Encoding.ASCII.GetBytes(part));}
 q.AddRange(new byte[]{0,0,12,0,1});return q.ToArray();}
 static int Word(byte[] p,ref int i){
 if(i+2>p.Length)throw new InvalidDataException();
 return (p[i++]<<8)|p[i++];}
 static string Name(byte[] p,ref int i){
 int j=i,end=-1;
 var parts=new List<string>();
 for(int k=0;k<128&&j<p.Length;k++){
 int n=p[j++];
 if(n==0){i=end<0?j:end;return string.Join(".",parts);}
 if(n>=192&&j<p.Length){
 if(end<0)end=j+1;
 j=((n&63)<<8)|p[j];continue;}
 if(n>63||j+n>p.Length)break;
 parts.Add(Encoding.UTF8.GetString(p,j,n));j+=n;}
 throw new InvalidDataException();}
 internal static string Parse(byte[] p){
 if(p.Length<12||(p[2]&128)==0)return null;
 int i=4,q=Word(p,ref i),records=Word(p,ref i)+Word(p,ref i)+Word(p,ref i);
 while(q-->0){Name(p,ref i);i+=4;}
 while(records-->0){
 string owner=Name(p,ref i);
 int type=Word(p,ref i),cls=Word(p,ref i)&32767;
 int ttl=Word(p,ref i)|Word(p,ref i);
 int len=Word(p,ref i),stop=i+len;
 if(stop>p.Length)throw new InvalidDataException();
 if(ttl!=0&&type==12&&cls==1&&owner.Equals(Service,StringComparison.OrdinalIgnoreCase)){
 string instance=Name(p,ref i);
 if(i==stop&&instance.EndsWith("."+Service,StringComparison.OrdinalIgnoreCase)){
 string label=instance.Substring(0,instance.Length-Service.Length-1);
 if(label.Length>0&&!label.Any(char.IsControl))return label;}}
 i=stop;}
 return null;}
 static List<Television> Browse(IPAddress local){
 var found=new List<Television>();
 using(var u=new UdpClient(new IPEndPoint(local,0))){
 u.Client.SetSocketOption(SocketOptionLevel.IP,SocketOptionName.MulticastInterface,local.GetAddressBytes());
 u.Client.ReceiveTimeout=250;
 var dest=new IPEndPoint(IPAddress.Parse("224.0.0.251"),5353);
 var buf=Query();
 for(int attempt=0;attempt<3;attempt++){
 u.Send(buf,buf.Length,dest);
 var watch=System.Diagnostics.Stopwatch.StartNew();
 while(watch.ElapsedMilliseconds<1000){
 try{
 IPEndPoint from=null;
 var packet=u.Receive(ref from);
 if(from.Port!=5353)continue;
 var label=Parse(packet);
 if(label!=null)found.Add(new Television{Name=label,Address=from.Address.ToString()});
 }catch(InvalidDataException){}catch(SocketException ex){if(ex.SocketErrorCode!=SocketError.TimedOut)throw;}
 }}}
 return found;}
 public static Television[] Find(){
 var interfaces=NetworkInterface.GetAllNetworkInterfaces().Where(x=>x.OperationalStatus==OperationalStatus.Up&&x.SupportsMulticast&&x.NetworkInterfaceType!=NetworkInterfaceType.Loopback);
 var ips=interfaces.SelectMany(x=>x.GetIPProperties().UnicastAddresses).Select(x=>x.Address).Where(a=>a.AddressFamily==AddressFamily.InterNetwork).Distinct().ToArray();
 if(ips.Length==0)throw new IOException(L.T(21));
 var results=new System.Collections.Concurrent.ConcurrentBag<List<Television>>();
 Parallel.ForEach(ips,a=>{try{results.Add(Browse(a));}catch(SocketException){}});
 if(results.IsEmpty)throw new IOException(L.T(74));
 return results.SelectMany(x=>x).GroupBy(x=>x.Address).Select(x=>x.First()).OrderBy(x=>x.Name).ToArray();}
 public static void Test(){
 var p=Query().ToList();p[2]=132;p[7]=1;
 p.AddRange(new byte[]{192,12,0,12,0,1,0,0,0,120,0,9,6,53,53,67,55,52,53,192,12});
 if(Parse(p.ToArray())!="55C745"||Parse(Query())!=null)throw new Exception("PTR");
 p[p.Count-1]=(byte)(p.Count-2);
 try{Parse(p.ToArray());}catch(InvalidDataException){return;}
 throw new Exception("pointer cycle");}
}
