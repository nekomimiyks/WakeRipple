using System;
using System.IO;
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
 void TestWake(){active.TestWake();}
 void Request(bool on,string why,int ms=0,bool manual=false){active.Request(on,why,ms,manual);}
 void Event(int index,bool on,int ms=0){
  if(paused)return;
  foreach(var tv in devices.ToArray()){
   if(!tv.enabled||tv.testing&&index<3)continue;
   tv.Cancel();
   if(options[index].Checked)tv.Request(on,options[index].Text,ms);
  }
 }
 Device ByAddress(string address){return devices.FirstOrDefault(d=>String.Equals(d.host,address,StringComparison.OrdinalIgnoreCase));}
 void Choose(Device tv){
  if(tv==null||updating)return;
  active=tv;
  if(ip.Text!=host)ip.Text=host;
  UpdateTarget();RefreshStatus();
 }
 void RefreshList(){
  if(picker==null||updating)return;
  updating=true;
  try{
   var rows=devices.Select(d=>DisplayName(d.host)+"  ·  "+d.host+(d.enabled?"":L.T(0))).ToArray();
   if(!rows.SequenceEqual(picker.Items.Cast<string>())){
    picker.Items.Clear();picker.Items.AddRange(rows);
   }
   picker.SelectedIndex=devices.IndexOf(active);
   linked.Enabled=devices.Contains(active);
   linked.Checked=linked.Enabled&&active.enabled;
   syncState.Text=paused?L.T(23):L.T(101)+devices.Count(d=>d.enabled)+" / "+devices.Count+L.T(6);
  }finally{updating=false;}
 }
 void Forget(){
  if(Busy()||!devices.Contains(active))return;
  if(MessageBox.Show(this,DisplayName(host)+" ("+host+L.T(8),L.T(132),MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  active.Close();devices.Remove(active);Choose(devices.FirstOrDefault()??new Device(this));Save();
 }
 void Save(){
  var rows=new List<string>{host,pin,delay.Value.ToString(),String.Concat(options.Select(o=>o.Checked?"1":"0"))};
  foreach(var d in devices)rows.Add(d.host+"\t"+d.pin+"\t"+(d.enabled?"1":"0"));
  File.WriteAllLines(file,rows);
 }
 void LoadDevices(string[] a){
  if(a.Length<4||a[3].Length!=7)return;
  foreach(var line in a.Skip(4)){
   var data=line.Split('\t');
   if(data.Length==3&&data[0]!=""&&data[1]!=""&&ByAddress(data[0])==null)
    devices.Add(new Device(this){host=data[0],pin=data[1],enabled=data[2]=="1"});
  }
  if(devices.Count==0&&a[0]!=""&&a[1]!="")devices.Add(new Device(this){host=a[0],pin=a[1]});
  active=ByAddress(a[0])??devices.FirstOrDefault()??active;
  ip.Text=host;delay.Value=decimal.Parse(a[2]);
  for(int i=0;i<7;i++)options[i].Checked=a[3][i]=='1';
 }
 async void Connect(bool pair){
  if(Busy())return;
  if(!pair){if(pin!="")active.Connect();return;}
  string address=ip.Text.Trim();
  if(address==""||address.Any(char.IsControl))return;
  pairing=true;UpdateTarget();
  try{
   using(var link=new Link()){
    await PairKeyboard(link,address);
    if(IsDisposed)return;
    string key=Convert.ToBase64String(link.peer);
    var tv=devices.FirstOrDefault(d=>d.pin==key)??ByAddress(address);
    if(tv==null){tv=new Device(this);devices.Add(tv);}
    if(ByAddress(address)!=null&&ByAddress(address)!=tv)throw new IOException(L.T(138));
    tv.Close();if(tv.host!=""&&tv.host!=address){names[address]=Entry(tv.host);names.Remove(tv.host);SaveNames();}tv.host=address;tv.pin=key;
    Choose(tv);Save();Page(1);FindRegisteredName();Log(L.T(77)+address);tv.Connect();
   }
  }catch(Exception ex){if(!IsDisposed)Report(ex.GetBaseException().Message);}
  finally{pairing=false;if(!IsDisposed)UpdateTarget();}
 }
 sealed class SimulatedLink:Link {
  public int hits;
  public override void Key(){System.Threading.Interlocked.Increment(ref hits);}
 }
 static void Pump(){
  var sw=System.Diagnostics.Stopwatch.StartNew();
  while(sw.ElapsedMilliseconds<600){Application.DoEvents();System.Threading.Thread.Sleep(5);}
 }
 void TestDevices(){
  file=Path.Combine(dir,Guid.NewGuid().ToString());
  try{
   LoadDevices(new[]{"192.0.2.1","YQ==","0","1110100"});
   var a=active;var b=new Device(this){host="192.0.2.2",pin="Yg=="};
   devices.Add(b);
   using(var first=new SimulatedLink())using(var second=new SimulatedLink()){
    a.current=first;b.current=second;a.power=b.power=true;
    Event(0,false);Choose(b);Pump();
    if(first.hits!=1||second.hits!=1)throw new Exception("broadcast");
    a.power=b.power=false;
    Request(true,"manual",0,true);Pump();
    if(first.hits!=1||second.hits!=2)throw new Exception("selection");
    b.enabled=false;b.power=false;
    Event(1,true);Pump();
    if(first.hits!=2||second.hits!=2)throw new Exception("excluded");
    a.Close();b.Close();
    Entry(b.host).Alias="寝室";SaveNames();Save();Save();devices.Clear();names.Clear();
    LoadNames();LoadDevices(File.ReadAllLines(file));
    if(devices.Count!=2||active.enabled||active.host!=b.host||DisplayName(host)!="寝室"||devices[0].pin!=a.pin)throw new Exception("reload");
   }
  }finally{File.Delete(file);File.Delete(nameFile);}
 }
 sealed class Device {
  readonly Sync app;
  public Device(Sync owner){app=owner;}
  public string host="",pin="";
  public bool enabled=true,testing;
  public Link current;
  public int revision,generation;
  public bool? power,want;
  bool exiting {get{return app.exiting;}}
  void Report(string msg){
   if(app.IsDisposed)return;
   if(app.active==this)app.Report(host+"  "+msg);else Log(host+"  "+msg);
  }
  public void Close(){generation++;Cancel();power=null;if(current!=null)current.Dispose();}
  public async void Connect(){
   if(pin==""||app.IsDisposed)return;
   int id=++generation;power=null;if(current!=null)current.Dispose();
   for(int i=0;id==generation;i++){
    var link=current=new Link();
    try{
     Report(L.T(119));
     var raw=Convert.FromBase64String(pin);
     await Task.Run(()=>{link.Open(host,app.cert,raw);link.Remote(on=>app.BeginInvoke(new Action(()=>{
      if(current!=link||generation!=id)return;
      power=on;Report(on?L.T(117):L.T(118));Send();
     })));});
    }catch(Exception ex){
     if(id!=generation)return;power=null;
     Report(ex.GetBaseException().Message+L.T(5));
    }finally{link.Dispose();}
    if(i%6==1&&id==generation){
     try{
      var known=Convert.FromBase64String(pin);
      string next=await Task.Run(()=>app.Locate(host,known));
      if(id!=generation)return;
      if(next!=null&&app.ByAddress(next)==null){
       string old=host;var moved=app.Entry(old);app.names.Remove(old);app.names[next]=moved;
       host=next;if(app.active==this&&app.ip.Text.Trim()==old)app.ip.Text=next;
       app.Save();app.SaveNames();app.RefreshNames();Log(L.T(134)+next);continue;
      }
     }catch(Exception err){Log(L.T(100)+err.GetBaseException().Message);}
    }
    await Task.Delay(Math.Min(60,2<<Math.Min(i,5))*1000);
   }
  }

 public void Cancel(){revision++;want=null;testing=false;}
 public void TestWake(){
 if(testing){Cancel();Report(L.T(142));return;}
 if(power!=true){Report(L.T(43));return;}
 Request(false,L.T(16),0,true);
 testing=true;
 }
 async void WakeLater(int id){
 Log(L.T(128));
 await Task.Delay(30000);
 if(id!=revision||!testing)return;
 testing=false;
 power=null;
 Request(true,L.T(17),0,true);
 }
 public async void Request(bool on,string why,int ms=0,bool manual=false){
 if(!manual&&app.paused)return;
 Cancel();int id=revision;Log(why);
 if(ms>0)await Task.Delay(ms);
 if(id!=revision)return;
 want=on;
 if(pin!=""){
 if(!power.HasValue)Connect();
 else Send();
 }
 await Task.Delay(30000);
 if(id==revision&&want.HasValue){Cancel();Report(L.T(85));}}
 async void Send(){
 if(!want.HasValue)return;
 if(!power.HasValue){
 if(want==true&&pin!="")Connect();
 return;}
 bool target=want.Value;
 if(power==target){want=null;Report(target?L.T(54):L.T(55));return;}
 want=null;
 var link=current;int rid=revision;if(!exiting)await Task.Delay(350);if(rid!=revision||current!=link||!power.HasValue||power==target)return;try{Log(host+" POWER down/up flags="+link.Features);power=null;await Task.Run(()=>link.Key());if(rid!=revision||link!=current)return;if(testing&&!target)WakeLater(rid);Report(target?L.T(45):L.T(46));CheckReply(revision,target);}
 catch(Exception ex){if(link==current&&rid==revision){Report(ex.Message);link.Dispose();}}}
 async void CheckReply(int id,bool target){
 await Task.Delay(5000);
 if(id!=revision)return;
 if(!power.HasValue){Connect();await Task.Delay(4000);}
 if(id==revision&&power!=target)Report(L.T(131));}
}}
