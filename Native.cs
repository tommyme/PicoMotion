using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using OpenXRFeatureManager;
namespace PicoLegs {
public sealed class ClockFeature:OpenXRFeature {}
public sealed unsafe class BodyFeature:OpenXRFeature {
 const string Ext="XR_BD_body_tracking";
 [StructLayout(LayoutKind.Sequential)] struct CreateInfo{public int type;public IntPtr next;public int set;}
 [StructLayout(LayoutKind.Sequential)] struct LocateInfo{public int type;public IntPtr next;public ulong space;public long time;}
 [StructLayout(LayoutKind.Sequential)] struct Locations{public int type;public IntPtr next;public uint all,count;public Joint* joints;}
 [StructLayout(LayoutKind.Sequential)] struct Joint{public ulong flags;public Quaternion rot;public Vector3 pos;public int padding;}
 delegate int GetProc(ulong inst,string name,out IntPtr addr);
 delegate int Create(ulong session,ref CreateInfo info,out ulong handle);
 delegate int DestroyBody(ulong handle);
 delegate int Locate(ulong handle,ref LocateInfo info,ref Locations result);
 delegate int Clock(ulong instance,ref long qpc,out long time);
 [DllImport("kernel32.dll")] static extern bool QueryPerformanceCounter(out long count);
 static Create create;static DestroyBody destroy;static Locate locate;static Clock clock;
 static ulong inst,session,handle;
 static bool running;
 static float retry;static int lastError=int.MinValue;static bool announced;static int errors;
 static readonly Joint[] joints=new Joint[24];
 internal static readonly Pose[] points=new Pose[9];
 internal static bool knees;
 internal static void Register(){
  if((OpenXRRuntime.name??"").IndexOf("PICO",StringComparison.OrdinalIgnoreCase)<0){Debug.Log("[PicoLegs] runtime "+OpenXRRuntime.name);return;}
  FeatureManager.instance.RegisterFeature(FeatureManager.CreateOpenXRFeature<ClockFeature>("local.pico.clock","PicoLegs Clock","2.1.0","local","XR_KHR_win32_convert_performance_counter_time",0,false));
  FeatureManager.instance.RegisterFeature(FeatureManager.CreateOpenXRFeature<BodyFeature>("local.pico.body","PicoLegs Body","2.1.0","local",Ext,0,false));
  Debug.Log("[PicoLegs] PICO XR features registered");
 }
 static T Resolve<T>(GetProc get,string name) where T:class{
  IntPtr ptr;if(get(inst,name,out ptr)!=0||ptr==IntPtr.Zero)throw new MissingMethodException(name);
  return Marshal.GetDelegateForFunctionPointer(ptr,typeof(T)) as T;
 }
 protected override bool OnInstanceCreate(ulong xrInstance){
  try{
   if(!OpenXRRuntime.IsExtensionEnabled(Ext))return false;
   inst=xrInstance;
   var get=(GetProc)Marshal.GetDelegateForFunctionPointer(xrGetInstanceProcAddr,typeof(GetProc));
   create=Resolve<Create>(get,"xrCreateBodyTrackerBD");destroy=Resolve<DestroyBody>(get,"xrDestroyBodyTrackerBD");
   locate=Resolve<Locate>(get,"xrLocateBodyJointsBD");clock=Resolve<Clock>(get,"xrConvertWin32PerformanceCounterToTimeKHR");
   Debug.Log("[PicoLegs] native functions ready");return true;
  }catch(Exception ex){Debug.LogWarning("[PicoLegs] "+ex);return false;}
 }
 protected override void OnSessionBegin(ulong s){session=s;running=true;retry=0;announced=false;errors=0;Debug.Log("[PicoLegs] session began");}
 static void Release(){running=false;if(handle!=0){destroy(handle);handle=0;}session=0;}
 protected override void OnSessionEnd(ulong s){Release();}
 protected override void OnSessionDestroy(ulong s){Release();}
 protected override void OnInstanceDestroy(ulong i){Release();inst=0;}
 static int Error(string stage,int result,float now){
  if(lastError!=result){Debug.LogWarning("[PicoLegs] "+stage+" result="+result);lastError=result;}
  retry=now+1;return 0;
 }
 static bool Read(int idx,int slot){
  Joint j=joints[idx];if((j.flags&3)!=3)return false;
  var v=j.pos;var q=j.rot;float norm=Quaternion.Dot(q,q);
  if(!(v.sqrMagnitude<400 && norm>.8f && norm<1.2f))return false;
  points[slot]=new Pose(new Vector3(v.x,v.y,-v.z),new Quaternion(-q.x,-q.y,q.z,q.w));return true;
 }
 internal static int Poll(float now){
  knees=false;
  if(!running||session==0||now<retry||clock==null)return 0;
  if(handle==0){
   var ci=new CreateInfo{type=1000385001,set=2};ulong h;int rc=create(session,ref ci,out h);
   if(rc!=0||h==0)return Error("create",rc,now);
   handle=h;Debug.Log("[PicoLegs] body tracker created");
  }
  var info=new LocateInfo{type=1000385002,space=GetCurrentAppSpace()};
  if(info.space==0)return 0;
  long ticks;QueryPerformanceCounter(out ticks);
  int c=clock(inst,ref ticks,out info.time);if(c!=0)return Error("clock",c,now);
  fixed(Joint* ptr=joints){
   var result=new Locations{type=1000385003,count=24,joints=ptr};
   int rc=locate(handle,ref info,ref result);
   if(rc!=0){if(++errors>=3){destroy(handle);handle=0;errors=0;}return Error("locate",rc,now);} errors=0; if(result.count<12){retry=now+.1f;return 0;}
   if(!announced){announced=true;Debug.Log("[PicoLegs] BD all="+result.all+" flags="+joints[0].flags+","+joints[10].flags+","+joints[11].flags+" heights="+joints[0].pos.y+","+joints[10].pos.y+","+joints[11].pos.y);lastError=0;}
   int mask=(Read(0,0)?1:0)|(Read(10,1)?2:0)|(Read(11,2)?4:0);
   knees=mask==7&&Read(1,3)&&Read(2,4)&&Read(4,5)&&Read(5,6)&&Read(7,7)&&Read(8,8);
   if(mask==0)retry=now+.1f;
   return mask;
  }
 }
}
}

