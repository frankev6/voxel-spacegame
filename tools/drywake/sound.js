// All sounds are synthesized locally after the first input gesture.
class Motor {
    start(){
        if(this.ctx){if(this.ctx.state==='suspended')this.ctx.resume();return;}
        if(!window.AudioContext)return;
        const ctx=this.ctx=new AudioContext();
        this.master=ctx.createGain();
        this.master.connect(ctx.destination);
        const filter=ctx.createBiquadFilter();
        filter.type='lowpass';filter.frequency.value=430;filter.Q.value=.67;
        filter.connect(this.master);
        this.amp=ctx.createGain();
        this.amp.connect(filter);
        this.engine=[1,1.51,2.004].map((_,i)=>{
            const s=ctx.createOscillator();s.type=i?'triangle':'sawtooth';
            s.connect(this.amp);s.start();return s;
        });
        const noise=ctx.createBuffer(1,ctx.sampleRate*2,ctx.sampleRate);
        const samples=noise.getChannelData(0),rand=randomStream(4826);
        for(let i=0;i<samples.length;i++)samples[i]=rand()*2-1;
        const wind=ctx.createBufferSource();wind.buffer=noise;wind.loop=true;
        this.air=ctx.createGain();this.air.gain.value=0;
        this.low=ctx.createBiquadFilter();this.low.type='lowpass';
        wind.connect(this.low);this.low.connect(this.air);this.air.connect(this.master);wind.start();
        this.master.gain.value=0;
    }
    update(game,off){
        if(!this.ctx)return;
        const t=this.ctx.currentTime;
        const c=game.car;
        const gain=(param,v)=>param.setTargetAtTime(v,t,.043);
        const near=game.pilot?1/(1+distance(game.pilot,c)*.14):1;
        const s=abs(c.speed);
        const rpm=36+(s%11.65)*4.3+min(42,s)*.5+abs(c.throttle)*15;
        this.engine.forEach((o,i)=>gain(o.frequency,rpm*[1,1.504,2.01][i]));
        gain(this.amp.gain,near*(.037+abs(c.throttle)*.064));
        gain(this.air.gain,(game.pilot?.flying?.31:.016)+near*(s*.0017+c.slip*.006+(c.burning?.17:0)+game.impact*.66));
        gain(this.low.frequency,410+c.slip*108+(c.burning||game.pilot?.flying?1170:0));
        gain(this.master.gain,off?0:.66);
    }
}
