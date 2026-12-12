using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>Presentation only. Keep the road in view while the car rotates beneath it.</summary>
    internal struct ChaseHeading
    {
        float angle, rate, target, oppositeTime;
        internal float Drop { get; private set; }
        internal float Upright { get; private set; }

        internal void Reset(float nose)
        {
            Upright=angle=target=nose;
            rate=oppositeTime=Drop=0;
        }

        internal float Advance(float nose,Vector3 velocity,bool flying,bool reduced,float dt)
        {
            float speedSquared=velocity.x*velocity.x+velocity.z*velocity.z;
            // In a near-vertical fall the usual arm would pass behind the
            // lip, then shorten into the back wheel. Look down the fall line
            // before the lip catches it. A fast, shallow jump keeps its horizon.
            float horizontal=Mathf.Sqrt(speedSquared);
            float steep=flying ? Mathf.InverseLerp(Mathf.Max(2,horizontal*.74f),
                Mathf.Max(6,horizontal*1.52f),-velocity.y) : 0;
            Drop=Mathf.Lerp(Drop,Mathf.SmoothStep(0,1,steep),1-Mathf.Exp(-(steep>Drop?10:5)*dt));
            if (Drop<.001f) Drop=0;
            float travel=Mathf.Atan2(velocity.x,velocity.z)*Mathf.Rad2Deg;
            // V may switch to a level cockpit mid-sweep. It follows the seat,
            // except in flight where the landing must stay visible through rolls.
            float upright=!flying ? nose : speedSquared<16 ? Upright : travel;
            Upright=Mathf.LerpAngle(Upright,upright,1-Mathf.Exp(-(flying?4f:9f)*dt));

            if (speedSquared>=(flying?16f:1.44f))
            {
                // Follow the road through a J-turn. Selecting front or rear by
                // signed wheel speed would flip the view in the middle of a slide.
                // A brief impact or a few centimetres of rollback while braking
                // should not send the camera all the way around the car.
                bool opposite=Mathf.Abs(Mathf.DeltaAngle(target,travel))>120;
                oppositeTime=opposite ? oppositeTime+Mathf.Min(dt,.04f) : 0;
                if (!opposite || oppositeTime>=.055f)
                {
                    target=travel;
                    oppositeTime=0;
                }
            }
            else oppositeTime=0; // Hold the last course through zero speed.

            // At exactly 180 degrees tiny tyre deflections can change which
            // route is shortest. Finish the sweep on the side we started.
            float delta=Mathf.DeltaAngle(angle,target);
            if (Mathf.Abs(delta)>160 && Mathf.Abs(rate)>25 && rate*delta<0)
                delta-=Mathf.Sign(delta)*360;
            float ease=reduced?.22f:flying?.19f:.115f;
            angle=Mathf.SmoothDamp(angle,angle+delta,ref rate,ease,reduced?340:680,dt);
            angle=Mathf.DeltaAngle(0,angle);
            return angle;
        }
    }
}
