using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94. Visible moving axles and lift pads track the pilot and physical vehicle.</summary>
    internal sealed class RigView
    {
        readonly Transform truck, driver, walker, flyer, salvage, carrier;
        readonly Transform[] tyres = new Transform[8], pads = new Transform[3];
        readonly Valley valley;
        readonly Camera camera;
        float follow, bob;
        bool wasOnFoot;

        internal RigView(Valley world, ModelLibrary art, Camera eye)
        {
            valley = world;
            camera = eye;
            var car = world.Car.Root;
            art.Show("cage", car, Vector3.zero);
            driver = art.Show("driver",car,new Vector3(.374f,.375f,.234f));
            walker = art.Show("diver",null,Vector3.zero);
            flyer = art.Show("flight",null,Vector3.zero);
            carrier = art.Show("pad",null,Vector3.zero);
            carrier.localScale = Vector3.one*.45f;
            salvage = art.Show("pad",car,new Vector3(0,1.5f,-1.47f));
            salvage.localScale = Vector3.one*.74f;
            truck = art.Show("deck",null,Vector3.zero);
            int axle = 0;
            foreach (float sign in new[] {-1,1})
            foreach (float z in new[] {8.324f,3.719f,-3.713f,-8.324f})
            {
                var wheel = art.Show("tyre",truck,new Vector3(sign*3.089f,2.014f,z));
                wheel.localScale = 2.687f*new Vector3(sign,1,1);
                tyres[axle++] = wheel;
            }
            for (int i = 0; i < 3; i++)
                pads[i] = art.Show("pad",truck,new Vector3(0,7.32f,-2.483f-i*3.193f));
        }

        internal void Present(bool first, float yaw, float pitch, float dt, int tick)
        {
            var s = valley.Sim;
            valley.Car.Pose(s);
            Shader.SetGlobalVector("_Underbody",s.Car.Position);
            Shader.SetGlobalVector("_Hauler",s.Truck.Position);
            driver.gameObject.SetActive(!s.OnFoot && !first);
            walker.gameObject.SetActive(s.OnFoot && !s.Flying && !first);
            flyer.gameObject.SetActive(s.OnFoot && s.Flying && !first);
            bob += dt*new Vector2(s.Diver.Velocity.x,s.Diver.Velocity.z).magnitude*1.85f;
            var stride = s.DiverGrounded && !s.OnDeck ? Mathf.Sin(bob)*.046f : 0;
            walker.SetPositionAndRotation(s.Diver.Position+Vector3.up*Mathf.Abs(stride),
                s.Diver.Rotation*Quaternion.Euler(0,0,stride*60));
            flyer.SetPositionAndRotation(s.Diver.Position,s.Diver.Rotation*Quaternion.Euler(14,0,0));
            truck.SetPositionAndRotation(s.Truck.Position,s.Truck.Rotation);
            foreach (var wheel in tyres) wheel.localRotation = Quaternion.Euler(tick*5.7f,0,0);
            for (int i = 0; i < pads.Length; i++) pads[i].gameObject.SetActive(i >= s.Pads+(s.Carrying?1:0));
            salvage.gameObject.SetActive(s.Pads > 0 || (s.Carrying && !s.OnFoot));
            carrier.gameObject.SetActive(s.Carrying && s.OnFoot && !first);
            carrier.SetPositionAndRotation(s.Diver.Position+s.Diver.Rotation*new Vector3(0,1,-.53f),s.Diver.Rotation);
            float speed = Mathf.Clamp01(Mathf.Abs(s.Speed)/42f);
            var body = s.OnFoot ? s.Diver : s.Car;
            if (wasOnFoot != s.OnFoot || Mathf.Abs(Mathf.DeltaAngle(follow,body.Yaw)) > 95) follow = body.Yaw;
            wasOnFoot = s.OnFoot;
            follow = Mathf.LerpAngle(follow,body.Yaw,1-Mathf.Exp(-9*dt));
            var look = Quaternion.Euler(pitch, s.OnFoot ? yaw : (first ? body.Yaw : follow)+yaw,0);
            Vector3 eye;
            if (first)
            {
                eye = body.Position + (s.OnFoot ? Vector3.up*1.62f : body.Rotation*new Vector3(.37f,1.96f,.52f));
            }
            else
            {
                float angle = s.OnFoot ? 12 : 14;
                var pivot = body.Position+Vector3.up*(s.OnFoot ? 1.32f : 1.58f);
                float arm = s.OnFoot ? 4.4f : 8.35f+speed*1.45f;
                Vector3 back = look*Quaternion.Euler(angle,0,0)*Vector3.back;
                valley.Trace(pivot,back,arm,out eye);
                eye -= back*.21f;
                eye.y = Mathf.Max(eye.y,valley.Height(eye.x,eye.z)+.36f);
                look *= Quaternion.Euler(s.OnFoot ? 7 : 8.5f,0,0);
            }
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView,(first?76:63)+(s.OnFoot?0:speed*9+(s.Boosting?6:0)),1-Mathf.Exp(-6*dt));
            camera.transform.SetPositionAndRotation(eye,look);
        }
    }
}
