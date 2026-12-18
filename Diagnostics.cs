using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Globalization;

partial class Flow{
 [DllImport("winsqlite3.dll")] static extern int sqlite3_open_v2(byte[] file,out IntPtr db,int flags,IntPtr vfs);
 [DllImport("winsqlite3.dll")] static extern int sqlite3_close(IntPtr db);
 [DllImport("winsqlite3.dll")] static extern int sqlite3_prepare16_v2(IntPtr db,[MarshalAs(UnmanagedType.LPWStr)]string sql,int size,out IntPtr stmt,IntPtr tail);
 [DllImport("winsqlite3.dll")] static extern int sqlite3_step(IntPtr stmt);
 [DllImport("winsqlite3.dll")] static extern IntPtr sqlite3_column_text16(IntPtr stmt,int col);
 [DllImport("winsqlite3.dll")] static extern int sqlite3_finalize(IntPtr stmt);
 static string RecentErrors(){
 IntPtr db=IntPtr.Zero,stmt=IntPtr.Zero;
 try{
 var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex","logs_2.sqlite");
 if(sqlite3_open_v2(Encoding.UTF8.GetBytes(path+"\0"),out db,1,IntPtr.Zero)!=0)return "无法只读打开 Codex 日志";
 string sql=@"select cast(ts as text)||'   '||coalesce(substr(thread_id,1,8),'--------')||'   '||
 case when feedback_log_body like '%tls handshake eof%' then 'TLS 握手提前结束'
 when target like '%responses_retry' then '会话重试'
 when target like '%responses_websocket' then 'WebSocket 连接失败'
 when feedback_log_body like '%falling back to HTTP%' then '切换到 HTTP'
 else '请求发送失败' end
 from logs where ts>=strftime('%s','now')-3600 and level in ('WARN','ERROR') and
 (target like '%responses_retry' or (target like '%responses_websocket' and feedback_log_body like '%failed to connect%')
 or feedback_log_body like '%tls handshake eof%' or feedback_log_body like '%falling back to HTTP%' or
 (target='codex_http_client::client' and feedback_log_body like '%error sending request%/codex/responses%'))
 order by id desc limit 30";
 if(sqlite3_prepare16_v2(db,sql,-1,out stmt,IntPtr.Zero)!=0)return "日志结构不兼容";
 var b=new StringBuilder();int rc;
 while((rc=sqlite3_step(stmt))==100){
 string line=Marshal.PtrToStringUni(sqlite3_column_text16(stmt,0));
 if(String.IsNullOrEmpty(line))return "日志时间不可读";
 int split=line.IndexOf(' ');
 b.AppendLine(new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(long.Parse(line.Substring(0,split))).ToLocalTime().ToString("HH:mm:ss")+line.Substring(split));
 }
 if(rc!=101)return "日志暂时不可读";
 return b.Length==0?"近一小时未查到匹配的错误":b.ToString();
 }catch(Exception ex){return ex.Message;}
 finally{if(stmt!=IntPtr.Zero)sqlite3_finalize(stmt);if(db!=IntPtr.Zero)sqlite3_close(db);}
 }
 static string Probe(int port,Profile profile=null){
 string label=profile==null?"MFlow  "+port:profile.Name+"  "+port;
 var p0=profile??new Profile{Port=port};if(profile!=null)p0.Validate();
 string url=(p0.Kind==2?"http://":"socks5h://")+(p0.Host.Contains(":")?"["+p0.Host+"]":p0.Host)+":"+port;
 try{
 var p=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"curl.exe"),
 "-q -s -I --max-time 10 --config - --proxy "+url+" --noproxy \"\" -o NUL -w \"%{http_code} %{time_appconnect} %{time_total}\" https://chatgpt.com/backend-api/codex/responses"){
 UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardInput=true};
 using(var child=Process.Start(p)){
 using(var writer=new StreamWriter(child.StandardInput.BaseStream,new UTF8Encoding(false))){
 if(p0.User!="")writer.WriteLine("proxy-user = "+new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(p0.User+":"+p0.Password));}
 if(!child.WaitForExit(12000)){child.Kill();return label+"    探测超时";}
 string[] a=child.StandardOutput.ReadToEnd().Trim().Split(' ');
 int n=child.ExitCode;
 if(n!=0)return label+"    "+(n==28?"请求超时":n==35?"TLS 握手失败":n==7?"端口无法连接":n==97?"代理协商失败":"探测失败")+"  (curl "+n+")";
 double t=Double.Parse(a[1],CultureInfo.InvariantCulture);
 return label+"    建连 "+t.ToString("0.00")+" 秒    总计 "+Double.Parse(a[2],CultureInfo.InvariantCulture).ToString("0.00")+" 秒    HTTP "+a[0]+(t>=3?"    建连较慢":"");
 }
 }catch(Exception ex){return label+"    "+ex.Message;}
 }
 Form diagnostic;
 void Diagnose(){
 if(diagnostic!=null&&!diagnostic.IsDisposed){diagnostic.Activate();return;}
 var f=diagnostic=new Form{Text="Codex  /  连接诊断",ClientSize=new Size(800,565),Font=Font,StartPosition=FormStartPosition.CenterParent,BackColor=BackColor,FormBorderStyle=FormBorderStyle.FixedSingle,MaximizeBox=false};
 var run=new Button{Text="检测两条路径",Left=20,Top=15,Width=150,Height=36};
 var repeat=new CheckBox{Text="每 60 秒检测",Left=190,Top=20,Width=165,Height=28};
 var copy=new Button{Text="复制报告",Left=625,Top=15,Width=150,Height=36};
 var note=new Label{Text="建连耗时包含代理协商与 TLS。HTTP 405 表示服务器已响应，未验证实际会话或 WebSocket。",Left=20,Top=63,Width=765,Height=28};
 var history=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Left=20,Top=92,Width=755,Height=170,BackColor=Color.White};
 var title=new Label{Text="近一小时的 Codex 错误    /    时间、会话 ID 前八位、事件    /    最近 30 条",Left=20,Top=279,Width=755,Height=28};
 var events=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Left=20,Top=310,Width=755,Height=180,BackColor=Color.White};
 var view=new Button{Text="查看 Codex 连接",Left=20,Top=505,Width=175,Height=37};
 var info=new Label{Left=210,Top=514,Width=570,Text="在主列表右键断开单条连接。应用可能重试，正在执行的任务可能中断。"};
 f.Controls.AddRange(new Control[]{run,repeat,copy,note,history,title,events,view,info});
 var clock=new Timer{Interval=60000};
 Action sample=async ()=>{
 if(!run.Enabled)return;
 run.Enabled=false;run.Text="检测中…";
 string stamp=DateTime.Now.ToString("HH:mm:ss");
 var current=upstream;var a=Task.Run(()=>Probe(current.Port,current));
 var b=Task.Run(()=>Probe(17891));
 var log=Task.Run(()=>RecentErrors());
 await Task.WhenAll(a,b,log);
 if(f.IsDisposed)return;
 history.Text=String.Join("\r\n",new[]{stamp+"    "+a.Result,stamp+"    "+b.Result}.Concat(history.Lines).Take(60));
 events.Text=log.Result;run.Text="检测两条路径";run.Enabled=true;
 };
 run.Click+=(s,e)=>sample();clock.Tick+=(s,e)=>sample();
 repeat.CheckedChanged+=(s,e)=>clock.Enabled=repeat.Checked;
 f.FormClosed+=(s,e)=>clock.Dispose();
 copy.Click+=(s,e)=>CopyText(history.Text+"\r\n"+title.Text+"\r\n"+events.Text);
 view.Click+=(s,e)=>{query.Text="codex";f.Close();Read();};
 f.Shown+=(s,e)=>sample();f.Show(this);
 }
}





