using UnityEngine;

public static class MessPlacement
{
    static readonly string[] Floor={"Rubbish","Soil","Papers","Spill","Paws"};
    static readonly string[] OnWall={"Web","Splatter","Paws"};

    public static void Dress(Transform room,float halfWidth)
    {
        // The furniture pass already pushed floor markers out of solid objects.
        foreach(var spot in room.GetComponentsInChildren<DirtSpot>())
        {
            int id=spot.Index;
            if(id%4==1 && Table(room,spot))continue;
            if(id%4==2 && Wall(room,spot,halfWidth))continue;
            var t=spot.transform;
            t.localPosition=new Vector3(t.localPosition.x,.021f,t.localPosition.z);
            t.localRotation=Quaternion.Euler(0,id*137f,0);
            spot.Attach(Floor[(id*3+id/4)%Floor.Length],false,1f);
        }
    }

    static bool Table(Transform room,DirtSpot spot)
    {
        foreach(var id in new[]{"Table","CoffeeTable","Dresser","ShoeRack"})
        {
            var item=room.Find("Furniture_"+id);
            if(!item || item.GetComponentInChildren<DirtSpot>())continue;
            var size=item.GetComponent<BoxCollider>().size;
            var t=spot.transform;
            t.SetParent(item,false);
            // The dresser and coffee table have books included in the renderer bounds.
            float top=id=="Dresser"?.979f:id=="CoffeeTable"?.459f:0;
            float y=top==0 ? size.y*.5f : top*item.Find("Proportions").localScale.y-size.y*.5f;
            t.localPosition=new Vector3(id=="Dresser"?.19f:0,y+.002f,0);
            t.localRotation=Quaternion.identity;
            spot.Attach(id=="Table"?"Spill":id=="Dresser"?"Papers":"Dust",true,id=="CoffeeTable"?.59f:.71f);
            return true;
        }
        return false;
    }

    static bool Wall(Transform room,DirtSpot spot,float halfWidth)
    {
        // Test in room coordinates so this also works before the physics sync.
        for(int j=0;j<16;j++)
        {
            var rot=Quaternion.Euler(0,90*((j+spot.Index/4)%4),0);
            float x=(j/4%2==0?1:-1)*(j<8?1.21f:2.39f);
            var pos=rot*new Vector3(x,.53f,-halfWidth+.048f);
            bool blocked=false;
            foreach(Transform obj in room)
            {
                if(!obj.name.StartsWith("Furniture_") && obj.name!="Bookcase")continue;
                if(!obj.TryGetComponent(out BoxCollider col))continue;
                var p=obj.InverseTransformPoint(room.TransformPoint(pos))-col.center;
                if(Mathf.Abs(p.x)<col.size.x*.5f+.38f && Mathf.Abs(p.z)<col.size.z*.5f+.38f)
                {blocked=true;break;}
            }
            if(blocked)continue;
            spot.transform.localPosition=pos;
            spot.transform.localRotation=rot*Quaternion.Euler(90,0,0);
            spot.Attach(OnWall[(spot.Index/4)%3],true,1.13f);
            return true;
        }
        return false;
    }
}
