using System;
namespace PicoFace {
 [Serializable] public class Tuning {
  public float left,right,jaw;
  public const float L=.60f,R=.67f,J=1.8f;
  public static Tuning Default(){return new Tuning{left=L,right=R,jaw=J};}
  public bool Valid(){return left>=.35f&&left<=.95f&&right>=.35f&&right<=.95f&&jaw>=1&&jaw<=3;}
 }
 public class Calibration {
  public int step; // 0 idle, 1..4 pose, 5 review, 6 reset
  public bool ready;
  int count;
  float l,r,j,baselineL,baselineR,lowL,lowR,lowJ;
  public Tuning draft;
  static readonly string[] prompts={"","1/4   Relax, eyes open","2/4   Close LEFT eye only","3/4   Close RIGHT eye only","4/4   Open mouth wide","Review","Restore defaults?"};
  public string Prompt(){return prompts[step];}
  public string First(){return step==0?"Calibrate Face":step==6?"Confirm Reset":step==5?"Save":ready?"Next":"Hold pose";}
  public string Second(){return step==0?"Reset Default":"Cancel";}
  public void Cancel(){step=0;ready=false;draft=null;Clear();}
  public void Reset(){Cancel();draft=Tuning.Default();step=6;}
  void Clear(){count=0;l=r=j=0;}
  public void Next(){
   if(step==0){Cancel();draft=new Tuning();step=1;}
   else if(step<=4&&ready){step++;ready=false;Clear();}
  }
  public void Sample(float a,float b,float c){
   if(step<1||step>4||ready)return;
   bool good=step==1?a<.36f&&b<.36f&&c<.20f:
    step==2?a>=Math.Max(.40f,baselineL+.2f)&&a-b>.13f:
    step==3?b>=Math.Max(.40f,baselineR+.2f)&&b-a>.13f:c>.32f;
   if(!good){Clear();return;}
   if(count==0){lowL=a;lowR=b;lowJ=c;}
   if((step<=2&&Math.Abs(a-lowL)>.16f)||(step==3&&Math.Abs(b-lowR)>.16f)||(step==4&&Math.Abs(c-lowJ)>.2f)){Clear();return;}
   l+=a;r+=b;j+=c;if(++count<5)return;
   ready=true;
   if(step==1){baselineL=l/count;baselineR=r/count;}
   if(step==2)draft.left=Math.Max(.35f,.87f*l/count);
   if(step==3)draft.right=Math.Max(.35f,.87f*r/count);
   if(step==4)draft.jaw=Math.Min(3f,1.1f*count/j);
  }
 }
}
