using UnityEditor;
using UnityEngine;

public static class SetupRealtor
{
    const string Prefab = "Assets/Player/Script/Player.prefab";

    [MenuItem("Tools/Realtor/Check animation layers")]
    static void Check()
    {
        var root=PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var a=root.GetComponentInChildren<Animator>();
            a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            var thigh=a.transform.Find("Realtor/Hips/ThighR");
            var arm=a.transform.Find("Realtor/Hips/Spine/ArmR");
            foreach(var speed in new[]{2.15f,5f})
            foreach(var action in new[]{"Clean","Exorcise","Fear"})
            {
                a.SetFloat("Speed",speed);
                a.SetFloat("Progress",.4f);
                a.SetLayerWeight(1,0);
                a.SetLayerWeight(2,0);
                a.Play("Base Layer.Locomotion",0,.28f);
                a.Update(0);
                var leg=thigh.localRotation;
                var hand=arm.localRotation;
                a.SetLayerWeight(2,1);
                a.Play("Upper."+action,2,.4f);
                a.Update(0);
                float diff=Quaternion.Angle(leg,thigh.localRotation);
                float reach=Quaternion.Angle(hand,arm.localRotation);
                a.Update(.12f);
                float step=Quaternion.Angle(leg,thigh.localRotation);
                if (diff > .1f || reach < 1f || step < 1f)
                    Debug.LogError($"Realtor {speed} {action} legDelta={diff} armDelta={reach} step={step}");
                else
                    Debug.Log($"Realtor {speed} {action} passed");
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
