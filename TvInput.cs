using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class TvInput {
 const string Prefix="com.tcl.tvinput/.passthroughinput.TvPassThroughService/HW";
 const string Query="getprop sys.tcl.inputid; dumpsys tv_input | grep -E 'inputId:|hdmi_port=|mainSessionToken:'; dumpsys window | grep mCurrentFocus; getprop sys.tcl.inputid";
 static string Adb(){
  var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
  return new[]{@"Microsoft\WinGet\Packages\Google.PlatformTools_Microsoft.Winget.Source_8wekyb3d8bbwe\platform-tools\adb.exe",
     @"Microsoft\WinGet\Links\adb.exe",@"Android\Sdk\platform-tools\adb.exe"}.Select(s=>Path.Combine(local,s)).FirstOrDefault(File.Exists);
 }
 static string Run(string exe,string args,int timeout){
  var start=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Path.GetDirectoryName(exe)};
  using(var p=Process.Start(start)){
   var output=p.StandardOutput.ReadToEndAsync();var error=p.StandardError.ReadToEndAsync();
   if(!p.WaitForExit(timeout)){p.Kill();return "";}
   if(p.ExitCode!=0||!Task.WaitAll(new Task[]{output,error},200))return "";
   return output.Result;
  }
 }
 public static int Read(string host,bool reconnect){
  try{
   IPAddress ip;
   if(!IPAddress.TryParse(host,out ip)||ip.AddressFamily!=System.Net.Sockets.AddressFamily.InterNetwork||ip.ToString()!=host)return 0;
   string exe=Adb();if(exe==null)return 0;
   string target=host+":5555";
   string cmd="-s "+target+" shell \""+Query+"\"";
   var data=Run(exe,cmd,reconnect?2200:650);
   if(data==""&&reconnect){
    Run(exe,"connect "+target,2500);
    data=Run(exe,cmd,2200);
   }
   return Parse(data);
  }catch(Exception){return 0;}
 }
 internal static int Parse(string output){
  string[] lines=output.Replace("\r","").TrimEnd('\n').Split('\n').Select(s=>s.Trim()).ToArray();
  string id=lines[0];
  if(!id.StartsWith(Prefix,StringComparison.Ordinal)||lines.Last()!=id||!Regex.IsMatch(id.Substring(Prefix.Length),@"^[0-9]+$"))return 0;
  if(lines.Count(x=>x.StartsWith("inputId:"))!=1||!lines.Contains("inputId: "+id)||
     !lines.Any(x=>x.StartsWith("mainSessionToken: android.os.Binder@"))||
     lines.Count(x=>x.StartsWith("mCurrentFocus="))!=1||
     !lines.Any(x=>x.StartsWith("mCurrentFocus=Window{")&&x.EndsWith(" com.tcl.tv/com.tcl.tv.TVActivity}")))return 0;
  var ports=lines.Select(x=>Regex.Match(x,@"^TvInputHardwareInfo \{id="+id.Substring(Prefix.Length)+@", type=9, .*hdmi_port=([1-9]),")).Where(m=>m.Success).ToArray();
  return ports.Length==1?int.Parse(ports[0].Groups[1].Value):0;
 }
 public static void Test(){
  var id=Prefix+"123";
  string s=id+"\ninputId: "+id+"\nmainSessionToken: android.os.Binder@abc\nTvInputHardwareInfo {id=123, type=9, audio_addr=2, hdmi_port=2, cable_connection_status=0}\nmCurrentFocus=Window{123 u0 com.tcl.tv/com.tcl.tv.TVActivity}\n"+id+"\n";
  if(Parse(s)!=2||Parse("")!=0||Parse(s.Replace("TVActivity","HomeActivity"))!=0||Parse(s.Replace("hdmi_port","none"))!=0||
     Parse(s.Replace("inputId: ","inputId: other"))!=0||Parse(s+"other\n")!=0||Parse(s.Replace("android.os.Binder@abc","null"))!=0)throw new Exception("HDMI detection");
 }
}

partial class Sync {
 Button hdmiButton;
 void EditHdmi(){
  var tv=active;
  if(!devices.Contains(tv)||Busy())return;
  using(var d=new Form{Text="HDMI · "+DisplayName(tv.host),Icon=tray.Icon,Font=Font,ClientSize=new System.Drawing.Size(498,300),BackColor=System.Drawing.Color.White,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
   Title(d,L.T(166),22,12,450,36,12,true);
   var list=Put(d,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},22,54,452,36);
   list.Items.Add(L.T(167));for(int i=1;i<=9;i++)list.Items.Add("HDMI "+i);
   list.SelectedIndex=tv.hdmi;
   Title(d,L.T(168),22,91,454,86,10);
   var label=Title(d,"",22,176,294,48,10,true);
   Button check=null;
   check=Btn(d,L.T(169),320,179,155,40,async ()=>{
    check.Enabled=false;label.Text="ADB …";
    string address=tv.Address;
    int port=await Task.Run(()=>TvInput.Read(address,true));
    if(d.IsDisposed)return;
    label.Text=port==0||address!=tv.Address?L.T(170):"HDMI "+port;check.Enabled=true;
   });
   d.CancelButton=Btn(d,L.T(37),172,242,144,40,()=>d.DialogResult=DialogResult.Cancel);
   d.AcceptButton=Btn(d,L.T(143),328,242,147,40,()=>d.DialogResult=DialogResult.OK,true);
   if(d.ShowDialog(this)!=DialogResult.OK||!devices.Contains(tv)||list.SelectedIndex==tv.hdmi)return;
   int old=tv.hdmi;tv.hdmi=list.SelectedIndex;
   if(!Save()){tv.hdmi=old;return;}
   tv.ResetInput();RefreshList();
  }
 }
}

