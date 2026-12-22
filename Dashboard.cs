using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
partial class Flow{
 Label[] values=new Label[4];
 ComboBox route=new ComboBox();
 Label emptyHint=new Label();
 Panel[] cards=new Panel[4];
 static Color ink=Color.FromArgb(31,39,70),muted=Color.FromArgb(91,105,132),blue=Color.FromArgb(68,77,207),green=Color.FromArgb(0,125,111);
 Label Caption(Control parent,string text,int x,int y,int w,int h,float size,Color color,bool bold){
 var l=new Label{Text=text,ForeColor=color,BackColor=Color.Transparent,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular)};
 l.SetBounds(x,y,w,h);parent.Controls.Add(l);return l;
 }
 void Dashboard(){
 Text="MFlow 5.1   ·   连接监视器";MinimumSize=new Size(1080,590);ClientSize=new Size(1170,714);
 BackColor=Color.FromArgb(242,245,251);ForeColor=ink;DoubleBuffered=true;
 var bar=new Panel{Dock=DockStyle.Top,Height=80,BackColor=Color.FromArgb(23,26,61)};
 Controls.Add(bar);
 bar.Controls.Add(new PictureBox{Image=Icon.ToBitmap(),Left=22,Top=18,Width=44,Height=44,SizeMode=PictureBoxSizeMode.Zoom});
 Caption(bar,"MFlow",80,7,105,36,16,Color.White,true);
 var update=new Button{Text="检查更新",Left=197,Top=10,Width=94,Height=30,FlatStyle=FlatStyle.Flat,ForeColor=Color.White};update.Click+=(s,e)=>Updates(true);bar.Controls.Add(update);
 bar.Controls.Add(state);state.SetBounds(81,43,640,26);state.ForeColor=Color.FromArgb(191,208,247);state.Font=new Font(Font.FontFamily,9);
 string[] names={"启动 TUN 分流","仅本机代理","停止","规则","Codex 诊断","系统代理设置","命中规则说明"};
 int[] widths={148,122,78,106,116,127,112};
 foreach(var b in Controls.OfType<Button>().ToArray()){
 int i=Array.IndexOf(names,b.Text);if(i<0)continue;
 b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.Cursor=Cursors.Hand;
 if(i<3){
 bar.Controls.Add(b);b.SetBounds(ClientSize.Width-new[]{394,238,108}[i],21,widths[i],38);b.Anchor=AnchorStyles.Top|AnchorStyles.Right;
 b.BackColor=i==0?Color.FromArgb(104,231,224):Color.FromArgb(52,57,100);b.ForeColor=i==0?ink:Color.White;
 }else{
 b.SetBounds(new[]{24,138,262,397}[i-3],94,widths[i],34);b.BackColor=Color.White;b.ForeColor=blue;
 if(i==3)b.Text="手动规则";
 }
 }
 string[] labels={"直连连接","代理连接","累计上传","累计下载"};
 for(int i=0;i<4;i++){
 Panel c=cards[i]=new Panel{BackColor=Color.White,Top=143,Height=88};
 Controls.Add(c);Color accent=new[]{green,blue,ink,ink}[i];
 Caption(c,labels[i],18,9,200,25,9,muted,false);
 values[i]=Caption(c,"0",16,32,220,45,19,accent,true);
 c.Controls.Add(new Panel{Dock=DockStyle.Left,Width=4,BackColor=new[]{green,blue,Color.FromArgb(74,168,240),Color.MediumPurple}[i]});
 }
 var settings=new Button{Text="上游代理",Left=517,Top=94,Width=111,Height=34,FlatStyle=FlatStyle.Flat,BackColor=blue,ForeColor=Color.White};settings.FlatAppearance.BorderSize=0;settings.Click+=(s,e)=>Settings();Controls.Add(settings);
 summary.SetBounds(634,96,ClientSize.Width-648,30);summary.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;summary.TextAlign=ContentAlignment.MiddleRight;summary.ForeColor=muted;summary.Font=new Font(Font.FontFamily,9);
 Caption(this,"活动连接",24,244,112,37,13,ink,true);
 route.DropDownStyle=ComboBoxStyle.DropDownList;route.Items.AddRange(new[]{"全部出口","仅直连","仅代理"});route.SelectedIndex=0;route.SetBounds(145,249,116,32);Controls.Add(route);
 InitFilters();showCore.SetBounds(274,247,182,31);showCore.ForeColor=muted;
 var hint=Caption(this,"搜索",ClientSize.Width-368,245,52,33,9,muted,false);hint.Anchor=AnchorStyles.Top|AnchorStyles.Right;
 query.SetBounds(ClientSize.Width-308,248,284,30);query.Anchor=AnchorStyles.Top|AnchorStyles.Right;
 table.SetBounds(24,290,ClientSize.Width-48,ClientSize.Height-342);table.Font=new Font(Font.FontFamily,10);
 table.SmallImageList=new ImageList{ImageSize=new Size(1,32)};
 table.Columns[0].Width=120;table.Columns[1].Width=170;table.Columns[4].Width=106;table.Columns[5].Width=106;
 table.ShowItemToolTips=true;
 emptyHint.BackColor=Color.White;emptyHint.TextAlign=ContentAlignment.MiddleCenter;emptyHint.ForeColor=muted;Controls.Add(emptyHint);emptyHint.BringToFront();
 Action layout=()=>{
 int step=(ClientSize.Width-36)/4;
 for(int i=0;i<4;i++){cards[i].Left=24+i*step;cards[i].Width=step-12;}
 int w=Math.Max(400,table.Width-529);table.Columns[2].Width=w*55/100;table.Columns[3].Width=w*45/100;
 emptyHint.SetBounds(38,340,ClientSize.Width-76,Math.Max(40,table.Height-80));
 };
 layout();Resize+=(s,e)=>{if(WindowState!=FormWindowState.Minimized)layout();};
 Action refresh=()=>{try{Read();}catch(Exception ex){state.Text=ex.Message;}};
 route.SelectedIndexChanged+=(s,e)=>refresh();
 query.TextChanged+=(s,e)=>{if(core!=null)refresh();};
 Caption(this,"右键设置分流或复制字段      Ctrl+A 全选      Ctrl+C 复制      ·      关闭窗口收至托盘，右键托盘退出",24,ClientSize.Height-45,900,35,9,muted,false).Anchor=AnchorStyles.Left|AnchorStyles.Bottom;
 }
}




