using System;
using PicoFace;
class Tests {
 static void Check(bool x){if(!x)throw new Exception("test failed");}
 static void Main(){
  var a=new Calibration();
  a.Next();a.Next();a.Next();Check(a.step==1);
  for(int i=0;i<5;i++)a.Sample(.1f,.1f,0);
  Check(a.ready);a.Next();
  for(int i=0;i<8;i++)a.Sample(.9f,.9f,0);
  Check(!a.ready);a.Next();Check(a.step==2);
  for(int i=0;i<5;i++)a.Sample(.7f,.3f,0);
  a.Next();Check(a.step==3);
  for(int i=0;i<5;i++)a.Sample(.4f,.8f,0);
  a.Next();Check(a.step==4);
  for(int i=0;i<5;i++)a.Sample(.1f,.1f,.6f);
  a.Next();Check(a.step==5&&a.draft.Valid()&&a.First()=="Save");
  a.Cancel();Check(a.draft==null&&a.step==0);
  a.Reset();Check(a.step==6&&a.draft.left==.60f&&a.draft.right==.67f&&a.draft.jaw==1.8f);
  a.Cancel();Check(a.step==0&&a.Second()=="Reset Default");Console.WriteLine("PASS");
 }
}
