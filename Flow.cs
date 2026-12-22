using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using Microsoft.Win32;
partial class Flow:Form{
 string home=Application.StartupPath, dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"M78Flow");
 string token=Guid.NewGuid().ToString("N");
 Process core;
 bool tun;
 Label state=new Label(),summary=new Label();
 TextBox query=new TextBox();
 ListView table=new ListView();
 static bool Adapter(string name){return NetworkInterface.GetAllNetworkInterfaces().Any(a=>a.Name==name&&a.OperationalStatus==OperationalStatus.Up);}
 static bool Port(int n){return IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(e=>e.Port==n);}
 static bool SystemProxy(){return (int)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Internet Settings","ProxyEnable",0)==1;}
 bool testing,paused;
 string Api(string path,string method="GET"){
 var req=(HttpWebRequest)WebRequest.Create("http://127.0.0.1:"+(testing?19191:19091)+"/"+path);
 req.Method=method;
 if(method=="PUT")req.ContentLength=0;
 req.Headers["Authorization"]="Bearer "+token;req.Proxy=null;req.Timeout=900;req.ReadWriteTimeout=1200;
 using(var resp=req.GetResponse())using(var r=new StreamReader(resp.GetResponseStream()))return r.ReadToEnd();
 }
 void Stop(){
 if(core!=null){if(!core.HasExited){core.Kill();core.WaitForExit(3000);}core.Dispose();core=null;}
 table.Items.Clear();foreach(var v in values)if(v!=null)v.Text="—";summary.Text="等待启动";emptyHint.Text="连接上游代理后，选择上方的 TUN 分流或本机代理";emptyHint.Visible=true;
 }
 void Start(bool active){
 Stop();
 if(active&&Adapter("Nextin"))throw new Exception("请先关闭 M78 虚拟网卡，保持节点连接。");

 if(upstream.Local()&&!Port(upstream.Port))throw new Exception("请先连接上游代理，检查端口 "+upstream.Port);
 if(Port(testing?17991:17891)||Port(testing?19191:19091))throw new Exception("端口已占用，请先停止旧版分流。");
 tun=active;
 Directory.CreateDirectory(dir);
 string config=File.ReadAllText(Path.Combine(home,"rules.yaml")).Replace("TOKEN",token).Replace("ACTIVE",active?"true":"false");
 if(testing)config=config.Replace("17891","17991").Replace("19091","19191");
 string runtime=Path.Combine(dir,"session-"+Guid.NewGuid().ToString("N")+".yaml");
 try{
 File.WriteAllText(runtime,Configure(Build(config)),new UTF8Encoding(false));
 core=Process.Start(new ProcessStartInfo(Path.Combine(home,"verge-mihomo.exe"),"-d \""+dir+"\" -f \""+runtime+"\""){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=dir});
 for(int i=0;i<60&&!core.HasExited;i++){
 System.Threading.Thread.Sleep(100);
 try{Api("version");}catch{continue;}
 if(!active)return;
 if(Adapter("M78Flow")){try{ClearProxy(true);}catch{Stop();throw;}return;}
 }
 }finally{if(File.Exists(runtime))File.Delete(runtime);}
 Stop();throw new Exception("启动失败，请检查内核路径、管理员权限和规则文件。");
 }
 static string Field(Dictionary<string,object> d,string k){return d.ContainsKey(k)?Convert.ToString(d[k]):"";}
 static string FormatBytes(object value){
 double n=Convert.ToDouble(value);return n<1024?n+" B":n<1048576?(n/1024).ToString("F1")+" KB":(n/1048576).ToString("F2")+" MB";
 }
 CheckBox showCore=new CheckBox{Text="显示系统及内核连接",Left=710,Top=20,Width=230,Height=30};
 static bool Background(string proc){
 return new[]{"Nextin.MihomoHost.exe","NextinAccelerator.exe","Nextin.CaptureEvents.exe","mihomo.exe","verge-mihomo.exe","verge-mihomo-alpha.exe","System","System.exe","svchost.exe"}.Contains(proc,StringComparer.OrdinalIgnoreCase);
 }
 static string Lines(IEnumerable<ListViewItem> rows){
 return String.Join(Environment.NewLine,rows.Select(row=>String.Join("\t",row.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(cell=>cell.Text))));
 }
 void CopyText(string value){
 if(String.IsNullOrEmpty(value))return;
 try{Clipboard.SetText(value);}catch(Exception ex){MessageBox.Show("复制失败，请重试。"+ex.Message);}
 }
 void Read(){
 if(core!=null&&(core.HasExited||(tun&&Adapter("Nextin")))){Stop();ClearProxy(false);}
 bool old=Adapter("Nextin");
 state.Text=(core==null?"已停止":tun?"TUN 分流":"本机代理 127.0.0.1:17891")+"     /     "+upstream.Name+" · "+upstream.Port+(!upstream.Local()?" 远程":Port(upstream.Port)?" 已监听":" 未监听")+"     /     "+(old?"原 TUN 开启，直连可能被再次接管":SystemProxy()?"系统代理开启，应用可能绕过分流":"请关闭其他 TUN");
 if(core==null)return;
 var data=new JavaScriptSerializer{MaxJsonLength=16777216}.Deserialize<Dictionary<string,object>>(Api("connections"));
 Render(data);
 }
 void Render(Dictionary<string,object> data){
 int direct=0,proxy=0,hidden=0;
 var names=new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
 var rows=new List<ListViewItem>();
 foreach(Dictionary<string,object> c in (System.Collections.IEnumerable)data["connections"]??new object[0]){
 var m=(Dictionary<string,object>)c["metadata"];
 string chain=String.Join(" → ",((System.Collections.IEnumerable)c["chains"]).Cast<object>().Select(x=>x.ToString()));
 bool d=chain=="DIRECT";
 string host=Field(m,"host");if(host=="")host=Field(m,"destinationIP");
 string proc=Field(m,"process");if(proc=="")proc=Path.GetFileName(Field(m,"processPath"));
 if(!showCore.Checked&&(Background(proc)||(owner!=""&&proc.Equals(owner,StringComparison.OrdinalIgnoreCase)))){hidden++;continue;}
 if(proc!="")names.Add(proc);
 if(processFilter!=""&&!String.Equals(proc,processFilter,StringComparison.OrdinalIgnoreCase))continue;
 string[] fields={d?"直连":"代理 "+(chain=="M78"?upstream.Name:chain),proc,host+":"+Field(m,"destinationPort"),(Field(c,"rule")+" "+Field(c,"rulePayload")).Trim(),FormatBytes(c["upload"]),FormatBytes(c["download"])};
 if(String.Join(" ",fields).IndexOf(query.Text,StringComparison.OrdinalIgnoreCase)<0)continue;
 if(route.SelectedIndex==(d?2:1))continue;
 if(d)direct++;else proxy++;
 rows.Add(new ListViewItem(fields){Tag=new[]{host,proc,Field(c,"id"),Field(c,"upload"),Field(c,"download")},ToolTipText=String.Join("   ",fields),ForeColor=d?green:blue});
 }
 ProcessChoices(names);
 if(sortColumn>=4){Func<ListViewItem,long> size=r=>long.Parse(((string[])r.Tag)[sortColumn-1]);rows=(descending?rows.OrderByDescending(size):rows.OrderBy(size)).ThenBy(r=>((string[])r.Tag)[2]).ToList();}
 var selected=new HashSet<string>(table.SelectedItems.Cast<ListViewItem>().Select(x=>((string[])x.Tag)[2]));
 int top=table.TopItem==null?0:table.TopItem.Index;
 table.BeginUpdate();table.Items.Clear();table.Items.AddRange(rows.ToArray());
 foreach(var row in rows)row.Selected=selected.Contains(((string[])row.Tag)[2]);
 table.EndUpdate();
 if(top>0&&rows.Count>0)table.TopItem=rows[Math.Min(top,rows.Count-1)];
 values[0].Text=direct.ToString();values[1].Text=proxy.ToString();values[2].Text=FormatBytes(data["uploadTotal"]);values[3].Text=FormatBytes(data["downloadTotal"]);
 emptyHint.Text="暂无符合条件的连接";emptyHint.Visible=rows.Count==0;
 summary.Text="已隐藏 "+hidden+" 条系统及内核连接    ·    全部流量非账单";
 }
 void Add(string label,int x,int w,Action action){
 var b=new Button{Text=label,Left=x,Top=99,Width=w,Height=38,BackColor=Color.FromArgb(23,76,90),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
 b.Click+=(s,e)=>{try{action();Read();}catch(Exception ex){MessageBox.Show(ex.Message,"MFlow");}};Controls.Add(b);
 }
 Flow(){
 Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 Text="MFlow v5   /   本地分流";ClientSize=new Size(980,580);MinimumSize=new Size(970,460);StartPosition=FormStartPosition.CenterScreen;
 Controls.Add(showCore);showCore.CheckedChanged+=(s,e)=>{try{Read();}catch(Exception ex){state.Text=ex.Message;}};
 var diag=new Button{Text="Codex 诊断",Left=363,Top=17,Width=150,Height=35};diag.Click+=(s,e)=>Diagnose();Controls.Add(diag);
 var help=new Button{Text="命中规则说明",Left=535,Top=17,Width=145,Height=35};
 help.Click+=(s,e)=>MessageBox.Show("从上往下，第一条匹配的规则决定出口。\n防循环 → 手动目标 → 手动进程 → 默认配置 → 兜底直连\n\nProcessName  按进程名匹配\nDomainSuffix  域名及其子域名\nDomain  精确域名\nIPCIDR  IP 地址段\nRuleSet  手动规则集，Host 是目标，App 是进程，Direct 是直连，Proxy 是代理\nMatch  前面都未匹配，默认直连。","命中规则说明");
 Controls.Add(help);
 Font=new Font("Microsoft YaHei UI",10);BackColor=Color.FromArgb(244,248,249);

 state.SetBounds(24,60,940,32);Controls.Add(state);
 Add("启动 TUN 分流",24,150,()=>Start(true));
 Add("仅本机代理",185,125,()=>Start(false));
 Add("停止",321,80,Stop);
 Add("系统代理设置",412,135,()=>Process.Start("ms-settings:network-proxy"));
 Add("规则",558,76,Manage);

 query.SetBounds(712,105,237,30);Controls.Add(query);
 summary.SetBounds(24,157,910,28);Controls.Add(summary);
 table.SetBounds(24,195,930,325);table.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
 table.View=View.Details;table.FullRowSelect=true;table.BorderStyle=BorderStyle.None;
 int i=0;foreach(string h in new[]{"出口","进程","目标","命中规则","上传","下载"})table.Columns.Add(h,new[]{105,145,235,230,94,94}[i++]);
 Controls.Add(table);table.MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Right)Choose(table.GetItemAt(e.X,e.Y),e.Location);};
 table.MouseDoubleClick+=(s,e)=>Choose(table.GetItemAt(e.X,e.Y),e.Location);
 table.HideSelection=false;
 table.KeyDown+=(s,e)=>{
 if(e.Control&&e.KeyCode==Keys.C){CopyText(Lines(table.SelectedItems.Cast<ListViewItem>()));e.SuppressKeyPress=true;}
 if(e.Control&&e.KeyCode==Keys.A){foreach(ListViewItem row in table.Items)row.Selected=true;e.SuppressKeyPress=true;}
 };

 LoadProfiles();Dashboard();Stop();Read();
 var timer=new Timer{Interval=1200};timer.Tick+=(s,e)=>{if(paused)return;try{if(!Visible&&core!=null&&!core.HasExited&&!Adapter("Nextin"))return;Read();}catch(Exception ex){state.Text=ex.Message;}};timer.Start();
 }
 void Test(){
 testing=true;dir=Path.Combine(dir,"test-"+Guid.NewGuid().ToString("N"));Start(false);int step=0;
 foreach(var host in new[]{"chatgpt.com","chatgpt.com","www.baidu.com","www.baidu.com","www.baidu.com","chatgpt.com","chatgpt.com","www.baidu.com"}){
 if(step==1)Change(Key(host,false),0);
 if(step==2)Change(Key("Check2.exe",true),1);
 if(step==3)Change(Key(host,false),0);
 if(step==4){Stop();Start(false);}
 if(step==5){Change(Key(host,false),2);Change(Key("Check2.exe",true),2);}
 if(step==6)Change(Key("Check2.exe",true),0);
 if(step==7)Change(Key(host,false),1);
 step++;
 using(var client=new System.Net.Sockets.TcpClient("127.0.0.1",17991)){
 var b=Encoding.ASCII.GetBytes("CONNECT "+host+":443 HTTP/1.1\r\nHost: "+host+":443\r\n\r\n");client.GetStream().Write(b,0,b.Length);
 System.Threading.Thread.Sleep(650);Read();
 foreach(ListViewItem row in table.Items)Console.WriteLine(String.Join(" ",row.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(x=>x.Text)));
 if(table.Items.Count>0)Api("connections/"+((string[])table.Items[0].Tag)[2],"DELETE");
 }}
 }
 [STAThread] static void Main(string[] args){
 Application.EnableVisualStyles();
 var f=new Flow();try{if(args.Contains("test"))f.Test();else {f.InitDesktop(args.Contains("--resume-tun"));Application.Run(f);}}catch(Exception ex){MessageBox.Show(ex.Message,"MFlow");}finally{f.Stop();}
 }
}












