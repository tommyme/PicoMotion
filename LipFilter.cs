using System;
namespace PicoFace {
 internal static class LipFilter {
  // Only mouth/jaw shapes. Blink, gaze, calibration and body inputs use the original data.
  internal static bool Applies(string name){
   return name.StartsWith("Mouth",StringComparison.Ordinal)||name.StartsWith("Jaw",StringComparison.Ordinal);
  }
  internal static float Step(float current,float target,float quiet,float fast){
   float delta=target-current, a=Math.Abs(delta);
   // Limit small reversals but don't trap a nearly closed mouth above zero.
   if(target<=.001f||target>=.999f){
    float v=current+fast*delta;
    return Math.Abs(target-v)<.001f?target:v;
   }
   if(a<=.005f)return current;
   float u=Math.Min(1f,Math.Max(0f,(a-.018f)/.078f));
   u=u*u*(3-2*u);
   return current+(quiet+(fast-quiet)*u)*delta;
  }
 }
}
