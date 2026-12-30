using UnityEngine;
using UnityEngine.InputSystem;

public class FollowCamera : MonoBehaviour
{
    public Transform target;
    public float distance=9,sensitivity=.12f;
    public Transform focusEnemy;
    public float shake;
    float yaw,pitch=15;
    public bool active,invert,dynamicFov=true;
    public float fov=62,boost;
    Camera lens;
    void Awake()=>lens=GetComponent<Camera>();
    public void ResetView(){yaw=0;pitch=15;shake=0;focusEnemy=null;}
    void LateUpdate()
    {
        if(!target)return;
        var mouse=Mouse.current;
        if(active&&focusEnemy){
            var d=focusEnemy.position-target.position;
            float blend=1-Mathf.Exp(-12*Time.unscaledDeltaTime);
            yaw=Mathf.LerpAngle(yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,blend);
            pitch=Mathf.Lerp(pitch,Mathf.Clamp(12-Mathf.Atan2(d.y,Combatant.Flat(d).magnitude)*Mathf.Rad2Deg,-48,65),blend);
        }else if(active){
            var d=mouse!=null&&Cursor.lockState==CursorLockMode.Locked?mouse.delta.ReadValue():Vector2.zero;
            var k=Keyboard.current;
            if(k!=null)d+=new Vector2(k.rightArrowKey.ReadValue()-k.leftArrowKey.ReadValue(),k.upArrowKey.ReadValue()-k.downArrowKey.ReadValue())*(950*Time.unscaledDeltaTime);
            if(Gamepad.current!=null)d+=Gamepad.current.rightStick.ReadValue()*(1200*Time.unscaledDeltaTime);
            yaw+=d.x*sensitivity;pitch=Mathf.Clamp(pitch-d.y*sensitivity*(invert?-1:1),-58,70);
        }
        if(active&&mouse!=null)distance=Mathf.Clamp(distance-mouse.scroll.ReadValue().y*.01f,4,16);
        if(lens)lens.fieldOfView=Mathf.Lerp(lens.fieldOfView,fov+(active&&dynamicFov?boost:0),1-Mathf.Exp(-8*Time.unscaledDeltaTime));
        var rot=Quaternion.Euler(pitch,yaw,0);
        var origin=target.position+Vector3.up*.8f;
        var back=rot*Vector3.back;
        float dist=distance;
        if(Physics.SphereCast(origin+back*.8f,.18f,back,out var hit,distance-.8f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            dist=hit.distance+.65f;
        shake=Mathf.MoveTowards(shake,0,Time.unscaledDeltaTime*.9f);
        transform.SetPositionAndRotation(origin+back*dist+(shake>0?Random.insideUnitSphere*shake:Vector3.zero),rot);
    }
}
