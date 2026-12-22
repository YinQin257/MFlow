using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
using System.Net;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
[assembly:System.Reflection.AssemblyVersion("5.1.0.0")]
partial class Flow{
 ComboBox processes=new ComboBox();
 string processFilter="";
 int sortColumn=-1;
 bool descending=true,quitting,checking;
 NotifyIcon tray;
 const string internet=@"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
 [DllImport("wininet.dll")] static extern bool InternetSetOption(IntPtr h,int opt,IntPtr data,int size);
 bool KnownProxy(string server){
 var parts=server.Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries);
 return parts.Length>0&&parts.All(x=>{
 var endpoint=x.Split('=').Last().Trim();
 Uri u;
 return Uri.TryCreate(endpoint.Contains("://")?endpoint:"http://"+endpoint,UriKind.Absolute,out u)&&u.IsLoopback&&(u.Port==17891||(upstream.Local()&&u.Port==upstream.Port));
 });
 }
 void ClearProxy(bool ask){
 if(testing||!SystemProxy())return;
 using(var k=Registry.CurrentUser.OpenSubKey(internet,true)){
 var server=Convert.ToString(k.GetValue("ProxyServer",""));
 if(!KnownProxy(server)){
 if(!ask)return;
 if(MessageBox.Show(this,"Windows 正在使用其他手动代理。关闭手动代理并启动 TUN？地址会保留，退出时不会自动重新开启。","MFlow",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)throw new OperationCanceledException("已保留系统代理。");
 }
 if(server!=Convert.ToString(k.GetValue("ProxyServer","")))throw new Exception("代理地址已变化，请重试。");
 k.SetValue("ProxyEnable",0,RegistryValueKind.DWord);
 InternetSetOption(IntPtr.Zero,39,IntPtr.Zero,0);InternetSetOption(IntPtr.Zero,37,IntPtr.Zero,0);
 }
 }
 void ProcessChoices(SortedSet<string> names){
 if(processes.DroppedDown)return;
 if(processFilter!="")names.Add(processFilter);
 var items=new[]{"全部进程"}.Concat(names).ToArray();
 if(processes.Items.Cast<string>().SequenceEqual(items))return;
 processes.BeginUpdate();processes.Items.Clear();processes.Items.AddRange(items);
 processes.SelectedIndex=processFilter==""?0:Array.FindIndex(items,s=>String.Equals(s,processFilter,StringComparison.OrdinalIgnoreCase));processes.EndUpdate();
 }
 void SortBy(int col){
 if(col<4)return;
 descending=sortColumn!=col||!descending;sortColumn=col;
 for(int i=4;i<=5;i++)table.Columns[i].Text=(i==4?"上传":"下载")+(col==i?(descending?" ▼":" ▲"):"");
 }
 void InitFilters(){
 processes.DropDownStyle=ComboBoxStyle.DropDownList;processes.SetBounds(459,249,188,30);processes.DropDownWidth=260;
 Controls.Add(processes);ProcessChoices(new SortedSet<string>());
 processes.SelectionChangeCommitted+=(s,e)=>{processFilter=processes.SelectedIndex<=0?"":processes.Text;RefreshRows();};
 table.ColumnClick+=(s,e)=>{SortBy(e.Column);RefreshRows();if(table.Items.Count>0)table.TopItem=table.Items[0];};
 }
 void RefreshRows(){try{Read();}catch(Exception ex){state.Text=ex.Message;}}
 void RestoreFlow(){Show();WindowState=FormWindowState.Normal;Activate();RefreshRows();}
 void InitDesktop(bool resume){
 var menu=new ContextMenuStrip();
 menu.Items.Add("打开 MFlow",null,(s,e)=>RestoreFlow());
 menu.Items.Add("检查更新",null,(s,e)=>{RestoreFlow();Updates(true);});
 menu.Items.Add("退出并停止分流",null,(s,e)=>{quitting=true;Close();});
 tray=new NotifyIcon{Icon=Icon,Text="MFlow 5.1",ContextMenuStrip=menu,Visible=true};
 tray.DoubleClick+=(s,e)=>RestoreFlow();
 FormClosing+=(s,e)=>{
 if(!quitting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();return;}
 tray.Visible=false;tray.Dispose();menu.Dispose();
 };
 var clock=new Timer{Interval=86400000};clock.Tick+=(s,e)=>Updates(false);clock.Start();
 Shown+=(s,e)=>{if(resume)try{Start(true);Read();}catch(Exception ex){MessageBox.Show(ex.Message);}Updates(false);};
 }
 static Version Latest(){
 ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
 var req=(HttpWebRequest)WebRequest.Create("https://api.github.com/repos/YinQin257/MFlow/releases/latest");
 req.UserAgent="MFlow/5.1";req.Timeout=10000;req.ReadWriteTimeout=10000;
 using(var response=req.GetResponse())using(var reader=new StreamReader(response.GetResponseStream())){
 var d=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(reader.ReadToEnd());
 return Version.Parse(((string)d["tag_name"]).TrimStart('v','V'));
 }}
 async void Updates(bool manual){
 if(checking)return;checking=true;
 try{
 Version latest=await Task.Run(()=>Latest());
 if(IsDisposed||quitting)return;
 if(latest>new Version(5,1,0)){
 if(!Visible){tray.ShowBalloonTip(8000,"MFlow "+latest,"发现新版本，请从托盘菜单检查更新。",ToolTipIcon.Info);return;}
 if(MessageBox.Show(this,"发现 MFlow "+latest+"，打开 GitHub 正式版下载页？","检查更新",MessageBoxButtons.YesNo)==DialogResult.Yes)
 Process.Start(new ProcessStartInfo("https://github.com/YinQin257/MFlow/releases/latest"){UseShellExecute=true});
 }else if(manual)MessageBox.Show(this,"当前版本 5.1.0，无可用更新。","MFlow");
 }catch(Exception ex){if(manual&&!IsDisposed)MessageBox.Show(ex.Message,"检查更新失败");}finally{checking=false;}
 }
}

