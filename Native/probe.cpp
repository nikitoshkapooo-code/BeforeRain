#include <initializer_list>
#include <cstdio>
#include <cmath>
#include <chrono>
struct Cell {int x,y;float height;};
extern "C" void* mud_create();
extern "C" int mud_step(void*,float,float,float,float,float,float,float,float,float,Cell*,int,float*);
extern "C" void mud_destroy(void*);
int main(){
for(float wet: {0.1f,0.95f}){
 auto start=std::chrono::steady_clock::now();
 auto rig=mud_create();if(!rig)return 2;
 Cell grid[4096];float f[6];float minH=0,maxH=0;
 for(int k=0;k<480;k++){
  int count=mud_step(rig,1.f/120,0,1460+fmax(0,k-120)*.04f,0,1,0,k<120?0:4.8,14,wet,grid,4096,f);
  for(int j=0;j<count;j++){minH=fmin(minH,grid[j].height);maxH=fmax(maxH,grid[j].height);}
  if(k%119==0)printf("wet %.2f step %d cells %d rear %.2f N vertical %.2f N sink %.3f, min %.3f max %.3f\n",wet,k,count,f[3],f[4],f[5],minH,maxH);
 }
 mud_destroy(rig);printf("%.3f ms/step\n",std::chrono::duration<double>(std::chrono::steady_clock::now()-start).count()*1000/480);
 if(minH>=0)return 3;
}
}
