using System;
using PicoFace;
class LipTest {
 static void Assert(bool test){if(!test)throw new Exception("Lip filter test failed");}
 static void Main(){
  Assert(LipFilter.Applies("MouthSmileLeft")&&LipFilter.Applies("JawOpen")&&!LipFilter.Applies("EyeBlinkRight")&&!LipFilter.Applies("BrowInnerUp"));
  foreach(int fps in new[]{60,72,90,120}){
   float f=1-(float)Math.Exp(-45.0/fps),q=1-(float)Math.Exp(-10.0/fps);
   float prior=.2f,after=.2f;
   double err=0,refErr=0;
   for(int i=0;i<fps*4;i++){
    float target=.2f+.018f*(float)Math.Sin(i*2*Math.PI*10/fps);
    after=LipFilter.Step(after,target,q,f);prior+=f*(target-prior);
    refErr+=Math.Pow(prior-.2f,2);err+=Math.Pow(after-.2f,2);
   }
   Assert(err<refErr*.30);
   int step=0;prior=after=0;
   while(after<.675f&&step<fps){
    after=LipFilter.Step(after,.75f,q,f);prior+=f*(.75f-prior);step++;
   }
   Assert(Math.Abs(after-prior)<.02f&&step*1000/fps<85);
   for(int i=0;i<fps;i++)after=LipFilter.Step(after,0,q,f);
   Assert(after==0);
   Console.WriteLine("{0}Hz simulated 10Hz jitter RMS reduced {1:P0}, large movement reaches 90% in {2:F1} ms, closes to zero",fps,1-Math.Sqrt(err/refErr),1000.0*step/fps);
  }
 }
}
