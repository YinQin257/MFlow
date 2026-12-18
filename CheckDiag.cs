using System;
partial class Flow{
 public static void ProbeCheck(){
 Console.WriteLine(RecentErrors());
 System.Threading.Tasks.Parallel.Invoke(()=>Console.WriteLine(Probe(7890)),()=>Console.WriteLine(Probe(17891)));
 }
}
class CheckDiag{[STAThread] static void Main(){Flow.RunCheck();Flow.ProbeCheck();}}

