using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Sync {
 readonly List<Device> devices=new List<Device>();
 Device active;
 string host {get{return active.host;}set{active.host=value;}}
 string pin {get{return active.pin;}set{active.pin=value;}}
 bool? power {get{return active.power;}}
 Link current {get{return active.current;}}
 int revision {get{return active.revision;}}
 bool testing {get{return active.testing;}}
 bool? want {get{return active.want;}}
 ComboBox picker;
 CheckBox linked;
 bool updating;
 void Cancel(){foreach(var tv in devices)tv.Cancel();active.Cancel();}
 void CancelAutomatic(){foreach(var tv in devices)tv.CancelAutomatic();}
 string savedFlags;
 int savedDelay;
 string ReadFlags(){return String.Concat(options.Select(o=>o.Checked?"1":"0"));}
 void CommitOptions(){
  string flags=ReadFlags();
  foreach(var tv in devices)if(tv.source>=0&&(flags[tv.source]=='0'||(tv.source==0&&savedDelay!=(int)delay.Value)))tv.CancelAutomatic();
  savedFlags=flags;savedDelay=(int)delay.Value;
 }
 void TestWake(){active.TestWake();}
 void Request(bool on,string why,int ms=0,bool manual=false){active.Request(on,why,ms,manual);}
 void Event(int index,bool on,int ms=0){
  if(paused)return;
  foreach(var tv in devices.ToArray()){
   if(!tv.enabled||tv.testing)continue;
   if(savedFlags[index]=='1')tv.Request(on,options[index].Text,ms,false,index);
   else if(tv.automaticTarget==!on)tv.Cancel();
  }
 }
 static bool SameAddress(string left,string right){return String.Equals(left,right,StringComparison.OrdinalIgnoreCase);}
 Device ByAddress(string address){return devices.FirstOrDefault(d=>String.Equals(d.host,address,StringComparison.OrdinalIgnoreCase));}
 void Choose(Device tv){
  if(tv==null||updating)return;
  active=tv;
  if(ip.Text!=active.Address)ip.Text=active.Address;
  UpdateTarget();RefreshStatus();
 }
 void SelectDevice(Device tv){
  if(tv==null||Busy())return;
  if(tv==active){Choose(tv);return;}
  Choose(tv);
  try{
   if(!File.Exists(file)||damagedSettings)return;
   var rows=File.ReadAllLines(file);
   if(rows.Length<5||!ValidDevices(rows))return;
   rows[0]=tv.host;rows[1]=tv.pin;
   if(ValidDevices(rows))WriteRows(file,rows);
  }catch(Exception e){Report(L.T(162)+" "+e.Message);}
 }
 void RefreshList(){
  if(picker==null||updating)return;
  updating=true;
  try{
   var rows=devices.Select(d=>DisplayName(d.host)+"  ·  "+d.AddressLabel+(d.enabled?"":L.T(0))).ToArray();
   if(!rows.SequenceEqual(picker.Items.Cast<string>())){
    picker.Items.Clear();picker.Items.AddRange(rows);
   }
   picker.SelectedIndex=devices.IndexOf(active);
   hdmiButton.Enabled=!Busy()&&devices.Contains(active);
   hdmiButton.Text=active.hdmi>0?"PC · HDMI "+active.hdmi:"HDMI …";
   linked.Enabled=!Busy()&&devices.Contains(active);
   linked.Checked=devices.Contains(active)&&active.enabled;
   syncState.Text=paused?L.T(23):L.T(101)+devices.Count(d=>d.enabled)+" / "+devices.Count+L.T(6);
  }finally{updating=false;}
 }
 void Forget(){
  if(Busy()||!devices.Contains(active))return;
  if(MessageBox.Show(this,DisplayName(host)+" ("+active.AddressLabel+L.T(8),L.T(132),MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  // Bind legacy aliases to the current certificate before removing a device.
  if(names.ContainsKey(active.host)&&!SaveNames())return;
  var removed=active;int index=devices.IndexOf(removed);
  devices.RemoveAt(index);active=devices.FirstOrDefault()??new Device(this);
  if(!Save()){devices.Insert(index,removed);Choose(removed);return;}
  removed.Close();ClearRemovedName(removed.host);Choose(active);
 }
 void ClearRemovedName(string address){
  names.Remove(address);pendingNames.Remove(address);
  for(int i=nearby.Items.Count-1;i>=0;i--){
   var item=nearby.Items[i] as Television;
   if(item!=null&&String.Equals(item.Address,address,StringComparison.OrdinalIgnoreCase))nearby.Items.RemoveAt(i);
  }
  SaveNames();
 }
 static void WriteRows(string path,IEnumerable<string> rows,bool preserve=false){
  string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllLines(temp,rows);
   if(File.Exists(path))File.Replace(temp,path,preserve?path+".damaged-"+Guid.NewGuid().ToString("N"):path+".bak");
   else File.Move(temp,path);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 bool Save(bool apply=false){
  try{
  string flags=apply?ReadFlags():savedFlags;
  int seconds=apply?(int)delay.Value:savedDelay;
  var rows=new List<string>{host,pin,seconds+"\t"+devices.Count,flags};
  foreach(var d in devices)rows.Add(d.host+"\t"+d.pin+"\t"+(d.enabled?"1":"0")+(d.hdmi==0?"":"\t"+d.hdmi));
  WriteRows(file,rows,damagedSettings);if(apply)CommitOptions();damagedSettings=false;RefreshCaption();return true;
  }catch(Exception e){Report(L.T(162)+" "+e.Message);return false;}
 }
 static bool ValidPin(string value){
  try{
   var bytes=Convert.FromBase64String(value);
   return bytes.Length>0&&X509Certificate2.GetCertContentType(bytes)==X509ContentType.Cert;
  }catch(FormatException){return false;}catch(CryptographicException){return false;}
 }
 bool damagedSettings;
 static bool ValidRecord(string line){
  var parts=line.Split('\t');
  return (parts.Length==3||parts.Length==4&&parts[3].Length==1&&parts[3][0]>='1'&&parts[3][0]<='9')&&parts[0]!=""&&ValidPin(parts[1])&&(parts[2]=="0"||parts[2]=="1");
 }
 static bool ValidDevices(string[] rows){
  var metadata=rows[2].Split('\t');
  if(metadata.Length>2||metadata.Length==2&&metadata[1]!=(rows.Length-4).ToString())return false;
  if(rows.Length==4)return (rows[0]==""&&rows[1]=="")||(rows[0]!=""&&ValidPin(rows[1]));
  var hosts=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  var pins=new HashSet<string>();
  bool selected=false;
  foreach(var line in rows.Skip(4)){
   if(!ValidRecord(line))return false;
   var data=line.Split('\t');
   if(!hosts.Add(data[0])||!pins.Add(data[1]))return false;
   if(String.Equals(data[0],rows[0],StringComparison.OrdinalIgnoreCase)&&data[1]==rows[1])selected=true;
  }
  return selected;
 }
 void RestoreDevices(){
  string[] partialRows=null;
  foreach(string path in new[]{file,file+".bak"}){
   try{
    if(!File.Exists(path))continue;
    var rows=File.ReadAllLines(path);
    if(rows.Length>=4&&rows[3].Length==7&&rows[3].All(c=>c=='0'||c=='1')){
     // A pre-count four-line file can also be a truncated multi-TV file.
     bool legacy=rows.Length==4&&!rows[2].Contains("\t")&&rows[1]!=""&&path==file;
     if(legacy&&File.Exists(file+".bak")){
      partialRows=rows;
      var prior=File.ReadAllLines(file+".bak");
      if(prior.Length>4&&prior[3].Length==7&&prior[3].All(c=>c=='0'||c=='1')&&ValidDevices(prior)&&prior.Skip(4).Any(r=>r.Split('\t')[1]==rows[1])){
       damagedSettings=true;LoadDevices(prior);return;
      }
     }
     if(ValidDevices(rows)){
      int seconds;
      if(!int.TryParse(rows[2].Split('\t')[0],out seconds)||seconds<0||seconds>120)damagedSettings=true;
      LoadDevices(rows);
      if(path!=file){damagedSettings=true;Log("Recovered settings from backup");}
      return;
     }
     if(partialRows==null)partialRows=rows;
    }
    damagedSettings=true;Log("Invalid settings: "+path);
   }catch(IOException e){damagedSettings=true;Log(e.Message);}catch(UnauthorizedAccessException e){damagedSettings=true;Log(e.Message);}
  }
  if(partialRows!=null)LoadDevices(partialRows);
 }
 void LoadDevices(string[] a){
  if(a.Length<4||a[3].Length!=7)return;
  foreach(var line in a.Skip(4)){
   var data=line.Split('\t');
   if(ValidRecord(line)&&ByAddress(data[0])==null&&!devices.Any(d=>d.pin==data[1]))
    devices.Add(new Device(this){host=data[0],pin=data[1],enabled=data[2]=="1",hdmi=data.Length==4?int.Parse(data[3]):0});
  }
  if(devices.Count==0&&a[0]!=""&&ValidPin(a[1]))
   devices.Add(new Device(this){host=a[0],pin=a[1],enabled=a.Length==4&&!a[2].Contains("\t")});
  active=ByAddress(a[0])??devices.FirstOrDefault()??active;
  ip.Text=active.Address;int seconds;
  if(int.TryParse(a[2].Split('\t')[0],out seconds))delay.Value=Math.Max(delay.Minimum,Math.Min(delay.Maximum,seconds));
  for(int i=0;i<7;i++)options[i].Checked=a[3][i]=='1';
  CommitOptions();
 }
 async void Connect(bool pair){
  if(Busy())return;
  if(!pair){if(pin!="")active.Connect();return;}
  string address=ip.Text.Trim();
  if(address==""||UnknownAddress(address)||address.Any(char.IsControl))return;
  pairing=true;UpdateTarget();
  try{
   using(var link=new Link()){
    await PairKeyboard(link,address);
    if(IsDisposed)return;
    string key=Convert.ToBase64String(link.peer);
    var tv=devices.FirstOrDefault(d=>d.pin==key);
    if(ByAddress(address)!=null&&ByAddress(address)!=tv)throw new IOException(L.T(138));
    var previous=active;
    bool added=tv==null;
    if(added){tv=new Device(this){pin=key};devices.Add(tv);}
    string old=tv.host;
    if(old!=""&&!SameAddress(old,address)&&!SaveNames())return;
    tv.host=address;active=tv;
    if(!Save()){
     tv.host=old;if(added)devices.Remove(tv);Choose(previous);return;
    }
    tv.Close();if(old!=""&&!SameAddress(old,address)){var entry=Entry(old);names.Remove(old);names[address]=entry;pendingNames.Remove(old);pendingNames.Remove(address);nearby.Items.Clear();SaveNames();}
    Choose(tv);Page(1);FindRegisteredName();Log(L.T(77)+" "+address);tv.Connect();
   }
  }catch(Exception ex){if(!IsDisposed)Report(ex.GetBaseException().Message);}
  finally{pairing=false;if(!IsDisposed)UpdateTarget();}
 }
 static bool UnknownAddress(string address){return address.StartsWith("?",StringComparison.Ordinal);}
 static string Unresolved(){return "?"+Guid.NewGuid().ToString("N");}
 async Task<bool> MoveDevice(Device tv,string next){
  var moves=new Dictionary<Device,string>{{tv,next}};
  var versions=devices.ToDictionary(d=>d,d=>d.generation);
  var addresses=devices.ToDictionary(d=>d,d=>d.host);
  for(var other=ByAddress(next);other!=null&&other!=tv;other=ByAddress(next)){
   if(moves.ContainsKey(other))return false;
   var key=Convert.FromBase64String(other.pin);
   string from=other.host,first=tv.host;
   next=await Task.Run(()=>!UnknownAddress(first)&&Matches(first,key)?first:Locate(from,key,()=>tv.generation!=versions[tv]));
   if(devices.Count!=versions.Count||devices.Any(d=>!versions.ContainsKey(d)||d.generation!=versions[d]||d.host!=addresses[d]))return false;
   if(next==null)next=Unresolved();
   moves.Add(other,next);
  }
  if(!ApplyMoves(moves))return false;
  foreach(var d in moves.Keys)if(d!=tv)d.Connect();
  return true;
 }
 bool ApplyMoves(Dictionary<Device,string> moves){
  if(moves.Values.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=moves.Count||!SaveNames())return false;
  var old=moves.Keys.ToDictionary(d=>d,d=>d.host);
  var entries=moves.Keys.ToDictionary(d=>d,d=>Entry(d.host));
  bool follow=old.ContainsKey(active)&&SameAddress(ip.Text.Trim(),active.Address);
  foreach(var p in moves)p.Key.host=p.Value;
  if(!Save()){foreach(var p in old)p.Key.host=p.Value;return false;}
  foreach(string address in old.Values){names.Remove(address);pendingNames.Remove(address);}
  foreach(string address in moves.Values)pendingNames.Remove(address);
  foreach(var p in moves){names[p.Value]=entries[p.Key];Log(UnknownAddress(p.Value)?"IP: "+L.T(145):L.T(134)+" "+p.Value);}
  // Replacing a selected ComboBox row can change the target while typing.
  // Drop results from the previous address map instead.
  nearby.Items.Clear();
  if(follow)ip.Text=active.Address;
  SaveNames();UpdateTarget();return true;
 }
 sealed class SimulatedLink:Link {
  public int hits;
  public bool fail;
  public int latency;
  public override void Key(){if(latency>0)System.Threading.Thread.Sleep(latency);if(fail)throw new IOException("test");System.Threading.Interlocked.Increment(ref hits);}
 }
 static void Pump(Func<bool> done=null){
  var sw=System.Diagnostics.Stopwatch.StartNew();
  while(sw.ElapsedMilliseconds<600 || (done!=null&&!done()&&sw.ElapsedMilliseconds<5000)){Application.DoEvents();System.Threading.Thread.Sleep(5);}
 }
 static string TestCertificate(){
  using(var key=new RSACng(2048)){
   var req=new CertificateRequest("CN=WakeRipple Test",key,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
   using(var identity=req.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1),DateTimeOffset.Now.AddDays(1)))
    return Convert.ToBase64String(identity.RawData);
  }
 }
 void TestDevices(){
  if(!SameAddress("TV.local","tv.local"))throw new Exception("hostname comparison");
#if !STORE_BUILD
  if(!StartupBlocked(new byte[]{3,0,0,0})||!StartupBlocked(new byte[]{7,0,0,0})||StartupBlocked(null)||StartupBlocked(new byte[]{2,0,0,0}))throw new Exception("startup approval");
#endif
  if(!Enumerable.Range(0,5).Select(Device.DiscoveryDelay).SequenceEqual(new[]{10000,20000,40000,60000,60000}))throw new Exception("discovery delay");
  string certA=Convert.ToBase64String(cert.RawData),certB=TestCertificate(),certC=TestCertificate();
  if(ValidPin(certA.Substring(0,certA.Length-4)))throw new Exception("truncated certificate");
  file=Path.Combine(dir,Guid.NewGuid().ToString());
  try{
   LoadDevices(new[]{"192.0.2.1",certA,"0","1110100"});
   var a=active;var b=new Device(this){host="192.0.2.2",pin=certB};
   devices.Add(b);
   using(var first=new SimulatedLink())using(var second=new SimulatedLink()){
    a.current=first;b.current=second;a.power=b.power=true;
    a.hdmi=1;a.exitPort=2;exiting=true;
    try{
     a.Request(false,"other HDMI");
     a.exitPort=0;a.Request(false,"unknown HDMI");
     a.power=false;a.Request(true,"manual standby");
     if(first.hits!=0||a.want.HasValue||a.write!=null)throw new Exception("HDMI guard");
     using(var testLink=new SimulatedLink()){
      a.current=testLink;a.power=true;a.exitPort=1;a.Request(false,"PC HDMI");a.write.Wait();
      a.Status(false);a.Request(true,"auto wake");a.write.Wait();
      if(testLink.hits!=2)throw new Exception("HDMI wake");
      a.Status(true);a.ResetInput();a.current=first;a.write=null;
     }
    }finally{a.hdmi=a.exitPort=0;exiting=false;}
    options[0].Checked=false;delay.Value=42;Save();
    if(File.ReadAllLines(file)[3][0]!='1'||savedDelay!=0)throw new Exception("unsaved changes leaked");
    Event(0,false,100);Save(true);Pump();
    if(first.hits!=0||second.hits!=0)throw new Exception("disabled event fired");
    options[0].Checked=true;delay.Value=0;CommitOptions();
    Event(0,false,100);
    if(tray.ContextMenuStrip.Items[1]!=monitoringMenu||paused||monitoringMenu.Text!=L.T(172))throw new Exception("tray menu");
    monitoringMenu.PerformClick();
    if(!paused||monitoringMenu.Text!=L.T(173)||tray.Text!=L.T(34))throw new Exception("tray pause");
    Event(0,false);FinishPowerEvent(3);FinishPowerEvent(5);Pump();
    if(first.hits!=0||second.hits!=0||a.want.HasValue||b.want.HasValue)throw new Exception("paused automatic power");
    int languageChoice=language.SelectedIndex;
    for(int k=1;k<=L.codes.Length;k++){
     SetLanguage(k,false);
     if(monitoringMenu.Text!=L.T(173)||syncButton.Text!=L.T(104))throw new Exception("localized resume");
    }
    if(!Save())throw new Exception("save paused");
    using(var next=new Sync(true,true)){
     if(next.paused||next.monitoringMenu.Text!=L.T(172)||next.devices.Count!=2)throw new Exception("restart paused");
     next.tray.Dispose();
    }
    SetLanguage(languageChoice,false);
    monitoringMenu.PerformClick();
    if(paused||monitoringMenu.Text!=L.T(172)||tray.Text!=L.T(30))throw new Exception("tray resume");
    Event(0,false);Choose(b);Pump(()=>first.hits>=1&&second.hits>=1);
    if(first.hits!=1||second.hits!=1)throw new Exception("broadcast");
    a.Status(false);b.Status(false);
    Request(true,"manual",0,true);Pump(()=>second.hits>=2);
    if(first.hits!=1||second.hits!=2)throw new Exception("selection");
    b.Status(true);b.enabled=false;b.power=false;
    Event(1,true);Pump(()=>first.hits>=2);
    if(first.hits!=2||second.hits!=2)throw new Exception("excluded");
    a.Status(true);a.power=false;options[1].Checked=false;CommitOptions();
    Event(4,true);Event(1,true);Pump(()=>first.hits>=3);
    if(first.hits!=3)throw new Exception("resume cancelled");
    a.Status(true);Event(0,false,150);Event(1,true);Pump(()=>first.hits>=2);
    if(first.hits!=3)throw new Exception("stale off");
    a.TestWake();a.power=false;Pump();
    if(a.testing)throw new Exception("test stuck after status change");
    a.power=true;first.fail=true;a.TestWake();Pump(()=>!a.testing);
    if(a.testing)throw new Exception("test stuck after send failure");
    a.power=true;a.Request(false,"reconnect");a.current=second;Pump();
    if(a.want!=false)throw new Exception("lost pending request");
    for(int n=0;n<20;n++)a.Send();Pump(()=>second.hits>=3);
    if(second.hits!=3||a.want.HasValue)throw new Exception("reconnect hits="+second.hits+" want="+a.want+" power="+a.power);
    a.Close();b.Close();
    using(var slow=new SimulatedLink{latency=100})using(var slow2=new SimulatedLink{latency=120}){
     a.current=slow;b.current=slow2;b.enabled=true;a.power=b.power=true;
     options[3].Checked=true;CommitOptions();a.Request(false,"manual before suspend",0,true);FinishPowerEvent(3);
     if(slow.hits!=1||slow2.hits!=1)throw new Exception("incomplete suspend");
     a.automaticTarget=null;a.testing=true;Toggle();Toggle();
     if(!a.testing)throw new Exception("pause cancelled manual test");
     a.Request(false,"manual",0,true);
     if(a.testing)throw new Exception("manual off did not cancel test");
     a.Request(false,"duplicate");a.Status(true);Pump();
     a.TestWake();if(a.testing||slow.hits!=1)throw new Exception("double toggle");
     a.Request(true,"reverse");a.Status(false);Pump(()=>slow.hits==2);
     if(slow.hits!=2)throw new Exception("missed reverse");
     a.Request(false,"pending manual off",0,true);
     a.current.latest=2;FinishPowerEvent(3);
     if(slow.hits!=3)throw new Exception("shutdown after on");
     a.Status(false);b.Status(false);
     string keyA=a.pin,keyB=b.pin;a.pin=b.pin="";
     ResumePower(18);
     if(a.want.HasValue||b.want.HasValue)throw new Exception("unattended wake");
     ResumePower(7);
     if(a.power!=null||b.power!=null||a.current!=null||b.current!=null||a.want!=true||b.want!=true)throw new Exception("stale resume");
     a.Close();b.Close();a.pin=keyA;b.pin=keyB;b.enabled=false;
     options[1].Checked=true;CommitOptions();DisplayChanged(1);DisplayChanged(2);DisplayChanged(1);
     if(a.want.HasValue)throw new Exception("dim wake");
     a.pin="";DisplayChanged(0);DisplayChanged(2);DisplayChanged(1);
     if(a.want!=true)throw new Exception("display wake");
     a.Close();a.pin=keyA;
     ip.Text=a.host;ip.Text=a.host+"0";
     if(active!=b)throw new Exception("partial address changed selection");
     ip.Text=b.host;
    }
    using(var stale=new SimulatedLink()){
     a.current=stale;a.power=true;stale.latest=1;
     a.Request(true,"queued off",0,true);Pump(()=>stale.hits==1);
     if(stale.hits!=1)throw new Exception("stale UI status");
     a.Close();
     a.pin="";a.Request(true,"pending manual",0,true);a.OnResume();
     int before=a.TimeoutVersion;
     Event(4,true);Event(1,true);Toggle();Toggle();
     if(a.TimeoutVersion<=before)throw new Exception("deadline not extended");
     if(a.want!=true||a.automaticTarget.HasValue)throw new Exception("lost manual resume");
     a.Close();a.pin=certA;
    }
    var third=new Device(this){host="192.0.2.3",pin=certC};
    devices.Add(third);Entry(a.host).Original="A";Entry(b.host).Original="B";Entry(third.host).Original="C";
    Remember(new[]{new Television{Address=b.host,Name="A"},new Television{Address=third.host,Name="B"},new Television{Address=a.host,Name="C"}});
    nearby.Items.Add(new Television{Address=a.host,Name="A"});
    string ha=a.host,hb=b.host,hc=third.host;
    if(!ApplyMoves(new Dictionary<Device,string>{{a,hb},{b,hc},{third,ha}})||DisplayName(hb)!="A"||DisplayName(hc)!="B"||DisplayName(ha)!="C")throw new Exception("rotation");
    if(nearby.Items.Count!=0)throw new Exception("stale discovery after move");
    if(!ApplyMoves(new Dictionary<Device,string>{{a,ha},{b,hb},{third,hc}}))throw new Exception("restore rotation");
    devices.Remove(third);names.Remove(hc);pendingNames.Clear();
    if(!ApplyMoves(new Dictionary<Device,string>{{a,hb},{b,Unresolved()}})||b.Address!=""||!ValidDevices(File.ReadAllLines(file)))throw new Exception("offline move");
    if(!ApplyMoves(new Dictionary<Device,string>{{a,ha},{b,hb}}))throw new Exception("offline recovery");
    SelectDevice(a);if(File.ReadAllLines(file)[0]!=ha)throw new Exception("selection persistence");
    SelectDevice(b);
    a.hdmi=1;b.hdmi=4;Entry(b.host).Alias="寝室";SaveNames();Save();Save();devices.Clear();names.Clear();
    LoadDevices(File.ReadAllLines(file));LoadNames();
    if(devices.Count!=2||devices[0].hdmi!=1||active.hdmi!=4||active.enabled||active.host!=b.host||DisplayName(host)!="寝室"||devices[0].pin!=a.pin)throw new Exception("reload");
    devices.Clear();var truncated=File.ReadAllLines(file).Take(4).ToArray();
    LoadDevices(truncated);
    if(devices.Count!=1||active.enabled)throw new Exception("unsafe header recovery");
    devices.Clear();File.WriteAllLines(file,truncated);RestoreDevices();
    if(devices.Count!=2||active.enabled||!damagedSettings)throw new Exception("truncated settings");
    File.Copy(file+".bak",file,true);
    devices.Clear();var broken=File.ReadAllLines(file);broken[5]="bad\t!\t1";File.WriteAllLines(file,broken);RestoreDevices();
    if(devices.Count!=2||active.host!=b.host||!damagedSettings)throw new Exception("backup");
    foreach(string duplicate in new[]{a.host+"\t"+b.pin+"\t1",b.host+"\t"+a.pin+"\t1"}){
     devices.Clear();damagedSettings=false;broken[5]=duplicate;File.WriteAllLines(file,broken);RestoreDevices();
     if(devices.Count!=2||active.host!=b.host||!damagedSettings)throw new Exception("duplicate recovery");
    }
    devices.Clear();damagedSettings=false;
    using(File.Open(file,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
     RestoreDevices();
     if(devices.Count!=2||!damagedSettings||Save())throw new Exception("locked settings");
    }
    if(!File.ReadAllLines(file).SequenceEqual(broken)||Directory.GetFiles(dir,Path.GetFileName(file)+".*.tmp").Length!=0)throw new Exception("failed write cleanup");
    File.Copy(nameFile,nameFile+".bak",true);File.WriteAllText(nameFile,"broken");names.Clear();LoadNames();
    if(!damagedNames||DisplayName(active.host)!="寝室")throw new Exception("name backup");
    File.Copy(nameFile+".bak",nameFile,true);damagedNames=false;
    string prev=active.host;active.host=devices[0].host;devices[0].host=prev;
    names.Clear();LoadNames();
    if(DisplayName(active.host)!="寝室"||DisplayName(prev)=="寝室")throw new Exception("name swap");
    string removedHost=active.host;
    nearby.Items.Add(new Television{Address=removedHost,Name="old"});
    devices.Remove(active);active=devices[0];ClearRemovedName(removedHost);
    if(names.ContainsKey(removedHost)||nearby.Items.Cast<Television>().Any(x=>x.Address==removedHost))throw new Exception("stale alias");
    names.Clear();LoadNames();
    if(names.ContainsKey(removedHost))throw new Exception("alias restored");
    names.Clear();File.WriteAllText(nameFile,"");File.WriteAllText(nameFile+".bak",host+"\tTV\tLegacy");
    LoadNames();if(!damagedNames||DisplayName(host)!="Legacy")throw new Exception("legacy alias");
    File.Delete(nameFile);names.Clear();SaveNames();damagedNames=false;LoadNames();
    if(damagedNames||names.Count!=0)throw new Exception("empty names");
    devices.Clear();LoadDevices(new[]{"tv",certA,"999","1110100","bad\t!\t1"});
    if(delay.Value!=120||devices.Count!=1)throw new Exception("range");
    devices.Clear();LoadDevices(new[]{"tv",certA,"invalid","1110100"});
    if(devices.Count!=1)throw new Exception("damaged delay");
   }
  }finally{File.Delete(file);File.Delete(nameFile);File.Delete(file+".bak");File.Delete(nameFile+".bak");}
 }
 sealed class Device {
  readonly Sync app;
  public Device(Sync owner){app=owner;}
  public string host="",pin="";
  public string Address {get{return UnknownAddress(host)?"":host;}}
  public string AddressLabel {get{return UnknownAddress(host)?L.T(145):host;}}
  public bool enabled=true,testing;
  public int hdmi,exitPort;
  bool wakeAllowed,awaitingStandby;
  public void ResetInput(){CancelAutomatic();wakeAllowed=awaitingStandby=false;}
  public Task<int> CheckInput(bool reconnect){
   string address=Address;
   return Task.Run(()=>TvInput.Read(address,reconnect));
  }
  public Link current;
  public int revision;
  public volatile int generation;
  public bool? power,want;
  bool exiting {get{return app.exiting;}}
  void Report(string msg){
   if(app.IsDisposed)return;
   if(app.active==this)app.Report(AddressLabel+"  "+msg);else Log(AddressLabel+"  "+msg);
  }
  public void ConfirmOn(){power=true;transition=null;transitionId++;}
  public bool WaitingForOn {get{return transition==true&&current!=null;}}
  public Task write;
  bool? transition;
  int transitionId;
  public void OnResume(){
   if(testing||want.HasValue&&!automaticTarget.HasValue){generation++;power=null;transition=null;transitionId++;if(current!=null)current.Dispose();current=null;}
   else Close();
   Connect();
  }
  public void Close(){generation++;Cancel();power=null;transition=null;transitionId++;if(current!=null)current.Dispose();current=null;}
  public void Status(bool on){
   if(on)wakeAllowed=false;
   else if(awaitingStandby&&transition==false){wakeAllowed=true;awaitingStandby=false;}
   power=on;
   app.ConfirmName(host);
   if(transition==on){transition=null;transitionId++;}
   Report(on?L.T(117):L.T(118));Send();
  }
  async void ExpireTransition(int id){
   await Task.Delay(5000);
   if(id!=transitionId)return;
   transition=null;awaitingStandby=false;
   if(want.HasValue||!power.HasValue){power=null;Connect();}
  }
  public static int DiscoveryDelay(int attempt){return Math.Min(60,10<<Math.Min(3,attempt))*1000;}
  public async void Connect(){
   if(pin==""||app.IsDisposed)return;
   int id=++generation;power=null;if(current!=null)current.Dispose();current=null;
   for(int i=0;id==generation;i++){
    if(UnknownAddress(host)){
     try{
      var known=Convert.FromBase64String(pin);
      var connected=new HashSet<string>(app.devices.Where(d=>d.power.HasValue).Select(d=>d.host),StringComparer.OrdinalIgnoreCase);
      string found=await Task.Run(()=>app.Locate("",known,()=>generation!=id,connected));
      if(generation!=id)return;
      if(found!=null&&await app.MoveDevice(this,found))continue;
     }catch(Exception error){Log(error.GetBaseException().Message);}
     await Task.Delay(DiscoveryDelay(i));continue;
    }
    bool receivedStatus=false;
    var link=current=new Link();
    try{
     Report(L.T(119));
     var raw=Convert.FromBase64String(pin);
     await Task.Run(()=>{link.Open(host,app.cert,raw);link.Remote(on=>{receivedStatus=true;link.latest=on?2:1;app.BeginInvoke(new Action(()=>{
      if(current!=link||generation!=id||app.IsDisposed)return;
      Status(on);
     }));});});
    }catch(Exception ex){
     if(id!=generation)return;power=null;
     Report(ex.GetBaseException().Message+L.T(5));
    }finally{if(current==link){current=null;power=null;}link.Dispose();}
    if(receivedStatus)i=0;
    if((i%3==1||want.HasValue)&&id==generation){
     try{
      var known=Convert.FromBase64String(pin);
      string old=host;
      var connected=new HashSet<string>(app.devices.Where(d=>d.power.HasValue).Select(d=>d.host),StringComparer.OrdinalIgnoreCase);
      string next=await Task.Run(()=>app.Locate(old,known,()=>generation!=id,connected));
      if(id!=generation)return;
      if(next!=null&&await app.MoveDevice(this,next))continue;
     }catch(Exception err){Log(L.T(100)+" "+err.GetBaseException().Message);}
    }
    await Task.Delay(Math.Min(60,2<<Math.Min(i,5))*1000);
   }
  }

 public bool? automaticTarget;
 public int source=-1;
 public void CancelAutomatic(){if(automaticTarget.HasValue)Cancel();}
 public void Cancel(){source=-1;revision++;want=null;automaticTarget=null;testing=false;}
 public void TestWake(){
 if(testing){Cancel();Report(L.T(142));return;}
 if(power!=true||transition.HasValue){Report(L.T(43));return;}
 Request(false,L.T(16),0,true);
 testing=true;
 }
 async void WakeLater(int id){
 Log(L.T(128));
 await Task.Delay(30000);
 if(id!=revision||!testing)return;
 testing=false;
 Connect();
 Request(true,L.T(17),0,true);
 }
 public async void Request(bool on,string why,int ms=0,bool manual=false,int origin=-1){
 if(!manual&&app.paused)return;
 // Keep manual ownership. A matching event renews the timeout without delaying a pending write.
 if(!manual&&want==on&&!automaticTarget.HasValue){
  if(!exiting){ArmTimeout(revision);return;}
  manual=true;ms=0;
 }
 if(exiting&&current!=null){
  int latest=current.latest;
  if(latest!=0)power=latest==2;
  if(WaitingForOn||write!=null&&!write.IsCompleted){Cancel();return;}
 }
 if(transition==on&&!want.HasValue&&(!automaticTarget.HasValue||automaticTarget==on)){
  testing=false;
  return;
 }
 Cancel();int id=revision;Log(why);
 if(!manual){automaticTarget=on;source=origin;}
 if(ms>0)await Task.Delay(ms);
 if(id!=revision)return;
 want=on;
 if(pin!=""){
 if(transition==on){want=null;return;}
 if(!transition.HasValue||exiting){
  if(power.HasValue)Send();
  else if(!exiting&&current==null)Connect();
 }
 }
 if(id==revision&&want.HasValue)ArmTimeout(id);
 }
 int timeoutVersion;
 public int TimeoutVersion {get{return timeoutVersion;}}
 async void ArmTimeout(int id){
 int version=++timeoutVersion;
 await Task.Delay(30000);
 if(id==revision&&version==timeoutVersion&&want.HasValue){Cancel();Report(L.T(85));}}
 readonly object sendGate=new object();
 public async void Send(){
 if(!want.HasValue||transition.HasValue&&!exiting)return;
 if(!power.HasValue){
 if(want==true&&pin!="")Connect();
 return;}
 bool target=want.Value;
 var link=current;int rid=revision;
 if(!exiting)await Task.Delay(350);
 if(rid!=revision||current!=link||!power.HasValue||want!=target)return;
 if(hdmi>0&&automaticTarget.HasValue&&!target){
  if(power==false&&link.latest!=2){Cancel();Report(L.T(55));return;}
  int port=exiting?exitPort:await CheckInput(true);
  if(rid!=revision||current!=link||want!=target)return;
  if(port!=hdmi){Cancel();Report(L.T(171));return;}
 }
 // A replacement connection can satisfy the same request. Only one callback may claim it.
 lock(sendGate){
  if(rid!=revision||current!=link||!power.HasValue||want!=target)return;
  int latest=link.latest;
  if(latest!=0)power=latest==2;
  if(power==target){Cancel();Report(target?L.T(54):L.T(55));return;}
  if(hdmi>0&&automaticTarget.HasValue&&target&&!wakeAllowed){Cancel();Log(host+" auto wake skipped");return;}
  wakeAllowed=false;
  awaitingStandby=hdmi>0&&automaticTarget.HasValue&&!target;
  want=null;
 }
 try{
  Log(host+" POWER down/up flags="+link.Features);power=null;
  link.latest=0;transition=target;ExpireTransition(++transitionId);
  write=Task.Run(()=>link.Key());
  await write;
  if(rid!=revision)return;
  if(testing&&!target)WakeLater(rid);
  if(power!=target){Report(target?L.T(45):L.T(46));CheckReply(rid,target);}
 }catch(Exception ex){
  if(link==current){awaitingStandby=false;transition=null;transitionId++;}
  if(rid==revision){Cancel();Report(ex.Message);}
  if(link==current)link.Dispose();
 }
 }
 async void CheckReply(int id,bool target){
 await Task.Delay(5000);
 if(id!=revision)return;
 if(!power.HasValue)await Task.Delay(4000);
 if(id==revision&&power!=target)Report(L.T(131));}
}}
