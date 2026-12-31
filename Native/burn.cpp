#include <cstdio>
#include <cmath>
#include <algorithm>
extern "C" {
void* mud_create();void mud_destroy(void*);
void* bike_create(float,float,float,float);void bike_destroy(void*);
int bike_run(void*,void*,float,float*,void*,int,float*);
}
int main(){
for(float wet:{.02f,.88f,.34f,.98f}){
auto ground=mud_create();auto bike=bike_create(0,0,0,0);
float in[10]={},out[25]={};int nodes[6144];
for(int j=0;j<1260;j++){
 in[0]=j>120&&j<900?1:0;in[1]=0;in[2]=wet;in[3]=(j<480||j>=900?4:0)+(wet<.1?8:wet<.4?16:0);
 in[4]=false?.065*sin((j-490)*3.14159/55):0;
 int n=bike_run(bike,ground,1.f/180,in,nodes,2048,out);
 if(j==479||j==899||j==1259)printf("%.2f %d dist %.1f %.1f z%.2f v%.2f yaw%.2f pitch%.2f lean%.2f strokes%.3f %.3f tyre%.2f loads%.0f %.0f drift%.2f\n",wet,j,out[0],out[1],out[2],hypot(out[3],out[4]),out[6],out[7],out[8],out[12],out[13],out[15],out[16],out[17],out[18]);
 if(n<0||!std::isfinite(out[0]))return 1;
}
bike_destroy(bike);mud_destroy(ground);
}}
