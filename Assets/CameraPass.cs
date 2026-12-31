using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public static class CameraPass {
 public static void Draw(Camera cam){
  if(GraphicsSettings.currentRenderPipeline==null){cam.Render();return;}
  RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=cam.targetTexture});
 }
}
