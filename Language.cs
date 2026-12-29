using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Globalization;
using System.Diagnostics;
static class L {
 public static readonly string[] codes={"ja","en","ko","zh-Hans","zh-Hant","de","fr","es","pt-BR"};
 public static readonly string[] languages={"日本語","English","한국어","简体中文","繁體中文","Deutsch","Français","Español","Português (Brasil)"};
 public static readonly string[][] rows;
 public static int lang;
 static L(){
  using(var r=new StreamReader(typeof(L).Assembly.GetManifestResourceStream("translations"))){
   rows=r.ReadToEnd().Replace("\r","").TrimEnd('\n').Split('\n').Select(line=>line.Replace("\\r\\n",Environment.NewLine).Split('|')).ToArray();
   if(rows.Any(x=>x.Length!=9||x.Any(t=>t.Length==0)))throw new InvalidDataException("Translation table");
  }
 }
 public static string T(int i){return rows[i][lang];}
 public static int Resolve(string code){
  if(code=="zh-TW"||code=="zh-HK"||code=="zh-MO"||code.StartsWith("zh-Hant"))return 4;
  if(code.StartsWith("zh"))return 3;
  int i=Array.IndexOf(codes,code.Split('-')[0]);
  return code.StartsWith("pt")?8:i<0?1:i;
 }
}
partial class Sync {
 readonly List<Action> bindings=new List<Action>();
 ComboBox language;
 LinkLabel about;
 static string VersionText {get{return typeof(Sync).Assembly.GetName().Version.ToString(3);}}
 static string FontFace {get{return new[]{"Yu Gothic UI","Segoe UI","Malgun Gothic","Microsoft YaHei UI","Microsoft JhengHei UI","Segoe UI","Segoe UI","Segoe UI","Segoe UI"}[L.lang];}}
 void BindLayout(Control container,double ratio){
  foreach(Control c in container.Controls){
   int key=Array.FindIndex(L.rows,r=>r[0]==c.Text);
   if(key>=0&&c!=state&&c!=discoveryInfo)bindings.Add(()=>c.Text=L.T(key));
   int left=(int)Math.Round(c.Left*ratio),right=(int)Math.Round(c.Right*ratio);
   if(!c.AutoSize)c.Width=right-left;
   c.Left=left;
   if(c is Panel)BindLayout(c,ratio);
   if(c is Button||c is Label||c is CheckBox){
    var size=c.Font.Size;var style=c.Font.Style;
    bindings.Add(()=>{
     c.Font=UiFont(size,style);
     Fit(c,size,style);
    });
   }
  }
 }
 readonly Dictionary<Tuple<string,float,FontStyle>,Font> languageFonts=new Dictionary<Tuple<string,float,FontStyle>,Font>();
 Font UiFont(float size,FontStyle style){
  var key=Tuple.Create(FontFace,size,style);Font font;
  if(!languageFonts.TryGetValue(key,out font))languageFonts[key]=font=new Font(FontFace,size,style);
  return font;
 }
 void Fit(Control c,float size,FontStyle style){
  if(c.AutoSize||c.Text=="")return;
  int width=c.Width-(c is Button?16:5);
  while(size>9){
   var measured=TextRenderer.MeasureText(c.Text,c.Font,new Size(Math.Max(1,width),1000),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix);
   if(measured.Height<=c.Height-4&&measured.Width<=width)break;
   size-=0.5f;c.Font=UiFont(size,style);
  }
 }
 static int SavedLanguage(){
  try{int id=Array.IndexOf(L.codes,File.ReadAllText(file+".language").Trim());if(id>=0)return id;}
  catch(IOException){}catch(UnauthorizedAccessException){}
  return L.Resolve(CultureInfo.CurrentUICulture.Name);
 }
 void SetupLanguage(){
  Disposed+=(s,e)=>{foreach(var font in languageFonts.Values)font.Dispose();languageFonts.Clear();cert.Dispose();};
  ClientSize=new Size(900,588);
  popup.ClientSize=new Size(400,304);
  BindLayout(this,1.25);BindLayout(popup,400.0/326);
  foreach(ToolStripItem item in tray.ContextMenuStrip.Items){
   int key=Array.FindIndex(L.rows,r=>r[0]==item.Text);
   if(key>=0)bindings.Add(()=>item.Text=L.T(key));
  }
  rail.Height=528;
  foreach(var p in pages)p.Height=528;
  foreach(var p in pages)foreach(Control c in p.Controls)c.Top+=16;
  state.SetBounds(0,528,900,60);
  state.BackColor=Color.FromArgb(240,245,251);
  foreach(var n in nav){n.TextAlign=ContentAlignment.MiddleLeft;n.Padding=new Padding(15,0,0,0);}
  foreach(Control c in rail.Controls)if(c.Text.StartsWith("Ver."))c.Visible=false;
  about=Put(rail,new LinkLabel{LinkBehavior=LinkBehavior.HoverUnderline,LinkColor=blue,TextAlign=ContentAlignment.MiddleCenter},8,463,190,42);
  about.LinkClicked+=(s,e)=>About();
  language=Put(this,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName="Language",Font=new Font("Segoe UI",10)},14,417,179,32);
  language.Items.Add("Auto");language.Items.AddRange(L.languages);language.BringToFront();
  language.SelectionChangeCommitted+=(s,e)=>SetLanguage(language.SelectedIndex,true);
  string code="";
  try{if(File.Exists(file+".language"))code=File.ReadAllText(file+".language").Trim();}catch(IOException){}catch(UnauthorizedAccessException){}
  SetLanguage(Array.IndexOf(L.codes,code)+1,false);
 }
 void RefreshCaption(){Text=L.T(30)+(damagedSettings||damagedNames?" ⚠ "+L.T(164):"");}
 void SetLanguage(int choice,bool save){
  L.lang=choice==0?L.Resolve(CultureInfo.CurrentUICulture.Name):choice-1;
  SuspendLayout();
  language.Items[0]=L.T(150)+" (Windows)";language.SelectedIndex=choice;
  foreach(var bind in bindings)bind();
  RefreshCaption();tray.Text=paused?L.T(34):L.T(30);about.Text=L.T(151)+"  ·  "+VersionText;
  UpdateTarget();RefreshStatus();
  state.Text=pin==""?L.T(56):DisplayName(host)+"   "+status.Text;
  ResumeLayout(true);
  if(save)try{File.WriteAllText(file+".language",choice==0?"":L.codes[choice-1]);}catch(Exception err){Report(err.Message);}
 }
 void About(){
  using(var d=new Form{Text=L.T(151),Icon=tray.Icon,ClientSize=new Size(508,320),BackColor=Color.White,ForeColor=ink,Font=new Font(FontFace,10),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
   Art(d,"logo",24,24,64,64);
   Title(d,L.T(30),105,8,385,54,11,true);
   Title(d,string.Format(L.T(152),VersionText),106,63,360,28);
   Title(d,"Copyright © 2026 nekomimiyks",30,104,450,34);
   string[] links={"https://github.com/nekomimiyks","https://apps.microsoft.com/search/publisher?name=nekomimiyks"};
   for(int i=0;i<2;i++){
    string url=links[i];
    var l=Put(d,new LinkLabel{Text=L.T(157+i),LinkColor=blue,LinkBehavior=LinkBehavior.HoverUnderline},32,158+40*i,454,36);
    l.LinkClicked+=(s,e)=>{try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch{MessageBox.Show(d,L.T(160));}};
   }
   d.CancelButton=Btn(d,L.T(159),310,252,168,44,()=>d.Close(),true);
   d.ShowDialog(this);
  }
 }
}
