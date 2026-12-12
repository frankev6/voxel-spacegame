'use strict';
const fs = require('node:fs');
const path = require('node:path');
const {test} = require('node:test');
const assert = require('node:assert/strict');
const zlib = require('node:zlib');
const root = path.join(__dirname, '../..');
const read = name => fs.readFileSync(path.join(root,name),'utf8');
const page=read('Builds/Drywake/index.html');
const art=JSON.parse(page.match(/const art=(.*);/)[1]);
// Run the exact build's independent simulation, without a DOM or graphics driver.
const logic=page.slice(page.indexOf('// Right-handed metres.'),page.indexOf('// One sun pass'));
const {Drive,gameParts,ground,worldPoint,relative,traceStone,rockContact,carve,voxelKey}=
    new Function('art',logic+`
    prepareGround();buildGeology();
    return {Drive,gameParts:structural,ground,worldPoint,relative,traceStone,rockContact,carve,voxelKey};
    `)(art);
function tick(d,n,extra={}) {
    const command={gas:0,steer:0,yaw:0,...extra};
    for(let i=0;i<n;i++)d.step(command);
}
test('Standalone archive contains the two fitted kits and all animated mesh slices',()=>{
    assert.equal(page.includes('@SOURCE@'),false);
    const bytes=zlib.gunzipSync(Buffer.from(page.match(/const encoded='([^']+)';/)[1],'base64'));
    for(const name of ['6','7','8','cage','diver','flight','driver','deck','pad','tyre'])assert.ok(art.meshes[name]);
    for(const [key,[offset,n,count]] of Object.entries(art.meshes)){
        assert.ok(n>0&&count%3===0&&offset+n*16+count*4<=bytes.length,key);
        const indices=new Uint32Array(bytes.buffer,bytes.byteOffset+offset+n*16,count);
        assert.ok(indices.every(i=>i<n),key);
    }
});
test('Fixed inputs clear the arch, take the cliff jump, land and drive through the tunnel',()=>{
    const d=new Drive(),replay=new Drive();
    tick(d,880,{gas:1});
    for(let frame=0;frame<220;frame++)tick(replay,4,{gas:1});
    assert.deepEqual(d.car,replay.car);
    assert.ok(d.longest>1.4&&d.car.y>218&&Math.abs(d.car.x)<10);
    assert.ok(d.car.speed>28);
});
test('Boost increases speed and the handbrake permits lateral motion',()=>{
    const normal=new Drive(),boosted=new Drive();
    tick(normal,110,{gas:1});tick(boosted,110,{gas:1,boost:true});
    assert.ok(boosted.car.speed>normal.car.speed+8&&boosted.car.boost<.75);
    tick(boosted,34,{steer:1,brake:true});
    assert.ok(boosted.car.yaw>.2&&boosted.car.slip>4);
});
test('Ejecting preserves forward momentum and leaves a moving car. Jets lift and landing permits reboarding',()=>{
    const d=new Drive();
    tick(d,143,{gas:1});
    const {y,vy}=d.car;
    d.act();
    assert.ok(Math.abs(d.pilot.vy-vy)<.1);
    tick(d,20,{jump:true});
    assert.ok(d.car.y>y+4&&d.pilot.z>d.car.z+2&&d.pilot.fuel<1);
    d.recover(true);d.act();tick(d,40);assert.ok(d.pilot.grounded);
    d.act();assert.equal(d.pilot,null);
});
test('Collision removes real parts, launches debris and leaves repairable vacancies',()=>{
    const d=new Drive();
    const parts=d.rig.parts.size;
    const y=-127,z=ground(0,y)+1.4;
    const wall=traceStone([0,y,z],[1,0,0]);
    Object.assign(d.car,{x:wall-.3,y,z:z-1,vx:48});
    d.collision(d.car,1.64,2.36,true);
    assert.ok(d.car.vx<0&&d.rig.parts.size<parts&&d.burst.length>0);
    const [,x,a,b]=d.burst[0].part;
    assert.ok(!d.rig.byCell.has(voxelKey(x,a,b)));
    d.repair();assert.equal(d.rig.parts.size,parts);
});
test('Foundry and Trestle share placement cells on both rig and garage. Swaps change mass and strength',()=>{
    const d=new Drive();
    for(const grid of [d.garage,d.rig]){
        const p=[...grid.parts].find(p=>[0,1,2,5].includes(p[0]));
        const m=grid.mass,hp=p.hp,index=p[0];
        assert.ok(gameParts(index)&&grid.replace(p,index+9));
        assert.ok(grid.mass<m&&p.hp<hp);
        assert.ok(!grid.fits(p));
        grid.remove(p);assert.ok(grid.fits(p));
        grid.mount(p);
        assert.equal(grid.byCell.get(voxelKey(...p.slice(1,4))),p);
    }
});
test('A landing on the moving roof permits stealing and fitting a lift pad back home',()=>{
    const d=new Drive();
    d.act();
    const [x,y,z]=worldPoint(d.truck,0,-2.6,7.4);
    Object.assign(d.pilot,{x,y,z,vx:0,vy:13,vz:-2});
    tick(d,40);
    assert.ok(d.pilot.deck&&Math.abs(relative(d.pilot,d.truck)[1]+2.6)<.6);
    d.act();assert.ok(d.carry);
    d.recover(false);tick(d,2);
    assert.ok(d.pads===1&&!d.carry);
});
test('Cutting the arch and tunnel removes collision exactly where the ray opens the wall',()=>{
    for(const y of [-127,174]){
        const origin=[0,y,ground(0,y)+1.4],dir=[1,0,0];
        const start=traceStone(origin,dir);
        assert.ok(start>10&&start<26);
        function blocked(){
            let count=0;
            const probe={x:start-.05,y,z:origin[2]-1,vz:0};
            rockContact(probe,1.64,2.36,()=>count++);
            return count>0;
        }
        assert.ok(blocked());
        const hit=carve(origin,dir);
        assert.ok(!hit.sand&&hit.count>0);
        assert.equal(blocked(),false);
        const back=traceStone(origin,dir);
        assert.ok(back>start+2&&back<start+6);
    }
});
test('Sand excavations lower the live wheel-contact surface',()=>{
    const z=ground(6,-204);
    const hit=carve([6,-204,z+2],[0,0,-1]);
    assert.ok(hit.sand&&hit.count>0);
    assert.ok(ground(6,-204)<z-.49);
});
