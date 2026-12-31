#include "chrono/physics/ChLinkLock.h"
#include "chrono/physics/ChLinkTSDA.h"
using V=ChVector3d;
using B=std::shared_ptr<ChBody>;
static double clip(double x,double m){return std::clamp(x,-m,m);}
struct Bike {
 ChSystemSMC dyn;
 B frame,hub[2];
 double patch[2]={},wind=0,barRate=0,leanTarget=0,braked=0,barShock=0;
 double rpm[2]={},steering=0,pressure=0,frontBrake=0,shift=0,lastDrive=0,balance=0,rise=0;
 B body(double mass,V p,ChQuaternion<> q,V inertia){
  auto b=chrono_types::make_shared<ChBody>();b->SetMass(mass);b->SetInertiaXX(inertia);b->SetRot(q);b->SetPos(p);dyn.AddBody(b);return b;
 }
 Bike(double x,double y,double z,double yaw){
  auto q=QuatFromAngleZ(-yaw);
  dyn.SetGravitationalAcceleration(V(0,0,-9.81));
  frame=body(159,{x,y,z+.72},q,{45,25,36});
  for(int i=0;i<2;++i){
   double d=i?-.59:.59;
   auto w=hub[i]=body(i?15:11,frame->GetPos()+q.Rotate({0,d,-.43}),q,{.6,.6,.6});
   auto rail=chrono_types::make_shared<ChLinkLockPrismatic>();
   rail->Initialize(w,frame,ChFrame<>(w->GetPos(),q));dyn.AddLink(rail);
   auto shock=chrono_types::make_shared<ChLinkTSDA>();
   shock->Initialize(frame,w,true,{0,d,0},VNULL);
   double k=i?15300:12300;
   shock->SetSpringCoefficient(k);shock->SetDampingCoefficient(i?1170:980);
   shock->SetRestLength(.43+159*4.905/k);dyn.AddLink(shock);
  }
 }
 void bump(double nx,double ny,double dep){
  V n(nx,ny,0);for(B b:{frame,hub[0],hub[1]}){
   b->SetPos(b->GetPos()+n*dep);
   b->SetPosDt(b->GetPosDt()-n*(1.1*std::min(0.,Vdot(n,b->GetPosDt()))));
  }
 }
 int run(Rig& r,double dt,float* in,Cell* nodes,int capacity,float* out){
  auto q=frame->GetRot();V f=q.GetAxisY(),right=q.GetAxisX(),up=q.GetAxisZ();
  double yaw=atan2(f.x(),f.y()),speed=Vdot(frame->GetPosDt(),f);
  double gas=in[0],turn=in[1],wet=std::clamp(double(in[2]),0.,1.);
  int controls=int(in[3]);
  bool hold=controls&1;
  bool buried=controls&256, pushing=controls&512;
  double direction=gas<0?-1.:1.;
  if(pushing)gas=0;
  balance+=clip(double(bool(controls&128))-double(bool(controls&64))-balance,dt*3.8);
  rise+=clip(double(bool(controls&32))-rise,dt*3.4);
  bool front=controls&4, asphalt=controls&8, gravel=controls&16;
  bool pull=(controls&2)&&!hold&&!front&&gas>=0;
  frontBrake+=clip((front?1.:0.)-frontBrake,dt*(front?7:12));
  bool burn=front&&gas>.1&&!hold&&std::abs(speed)<2;
  if(front&&!burn)gas=0;
  pressure+=clip((hold?1.:0.)-pressure,dt*(hold?6:11));
  shift+=clip((pull?1.:0.)-shift,dt*(pull?3.5:5.5));
  gas*=1-pressure;
  // Model steering inertia and self-centring from wheel speed and road camber.
  double wheelSpeed=std::min(24.,std::abs(rpm[0])*.29);
  double gyro=wheelSpeed/(wheelSpeed+8.);
  double camber=clip(in[6]*cos(yaw)-in[7]*sin(yaw),.65);
  double desired=.54*turn/(1+.022*speed*speed);
  double freq=22.-8.*gyro;
  barRate+=dt*((desired-steering)*freq*freq-1.78*freq*barRate+barShock);
  steering=clip(steering+dt*clip(barRate,2.1-gyro),.56);
  r.bed->SetSoilParameters(48000+610000*pow(1-wet,2),220,1.05,900,36-20*wet,.025,2e6,900);
  V fw[2],side[2];double longV[2],latV[2],base[2];
  for(int i=0;i<2;i++){
   auto w=hub[i];auto p=w->GetPos();auto v=w->GetPosDt();
   double a=yaw+(i?0:steering);fw[i]=V(sin(a),cos(a),0);side[i]=V(cos(a),-sin(a),0);
   longV[i]=Vdot(v,fw[i]);latV[i]=Vdot(v,side[i])+.43*frame->GetAngVelLocal().y();
   base[i]=in[4+i];
   auto proxy=r.wheels[i];
   proxy->SetRot(QuatFromAngleZ(-a));proxy->SetPos({p.x(),p.y(),std::clamp(p.z()-base[i],.065,.8)});
   proxy->SetPosDt({v.x(),v.y(),clip(v.z(),4)});
   proxy->SetAngVelParent(side[i]*(-rpm[i]));
  }
  if(!asphalt)r.sys.DoStepDynamics(dt);
  frame->EmptyAccumulators();
  double lateral=0;
  for(int i=0;i<2;i++){
   auto w=hub[i];w->EmptyAccumulators();
   V force(0,0,0),torque;if(!asphalt)r.bed->GetContactForceBody(r.wheels[i],force,torque);
   double height=w->GetPos().z()-base[i],sink=.29-height;
   double vz=w->GetPosDt().z();
   double normal=std::clamp(force.z(),0.,4800.);
   if(asphalt)normal=sink>0?85000*sink-1350*vz:0;
   if(sink>.17)normal=std::max(normal,45000*(sink-.17)-900*vz);
   if(sink<-.13)normal=0;
   normal=std::clamp(normal,0.,6500.);
   if(!i){
    double load=std::clamp(normal/950.,0.,1.);
    double kick=(camber*(.12+wet*.13)+clip(vz,3.)*turn*.016)*load;
    barShock+=dt*31*(-kick*freq*freq-barShock);
   }
   double delta=rpm[i]*.29-longV[i];
   double grip=normal*(asphalt?1.06:gravel?.68:.99-.55*wet);
   double drive=clip(.7*grip*tanh(delta*1.6)+.3*Vdot(force,fw[i]),grip);
   if(asphalt)drive=grip*tanh(delta*1.65);
   if(i&&burn)drive=clip(drive,grip*.47);
   if(i&&buried&&!pushing)drive*=.12;
   double use=std::abs(drive)/(grip+1);
   double reserve=sqrt(std::max(.03,1-use*use));
   if(i){
    double spinout=std::min(1.,std::max(0.,delta-.55)/4);
    reserve=(.28+.72*reserve)*(1-(.24+.47*wet)*spinout);
   }
   // Relaxation over a short tyre contact length instead of instantaneous side grip.
   double relax=dt*(14+std::min(57.,std::abs(longV[i])*6));
   patch[i]+=(latV[i]-patch[i])*(normal>5?relax:.25);
   double corner=grip*reserve;
   double lat=clip(-(.7*patch[i]+.3*latV[i])*(i?1100:1490)+.16*Vdot(force,side[i]),corner);
   double roll=normal*(.019+.061*wet+.22*std::max(0.,sink))*tanh(longV[i]*3);
   // Soil piled up ahead of the tyre, limited to preserve a crawl.
   if(!asphalt&&!gravel){
    double deep=std::clamp((wet-.58)/.36,0.,1.);
    double plough=deep*deep*(.16+std::clamp(sink,0.,.16)*.95);
    roll+=normal*plough*(i?.54:1.55)*tanh(longV[i]*.32);
   }
   double longitudinal=drive-roll;
   if(i&&pressure>0)longitudinal+=( -clip(longV[i]*3400,grip)-longitudinal)*pressure;
   if(!i&&frontBrake>0){
    double limit=grip*(burn?1.12:.65);
    double target=-clip(longV[i]*5800+(burn?std::min(425.,std::max(0.,lastDrive)):0.),limit);
    longitudinal+=(target-longitudinal)*frontBrake;
    lat*=1-.68*frontBrake*std::min(1.,std::abs(longV[i]));
   }
   V applied=fw[i]*longitudinal+side[i]*lat+V(-in[6+i*2],-in[7+i*2],1)*normal;
   w->AccumulateForce(applied,w->GetPos()-V(0,0,.26),false);
   lateral+=Vdot(applied,right);
   double stroke=.43-Vdot(frame->GetPos()-w->GetPos(),up);
   double bottom=std::max(0.,stroke-.085);
   // Rising rate bump stop and progressive rebound damping.
   double extension=Vdot(w->GetPosDt()-frame->GetPosDt(),up);
   double stop=extension*(extension<0?245.:65.)+bottom*bottom*470000+std::max(0.,stroke-.132)*109000+std::min(0.,stroke+.077)*96000;
   w->AccumulateForce(-up*stop,w->GetPos(),false);
   frame->AccumulateForce(up*stop,w->GetPos(),false);
   double engine=i?(gas>=0?gas*179*std::max(0.,1-std::abs(rpm[i])/91):gas*(speed>.3?145:48)*std::max(0.,1+std::min(0.,rpm[i])/16)):0;
   if(i&&burn)engine*=1.33;
   if(i&&gas>.7&&!burn&&!asphalt)engine*=1.+.21*wet*(gas-.7)/.3;
   if(i&&!pushing&&!hold&&std::abs(gas)<.04)engine-=clip(rpm[i]*.84,20.);
   rpm[i]+=dt*(engine-drive*.29-rpm[i]*(i?.23:.023))/(i?.88:.51);
   if(!i)rpm[i]-=clip(rpm[i],dt*frontBrake*610);
   if(i)rpm[i]-=clip(rpm[i],dt*pressure*365);
   out[12+i]=stroke;out[14+i]=rpm[i]*.29;out[16+i]=normal;
   if(i){out[18]=latV[i];out[19]=sink;out[20]=lastDrive=drive;}
  }
  // Rider balances the machine; no yaw target or forced heading.
  double roll=asin(clip(up.x()*cos(yaw)-up.y()*sin(yaw),1));
  double goal=clip(std::atan(speed*speed*std::tan(steering)/(1.18*9.81)),.46);
  V omega=frame->GetAngVelLocal();
  double pitch=asin(clip(f.z(),1));
  double support=std::clamp(out[17]/450.,0.,1.);
  // Pull initiates lift. Throttle and rear brake control pitch after lift-off.
  double assist=shift*support*clip(510+gas*600-930*pitch-380*omega.x()-out[20]*.31,1220);
  assist-=pressure*std::clamp(pitch*4.,0.,1.)*280;
  // Shift the effective rider load along the chassis. In flight only a small trim torque remains.
  double contact=std::min(1.,(out[16]+out[17])/1050.);
  braked+=dt*12*(frontBrake-braked);
  assist+=contact*(gas*47-braked*109-pressure*51);
  leanTarget+=dt*(goal-leanTarget)*(13-5*gyro);
  assist+=balance*(38+contact*(123+rise*32));
  if(buried||pushing||(controls&1024)){
   V axis(sin(yaw),cos(yaw),0);
   double speedAlong=Vdot(frame->GetPosDt(),axis);
   double force=pushing?clip((direction*1.35-speedAlong)*610,760):buried?-clip(speedAlong*3600,1100):-clip(speedAlong*125,730);
   frame->AccumulateForce(axis*force+V(0,0,pushing?360.:0.),frame->GetPos(),false);
  }
  // Signed gust in world X, encoded above the original input bits.
  double gust=((controls>>11)&127)*(controls&262144?-1.:1.);
  wind+=clip(gust-wind,dt*152.);
  frame->AccumulateForce(V(wind*(1+.18*rise),0,0),frame->GetPos()+up*.28,false);
  frame->AccumulateTorque({assist-omega.x()*(52+rise*92+pressure*80+(pitch>.05&&omega.x()<0?420:0)),contact*(1920*(leanTarget-roll)-(303+gyro*72)*omega.y())-30*omega.y()+.68*lateral-gyro*omega.z()*29,-omega.z()*(19+wet*34+gyro*20)+gyro*omega.y()*29},true);
  auto v=frame->GetPosDt();frame->AccumulateForce(v*(-.43*v.Length()),frame->GetPos(),false);
  dyn.DoStepDynamics(dt);
  auto pos=frame->GetPos();v=frame->GetPosDt();q=frame->GetRot();f=q.GetAxisY();
  out[0]=pos.x();out[1]=pos.y();out[2]=pos.z();out[3]=v.x();out[4]=v.y();out[5]=v.z();
  out[6]=atan2(f.x(),f.y());out[7]=asin(clip(f.z(),1));out[8]=roll;out[9]=steering;
  out[10]=hub[0]->GetPos().z();out[11]=hub[1]->GetPos().z();
  for(int i=0;i<2;i++){out[21+2*i]=hub[i]->GetPos().x();out[22+2*i]=hub[i]->GetPos().y();}
  if(asphalt)return 0;
  int n=0;for(auto& pt:r.bed->GetModifiedNodes()){
   if(n==capacity)break;
   nodes[n++]={pt.first.x(),pt.first.y(),float(pt.second)};
  }
  return n;
 }
};
extern "C" {
void* bike_create(float x,float y,float z,float yaw){try{return new Bike(x,y,z,yaw);}catch(...){return nullptr;}}
void bike_destroy(void* b){delete static_cast<Bike*>(b);}
void bike_contact(void* b,float dx,float dy,float vx,float vy){
 if(!b)return;
 Bike* bike=static_cast<Bike*>(b);
 for(B body:{bike->frame,bike->hub[0],bike->hub[1]}){
  body->SetPos(body->GetPos()+V(dx,dy,0));
  body->SetPosDt(body->GetPosDt()+V(vx,vy,0));
 }
}
void bike_bump(void* b,float x,float y,float dep){static_cast<Bike*>(b)->bump(x,y,dep);}
int bike_run(void* b,void* rig,float dt,float* in,Cell* nodes,int size,float* out){
 try{return static_cast<Bike*>(b)->run(*static_cast<Rig*>(rig),dt,in,nodes,size,out);}catch(...){return -1;}
}
}
