#include <cstdio>
#include <cmath>
#include <algorithm>
extern "C" {
void* mud_create();void mud_destroy(void*);
void* bike_create(float,float,float,float);void bike_destroy(void*);
int bike_run(void*,void*,float,float*,void*,int,float*);
}
int main(){
for(int k:{1,3})for(int mod:{0,64,128,256}){
 auto g=mud_create();auto b=bike_create(0,0,0,0);
 float in[10]={},a[25]={};int nodes[6144];
 float peak=0,slip=0,roll=0,travel=0,lo=0;
 for(int j=0;j<1100;j++){
  bool soft=k==3&&j>=540;
  in[0]=j<540||((k==1||k==3)&&j<840)?1:0;
  in[1]=k==2&&j>=540&&j<650?.52:0;in[2]=soft?.94:.02;
  in[3]=(soft?0:8)+(k==0&&j>=540?4:0)+(k==1&&j>=540&&j<840?2:0);
 if(j>=540){if(mod==256)in[0]=.55;else in[3]+=mod;}
  in[4]=k==4&&j>=540&&j<590?.10*sin((j-540)*3.14159/50):0;
  int n=bike_run(b,g,1.f/180,in,nodes,2048,a);
  if(n<0||!std::isfinite(a[2]))return 1;
  if(j>=540){
   peak=std::max(peak,a[7]);roll=std::max(roll,std::abs(a[8]));slip=std::max(slip,std::abs(a[15]-a[4]));travel=std::max(travel,a[12]);lo=std::min(lo,a[12]);
  }
  if(j==539||j==839||j==1099)printf("%d %d v%.2f pitch%.2f peak%.2f roll%.2f slip%.1f fork %.3f/%.3f\n",k*1000+mod,j,a[4],a[7],peak,roll,slip,lo,travel);
 }
 bike_destroy(b);mud_destroy(g);
}}
