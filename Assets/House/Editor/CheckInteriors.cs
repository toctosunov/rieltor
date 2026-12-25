using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public static class CheckInteriors
{
    [MenuItem("Tools/Realtor/Check furniture")]
    static void Check()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        int count = 0;
        try
        {
            var expected = new Dictionary<RoomType,int> {
                {RoomType.LivingRoom,6},{RoomType.Kitchen,7},{RoomType.Bedroom,6},
                {RoomType.Bathroom,5},{RoomType.Entrance,7},{RoomType.Hallway,7}
            };
            foreach (int dirt in new[]{5,40,70})
            foreach (var pair in expected)
            {
                var root = new GameObject("Furniture test");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
                var rooms = new List<RoomAssembler.RoomInstance> {
                    new RoomAssembler.RoomInstance {gameObject=root,type=pair.Key}
                };
                var bodies=FurnitureSpawner.Populate(rooms,7.4f,.2f,new System.Random(71),dirt,1.2f);
                var items=root.GetComponentsInChildren<MeshRenderer>();
                count+=items.Length;
                if(items.Length!=pair.Value || items.Any(m=>!m.sharedMaterial.mainTexture))
                    Debug.LogError($"Interiors FAIL {pair.Key} dirt={dirt} items={items.Length} of {pair.Value}");
                if(pair.Key==RoomType.LivingRoom && items.Length>0)
                    Debug.Log($"Interiors sofa {dirt} {items[0].bounds.size.ToString("F3")} bodies {bodies.Count}");
                foreach (var item in items)
                {
                    var bounds=item.bounds;
                    if (bounds.min.y<-.01f || bounds.max.y>3 || bounds.size.y<.01f ||
                        Mathf.Abs(bounds.center.x)-bounds.extents.x<.89f ||
                        Mathf.Abs(bounds.center.z)-bounds.extents.z<.89f)
                        Debug.LogError("Interiors bounds "+item.transform.parent.name+" "+bounds);
                }
                Object.DestroyImmediate(root);
            }
            Debug.Log("Interiors total "+count+" / 114");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
