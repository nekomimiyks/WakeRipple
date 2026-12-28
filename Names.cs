using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Sync {
 sealed class NameEntry {
  public string Original="",Alias="";
  public string Display {get{return Alias!=""?Alias:Original;}}
 }
 readonly Dictionary<string,NameEntry> names=new Dictionary<string,NameEntry>(StringComparer.OrdinalIgnoreCase);
 string nameFile {get{return file+".names";}}
 Label homeAddress,selectedName;
 Button rename;
 static string Clean(string value){return new string(value.Where(c=>!char.IsControl(c)).ToArray()).Trim();}
 NameEntry Entry(string address){
  NameEntry entry;
  if(!names.TryGetValue(address,out entry))names[address]=entry=new NameEntry();
  return entry;
 }
 string DisplayName(string address){
  NameEntry e;
  return names.TryGetValue(address,out e)&&e.Display!=""?e.Display:L.T(44);
 }
 void LoadNames(){
  try{
   if(!File.Exists(nameFile))return;
   foreach(var line in File.ReadAllLines(nameFile)){
    var parts=line.Split('\t');
    if(parts.Length==3&&parts[0]!="")names[parts[0]]=new NameEntry{Original=parts[1],Alias=parts[2]};
   }
  }catch(IOException e){Log(e.Message);}catch(UnauthorizedAccessException e){Log(e.Message);}
 }
 bool SaveNames(){
  try{
   File.WriteAllLines(nameFile,names.Select(x=>Clean(x.Key)+"\t"+x.Value.Original+"\t"+x.Value.Alias));
   return true;
  }catch(Exception e){Report(L.T(71)+e.Message);return false;}
 }
 void Remember(Television[] items){
  bool dirty=false;
  foreach(var tv in items){
   var e=Entry(tv.Address);
   string original=Clean(tv.Name);
   if(original!=""&&e.Original!=original){
    if(e.Original!=""&&ByAddress(tv.Address)==null)e.Alias="";
    e.Original=original;dirty=true;
   }
   tv.Name=DisplayName(tv.Address);
  }
  if(dirty)SaveNames();
  RefreshNames();
 }
 void RefreshNames(){
  string address=ip.Text.Trim();
  selectedName.Text=address==""?L.T(63):DisplayName(address);
  rename.Enabled=!Busy()&&address!="";
  RefreshStatus();
 }
 async void FindRegisteredName(){
  var address=host;
  try{
   var found=await System.Threading.Tasks.Task.Run(()=>Discovery.Find());
   if(IsDisposed||finding)return;
   Remember(found);
   if(nearby.Items.Count==0&&ip.Text.Trim()==address){
    nearby.Items.AddRange(found);
    nearby.SelectedIndex=Array.FindIndex(found,t=>t.Address==address);
   }
  }catch(Exception e){Log(L.T(68)+e.GetBaseException().Message);}
 }
 void EditName(){
  string address=ip.Text.Trim();
  if(address==""||Busy())return;
  var entry=Entry(address);
  using(var dialog=new Form{Text=L.T(69),Icon=tray.Icon,Font=Font,BackColor=System.Drawing.Color.White,
   ClientSize=new System.Drawing.Size(476,242),StartPosition=FormStartPosition.CenterParent,
   FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
   Title(dialog,L.T(66)+address,22,12,436,40,13,true).UseMnemonic=false;
   var box=Put(dialog,new TextBox{Text=entry.Display,MaxLength=64},22,62,430,34);
   Title(dialog,L.T(95)+(entry.Original==""?L.T(145):entry.Original),22,101,430,32,10).UseMnemonic=false;
   Title(dialog,L.T(38),22,132,430,32,10);
   Btn(dialog,L.T(96),22,181,148,42,()=>box.Text=entry.Original).Enabled=entry.Original!="";
   dialog.CancelButton=Btn(dialog,L.T(37),184,181,128,42,()=>dialog.DialogResult=DialogResult.Cancel);
   dialog.AcceptButton=Btn(dialog,L.T(143),322,181,130,42,()=>{
    if(Clean(box.Text)==""&&entry.Original==""){box.Focus();return;}
    dialog.DialogResult=DialogResult.OK;},true);
   if(dialog.ShowDialog(this)!=DialogResult.OK)return;
   string value=Clean(box.Text),old=entry.Alias;
   entry.Alias=value==entry.Original?"":value;
   if(!SaveNames()){entry.Alias=old;return;}
   for(int i=0;i<nearby.Items.Count;i++){
    var tv=(Television)nearby.Items[i];
    if(tv.Address!=address)continue;
    tv.Name=DisplayName(address);nearby.Items[i]=tv;
   }
   RefreshNames();Report(L.T(70));
  }
 }
}
