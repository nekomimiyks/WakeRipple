using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Linq;
partial class Sync {
 [STAThread] public static void CaptureViews(){
  Application.EnableVisualStyles();
  dir=Path.Combine(Path.GetTempPath(),"WakeRipple-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);file=Path.Combine(dir,"settings");log=Path.Combine(dir,"log");
  try{using(var f=new Sync(false,true)){
   f.Opacity=0;f.Show();f.sweep.Stop();
   var tv=new Device(f){host="192.0.2.10",pin="demo",power=true};
   f.devices.Add(tv);f.devices.Add(new Device(f){host="192.0.2.11",pin="demo2",power=false});
   f.active=tv;f.ip.Text=tv.host;
   for(int i=0;i<9;i++){
    string path=Path.Combine("docs",L.codes[i]);Directory.CreateDirectory(path);
    f.Entry(tv.host).Alias="55C745";f.Entry("192.0.2.11").Alias="OLED TV";
    f.SetLanguage(i+1,false);
    f.nearby.Items.Clear();f.nearby.Items.Add(new Television{Address=tv.host,Name="55C745"});f.nearby.SelectedIndex=0;
    string[] screens={"home","devices","sync","log","welcome","search"};
    foreach(int k in new[]{0,1,2,4,5}){
     f.Page(k);f.sweep.Stop();f.angle=322;
     f.state.Text=k==5?L.T(139):k==4?L.T(56):"55C745   "+L.T(12);
     f.Update();f.Inspect(f);
     using(var bmp=new Bitmap(f.Width,f.Height)){
      f.DrawToBitmap(bmp,new Rectangle(Point.Empty,f.Size));
      bmp.Save(Path.Combine(path,screens[k]+".png"),System.Drawing.Imaging.ImageFormat.Png);
     }
    }
   }
  }}finally{
   foreach(var path in new[]{file,log,Path.Combine(dir,"identity")})File.Delete(path);
   Directory.Delete(dir);
  }
 }
 void Inspect(Control parent){
  foreach(Control c in parent.Controls){
   if(!c.Visible)continue;
   if((c is Button||c is CheckBox||c is Label)&&c.Text!=""){
    var measure=TextRenderer.MeasureText(c.Text,c.Font,new Size(Math.Max(1,c.Width-(c is CheckBox?19:6)),2000),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix);
    if(!c.AutoSize&&measure.Height>c.Height||c.Right>parent.Width)Console.WriteLine(L.lang+" "+c.Text+" "+measure.Height+"/"+c.Height);
   }
   if(c is Panel)Inspect(c);
  }
 }
}
class Render { [STAThread] static void Main(){Sync.CaptureViews();} }
