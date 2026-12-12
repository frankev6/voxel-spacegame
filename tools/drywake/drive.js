const dt=1/60;
function resetCar() {
    return {...spawn,z:ground(spawn.x,spawn.y),vx:0,vy:0,vz:0,pitch:0,roll:0,yaw:0,
            pitchRate:0,rollRate:0,yawRate:0,steer:0,speed:0,slip:0,boost:1,burning:false,
            wheels:[0,0,0,0],spin:0,contact:4,air:0,throttle:0,hit:0};
}
function truckAt(time) {
    const p=convoyPoint(13*time);
    const dx=8*sin(p.yaw),dy=8*cos(p.yaw);
    const f=ground(p.x+dx,p.y+dy), b=ground(p.x-dx,p.y-dy);
    return {...p,z:(f+b)*.5,pitch:atan2(f-b,16)};
}
function frame(p) { return axes(p.yaw,p.pitch,p.roll); }
function worldPoint(p,x,y,z) {return localToWorld(pos(p),frame(p),x,y,z);}
function relative(a,b) {
    const d=sub(pos(a),pos(b));
    return frame(b).map(v=>dot(v,d));
}

class Drive {
    constructor() {
        this.rig=new Assembly(art.plans[0]);
        this.garage=new Assembly(art.plans[1]);
        this.time=0;
        this.truck=truckAt(0);
        this.car=resetCar();
        this.pilot=null;
        this.pads=0;
        this.carry=false;
        this.homeTrips=0;
        this.inventory=art.sizes.map((_,i)=>structural(i)?4:0);
        this.build=false;
        this.choice=0;
        this.rot=0;
        this.burst=[];
        this.notes='';
        this.notice=0;
        this.longest=0;
        this.airTime=0;
        this.partsLost=0;
        this.impact=0;
        this.rand=randomStream(109);
        this.cooldown=0;
        this.cut=null;
        this.rubble=[];
    }
    say(s) { this.notes=s;this.notice=2.5; }
    act() {
        const c=this.car,p=this.pilot,t=this.truck;
        if(!p) {
            const dir=worldPoint(c,2.35,0,1.2);
            const v=abs(c.speed)>6;
            this.pilot={x:dir[0],y:dir[1],z:max(ground(...dir),dir[2]),yaw:c.yaw,
                vx:c.vx+cos(c.yaw)*2,vy:c.vy-sin(c.yaw)*2,vz:max(v?7:0,c.vz),
                fuel:1,grounded:false,flying:false,deck:false,walk:0};
            this.say(v?'Released  /  Hold SPACE for jets':'On foot  /  Hold SPACE for jets');
        } else if(p.deck&&!this.carry&&this.pads<3) {
            const [,y,z]=relative(p,t);
            if(y < -1.2 && z>6.8) {
                this.carry=true;
                this.say('Lift pad recovered  /  Return to the garage');
            } else this.say('Jet onto the rear roof for a lift pad');
        } else if(distance(c,p)<4.7 && abs(c.z-p.z)<3.9) {
            this.pilot=null;this.build=false;
            this.say('Keel  /  Driver seat');
        } else this.say('Move within reach of the Keel');
    }
    recover(homeward=false) {
        const c=this.car;
        if(homeward) {
            this.car=resetCar();
            this.repair();
            this.pilot=null;
            this.say('Garage  /  Keel repaired');
        } else {
            if(this.pilot) {
                this.pilot=null;
                this.say('Returned to the Keel');
            } else {
                const x=c.x-4*sin(c.yaw),y=c.y-4*cos(c.yaw);
                Object.assign(c,resetCar(),{x,y,z:ground(x,y)+1.1,yaw:turn(c.yaw+PI)});
                this.say('Rig recovered');
            }
        }
        this.build=false;
    }
    repair() {
        for(const p of this.rig.parts) p.hp=strength(p[0]);
        for(const p of art.plans[0])
            if(!cells(p,(x,y,z)=>this.rig.byCell.has(voxelKey(x,y,z)))) this.rig.mount([...p]);
        this.partsLost=0;
    }
    damage(power,side) {
        const c=this.car;
        this.impact=max(this.impact,clamp(power/26,.2,1));
        if(c.hit>0||power<11) return;
        c.hit=.48;
        const candidates=[];
        for(const p of this.rig.parts) if(structural(p[0])) {
            const v=centre(p);
            candidates.push([dot(v,side)+this.rand()*.64,p]);
        }
        candidates.sort((a,b)=>b[0]-a[0]);
        const n=min(candidates.length,1+floor(power*.17));
        for(let i=0;i<n;i++) {
            const p=candidates[i][1];
            p.hp-=(power-8)*4*(1-.45*i/n);
            if(p.hp>0) continue;
            this.rig.remove(p);
            this.partsLost++;
            const [x,y,z]=worldPoint(c,...centre(p));
            this.burst.push({x,y,z,vx:c.vx*.53+this.rand()*13-6,vy:c.vy*.53+this.rand()*13-6,
                vz:4+this.rand()*9,age:0,part:p});
        }
        if(this.partsLost) this.say('Hull damaged  /  G for garage repair');
    }
    collision(a,r,h,driving) {
        const hit=(nx,ny,d)=>{
            const v=a.vx*nx+a.vy*ny;
            a.x+=d*nx; a.y+=d*ny;
            if(v>=0) return;
            a.vx-=1.27*nx*v;
            a.vy-=1.27*ny*v;
            if(driving) {
                const side=frame(a).map(axis=>-dot(axis,[nx,ny,0]));
                this.damage(-v,side);
                a.yawRate+=side[0]*clamp(-v*.038,0,1.4);
            }
        };
        const ledge=rockContact(a,r,h,hit);
        // A moving deck is a solid to the Keel. For a Diver, its top is a moving floor.
        const t=this.truck;
        if(distance(a,t)<17&&a.z<t.z+(driving?6.9:3.75)) {
            const [x,y]=relative(a,t);
            const sx=3.64+r-abs(x),sy=10.64+r-abs(y);
            if(sx>0&&sy>0) {
                const nx=sx<sy?Math.sign(x)||1:0,ny=sx>=sy?Math.sign(y)||1:0;
                const tx=13*sin(t.yaw),ty=13*cos(t.yaw);
                a.vx-=tx;a.vy-=ty;
                hit(nx*cos(t.yaw)+ny*sin(t.yaw),ny*cos(t.yaw)-nx*sin(t.yaw),min(sx,sy));
                a.vx+=tx;a.vy+=ty;
            }
        }
        if(distance(a,home)<10) {
            // Refits change the floor, walls and roof immediately.
            const grid=this.garage;
            const x=a.x-home.x, y=home.y-a.y;
            const r=driving?1.36:.29;
            const low=a.z-home.z+(driving?.35:.26);
            for(const part of grid.parts) {
                const [cx,cy]=centre(part);
                const upper=(part[3]+part[6])*cell;
                if(low>=upper||a.z+h-home.z<=part[3]*cell) continue;
                const u=x-cx,v=-y-cy;
                const sx=r+part[4]*cell*.5-abs(u),sy=r+part[5]*cell*.5-abs(v);
                if(sx>0&&sy>0) {
                    if(sx<sy) hit(Math.sign(u),0,sx);else hit(0,Math.sign(v),sy);
                    break;
                }
            }
        }
        if(max(abs(a.x),abs(a.y))>865) this.recover(true);
        return ledge;
    }
    vehicle(input) {
        const c=this.car;
        const mass=this.rig.initialMass/max(this.rig.mass,this.rig.initialMass*.76);
        const drive=input.gas;
        c.hit=max(0,c.hit-dt);
        c.throttle=mix(c.throttle,drive,dt*9);
        c.steer=mix(c.steer,input.steer,dt*(input.steer?6:9));
        let fx=sin(c.yaw),fy=cos(c.yaw);
        const fwd=fx*c.vx+fy*c.vy;
        const sideways=fy*c.vx-fx*c.vy;
        const grip=min(1,c.contact*.39);
        const drift=input.brake&&abs(fwd)>4;
        const sign=fwd<-.7?-1:1;
        const yawGoal=c.steer*sign*min(abs(fwd)*.112,1.58/(1+abs(fwd)*.018))*(drift?1.82:1);
        c.yawRate=mix(c.yawRate,yawGoal,dt*(grip*6+.28));
        c.yaw=turn(c.yaw+c.yawRate*dt);
        const braking=drive*fwd<-.5;
        const motor=braking?24:c.throttle<0?10:13.7;
        c.burning=!!(input.boost&&c.boost>.01&&drive>0);
        c.boost=clamp(c.boost+dt*(c.burning?-.29:input.boost?0:.134),0,1);
        const drag=fwd*(.033+.0064*abs(fwd))+(fwd<0?min(0,fwd+10)*2:0);
        const thrust=grip*((braking?drive:c.throttle)*motor*mass-(input.brake?clamp(fwd*4,-17,17):0));
        const push=thrust-drag*(c.contact?1:.23)+(c.burning?17:0);
        const lateral=clamp(sideways*(drift?.87:6.8),-32,32)*grip;
        c.vx+=(fx*push-fy*lateral)*dt;
        c.vy+=(fy*push+fx*lateral)*dt;
        c.slip=abs(sideways);
        c.x+=c.vx*dt; c.y+=c.vy*dt;
        c.speed=fwd;
        c.spin+=fwd*dt/.746;
        // Independent wheel stations, spring/damper along vertical travel. Use the
        // relative velocity at each wheel so a downslope can unload one axle.
        const road=frame(c),base=pos(c);
        let heave=0,pitch=0,roll=0,slopeX=0,slopeY=0,bottom=0,impact=0;
        c.contact=0;
        for(let i=0;i<4;i++) {
            const x=i<2?-1.25:1.25, y=i%2?-1.75:1.75;
            const [xx,yy,zz]=localToWorld(base,road,x,y,0);
            const floorZ=ground(xx,yy);
            const gx=(ground(xx+.7,yy)-ground(xx-.7,yy))/1.4;
            const gy=(ground(xx,yy+.7)-ground(xx,yy-.7))/1.4;
            const relativeSpeed=c.vz+y*c.pitchRate-x*c.rollRate-gx*c.vx-gy*c.vy;
            const travel=floorZ-zz;
            c.wheels[i]=clamp(travel,-.37,.22);
            bottom=max(bottom,travel-.28);
            if(travel<-.31)continue;
            const force=clamp(19.1+travel*139-relativeSpeed*13,0,222)*.25;
            if(force<=0)continue;
            c.contact++;
            impact=max(impact,-relativeSpeed);
            heave+=force;
            slopeX-=clamp(gx,-.55,.55)*force;
            slopeY-=clamp(gy,-.55,.55)*force;
            pitch+=force*y;
            roll-=force*x;
        }
        if(c.contact && c.air>8) {
            const duration=c.air*dt;
            this.airTime=duration;
            this.longest=max(this.longest,duration);
            if(duration>.7) this.say(duration.toFixed(2)+' s airborne');
            if(impact>21) this.damage(impact*.69,[0,1,-1]);
            this.impact=max(this.impact,clamp(impact*.025,.12,.78));
        }
        c.air=c.contact?0:c.air+1;
        const loaded=c.contact>0;
        c.pitchRate+=(pitch/2.92+thrust*.145-(loaded?0:c.pitch*2.8+1.1))*dt;
        c.rollRate+=(roll/1.58-lateral*.13-(loaded?0:c.roll*3))*dt;
        c.pitchRate=clamp(c.pitchRate,-1.65,1.65)*(loaded?.986:.981);
        c.rollRate=clamp(c.rollRate,-1.8,1.8)*(loaded?.981:.974);
        c.pitch=clamp(c.pitch+c.pitchRate*dt,-.78,.78);
        c.roll=clamp(c.roll+c.rollRate*dt,-.8,.8);
        const lift=this.pads*(c.burning?2.8:.54);
        c.vz+=(heave-19.1+lift)*dt;
        c.z+=c.vz*dt+bottom*.42;
        c.z=max(c.z,ground(c.x,c.y)-.23);
        c.vx+=slopeX*dt;
        c.vy+=slopeY*dt;
        this.collision(c,1.64,2.36,true);
    }
    diver(input,previous) {
        const p=this.pilot,t=this.truck;
        p.yaw=input.yaw;
        const jets=input.jump&&p.fuel>0;
        const speed=input.boost?10:6;
        const dir=frame(p);
        const move=add(add([0,0,0],dir[1],input.gas),dir[0],input.steer);
        const walking=!!(input.gas||input.steer);
        if(p.deck) {
            const [x,y,z]=relative(p,previous);
            const on=worldPoint(t,x,y,z);
            p.x=on[0];p.y=on[1];p.z=on[2];
        }
        if(jets&&p.grounded) p.vz=6.7;
        const gain=p.grounded?.23:jets?.042:.011;
        const tx=p.deck&&jets?13*sin(t.yaw):0,ty=p.deck&&jets?13*cos(t.yaw):0;
        if(p.deck&&jets) { p.vx+=tx;p.vy+=ty;p.deck=false; }
        const target=(jets?17:speed)/max(1,hypot(...move));
        p.vx=mix(p.vx,move[0]*target+tx,gain);
        p.vy=mix(p.vy,move[1]*target+ty,gain);
        p.vz=clamp(p.vz+dt*(jets?14:-17),-34,10.3);
        p.x+=p.vx*dt;p.y+=p.vy*dt;p.z+=p.vz*dt;
        let floorZ=ground(p.x,p.y);
        const [x,y,z]=relative(p,t);
        const deckHeight=y>4.97?7.06:y<-.84?7.28:4.28;
        const onDeck=abs(x)<3.93&&abs(y)<10.65&&z>=deckHeight-.73;
        if(onDeck) floorZ=max(floorZ,worldPoint(t,x,y,deckHeight)[2]);
        if(distance(p,home)<7) {
            const ix=floor((p.x-home.x)/cell),iy=floor((home.y-p.y)/cell);
            for(let i=0;i<23;i++) {
                const block=this.garage.byCell.get(voxelKey(ix,iy,i));
                if(!block) continue;
                const top=(i+1)*cell+home.z;
                if(top<=p.z+.31) floorZ=max(floorZ,top);
                else if(block[3]*cell+home.z>p.z+.45&&p.z+1.8>block[3]*cell+home.z) {
                    p.z=block[3]*cell+home.z-1.8;
                    p.vz=min(0,p.vz);
                }
            }
        }
        floorZ=max(floorZ,this.collision(p,.31,1.77,false));
        p.grounded=p.z<=floorZ+.025&&p.vz<=0;
        if(p.grounded) { p.z=floorZ;p.vz=0; }
        if(!p.deck&&onDeck&&p.grounded) {
            p.vx-=13*sin(t.yaw);p.vy-=13*cos(t.yaw);
            this.say('On deck  /  Find the lift pad on the rear roof');
        }
        if(p.deck&&!onDeck) { p.vx+=13*sin(t.yaw);p.vy+=13*cos(t.yaw); }
        p.deck=p.grounded&&onDeck;
        p.fuel=clamp(p.fuel+dt*(jets?-.34:p.grounded?.58:0),0,1);
        p.flying=jets;
        if(walking&&p.grounded)p.walk+=dt*speed*1.89;
    }
    step(input) {
        this.time+=dt;
        this.cooldown=max(0,this.cooldown-dt);
        if(input.cutter&&this.cooldown<=0) {
            this.cut=carve(input.cutter.eye,input.cutter.ahead);
            this.cooldown=.21;
            if(this.cut?.count) {
                const {p,sand,count}=this.cut;
                this.say(sand?'Sand displaced':count+' rock cells removed');
                for(let j=0;j<28;j++) {
                    const velocity=add([this.rand()*12-6,this.rand()*12-6,this.rand()*9],input.cutter.ahead,-7);
                    this.rubble.push({p:add(p,input.cutter.ahead,-1.4),velocity,age:0});
                }
            }else this.say('Aim at nearby rock or sand');
        }
        for(let j=this.rubble.length-1;j>=0;j--){
            const r=this.rubble[j];r.velocity[2]-=19*dt;
            r.p=add(r.p,r.velocity,dt);r.age+=dt;
            if(r.age>1.25)this.rubble.splice(j,1);
        }
        this.notice=max(0,this.notice-dt);
        this.impact*=.885;
        const previous=this.truck;
        this.truck=truckAt(this.time);
        this.vehicle(this.pilot?{gas:0,steer:0}:input);
        if(this.pilot)this.diver(input,previous);
        const person=this.pilot||this.car;
        if(this.carry&&distance(person,home)<18) {
            this.carry=false;this.pads++;this.say('Lift pad fitted  /  Boost now carries farther');
        }
        for(let i=this.burst.length-1;i>=0;i--) {
            const b=this.burst[i];
            b.x+=b.vx*dt;b.y+=b.vy*dt;b.z+=b.vz*dt;
            b.vz-=18*dt;b.age+=dt;
            if(b.z<ground(b.x,b.y)) {b.vz=abs(b.vz)*.38;b.vx*=.83;b.vy*=.83;}
            if(b.age>5)this.burst.splice(i,1);
        }
    }
}
