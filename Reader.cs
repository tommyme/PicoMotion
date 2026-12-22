using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.IO;
using System.Text;
using System.Threading;

class Reader {
 const string Dll="libopenvr_api_64.dll";
 [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern uint VR_InitInternal2(ref int err,int app,IntPtr info);
 [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr VR_GetGenericInterface(string name,ref int err);
 [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern void VR_ShutdownInternal();
 delegate void Poses(int origin,float predict,IntPtr poses,uint count);
 delegate int Kind(uint id);
 delegate uint Prop(uint id,int key,StringBuilder buf,uint size,ref int error);
 static Delegate Fn(IntPtr t,int i,Type type){return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(t,i*8),type);}
 static int Main(string[] args){
  try{return Run(args);}catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
 }
 static int Run(string[] args){
  var parent=Process.GetProcessById(int.Parse(args[0]));
  int err=0;VR_InitInternal2(ref err,3,IntPtr.Zero);
  if(err!=0)return err;
  IntPtr mem=Marshal.AllocHGlobal(64*80);
  try {
   // OpenVR 2.18.4 IVRSystem_026, win64 TrackedDevicePose_t stride 80.
   var t=VR_GetGenericInterface("FnTable:IVRSystem_026",ref err);
   if(err!=0 || t==IntPtr.Zero)return 2;
   var read=(Poses)Fn(t,12,typeof(Poses));var kind=(Kind)Fn(t,20,typeof(Kind));var prop=(Prop)Fn(t,28,typeof(Prop));
   var paths=new[]{"pico/tracker/Waist","pico/tracker/LeftFoot","pico/tracker/RightFoot"};
   int[] ids={-1,-1,-1,0};var buf=new StringBuilder(256);var packet=new byte[196];
   var output=Console.OpenStandardOutput();
   int count=0;
   while(!parent.HasExited){
    if(count++%90==0){
     for(int k=0;k<3;k++)ids[k]=-1;
     for(uint i=1;i<64;i++)if(kind(i)==3){
      buf.Length=0;err=0;prop(i,1036,buf,256,ref err);
      int k=Array.IndexOf(paths,buf.ToString());if(err==0 && k>=0)ids[k]=(int)i;
     }
    }
    read(1,0,mem,64);
    packet[0]=0;
    for(int j=0;j<4;j++){
     int o=ids[j]*80;
     if(o<0||Marshal.ReadByte(mem,o+76)==0||Marshal.ReadByte(mem,o+77)==0||Marshal.ReadInt32(mem,o+72)!=200)continue;
     packet[0]|=(byte)(1<<j);Marshal.Copy(IntPtr.Add(mem,o),packet,4+48*j,48);
    }
    if(args.Length>1){Console.WriteLine("mask="+packet[0]);for(int i=0;i<4;i++)Console.WriteLine("id="+ids[i]+" height="+BitConverter.ToSingle(packet,4+i*48+28));return 0;}
    output.Write(packet,0,packet.Length);
    Thread.Sleep(8);
   }
   return 0;
  } finally {Marshal.FreeHGlobal(mem);VR_ShutdownInternal();}
 }
}
