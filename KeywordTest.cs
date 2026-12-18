using System;
using System.IO;
using System.Text;
using System.Net.Sockets;
partial class Flow{
 void Expect(string host,string rule){
 using(var c=new TcpClient("127.0.0.1",17991)){
 var b=Encoding.ASCII.GetBytes("CONNECT "+host+":443 HTTP/1.1\r\nHost: "+host+":443\r\n\r\n");
 c.GetStream().Write(b,0,b.Length);
 for(int i=0;i<10;i++){
 System.Threading.Thread.Sleep(60);Read();
 foreach(System.Windows.Forms.ListViewItem r in table.Items)
 if(r.SubItems[2].Text==host+":443"&&r.SubItems[3].Text==rule){Console.WriteLine(host+" "+rule);return;}
 }
 throw new Exception(host+" failed "+rule);
 }}
 public static void CheckKeyword(){
 using(var f=new Flow()){
 f.testing=true;f.dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
 try{
 f.Start(false);string k=f.ManualKey(4," EXamp ");
 f.Change(k,1);f.Expect("example.com","RuleSet HostProxy");f.Expect("example.org","RuleSet HostProxy");
 f.Change(f.ManualKey(1,"example.com"),0);f.Expect("example.com","RuleSet HostDirect");
 f.Change(k,0);f.Stop();f.Start(false);f.Expect("example.org","RuleSet HostDirect");
 f.Change(k,2);f.Expect("example.org","Match");
 }finally{f.Stop();}
 }}
}
class KeywordTest{[STAThread] static void Main(){Flow.CheckKeyword();}}
