using UnityEngine;
using System.Collections;

namespace PolarityFacility
{
    // Additive station, driven by the lift chapter. The campaign's own keys stay untouched.
    public sealed partial class LastTrain
    {
        internal static System.Func<bool> LiftRequest;
        internal static LastTrain Station;
        bool liftStation;
        void BindStation()
        {
            enabled=false;
            Station=this;
            LiftRequest=null;
            view.enabled=false;
            foreach(var root in gameObject.scene.GetRootGameObjects())
            {
                foreach(var l in root.GetComponentsInChildren<AudioListener>()) l.enabled=false;
                foreach(var l in root.GetComponentsInChildren<Light>())
                    if(l.type==LightType.Directional)l.enabled=false;
            }
            UpdateStation(0);
        }
        // Only the additive lift station sees this skyline. The original enclosed
        // terminus has a 57 m back wall and a tunnel end across the new outgoing line.
        internal void PrepareLift(Vector3 office,Vector3 shaft,Quaternion officeAxis,Quaternion shaftAxis)
        {
            var scenery=transform.Find("Abandoned induction foundry");
            if(scenery)
                foreach(var r in scenery.GetComponentsInChildren<Renderer>())
                    if(r.bounds.max.z>17.9f||r.bounds.min.y>3.4f)r.enabled=false;
            var lintel=originDeck.Find("03   Shuttle line/Portal header");
            if(lintel)lintel.gameObject.SetActive(false);
            var cap=originDeck.Find("03   Shuttle line/Tunnel");
            if(cap)cap.gameObject.SetActive(false);
            // Show both distant machines during the opening sweep as well as after docking.
            foreach(var t in new[]{depots[1],incline})
            {
                bool post=t==depots[1];
                t.SetPositionAndRotation(post?office:shaft,post?officeAxis:shaftAxis);
                t.gameObject.SetActive(true);
                foreach(var col in t.GetComponentsInChildren<BoxCollider>(true))col.enabled=false;
            }
        }
        internal void StationKeys()
        {
            if(departure>0)return;
            Read(0,KeyCode.W,KeyCode.S,KeyCode.A,KeyCode.D,KeyCode.Q,KeyCode.Space);
            Read(1,KeyCode.UpArrow,KeyCode.DownArrow,KeyCode.LeftArrow,KeyCode.RightArrow,KeyCode.RightShift,KeyCode.RightControl);
            jump[1]|=Input.GetKeyDown(KeyCode.Keypad0);
        }
        internal Transform ReleaseCoach(Transform berth)
        {
            foreach(var body in balls)body.transform.SetParent(null,true);
            car.SetParent(null,true);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(car.gameObject,berth.gameObject.scene);
            car.SetParent(berth,true);
            foreach(var col in car.GetComponentsInChildren<Collider>())col.enabled=false;
            var rail=new GameObject("Retractable end").transform;
            rail.SetParent(car,false);
            foreach(string name in new[]{"Rear bumper","Top rail"})
            {
                var piece=car.Find(name);
                if(piece)piece.SetParent(rail,true);
            }
            foreach(var lamp in lights)lamp.transform.SetParent(rail,true);
            return rail;
        }
        internal void StationTick()=>FixedUpdate();
        internal void StationVisual()=>UpdateStation(Time.deltaTime);
        internal Vector3 StationBall(int i)=>balls[i].position;
        internal int StationPole(int i)=>north[i]?1:-1;
        internal float Travel=>departure;
        internal bool HasCopper=>collected;
        internal string StationGoal=>departure>0?"外环短驳   /   前方断轨，沿铜线寻找退信局":powered?
            "电源接通   /   两球分别坐进车上两个凹座":"一球停在黄铜踏盘松闸，另一球隔着玻璃把滑块送到右端";
        internal IEnumerator CopperCheck()
        {
            yield return Roll(1,0,Pad.z);
            yield return Until(()=>released,1,"B brake");
            yield return Roll(0,-1.52f,-.22f);
            yield return Roll(0,.92f,-.22f);
            yield return Until(()=>Docked,6,"power");
            yield return Until(()=>slider<-.35f,2,"rewind");
            yield return Roll(0,-1.16f,-.15f);
            yield return Roll(0,-2.98f,-.18f);
            yield return Until(()=>issued&&issueTime>.8f,3,"issue ticket");
            yield return Roll(0,-5.06f,-.36f);
            yield return Roll(0,-5.06f,Shelf.z);
            yield return Roll(0,Shelf.x,Shelf.z);
            yield return Until(()=>collected,1,"collect ticket");
        }
        internal IEnumerator RideCheck()
        {
            yield return Roll(1,1.15f,-.13f);
            yield return Roll(0,Pad.x,Pad.z);
            yield return Until(()=>slider>.48f,2,"S pulls");
            yield return Roll(1,2.95f,-.16f);
            yield return Until(()=>Docked,6,"supply");
            yield return Roll(1,4.7f,.02f);
            yield return Roll(1,4.7f,2.8f);
            yield return Roll(1,SeatX,2.93f);
            yield return Roll(1,SeatX,Dock);
            yield return Until(()=>seats[1]==1,1,"one passenger");
            yield return Roll(0,-4.16f,-.28f);
            yield return Roll(0,-4.16f,2.79f);
            yield return Roll(0,-SeatX,2.92f);
            yield return Roll(0,-SeatX,Dock);
            yield return Until(()=>departure>0,2,"lift shuttle");
        }
    }
}

namespace PolarityFacility
{
    public sealed partial class LastTrain
    {
        Vector3 mailOrigin,pumpOrigin;
        internal float CartVelocity=>rate;
        internal Transform ArcCar=>gondola;
        Quaternion mailAxis=Quaternion.identity,pumpAxis=Quaternion.identity;
        internal void TransferRooms(Vector3 office,Vector3 shaft,Quaternion officeAxis,Quaternion shaftAxis,Rigidbody[] drivers,int stage,int progress)
        {
            // Keep the serialized models, animation bindings, audio and original solver together.
            mailAxis=officeAxis;pumpAxis=shaftAxis;
            mailOrigin=office;pumpOrigin=shaft;departure=0;age=0;
            foreach(var root in gameObject.scene.GetRootGameObjects())
                if(root!=gameObject)root.SetActive(false);
            // After arriving the old station stays in the distance. Retire its physics,
            // keeping the viaduct and tracks continuous below the dock.
            if(car.IsChildOf(originDeck))car.gameObject.SetActive(false);
            foreach(var col in originDeck.GetComponentsInChildren<Collider>(true))col.enabled=false;
            var skyway=transform.Find("Abandoned induction foundry");
            var keep=new[]{depots[1],incline,field.transform,induction.transform,originDeck,skyway};
            foreach(var t in keep)if(t&&t.parent!=transform)t.SetParent(transform,true);
            foreach(Transform child in transform)
                child.gameObject.SetActive(System.Array.IndexOf(keep,child)>=0);
            foreach(var body in balls)body.gameObject.SetActive(false);
            foreach(var t in new[]{depots[1],incline})
            {
                bool post=t==depots[1];
                t.SetPositionAndRotation(post?office:shaft,post?mailAxis:pumpAxis);
                // The enamel surface is supported by the continuous terrace. Keep the central
                // mail bed stop. Remove the original closed perimeter so players can enter.
                foreach(var col in t.GetComponentsInChildren<BoxCollider>(true))
                    col.enabled=post&&col.name=="Safety stop"&&col.size.x>11&&Mathf.Abs(col.center.z)<.1f;
                foreach(Transform part in t)
                {
                    var p=part.localPosition;
                    if(!post&&Mathf.Abs(p.x)>4.7f&&Mathf.Abs(p.x)<6&&p.z<3&&
                       (part.name=="Post lift"||part.name=="Tray"||part.name=="In tray"||part.name=="Vent"||part.name.StartsWith("Stencilled")||part.name=="Lamp"))
                        part.localPosition+=Vector3.right*(Mathf.Sign(p.x)*.46f);
                    if(Mathf.Abs(p.x)>7&&p.z>3)
                        part.localPosition=p+Vector3.forward*4.17f;
                }
            }
            ResetRooms(drivers,stage,progress);
            Physics.SyncTransforms();
            Debug.Log($"Sky original rooms: {depots[1].GetComponentsInChildren<Renderer>().Length} mail renderers, {incline.GetComponentsInChildren<Renderer>().Length} arc renderers");
        }
        internal void ResetRooms(Rigidbody[] drivers,int stage,int progress)
        {
            standing[0]=standing[1]=-1;
            mask=stage>1?9:stage==1?progress:0;
            hits=0;flyingMail=false;reload=.55f;
            ResetPump();sent=stage>8?3:stage==8?progress:0;
            PaintRoom(2,drivers);PaintRoom(3,drivers);
            field.enabled=induction.enabled=false;
        }
        void PaintRoom(int id,Rigidbody[] drivers)
        {
            room=id;
            for(int j=Begin;j<EndPad;j++)
            {
                bool held=Here(j)>=0;
                switches[j].sharedMaterial=held?on:j>=Begin+2?(id==2?Delivered:sent==3)?white:off:amber;
                if(padText[j])padText[j].gameObject.SetActive(!held);
            }
            if(id==2)DrawSorter(mailOrigin,drivers);
            else DrawPump(pumpOrigin);
        }
        internal int CoilPole(int i)
        {
            int actor=Here(4+i);
            return room!=2||actor<0?0:north[actor]?1:-1;
        }
        internal int RunRoom(bool office,Rigidbody[] players,bool[] grounded,int[] polarities,
            Vector3[] input,float dt,bool finish)
        {
            age+=dt;
            speaker.mute=wheels.mute=LevelNavigation.Muted;
            room=office?2:3;
            Vector3 origin=office?mailOrigin:pumpOrigin;
            for(int i=0;i<2;i++)
            {
                north[i]=polarities[i]>0;
                int slot=-1;
                for(int j=Begin;j<EndPad&&!finish;j++)
                {
                    Vector3 delta=MagnetRules.Planar(origin+(office?mailAxis:pumpAxis)*Switches[j]-players[i].position);
                    if(!grounded[i]||input[i]!=Vector3.zero||delta.sqrMagnitude>.74f*.74f)continue;
                    var v=MagnetRules.Planar(players[i].linearVelocity);
                    players[i].AddForce(delta*78-v*6,ForceMode.Acceleration);
                    if(delta.sqrMagnitude<.59f*.59f&&v.magnitude<.48f)slot=j;
                }
                if(standing[i]!=slot&&slot>=0)Sound(i);
                standing[i]=slot;
            }
            if(!finish)
            {
                if(office)Sort(dt);else PumpStep(dt);
            }
            if(finish&&!office)rate=0;
            PaintRoom(room,players);
            if(finish){field.enabled=induction.enabled=false;wheels.volume=0;}
            return office?mask:sent;
        }
    }
}
