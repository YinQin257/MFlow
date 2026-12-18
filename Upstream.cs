using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
partial class Flow{
 public class Profile{
 public string Name="M78",Host="127.0.0.1",User="",Password="";
 public int Port=7890,Kind=0;
 public bool Bypass=true;
 public bool Local(){IPAddress ip;return Host=="localhost"||(IPAddress.TryParse(Host,out ip)&&IPAddress.IsLoopback(ip));}
 public void Validate(){
 if(Name.Length<1||Name.Length>24||Port<1||Port>65535||Kind<0||Kind>2)throw new Exception("请输入配置名称（最多 24 字）和有效端口。");
 if(Host.Any(c=>c>127||char.IsControl(c))||Uri.CheckHostName(Host)==UriHostNameType.Unknown||Host.Contains("%")||Host=="0.0.0.0"||Host=="::")throw new Exception("请填写 IP 或英文主机名，不要包含协议和端口。");
 if(new[]{17891,19091}.Contains(Port))throw new Exception("端口与 MFlow 本地服务冲突。");
 if(User.Contains(":")||User.Any(char.IsControl)||Password.Any(char.IsControl)||(Password!=""&&User==""))throw new Exception("请检查用户名与密码。");
 }
 }
 List<Profile> profiles=new List<Profile>{new Profile()};
 Profile upstream{get{return profiles[0];}}
 string ProfilePath{get{return Path.Combine(dir,"upstreams.dat");}}
 JavaScriptSerializer json=new JavaScriptSerializer();
 void LoadProfiles(){
 if(!File.Exists(ProfilePath))return;
 var data=ProtectedData.Unprotect(File.ReadAllBytes(ProfilePath),null,DataProtectionScope.CurrentUser);
 var list=json.Deserialize<List<Profile>>(Encoding.UTF8.GetString(data));
 foreach(var p in list)p.Validate();
 if(list.Count>0)profiles=list;
 }
 void SaveProfiles(List<Profile> list){
 Directory.CreateDirectory(dir);string tmp=ProfilePath+".new";
 File.WriteAllBytes(tmp,ProtectedData.Protect(Encoding.UTF8.GetBytes(json.Serialize(list)),null,DataProtectionScope.CurrentUser));
 if(File.Exists(ProfilePath))File.Replace(tmp,ProfilePath,null);else File.Move(tmp,ProfilePath);
 profiles=list;
 }
 string owner="";
 string Listener(Profile p){
 if(!p.Local())return "";
 using(var proc=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"netstat.exe"),"-ano"){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true})){
 string text=proc.StandardOutput.ReadToEnd();
 foreach(var line in text.Split('\n')){
 var a=line.Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
 if(a.Length!=5||a[0]!="TCP"||!a[1].EndsWith(":"+p.Port)||!a[2].EndsWith(":0"))continue;
 var addr=a[1].Substring(0,a[1].LastIndexOf(':')).Trim('[',']');
 if(p.Host!="localhost"&&addr!=p.Host&&addr!=(p.Host.Contains(":")?"::":"0.0.0.0"))continue;
 using(var target=Process.GetProcessById(int.Parse(a[4]))){
 if(target.Id==4)break;
 return target.ProcessName+".exe";
 }
 }
 }
 throw new Exception("未找到上游监听进程，请确认端口和代理软件运行状态。");
 }
 string Configure(string template){
 var p=upstream;p.Validate();
 owner=p.Bypass?Listener(p):"";
 string guard="";
 if(owner!=""){
 if(Key(owner,true)==null)throw new Exception("上游进程名无法用于防循环规则。");
 guard="  - "+json.Serialize(Key(owner,true)+",DIRECT")+"\n";
 }
 var proxy=new Dictionary<string,object>{{"name","M78"},{"type",p.Kind==2?"http":"socks5"},{"server",p.Host},{"port",p.Port},{"udp",p.Kind!=2}};
 if(p.User!=""){proxy["username"]=p.User;proxy["password"]=p.Password;}
 const string marker="  - {name: M78, type: socks5, server: 127.0.0.1, port: 7890, udp: true}";
 if(!template.Contains(marker))throw new Exception("请使用随 MFlow 提供的 rules.yaml。");
 return template.Replace(marker,"  - "+json.Serialize(proxy)).Replace("  - PROCESS-NAME,Nextin.MihomoHost.exe,DIRECT",guard+"  - PROCESS-NAME,Nextin.MihomoHost.exe,DIRECT");
 }
 void SwitchTo(Profile next,List<Profile> list){
 var old=profiles;bool running=core!=null,active=tun;
 if(running&&next.Bypass)Listener(next);
 try{
 profiles=list;
 if(running)Start(active);
 SaveProfiles(list);
 }catch(Exception err){
 profiles=old;
 if(running){try{Start(active);}catch(Exception rollback){throw new Exception(err.Message+" 恢复旧配置失败："+rollback.Message);}}
 throw;
 }
 }
 void Settings(){
 using(var f=new Form{Text="MFlow  /  上游代理",ClientSize=new Size(760,478),Font=Font,BackColor=BackColor,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false}){
 var list=new ListBox{Left=20,Top=56,Width=200,Height=310};
 var name=new TextBox();var host=new TextBox();var port=new TextBox();var user=new TextBox();var pass=new TextBox{UseSystemPasswordChar=true};
 var kind=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};kind.Items.AddRange(new[]{"混合端口（SOCKS5）","SOCKS5","HTTP（仅 TCP）"});
 Caption(f,"上游配置",20,12,200,34,13,ink,true);
 Caption(f,"连接参数",250,12,240,34,13,ink,true);
 f.Controls.Add(list);
 int i=0;foreach(Control c in new Control[]{name,kind,host,port,user,pass}){
 Caption(f,new[]{"名称","协议","主机地址","端口","用户名","密码"}[i],250,55+i*42,95,28,10,muted,false);
 c.SetBounds(345,55+i++*42,386,30);f.Controls.Add(c);
 }
 var bypass=new CheckBox{Text="自动直连本机上游监听进程，避免循环",Checked=true,Left=345,Top=306,Width=389,Height=30};f.Controls.Add(bypass);
 var note=Caption(f,"启动前关闭其他 TUN 和系统代理。凭据由 Windows 加密保存。",250,342,490,56,9,muted,false);
 Action<Profile> fill=p=>{name.Text=p.Name;kind.SelectedIndex=p.Kind;host.Text=p.Host;port.Text=p.Port.ToString();user.Text=p.User;pass.Text=p.Password;bypass.Checked=p.Bypass;};
 list.SelectedIndexChanged+=(s,e)=>{if(list.SelectedIndex>=0)fill(profiles[list.SelectedIndex]);};
 Action<int> reload=n=>{list.Items.Clear();foreach(var p in profiles)list.Items.Add((p==upstream?"●  ":"    ")+p.Name);list.SelectedIndex=n;};
 reload(0);
 Func<Profile> draft=()=>{
 int number;int.TryParse(port.Text,out number);
 var p=new Profile{Name=name.Text.Trim(),Kind=kind.SelectedIndex,Host=host.Text.Trim().ToLowerInvariant(),Port=number,User=user.Text,Password=pass.Text,Bypass=bypass.Checked};
 p.Validate();return p;};
 for(int j=0;j<5;j++){
 int op=j;var button=new Button{Text=new[]{"新增","删除","测试连接","保存","保存并应用"}[j],Top=412,Left=new[]{20,124,250,412,574}[j],Width=j<2?96:154,Height=40,FlatStyle=FlatStyle.Flat,BackColor=j==4?blue:Color.White,ForeColor=j==4?Color.White:ink};f.Controls.Add(button);
 button.Click+=async(s,e)=>{try{
 int n=list.SelectedIndex;var items=profiles.ToList();
 if(op==0){list.ClearSelected();fill(new Profile{Name=""});name.Focus();return;}
 if(op==1){
 if(n<=0)throw new Exception("请先应用其他配置，再删除非当前项。");
 if(MessageBox.Show(f,"删除 "+items[n].Name+"？","上游代理",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 items.RemoveAt(n);SaveProfiles(items);reload(0);return;}
 var p=draft();
 if(op==2){
 button.Enabled=false;note.Text="正在测试 HTTPS 连接…";
 string result=await Task.Run(()=>Probe(p.Port,p));if(!f.IsDisposed){note.Text=result;button.Enabled=true;}return;}
 if(items.Where((v,k)=>k!=n).Any(v=>String.Equals(v.Name,p.Name,StringComparison.OrdinalIgnoreCase)))throw new Exception("名称已存在。");
 if(n<0){items.Add(p);n=items.Count-1;}else items[n]=p;
 if(op==3&&n!=0){SaveProfiles(items);reload(n);note.Text="已保存。点击「保存并应用」切换上游。";return;}
 if(core!=null&&MessageBox.Show(f,"应用会重启分流内核并断开现有连接，继续吗？","切换上游",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 items.RemoveAt(n);items.Insert(0,p);SwitchTo(p,items);reload(0);note.Text="当前上游为 "+p.Name+"。";Read();
 }catch(Exception ex){MessageBox.Show(f,ex.Message,"上游代理");}};
 }
 f.ShowDialog(this);
 }
 }
}

