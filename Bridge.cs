using System;
using System.IO;
using System.Threading;
using System.Reflection;
using System.Diagnostics;
using HarmonyLib;
using UnityEngine;
using IPA;
using Debug=UnityEngine.Debug;

namespace PicoMotion {
using PicoLegs;
[Plugin(RuntimeOptions.SingleStartInit)]
public class Entry {
 [OnStart] public void Start(){
  try{
   try{PicoFace.Entry.Start();}catch(Exception e){Debug.LogWarning("[PicoFace] "+e);}
   Bridge.Install();
   try{BodyFeature.Register();}catch(Exception e){Debug.LogWarning("[PicoLegs] "+e);}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"--pico-legs-check")>=0){
    var go=new GameObject("PicoLegsCheck");UnityEngine.Object.DontDestroyOnLoad(go);go.AddComponent<LegCheck.Measure>();
   }
  }catch(Exception ex){Debug.LogError("[PicoLegs] "+ex);}
 }
 [OnExit] public void Exit(){Bridge.Stop();PicoFace.Entry.Stop();}
}
}
namespace PicoLegs {
public static class Bridge {
 static readonly object gate=new object();
 static readonly byte[] last=new byte[196];
 static readonly float[] data=new float[48];
 static long stamp;
 static volatile bool exit;
 static int mask,usingBridge;
 static volatile bool want;
 static bool launched,native;
 static float missing=-1,lastNeed;
 static int lastFrame=-1;
 static long begin;
 internal static bool check=Array.IndexOf(Environment.GetCommandLineArgs(),"--pico-legs-check")>=0;
 internal static bool forceFallback;
 static readonly long[] costs=new long[300];
 static int used;static double since;
 static void Finish(){
  if(!check)return;
  costs[used++]=Stopwatch.GetTimestamp()-begin;
  if(used<costs.Length)return;
  double now=Time.realtimeSinceStartupAsDouble;Array.Sort(costs);
  double sum=0;foreach(long t in costs)sum+=t;
  double us=1e6/Stopwatch.Frequency;
  Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture,"[PicoPerf] {0} fps={1:F2} avgUs={2:F2} p95Us={3:F2} maxUs={4:F2}",native?"BD":mask==0?"none":"Steam",used/(now-since),sum*us/used,costs[284]*us,costs[299]*us));
  used=0;since=now;
 }
 static MethodInfo update,read,write,getTransform;
 static readonly object[] yes={true};
 internal static readonly Transform[] nodes=new Transform[4];
 internal static bool Active=>native&&usingBridge==7&&BodyFeature.knees;
 internal static int Driven=>usingBridge;
 internal static string Source=>mask==0?"Waiting":native?"PICO XR":"SteamVR";
 static object current;
 static string exe;
 static Quaternion yaw=Quaternion.identity;
 static Vector3 offset;
 static bool aligned;
 static int frames;
 const string Id="local.pico.legs";
 public static void Install(){
  var rig=AccessTools.TypeByName("CustomAvatar.Tracking.TrackingRig");
  var generic=AccessTools.TypeByName("CustomAvatar.Tracking.GenericNode");
  var use=AccessTools.TypeByName("CustomAvatar.Tracking.DeviceUse");
  if(rig==null||generic==null||use==null||Convert.ToInt32(Enum.Parse(use,"Waist"))!=3||Convert.ToInt32(Enum.Parse(use,"LeftFoot"))!=4||Convert.ToInt32(Enum.Parse(use,"RightFoot"))!=5)throw new Exception("Unsupported CustomAvatar API");
  exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"UserData","PicoLegs","PoseReader.exe");
  
  read=AccessTools.PropertyGetter(generic,"isTracking");write=AccessTools.PropertySetter(generic,"isTracking");
  getTransform=AccessTools.PropertyGetter(generic,"transform");
  update=AccessTools.Method(rig,"UpdateNodeStates");
  if(read==null||write==null||getTransform==null||update==null)throw new MissingMethodException();
  var h=new Harmony(Id);
  try{
   h.Patch(AccessTools.Method(rig,"UpdateNodeState",new[]{generic,use}),postfix:new HarmonyMethod(typeof(Bridge),"State"));
   h.Patch(AccessTools.Method(rig,"UpdateTransform"),postfix:new HarmonyMethod(typeof(Bridge),"Apply"));
   h.Patch(AccessTools.Method(rig,"Update"),prefix:new HarmonyMethod(typeof(Bridge),"Frame"));
  }catch{h.UnpatchSelf();throw;}
  
  try{h.Patch(AccessTools.Method(AccessTools.TypeByName("CustomAvatar.Avatar.AvatarIK"),"OnPreUpdate"),postfix:new HarmonyMethod(typeof(Knees),"Before"));}catch(Exception e){Debug.LogWarning("[PicoLegs] knees unavailable "+e);}
  Debug.Log("[PicoLegs] Ready. Native tracking has priority.");
 }
 public static void Stop(){exit=true;}
 static void Pump(){
  var pid=Process.GetCurrentProcess().Id.ToString();
  var buf=new byte[196];
  while(!exit){
   try{
    if(!want){Thread.Sleep(250);continue;}
    var servers=Process.GetProcessesByName("vrcompositor");foreach(var server in servers)server.Dispose();if(servers.Length==0){Thread.Sleep(2500);continue;}
    var start=new ProcessStartInfo(exe,pid){WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
    using(var child=Process.Start(start))
    using(var s=child.StandardOutput.BaseStream){
     while(!exit && want){
      int n=0;
      while(n<buf.Length){int r=s.Read(buf,n,buf.Length-n);if(r==0)throw new EndOfStreamException();n+=r;}
      lock(gate){Buffer.BlockCopy(buf,0,last,0,buf.Length);stamp=Stopwatch.GetTimestamp();}
     }
    }
   }catch(Exception){if(!exit)Thread.Sleep(3000);}
  }
 }
 static int Slot(int use){return use==0?3:use-3;}
 public static void State(object __0,int __1){
  int j=Slot(__1);if(j<0||j>3)return;
  nodes[j]=(Transform)getTransform.Invoke(__0,null);
  if(j==3)return;
  int bit=1<<j;
  usingBridge&=~bit;
  if((mask&bit)!=0 && !(bool)read.Invoke(__0,null)){
   write.Invoke(__0,yes);usingBridge|=bit;
  }
 }
 public static void Frame(object __instance){
  if(check)begin=Stopwatch.GetTimestamp();
  if(lastFrame==Time.frameCount)return;
  lastFrame=Time.frameCount;
  float now=Time.realtimeSinceStartup;
  int next=forceFallback?0:BodyFeature.Poll(now);
  bool bd=next==7;
  if(bd){
   missing=-1;
   if(want&&now-lastNeed>1)want=false;
  }else{
   if(missing<0)missing=now;
   if(now-missing>1.2f){
    lastNeed=now;want=true;
    if(!launched){
     launched=true;
     new Thread(Pump){IsBackground=true,Name="PicoLegs.OpenVR"}.Start();
    }
   }
  int partial=next;
  lock(gate){
   next=stamp!=0 && Stopwatch.GetTimestamp()-stamp<Stopwatch.Frequency/5?last[0]:0;
   if(next!=0)Buffer.BlockCopy(last,4,data,0,192);
  }
  if((next&8)==0 || (next&7)==0)next=0;
  for(int j=0;j<4;j++)if((next&(1<<j))!=0){
   for(int i=j*12;i<(j+1)*12;i++)if(!(Math.Abs(data[i])<100f)){next&=~(1<<j);break;}
  }
  if((next&8)==0 || (next&7)==0)next=0;
  if(partial!=0 && ((next&7)|partial)!= (next&7)){next=partial;bd=true;}
  }
  if(current!=__instance || mask!=next || native!=bd){
   native=bd;aligned=false;used=0;since=Time.realtimeSinceStartupAsDouble;
   if(current!=__instance || mask==0){aligned=false;yaw=Quaternion.identity;offset=Vector3.zero;frames=0;}
   mask=next;current=__instance;usingBridge=0;
   update.Invoke(__instance,null);
   Debug.Log("[PicoLegs] source="+(native?"PICO-BD":mask==0?"waiting":"SteamVR")+" mask="+mask+" driven="+usingBridge);
  }
 }
 static Vector3 Pos(int i)=>new Vector3(data[i+3],data[i+7],-data[i+11]);
 static Quaternion Rot(int i)=>Quaternion.LookRotation(new Vector3(-data[i+2],-data[i+6],data[i+10]),new Vector3(data[i+1],data[i+5],-data[i+9]));
 public static void Apply(int __0){
  try{ApplyNode(__0);}finally{if(__0==5 && check)Finish();}
 }
 static void ApplyNode(int __0){
  if(usingBridge==0)return;
  if(native){int n=__0-3;if(n>=0&&n<3&&(usingBridge&(1<<n))!=0&&nodes[n]){var pose=BodyFeature.points[n];nodes[n].SetLocalPositionAndRotation(pose.position,pose.rotation);}return;}
  if(__0==0){
   var head=nodes[3];
   if(!head||head.localPosition.sqrMagnitude<.001f)return;
   if(aligned && (++frames%45)!=0)return;
   var a=Rot(36)*Vector3.forward;var b=head.localRotation*Vector3.forward;a.y=b.y=0;
   if(a.sqrMagnitude<.1f||b.sqrMagnitude<.1f)return;
   float angle=Vector3.SignedAngle(a,b,Vector3.up);
   if(aligned && Mathf.Abs(Mathf.DeltaAngle(yaw.eulerAngles.y,angle))<12 && (head.localPosition-yaw*Pos(36)-offset).sqrMagnitude<.04f)return;
   yaw=Quaternion.Euler(0,Mathf.Abs(angle)<4?0:angle,0);
   offset=head.localPosition-yaw*Pos(36);if(offset.sqrMagnitude<.0064f)offset=Vector3.zero;
   aligned=true;
   Debug.Log("[PicoLegs] alignment yaw="+yaw.eulerAngles.y+" offset="+offset);
   return;
  }
  int j=Slot(__0);if(j<0||j>2||(usingBridge&(1<<j))==0||!nodes[j])return;
  nodes[j].SetLocalPositionAndRotation(yaw*Pos(j*12)+offset,yaw*Rot(j*12));
 }
}
}

