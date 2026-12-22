using System.Drawing;
using System;
using System.Linq;
using System.Windows.Forms;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Flow{
 public static void RunCheck(){using(var f=new Flow())f.Verify();}
 public void Verify(){
 var handle=table.Handle;
 var data=new D{{"uploadTotal",1},{"downloadTotal",2},{"connections",new[]{"Nextin.MihomoHost.exe","svchost.exe","codex.exe","DingTalk.exe"}.Select(p=>new D{{"id",p},{"metadata",new D{{"host","example.com"},{"process",p},{"destinationPort","443"}}},{"chains",new[]{"DIRECT"}},{"rule","ProcessName"},{"rulePayload",p},{"upload",1},{"download",2}}).ToArray()}};
 Render(data);
 if(table.Items.Count!=2)throw new Exception("hidden");
 table.Items[0].Selected=true;Render(data);
 if(table.SelectedItems.Count!=1)throw new Exception("selection");
 string result=Lines(table.Items.Cast<ListViewItem>());
 if(result.Split('\n').Length!=2||result.Count(c=>c=='\t')!=10||!result.Contains("ProcessName codex.exe"))throw new Exception("copy");
 showCore.Checked=true;Render(data);
 if(table.Items.Count!=4)throw new Exception("switch");
 query.Text="nextin";Render(data);
 if(table.Items.Count!=1)throw new Exception("filter");
 route.SelectedIndex=2;Render(data);if(table.Items.Count!=0)throw new Exception("route");
 route.SelectedIndex=0;query.Text="";showCore.Checked=false;Render(data);
 ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;Location=new Point(-4000,-4000);Show();
 state.Text="TUN 分流    /    7890 已监听    /    示例数据";
 data["uploadTotal"]=46587423;data["downloadTotal"]=181329118;
 data["connections"]=new[]{"codex.exe","DingTalk.exe","Weixin.exe","ChatGPT.exe","msedge.exe","Nextin.MihomoHost.exe"}.Select((p,i)=>new D{{"id",p},{"metadata",new D{{"host",new[]{"chatgpt.com","www.dingtalk.com","weixin.qq.com","cdn.oaistatic.com","www.bing.com","example.com"}[i]},{"process",p},{"destinationPort","443"}}},{"chains",new[]{i%3==0?"M78":"DIRECT"}},{"rule",i%3==0?"DomainSuffix":"ProcessName"},{"rulePayload",i==0?"chatgpt.com":i==3?"oaistatic.com":p},{"upload",44832672/(i*150+1)},{"download",1448728*(i+1)}}).ToArray();
 Render(data);Refresh();
 using(var img=new Bitmap(Width,Height)){DrawToBitmap(img,new Rectangle(0,0,Width,Height));img.Save("build\\preview.png");}
 processFilter="codex.exe";Render(data);if(table.Items.Count!=1)throw new Exception("process");
 processFilter="";SortBy(4);Render(data);if(table.Items[0].SubItems[1].Text!="codex.exe")throw new Exception("sort");
 SortBy(4);Render(data);if(table.Items[0].SubItems[1].Text!="msedge.exe")throw new Exception("asc");
 SortBy(5);Render(data);if(table.Items[0].SubItems[1].Text!="msedge.exe")throw new Exception("download");
 if(!KnownProxy("http=127.0.0.1:17891;https=127.0.0.1:17891")||KnownProxy("proxy.example.com:17891"))throw new Exception("proxy");
 InitDesktop(false);Close();if(Visible||IsDisposed||!tray.Visible)throw new Exception("tray");
 RestoreFlow();if(!Visible)throw new Exception("restore");quitting=true;Close();
 Console.WriteLine("PASS");
 try{Console.WriteLine(Latest());}catch(Exception ex){while(ex!=null){Console.WriteLine(ex.Message);ex=ex.InnerException;}Environment.ExitCode=1;}
 }
}
class VerifyUI{
 [STAThread] static void Main(){Application.EnableVisualStyles();Flow.RunCheck();}
}







