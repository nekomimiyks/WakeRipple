using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Threading.Tasks;
using System.Drawing.Drawing2D;

partial class Sync {
 static Color blue=Color.FromArgb(0,99,224), ink=Color.FromArgb(20,42,74), pale=Color.FromArgb(232,243,255), night=Color.FromArgb(6,24,50);
 Panel rail; Panel[] pages=new Panel[6];
 Button[] nav=new Button[4];
 Label syncState,status,compact,registered;
 Button syncButton,quickSync;
 readonly ToolStripMenuItem monitoringMenu=new ToolStripMenuItem();
 Form popup;
 System.Windows.Forms.Timer sweep=new System.Windows.Forms.Timer{Interval=40};
 int angle,page;
 T Put<T>(Control c,T el,int x,int y,int w,int h) where T:Control{
 el.SetBounds(x,y,w,h);c.Controls.Add(el);return el;}
 Label Title(Control c,string text,int x,int y,int w,int h,float size=11,bool bold=false){
 return Put(c,new Label{Text=text,Font=new Font(FontFace,size,bold?FontStyle.Bold:FontStyle.Regular),TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true},x,y,w,h);}
 Button Btn(Control c,string text,int x,int y,int w,int h,Action act,bool primary=false){
 var b=Put(c,new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=primary?blue:Color.White,ForeColor=primary?Color.White:ink,Cursor=Cursors.Hand,Font=new Font(FontFace,11,FontStyle.Bold)},x,y,w,h);
 b.FlatAppearance.BorderColor=Color.FromArgb(203,218,239);b.FlatAppearance.BorderSize=primary?0:1;
 b.Click+=(s,e)=>act();return b;}
 PictureBox Art(Control p,string name,int x,int y,int w,int h){
 using(var stream=typeof(Sync).Assembly.GetManifestResourceStream(name))
 using(var img=Image.FromStream(stream)){
 var pic=Put(p,new PictureBox{Image=new Bitmap(img),SizeMode=PictureBoxSizeMode.Zoom},x,y,w,h);
 pic.Disposed+=(s,e)=>pic.Image.Dispose();return pic;}}
 void Page(int index){
 page=index;rail.Visible=index<4;
 if(language!=null){language.Parent=index<4?rail:pages[index];language.BringToFront();language.Location=index<4?new Point(14,417):new Point(360,475);language.Visible=index!=5;}
 for(int i=0;i<pages.Length;i++)pages[i].Visible=i==index;
 for(int i=0;i<nav.Length;i++){
 nav[i].BackColor=i==index?pale:Color.White;
 nav[i].ForeColor=i==index?blue:ink;}
 sweep.Enabled=index==5&&Visible;
 if(index==3)ReadLog();
 RefreshStatus();}
 TextBox history;
 void ReadLog(){try{history.Text=File.Exists(log)?string.Join(Environment.NewLine,File.ReadLines(log).Reverse().Take(100)):L.T(92);}catch(Exception e){history.Text=e.Message;}}
 void RefreshStatus(){
 if(status==null)return;
 string info=pin==""?L.T(146):power==true?L.T(12):power==false?L.T(13):L.T(11);
 status.Text=info;status.ForeColor=power.HasValue?Color.SeaGreen:ink;
 compact.UseMnemonic=false;compact.Text=pin==""?info:DisplayName(host)+Environment.NewLine+info;
 homeAddress.Text=pin==""?"":"IP  "+active.AddressLabel;
 registered.Text=pin==""?L.T(65):DisplayName(host);
 monitoringMenu.Text=paused?L.T(173):L.T(172);
 syncButton.Text=quickSync.Text=paused?L.T(104):L.T(102);
 syncState.Text=paused?L.T(23):L.T(24);
 syncButton.BackColor=quickSync.BackColor=paused?ink:blue;
 RefreshList();tray.Text=paused?L.T(34):L.T(30);}
 void Toggle(){displayTestId++;paused=!paused;CancelAutomatic();Report(paused?L.T(103):L.T(105));}
 void OpenPage(int index){popup.Hide();Show();WindowState=FormWindowState.Normal;Page(index);Activate();}
 void Quit(){exit=true;Close();}
 bool ignoreTrayClick;
 int lastHidden=unchecked(Environment.TickCount-1000);
 void Quick(){
 if(ignoreTrayClick){ignoreTrayClick=false;popup.Hide();return;}
 if(popup.Visible){popup.Hide();return;}
 RefreshStatus();
 var pos=Cursor.Position;var area=Screen.FromPoint(pos).WorkingArea;
 popup.Location=new Point(Math.Max(area.Left,Math.Min(area.Right-popup.Width,pos.X-popup.Width/2)),Math.Max(area.Top,Math.Min(area.Bottom-popup.Height,pos.Y-popup.Height)));
 popup.Show();popup.Activate();}
 void BuildUI(){
 Icon=tray.Icon;Text=L.T(30);Font=new Font(FontFace,10);
 ForeColor=ink;BackColor=Color.White;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
 ClientSize=new Size(720,530);
 rail=Put(this,new Panel{BackColor=Color.FromArgb(245,249,255)},0,0,166,470);
 Art(rail,"logo",13,19,36,36);
 Title(rail,"WakeRipple",50,15,115,38,12,true);
 var feature=Title(rail,"",8,48,153,34,8);
 bindings.Add(()=>feature.Text=L.T(30).Substring("WakeRipple – ".Length));
 string[] labels={L.T(79),L.T(53),L.T(72),L.T(82)};
 for(int i=0;i<4;i++){
 int id=i;nav[i]=Btn(rail,labels[i],10,84+i*54,146,44,()=>Page(id));nav[i].FlatAppearance.BorderSize=0;}
 Title(rail,"Ver. 0.23",28,418,115,30,9);
 for(int i=0;i<6;i++)pages[i]=Put(this,new Panel{Visible=false,BackColor=i==5?night:Color.White},i<4?166:0,0,i<4?554:720,470);
 pages[4].BringToFront();pages[5].BringToFront();
 Put(this,state,0,470,720,60);state.BackColor=pale;state.Padding=new Padding(18,0,16,0);state.TextAlign=ContentAlignment.MiddleLeft;
 var home=pages[0];
 Title(home,L.T(124),30,15,164,46,13,true);
 picker=Put(home,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=430},197,23,324,34);
 picker.SelectionChangeCommitted+=(s,e)=>{if(picker.SelectedIndex>=0&&!Busy())SelectDevice(devices[picker.SelectedIndex]);};
 linked=Put(home,new CheckBox{Text=L.T(39),AutoSize=true},30,321,360,30);
 linked.CheckedChanged+=(s,e)=>{if(!updating&&devices.Contains(active)){active.enabled=linked.Checked;if(Save())active.CancelAutomatic();else active.enabled=!linked.Checked;RefreshList();}};
 Btn(home,L.T(132),398,321,124,40,Forget);
 var card=Put(home,new Panel{BackColor=pale},30,82,492,115);
 Art(card,"logo",20,17,80,80);
 registered=Title(card,"",118,4,360,42,16,true);registered.UseMnemonic=false;
 homeAddress=Title(card,"",120,46,355,26,10);
 status=Title(card,"",120,72,355,35,11,true);
 hdmiButton=Btn(home,"HDMI",284,207,238,39,EditHdmi);
 Title(home,L.T(50),30,210,230,34,12,true);
 Btn(home,L.T(57),30,252,238,60,()=>Request(true,L.T(107),0,true),true);
 Btn(home,L.T(62),284,252,238,60,()=>Request(false,L.T(106),0,true));
 syncState=Title(home,"",30,346,350,28,10,true);
 syncButton=Btn(home,"",30,374,238,52,Toggle,true);
 Btn(home,L.T(73),284,374,238,52,()=>Page(2));
 var tv=pages[1];
 Title(tv,L.T(53),24,7,300,46,17,true);
 searchBtn=Btn(tv,L.T(58),364,10,164,41,SearchTV,true);
 Title(tv,L.T(94),24,59,235,30,10,true);
 Title(tv,L.T(125),316,59,215,30,10,true);
 Put(tv,nearby,24,92,280,32);
 Put(tv,ip,316,92,212,32);
 Title(tv,L.T(67),24,127,78,40,10,true);
 selectedName=Title(tv,"",104,127,270,40,11,true);selectedName.UseMnemonic=false;
 rename=Btn(tv,L.T(148),380,129,148,37,EditName);
 Put(tv,discoveryInfo,24,171,504,45);
 pairBtn=Btn(tv,L.T(75),24,219,246,38,()=>Connect(true),true);
 Btn(tv,L.T(135),282,219,246,38,()=>{if(!Busy()){ip.Text=active.Address;if(pin!="")Connect(false);}});
 targetLabel=Title(tv,L.T(137),24,260,504,36,11,true);

 probeBtn=Btn(tv,L.T(116),24,299,157,42,()=>Probe(false));
 signalBtn=Btn(tv,L.T(91),192,299,336,42,()=>Probe(true),true);
 controls=new Button[]{
 Btn(tv,L.T(10),24,351,246,42,()=>ForTarget(()=>ChangeVolume(false))),
 Btn(tv,L.T(9),282,351,246,42,()=>ForTarget(()=>ChangeVolume(true))),
 Btn(tv,L.T(123),24,403,246,42,()=>ForTarget(DisplayTest)),
 Btn(tv,L.T(18),282,403,246,42,()=>ForTarget(TestWake))};
 nearby.SelectedIndexChanged+=(s,e)=>{var item=nearby.SelectedItem as Television;if(item!=null)ip.Text=item.Address;};
 nearby.SelectionChangeCommitted+=(s,e)=>{var item=nearby.SelectedItem as Television;if(item!=null)SelectDevice(ByAddress(item.Address));};
 ip.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){SelectDevice(ByAddress(ip.Text.Trim()));e.SuppressKeyPress=true;}};
 ip.TextChanged+=(s,e)=>{
 if(state.Text==L.T(19))Report(L.T(165));
 displayTestId++;
 var selected=nearby.SelectedItem as Television;
 if(selected!=null&&!SameAddress(selected.Address,ip.Text.Trim()))nearby.SelectedIndex=-1;
 UpdateTarget();};
 var settings=pages[2];
 Title(settings,L.T(72),24,6,290,42,17,true);
 var off=Put(settings,new Panel{BackColor=Color.FromArgb(243,246,251)},24,74,246,235);
 var on=Put(settings,new Panel{BackColor=pale},282,74,246,235);
 Title(off,L.T(62),14,4,210,30,12,true);
 Title(on,L.T(57),14,4,210,30,12,true).ForeColor=blue;
 int[] order={0,3,5,1,4,2};
 for(int pos=0;pos<6;pos++){
 int i=order[pos];options[i].Checked=i<3||i==4;
 Put(pos<3?off:on,options[i],15,50+(pos%3)*42,220,28);}
 Title(off,L.T(90),15,182,100,34,10);
 Put(off,delay,118,186,70,32);
 Title(off,L.T(141),193,182,50,34,10);
 delay.Enabled=options[0].Checked;
 options[0].CheckedChanged+=(s,e)=>delay.Enabled=options[0].Checked;
 Put(settings,options[6],26,348,342,34);
 Btn(settings,L.T(121),380,344,148,40,SaveOptions,true);
 var logs=pages[3];Title(logs,L.T(82),30,15,200,48,18,true);
 Btn(logs,L.T(98),274,20,100,40,ReadLog);
 Btn(logs,L.T(80),384,20,140,40,OpenLog);
 history=Put(logs,new TextBox{Multiline=true,ReadOnly=true,BackColor=Color.White,ScrollBars=ScrollBars.Vertical},30,80,494,364);
 var welcome=pages[4];
 Art(welcome,"hero",0,0,720,240);
 Title(welcome,L.T(59),0,250,720,48,19,true).TextAlign=ContentAlignment.MiddleCenter;
 Title(welcome,L.T(52),0,301,720,36).TextAlign=ContentAlignment.MiddleCenter;
 Btn(welcome,L.T(58),100,363,310,58,SearchTV,true);
 Btn(welcome,L.T(22),424,363,196,58,()=>{Page(1);ip.Focus();});
 var scan=pages[5];scan.ForeColor=Color.White;
 Title(scan,L.T(61),0,16,720,52,19,true).TextAlign=ContentAlignment.MiddleCenter;
 var radar=Art(scan,"radar",0,94,720,240);
 radar.Paint+=(s,e)=>{
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
 g.TranslateTransform(radar.Width/2,radar.Height/2);g.RotateTransform(angle);
 int r=radar.Height*47/100;
 using(var br=new SolidBrush(Color.FromArgb(62,20,224,255)))g.FillPie(br,-r,-r,r*2,r*2,-42,42);
 using(var pen=new Pen(Color.Cyan,2))g.DrawLine(pen,0,0,r,0);};
 sweep.Tick+=(s,e)=>{angle=(angle+6)%360;radar.Invalidate();};
 VisibleChanged+=(s,e)=>sweep.Enabled=Visible&&page==5;
 Btn(scan,L.T(22),252,381,216,48,()=>{Page(1);ip.Focus();});
 popup=new Form{FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,TopMost=true,Font=Font,BackColor=pale,ForeColor=ink,ClientSize=new Size(326,304)};
 popup.Deactivate+=(s,e)=>{lastHidden=Environment.TickCount;popup.Hide();};
 compact=Title(popup,"",15,12,296,43,10,true);compact.TextAlign=ContentAlignment.MiddleCenter;
 Btn(popup,L.T(14),14,62,144,100,()=>Request(true,L.T(107),0,true)).Font=new Font(FontFace,11,FontStyle.Bold);
 Btn(popup,L.T(15),168,62,144,100,()=>Request(false,L.T(106),0,true)).Font=new Font(FontFace,11,FontStyle.Bold);
 quickSync=Btn(popup,"",14,176,298,48,Toggle,true);
 Btn(popup,L.T(120),14,238,144,48,()=>OpenPage(pin==""?4:2));
 Btn(popup,L.T(108),168,238,144,48,Quit);
 var menu=new ContextMenuStrip();tray.ContextMenuStrip=menu;
 menu.Items.Add(L.T(33),null,(s,e)=>OpenPage(pin==""?4:0));
 monitoringMenu.Click+=(s,e)=>Toggle();
 menu.Items.Add(monitoringMenu);
 menu.Items.Add(new ToolStripSeparator());
 menu.Items.Add(L.T(58),null,(s,e)=>{OpenPage(1);SearchTV();});
 menu.Items.Add(L.T(57),null,(s,e)=>Request(true,L.T(107),0,true));
 menu.Items.Add(L.T(62),null,(s,e)=>Request(false,L.T(106),0,true));
 menu.Items.Add(new ToolStripSeparator());
 menu.Items.Add(L.T(82),null,(s,e)=>OpenPage(3));
 menu.Items.Add(L.T(108),null,(s,e)=>Quit());
 tray.MouseDown+=(s,e)=>{ignoreTrayClick=popup.Visible||unchecked((uint)(Environment.TickCount-lastHidden))<180;};
 tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Quick();};
 tray.DoubleClick+=(s,e)=>OpenPage(pin==""?4:0);
 Disposed+=(s,e)=>{sweep.Dispose();popup.Dispose();menu.Dispose();};
 }
 bool probing,pairing;
 Button signalBtn,probeBtn,searchBtn,pairBtn;
 Button[] controls;
 Label targetLabel;
 bool Busy(){return probing||pairing;}
 bool RegisteredTarget(){return (pin!=""&&host!=""&&SameAddress(ip.Text.Trim(),host))||ByAddress(ip.Text.Trim())!=null;}
 void UpdateTarget(){
 string address=ip.Text.Trim();
 bool registered=RegisteredTarget(),ready=!Busy()&&address!=""&&!UnknownAddress(address)&&!address.Any(char.IsControl);
 RefreshNames();picker.Enabled=!Busy();ip.Enabled=nearby.Enabled=searchBtn.Enabled=!Busy();

 pairBtn.Enabled=probeBtn.Enabled=signalBtn.Enabled=ready;
 pairBtn.Text=registered?L.T(99):L.T(75);
 signalBtn.Text=registered?L.T(111):L.T(110);
 targetLabel.Text=L.T(136)+(address==""?L.T(126):address);
 foreach(var c in controls){c.Enabled=registered&&ready;c.BackColor=c.Enabled?Color.White:Color.FromArgb(235,239,245);}
 discoveryInfo.Text=registered?L.T(133):
 address==""?L.T(84):L.T(147);
 }
 void ForTarget(Action action){
 if(!RegisteredTarget()||Busy()){Report(L.T(122));return;}
 SelectDevice(ByAddress(ip.Text.Trim()));action();}
 async void Probe(bool identify){
 string address=ip.Text.Trim();
 if(Busy()||address=="")return;
 bool registered=RegisteredTarget();
 if(registered&&identify){ForTarget(()=>ChangeVolume(false));return;}
 probing=true;UpdateTarget();
 try{
 Report(address+L.T(2));
 if(!identify){
 using(var tcp=new System.Net.Sockets.TcpClient()){
 var attempt=tcp.ConnectAsync(address,registered?6466:6467);
 if(await Task.WhenAny(attempt,Task.Delay(4000))!=attempt)throw new IOException(L.T(42));
 await attempt;
 Report(address+L.T(3)+(registered?L.T(81):L.T(75))+L.T(149));}
 }else{
 using(var probe=new Link()){
 await Task.Run(()=>{probe.Open(address,cert,null);probe.ShowCode();});
 if(IsDisposed)return;
 Report(address+L.T(1));
 await Task.Delay(8000);
 if(!IsDisposed)Report(L.T(112)); }}
 }catch(Exception e){if(!IsDisposed)Report(address+"  "+e.GetBaseException().Message);}
 finally{probing=false;if(!IsDisposed)UpdateTarget();}
 }
 void TestSelection(){
 host="192.0.2.1";pin="test";ip.Text=host;UpdateTarget();
 if(!controls.All(c=>c.Enabled))throw new Exception("registered");
 nearby.Items.Add(new Television{Name="Other",Address="192.0.2.2"});
 nearby.SelectedIndex=0;
 bool ran=false;
 ForTarget(()=>ran=true);
 if(ran||controls.Any(c=>c.Enabled)||ip.Text!="192.0.2.2"||!signalBtn.Enabled)throw new Exception("target");
 ip.Text=host;
 if(nearby.SelectedIndex!=-1||!RegisteredTarget())throw new Exception("manual");
 pin=host=ip.Text="";
 }
 async void ChangeVolume(bool up){
 if(power!=true||current==null){Report(L.T(51));return;}
 var link=current;
 try{await Task.Run(()=>link.Volume(up));if(!IsDisposed&&current==link)Report(up?L.T(87):L.T(86));}
 catch(Exception ex){if(!IsDisposed&&current==link)Report(ex.Message);}
 }
 void OpenLog(){Log(L.T(83));try{System.Diagnostics.Process.Start("notepad.exe","\""+log+"\"");}catch(Exception err){Report(err.Message);}}
}
