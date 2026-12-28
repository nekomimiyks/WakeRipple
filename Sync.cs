using System;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Drawing;
using System.Collections.Generic;

[assembly:System.Reflection.AssemblyTitle("WakeRipple")]
[assembly:System.Reflection.AssemblyProduct("WakeRipple")]
[assembly:System.Reflection.AssemblyDescription("ウェイクリップル - テレビの電源連動")]
[assembly:System.Reflection.AssemblyVersion("0.17.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("0.17.0.0")]
[assembly:System.Reflection.AssemblyInformationalVersion("0.17.0")]
[assembly:System.Reflection.AssemblyCompany("nekomimiyks")]
[assembly:System.Reflection.AssemblyCopyright("Copyright © 2026 nekomimiyks")]
class Link:IDisposable {
 TcpClient tcp=new TcpClient();
 SslStream s;
 public byte[] peer;
 static byte[] join(params byte[][] parts){return parts.SelectMany(x=>x).ToArray();}
 static byte[] v(int n){return n<128?new[]{(byte)n}:join(new[]{(byte)(128|(n&127))},v(n>>7));}
 static byte[] n(int k,int x){return join(v(k*8),v(x));}
 static byte[] b(int k,params byte[][] p){var x=join(p);return join(v(k*8+2),v(x.Length),x);}
 static byte[] t(int k,string x){return b(k,Encoding.UTF8.GetBytes(x));}
 static int read(Stream f){
 int r=0;
 for(int i=0;i<32;i+=7){int x=f.ReadByte();if(x<0)throw new EndOfStreamException();r|=(x&127)<<i;if(x<128)return r;}
 throw new InvalidDataException();}
 static Dictionary<int,byte[]> fields(byte[] data){
 var d=new Dictionary<int,byte[]>();
 using(var m=new MemoryStream(data)){
 while(m.Position<m.Length){
 int tag=read(m);
 if(tag%8==0)d[tag>>3]=BitConverter.GetBytes(read(m));
 else if(tag%8==2){int len=read(m);if(len<0||len>m.Length-m.Position)throw new InvalidDataException();
 var p=new byte[len];m.Read(p,0,len);d[tag>>3]=p;}
 else throw new InvalidDataException();}}
 return d;}
 void send(byte[] data){var p=join(v(data.Length),data);lock(tcp)s.Write(p,0,p.Length);}
 Dictionary<int,byte[]> next(){
 int l=read(s);if(l<1||l>1048576)throw new InvalidDataException();
 byte[] a=new byte[l];for(int i=0;i<l;){int r=s.Read(a,i,l-i);if(r==0)throw new EndOfStreamException();i+=r;}
 return fields(a);}
 public void Open(string host,X509Certificate2 cert,byte[] pin){
 int port=pin==null?6467:6466;
 if(!tcp.ConnectAsync(host,port).Wait(3000))throw new IOException(L.T(115));
 tcp.ReceiveTimeout=5000;tcp.SendTimeout=3000;
 s=new SslStream(tcp.GetStream(),false,(sender,c,chain,err)=>{
 peer=c.GetRawCertData();return pin==null||peer.SequenceEqual(pin);});
 s.AuthenticateAsClient(host,new X509CertificateCollection{cert},System.Security.Authentication.SslProtocols.Tls12,false);
 }
 void pair(int k,int reply,params byte[][] data){
 send(join(n(1,2),n(2,200),b(k,data)));
 var d=next();if(!d.ContainsKey(reply)||!d.ContainsKey(2)||BitConverter.ToInt32(d[2],0)!=200)throw new IOException(L.T(78)+k);}
 static byte[] pub(X509Certificate2 c){
 var p=((RSA)c.PublicKey.Key).ExportParameters(false);return join(p.Modulus,p.Exponent);}
 public void ShowCode(){
 pair(10,11,t(1,"atvremote"),t(2,"WakeRipple"));
 var enc=join(n(1,3),n(2,6));
 pair(20,20,b(1,enc),n(3,1));pair(30,31,b(1,enc),n(2,1));
 }
 public void Pair(X509Certificate2 cert,string x){
 if(x.Length!=6)throw new IOException(L.T(20));
 byte[] hash=SHA256.Create().ComputeHash(join(pub(cert),pub(new X509Certificate2(peer)),new[]{Convert.ToByte(x.Substring(2,2),16),Convert.ToByte(x.Substring(4),16)}));
 if(hash[0]!=Convert.ToByte(x.Substring(0,2),16))throw new IOException(L.T(40));
 pair(40,41,b(1,hash));}
 public void Remote(Action<bool> status){
 int flags=0;
 while(true){
 var d=next();
 if(d.ContainsKey(1)){
 flags=BitConverter.ToInt32(fields(d[1])[1],0)&(1|2|32|64|512);
 Features=flags;send(b(1,n(1,flags),b(2,n(3,1),t(4,"1"),t(5,"WakeRipple"),t(6,"1.0"))));}
 if(d.ContainsKey(2))send(b(2,n(1,flags)));
 if(d.ContainsKey(8)){var a=fields(d[8]);send(b(9,n(1,a.ContainsKey(1)?BitConverter.ToInt32(a[1],0):0)));}
 if(d.ContainsKey(40)){tcp.ReceiveTimeout=90000;var a=fields(d[40]);status(a.ContainsKey(1)&&a[1][0]!=0);}
 if(d.ContainsKey(3))throw new IOException(L.T(29));
 }}
 public int Features; static byte[] PowerKey(int d){return b(10,n(1,26),n(2,d));}
 public virtual void Key(){send(PowerKey(1));Thread.Sleep(100);send(PowerKey(2));} static byte[] VolumeFrame(bool up){return b(10,n(1,up?24:25),n(2,3));} public void Volume(bool up){send(VolumeFrame(up));}
 public void Dispose(){tcp.Close();}
 public static void Test(){if(BitConverter.ToString(VolumeFrame(true))!="52-04-08-18-10-03"||BitConverter.ToString(VolumeFrame(false))!="52-04-08-19-10-03")throw new Exception("volume");
 if(BitConverter.ToString(PowerKey(1))!="52-04-08-1A-10-01"||BitConverter.ToString(PowerKey(2))!="52-04-08-1A-10-02")throw new Exception();
 var p=b(10,n(1,224),n(2,3));
 if(BitConverter.ToString(p)!="52-05-08-E0-01-10-03"||fields(fields(p)[10])[1][0]!=224)throw new Exception();
 }
}

partial class Sync:Form {
 static string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TVSync");
 static string file=Path.Combine(dir,"settings"),log=Path.Combine(dir,"events.log");
 static object gate=new object();
 static void Log(string msg){lock(gate)try{
 if(File.Exists(log)&&new FileInfo(log).Length>500000){File.Copy(log,log+".old",true);File.Delete(log);}
 File.AppendAllText(log,DateTime.Now.ToString("s")+" "+msg+Environment.NewLine);}catch{}}
 static X509Certificate2 Cert(){
 string f=Path.Combine(dir,"identity");
 if(!File.Exists(f)){
 using(var key=new RSACng(2048)){
 var req=new CertificateRequest("CN=WakeRipple",key,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
 using(var c=req.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1),DateTimeOffset.Now.AddYears(10)))
 File.WriteAllBytes(f,ProtectedData.Protect(c.Export(X509ContentType.Pfx),null,DataProtectionScope.CurrentUser));}}
 return new X509Certificate2(ProtectedData.Unprotect(File.ReadAllBytes(f),null,DataProtectionScope.CurrentUser));}
 X509Certificate2 cert=Cert();
 NotifyIcon tray=new NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath),Text="WakeRipple"};
 TextBox ip=new TextBox{Text="",Width=170};
 Label state=new Label{Width=430,Height=60,Text=L.T(56)};
 NumericUpDown delay=new NumericUpDown{Maximum=120,Value=3,Width=65};
 CheckBox[] options=new[]{L.T(88),L.T(89),L.T(35),L.T(27),L.T(26),L.T(25),L.T(41)}.Select(x=>new CheckBox{Text=x,AutoSize=true}).ToArray();


 bool paused,exit;

 Guid display=new Guid("2B84C20E-AD23-4DDF-93DB-05FFBD7EFCA5");
 [DllImport("user32.dll")]static extern IntPtr RegisterPowerSettingNotification(IntPtr w,ref Guid g,int flags);
 [DllImport("user32.dll")]static extern bool UnregisterPowerSettingNotification(IntPtr h);
 IntPtr token;
 void Report(string msg){Log(msg);state.Text=msg;RefreshStatus();}
  [DllImport("user32.dll",SetLastError=true)]
 static extern bool PostMessage(IntPtr hwnd,uint msg,IntPtr w,IntPtr l);
 async void DisplayTest(){
 if(!active.enabled||testing||paused||power!=true||!options[0].Checked||!options[1].Checked||ip.Text.Trim()!=host){
 Report(L.T(114));return;}
 Cancel();
 var selected=active;int id=revision;
 Report(L.T(19));
 await Task.Delay(3000);
 if(active!=selected||id!=revision||power!=true||paused||!options[0].Checked||!options[1].Checked)return;
 Log("Windows display test SC_MONITORPOWER");
 if(!PostMessage(Handle,0x112,new IntPtr(0xF170),new IntPtr(2)))Report(L.T(109)+Marshal.GetLastWin32Error());
 }
 protected override void WndProc(ref Message m){
 if(m.Msg==0x218){
 int w=m.WParam.ToInt32();
 if(w==0x8013&&m.LParam!=IntPtr.Zero&&(Guid)Marshal.PtrToStructure(m.LParam,typeof(Guid))==display){
 int v=Marshal.ReadInt32(m.LParam,20);Log("Display "+v);
 if(initial){initial=false;}else if(v==0)Event(0,false,(int)delay.Value*1000);else if(v==1)Event(1,true);}
 if(w==4){exiting=true;Event(3,false);exiting=false;}
 if(w==7)Event(4,true);}
 if(m.Msg==0x11){exiting=true;Event(5,false);exiting=false;}
 base.WndProc(ref m);}
 bool exiting=false;bool initial=true;
 static TextBox CodeBox(Form dialog){
 var box=new TextBox{Left=25,Top=218,Width=490,MaxLength=6,CharacterCasing=CharacterCasing.Upper,
 ImeMode=ImeMode.Disable,TextAlign=HorizontalAlignment.Center,Font=new Font("Consolas",18),TabIndex=0};
 box.KeyPress+=(s,e)=>{if(!char.IsControl(e.KeyChar)&&!Uri.IsHexDigit(e.KeyChar))e.Handled=true;};
 box.TextChanged+=(s,e)=>{
 if(box.Text.Length==6&&box.Text.All(Uri.IsHexDigit))dialog.DialogResult=DialogResult.OK;
 };
 return box;
 }
 async Task PairKeyboard(Link link,string address){
 using(var dialog=new Form{Icon=tray.Icon,Text=L.T(31),ClientSize=new Size(540,340),
 StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,
 MinimizeBox=false,MaximizeBox=false,Font=Font,BackColor=Color.White,ForeColor=ink})
 {
 Title(dialog,L.T(47),25,12,492,38,14,true);
 Title(dialog,L.T(49),25,53,490,60,12,true).ForeColor=blue;
 Title(dialog,L.T(28),25,118,490,55,11);
 Title(dialog,L.T(140),25,178,490,32,10);
 var box=CodeBox(dialog);box.Enabled=false;dialog.Controls.Add(box);
 var cancel=Btn(dialog,L.T(129),25,274,148,42,()=>dialog.DialogResult=DialogResult.Cancel);
 dialog.CancelButton=cancel;
 Task ready=null;
 string reason=L.T(76);

 var start=Btn(dialog,L.T(48),186,274,329,42,()=>{},true);
 dialog.AcceptButton=start;
 start.Click+=async (s,e)=>{
 if(ready!=null)return;
 dialog.AcceptButton=null;box.Enabled=true;box.Focus();
 if(!box.Focused){box.Enabled=false;return;}
 start.Enabled=false;

 ready=Task.Run(()=>{link.Open(address,cert,null);

 link.ShowCode();});
 try{await ready;}
 catch(Exception ex){if(!dialog.IsDisposed&&dialog.Visible){reason=ex.GetBaseException().Message;dialog.DialogResult=DialogResult.Cancel;}}
 };
 dialog.Shown+=(s,e)=>start.Focus();
 var result=dialog.ShowDialog(this);

 if(result!=DialogResult.OK||ready==null)throw new IOException(reason);
 string entered=box.Text;
 await ready;
 await Task.Run(()=>link.Pair(cert,entered));
 }}
 readonly ComboBox nearby=new ComboBox{Width=300,DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=420};
 readonly Label discoveryInfo=new Label{Width=440,Height=46,Text=L.T(60)};
 bool finding;
 async void SearchTV(){
 if(finding||probing||pairing)return;
 finding=true;Page(5);state.Text=L.T(139);nearby.Items.Clear();discoveryInfo.Text=L.T(127);
 try{
 var items=await Task.Run(()=>Discovery.Find());
 if(IsDisposed)return;
 Remember(items);nearby.Items.AddRange(items);
 discoveryInfo.Text=items.Length==0?L.T(97):items.Length+L.T(7);
 if(items.Length>0){
 int idx=Array.FindIndex(items,x=>x.Address==host);
 if(idx>=0)nearby.SelectedIndex=idx;
 else if(host==""&&items.Length==1&&ip.Text==""){nearby.SelectedIndex=0;ip.Text=items[0].Address;}
 }
 Log(discoveryInfo.Text);
 }catch(Exception e){discoveryInfo.Text=L.T(93)+e.GetBaseException().Message;Log(discoveryInfo.Text);}
 finally{finding=false;if(!IsDisposed&&page==5){if(nearby.Items.Count>0&&ip.Text.Trim()!="")UpdateTarget();Page(1);state.Text=pin==""?L.T(64):host+L.T(4);}}}
 string Locate(string oldAddress,byte[] known){
 foreach(var tv in Discovery.Find().Where(x=>x.Address!=oldAddress).Take(8)){
 try{using(var probe=new Link()){probe.Open(tv.Address,cert,known);return tv.Address;}}catch(Exception){}}
 return null;}
#if STORE_BUILD
 async void SaveOptions(){try{
 bool requested=options[6].Checked;
 options[6].Checked=await WakeRipple.StartupRegistration.SetPackageStartupEnabledAsync(requested);
 if(requested!=options[6].Checked){Report("Windows Settings > Apps > Startup > WakeRipple");return;}
#else
 void SaveOptions(){ try{using(var k=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){
 if(options[6].Checked)k.SetValue("TVSync","\""+Application.ExecutablePath+"\" /boot");else k.DeleteValue("TVSync",false);}
#endif
 Save();Report(L.T(144));}catch(Exception ex){Report(ex.Message);}}
 Sync(bool boot,bool preview=false){active=new Device(this);L.lang=0;BuildUI();LoadNames();if(File.Exists(file))LoadDevices(File.ReadAllLines(file));
 SetupLanguage();Page(pin==""?4:0); if(!preview)Shown+=async (s,e)=>{tray.Visible=true;token=RegisterPowerSettingNotification(Handle,ref display,0);
#if STORE_BUILD
 try{options[6].Checked=await WakeRipple.StartupRegistration.IsPackageStartupEnabledAsync();}catch(Exception error){Log(error.Message);}
#endif
 if(token==IntPtr.Zero)Log(L.T(130));
 if(pin==""){await Task.Delay(3000);if(!IsDisposed&&page==4&&Visible&&!language.DroppedDown)SearchTV();}else{foreach(var d in devices)d.Connect();FindRegisteredName();if(boot){Hide();Event(2,true);}}};
 FormClosing+=(s,e)=>{if(!exit&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();return;}
 foreach(var d in devices)d.Close();Cancel();UnregisterPowerSettingNotification(token);tray.Dispose();};
 }
 [STAThread] static void Main(string[] args){
 Directory.CreateDirectory(dir);
 if(args.Contains("/test")){file=Path.Combine(dir,"unused-test-settings");Discovery.Test();Link.Test();using(var c=Cert()){if(!c.HasPrivateKey)throw new Exception();}
 Application.EnableVisualStyles();
 using(var f=new Sync(false)){
 var hwnd=f.Handle;for(int j=0;j<6;j++)f.Page(j);for(int k=1;k<=9;k++)f.SetLanguage(k,false);f.Toggle();f.Toggle();f.TestSelection();
 using(var d=new Form())using(var input=CodeBox(d)){
 input.Text="01a2B";if(d.DialogResult!=DialogResult.None)throw new Exception("short");
 input.Text="01a2BZ";if(d.DialogResult!=DialogResult.None)throw new Exception("invalid");
 input.Text="01a2Bf";if(d.DialogResult!=DialogResult.OK)throw new Exception("submit");}
 f.Request(false,"test",20);f.Request(true,"test");
 var watch=System.Diagnostics.Stopwatch.StartNew();
 while(watch.ElapsedMilliseconds<100){Application.DoEvents();Thread.Sleep(5);}
 if(f.want!=true)throw new Exception("cancel");
 f.Cancel();f.TestDevices();f.tray.Dispose();}return;}
 bool first;using(var mutex=new Mutex(true,"Local\\TVSync55C745",out first)){
 if(!first){MessageBox.Show(L.T(32));return;}
 Application.EnableVisualStyles();Application.Run(new Sync(args.Contains("/boot")));}}
}
