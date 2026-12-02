using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class VerifyThirdPersonCamera
    {
        private static float ReadFloat(object target,string name) => (float)target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);

        public static async Task<string> Run()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Run camera checks in Play Mode.");
            var player=GameObject.Find("StageMap_SleepingWoods_A/09_MapPreview_Player");
            var movement=player.GetComponent<Team05.StageMap.StageMapPreviewRig>();
            var camera=Camera.main;
            var rig=camera.GetComponent<Team05.StageMap.StageMapThirdPersonCamera>();
            if(rig==null)throw new InvalidOperationException("Third-person component is missing.");
            var originalPosition=player.transform.position;
            float originalYaw=rig.Yaw;
            float originalPitch=ReadFloat(rig,"_pitch");
            float originalDistance=ReadFloat(rig,"_distance");
            bool originalCapture=(bool)rig.GetType().GetField("_cursorCaptured",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(rig);
            var mouse=InputSystem.AddDevice<Mouse>();
            var keyboard=InputSystem.AddDevice<Keyboard>();
            GameObject wall=null;
            movement.enabled=false;
            try
            {
                rig.GetType().GetMethod("CaptureCursor",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(rig,new object[]{true});
                await Task.Delay(150);
                float initialYaw=rig.Yaw;
                InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(220,-80)});
                await Task.Delay(180);
                bool orbit=Mathf.Abs(Mathf.DeltaAngle(initialYaw,rig.Yaw))>5f;
                var moveStart=player.transform.position;movement.enabled=true;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));await Task.Delay(250);InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(80);movement.enabled=false;
                var moved=player.transform.position-moveStart;moved.y=0;var expected=Quaternion.Euler(0,rig.Yaw,0)*Vector3.forward;bool cameraRelativeMove=moved.magnitude>0.5f&&Vector3.Dot(moved.normalized,expected)>0.95f;
                InputSystem.QueueStateEvent(mouse,new MouseState{scroll=new Vector2(0,12000)});
                await Task.Delay(350);
                float zoomNear=ReadFloat(rig,"_distance");
                InputSystem.QueueStateEvent(mouse,new MouseState{scroll=new Vector2(0,-12000)});
                await Task.Delay(450);
                float zoomFar=ReadFloat(rig,"_distance");
                player.transform.position+=new Vector3(4,0,3);Physics.SyncTransforms();
                await Task.Delay(400);
                var pivot=player.transform.position+new Vector3(0,1.35f,0);
                float followAngle=Vector3.Angle(camera.transform.forward,pivot-camera.transform.position);
                float freeDistance=Vector3.Distance(camera.transform.position,pivot);
                var direction=(camera.transform.position-pivot).normalized;
                wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Temporary_Camera_Occlusion_Check";wall.transform.position=pivot+direction*3;wall.transform.rotation=Quaternion.LookRotation(direction);wall.transform.localScale=new Vector3(5,5,0.3f);Physics.SyncTransforms();
                await Task.Delay(200);
                float blockedDistance=Vector3.Distance(camera.transform.position,pivot);
                bool wallClear=Vector3.Distance(wall.GetComponent<Collider>().ClosestPoint(camera.transform.position),camera.transform.position)>0.25f;
                Object.Destroy(wall);wall=null;
                await Task.Delay(500);
                float restoredDistance=Vector3.Distance(camera.transform.position,pivot);
                InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(0,20000)});await Task.Delay(150);float lowerPitch=ReadFloat(rig,"_pitch");
                InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(0,-20000)});await Task.Delay(150);float upperPitch=ReadFloat(rig,"_pitch");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Tab));await Task.Delay(150);InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(60);bool overview=rig.IsOverview&&camera.orthographic;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Tab));await Task.Delay(150);InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(60);bool perspective=!rig.IsOverview&&!camera.orthographic;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));await Task.Delay(120);InputSystem.QueueStateEvent(keyboard,new KeyboardState());bool cursorReleased=Cursor.lockState==CursorLockMode.None&&Cursor.visible;
                var result=new{orbit,cameraRelativeMove,zoomNear,zoomFar,zoomClamped=Mathf.Approximately(zoomNear,2.5f)&&Mathf.Approximately(zoomFar,12f),followAngle,followed=followAngle<1,freeDistance,blockedDistance,wallClear,occlusion=blockedDistance<3&&wallClear,restoredDistance,recovered=restoredDistance>freeDistance-0.4f,lowerPitch,upperPitch,pitchClamped=Mathf.Approximately(lowerPitch,-15)&&Mathf.Approximately(upperPitch,70),overview,perspective,cursorReleased};
                var json=Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented);File.WriteAllText("Docs/StageMap/Builds/third-person-camera-checks.json",json);return json;
            }
            finally
            {
                if(wall!=null)Object.Destroy(wall);
                InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(keyboard);
                rig.GetType().GetField("_yaw",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(rig,originalYaw);
                rig.GetType().GetField("_pitch",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(rig,originalPitch);
                rig.GetType().GetField("_distance",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(rig,originalDistance);
                player.transform.position=originalPosition;movement.enabled=true;movement.ResetPreview();
                rig.GetType().GetMethod("CaptureCursor",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(rig,new object[]{originalCapture});
            }
        }
    }
}
