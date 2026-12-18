using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Net;
using System.Text;
using System.Collections.Generic;
partial class Flow {
 string[] groups={"HostDirect","HostProxy","AppDirect","AppProxy"};
 string FileFor(string g){return Path.Combine(dir,g+".txt");}
 const string empty="DOMAIN,unused.m78flow.invalid";
 List<string> Entries(string g){
 return File.Exists(FileFor(g))?File.ReadAllLines(FileFor(g)).Where(x=>x!=empty&&x.Length>0).ToList():new List<string>();
 }
 void WriteGroup(string g,List<string> lines){
 Directory.CreateDirectory(dir);
 File.WriteAllLines(FileFor(g),lines.Count==0?new[]{empty}:lines.ToArray(),new UTF8Encoding(false));
 if(core!=null)Api("providers/rules/"+g,"PUT");
 }
 string Build(string config){
 string defs="rule-providers:\n",rules="";
 foreach(string g in groups){
 if(!File.Exists(FileFor(g)))WriteGroup(g,new List<string>());
 defs+="  "+g+": {type: file, behavior: classical, format: text, path: ./"+g+".txt}\n";
 rules+="  - RULE-SET,"+g+","+(g.EndsWith("Proxy")?"M78":"DIRECT")+",no-resolve\n";
 }
 string marker="  - PROCESS-NAME,DingTalk.exe,DIRECT";
 if(!config.Contains(marker))throw new Exception("rules.yaml 缺少钉钉规则定位行。");
 return config.Replace(marker,rules+marker)+"\n"+defs;
 }
 string Key(string value,bool app){
 if(String.IsNullOrWhiteSpace(value)||value.IndexOfAny(new[]{',','\r','\n','#','*','+'})>=0)return null;
 if(app)return "PROCESS-NAME,"+value;
 IPAddress ip;
 if(!IPAddress.TryParse(value,out ip))return "DOMAIN,"+value;
 return ip.GetAddressBytes().Length==4?"IP-CIDR,"+ip+"/32":"IP-CIDR6,"+ip+"/128";
 }
 int Mode(string key){
 int offset=key.StartsWith("PROCESS-")?2:0;
 for(int i=0;i<2;i++)if(Entries(groups[offset+i]).Contains(key,StringComparer.OrdinalIgnoreCase))return i;
 return 2;
 }
 void Change(string key,int mode){
 int offset=key.StartsWith("PROCESS-")?2:0;
 var saved=groups.Skip(offset).Take(2).ToDictionary(g=>g,g=>Entries(g));
 try{
 for(int i=0;i<2;i++){
 string g=groups[offset+i];var list=saved[g].ToList();
 int removed=list.RemoveAll(x=>String.Equals(x,key,StringComparison.OrdinalIgnoreCase));
 if(mode==i)list.Add(key);
 if(removed>0||mode==i)WriteGroup(g,list);
 }
 }catch{
 foreach(var item in saved)WriteGroup(item.Key,item.Value);
 throw;
 }
 }
 void Choose(ListViewItem row,Point point){
 if(row==null)return;
 var info=(string[])row.Tag;
 var menu=new ContextMenuStrip();
 menu.Items.Add("复制整行",null,(s,e)=>CopyText(Lines(new[]{row})));
 menu.Items.Add("复制域名或 IP（不含端口）",null,(s,e)=>CopyText(info[0]));
 var copy=new ToolStripMenuItem("复制字段");
 for(int col=0;col<table.Columns.Count;col++){
 string value=row.SubItems[col].Text;
 copy.DropDownItems.Add(table.Columns[col].Text,null,(s,e)=>CopyText(value)).Enabled=value.Length>0;
 }
 menu.Items.Add(copy);
 menu.Items.Add("断开此连接（保留规则）",null,(s,e)=>{
 if(MessageBox.Show("断开 "+info[1]+" 到 "+info[0]+" 的这条连接？可能中断任务，应用需自行重连。","断开连接",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 try{Api("connections/"+Uri.EscapeDataString(info[2]),"DELETE");Read();}catch(Exception ex){MessageBox.Show(ex.Message);}
 });
 menu.Items.Add(new ToolStripSeparator());
 for(int i=0;i<2;i++){
 string key=Key(info[i],i==1);
 var sub=new ToolStripMenuItem((i==0?"目标  ":"进程  ")+(key==null?"无法识别":info[i]));
 menu.Items.Add(sub);sub.Enabled=key!=null;
 if(key==null)continue;
 int current=Mode(key);
 for(int j=0;j<3;j++){
 int choice=j;
 var option=new ToolStripMenuItem(new[]{"始终直连","始终走代理","取消此规则"}[j]){Checked=current==j};
 sub.DropDownItems.Add(option);
 option.Click+=(s,e)=>{
 try{
 Change(key,choice);
 if(MessageBox.Show("已保存，新连接立即按规则分流。目标规则优先于进程规则。\n是否断开选中连接，让应用重新连接？可能中断传输。","应用分流",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)
 Api("connections/"+Uri.EscapeDataString(info[2]),"DELETE");
 }catch(Exception ex){MessageBox.Show(ex.Message);}
 };
 }
 }
 paused=true;menu.Closed+=(s,e)=>paused=false;menu.Show(table,point);
 }
 string ManualKey(int kind,string raw){
 string v=raw.Trim();
 if(Key(v,false)==null||v.Any(char.IsControl))throw new Exception("请输入单条规则，不要包含逗号或通配符。");
 if(kind==4){
 if(v.Length>253||!System.Text.RegularExpressions.Regex.IsMatch(v,@"\A(?=[a-zA-Z0-9._-]*[a-zA-Z0-9])[a-zA-Z0-9._-]+\z")||v.Contains(".."))
 throw new Exception("请输入域名片段，例如 openai。仅支持英文字母、数字、点、短横线和下划线，无需星号。");
 return "DOMAIN-KEYWORD,"+v.ToLowerInvariant();
 }
 if(kind==0){
 v=Path.GetFileName(v.Trim('"'));
 if(v.Length<=4||!v.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||v.IndexOfAny(Path.GetInvalidFileNameChars())>=0)throw new Exception("请输入进程名，例如 DingTalk.exe。");
 return Key(v,true);
 }
 IPAddress ip;
 if(kind==3){
 var parts=v.Split('/');
 if(parts.Length>2||v.Contains("%")||!IPAddress.TryParse(parts[0],out ip)||(!parts[0].Contains(":")&&ip.ToString()!=parts[0]))throw new Exception("请输入有效的 IPv4、IPv6 或 CIDR 网段。");
 int max=ip.GetAddressBytes().Length*8,bits=max;
 if(parts.Length==2&&(!int.TryParse(parts[1],out bits)||bits<0||bits>max))throw new Exception("网段前缀长度无效。");
 var bytes=ip.GetAddressBytes();
 for(int i=bits;i<max;i++)if((bytes[i/8]&(128>>(i%8)))!=0)throw new Exception("请填写网段起始地址，例如 192.168.1.0/24。");
 return (max==32?"IP-CIDR,":"IP-CIDR6,")+ip+"/"+bits;
 }
 v=new System.Globalization.IdnMapping{UseStd3AsciiRules=true}.GetAscii(v.TrimEnd('.')).ToLowerInvariant();
 if(Uri.CheckHostName(v)!=UriHostNameType.Dns||IPAddress.TryParse(v,out ip)||v=="unused.m78flow.invalid")throw new Exception("请输入域名，无需协议、路径或端口。");
 return (kind==1?"DOMAIN,":"DOMAIN-SUFFIX,")+v;
 }
 void Manage(){
 using(var f=new Form{Text="手动规则  /  MFlow",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(780,488),Font=Font,BackColor=BackColor,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
 var types=new[]{"进程名","精确域名","域名及子域名","IP 或网段","模糊域名匹配"};
 var kind=new ComboBox{Left=20,Top=57,Width=148,DropDownStyle=ComboBoxStyle.DropDownList};
 kind.Items.AddRange(types);
 var input=new TextBox{Left=180,Top=57,Width=322};
 var routeBox=new ComboBox{Left=514,Top=57,Width=120,DropDownStyle=ComboBoxStyle.DropDownList};
 routeBox.Items.AddRange(new[]{"直连","上游代理"});routeBox.SelectedIndex=0;
 var save=new Button{Text="添加规则",Left=646,Top=52,Width=114,Height=38,FlatStyle=FlatStyle.Flat,BackColor=blue,ForeColor=Color.White};
 var list=new ListBox{Left=20,Top=159,Width=740,Height=248,HorizontalScrollbar=true,ItemHeight=26,IntegralHeight=false};
 f.Controls.AddRange(new Control[]{kind,input,routeBox,save,list});
 Caption(f,"添加分流规则",20,10,300,34,13,ink,true);
 var tip=Caption(f,"",20,91,740,26,9,muted,false);
 Caption(f,"已保存的规则    ·    目标优先于进程，同类重叠时直连优先。新连接生效。",20,124,740,30,10,ink,false);
 kind.SelectedIndexChanged+=(s,e)=>{tip.Text=new[]{"示例   DingTalk.exe，也可以粘贴程序完整路径","示例   api.example.com，仅匹配该域名","示例   example.com，包含主域名和所有子域名，无需填写 *.","示例   192.168.1.5、192.168.1.0/24 或 IPv6 地址","示例   openai 匹配 api.openai.com 和 openai.org，不区分英文大小写，无需星号。"}[kind.SelectedIndex];};
 kind.SelectedIndex=0;
 var keys=new List<string>();
 Action refresh=()=>{list.Items.Clear();keys.Clear();foreach(string g in groups)foreach(string k in Entries(g)){
 int t=k.StartsWith("PROCESS-")?0:k.StartsWith("DOMAIN,")?1:k.StartsWith("DOMAIN-SUFFIX,")?2:k.StartsWith("DOMAIN-KEYWORD,")?4:3;
 keys.Add(k);list.Items.Add((g.EndsWith("Proxy")?"代理     ":"直连     ")+types[t]+"      "+k.Substring(k.IndexOf(',')+1));
 }};
 refresh();
 save.Click+=(s,e)=>{try{
 string key=ManualKey(kind.SelectedIndex,input.Text);
 int old=Mode(key),next=routeBox.SelectedIndex;
 if(old!=2&&old!=next&&MessageBox.Show(f,"已有相反出口的规则，是否替换？","修改出口",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 if(old!=next)Change(key,next);
 refresh();list.SelectedIndex=keys.FindIndex(k=>k.Equals(key,StringComparison.OrdinalIgnoreCase));
 input.Clear();tip.Text=old==next?"相同规则已存在，已定位到该项。":"已保存。新连接将应用最新规则。";
 }catch(Exception ex){MessageBox.Show(f,ex.Message,"添加规则");}};
 input.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;save.PerformClick();}};
 for(int i=0;i<4;i++){
 int mode=i;
 var b=new Button{Text=new[]{"设为直连","设为代理","删除规则","打开默认配置"}[i],Left=20+i*188,Top=425,Width=176,Height=40};
 f.Controls.Add(b);
 b.Click+=(s,e)=>{try{
 if(mode==3){Process.Start("notepad.exe","\""+Path.Combine(home,"rules.yaml")+"\"");return;}
 if(list.SelectedIndex<0)return;
 Change(keys[list.SelectedIndex],mode);refresh();
 }catch(Exception ex){MessageBox.Show(ex.Message);}};
 }
 f.ShowDialog(this);
 }
 }
}


