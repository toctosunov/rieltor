using System.Collections.Generic;

/// <summary>
/// One room in the abstract layout graph (TЗ section 3.1): "комнаты —
/// узлы, двери и проходы — связи". Carries no position yet — that's
/// GraphLayoutPlacer's job.
/// </summary>
public class RoomNode
{
    public int id;
    public RoomType type;
    public List<int> neighbors = new List<int>();
}

/// <summary>
/// The full room graph for one house: which rooms exist and how
/// they connect. Built by HouseGraphGenerator, embedded onto a grid
/// by GraphLayoutPlacer, then turned into real prefabs by RoomAssembler.
/// </summary>
public class HouseGraph
{
    public List<RoomNode> nodes = new List<RoomNode>();
    public int entranceNodeId;

    public RoomNode AddNode(int id, RoomType type)
    {
        var node = new RoomNode { id = id, type = type };
        nodes.Add(node);
        return node;
    }

    public RoomNode GetNode(int id) => nodes.Find(n => n.id == id);

    public void Connect(int a, int b)
    {
        GetNode(a).neighbors.Add(b);
        GetNode(b).neighbors.Add(a);
    }
}
