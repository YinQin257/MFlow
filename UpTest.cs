using System;
using System.IO;
using System.Collections.Generic;
partial class Flow{
 public static void UpTestRun(){
 using(var f=new Flow()){
 f.testing=true;f.dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
 try{
 var a=new Profile();var b=new Profile{Name="HTTP",Kind=2};
 Console.WriteLine(f.Listener(a));
 f.SaveProfiles(new List<Profile>{a,b});f.LoadProfiles();
 Console.WriteLine(Probe(a.Port,a));Console.WriteLine(Probe(b.Port,b));
 f.Start(false);
 Console.WriteLine(Probe(17991));
 f.SwitchTo(b,new List<Profile>{b,a});
 Console.WriteLine(Probe(17991));f.LoadProfiles();
 if(f.upstream.Kind!=2)throw new Exception("save");
 var auth=new Profile{Name="Local",Port=18329,Kind=2,User="sample",Password="test-only"};
 if(Environment.GetEnvironmentVariable("FLOW_TEST_AUTH")=="1"){
 f.SwitchTo(auth,new List<Profile>{auth,a});
 Console.WriteLine(Probe(auth.Port,auth));Console.WriteLine(Probe(17991));
 }
 Console.WriteLine("OK");
 }catch(Exception ex){Console.WriteLine(ex);Environment.ExitCode=1;}finally{f.Stop();}
 }}
}
class UpTest{[STAThread]static void Main(){Flow.UpTestRun();}}

