#include "chrono/physics/ChSystemSMC.h"
#include "chrono/physics/ChBodyEasy.h"
#include "chrono_vehicle/terrain/SCMTerrain.h"
#include <algorithm>
#include <cmath>
using namespace chrono;
using namespace chrono::vehicle;
struct Cell {int x,y;float height;};
struct Rig {
 ChSystemSMC sys;
 std::shared_ptr<ChBody> wheels[2];
 std::unique_ptr<SCMTerrain> bed;
 double sink[2]={.025,.035};
 Rig(){
  sys.SetCollisionSystemType(ChCollisionSystem::Type::BULLET);
  sys.SetGravitationalAcceleration(VNULL);
  bed=std::make_unique<SCMTerrain>(&sys,false);
  bed->SetCosimulationMode(true);
  bed->EnableBulldozing(true);
  bed->SetBulldozingParameters(34,1.08,2,4);
  bed->SetTestHeight(.27);
  for(int i=0;i<2;i++){
   auto wheel=chrono_types::make_shared<ChBodyEasyCylinder>(ChAxis::X,.29,i?.19:.14,1000,false,true,chrono_types::make_shared<ChContactMaterialSMC>());
   sys.AddBody(wheel); wheels[i]=wheel;
   bed->AddMovingPatch(wheel,VNULL,ChVector3d(.38,.77,.75));
  }
  bed->Initialize(160,160,.05);
 }
 int step(double dt,float x,float y,float fx,float fy,float vx,float vy,float spin,float mud,Cell* nodes,int capacity,float* result){
  double softness=std::clamp(double(mud),0.,1.);
  double stiffness=48000+610000*pow(1-softness,2);
  bed->SetSoilParameters(stiffness,220,1.05,900,36-20*softness,.025,2e6,900);
  double speed=vx*fx+vy*fy;
  double slip=std::min(1.,std::abs(spin-speed)/10);
  for(int i=0;i<2;i++){
   double d=i?-.59:.59;
   auto wheel=wheels[i];
   wheel->SetPos({x+d*fx,y+d*fy,.29-sink[i]});
   wheel->SetRot(QuatFromAngleZ(-atan2(fx,fy)));
   wheel->SetPosDt({vx,vy,0});
   wheel->SetAngVelParent(ChVector3d(-fy,fx,0)*((i?spin:speed)/.29));
  }
  sys.DoStepDynamics(dt);
  for(int i=0;i<2;i++){
   ChVector3d force(0,0,0),torque;
   bed->GetContactForceBody(wheels[i],force,torque);
   double load=i?920+340*slip:680;
   sink[i]=std::clamp(sink[i]+dt*std::clamp((load-force.z())*.00042,-.45,.32),.004,.225);
   result[i*3]=force.x()*fx+force.y()*fy;
   result[i*3+1]=force.z();result[i*3+2]=sink[i];
  }
  int n=0;
  for(const auto& item:bed->GetModifiedNodes()){
   if(n==capacity)break;
   nodes[n++]={item.first.x(),item.first.y(),float(item.second)};
  }
  return n;
 }
};
extern "C" {
void* mud_create(){try{return new Rig;}catch(...){return nullptr;}}
void mud_destroy(void* p){delete static_cast<Rig*>(p);}
int mud_step(void* p,float dt,float x,float y,float fx,float fy,float vx,float vy,float spin,float mud,Cell* nodes,int capacity,float* result){
 try{return static_cast<Rig*>(p)->step(dt,x,y,fx,fy,vx,vy,spin,mud,nodes,capacity,result);}catch(...){return -1;}
}
}
#include "Bike.inc"
